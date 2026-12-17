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
    /// <summary>UiTheme, part 2: icons, rounded shapes, cards and KPI tiles, the one button painter, check boxes and the password reveal.</summary>
    public static partial class UiTheme
    {
        // =====================================================================================
        // Icons (Icons): SVG path data drawn with GDI+ at any DPI
        // =====================================================================================
        private static readonly Dictionary<string, GraphicsPath> IconPaths = new Dictionary<string, GraphicsPath>();

        /// <summary>Draws an icon into area (its box scaled to fit) in the stroke color; accent parts in accent.</summary>
        public static void DrawIcon(Graphics g, IconToken icon, RectangleF area, Color stroke, Color? accent = null)
        {
            if (icon == null || area.Width <= 0) return;
            Hq(g);
            var scale = Math.Min(area.Width, area.Height) / icon.Box;
            var state = g.Save();
            g.TranslateTransform(area.X + (area.Width - icon.Box * scale) / 2f, area.Y + (area.Height - icon.Box * scale) / 2f);
            g.ScaleTransform(scale, scale);
            foreach (var part in icon.Parts)
            {
                var path = PathOf(part.Path);
                var color = part.Accent ? (accent ?? stroke) : stroke;
                if (part.Filled)
                    using (var fill = new SolidBrush(color)) g.FillPath(fill, path);
                else
                    using (var pen = new Pen(color, part.Stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                        g.DrawPath(pen, path);
            }
            g.Restore(state);
        }

        private static GraphicsPath PathOf(string data)
        {
            if (IconPaths.TryGetValue(data, out var path)) return path;
            path = ParseSvgPath(data);
            IconPaths[data] = path;
            return path;
        }

        /// <summary>SVG path syntax: M L H V C S A Z, absolute and relative, implicit repeats.</summary>
        private static GraphicsPath ParseSvgPath(string d)
        {
            var tokens = System.Text.RegularExpressions.Regex.Matches(d, @"[MmLlHhVvCcSsAaZz]|-?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?")
                .Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).ToList();
            var path = new GraphicsPath();
            var i = 0;
            char cmd = 'M';
            PointF cur = PointF.Empty, start = PointF.Empty, lastCtrl = PointF.Empty;
            var prevCubic = false;
            float num() => float.Parse(tokens[i++], System.Globalization.CultureInfo.InvariantCulture);
            bool isNum() => i < tokens.Count && !char.IsLetter(tokens[i][0]);
            while (i < tokens.Count)
            {
                if (char.IsLetter(tokens[i][0])) cmd = tokens[i++][0];
                var rel = char.IsLower(cmd);
                var o = rel ? cur : PointF.Empty;
                switch (char.ToUpperInvariant(cmd))
                {
                    case 'M':
                        cur = new PointF(o.X + num(), o.Y + num());
                        start = cur;
                        path.StartFigure();
                        cmd = rel ? 'l' : 'L';   // further pairs are lines
                        prevCubic = false;
                        break;
                    case 'L':
                    {
                        var to = new PointF(o.X + num(), o.Y + num());
                        path.AddLine(cur, to); cur = to; prevCubic = false;
                        break;
                    }
                    case 'H':
                    {
                        var to = new PointF((rel ? cur.X : 0) + num(), cur.Y);
                        path.AddLine(cur, to); cur = to; prevCubic = false;
                        break;
                    }
                    case 'V':
                    {
                        var to = new PointF(cur.X, (rel ? cur.Y : 0) + num());
                        path.AddLine(cur, to); cur = to; prevCubic = false;
                        break;
                    }
                    case 'C':
                    {
                        var c1 = new PointF(o.X + num(), o.Y + num());
                        var c2 = new PointF(o.X + num(), o.Y + num());
                        var to = new PointF(o.X + num(), o.Y + num());
                        path.AddBezier(cur, c1, c2, to); lastCtrl = c2; cur = to; prevCubic = true;
                        break;
                    }
                    case 'S':
                    {
                        var c1 = prevCubic ? new PointF(2 * cur.X - lastCtrl.X, 2 * cur.Y - lastCtrl.Y) : cur;
                        var c2 = new PointF(o.X + num(), o.Y + num());
                        var to = new PointF(o.X + num(), o.Y + num());
                        path.AddBezier(cur, c1, c2, to); lastCtrl = c2; cur = to; prevCubic = true;
                        break;
                    }
                    case 'A':
                    {
                        float rx = num(), ry = num(); num(); var large = num() != 0; var sweep = num() != 0;
                        var to = new PointF(o.X + num(), o.Y + num());
                        AddSvgArc(path, cur, to, rx, ry, large, sweep);
                        cur = to; prevCubic = false;
                        break;
                    }
                    case 'Z':
                        path.CloseFigure(); cur = start; prevCubic = false;
                        break;
                    default:
                        i++;
                        break;
                }
                if (char.ToUpperInvariant(cmd) == 'Z' && isNum()) cmd = 'L';
            }
            return path;
        }

        /// <summary>An SVG arc (no rotation, which is all the icons use) as a GDI+ arc.</summary>
        private static void AddSvgArc(GraphicsPath path, PointF p0, PointF p1, float rx, float ry, bool large, bool sweep)
        {
            if (rx == 0 || ry == 0) { path.AddLine(p0, p1); return; }
            rx = Math.Abs(rx); ry = Math.Abs(ry);
            double dx = (p0.X - p1.X) / 2.0, dy = (p0.Y - p1.Y) / 2.0;
            var lambda = dx * dx / (rx * rx) + dy * dy / (ry * ry);
            if (lambda > 1) { rx *= (float)Math.Sqrt(lambda); ry *= (float)Math.Sqrt(lambda); }
            var num = rx * rx * ry * ry - rx * rx * dy * dy - ry * ry * dx * dx;
            var den = rx * rx * dy * dy + ry * ry * dx * dx;
            var coef = (large == sweep ? -1 : 1) * Math.Sqrt(Math.Max(0, num / den));
            var cxp = coef * rx * dy / ry;
            var cyp = coef * -ry * dx / rx;
            var cx = cxp + (p0.X + p1.X) / 2.0;
            var cy = cyp + (p0.Y + p1.Y) / 2.0;
            double angle(double ux, double uy) => Math.Atan2(uy, ux) * 180 / Math.PI;
            var start = angle((p0.X - cx) / rx, (p0.Y - cy) / ry);
            var end = angle((p1.X - cx) / rx, (p1.Y - cy) / ry);
            var delta = end - start;
            if (sweep && delta < 0) delta += 360;
            if (!sweep && delta > 0) delta -= 360;
            path.AddArc((float)(cx - rx), (float)(cy - ry), rx * 2, ry * 2, (float)start, (float)delta);
        }

        /// <summary>
        /// Spacing between panels laid out in a TableLayoutPanel (KPI rows, entry + history, login split):
        /// a gap after every column but the last (and, for cards, below every row but the last), none on the outer edges, so cards line up with the gutter.
        /// </summary>
        private static void SetCellGap(Control c, TableLayoutPanel cells, string role)
        {
            if (c.GetType() != typeof(Panel)) return;   // plain panels only; field rows keep their own spacing
            var gap = role == "kpi" ? Tokens.S3 : role == "card" ? Tokens.S3 : 0;   // 12 px between cards (compact scale)
            var col = cells.GetColumn(c);
            var last = col + cells.GetColumnSpan(c) >= cells.ColumnCount;
            // cards stacked in rows (the dashboard's graphs) get the same gap below as beside, except in the last row
            var lastRow = cells.GetRow(c) + cells.GetRowSpan(c) >= cells.RowCount;
            var below = role == "kpi" ? Tokens.S3 : role == "card" && !lastRow ? gap : 0;
            c.Margin = Pad(c, 0, 0, last ? 0 : gap, below);
        }

        internal static bool IsOnDark(Control c)
        {
            for (var p = c.Parent; p != null; p = p.Parent)
            {
                var r = RoleOf(p);
                if (r == "user-card" || r == "brand") return true;
                if (r == "card" || r == "surface" || r == "signin" || p is Form || p is UserControl) return false;
            }
            return false;
        }

        internal static void DoubleBuffer(Control c) =>
            typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(c, true, null);

        // =====================================================================================
        // Geometry helpers
        // =====================================================================================
        public static GraphicsPath Rounded(Rectangle r, int radius) => Rounded((RectangleF)r, radius);

        /// <summary>
        /// A 1 px outline drawn with PixelOffsetMode.HighQuality must sit on half pixels to stay one pixel
        /// wide (whole-pixel coordinates would smear it over two pixels). Fills keep whole pixels.
        /// </summary>
        internal static RectangleF Half(Rectangle r) => new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width, r.Height);

        public static GraphicsPath Rounded(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            var d = Math.Max(1f, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        internal static Color ParentBack(Control c)
        {
            for (var p = c.Parent; p != null; p = p.Parent)
                if (p.BackColor != Color.Transparent) return p.BackColor;
            return Tokens.Page;
        }

        // =====================================================================================
        // Cards, KPI tiles, brand panel, badge
        // =====================================================================================
        private static void StyleCard(Control c)
        {
            c.BackColor = Tokens.Surface;
            c.ForeColor = Tokens.Text;
            // Inner padding only for docked content (a grid, a pager). Changing Padding makes Windows Forms
            // re-anchor absolutely placed children, which would push a form's labels onto its fields.
            if (c.Controls.Cast<Control>().Any(x => x.Dock != DockStyle.None)) c.Padding = Pad(c, Tokens.S3, Tokens.S3, Tokens.S3, Tokens.S3);
            DoubleBuffer(c);
            if (!FirstTime(c, "card")) return;
            c.Paint += (s, e) => PaintRoundedFrame(c, e.Graphics, Px(c, Tokens.RCard), Tokens.Line);
            c.Resize += (s, e) => c.Invalidate();
        }

        internal static void PaintRoundedFrame(Control c, Graphics g, int radius, Color border)
        {
            Hq(g);
            var rect = new Rectangle(0, 0, c.Width - 1, c.Height - 1);
            using (var path = Rounded(Half(rect), radius))
            using (var outside = new Region(new Rectangle(0, 0, c.Width, c.Height)))
            using (var parent = new SolidBrush(ParentBack(c)))
            using (var pen = new Pen(border))
            {
                outside.Exclude(path);
                g.FillRegion(parent, outside);   // corners show the page behind the card
                g.DrawPath(pen, path);
            }
        }

        private static void StyleKpi(Control c)
        {
            StyleCard(c);
            foreach (var l in c.Controls.OfType<Label>())
            {
                var isValue = l.Name.EndsWith("Value", StringComparison.OrdinalIgnoreCase);
                l.Font = isValue ? Font(Tokens.Kpi, l) : Font(Tokens.Caption, l);   // "Customers" over "45"
                l.ForeColor = isValue ? Tokens.Text : Tokens.Muted;
                l.BackColor = Color.Transparent;
            }
        }

        /// <summary>
        /// Login brand panel: espresso, and ONE ring (220 px, 22 px EspressoRaised stroke) partly off the
        /// bottom-right corner with the 16 px amber dot sitting on the ring's stroke. The mark and the
        /// texts are designer controls (picMark "mark", lblProduct "field", headline "title", tagline "subtitle").
        /// </summary>
        private static void StyleBrand(Panel p)
        {
            p.BackColor = Tokens.Espresso;
            p.ForeColor = Tokens.OnDark;
            // no Padding here: it would re-anchor the designer's labels (see StyleCard)
            DoubleBuffer(p);
            if (!FirstTime(p, "brand")) return;
            p.Resize += (s, e) => p.Invalidate();
            p.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                // the large faint mark, partly off the bottom-right corner (UI Guide .bigmark)
                var size = Px(p, Tokens.BigMark);
                var box = new Rectangle(p.Width - size + Px(p, Tokens.BigMarkOffsetX), p.Height - size + Px(p, Tokens.BigMarkOffsetY), size, size);
                DrawMark(g, box, Tokens.BigMarkStroke, Tokens.BigMarkDot);
            };
        }

        private static readonly ConditionalWeakTable<Control, object> UserCards = new ConditionalWeakTable<Control, object>();

        /// <summary>
        /// The sidebar footer (name, store and branch, role · plan badge) on a raised rounded card.
        /// It is the bottom-docked panel of the sidebar that holds the badge.
        /// </summary>
        private static void StyleUserCard(Panel p)
        {
            if (p == null) return;
            p.BackColor = Tokens.Espresso;
            DoubleBuffer(p);
            if (!FirstTime(p, "usercard")) return;
            UserCards.Add(p, Marker);
            p.Paint += (s, e) =>
            {
                var labels = p.Controls.OfType<Label>().Where(l => l.Visible).ToList();
                if (labels.Count == 0) return;
                var g = e.Graphics;
                Hq(g);
                var pad = Px(p, Tokens.S3);
                var top = labels.Min(l => l.Top) - pad;
                var bottom = labels.Max(l => l.Bottom) + pad;
                var card = new Rectangle(Px(p, Tokens.S2), Math.Max(0, top), p.Width - Px(p, Tokens.S2) * 2, bottom - Math.Max(0, top));
                using (var path = Rounded(card, Px(p, Tokens.RCard)))
                using (var fill = new SolidBrush(Tokens.EspressoRaised)) g.FillPath(fill, path);
            };
        }

        private static void StyleBadge(Label l)
        {
            l.Font = Font(Tokens.Caption, l);
            l.ForeColor = Tokens.Espresso;
            l.BackColor = Tokens.Amber;
            l.Padding = Pad(l, Tokens.S2, 2, Tokens.S2, 2);
            if (!FirstTime(l, "badge")) return;
            l.Paint += (s, e) =>   // a rounded pill instead of the label's square background
            {
                var g = e.Graphics;
                g.Clear(ParentBack(l));
                Hq(g);
                using (var path = Rounded(new Rectangle(0, 0, l.Width - 1, l.Height - 1), l.Height / 2))
                using (var fill = new SolidBrush(l.BackColor)) g.FillPath(fill, path);
                TextRenderer.DrawText(g, l.Text, l.Font, l.ClientRectangle, l.ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            };
        }

        // =====================================================================================
        // Buttons (primary / secondary / ghost / danger), nav, chips — one painter
        // =====================================================================================
        internal sealed class ButtonLook
        {
            public Color Back, Fore, Border, HoverBack, PressedBack;
            public int Radius = Tokens.RControl;   // logical px
            public bool Hover, Pressed;
        }

        internal static readonly ConditionalWeakTable<ButtonBase, ButtonLook> Looks = new ConditionalWeakTable<ButtonBase, ButtonLook>();

        private static ButtonLook LookFor(string role)
        {
            switch (role)
            {
                case "primary": return new ButtonLook { Back = Tokens.Graphite, Fore = Tokens.OnGraphite, Border = Tokens.Graphite, HoverBack = Tokens.GraphiteHover, PressedBack = Tokens.GraphitePressed };   // U1: graphite, was amber
                case "ghost": return new ButtonLook { Back = Color.Empty, Fore = Tokens.Text, Border = Color.Empty, HoverBack = Tokens.Tile, PressedBack = Tokens.Line };
                case "current": return new ButtonLook { Back = Tokens.Espresso, Fore = Tokens.OnDark, Border = Tokens.Espresso, HoverBack = Tokens.EspressoRaised, PressedBack = Tokens.EspressoRaised };
                case "danger": return new ButtonLook { Back = Tokens.Surface, Fore = Tokens.Danger, Border = Tokens.Danger, HoverBack = Tokens.Bad.Back, PressedBack = Tokens.Bad.Back };
                default: return new ButtonLook { Back = Tokens.Surface, Fore = Tokens.Text, Border = Tokens.ControlEdge, HoverBack = Tokens.RowHover, PressedBack = Tokens.NavActive };
            }
        }

        internal static void StyleButton(ButtonBase b, string role)
        {
            var look = LookFor(role);
            var signin = Context(b) == "signin";
            if (signin) look.Radius = Tokens.RInputLarge;
            if (Looks.TryGetValue(b, out var old)) { look.Hover = old.Hover; look.Pressed = old.Pressed; }
            Looks.Remove(b);
            Looks.Add(b, look);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Font = signin && role == "primary" ? Font(Tokens.ButtonLarge, b)
                   : role == "primary" || role == "danger" || role == "current" ? Font(Tokens.BodyStrong, b) : Body(b);
            b.ForeColor = look.Fore;
            b.Cursor = Cursors.Hand;
            if (b is Button btn) btn.UseVisualStyleBackColor = false;
            AttachButtonPainter(b);
        }

        internal static void AttachButtonPainter(ButtonBase b)
        {
            DoubleBuffer(b);
            if (!FirstTime(b, "paint")) return;
            b.MouseEnter += (s, e) => { if (Looks.TryGetValue(b, out var l)) { l.Hover = true; b.Invalidate(); } };
            b.MouseLeave += (s, e) => { if (Looks.TryGetValue(b, out var l)) { l.Hover = l.Pressed = false; b.Invalidate(); } };
            b.MouseDown += (s, e) => { if (Looks.TryGetValue(b, out var l)) { l.Pressed = true; b.Invalidate(); } };
            b.MouseUp += (s, e) => { if (Looks.TryGetValue(b, out var l)) { l.Pressed = false; b.Invalidate(); } };
            b.EnabledChanged += (s, e) => b.Invalidate();
            b.GotFocus += (s, e) => b.Invalidate();
            b.LostFocus += (s, e) => b.Invalidate();
            b.Paint += (s, e) => PaintButton(b, e.Graphics);
        }

        private static void PaintButton(ButtonBase b, Graphics g)
        {
            if (!Looks.TryGetValue(b, out var look)) return;
            var parentBack = ParentBack(b);
            g.Clear(parentBack);
            Hq(g);
            var rect = new Rectangle(0, 0, b.Width - 1, b.Height - 1);
            var radius = Px(b, look.Radius);
            var back = look.Back.IsEmpty ? parentBack : look.Back;
            if (b.Enabled && look.Pressed) back = look.PressedBack.IsEmpty ? look.HoverBack : look.PressedBack;
            else if (b.Enabled && look.Hover) back = look.HoverBack;
            var fore = b.Enabled ? look.Fore : Tokens.Muted;
            if (!b.Enabled && look.Back == Tokens.Graphite) back = Tokens.Tile;
            using (var path = Rounded(Half(rect), radius))
            {
                using (var brush = new SolidBrush(back)) g.FillPath(brush, path);
                if (!look.Border.IsEmpty)
                    using (var pen = new Pen(b.Enabled ? look.Border : Tokens.Line)) g.DrawPath(pen, path);
                if (b.Focused && b.ShowFocusCuesSafe())
                {
                    var inset = Px(b, 2);
                    using (var pen = new Pen(look.Back == Tokens.Graphite ? Tokens.OnGraphite : Tokens.FocusRingColor, Px(b, Tokens.FocusEdge)))   // a ring that shows on graphite too
                    using (var inner = Rounded(Half(Rectangle.Inflate(rect, -inset, -inset)), Math.Max(1, radius - inset))) g.DrawPath(pen, inner);
                }
            }
            if (CloseButtons.TryGetValue(b, out _))
            {
                var arm = Px(b, 5);
                float cx = rect.X + rect.Width / 2f, cy = rect.Y + rect.Height / 2f;
                using (var pen = new Pen(b.Enabled ? Tokens.Muted : Tokens.Line, Math.Max(1.5f, Px(b, 1.5f))) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawLine(pen, cx - arm, cy - arm, cx + arm, cy + arm);
                    g.DrawLine(pen, cx - arm, cy + arm, cx + arm, cy - arm);
                }
                return;
            }
            TextRenderer.DrawText(g, b.Text, b.Font, rect, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private static readonly ConditionalWeakTable<ButtonBase, object> CloseButtons = new ConditionalWeakTable<ButtonBase, object>();

        /// <summary>Keyboard focus cues only (a mouse click does not draw the ring).</summary>
        internal static bool ShowFocusCuesSafe(this Control c)
        {
            var p = typeof(Control).GetProperty("ShowFocusCues", BindingFlags.Instance | BindingFlags.NonPublic);
            return p == null || (bool)p.GetValue(c, null);
        }

        // ---------------- Sidebar nav ----------------
        internal static readonly ConditionalWeakTable<Button, object> CurrentNav = new ConditionalWeakTable<Button, object>();

        private static void StyleNav(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Tokens.Espresso;
            b.FlatAppearance.MouseDownBackColor = Tokens.Espresso;
            b.BackColor = Tokens.Espresso;
            b.ForeColor = Tokens.OnDark;
            b.Font = Body(b);
            b.TextAlign = ContentAlignment.MiddleLeft;
            b.Height = Px(b, Tokens.HRow);   // nav rows are created in code; the shell sets their width
            b.Margin = Padding.Empty;
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
            if (!FirstTime(b, "nav")) return;
            b.MouseEnter += (s, e) => b.Invalidate();
            b.MouseLeave += (s, e) => b.Invalidate();
            b.Paint += (s, e) => PaintNav(b, e.Graphics);
        }

        /// <summary>A sidebar row: the current one is a raised rounded pill inset from the edges with an amber edge.</summary>
        private static void PaintNav(Button b, Graphics g)
        {
            g.Clear(Tokens.Espresso);
            Hq(g);
            var current = CurrentNav.TryGetValue(b, out _);
            var hover = b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
            var inset = Px(b, Tokens.S3);
            var pill = new Rectangle(inset, Px(b, 2), b.Width - inset * 2, b.Height - Px(b, 4));
            if (current || hover)
                using (var path = Rounded(pill, Px(b, Tokens.RControl + 2)))
                using (var fill = new SolidBrush(Tokens.EspressoRaised)) g.FillPath(fill, path);
            if (current)
                using (var amber = new SolidBrush(Tokens.Graphite))
                using (var path = Rounded(new Rectangle(pill.X, pill.Y + Px(b, 6), Px(b, Tokens.AccentBar), pill.Height - Px(b, 12)), Px(b, 1)))
                    g.FillPath(amber, path);
            var textX = inset + Px(b, Tokens.S3);
            var right = b.Width - inset - Px(b, Tokens.S3);
            if (NavBadges.TryGetValue(b, out var badge) && !string.IsNullOrEmpty(badge.Text))
            {
                var font = Font(Tokens.Caption, b);
                var w = TextRenderer.MeasureText(badge.Text, font).Width;
                TextRenderer.DrawText(g, badge.Text, font, new Rectangle(right - w, 0, w, b.Height), Tokens.OnDarkMuted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                right -= w + Px(b, Tokens.S2);
            }
            TextRenderer.DrawText(g, b.Text, b.Font, new Rectangle(textX, 0, Math.Max(0, right - textX), b.Height), Tokens.OnDark,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        /// <summary>A sidebar group heading ("CUSTOMERS"): small caps on espresso.</summary>
        private static void StyleNavGroup(Label l)
        {
            l.Font = Font(Tokens.Section, l);
            l.ForeColor = Tokens.OnDarkMuted;
            l.BackColor = Color.Transparent;
            l.TextAlign = ContentAlignment.BottomLeft;
            l.Height = Px(l, Tokens.HNavGroup);
            l.Margin = Pad(l, Tokens.S3 * 2, Tokens.S2, 0, Tokens.S1);   // lines up with the nav text
            FirstTime(l, "group");   // sentence case since U1
        }

        internal sealed class NavBadge { public string Text; }
        internal static readonly ConditionalWeakTable<Button, NavBadge> NavBadges = new ConditionalWeakTable<Button, NavBadge>();

        /// <summary>A small count on a sidebar item, e.g. "Customers 45". Null or empty hides it.</summary>
        public static void SetNavBadge(Button nav, string text)
        {
            if (nav == null) return;
            NavBadges.GetOrCreateValue(nav).Text = text;
            nav.Invalidate();
        }

        /// <summary>Marks the current sidebar button: raised fill and amber left bar.</summary>
        public static void SetCurrentNav(Button current)
        {
            if (current == null) return;
            var root = current.FindForm() ?? (Control)current.Parent;
            if (root == null) return;
            foreach (var b in AllUnder(root).OfType<Button>().Where(x => RoleOf(x) == "nav" || RoleOf(x) == "nav-tile" || RoleOf(x) == "nav-pill" || RoleOf(x) == "nav-row"))
            {
                CurrentNav.Remove(b);
                b.Invalidate();
            }
            CurrentNav.Add(current, Marker);
            current.Invalidate();
        }

        // =====================================================================================
        // Check boxes and plain radio buttons: painted (rounded box, amber check), never the classic glyph
        // =====================================================================================
        private static void StyleCheck(ButtonBase b)
        {
            b.Font = Body(b);
            b.ForeColor = IsOnDark(b) ? Tokens.OnDarkMuted : Tokens.Text;
            b.BackColor = Color.Transparent;
            b.Cursor = Cursors.Hand;
            // room for the painted 16 px box (the native glyph is 13 px), so AutoSize stays right
            b.Padding = Pad(b, 0, 0, Tokens.S3, 0);
            DoubleBuffer(b);
            if (!FirstTime(b, "check")) return;
            b.MouseEnter += (s, e) => b.Invalidate();
            b.MouseLeave += (s, e) => b.Invalidate();
            b.Paint += (s, e) => PaintCheck(b, e.Graphics);
        }

        private static void PaintCheck(ButtonBase b, Graphics g)
        {
            g.Clear(ParentBack(b));
            Hq(g);
            var on = b is CheckBox cb ? cb.Checked : b is RadioButton rb && rb.Checked;
            var size = Px(b, Tokens.Check);
            var box = new Rectangle(0, (b.Height - size) / 2, size - 1, size - 1);
            var hover = b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
            if (b is RadioButton)
            {
                using (var fill = new SolidBrush(Tokens.Surface)) g.FillEllipse(fill, box);
                using (var pen = new Pen(on || hover ? Tokens.Graphite : Tokens.InputBorder, Math.Max(1, Px(b, 1)))) g.DrawEllipse(pen, Half(box));
                if (on)
                {
                    var dot = Rectangle.Inflate(box, -size / 4, -size / 4);
                    using (var amber = new SolidBrush(Tokens.Graphite)) g.FillEllipse(amber, dot);
                }
            }
            else
            {
                using (var path = Rounded(Half(box), Px(b, 4)))
                {
                    using (var fill = new SolidBrush(on ? Tokens.Graphite : Tokens.Surface)) g.FillPath(fill, path);
                    using (var pen = new Pen(on ? Tokens.Graphite : hover ? Tokens.Muted : Tokens.InputBorder, Math.Max(1, Px(b, 1)))) g.DrawPath(pen, path);
                }
                if (on)
                    using (var pen = new Pen(Tokens.OnGraphite, Math.Max(1.5f, size / 8f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                        g.DrawLines(pen, new[]
                        {
                            new PointF(box.X + size * 0.25f, box.Y + size * 0.52f),
                            new PointF(box.X + size * 0.43f, box.Y + size * 0.70f),
                            new PointF(box.X + size * 0.76f, box.Y + size * 0.32f)
                        });
            }
            if (b.Focused && b.ShowFocusCuesSafe())
                using (var ring = new Pen(Tokens.FocusRingColor, Px(b, Tokens.FocusEdge))) g.DrawRectangle(ring, Rectangle.Inflate(box, Px(b, 2), Px(b, 2)));
            var textRect = new Rectangle(size + Px(b, Tokens.S2), 0, Math.Max(0, b.Width - size - Px(b, Tokens.S2)), b.Height);
            TextRenderer.DrawText(g, b.Text, b.Font, textRect, b.Enabled ? b.ForeColor : Tokens.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        // =====================================================================================
        // Reveal (Tag "reveal"): an eye button inside a password box that shows or hides it
        // =====================================================================================
        private static readonly ConditionalWeakTable<Button, TextBox> RevealTargets = new ConditionalWeakTable<Button, TextBox>();

        private static void StyleReveal(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Tokens.Surface;
            b.FlatAppearance.MouseDownBackColor = Tokens.Surface;
            b.UseVisualStyleBackColor = false;
            b.BackColor = Tokens.Surface;
            b.Text = "";
            b.Cursor = Cursors.Hand;
            DoubleBuffer(b);
            if (!FirstTime(b, "reveal")) return;
            // the eye sits inside the frame the parent paints round the box: no taller than the box itself, centred on
            // it, so its background never covers the frame's border (it used to clip the bottom-right corner)
            void fit()
            {
                var box = RevealTarget(b);
                if (box == null) return;
                var h = Math.Min(b.Height, box.Height);
                var top = box.Top + (box.Height - h) / 2;
                if (b.Top == top && b.Height == h) return;
                b.SetBounds(b.Left, top, b.Width, h);
                b.Parent?.Invalidate();
            }
            b.HandleCreated += (s, e) => fit();
            b.ParentChanged += (s, e) => fit();
            b.VisibleChanged += (s, e) => { if (b.Visible) fit(); };
            if (b.IsHandleCreated) fit();
            b.MouseEnter += (s, e) => b.Invalidate();
            b.MouseLeave += (s, e) => b.Invalidate();
            b.Paint += (s, e) => PaintEye(b, e.Graphics);
            b.Click += (s, e) =>
            {
                var tb = RevealTarget(b);
                if (tb == null) return;
                SetMasked(tb, tb.PasswordChar == '\0');
                b.AccessibleName = tb.PasswordChar != '\0' ? "Show password" : "Hide password";
                b.Invalidate();
                tb.Focus();
                tb.SelectionStart = tb.TextLength;
            };
        }

        /// <summary>The password box this eye belongs to: the text box beside it on the same row.</summary>
        private static TextBox RevealTarget(Button b)
        {
            if (RevealTargets.TryGetValue(b, out var known)) return known;
            var mid = b.Top + b.Height / 2;
            var tb = b.Parent?.Controls.OfType<TextBox>()
                .Where(t => mid >= t.Top - b.Height && mid <= t.Bottom + b.Height)
                .OrderByDescending(t => t.UseSystemPasswordChar || t.PasswordChar != '\0')
                .ThenBy(t => Math.Abs(t.Top + t.Height / 2 - mid)).FirstOrDefault();
            if (tb != null) RevealTargets.Add(b, tb);
            return tb;
        }

        private static void PaintEye(Button b, Graphics g)
        {
            g.Clear(Tokens.Surface);
            Hq(g);
            var tb = RevealTarget(b);
            var hidden = tb == null || tb.UseSystemPasswordChar || tb.PasswordChar != '\0';
            var hover = b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
            var w = Px(b, 18f); var h = Px(b, 12f);
            var x = (b.Width - w) / 2f; var y = (b.Height - h) / 2f;
            using (var pen = new Pen(hover ? Tokens.Text : Tokens.Muted, Math.Max(1.4f, Px(b, 1.6f))) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var eye = new GraphicsPath())
            {
                eye.AddBezier(x, y + h / 2f, x + w * 0.25f, y - h * 0.15f, x + w * 0.75f, y - h * 0.15f, x + w, y + h / 2f);
                eye.AddBezier(x + w, y + h / 2f, x + w * 0.75f, y + h * 1.15f, x + w * 0.25f, y + h * 1.15f, x, y + h / 2f);
                g.DrawPath(pen, eye);
                var pupil = h * 0.42f;
                g.DrawEllipse(pen, x + w / 2f - pupil / 2f, y + h / 2f - pupil / 2f, pupil, pupil);
                if (!hidden) g.DrawLine(pen, x + w * 0.1f, y + h * 1.05f, x + w * 0.9f, y - h * 0.05f);   // slashed: text is visible
            }
        }
    }
}
