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
using static Aperture_CRM.Themes.ChartTheme;
using static Aperture_CRM.Views.Shared.Components.ChipGroup;
using static Aperture_CRM.Views.Shared.Components.FilterChips;
using static Aperture_CRM.Views.Shared.Components.NavShell;
using static Aperture_CRM.Views.Shared.Components.Pager;
using static Aperture_CRM.Views.Shared.Components.SearchPicker;
using static Aperture_CRM.Views.Shared.Components.SidePanelLook;
using static Aperture_CRM.Views.Shared.Components.StarRating;
using static Aperture_CRM.Views.Shared.Components.TabStrip;
using static Aperture_CRM.Views.Shared.Components.TimelineView;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Themes
{
    /// <summary>UiTheme, part 5: the count chip, links, callouts, a panel's summary row and its Details rows.</summary>
    public static partial class UiTheme
    {
        // =====================================================================================
        // Phase 4 pieces: count chip, link, callout, the panel's summary row and Details rows
        // =====================================================================================
        /// <summary>"Needs you today [9]": a small grey count pill.</summary>
        private static void StyleCountChip(Label l)
        {
            l.AutoSize = false;
            l.Font = Font(Tokens.CaptionStrong, l);
            l.BackColor = Color.Transparent;
            void size() => l.Size = new Size(string.IsNullOrEmpty(l.Text) ? 0
                : TextRenderer.MeasureText(l.Text, l.Font, Size.Empty, TextFormatFlags.NoPadding).Width + Px(l, 16), Px(l, 18));
            size();
            if (!FirstTime(l, "countchip")) return;
            l.TextChanged += (s, e) => { size(); l.Invalidate(); };
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.Clear(ParentBack(l));
                if (string.IsNullOrEmpty(l.Text)) return;
                Hq(g);
                var r = new Rectangle(0, 0, l.Width - 1, l.Height - 1);
                using (var path = Rounded(r, r.Height / 2))
                using (var fill = new SolidBrush(Tokens.Tile)) g.FillPath(fill, path);
                TextRenderer.DrawText(g, l.Text, l.Font, r, Tokens.TextLabel, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            };
        }

        /// <summary>"Open Follow-ups", "Open profile": underlined text that acts on a click.</summary>
        private static void StyleLink(Label l)
        {
            l.Font = Font(Tokens.Link, l);
            l.ForeColor = IsInCallout(l) ? Tokens.Warn.Fore : Tokens.TextLabel;
            l.BackColor = Color.Transparent;
            l.Cursor = Cursors.Hand;
        }

        private static bool IsInCallout(Control c) => RoleOf(c.Parent) == "callout";

        /// <summary>A soft amber note inside a form ("This number belongs to Bea Ramos." Open profile).</summary>
        private static void StyleCallout(Control c)
        {
            c.BackColor = Tokens.Warn.Back;
            c.ForeColor = Tokens.Warn.Fore;
            foreach (var l in c.Controls.OfType<Label>().Where(x => RoleOf(x) == null))
            {
                l.Font = Body(l);
                l.ForeColor = Tokens.Warn.Fore;
                l.BackColor = Color.Transparent;
            }
            DoubleBuffer(c);
            if (!FirstTime(c, "callout")) return;
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                using (var path = Rounded(Half(new Rectangle(0, 0, c.Width - 1, c.Height - 1)), Px(c, Tokens.S2)))
                using (var outside = new Region(new Rectangle(0, 0, c.Width, c.Height)))
                using (var parent = new SolidBrush(ParentBack(c)))
                {
                    outside.Exclude(path);
                    g.FillRegion(parent, outside);
                }
            };
        }

        /// <summary>A quiet note in a form (UI Guide .callout.info): the page color, a thin border, label-colored text.</summary>
        private static void StyleCalloutInfo(Control c)
        {
            c.BackColor = Tokens.Page;
            foreach (var l in c.Controls.OfType<Label>().Where(x => RoleOf(x) == null))
            {
                l.Font = Body(l);
                l.ForeColor = Tokens.TextLabel;
                l.BackColor = Color.Transparent;
            }
            DoubleBuffer(c);
            if (!FirstTime(c, "calloutinfo")) return;
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                using (var path = Rounded(Half(new Rectangle(0, 0, c.Width - 1, c.Height - 1)), Px(c, Tokens.S2)))
                using (var outside = new Region(new Rectangle(0, 0, c.Width, c.Height)))
                using (var parent = new SolidBrush(ParentBack(c)))
                using (var pen = new Pen(Tokens.Line))
                {
                    outside.Exclude(path);
                    g.FillRegion(parent, outside);
                    g.DrawPath(pen, path);
                }
            };
        }

        /// <summary>
        /// The Insight line under a graph card (Revisions R3): ivory strip, amber bar on its left, rounded corners, caption text.
        /// The view sets its height to fit the text.
        /// </summary>
        private static void StyleInsight(Label l)
        {
            l.BackColor = Tokens.Selected;
            l.ForeColor = Tokens.TextLabel;
            l.Font = Font(Tokens.Caption, l);
            l.Padding = Pad(l, Tokens.S3, Tokens.S1 + 2, Tokens.S2, Tokens.S1 + 2);
            l.TextAlign = ContentAlignment.MiddleLeft;
            DoubleBuffer(l);
            if (!FirstTime(l, "insight")) return;
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                using (var path = Rounded(Half(new Rectangle(0, 0, l.Width - 1, l.Height - 1)), Px(l, Tokens.S2)))
                using (var outside = new Region(new Rectangle(0, 0, l.Width, l.Height)))
                using (var parent = new SolidBrush(ParentBack(l)))
                using (var amber = new SolidBrush(Tokens.Amber))
                {
                    g.FillRectangle(amber, Px(l, Tokens.S1), Px(l, Tokens.S2), Px(l, Tokens.AccentBar), Math.Max(0, l.Height - Px(l, Tokens.S2) * 2));
                    outside.Exclude(path);
                    g.FillRegion(parent, outside);
                }
            };
        }

        /// <summary>
        /// A graph card's chart-type label (Revisions R5, UI Guide S7 .ty): small muted text in a white pill with a light border,
        /// at the card's top right. The view sets its text; it sizes itself to it and stays right-aligned.
        /// </summary>
        private static void StyleChartType(Label l)
        {
            l.AutoSize = false;
            l.Font = Font(Tokens.Small, l);
            l.ForeColor = Tokens.Muted;
            l.BackColor = Tokens.Surface;
            l.TextAlign = ContentAlignment.MiddleCenter;
            DoubleBuffer(l);
            if (!FirstTime(l, "charttype")) return;
            void Fit()
            {
                var right = l.Right;
                var width = string.IsNullOrEmpty(l.Text) ? 0 : TextRenderer.MeasureText(l.Text, l.Font).Width + Px(l, Tokens.S3);
                l.Size = new Size(width, Px(l, Tokens.HPill - 4));
                l.Left = right - width;
            }
            l.TextChanged += (s, e) => Fit();
            Fit();
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                using (var path = Rounded(Half(new Rectangle(0, 0, l.Width - 1, l.Height - 1)), Math.Max(1, l.Height / 2)))
                using (var outside = new Region(new Rectangle(0, 0, l.Width, l.Height)))
                using (var parent = new SolidBrush(ParentBack(l)))
                using (var pen = new Pen(Tokens.Line))
                {
                    outside.Exclude(path);
                    g.FillRegion(parent, outside);
                    g.DrawPath(pen, path);
                }
            };
        }
        private static readonly ConditionalWeakTable<Control, List<KeyValuePair<string, string>>> Pairs =
            new ConditionalWeakTable<Control, List<KeyValuePair<string, string>>>();

        private static List<KeyValuePair<string, string>> PairsOf(Control c)
        {
            if (!Pairs.TryGetValue(c, out var list)) { list = new List<KeyValuePair<string, string>>(); Pairs.Add(c, list); }
            return list;
        }

        /// <summary>The panel's summary row: a bordered strip of cells, a small label over a bold value (UI Guide .sum).</summary>
        private static void StyleSummary(Control c)
        {
            c.BackColor = Color.Transparent;
            DoubleBuffer(c);
            c.Height = Px(c, Tokens.HSummary);
            if (!FirstTime(c, "summary")) return;
            c.Resize += (s, e) => c.Invalidate();
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                var items = PairsOf(c);
                Hq(g);
                var rect = new Rectangle(0, 0, c.Width - 1, c.Height - 1);
                using (var path = Rounded(Half(rect), Px(c, Tokens.S2)))
                using (var pen = new Pen(Tokens.Line)) g.DrawPath(pen, path);
                if (items.Count == 0) return;
                var w = c.Width / (float)items.Count;
                Font small = Font(Tokens.Small, c), value = Font(Tokens.SummaryValue, c);
                int padX = Px(c, 10), padY = Px(c, 8);
                for (var i = 0; i < items.Count; i++)
                {
                    var x = (int)Math.Round(i * w);
                    if (i > 0) using (var line = new SolidBrush(Tokens.Line)) g.FillRectangle(line, x, 1, 1, c.Height - 2);
                    var cell = new Rectangle(x + padX, padY, (int)w - padX * 2, c.Height - padY * 2);
                    const TextFormatFlags one = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
                    TextRenderer.DrawText(g, items[i].Key, small, new Rectangle(cell.X, cell.Y, cell.Width, small.Height), Tokens.Muted, one);
                    TextRenderer.DrawText(g, items[i].Value ?? "", value, new Rectangle(cell.X, cell.Y + small.Height + Px(c, 2), cell.Width, value.Height), Tokens.Text, one);
                }
            };
        }

        /// <summary>Sets the summary row's cells: label and value ("Lifetime value", "₱184,370").</summary>
        public static void SetSummary(Control summary, IEnumerable<KeyValuePair<string, string>> cells)
        {
            var list = PairsOf(summary);
            list.Clear();
            list.AddRange(cells);
            summary.Invalidate();
        }

        /// <summary>Details rows: a muted label column (118 px) and the value (UI Guide .kv). Grows with its rows.</summary>
        private static void StyleKeyValues(Control c)
        {
            c.BackColor = Color.Transparent;
            DoubleBuffer(c);
            FitKeyValues(c);
            if (!FirstTime(c, "kv")) return;
            c.Resize += (s, e) => c.Invalidate();
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                var rows = PairsOf(c);
                var h = Px(c, Tokens.HKeyValue);
                var key = Px(c, Tokens.WKey);
                const TextFormatFlags one = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
                for (var i = 0; i < rows.Count; i++)
                {
                    TextRenderer.DrawText(g, rows[i].Key, Body(c), new Rectangle(0, i * h, key - Px(c, 10), h), Tokens.Muted, one);
                    TextRenderer.DrawText(g, string.IsNullOrEmpty(rows[i].Value) ? "—" : rows[i].Value, Body(c),
                        new Rectangle(key, i * h, Math.Max(0, c.Width - key), h), Tokens.Text, one);
                }
            };
        }

        private static void FitKeyValues(Control c)
        {
            if (c.Dock != DockStyle.None) return;
            c.Height = Math.Max(1, PairsOf(c).Count) * Px(c, Tokens.HKeyValue);
        }

        public static void SetKeyValues(Control kv, IEnumerable<KeyValuePair<string, string>> rows)
        {
            var list = PairsOf(kv);
            list.Clear();
            list.AddRange(rows);
            FitKeyValues(kv);
            kv.Invalidate();
        }
    }
}
