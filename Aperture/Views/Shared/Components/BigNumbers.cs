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
    /// <summary>The Home numbers on a Panel (Tag "bignums"): thin dividers, a large number, its label and a change line.</summary>
    public static class BigNumbers
    {
        // =====================================================================================
        // Home numbers (Tag "bignums" on a Panel): no boxes, thin dividers, a large number, its label, a change line
        // =====================================================================================
        private static readonly ConditionalWeakTable<Control, List<BigNum>> BigNumRows = new ConditionalWeakTable<Control, List<BigNum>>();

        internal static void StyleBigNums(Control host)
        {
            host.BackColor = Color.Transparent;
            DoubleBuffer(host);
            if (host.Dock == DockStyle.None || host.Dock == DockStyle.Top) host.Height = Px(host, Tokens.HBigNums);
            if (!FirstTime(host, "bignums")) return;
            host.Paint += (s, e) => PaintBigNums(host, e.Graphics);
            host.Resize += (s, e) => host.Invalidate();
        }

        public static void SetBigNums(Control host, IEnumerable<BigNum> numbers)
        {
            BigNumRows.Remove(host);
            BigNumRows.Add(host, numbers?.ToList() ?? new List<BigNum>());
            host.Invalidate();
        }

        private static void PaintBigNums(Control host, Graphics g)
        {
            if (!BigNumRows.TryGetValue(host, out var items) || items.Count == 0) return;
            Font value = Font(Tokens.BigNum, host), label = Font(Tokens.BigNumLabel, host), change = Font(Tokens.BigNumChange, host);
            int gap = Px(host, Tokens.BigNumGap), top = Px(host, Tokens.S1), bottom = Px(host, Tokens.S2), two = Px(host, 2);
            var colW = host.ClientSize.Width / (float)items.Count;
            const TextFormatFlags one = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            for (var i = 0; i < items.Count; i++)
            {
                var n = items[i];
                int x0 = (int)Math.Round(i * colW), x1 = (int)Math.Round((i + 1) * colW);
                if (i > 0)
                    using (var line = new SolidBrush(Tokens.Line)) g.FillRectangle(line, x0, top, 1, host.ClientSize.Height - top - bottom);
                var x = i == 0 ? 0 : x0 + gap;
                var width = Math.Max(0, x1 - x - gap);
                var valueH = (int)Math.Round(value.Size * 1.1);   // line height 1.1 (UI Guide .bignums b)
                TextRenderer.DrawText(g, n.Value ?? "", value, new Rectangle(x, top, width, valueH), Tokens.Text, one | TextFormatFlags.VerticalCenter);
                var y = top + valueH + two;
                TextRenderer.DrawText(g, n.Label ?? "", label, new Rectangle(x, y, width, label.Height), Tokens.TextLabel, one);
                if (string.IsNullOrEmpty(n.Change)) continue;
                y += label.Height + two;
                var color = n.Trend == Trend.Up ? Tokens.Good.Fore : n.Trend == Trend.Down ? Tokens.Error : Tokens.Muted;
                TextRenderer.DrawText(g, n.Change, change, new Rectangle(x, y, width, change.Height), color, one);
            }
        }
    }
}
