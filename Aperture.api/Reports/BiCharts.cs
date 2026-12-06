using System.Globalization;
using Aperture.api.Endpoints.Tenant;
using Aperture.Charts;
using Aperture.domain.entities;
using ScottPlot;

namespace Aperture.api.Reports
{
    /// <summary>
    /// Revisions R5: the six BI graphs drawn with ScottPlot (the core package, 5.0.47, as the client) and saved as PNG for the BI PDF.
    /// The drawing itself is Shared\BiChartKit.cs, the same code the dashboard uses, so the PDF shows the same six chart types. The
    /// look follows the client's UiKit.StyleChart: Inter, the Palette's chart colours, a light grid and no frame.
    /// </summary>
    public static class BiCharts
    {
        /// <summary>The Palette's chart colours (Models\Palette.cs and Tokens.cs in the client hold the same values).</summary>
        public static readonly ChartColors Colors = new()
        {
            Amber = Color.FromHex("#E8A33D"), Espresso = Color.FromHex("#312C28"), Sand = Color.FromHex("#C9BFB4"),
            Taupe = Color.FromHex("#8A7F76"), Mist = Color.FromHex("#E3DED8"), Grey = Color.FromHex("#BAB9B7"),
            Good = Color.FromHex("#4C8C4A"), Bad = Color.FromHex("#D9534F"), Text = Color.FromHex("#17120E"),
            TextLabel = Color.FromHex("#3A3532"), Muted = Color.FromHex("#767270"), Line = Color.FromHex("#D1D0CF"),
            Surface = Color.FromHex("#FFFFFF"),
        };

        public const string Inter = "Inter";
        private static readonly CultureInfo En = CultureInfo.InvariantCulture;
        private static int _fonts;

        /// <summary>Where the API's copy of Inter is (Fonts\ next to the API's files).</summary>
        public static string FontFolder => Path.Combine(AppContext.BaseDirectory, "Fonts");

        /// <summary>Tells ScottPlot where Inter is, once per process. Returns how many font files were found.</summary>
        public static int EnsureFonts()
        {
            if (Interlocked.Exchange(ref _fonts, 1) == 1) return Directory.Exists(FontFolder) ? Directory.GetFiles(FontFolder, "Inter-*.ttf").Length : 0;
            var found = 0;
            foreach (var (file, bold) in new[] { ("Inter-Regular.ttf", false), ("Inter-SemiBold.ttf", true) })
            {
                var path = Path.Combine(FontFolder, file);
                if (!File.Exists(path)) continue;
                Fonts.AddFontFile(Inter, path, bold, false);
                found++;
            }
            return found;
        }

        /// <summary>One look for every chart: Inter, muted axis text, a light horizontal grid (or none), no frame.</summary>
        public static void Style(Plot plot, bool axes = true, bool grid = true)
        {
            EnsureFonts();
            var c = Colors;
            plot.FigureBackground.Color = c.Surface;
            plot.DataBackground.Color = c.Surface;
            plot.Font.Set(Inter);
            foreach (var axis in new IAxis[] { plot.Axes.Bottom, plot.Axes.Left, plot.Axes.Top, plot.Axes.Right })
            {
                axis.FrameLineStyle.Width = 0;
                axis.MajorTickStyle.Length = 0;
                axis.MinorTickStyle.Length = 0;
                axis.TickLabelStyle.ForeColor = c.Muted;
                axis.TickLabelStyle.FontSize = 11;
                axis.TickLabelStyle.FontName = Inter;
            }
            plot.Grid.XAxisStyle.MajorLineStyle.Width = 0;
            plot.Grid.YAxisStyle.MajorLineStyle.Width = axes && grid ? 1 : 0;
            plot.Grid.YAxisStyle.MajorLineStyle.Color = c.Line;
            plot.Grid.XAxisStyle.MinorLineStyle.Width = 0;
            plot.Grid.YAxisStyle.MinorLineStyle.Width = 0;
            if (!axes) { plot.Axes.Bottom.IsVisible = false; plot.Axes.Left.IsVisible = false; plot.Axes.Frameless(); }
            plot.Legend.FontName = Inter;
            plot.Legend.FontSize = 11;
            plot.Legend.FontColor = c.Muted;
            plot.Legend.OutlineStyle.Width = 0;
            plot.Legend.BackgroundColor = c.Surface;
            plot.Legend.ShadowColor = ScottPlot.Colors.Transparent;
        }

        /// <summary>The chart as PNG bytes, drawn at scale (2 for a sharp PDF).</summary>
        public static byte[] Png(Plot plot, int width, int height, float scale = 2f)
        {
            plot.ScaleFactor = scale;
            return plot.GetImage((int)(width * scale), (int)(height * scale)).GetImageBytes(ImageFormat.Png);
        }

        public static string ShortMonth(string yyyyMM)
        {
            var d = DateTime.ParseExact(yyyyMM + "-01", "yyyy-MM-dd", En);
            return d.Month == 1 || d.Month == 12 ? d.ToString("MMM yy", En) : d.ToString("MMM", En);
        }

        private static void MonthAxis(Plot plot, IEnumerable<string> months, int room = 7)
        {
            var (positions, labels) = BiChartKit.MonthTicks(months.Select(ShortMonth).ToList(), room);
            plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(positions, labels);
        }

        /// <summary>One of the six graphs (1 to 6) as a plot, drawn as the dashboard draws it.</summary>
        public static Plot Graph(BiGraphs g, int number)
        {
            var plot = new Plot();
            var c = Colors;
            switch (number)
            {
                case 1:
                    BiChartKit.DrawStackedArea(plot, c, g.ReturningVsNew.Select(m => (double)m.Returning).ToArray(), g.ReturningVsNew.Select(m => (double)m.New).ToArray());
                    Style(plot);
                    MonthAxis(plot, g.ReturningVsNew.Select(m => m.Month));
                    break;
                case 2:
                {
                    var slices = BiEndpoints.TopicSlices(g.InquiryTopics);
                    BiChartKit.DrawDoughnut(plot, c, slices, g.InquiryTopics.Sum(t => t.Count).ToString("N0", En), "inquiries");
                    Style(plot, axes: false);
                    break;
                }
                case 3:
                {
                    var all = g.ComplaintTypes.Sum(x => x.Count);
                    BiChartKit.DrawHBars(plot, c, g.ComplaintTypes.Select(x => x.Label).ToList(), g.ComplaintTypes.Select(x => (double)x.Count).ToArray(),
                        g.ComplaintTypes.Select(x => $"{x.Count} · {(all == 0 ? 0 : Math.Round(100.0 * x.Count / all)):0}%").ToList(), 1.25);
                    Style(plot, grid: false);
                    plot.Axes.Bottom.IsVisible = false;
                    break;
                }
                case 4:
                    BiChartKit.DrawHeatmap(plot, c, g.RetentionOutcomes.Select(r => r.Label).ToList(), g.RetentionOutcomes.Select(r => r.Retained).ToArray(),
                        g.RetentionOutcomes.Select(r => r.NoResponse).ToArray(), g.RetentionOutcomes.Select(r => r.Lost).ToArray());
                    Style(plot, grid: false);
                    break;
                case 5:
                    BiChartKit.DrawLine(plot, c, g.ResolutionSpeed.Select(m => m.Average == null ? (double?)null : (double)m.Average.Value).ToArray(),
                        g.ComplaintTimeLimitDays, $"limit {g.ComplaintTimeLimitDays} days");
                    Style(plot);
                    MonthAxis(plot, g.ResolutionSpeed.Select(m => m.Month));
                    break;
                default:
                    BiChartKit.DrawScatter(plot, c, Dots(g), Stripes(g));
                    Style(plot);
                    break;
            }
            return plot;
        }

        /// <summary>Graph 6's dots: one per customer At risk or Lost today.</summary>
        public static List<Dot> Dots(BiGraphs g) => g.ValuePoints.Select(p => new Dot
        {
            Id = p.CustomerId, Days = p.DaysSinceLast, Value = (double)p.LifetimeValue, Lost = p.Segment == RiskSegments.Lost
        }).ToList();

        /// <summary>Graph 6's band stripes, each labelled "n customers · ₱X".</summary>
        public static List<BandStripe> Stripes(BiGraphs g) => g.ValueAtRisk.Select(b => new BandStripe
        {
            Key = b.Key, Min = (double)b.Min, Max = b.Max == null ? double.PositiveInfinity : (double)b.Max.Value,
            Label = $"{b.Customers} customer{(b.Customers == 1 ? "" : "s")} · {BiChartKit.Compact((double)b.Value)}"
        }).ToList();

        /// <summary>A graph as PNG for the BI PDF.</summary>
        public static byte[] GraphPng(BiGraphs g, int number, int width = 760, int height = 300) => Png(Graph(g, number), width, height);

        /// <summary>Graph 1 from sample numbers (the temporary host check, DiagnosticsEndpoints).</summary>
        public static Plot ReturningVsNew(IReadOnlyList<(string Month, int New, int Returning)> months)
        {
            var plot = new Plot();
            BiChartKit.DrawStackedArea(plot, Colors, months.Select(m => (double)m.Returning).ToArray(), months.Select(m => (double)m.New).ToArray());
            Style(plot);
            MonthAxis(plot, months.Select(m => m.Month));
            return plot;
        }
    }
}
