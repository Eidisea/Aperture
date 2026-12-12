#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ScottPlot;

namespace Aperture.Charts
{
    /// <summary>
    /// The chart colours, handed in by each side so this file holds none: the client takes them from Models\Tokens (the
    /// Palette), the API from its report colours (the same values).
    /// </summary>
    public sealed class ChartColors
    {
        public Color Amber, Espresso, Sand, Taupe, Mist, Grey, Good, Bad, Text, TextLabel, Muted, Line, Surface;

        // DASH-04: the doughnut's slots 2 to 4 after amber (validate_palette.js passes for the ring, ui-check\revisions-2\phase-5\palette.txt).
        // Defaults here so the API's PDF report, which builds its own ChartColors, draws the same hues; the client sets them from its tokens.
        public Color Slice2 = Color.FromHex("#1F8A70"), Slice3 = Color.FromHex("#6A4CB8"), Slice4 = Color.FromHex("#B5532E");
    }

    /// <summary>A doughnut slice: one category, or "Other" for the smallest ones grouped.</summary>
    public sealed class Slice
    {
        public string Key;          // the records endpoint's key: a category ID, "none" or "other"
        public string Label;
        public double Value;
        public bool IsOther;
        public List<string> Members = new List<string>();   // the categories "Other" groups
    }

    /// <summary>A scatter dot: one customer At risk or Lost today.</summary>
    public sealed class Dot
    {
        public int Id;
        public double Days;         // days since their last visit
        public double Value;        // lifetime value
        public bool Lost;
    }

    /// <summary>A value band's stripe behind the scatter: lowest value (inclusive) to highest (exclusive), and its label.</summary>
    public sealed class BandStripe
    {
        public string Key;          // b1 (top) to b4
        public double Min, Max;     // Max is double.PositiveInfinity for the top band
        public string Label;        // "9 customers · ₱1.9M"
    }

    /// <summary>
    /// Revisions R5: how each of the six graphs is drawn, once, for both the dashboard (the client, ScottPlot.WinForms) and the BI
    /// PDF (the API, ScottPlot as PNG), so the two always match. Six different kinds of chart: stacked area, doughnut, horizontal
    /// bar, heatmap, line and scatter. The geometry here is what the dashboard's hover and click read back:
    /// - stacked area and line: month i at x = i
    /// - doughnut: centre (0, 0), radius 1, hole 0.58; slices from 12 o'clock, clockwise
    /// - horizontal bar and heatmap: row i at y = n - 1 - i; heatmap outcome columns at x = 0, 1, 2 and Success at x = 3.15
    /// - scatter: x = days since the last visit, y = lifetime value; band stripes across the full width
    /// The caller styles the plot afterwards (UiKit.StyleChart in the client, BiCharts.Style in the API).
    /// </summary>
    public static class BiChartKit
    {
        public const string StackedArea = "stackedArea", Doughnut = "doughnut", HBar = "hbar", Heatmap = "heatmap", Line = "line", Scatter = "scatter";

        /// <summary>The chart type of each graph, 1 to 6.</summary>
        public static readonly string[] Types = { StackedArea, Doughnut, HBar, Heatmap, Line, Scatter };

        /// <summary>The card's chart-type label: "Stacked area", "Doughnut"…</summary>
        public static string TypeLabel(string type)
        {
            switch (type)
            {
                case StackedArea: return "Stacked area";
                case Doughnut: return "Doughnut";
                case HBar: return "Horizontal bar";
                case Heatmap: return "Heatmap";
                case Line: return "Line";
                case Scatter: return "Scatter";
                default: return type ?? "";
            }
        }

        public const int MaxSlices = 4;   // DASH-04: at most 4 hues, so 5 or more categories show 3 and Other
        public const double HoleFraction = 0.58;
        public const double CellWidth = 0.92, CellHeight = 0.78, SuccessColumn = 3.15;
        public const double BarSize = 0.62;
        private static readonly CultureInfo En = CultureInfo.InvariantCulture;

        // =============================== Graph 1: stacked area ===============================
        /// <summary>Returning customers' receipts as the lower band (amber), new customers' on top (sand); the top edge, all receipts, as a line.</summary>
        public static void DrawStackedArea(Plot plot, ChartColors c, double[] returning, double[] fresh)
        {
            var n = returning.Length;
            var xs = Enumerable.Range(0, n).Select(i => (double)i).ToArray();
            var total = Enumerable.Range(0, n).Select(i => returning[i] + fresh[i]).ToArray();
            var lower = plot.Add.FillY(xs, new double[n], returning);
            lower.FillColor = c.Amber.WithAlpha(0.9);
            lower.LineWidth = 0;
            var upper = plot.Add.FillY(xs, returning, total);
            upper.FillColor = c.Sand.WithAlpha(0.9);
            upper.LineWidth = 0;
            var edge = plot.Add.ScatterLine(xs, total, c.Espresso);
            edge.LineWidth = 1.5f;
            Legend(plot, Alignment.UpperRight, ("Returning", c.Amber), ("New", c.Sand));
            plot.Axes.SetLimitsX(0, Math.Max(1, n - 1));
            plot.Axes.SetLimitsY(0, Math.Max(1, (n == 0 ? 0 : total.Max()) * 1.18));
        }

        /// <summary>The hovered month: a dashed line and a dot on each band's top edge (as the mockup's hover).</summary>
        public static void MarkMonth(Plot plot, ChartColors c, int i, double returning, double total)
        {
            var line = plot.Add.VerticalLine(i);
            line.Color = c.Espresso;
            line.LinePattern = LinePattern.Dotted;
            line.LineWidth = 1;
            plot.Add.Marker(i, total, MarkerShape.FilledCircle, 7, c.Espresso);
            plot.Add.Marker(i, returning, MarkerShape.FilledCircle, 7, c.Amber);
        }

        // =============================== Graph 2: doughnut ===============================
        /// <summary>
        /// At most six slices: when there are more categories, the five largest stay and the rest are grouped as "Other". The input is
        /// already sorted, largest first (as GET /bi/summary sends it).
        /// </summary>
        public static List<Slice> GroupSlices(IList<string> keys, IList<string> labels, IList<double> values)
        {
            var all = Enumerable.Range(0, keys.Count).Select(i => new Slice { Key = keys[i], Label = labels[i], Value = values[i] }).Where(s => s.Value > 0).OrderByDescending(s => s.Value).ToList();   // size order
            if (all.Count <= MaxSlices) return all;
            var kept = all.Take(MaxSlices - 1).ToList();
            var rest = all.Skip(MaxSlices - 1).ToList();
            kept.Add(new Slice { Key = "other", Label = "Other", Value = rest.Sum(s => s.Value), IsOther = true, Members = rest.Select(s => s.Key).ToList() });
            return kept;
        }

        /// <summary>DASH-04: four hues in size order (the slices come largest first), and one grey for Other.</summary>
        public static Color SliceColor(ChartColors c, int i, bool isOther = false)
        {
            if (isOther) return c.Grey;
            var colors = new[] { c.Amber, c.Slice2, c.Slice3, c.Slice4 };
            return colors[i % colors.Length];
        }

        /// <summary>The slices as rings round the total; the legend lists each slice with its count and share.</summary>
        public static void DrawDoughnut(Plot plot, ChartColors c, IList<Slice> slices, string centreValue, string centreWord)
        {
            var total = slices.Sum(s => s.Value);
            var from = 0.0;
            for (var i = 0; i < slices.Count; i++)
            {
                var share = total <= 0 ? 0 : slices[i].Value / total;
                if (share <= 0) continue;
                var ring = plot.Add.Polygon(Ring(from, from + share));
                ring.FillColor = SliceColor(c, i, slices[i].IsOther);
                ring.LineColor = c.Surface;
                ring.LineWidth = 1.5f;
                from += share;
            }
            var value = plot.Add.Text(centreValue, 0, 0.1);
            value.LabelFontSize = 20; value.LabelBold = true; value.LabelFontColor = c.Text; value.LabelAlignment = Alignment.MiddleCenter;
            var word = plot.Add.Text(centreWord, 0, -0.24);
            word.LabelFontSize = 10; word.LabelFontColor = c.Muted; word.LabelAlignment = Alignment.MiddleCenter;
            var items = new List<(string, Color)>();
            for (var i = 0; i < slices.Count; i++)
            {
                var share = total <= 0 ? 0 : slices[i].Value / total;
                items.Add(($"{slices[i].Label}  {slices[i].Value.ToString("N0", En)} · {Math.Round(share * 100).ToString("0", En)}%", SliceColor(c, i, slices[i].IsOther)));
            }
            plot.Legend.ManualItems.Clear();
            foreach (var (text, color) in items) plot.Legend.ManualItems.Add(new LegendItem { LabelText = text, FillColor = color, LineWidth = 0 });
            plot.ShowLegend(Edge.Right);
            plot.Axes.SetLimits(-1.1, 1.1, -1.1, 1.1);
            plot.Axes.SquareUnits();
        }

        /// <summary>A ring segment from one share of the circle to another, starting at 12 o'clock and going clockwise.</summary>
        private static Coordinates[] Ring(double from, double to)
        {
            var points = new List<Coordinates>();
            var steps = Math.Max(2, (int)Math.Ceiling((to - from) * 180));
            for (var k = 0; k <= steps; k++) points.Add(OnCircle(from + (to - from) * k / steps, 1.0));
            for (var k = steps; k >= 0; k--) points.Add(OnCircle(from + (to - from) * k / steps, HoleFraction));
            return points.ToArray();
        }

        private static Coordinates OnCircle(double share, double radius)
        {
            var angle = Math.PI / 2 - share * 2 * Math.PI;   // 12 o'clock, clockwise
            return new Coordinates(radius * Math.Cos(angle), radius * Math.Sin(angle));
        }

        /// <summary>The slice under a point in data units, or -1 (the hole and outside the ring are nothing).</summary>
        public static int SliceAt(IList<Slice> slices, double x, double y)
        {
            var r = Math.Sqrt(x * x + y * y);
            if (r < HoleFraction - 0.04 || r > 1.06) return -1;
            var share = Math.Atan2(x, y) / (2 * Math.PI);   // 0 at 12 o'clock, growing clockwise
            if (share < 0) share += 1;
            var total = slices.Sum(s => s.Value);
            var from = 0.0;
            for (var i = 0; i < slices.Count; i++)
            {
                from += total <= 0 ? 0 : slices[i].Value / total;
                if (share <= from + 1e-9) return i;
            }
            return slices.Count - 1;
        }

        /// <summary>The middle of a slice (for checks), in data units.</summary>
        public static Coordinates SliceCentre(IList<Slice> slices, int index)
        {
            var total = slices.Sum(s => s.Value);
            var from = slices.Take(index).Sum(s => s.Value) / total;
            var share = slices[index].Value / total;
            return OnCircle(from + share / 2, (1 + HoleFraction) / 2);
        }

        // =============================== Graph 3: horizontal bar ===============================
        /// <summary>Bars sorted largest on top, the top one red, each with its value; room is how far past the longest bar the axis goes.</summary>
        public static void DrawHBars(Plot plot, ChartColors c, IList<string> labels, double[] values, IList<string> valueTexts, double room)
        {
            var n = labels.Count;
            var bars = Enumerable.Range(0, n).Select(i => new Bar
            {
                Position = n - 1 - i, Value = values[i], Size = BarSize, FillColor = i == 0 ? c.Bad : c.Espresso, LineWidth = 0,
                Label = valueTexts[i], CenterLabel = false
            }).ToList();
            var plottable = plot.Add.Bars(bars);
            plottable.Horizontal = true;
            plottable.ValueLabelStyle.ForeColor = c.Muted;
            plottable.ValueLabelStyle.FontSize = 11;
            plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericManual(
                Enumerable.Range(0, n).Select(i => (double)(n - 1 - i)).ToArray(), labels.ToArray());
            plot.Axes.SetLimitsX(0, Math.Max(1, (n == 0 ? 0 : values.Max()) * room));
            plot.Axes.SetLimitsY(-0.6, Math.Max(0.6, n - 0.4));
        }

        // =============================== Platform: monthly columns ===============================
        /// <summary>
        /// One column per month (the Super Admin's subscription revenue, 12 months): amber, the hovered month espresso. The left
        /// axis reads as money ("₱10k"); the top leaves room above the tallest column.
        /// </summary>
        public static void DrawColumns(Plot plot, ChartColors c, double[] values, int hovered = -1)
        {
            var n = values.Length;
            var bars = Enumerable.Range(0, n).Select(i => new Bar
            {
                Position = i, Value = values[i], Size = BarSize, FillColor = i == hovered ? c.Espresso : c.Amber, LineWidth = 0
            }).ToList();
            plot.Add.Bars(bars);
            plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic { LabelFormatter = Compact };
            plot.Axes.SetLimitsX(-0.6, Math.Max(0.6, n - 0.4));
            plot.Axes.SetLimitsY(0, Math.Max(1, (n == 0 ? 0 : values.Max()) * 1.18));
        }

        /// <summary>The column under an x position, or -1.</summary>
        public static int ColumnAt(int count, double x)
        {
            var i = (int)Math.Round(x);
            return i >= 0 && i < count && Math.Abs(x - i) <= BarSize / 2 + 0.08 ? i : -1;
        }

        // =============================== Graph 4: heatmap ===============================
        public static readonly string[] OutcomeColumns = { "Retained", "No response", "Lost" };

        /// <summary>
        /// Rows are action types, columns are Retained, No response and Lost. Each cell shows its count and is shaded by its share of the
        /// row (green, grey, red). The Success column on the right is the share retained.
        /// </summary>
        public static void DrawHeatmap(Plot plot, ChartColors c, IList<string> rows, int[] retained, int[] noResponse, int[] lost)
        {
            var n = rows.Count;
            var hues = new[] { c.Good, c.Grey, c.Bad };
            for (var r = 0; r < n; r++)
            {
                var counts = new[] { retained[r], noResponse[r], lost[r] };
                var rowTotal = counts.Sum();
                var y = n - 1 - r;
                for (var k = 0; k < 3; k++)
                {
                    var share = rowTotal == 0 ? 0 : (double)counts[k] / rowTotal;
                    var alpha = 0.12 + 0.68 * share;
                    var cell = plot.Add.Rectangle(k - CellWidth / 2, k + CellWidth / 2, y - CellHeight / 2, y + CellHeight / 2);
                    cell.FillColor = hues[k].WithAlpha(alpha);
                    cell.LineWidth = 0;
                    var text = plot.Add.Text(counts[k].ToString(En), k, y);
                    text.LabelFontSize = 12; text.LabelBold = true; text.LabelAlignment = Alignment.MiddleCenter;
                    text.LabelFontColor = alpha > 0.5 && k != 1 ? c.Surface : c.TextLabel;
                }
                var success = rowTotal == 0 ? 0 : (double)retained[r] / rowTotal;
                var pct = plot.Add.Text(Math.Round(success * 100).ToString("0", En) + "%", SuccessColumn, y);
                pct.LabelFontSize = 12; pct.LabelBold = true; pct.LabelAlignment = Alignment.MiddleCenter;
                pct.LabelFontColor = c.Text;   // D3: the Success % reads in the text color (green text failed contrast)
            }
            plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericManual(
                Enumerable.Range(0, n).Select(i => (double)(n - 1 - i)).ToArray(), rows.ToArray());
            plot.Axes.Top.IsVisible = true;
            plot.Axes.Top.TickGenerator = new ScottPlot.TickGenerators.NumericManual(new[] { 0.0, 1.0, 2.0, SuccessColumn }, new[] { "Retained", "No response", "Lost", "Success" });
            plot.Axes.Bottom.IsVisible = false;
            plot.Axes.SetLimitsX(-0.55, SuccessColumn + 0.5);
            plot.Axes.SetLimitsY(-0.55, Math.Max(0.55, n - 0.45));
        }

        /// <summary>The cell under a point: (row, column 0 to 2), or (-1, -1) between cells and over the Success column.</summary>
        public static (int Row, int Col) CellAt(int rows, double x, double y)
        {
            var col = (int)Math.Round(x);
            var position = (int)Math.Round(y);
            var row = rows - 1 - position;
            if (col < 0 || col > 2 || row < 0 || row >= rows) return (-1, -1);
            if (Math.Abs(x - col) > CellWidth / 2 + 0.02 || Math.Abs(y - position) > CellHeight / 2 + 0.06) return (-1, -1);
            return (row, col);
        }

        // =============================== Graph 5: line ===============================
        /// <summary>One marker per month with resolved complaints; the time limit dashed; markers over it red and larger.</summary>
        public static void DrawLine(Plot plot, ChartColors c, double?[] averages, double limit, string limitLabel)
        {
            var n = averages.Length;
            var xs = Enumerable.Range(0, n).Where(i => averages[i] != null).Select(i => (double)i).ToArray();
            var ys = Enumerable.Range(0, n).Where(i => averages[i] != null).Select(i => averages[i].Value).ToArray();
            var line = plot.Add.ScatterLine(xs, ys, c.Amber);
            line.LineWidth = 2;
            var within = xs.Where((x, k) => ys[k] <= limit).ToArray();
            var over = xs.Where((x, k) => ys[k] > limit).ToArray();
            if (within.Length > 0) plot.Add.Markers(within, within.Select(x => averages[(int)x].Value).ToArray(), MarkerShape.FilledCircle, 7, c.Amber);
            if (over.Length > 0) plot.Add.Markers(over, over.Select(x => averages[(int)x].Value).ToArray(), MarkerShape.FilledCircle, 9, c.Bad);
            var dashed = plot.Add.HorizontalLine(limit);
            dashed.LinePattern = LinePattern.Dashed;
            dashed.Color = c.Espresso;
            dashed.LineWidth = 1.2f;
            var top = Math.Max(limit, ys.Length == 0 ? 0 : ys.Max()) * 1.22;
            var label = plot.Add.Text(limitLabel, n - 1, limit + top * 0.035);
            label.LabelFontSize = 10; label.LabelFontColor = c.Espresso; label.LabelAlignment = Alignment.LowerRight;
            // No key: one series, the dashed line is labelled, and the graph's text says red is over the limit. A key inside the
            // plot covered the dashed line and the highest months; one outside stacked into two rows and squeezed the plot.
            plot.Legend.ManualItems.Clear();
            plot.HideLegend();
            plot.Axes.SetLimitsX(-0.4, Math.Max(0.6, n - 0.6));
            plot.Axes.SetLimitsY(0, Math.Max(1, top));
        }

        // =============================== Graph 6: scatter ===============================
        /// <summary>
        /// One dot per customer At risk or Lost today: x is days since their last visit, y their lifetime value, amber At risk and red
        /// Lost. The value bands are faint stripes, each labelled "n customers · ₱X".
        /// </summary>
        public static void DrawScatter(Plot plot, ChartColors c, IList<Dot> dots, IList<BandStripe> bands)
        {
            var maxValue = Math.Max(1, dots.Count == 0 ? 0 : dots.Max(d => d.Value)) * 1.14;
            var maxDays = Math.Max(30, dots.Count == 0 ? 0 : dots.Max(d => d.Days)) * 1.06;
            for (var b = 0; b < bands.Count; b++)
            {
                var top = double.IsInfinity(bands[b].Max) ? maxValue : Math.Min(bands[b].Max, maxValue);
                if (bands[b].Min >= top) continue;
                var stripe = plot.Add.VerticalSpan(bands[b].Min, top);
                stripe.FillColor = c.Espresso.WithAlpha(b % 2 == 0 ? 0.06 : 0.025);
                stripe.LineWidth = 0;
                var label = plot.Add.Text(bands[b].Label, maxDays, top);
                label.LabelFontSize = 9.5f; label.LabelFontColor = c.Muted; label.LabelAlignment = Alignment.UpperRight;
                label.LabelOffsetX = -4; label.LabelOffsetY = 3;
            }
            var risk = dots.Where(d => !d.Lost).ToList();
            var lost = dots.Where(d => d.Lost).ToList();
            if (risk.Count > 0) plot.Add.Markers(risk.Select(d => d.Days).ToArray(), risk.Select(d => d.Value).ToArray(), MarkerShape.FilledCircle, 8, c.Amber.WithAlpha(0.92));
            if (lost.Count > 0) plot.Add.Markers(lost.Select(d => d.Days).ToArray(), lost.Select(d => d.Value).ToArray(), MarkerShape.FilledCircle, 8, c.Bad.WithAlpha(0.92));
            Legend(plot, Alignment.UpperLeft, ("At risk", c.Amber), ("Lost", c.Bad));
            plot.Legend.Orientation = Orientation.Vertical;   // stacked in the corner, clear of the band labels on the right
            plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic { LabelFormatter = v => "₱" + (v / 1000).ToString("0", En) + "k", MaxTickCount = 5 };
            plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic { LabelFormatter = v => v.ToString("0", En) + " days", MaxTickCount = 5 };
            plot.Axes.SetLimitsX(0, maxDays);
            plot.Axes.SetLimitsY(0, maxValue);
        }

        /// <summary>Rings the hovered dot (as the mockup's hover).</summary>
        public static void MarkDot(Plot plot, ChartColors c, Dot dot)
        {
            var ring = plot.Add.Marker(dot.Days, dot.Value, MarkerShape.OpenCircle, 15, c.Espresso);
            ring.MarkerLineWidth = 1.6f;
        }

        /// <summary>The band whose stripe holds a value, or -1.</summary>
        public static int BandAt(IList<BandStripe> bands, double value)
        {
            for (var b = 0; b < bands.Count; b++)
                if (value >= bands[b].Min && value < bands[b].Max) return b;
            return -1;
        }

        // =============================== shared ===============================
        private static void Legend(Plot plot, Alignment where, params (string Text, Color Color)[] items)
        {
            plot.Legend.ManualItems.Clear();
            foreach (var (text, color) in items) plot.Legend.ManualItems.Add(new LegendItem { LabelText = text, FillColor = color, LineWidth = 0 });
            plot.ShowLegend(where);
            plot.Legend.Orientation = Orientation.Horizontal;
        }

        /// <summary>"₱1.9M", "₱816k", "₱950".</summary>
        public static string Compact(double v) =>
            v >= 1000000 ? "₱" + (v / 1000000).ToString("0.0", En) + "M" : v >= 1000 ? "₱" + Math.Round(v / 1000).ToString("0", En) + "k" : "₱" + v.ToString("0", En);

        /// <summary>Month labels for an axis: at most `room` of them, evenly spaced from the first (the last too when it lands on a step).</summary>
        public static (double[] Positions, string[] Labels) MonthTicks(IList<string> labels, int room)
        {
            room = Math.Max(2, room);
            var step = Math.Max(1, (int)Math.Ceiling((labels.Count - 1) / (double)(room - 1)));
            var positions = Enumerable.Range(0, labels.Count).Where(i => i % step == 0).ToList();
            var last = labels.Count - 1;
            if (last > 0 && !positions.Contains(last) && last - positions.Last() >= step / 2.0) positions.Add(last);
            return (positions.Select(i => (double)i).ToArray(), positions.Select(i => labels[i]).ToArray());
        }
    }
}
