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

namespace Aperture_CRM.Views.Shared.Components
{
    /// <summary>
    /// The list pager (Toolbox control): "Showing 1–25 of 214", Rows per page, numbered pages, Previous and Next.
    /// Put it under a list's grid with Tag "pager"; it reports pages to the view (IListHost). UiTheme builds its parts at
    /// run time, so in the designer it is an empty strip; a hint label dropped in it stays after the page info.
    /// </summary>
    public class Pager : FlowLayoutPanel
    {
        /// <summary>Nothing runs here: the designer can create it, and UiTheme styles it at run time.</summary>
        public Pager() { }

        // =====================================================================================
        // Pager (Tag "pager")
        // =====================================================================================
        private const string PagerInfo = "pagerInfo", PagerSize = "pagerSize", PagerPrev = "pagerPrev", PagerNext = "pagerNext",
                             PagerRows = "pagerRows", PagerSpacer = "pagerSpacer";

        internal static void StylePager(FlowLayoutPanel flp)
        {
            flp.BackColor = Tokens.Surface;
            flp.FlowDirection = FlowDirection.LeftToRight;
            flp.WrapContents = false;
            flp.Padding = Pad(flp, Tokens.S2, Tokens.S2, Tokens.S2, 0);
            if (FirstTime(flp, "pager"))
            {
                flp.Paint += (s, e) =>
                {
                    using (var pen = new Pen(Tokens.Line)) e.Graphics.DrawLine(pen, 0, 0, flp.Width, 0);
                };
                BuildPager(flp);
                flp.Visible = false;   // shown by UpdatePager once there are rows
                var lastWidth = 0;
                flp.SizeChanged += (s, e) => { if (flp.Width != lastWidth) { lastWidth = flp.Width; FitPager(flp); } };
            }
            SizePager(flp);
            FitPager(flp);
        }

        private static void BuildPager(FlowLayoutPanel flp)
        {
            // The designer may put a hint label in the pager ("Double-click a row to see who is waiting");
            // it sits after the page info, and a spacer pushes the page controls to the right edge.
            var hints = flp.Controls.Cast<Control>().ToList();
            flp.Controls.Clear();
            var info = new Label { Name = PagerInfo, AutoSize = true, Text = "", Tag = "pager-text" };
            var rows = new Label { Name = PagerRows, AutoSize = true, Text = "Rows per page", Tag = "pager-text" };
            var size = new ComboBox { Name = PagerSize, DropDownStyle = ComboBoxStyle.DropDownList };
            size.Items.AddRange(Tokens.PageSizes.Cast<object>().ToArray());
            size.SelectedItem = Tokens.PageSizeDefault;
            var spacer = new Panel { Name = PagerSpacer, Width = 0, Height = 1, Margin = Padding.Empty, BackColor = Color.Transparent };
            var prev = new Button { Name = PagerPrev, Text = "Previous", Tag = "secondary" };
            var next = new Button { Name = PagerNext, Text = "Next", Tag = "secondary" };

            size.SelectionChangeCommitted += (s, e) => FindHost(flp)?.OnPageSize((int)size.SelectedItem);
            prev.Click += (s, e) => { if (Tag2(flp) is PagerState st && st.Page > 1) FindHost(flp)?.OnPage(st.Page - 1); };
            next.Click += (s, e) => { if (Tag2(flp) is PagerState st && st.Page < st.Pages) FindHost(flp)?.OnPage(st.Page + 1); };

            flp.Controls.Add(info);
            flp.Controls.AddRange(hints.ToArray());
            flp.Controls.AddRange(new Control[] { spacer, rows, size, prev, next });
        }

        /// <summary>Sizes of the controls the pager built, at the current DPI.</summary>
        private static void SizePager(FlowLayoutPanel flp)
        {
            foreach (Control c in flp.Controls)
            {
                switch (c.Name)
                {
                    case PagerInfo: c.Margin = Pad(c, 0, 8, Tokens.S4, 0); c.Padding = Pad(c, 0, 0, Tokens.S2, 0); break;
                    case PagerRows: c.Margin = Pad(c, Tokens.S2, 8, Tokens.S1, 0); break;
                    case PagerSize: c.Width = Px(c, Tokens.WPagerSize); c.Margin = Pad(c, 0, 2, Tokens.S4, 0); break;
                    case PagerPrev: c.Size = new Size(Px(c, Tokens.WPagerPrev), Px(c, Tokens.HPagerButton)); c.Margin = Pad(c, 0, 0, Tokens.S1, 0); break;
                    case PagerNext: c.Size = new Size(Px(c, Tokens.WPagerNext), Px(c, Tokens.HPagerButton)); c.Margin = Pad(c, Tokens.S1, 0, 0, 0); break;
                    case PagerSpacer: break;
                    case "pagerPill": break;
                    default: c.Margin = Pad(c, 0, 8, Tokens.S4, 0); break;   // the designer's hint
                }
                if (c is Label l && (c.Name == PagerInfo || c.Name == PagerRows)) { l.Font = UiTheme.Font(Tokens.Caption, l); l.ForeColor = Tokens.Muted; }
                if (c.Name == PagerInfo && FirstTime(c, "pagerinfo")) c.Paint += (s, e) => PaintPagerInfo((Label)c, e.Graphics);
            }
        }

        /// <summary>"Showing 1–25 of 214": the range in SemiBold text color, the rest muted.</summary>
        private static void PaintPagerInfo(Label l, Graphics g)
        {
            var m = System.Text.RegularExpressions.Regex.Match(l.Text, @"^(Showing )(\S+)( of .*)$");
            if (!m.Success) return;
            g.Clear(ParentBack(l));
            var regular = l.Font;
            var strong = UiTheme.Font(Tokens.CaptionStrong, l);
            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.VerticalCenter;
            var x = l.Padding.Left;
            foreach (var (text, font, color) in new[] { (m.Groups[1].Value, regular, Tokens.Muted), (m.Groups[2].Value, strong, Tokens.Text), (m.Groups[3].Value, regular, Tokens.Muted) })
            {
                var w = TextRenderer.MeasureText(g, text, font, Size.Empty, flags).Width;
                TextRenderer.DrawText(g, text, font, new Rectangle(x, 0, w + 2, l.Height), color, flags);
                x += w;
            }
        }

        private sealed class PagerState
        {
            public int Page, Size, Total, Pages;
        }

        private static readonly ConditionalWeakTable<Control, PagerState> PagerStates = new ConditionalWeakTable<Control, PagerState>();
        private static PagerState Tag2(Control c) => PagerStates.TryGetValue(c, out var s) ? s : null;

        /// <summary>
        /// "Showing 1–25 of 214", numbered pills with gaps, Previous/Next disabled at the ends,
        /// hidden when there are no rows. While loading the info reads "Loading…".
        /// </summary>
        public static void UpdatePager(FlowLayoutPanel flp, int page, int size, int total, bool loading)
        {
            if (flp == null) return;
            var info = (Label)flp.Controls[PagerInfo];
            if (loading) { if (info != null) info.Text = "Loading…"; return; }

            var pages = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            PagerStates.Remove(flp);
            PagerStates.Add(flp, new PagerState { Page = page, Size = size, Total = total, Pages = pages });
            flp.Visible = total > 0;
            if (total == 0) return;

            info.Text = $"Showing {(page - 1) * size + 1:N0}–{Math.Min(page * size, total):N0} of {total:N0}";
            ((ComboBox)flp.Controls[PagerSize]).SelectedItem = size;
            ((Button)flp.Controls[PagerPrev]).Enabled = page > 1;
            ((Button)flp.Controls[PagerNext]).Enabled = page < pages;
            FitPager(flp);
        }

        /// <summary>
        /// Keeps the pager on one line: the page controls sit at the right edge, and when the card is
        /// narrow it drops, in order, the hint, the "Rows per page" label, the size picker and finally
        /// the neighbouring page numbers (1 … 4 … 9). Previous and Next always stay.
        /// </summary>
        private static void FitPager(FlowLayoutPanel flp)
        {
            if (!(Tag2(flp) is PagerState st) || st.Total == 0) return;
            var hints = flp.Controls.OfType<Label>().Where(l => RoleOf(l) == "hint").ToList();
            var rows = flp.Controls[PagerRows];
            var size = flp.Controls[PagerSize];
            var spacer = flp.Controls[PagerSpacer];
            int width(Control c) => (c.AutoSize ? c.PreferredSize.Width : c.Width) + c.Margin.Horizontal;
            for (var level = 0; level <= 4; level++)
            {
                bool showHint = level < 1, showRows = level < 2, showSize = level < 3, compact = level >= 4;
                flp.SuspendLayout();
                foreach (var h in hints) h.Visible = showHint;
                rows.Visible = showRows;
                size.Visible = showSize;
                BuildPills(flp, st.Page, st.Pages, compact);
                // Visible reads false while the view is hidden, so count what we chose to show.
                var shown = flp.Controls.Cast<Control>().Where(c => c != spacer
                    && !(c == rows && !showRows) && !(c == size && !showSize) && !(hints.Contains(c) && !showHint));
                var needed = flp.Padding.Horizontal + shown.Sum(width) + 2;
                var fits = needed <= flp.ClientSize.Width || level == 4;
                if (fits) spacer.Width = Math.Max(0, flp.ClientSize.Width - needed);
                flp.ResumeLayout(true);
                if (fits) return;
            }
        }

        private static void BuildPills(FlowLayoutPanel flp, int page, int pages, bool compact)
        {
            var next = flp.Controls[PagerNext];
            foreach (var old in flp.Controls.OfType<Control>().Where(c => c.Name == "pagerPill").ToList())
            {
                flp.Controls.Remove(old);
                old.Dispose();
            }
            var at = flp.Controls.GetChildIndex(next);
            foreach (var n in compact ? CompactPageNumbers(page, pages) : PageNumbers(page, pages))
            {
                Control pill;
                if (n == 0)
                    pill = new Label { Name = "pagerPill", Text = "…", AutoSize = true, Margin = Pad(flp, 2, 6, 2, 0), ForeColor = Tokens.Muted,
                                       Tag = "pager-text", Font = UiTheme.Font(Tokens.Caption, flp) };
                else
                {
                    var target = n;
                    // the role goes in Tag so the ControlAdded hook keeps it instead of restyling as secondary
                    var b = new Button
                    {
                        Name = "pagerPill", Text = n.ToString(), Size = new Size(Px(flp, Tokens.WPagerPill), Px(flp, Tokens.HPagerButton)),
                        Margin = Pad(flp, 2, 0, 2, 0), Tag = n == page ? "current" : "ghost"
                    };
                    b.Click += (s, e) => FindHost(flp)?.OnPage(target);
                    pill = b;
                }
                flp.Controls.Add(pill);
                flp.Controls.SetChildIndex(pill, at++);
                if (pill is Button pb) StyleButton(pb, (string)pb.Tag);
            }
        }

        /// <summary>Narrow cards: 1 … 4 … 9 (only the first, current and last page).</summary>
        private static IEnumerable<int> CompactPageNumbers(int page, int pages)
        {
            var list = new List<int> { 1 };
            if (page > 2) list.Add(0);
            if (page != 1 && page != pages) list.Add(page);
            if (page < pages - 1) list.Add(0);
            if (pages > 1) list.Add(pages);
            return list;
        }

        /// <summary>1 2 3 … 9 / 1 … 4 5 6 … 9 / 1 … 7 8 9 (0 = gap).</summary>
        private static IEnumerable<int> PageNumbers(int page, int pages)
        {
            if (pages <= 7) return Enumerable.Range(1, pages);
            var set = new SortedSet<int> { 1, pages, page, page - 1, page + 1 };
            if (page <= 3) { set.Add(2); set.Add(3); }
            if (page >= pages - 2) { set.Add(pages - 1); set.Add(pages - 2); }
            var list = new List<int>();
            var last = 0;
            foreach (var n in set.Where(n => n >= 1 && n <= pages))
            {
                if (last != 0 && n - last > 1) list.Add(0);
                list.Add(n);
                last = n;
            }
            return list;
        }
    }
}
