using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Views.Shared.Base;
using static Aperture_CRM.Views.Shared.Components.BigNumbers;
using static Aperture_CRM.Views.Shared.Components.ChipGroup;
using static Aperture_CRM.Views.Shared.Components.FilterChips;
using static Aperture_CRM.Views.Shared.Components.NavShell;
using static Aperture_CRM.Views.Shared.Components.Pager;
using static Aperture_CRM.Views.Shared.Components.SearchPicker;
using static Aperture_CRM.Views.Shared.Components.SidePanelLook;
using static Aperture_CRM.Views.Shared.Components.StarRating;
using static Aperture_CRM.Views.Shared.Components.TabStrip;
using static Aperture_CRM.Views.Shared.Components.TimelineView;
using static Aperture_CRM.Themes.UiTheme;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Themes
{
    /// <summary>Every ScottPlot chart's look (StyleChart) and the chart hover card (ShowChartTip, HideChartTip), from the tokens only.</summary>
    public static class ChartTheme
    {
        // =====================================================================================
        // Charts (Lab 2, Phase 13): every ScottPlot chart is styled here, from the File 2 tokens only.
        // Inter; the main series Amber (the accent), a comparison series Graphite; cool greys for bands; a light horizontal grid only; no border.
        // =====================================================================================
        private static bool _chartFontsAdded;

        public static ScottPlot.Color ChartColor(Color c) => new ScottPlot.Color(c.R, c.G, c.B, c.A);

        /// <summary>The main series, a comparison series, and the status colors for the segment doughnut.</summary>
        public static ScottPlot.Color ChartMain => ChartColor(Tokens.Amber);   // U1: amber is the accent
        public static ScottPlot.Color ChartCompare => ChartColor(Tokens.Graphite);
        public static ScottPlot.Color ChartFor(string status) => ChartColor(PillFor(status).Fore);
        public static ScottPlot.Color ChartGridColor => ChartColor(Tokens.Hairline);
        public static ScottPlot.Color ChartMuted => ChartColor(Tokens.Muted);

        /// <summary>The Palette's chart colours for the shared drawing (Shared\BiChartKit.cs, Revisions R5); the API uses the same values.</summary>
        public static Aperture.Charts.ChartColors ChartPalette => new Aperture.Charts.ChartColors
        {
            Amber = ChartColor(Tokens.Amber), Espresso = ChartColor(Tokens.Graphite), Sand = ChartColor(Tokens.ChartSand),   // U1: amber main series, graphite where espresso was, cool greys
            Taupe = ChartColor(Tokens.ChartTaupe), Mist = ChartColor(Tokens.ChartMist), Grey = ChartColor(Tokens.LineStrong),
            Good = ChartColor(Tokens.ChartGood), Bad = ChartColor(Tokens.ErrorLine), Text = ChartColor(Tokens.Text),
            TextLabel = ChartColor(Tokens.TextLabel), Muted = ChartColor(Tokens.Muted), Line = ChartColor(Tokens.Line),
            Surface = ChartColor(Tokens.Surface),
            Slice2 = ChartColor(Tokens.ChartSlice2), Slice3 = ChartColor(Tokens.ChartSlice3), Slice4 = ChartColor(Tokens.ChartSlice4)
        };

        /// <summary>Tells ScottPlot (SkiaSharp) where Inter is: the app loads it privately, which Skia can't see.</summary>
        private static void AddChartFonts()
        {
            if (_chartFontsAdded) return;
            _chartFontsAdded = true;
            var folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Tokens.FontFolder);
            foreach (var file in Tokens.FontFiles)
            {
                var path = Path.Combine(folder, file);
                if (!File.Exists(path)) continue;
                var bold = file.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) >= 0 || file.IndexOf("SemiBold", StringComparison.OrdinalIgnoreCase) >= 0;
                try { ScottPlot.Fonts.AddFontFile(Tokens.Inter, path, bold, false); } catch (Exception) { /* falls back to the default font */ }
            }
        }

        /// <summary>One look for every chart: call after the series are added; set showYGrid false for the doughnut.</summary>
        public static void StyleChart(ScottPlot.WinForms.FormsPlot fp, bool axes = true)
        {
            if (UiTheme.IsDesignTime(fp)) return;   // no font file is read inside the designer
            AddChartFonts();
            var plot = fp.Plot;
            var muted = ChartMuted;
            plot.ScaleFactor = fp.DeviceDpi / 96f;   // chart text and lines follow the Windows scale, like every other control
            plot.FigureBackground.Color = ChartColor(Tokens.Surface);
            plot.DataBackground.Color = ChartColor(Tokens.Surface);
            plot.Font.Set(Tokens.Inter);
            foreach (var axis in new ScottPlot.IAxis[] { plot.Axes.Bottom, plot.Axes.Left, plot.Axes.Top, plot.Axes.Right })
            {
                axis.FrameLineStyle.Width = 0;   // no chart border
                axis.MajorTickStyle.Length = 0;
                axis.MinorTickStyle.Length = 0;
                axis.TickLabelStyle.ForeColor = muted;
                axis.TickLabelStyle.FontSize = 11;
                axis.TickLabelStyle.FontName = Tokens.Inter;
            }
            plot.Grid.XAxisStyle.MajorLineStyle.Width = 0;   // horizontal grid only
            plot.Grid.YAxisStyle.MajorLineStyle.Width = axes ? 1 : 0;
            plot.Grid.YAxisStyle.MajorLineStyle.Color = ChartGridColor;
            plot.Grid.XAxisStyle.MinorLineStyle.Width = 0;
            plot.Grid.YAxisStyle.MinorLineStyle.Width = 0;
            if (!axes) { plot.Axes.Bottom.IsVisible = false; plot.Axes.Left.IsVisible = false; }
            plot.Legend.FontName = Tokens.Inter;
            plot.Legend.FontSize = 11;
            plot.Legend.FontColor = muted;
            plot.Legend.OutlineStyle.Width = 0;
            plot.Legend.BackgroundColor = ChartColor(Tokens.Surface);
            plot.Legend.ShadowColor = ScottPlot.Colors.Transparent;
            fp.BackColor = Tokens.Surface;
            // the dashboard's charts are read, not explored: no drag-to-pan, wheel zoom or right-click menu (the wheel scrolls the page)
            if (FirstTime(fp, "chartinput"))
            {
                fp.UserInputProcessor.Disable();
            }
        }

        // ---------------- the hover card on a graph (Revisions R3) ----------------
        private static readonly ConditionalWeakTable<Form, ChartTip> ChartTips = new ConditionalWeakTable<Form, ChartTip>();

        /// <summary>
        /// Shows the hover card next to the mouse over a graph: the part's label, its exact value with the unit, its context (share
        /// or change) and one line on what it means. UiKit style, not ScottPlot's or WinForms' tooltip. It never takes the mouse.
        /// </summary>
        public static void ShowChartTip(Control over, Point mouse, string label, string value, string context, string meaning)
        {
            var form = over?.FindForm();
            if (form == null) return;
            var tip = ChartTips.GetValue(form, f => new ChartTip());
            if (tip.Parent != form) { form.Controls.Add(tip); }
            tip.Set(label, value, context, meaning);
            // beside the mouse, flipped to the left or above when it would leave the window
            var gap = Px(over, Tokens.ChartTipOffset);
            var at = form.PointToClient(over.PointToScreen(mouse));
            var x = at.X + gap;
            var y = at.Y + gap;
            if (x + tip.Width > form.ClientSize.Width - Px(over, Tokens.S2)) x = at.X - gap - tip.Width;
            if (y + tip.Height > form.ClientSize.Height - Px(over, Tokens.S2)) y = at.Y - gap - tip.Height;
            tip.Location = new Point(Math.Max(0, x), Math.Max(0, y));
            tip.Visible = true;
            tip.BringToFront();
        }

        /// <summary>Hides the hover card (the mouse left the graph or is between parts).</summary>
        public static void HideChartTip(Control over)
        {
            var form = over?.FindForm();
            if (form != null && ChartTips.TryGetValue(form, out var tip)) tip.Visible = false;
        }

        /// <summary>What the hover card shows now (for checks).</summary>
        public static string[] ChartTipText(Control over)
        {
            var form = over?.FindForm();
            return form != null && ChartTips.TryGetValue(form, out var tip) && tip.Visible ? tip.Lines : null;
        }

        private sealed class ChartTip : Control
        {
            private string _label = "", _value = "", _context = "", _meaning = "";
            private Rectangle _rLabel, _rValue, _rContext, _rMeaning;

            public ChartTip()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                Visible = false;
                TabStop = false;
            }

            public string[] Lines => new[] { _label, _value, _context, _meaning };

            public void Set(string label, string value, string context, string meaning)
            {
                _label = label ?? ""; _value = value ?? ""; _context = context ?? ""; _meaning = meaning ?? "";
                var pad = Px(this, Tokens.S3);
                var max = Px(this, Tokens.WChartTip) - pad * 2;
                const TextFormatFlags wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
                Size Measure(string t, TypeToken f) => t.Length == 0 ? Size.Empty : TextRenderer.MeasureText(t, UiTheme.Font(f, this), new Size(max, 0), wrap);
                var sizes = new[] { Measure(_label, Tokens.CaptionStrong), Measure(_value, Tokens.SummaryValue), Measure(_context, Tokens.Caption), Measure(_meaning, Tokens.Caption) };
                var width = Math.Min(max, sizes.Max(z => z.Width));
                var y = pad;
                var rects = new Rectangle[4];
                for (var i = 0; i < 4; i++)
                {
                    rects[i] = new Rectangle(pad, y, width, sizes[i].Height);
                    if (sizes[i].Height > 0) y += sizes[i].Height + (i == 2 ? Px(this, Tokens.S1) : Px(this, 2));
                }
                (_rLabel, _rValue, _rContext, _rMeaning) = (rects[0], rects[1], rects[2], rects[3]);
                Size = new Size(width + pad * 2, y - Px(this, 2) + pad);
                using (var path = Rounded(new Rectangle(0, 0, Width, Height), Px(this, Tokens.S2))) Region = new Region(path);
                Invalidate();
            }

            // the card never takes the mouse: hover and clicks go to the graph under it
            protected override void WndProc(ref Message m)
            {
                const int WM_NCHITTEST = 0x84, HTTRANSPARENT = -1;
                if (m.Msg == WM_NCHITTEST) { m.Result = (IntPtr)HTTRANSPARENT; return; }
                base.WndProc(ref m);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                Hq(g);
                g.Clear(Tokens.Surface);
                using (var path = Rounded(Half(new Rectangle(0, 0, Width - 1, Height - 1)), Px(this, Tokens.S2)))
                using (var pen = new Pen(Tokens.LineStrong)) g.DrawPath(pen, path);
                const TextFormatFlags wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
                TextRenderer.DrawText(g, _label, UiTheme.Font(Tokens.CaptionStrong, this), _rLabel, Tokens.Muted, wrap);
                TextRenderer.DrawText(g, _value, UiTheme.Font(Tokens.SummaryValue, this), _rValue, Tokens.Text, wrap);
                TextRenderer.DrawText(g, _context, UiTheme.Font(Tokens.Caption, this), _rContext, Tokens.TextLabel, wrap);
                TextRenderer.DrawText(g, _meaning, UiTheme.Font(Tokens.Caption, this), _rMeaning, Tokens.Muted, wrap);
            }
        }
    }
}
