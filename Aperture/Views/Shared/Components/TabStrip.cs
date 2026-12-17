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
    /// Flat text tabs with an amber underline (Toolbox control). UiTheme styles every TabControl this way; declaring a
    /// TabStrip in the designer shows which ones are the app's tabs.
    /// </summary>
    public class TabStrip : TabControl
    {
        /// <summary>Nothing runs here: the designer can create it, and UiTheme styles it at run time.</summary>
        public TabStrip() { }

        // =====================================================================================
        // Tabs: flat text tabs with an amber underline
        // =====================================================================================
        internal static void StyleTabs(TabControl t)
        {
            t.Font = UiTheme.Font(Tokens.BodyStrong, t);       // tabs are measured in the selected (wider) weight
            t.DrawMode = TabDrawMode.OwnerDrawFixed;   // Windows draws nothing themed; FlatTabs paints the rest
            t.SizeMode = TabSizeMode.Normal;
            t.ItemSize = new Size(0, Px(t, Tokens.HTab));
            t.Padding = new Point(Px(t, Tokens.S4), Px(t, Tokens.S1));
            if (!FirstTime(t, "tabs")) return;
            t.DrawItem += (s, e) => { using (var back = new SolidBrush(Tokens.Page)) e.Graphics.FillRectangle(back, e.Bounds); };
            t.SelectedIndexChanged += (s, e) => t.Invalidate();
            TabStrips.Add(t, new FlatTabs(t));
        }

        private static readonly ConditionalWeakTable<TabControl, FlatTabs> TabStrips = new ConditionalWeakTable<TabControl, FlatTabs>();

        /// <summary>
        /// Flat text tabs with an amber underline (UI Guide, Component rules). A TabControl always draws
        /// 3D tab edges and a frame round its pages; this listener removes the frame (TCM_ADJUSTRECT lets
        /// the pages fill the control) and, after Windows paints, repaints the whole strip flat.
        /// </summary>
        private sealed class FlatTabs : NativeWindow
        {
            private readonly TabControl _t;

            public FlatTabs(TabControl t)
            {
                _t = t;
                if (t.IsHandleCreated) AssignHandle(t.Handle);
                t.HandleCreated += (s, e) => AssignHandle(t.Handle);
                t.HandleDestroyed += (s, e) => ReleaseHandle();
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == TCM_ADJUSTRECT)
                {
                    base.WndProc(ref m);
                    if (m.WParam == IntPtr.Zero)   // window rect -> page rect: drop the 3D frame
                    {
                        var r = (RECT)Marshal.PtrToStructure(m.LParam, typeof(RECT));
                        var edge = Math.Max(4, Px(_t, 4));
                        r.Left -= edge; r.Right += edge; r.Bottom += edge; r.Top -= 1;
                        Marshal.StructureToPtr(r, m.LParam, false);
                    }
                    return;
                }
                base.WndProc(ref m);
                if (m.Msg == WM_PAINT)
                    using (var g = Graphics.FromHwnd(Handle)) PaintStrip(_t, g);
                else if (m.Msg == WM_PRINT && m.WParam != IntPtr.Zero)
                    using (var g = Graphics.FromHdc(m.WParam)) PaintStrip(_t, g);
            }
        }

        private static void PaintStrip(TabControl t, Graphics g)
        {
            if (t.TabCount == 0) return;
            var bottom = t.GetTabRect(0).Bottom + Px(t, 2);
            using (var page = new SolidBrush(Tokens.Page)) g.FillRectangle(page, 0, 0, t.Width, bottom);
            using (var line = new Pen(Tokens.Line)) g.DrawLine(line, 0, bottom - 1, t.Width, bottom - 1);
            var bar = Px(t, Tokens.AccentBar);
            for (var i = 0; i < t.TabCount; i++)
            {
                var r = t.GetTabRect(i);
                var selected = i == t.SelectedIndex;
                TextRenderer.DrawText(g, t.TabPages[i].Text, selected ? UiTheme.Font(Tokens.BodyStrong, t) : Body(t), r, selected ? Tokens.Text : Tokens.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);   // "&" is text, not a mnemonic
                if (selected)
                    using (var amber = new SolidBrush(Tokens.Amber))   // U1: amber accent under the current tab
                        g.FillRectangle(amber, r.X + Px(t, Tokens.S2), bottom - bar, r.Width - Px(t, Tokens.S4), bar);
            }
        }
    }
}
