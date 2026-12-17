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
    /// <summary>The light sidebar shell (UI Guide "Shell"): sidebar tiles and icons, shortcuts, badges, menus, the top bar and the bell.</summary>
    public static class NavShell
    {
        // =====================================================================================
        // Light sidebar shell (UI Guide "Shell"): sidebar, search, tiles, shortcuts, pills, cards, top bar
        // =====================================================================================
        internal enum NavKind { Tile, Shortcut, Pill, Row }   // Row: the U2 sidebar list

        private sealed class NavLook
        {
            public NavKind Kind;
            public IconToken Icon;
            public string Dot;      // shortcut dot: "bad", "warn" or null (grey)
            public string Count;    // shortcut count
            public bool Hover;
            public bool Compact;    // collapsed sidebar: the icon only
        }

        private static readonly ConditionalWeakTable<ButtonBase, NavLook> NavLooks = new ConditionalWeakTable<ButtonBase, NavLook>();

        private static NavLook NavLookOf(ButtonBase b)
        {
            if (!NavLooks.TryGetValue(b, out var look)) { look = new NavLook(); NavLooks.Add(b, look); }
            return look;
        }

        internal static void StyleSidebar(Control c)
        {
            c.BackColor = Tokens.SidebarLight;
            c.ForeColor = Tokens.Text;
            DoubleBuffer(c);
            if (!FirstTime(c, "lightsidebar")) return;
            c.Paint += (s, e) => { using (var line = new SolidBrush(Tokens.Line)) e.Graphics.FillRectangle(line, c.Width - 1, 0, 1, c.Height); };
            c.Resize += (s, e) => c.Invalidate();
        }

        /// <summary>Sets a tile's or pill's icon (Icons).</summary>
        public static void SetNavIcon(ButtonBase b, IconToken icon)
        {
            NavLookOf(b).Icon = icon;
            b.Invalidate();
        }

        /// <summary>Collapsed sidebar: a tile shows only its icon.</summary>
        public static void SetNavCompact(ButtonBase b, bool compact)
        {
            NavLookOf(b).Compact = compact;
            b.Invalidate();
        }

        /// <summary>
        /// A drop-down menu (the user card's Change password / Sign out) in the app's look: white, a thin
        /// border, Inter, and the hovered item in the tile color instead of the system blue.
        /// </summary>
        public static void StyleMenu(ToolStripDropDown menu, Control at)
        {
            menu.Font = Body(at);
            menu.BackColor = Tokens.Surface;
            menu.ForeColor = Tokens.Text;
            menu.Renderer = new ToolStripProfessionalRenderer(new MenuColors()) { RoundedEdges = false };
            menu.Padding = Pad(at, 0, Tokens.S1, 0, Tokens.S1);
            foreach (ToolStripItem item in menu.Items)
            {
                item.Padding = Pad(at, Tokens.S1, Tokens.S1, Tokens.S2, Tokens.S1);
                item.ForeColor = Tokens.Text;
            }
        }

        private sealed class MenuColors : ProfessionalColorTable
        {
            public override Color MenuBorder => Tokens.Line;
            public override Color MenuItemBorder => Tokens.Tile;
            public override Color MenuItemSelected => Tokens.Tile;
            public override Color MenuItemSelectedGradientBegin => Tokens.Tile;
            public override Color MenuItemSelectedGradientEnd => Tokens.Tile;
            public override Color ToolStripDropDownBackground => Tokens.Surface;
            public override Color ImageMarginGradientBegin => Tokens.Surface;
            public override Color ImageMarginGradientMiddle => Tokens.Surface;
            public override Color ImageMarginGradientEnd => Tokens.Surface;
            public override Color SeparatorDark => Tokens.Line;
            public override Color SeparatorLight => Tokens.Surface;
        }

        /// <summary>A shortcut row: its dot ("bad" red, "warn" amber, null grey) and its count.</summary>
        public static void SetShortcut(ButtonBase b, string dot, string count)
        {
            var look = NavLookOf(b);
            look.Dot = dot;
            look.Count = count;
            b.Invalidate();
        }

        internal static void StyleNavItem(ButtonBase b, NavKind kind)
        {
            NavLookOf(b).Kind = kind;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Cursor = Cursors.Hand;
            b.Font = Font(kind == NavKind.Tile ? Tokens.NavTile : Tokens.Body, b);
            if (b is Button btn) btn.UseVisualStyleBackColor = false;
            DoubleBuffer(b);
            if (!FirstTime(b, "navitem")) return;
            b.MouseEnter += (s, e) => { NavLookOf(b).Hover = true; b.Invalidate(); };
            b.MouseLeave += (s, e) => { NavLookOf(b).Hover = false; b.Invalidate(); };
            b.TextChanged += (s, e) => b.Invalidate();
            b.Paint += (s, e) => PaintNavItem(b, e.Graphics);
        }

        private static void PaintNavItem(ButtonBase b, Graphics g)
        {
            var look = NavLookOf(b);
            var current = b is Button cb && CurrentNav.TryGetValue(cb, out _);
            g.Clear(ParentBack(b));
            Hq(g);
            var rect = new Rectangle(0, 0, b.Width - 1, b.Height - 1);
            var focus = b.Focused && b.ShowFocusCuesSafe();
            switch (look.Kind)
            {
                case NavKind.Tile:
                {
                    var back = current ? Tokens.Espresso : look.Hover ? Tokens.Page : Tokens.Surface;
                    using (var path = Rounded(Half(rect), Px(b, Tokens.RCard)))
                    {
                        using (var fill = new SolidBrush(back)) g.FillPath(fill, path);
                        using (var pen = new Pen(current ? Tokens.Espresso : focus ? Tokens.FocusRingColor : Tokens.Line)) g.DrawPath(pen, path);
                    }
                    var icon = Px(b, Tokens.TileIcon);
                    if (look.Compact)   // collapsed sidebar: just the icon, centered
                    {
                        DrawIcon(g, look.Icon, new RectangleF((b.Width - icon) / 2f, (b.Height - icon) / 2f, icon, icon), current ? Tokens.Amber : Tokens.TextLabel);
                        break;
                    }
                    var top = Px(b, 11);
                    DrawIcon(g, look.Icon, new RectangleF((b.Width - icon) / 2f, top, icon, icon), current ? Tokens.Amber : Tokens.TextLabel);
                    var font = Font(current ? Tokens.ChipStrong : Tokens.NavTile, b);
                    var textTop = top + icon + Px(b, 5);
                    TextRenderer.DrawText(g, b.Text, font, new Rectangle(Px(b, 4), textTop, b.Width - Px(b, 8), b.Height - textTop - Px(b, 4)),
                        current ? Tokens.OnDark : Tokens.TextLabel, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    if (NavBadges.TryGetValue((Button)b, out var badge) && !string.IsNullOrEmpty(badge.Text))
                    {
                        var bf = Font(Tokens.CaptionStrong, b);
                        var size = TextRenderer.MeasureText(g, badge.Text, bf, Size.Empty, TextFormatFlags.NoPadding);
                        var h = Px(b, 17);
                        var w = Math.Max(h, size.Width + Px(b, 12));
                        var r = new Rectangle(b.Width - w - Px(b, 6), Px(b, 6), w, h);
                        using (var path = Rounded(r, h / 2))
                        using (var fill = new SolidBrush(Tokens.Amber)) g.FillPath(fill, path);
                        TextRenderer.DrawText(g, badge.Text, bf, r, Tokens.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
                    break;
                }
                case NavKind.Shortcut:
                {
                    if (look.Hover || focus)
                        using (var path = Rounded(rect, Px(b, Tokens.RControl)))
                        using (var fill = new SolidBrush(Tokens.Tile)) g.FillPath(fill, path);
                    var dot = Px(b, Tokens.Dot);
                    var pad = Px(b, 6);
                    var color = look.Dot == "bad" ? Tokens.ErrorLine : look.Dot == "warn" ? Tokens.Amber : Tokens.LineStrong;
                    using (var fill = new SolidBrush(color)) g.FillEllipse(fill, pad, (b.Height - dot) / 2f, dot, dot);
                    var countW = 0;
                    if (!string.IsNullOrEmpty(look.Count))
                    {
                        var cf = Font(Tokens.Caption, b);
                        countW = TextRenderer.MeasureText(g, look.Count, cf, Size.Empty, TextFormatFlags.NoPadding).Width;
                        TextRenderer.DrawText(g, look.Count, cf, new Rectangle(b.Width - pad - countW, 0, countW, b.Height), Tokens.Muted,
                            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
                    var x = pad + dot + Px(b, 8);
                    TextRenderer.DrawText(g, b.Text, Body(b), new Rectangle(x, 0, Math.Max(0, b.Width - x - countW - pad * 2), b.Height), Tokens.TextLabel,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    break;
                }
                case NavKind.Row:   // U2: icon and label, a light grey fill on the current row, an amber count
                {
                    var inset = Px(b, 2);
                    var fillRect = new Rectangle(0, inset, b.Width - 1, b.Height - inset * 2 - 1);
                    if (current || look.Hover || focus)
                        using (var path = Rounded(Half(fillRect), Px(b, Tokens.RControl)))
                        using (var fill = new SolidBrush(current ? Tokens.NavActive : Tokens.RowHover)) g.FillPath(fill, path);
                    if (focus)
                        using (var path = Rounded(Half(fillRect), Px(b, Tokens.RControl)))
                        using (var pen = new Pen(Tokens.FocusRingColor, Px(b, Tokens.FocusEdge))) g.DrawPath(pen, path);
                    var icon = Px(b, 15);   // 15 px icons, 8 px from the label
                    var iconX = look.Compact ? (b.Width - icon) / 2f : Px(b, 8);
                    DrawIcon(g, look.Icon, new RectangleF(iconX, (b.Height - icon) / 2f, icon, icon), current ? Tokens.Text : Tokens.TextLabel);
                    string count = NavBadges.TryGetValue((Button)b, out var badge) ? badge.Text : null;
                    if (look.Compact)
                    {
                        if (!string.IsNullOrEmpty(count))
                        {
                            var d = Px(b, 7);
                            using (var fill = new SolidBrush(Tokens.Amber)) g.FillEllipse(fill, iconX + icon - d / 2f, (b.Height - icon) / 2f - d / 3f, d, d);
                        }
                        break;
                    }
                    var right = b.Width - Px(b, 8);
                    if (!string.IsNullOrEmpty(count))
                    {
                        var bf = Font(Tokens.CaptionStrong, b);
                        var size = TextRenderer.MeasureText(g, count, bf, Size.Empty, TextFormatFlags.NoPadding);
                        var h = Px(b, 18);
                        var w = Math.Max(h, size.Width + Px(b, 12));
                        var r = new Rectangle(right - w, (b.Height - h) / 2, w, h);
                        using (var path = Rounded(r, h / 2))
                        using (var fill = new SolidBrush(Tokens.Amber)) g.FillPath(fill, path);
                        TextRenderer.DrawText(g, count, bf, r, Tokens.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                        right = r.Left - Px(b, 6);
                    }
                    var x = (int)iconX + icon + Px(b, 8);
                    TextRenderer.DrawText(g, b.Text, current ? Font(Tokens.BodyStrong, b) : Body(b), new Rectangle(x, 0, Math.Max(0, right - x), b.Height),
                        current ? Tokens.Text : Tokens.BodyText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    break;
                }
                case NavKind.Pill:
                {
                    var back = current ? Tokens.Espresso : look.Hover ? Tokens.Page : Tokens.Surface;
                    using (var path = Rounded(Half(rect), Px(b, Tokens.RCard - 2)))
                    {
                        using (var fill = new SolidBrush(back)) g.FillPath(fill, path);
                        using (var pen = new Pen(current ? Tokens.Espresso : focus ? Tokens.FocusRingColor : Tokens.Line)) g.DrawPath(pen, path);
                    }
                    var icon = Px(b, 14);
                    var pad = Px(b, 9);
                    DrawIcon(g, look.Icon, new RectangleF(pad, (b.Height - icon) / 2f, icon, icon), current ? Tokens.Amber : Tokens.TextLabel);
                    var x = pad + icon + Px(b, 8);
                    TextRenderer.DrawText(g, b.Text, current ? Font(Tokens.BodyStrong, b) : Body(b), new Rectangle(x, 0, b.Width - x - pad, b.Height),
                        current ? Tokens.OnDark : Tokens.TextLabel, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    break;
                }
            }
        }

        /// <summary>A rounded card face painted on a panel (the plan card in white, the user card in espresso).</summary>
        internal static void StyleCardFace(Control c, Color face, Color border)
        {
            c.BackColor = face;
            c.ForeColor = face == Tokens.Espresso ? Tokens.OnDark : Tokens.Text;
            DoubleBuffer(c);
            if (!FirstTime(c, "cardface")) return;
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                var rect = new Rectangle(0, 0, c.Width - 1, c.Height - 1);
                using (var path = Rounded(Half(rect), Px(c, Tokens.RCard)))
                using (var outside = new Region(new Rectangle(0, 0, c.Width, c.Height)))
                using (var parent = new SolidBrush(ParentBack(c)))
                {
                    outside.Exclude(path);
                    g.FillRegion(parent, outside);
                    if (!border.IsEmpty) using (var pen = new Pen(border)) g.DrawPath(pen, path);
                }
            };
            c.Resize += (s, e) => c.Invalidate();
        }

        private static readonly ConditionalWeakTable<Control, object> BarValues = new ConditionalWeakTable<Control, object>();

        internal static void StyleBar(Control c)
        {
            c.BackColor = ParentBack(c);
            c.Height = Px(c, Tokens.BarHeight);
            DoubleBuffer(c);
            if (!FirstTime(c, "bar")) return;
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.Clear(ParentBack(c));
                Hq(g);
                var rect = new Rectangle(0, 0, c.Width, c.Height);
                using (var path = Rounded(rect, c.Height / 2))
                using (var track = new SolidBrush(Tokens.Tile)) g.FillPath(track, path);
                var value = BarValues.TryGetValue(c, out var v) ? (double)v : 0;
                var w = (int)Math.Round(c.Width * Math.Max(0, Math.Min(1, value)));
                if (w <= 0) return;
                using (var path = Rounded(new Rectangle(0, 0, Math.Max(w, c.Height), c.Height), c.Height / 2))
                using (var fill = new SolidBrush(Tokens.Graphite)) g.FillPath(fill, path);   // the plan bar (U1)
            };
        }

        /// <summary>The plan card's bar: 0 to 1.</summary>
        public static void SetBar(Control bar, double value)
        {
            BarValues.Remove(bar);
            BarValues.Add(bar, value);
            bar.Invalidate();
        }

        internal static void StyleAvatar(Label l)
        {
            l.AutoSize = false;
            l.BackColor = Color.Transparent;
            l.Font = Font(l.Height >= Px(l, 32) ? Tokens.SmallStrong : Tokens.Section, l);
            if (!FirstTime(l, "avatar")) return;
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.Clear(ParentBack(l));
                Hq(g);
                var d = Math.Min(l.Width, l.Height) - 1;
                var circle = new Rectangle((l.Width - d) / 2, (l.Height - d) / 2, d, d);
                var onDark = IsOnDark(l);
                using (var fill = new SolidBrush(onDark ? Tokens.GraphiteHover : Tokens.Mist)) g.FillEllipse(fill, circle);   // U1: grey avatars
                TextRenderer.DrawText(g, Initials(l.Text), l.Font, circle, onDark ? Tokens.OnGraphite : Tokens.TextLabel,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            };
        }

        private static readonly ConditionalWeakTable<ButtonBase, IconToken> ButtonIcons = new ConditionalWeakTable<ButtonBase, IconToken>();
        private static readonly ConditionalWeakTable<ButtonBase, object> BellDots = new ConditionalWeakTable<ButtonBase, object>();

        /// <summary>A small icon-only button: the sidebar's collapse, the user card's menu, the top bar's bell.</summary>
        internal static void StyleIconButton(ButtonBase b, IconToken icon, bool onDark, bool framed)
        {
            if (!ButtonIcons.TryGetValue(b, out _)) ButtonIcons.Add(b, icon);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Cursor = Cursors.Hand;
            if (b is Button btn) btn.UseVisualStyleBackColor = false;
            DoubleBuffer(b);
            if (!FirstTime(b, "iconbutton")) return;
            var hover = false;
            b.MouseEnter += (s, e) => { hover = true; b.Invalidate(); };
            b.MouseLeave += (s, e) => { hover = false; b.Invalidate(); };
            b.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.Clear(ParentBack(b));
                Hq(g);
                var rect = new Rectangle(0, 0, b.Width - 1, b.Height - 1);
                using (var path = Rounded(Half(rect), Px(b, Tokens.RCard - 2)))
                {
                    if (hover) using (var fill = new SolidBrush(onDark ? Tokens.EspressoRaised : Tokens.Tile)) g.FillPath(fill, path);
                    if (framed) using (var pen = new Pen(Tokens.Line)) g.DrawPath(pen, path);
                }
                ButtonIcons.TryGetValue(b, out var current);
                var size = Px(b, 14);
                DrawIcon(g, current, new RectangleF((b.Width - size) / 2f, (b.Height - size) / 2f, size, size), onDark ? Tokens.OnDarkMuted : Tokens.TextLabel);
                if (BellDots.TryGetValue(b, out _))
                {
                    var dot = Px(b, Tokens.BellDot);
                    using (var red = new SolidBrush(Tokens.ErrorLine)) g.FillEllipse(red, b.Width - dot - Px(b, 6), Px(b, 5), dot, dot);
                }
            };
        }

        /// <summary>Swaps an icon button's icon (collapse ⇄ expand).</summary>
        public static void SetButtonIcon(ButtonBase b, IconToken icon)
        {
            ButtonIcons.Remove(b);
            ButtonIcons.Add(b, icon);
            b.Invalidate();
        }

        /// <summary>The bell's red dot: something needs someone to act.</summary>
        public static void SetBellDot(ButtonBase bell, bool on)
        {
            BellDots.Remove(bell);
            if (on) BellDots.Add(bell, Marker);
            bell.Invalidate();
        }

        /// <summary>"CRM FOR CAMERA STORES": small amber capitals spaced wide (UI Guide .lockup small, letter-spacing .32em).</summary>
        internal static void StyleSpacedCaps(Label l)
        {
            l.Font = Font(Tokens.LockupCaption, l);
            l.ForeColor = Tokens.Amber;
            l.BackColor = Color.Transparent;
            if (!FirstTime(l, "spacedcaps")) return;
            l.Text = l.Text.ToUpperInvariant();   // the sign-in lockup caption keeps its spaced capitals
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.Clear(ParentBack(l));
                var spacing = l.Font.Size * 0.32f;
                float x = 0;
                foreach (var ch in l.Text)
                {
                    var w = TextRenderer.MeasureText(g, ch.ToString(), l.Font, Size.Empty, GlyphFlags).Width;
                    if (ch == ' ') w = Math.Max(w, (int)(l.Font.Size * 0.3f));
                    TextRenderer.DrawText(g, ch.ToString(), l.Font, new Point((int)Math.Round(x), 0), l.ForeColor, GlyphFlags);
                    x += w + spacing;
                }
            };
        }

        /// <summary>"Work / Customers": the groups muted, the current screen bold.</summary>
        internal static void StyleCrumb(Label l)
        {
            l.Font = Font(Tokens.Caption, l);
            l.BackColor = Color.Transparent;
            l.ForeColor = Tokens.Muted;
            if (!FirstTime(l, "crumb")) return;
            l.TextChanged += (s, e) => l.Invalidate();
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.Clear(ParentBack(l));
                var parts = (l.Text ?? "").Split(new[] { " / " }, StringSplitOptions.None);
                var x = 0;
                Font plain = Font(Tokens.Caption, l), bold = Font(Tokens.CaptionStrong, l);
                for (var i = 0; i < parts.Length; i++)
                {
                    var last = i == parts.Length - 1;
                    var f = last ? bold : plain;
                    var size = TextRenderer.MeasureText(g, parts[i], f, Size.Empty, GlyphFlags);
                    TextRenderer.DrawText(g, parts[i], f, new Point(x, (l.Height - size.Height) / 2), last ? Tokens.Text : Tokens.Muted, GlyphFlags);
                    x += size.Width;
                    if (last) break;
                    var sep = "  /  ";
                    var ss = TextRenderer.MeasureText(g, sep, plain, Size.Empty, GlyphFlags);
                    TextRenderer.DrawText(g, sep, plain, new Point(x, (l.Height - ss.Height) / 2), Tokens.LineStrong, GlyphFlags);
                    x += ss.Width;
                }
            };
        }

        /// <summary>The sidebar search: a search icon on the left and a Ctrl K key cap on the right, inside the field.</summary>
        /// <summary>
        /// U2: the top bar's search field. It is a button that looks like a field (mist fill, search icon, muted
        /// hint, a Ctrl K key cap) because typing happens in the command bar it opens.
        /// </summary>
        internal static void StyleTopSearch(ButtonBase b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Cursor = Cursors.IBeam;
            b.Font = Body(b);
            if (b is Button btn) btn.UseVisualStyleBackColor = false;
            DoubleBuffer(b);
            if (!FirstTime(b, "topsearch")) return;
            var hover = false;
            b.MouseEnter += (s, e) => { hover = true; b.Invalidate(); };
            b.MouseLeave += (s, e) => { hover = false; b.Invalidate(); };
            b.GotFocus += (s, e) => b.Invalidate();
            b.LostFocus += (s, e) => b.Invalidate();
            b.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.Clear(ParentBack(b));
                Hq(g);
                var rect = new Rectangle(0, 0, b.Width - 1, b.Height - 1);
                var focus = b.Focused && b.ShowFocusCuesSafe();
                using (var path = Rounded(Half(rect), Px(b, Tokens.RControl)))
                {
                    using (var fill = new SolidBrush(Tokens.Mist)) g.FillPath(fill, path);
                    using (var pen = new Pen(focus ? Tokens.FocusRingColor : hover ? Tokens.ControlEdge : Tokens.Line, focus ? Px(b, Tokens.FocusEdge) : 1)) g.DrawPath(pen, path);
                }
                var icon = Px(b, 15);
                DrawIcon(g, Icons.Search, new RectangleF(Px(b, 12), (b.Height - icon) / 2f, icon, icon), Tokens.Muted);
                var font = Font(Tokens.CaptionStrong, b);
                const string key = "Ctrl K";
                var size = TextRenderer.MeasureText(g, key, font, Size.Empty, GlyphFlags);
                var cap = new Rectangle(b.Width - size.Width - Px(b, 10 + 10), (b.Height - size.Height - Px(b, 6)) / 2, size.Width + Px(b, 10), size.Height + Px(b, 6));
                using (var path = Rounded(Half(cap), Px(b, 4)))
                using (var fill = new SolidBrush(Tokens.Surface))
                using (var pen = new Pen(Tokens.ControlEdge))
                { g.FillPath(fill, path); g.DrawPath(pen, path); }
                TextRenderer.DrawText(g, key, font, cap, Tokens.TextLabel, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                var x = Px(b, 36);
                TextRenderer.DrawText(g, b.Text, b.Font, new Rectangle(x, 0, Math.Max(0, cap.Left - x - Px(b, 8)), b.Height), Tokens.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            };
        }

        internal static void StyleNavSearch(TextBox tb)
        {
            StyleInput(tb);
            if (!FirstTime(tb, "navsearch")) return;
            void hook(Control parent)
            {
                if (parent == null || !FirstTime(parent, "navsearchpaint")) return;
                parent.Paint += (s, e) =>
                {
                    if (!tb.Visible) return;
                    var g = e.Graphics;
                    var frame = FrameBounds(tb);
                    var icon = Px(tb, 13);
                    DrawIcon(g, Icons.Search, new RectangleF(frame.X + Px(tb, 9), frame.Y + (frame.Height - icon) / 2f, icon, icon), Tokens.Muted);
                    var font = Font(Tokens.CaptionStrong, tb);
                    const string key = "Ctrl K";
                    var size = TextRenderer.MeasureText(g, key, font, Size.Empty, GlyphFlags);
                    var cap = new Rectangle(frame.Right - size.Width - Px(tb, 10 + 8), frame.Y + (frame.Height - size.Height - Px(tb, 6)) / 2,
                        size.Width + Px(tb, 10), size.Height + Px(tb, 6));
                    Hq(g);
                    using (var path = Rounded(Half(cap), Px(tb, 4)))
                    using (var fill = new SolidBrush(Tokens.Surface))
                    using (var pen = new Pen(Tokens.LineStrong))
                    { g.FillPath(fill, path); g.DrawPath(pen, path); }
                    TextRenderer.DrawText(g, key, font, cap, Tokens.TextLabel, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                };
            }
            hook(tb.Parent);
        }
    }
}
