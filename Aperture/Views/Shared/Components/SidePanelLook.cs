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
    /// <summary>The side panel's frame (Tag "sidepanel"), the veil behind it and its slide-in.</summary>
    public static class SidePanelLook
    {
        // =====================================================================================
        // Side panel (SidePanelBase): Tag "sidepanel" with "panel-header", "panel-body" and "panel-footer";
        // the veil behind it and the slide-in
        // =====================================================================================
        internal static void StyleSidePanel(Control c)
        {
            c.BackColor = Tokens.Surface;
            c.ForeColor = Tokens.Text;
            c.Padding = new Padding(Math.Max(1, Px(c, 1)), 0, 0, 0);   // room for the 1 px left edge (its parts are docked)
            DoubleBuffer(c);
            if (!FirstTime(c, "sidepanel")) return;
            c.Paint += (s, e) => { using (var line = new SolidBrush(Tokens.Line)) e.Graphics.FillRectangle(line, 0, 0, Math.Max(1, Px(c, 1)), c.Height); };
        }

        internal static void StylePanelPart(Control c, Color back, bool lineAtTop)
        {
            c.BackColor = back;
            c.ForeColor = Tokens.Text;
            DoubleBuffer(c);
            if (!FirstTime(c, "panelpart")) return;
            c.Paint += (s, e) =>
            {
                using (var line = new SolidBrush(Tokens.Line)) e.Graphics.FillRectangle(line, 0, lineAtTop ? 0 : c.Height - 1, c.Width, 1);
            };
            c.Resize += (s, e) => c.Invalidate();
        }

        /// <summary>
        /// The 30 % espresso veil over the list behind a side panel. Child controls cannot be see-through in
        /// Windows Forms, so the veil shows a picture of the host taken as it opens, dimmed, with the panel's
        /// soft shadow on its right edge.
        /// </summary>
        private sealed class Veil : Control
        {
            private Bitmap _shot;
            private int _panelWidth;

            /// <summary>A wider or narrower panel took the place of the first one: the shadow moves to its edge.</summary>
            public int PanelWidth
            {
                get => _panelWidth;
                set { if (_panelWidth == value) return; _panelWidth = value; Invalidate(); }
            }

            public Veil(Control host, int panelWidth)
            {
                _panelWidth = panelWidth;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                         | ControlStyles.ResizeRedraw, true);
                var size = host.ClientSize;
                Bounds = new Rectangle(Point.Empty, size);
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                if (size.Width > 0 && size.Height > 0)
                {
                    _shot = new Bitmap(size.Width, size.Height);
                    try { host.DrawToBitmap(_shot, new Rectangle(Point.Empty, size)); }
                    catch (Exception) { _shot.Dispose(); _shot = null; }
                }
                // after a resize the picture no longer fits: show the plain page under the veil instead
                Resize += (s, e) => { if (_shot != null && _shot.Size != ClientSize) { _shot.Dispose(); _shot = null; } };
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                if (_shot != null) g.DrawImageUnscaled(_shot, 0, 0);
                else g.Clear(Tokens.Page);
                using (var veil = new SolidBrush(Tokens.Veil)) g.FillRectangle(veil, ClientRectangle);
                var shadow = Px(this, Tokens.PanelShadow);
                var r = new Rectangle(Width - _panelWidth - shadow, 0, shadow, Height);
                if (r.Width <= 0 || r.Height <= 0) return;
                using (var brush = new LinearGradientBrush(new Rectangle(r.X - 1, 0, r.Width + 2, r.Height),
                           Color.FromArgb(0, Tokens.Espresso), Color.FromArgb(46, Tokens.Espresso), LinearGradientMode.Horizontal))
                    g.FillRectangle(brush, r);   // rgba(26,20,16,.18), UI Guide .sp box-shadow
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) _shot?.Dispose();
                base.Dispose(disposing);
            }
        }

        /// <summary>Covers host with the veil; a side panel panelWidth wide then opens on top of it.</summary>
        public static Control ShowVeil(Control host, int panelWidth)
        {
            var veil = new Veil(host, panelWidth);
            host.Controls.Add(veil);
            veil.BringToFront();
            return veil;
        }

        /// <summary>Moves the veil's shadow to the edge of a panel of the given width (a 560 px panel switching to a 440 px one).</summary>
        public static void SetVeilPanelWidth(Control veil, int panelWidth)
        {
            if (veil is Veil v) v.PanelWidth = panelWidth;
        }

        /// <summary>Slides a control in from the right to targetLeft (ease-out, Tokens.SlideMs). No animation when Windows effects are off.</summary>
        public static void SlideIn(Control panel, int targetLeft, Action done = null)
        {
            if (!SystemInformation.UIEffectsEnabled) { panel.Left = targetLeft; done?.Invoke(); return; }
            var start = panel.Left;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var timer = new System.Windows.Forms.Timer { Interval = 10 };
            timer.Tick += (s, e) =>
            {
                if (panel.IsDisposed) { timer.Stop(); timer.Dispose(); return; }
                var t = Math.Min(1.0, clock.ElapsedMilliseconds / (double)Tokens.SlideMs);
                var eased = 1 - Math.Pow(1 - t, 3);
                panel.Left = start + (int)Math.Round((targetLeft - start) * eased);
                panel.Update();
                if (t < 1) return;
                timer.Stop();
                timer.Dispose();
                done?.Invoke();
            };
            timer.Start();
        }
    }
}
