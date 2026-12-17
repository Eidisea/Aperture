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
    /// <summary>Five clickable stars on a Panel (Tag "stars"): the satisfaction rating in Log interaction.</summary>
    public static class StarRating
    {
        // ---------------- Rating: five stars (Tag "stars" on a Panel) ----------------
        private sealed class StarState { public int Value; public int Hover; public event Action Changed; public void Raise() => Changed?.Invoke(); }
        private static readonly ConditionalWeakTable<Control, StarState> Stars = new ConditionalWeakTable<Control, StarState>();

        internal static void StyleStars(Control c)
        {
            c.BackColor = Color.Transparent;
            c.Height = Px(c, Tokens.Star + 4);
            c.Cursor = Cursors.Hand;
            DoubleBuffer(c);
            if (!FirstTime(c, "stars")) return;
            var st = Stars.GetOrCreateValue(c);
            int starAt(int x) => Math.Max(0, Math.Min(5, x / Math.Max(1, Px(c, Tokens.Star + Tokens.StarGap)) + 1));
            c.MouseMove += (s, e) => { var v = e.X <= Px(c, 5 * (Tokens.Star + Tokens.StarGap)) ? starAt(e.X) : 0; if (v != st.Hover) { st.Hover = v; c.Invalidate(); } };
            c.MouseLeave += (s, e) => { st.Hover = 0; c.Invalidate(); };
            c.MouseClick += (s, e) => { var v = starAt(e.X); if (e.X <= Px(c, 5 * (Tokens.Star + Tokens.StarGap))) { st.Value = v; st.Raise(); c.Invalidate(); } };
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                var shown = st.Hover > 0 ? st.Hover : st.Value;
                int size = Px(c, Tokens.Star), gap = Px(c, Tokens.StarGap);
                for (var i = 0; i < 5; i++)
                    using (var path = StarPath(new RectangleF(i * (size + gap) + 1, 1, size, size)))
                    {
                        if (i < shown) using (var fill = new SolidBrush(Tokens.Amber)) g.FillPath(fill, path);
                        using (var pen = new Pen(i < shown ? Tokens.Amber : Tokens.LineStrong, Math.Max(1.2f, Px(c, 1.4f))) { LineJoin = LineJoin.Round })
                            g.DrawPath(pen, path);
                    }
            };
        }

        private static GraphicsPath StarPath(RectangleF r)
        {
            var points = new PointF[10];
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2 + r.Height * 0.04f, outer = r.Width / 2, inner = outer * 0.45f;
            for (var i = 0; i < 10; i++)
            {
                var angle = -Math.PI / 2 + i * Math.PI / 5;
                var rad = i % 2 == 0 ? outer : inner;
                points[i] = new PointF(cx + (float)(Math.Cos(angle) * rad), cy + (float)(Math.Sin(angle) * rad));
            }
            var path = new GraphicsPath();
            path.AddPolygon(points);
            return path;
        }

        /// <summary>The rating chosen in a stars control (0 = none yet).</summary>
        public static int GetStars(Control c) => Stars.TryGetValue(c, out var st) ? st.Value : 0;

        public static void SetStars(Control c, int value)
        {
            Stars.GetOrCreateValue(c).Value = Math.Max(0, Math.Min(5, value));
            c.Invalidate();
        }

        /// <summary>Runs when the person clicks a star.</summary>
        public static void OnStarsChanged(Control c, Action changed) => Stars.GetOrCreateValue(c).Changed += changed;
    }
}
