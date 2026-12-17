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
using Aperture_CRM.Themes;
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
using static Aperture_CRM.Themes.UiTheme;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared.Components
{
    /// <summary>A timeline on a Panel (Tag "timeline"): dot, title over a gray detail line, the date with a pill on the right.</summary>
    public static class TimelineView
    {
        // =====================================================================================
        // Timeline (Tag "timeline" on a Panel): dot · title over a gray detail line · date with a pill on the right
        // =====================================================================================
        private sealed class TimelineState
        {
            public List<TimelineEntry> Entries = new List<TimelineEntry>();
            public Action<TimelineEntry> Open;
            public Action<TimelineEntry, string> Act;
            public string Empty = "Nothing here yet.";
            public int Hover = -1;
            public readonly List<Tuple<Rectangle, TimelineEntry, string>> Buttons = new List<Tuple<Rectangle, TimelineEntry, string>>();
            public bool HasActions => Entries.Any(x => x.Actions != null && x.Actions.Length > 0);
        }

        /// <summary>One entry's height: taller when entries carry buttons, so the buttons sit on their own line.</summary>
        private static int TimelineRowHeight(Control host) =>
            Px(host, Tokens.HTimelineRow + (TimelineOf(host).HasActions ? Tokens.HSmallButton + Tokens.S2 : 0));

        private static Tuple<Rectangle, TimelineEntry, string> TimelineButtonAt(Control host, Point at) =>
            TimelineOf(host).Buttons.FirstOrDefault(b => b.Item1.Contains(at));

        private static readonly ConditionalWeakTable<Control, TimelineState> Timelines = new ConditionalWeakTable<Control, TimelineState>();

        private static TimelineState TimelineOf(Control host)
        {
            if (!Timelines.TryGetValue(host, out var st)) { st = new TimelineState(); Timelines.Add(host, st); }
            return st;
        }

        internal static void StyleTimeline(Control host)
        {
            host.BackColor = Color.Transparent;
            DoubleBuffer(host);
            FitTimeline(host);
            if (!FirstTime(host, "timeline")) return;
            host.Paint += (s, e) => PaintTimeline(host, e.Graphics);
            host.Resize += (s, e) => host.Invalidate();
            int rowAt(int y) => y / Math.Max(1, TimelineRowHeight(host));
            host.MouseMove += (s, e) =>
            {
                var st = TimelineOf(host);
                var onButton = TimelineButtonAt(host, e.Location) != null;
                var row = st.Open == null || rowAt(e.Y) >= st.Entries.Count ? -1 : rowAt(e.Y);
                host.Cursor = row >= 0 || onButton ? Cursors.Hand : Cursors.Default;
                if (row == st.Hover) return;
                st.Hover = row;
                host.Invalidate();
            };
            host.MouseLeave += (s, e) =>
            {
                var st = TimelineOf(host);
                if (st.Hover < 0) return;
                st.Hover = -1;
                host.Invalidate();
            };
            host.MouseClick += (s, e) =>
            {
                var st = TimelineOf(host);
                if (TimelineButtonAt(host, e.Location) is Tuple<Rectangle, TimelineEntry, string> button)
                {
                    st.Act?.Invoke(button.Item2, button.Item3);
                    return;
                }
                var row = rowAt(e.Y);
                if (st.Open != null && row >= 0 && row < st.Entries.Count) st.Open(st.Entries[row]);
            };
        }

        /// <summary>Shows entries, newest first as given. open runs when an entry is clicked (each opens its own panel).</summary>
        public static void SetTimeline(Control host, IEnumerable<TimelineEntry> entries, Action<TimelineEntry> open = null, string emptyText = null,
            Action<TimelineEntry, string> act = null)
        {
            var st = TimelineOf(host);
            st.Entries = entries?.ToList() ?? new List<TimelineEntry>();
            st.Open = open;
            st.Act = act;
            st.Buttons.Clear();
            st.Hover = -1;
            if (emptyText != null) st.Empty = emptyText;
            FitTimeline(host);
            host.Invalidate();
        }

        /// <summary>A timeline that is not docked or stretched grows with its entries, like an auto-sized label.</summary>
        private static void FitTimeline(Control host)
        {
            var stretched = (host.Anchor & (AnchorStyles.Top | AnchorStyles.Bottom)) == (AnchorStyles.Top | AnchorStyles.Bottom);
            if (host.Dock != DockStyle.None || stretched) return;
            host.Height = TimelineRowHeight(host) * Math.Max(1, TimelineOf(host).Entries.Count) + 1;
        }

        private static void PaintTimeline(Control host, Graphics g)
        {
            var st = TimelineOf(host);
            var rowH = TimelineRowHeight(host);
            var w = host.ClientSize.Width;
            st.Buttons.Clear();
            if (st.Entries.Count == 0)
            {
                TextRenderer.DrawText(g, st.Empty, Body(host), new Rectangle(0, 0, w, rowH), Tokens.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                return;
            }
            Font title = Font(Tokens.BodyStrong, host), small = Font(Tokens.Caption, host);
            int pad = Px(host, Tokens.S2), dot = Px(host, Tokens.TimelineDot), textX = Px(host, 20), gap = Px(host, 10);
            int pillH = Px(host, Tokens.HPill - 2), between = Px(host, 3);
            const TextFormatFlags one = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            for (var i = 0; i < st.Entries.Count; i++)
            {
                var e = st.Entries[i];
                var top = i * rowH;
                if (i == st.Hover)
                    using (var sel = new SolidBrush(Tokens.Selected)) g.FillRectangle(sel, 0, top, w, rowH);
                using (var line = new SolidBrush(Tokens.Line)) g.FillRectangle(line, 0, top, w, 1);
                var y = top + pad;

                // right: the date, and the pill under it
                var whenSize = string.IsNullOrEmpty(e.When) ? Size.Empty : TextRenderer.MeasureText(g, e.When, small, Size.Empty, TextFormatFlags.NoPadding);
                var pillW = string.IsNullOrEmpty(e.Status) ? 0 : PillWidth(e.Status, host);
                var rightW = Math.Max(whenSize.Width, pillW);
                if (whenSize.Width > 0)
                    TextRenderer.DrawText(g, e.When, small, new Point(w - whenSize.Width, y + Px(host, 1)), Tokens.Muted, TextFormatFlags.NoPadding);
                if (pillW > 0)
                    DrawPill(g, new Rectangle(w - pillW, y + whenSize.Height + between, pillW, pillH), e.Status, PillFor(e.Status, e.StatusKind), host);

                // left: the dot, the title, the gray detail line
                Hq(g);
                var dotColor = e.Dot == TimelineDot.Amber ? Tokens.Amber : e.Dot == TimelineDot.Red ? Tokens.Bad.Fore : Tokens.LineStrong;
                using (var b = new SolidBrush(dotColor)) g.FillEllipse(b, 0, y + (title.Height - dot) / 2f, dot, dot);
                var textW = Math.Max(0, w - textX - rightW - gap);
                TextRenderer.DrawText(g, e.Title ?? "", title, new Rectangle(textX, y, textW, title.Height), Tokens.Text, one);
                if (!string.IsNullOrEmpty(e.Detail))
                    TextRenderer.DrawText(g, e.Detail, small, new Rectangle(textX, y + title.Height + Px(host, 2), textW, small.Height), Tokens.Muted, one);

                // the row's buttons, on their own line under the text (outlined like the grid's row actions)
                if (e.Actions == null || e.Actions.Length == 0) continue;
                var font = Font(Tokens.Chip, host);
                int bh = Px(host, Tokens.HSmallButton), bx = textX, by = top + Px(host, Tokens.HTimelineRow) - Px(host, 4);
                foreach (var a in e.Actions)
                {
                    var bw = TextRenderer.MeasureText(g, a, font, Size.Empty, TextFormatFlags.NoPadding).Width + Px(host, 20);
                    var rect = new Rectangle(bx, by, bw, bh);
                    Hq(g);
                    using (var path = Rounded(Half(rect), Px(host, Tokens.RControl)))
                    using (var fill = new SolidBrush(Tokens.Surface))
                    using (var pen = new Pen(Tokens.LineStrong))
                    { g.FillPath(fill, path); g.DrawPath(pen, path); }
                    TextRenderer.DrawText(g, a, font, rect, Tokens.Text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    st.Buttons.Add(Tuple.Create(rect, e, a));
                    bx = rect.Right + Px(host, Tokens.S2);
                }
            }
        }
    }
}
