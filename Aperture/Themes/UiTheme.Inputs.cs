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
    /// <summary>UiTheme, part 3: input borders, placeholders and the focus ring, live search, hints with key caps and field errors.</summary>
    public static partial class UiTheme
    {
        // =====================================================================================
        // Inputs: painted rounded border, placeholder, focus ring
        // =====================================================================================
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref RECT lParam);

        [StructLayout(LayoutKind.Sequential)]
        internal struct RECT { public int Left, Top, Right, Bottom; }

        internal const int EM_SETRECT = 0x00B3, TCM_ADJUSTRECT = 0x1328;
        private const int EM_SETCUEBANNER = 0x1501, CB_SETCUEBANNER = 0x1703, EM_SETMARGINS = 0xD3, EC_LEFTMARGIN = 0x1;

        private static readonly ConditionalWeakTable<Control, object> Borderless = new ConditionalWeakTable<Control, object>();

        /// <summary>Frame height, corner radius and text inset (device px): 40/8/12 on the sign-in form, 30/6/8 elsewhere.</summary>
        internal static (int Height, int Radius, int Pad) InputMetrics(Control c) =>
            Context(c) == "signin"
                ? (Px(c, Tokens.HInputLarge), Px(c, Tokens.RInputLarge), Px(c, Tokens.PadInputLarge))
                : (Px(c, Tokens.HInput), Px(c, Tokens.RControl), Px(c, Tokens.PadInput));

        // ---------------- password boxes ----------------
        private static readonly ConditionalWeakTable<TextBox, object> PasswordBoxes = new ConditionalWeakTable<TextBox, object>();

        /// <summary>The bullet a hidden password shows (U+2022), drawn a little smaller than the text so the dots look even.</summary>
        public const char PasswordDot = '•';

        /// <summary>Hides (bullets, slightly smaller font) or shows a password box; it keeps its vertical centre.</summary>
        internal static void SetMasked(TextBox tb, bool masked)
        {
            var centre = tb.Top + tb.Height / 2;
            var body = Body(tb);
            tb.PasswordChar = masked ? PasswordDot : '\0';
            tb.Font = masked ? new Font(body.FontFamily, body.Size * 0.85f, body.Style, body.Unit) : body;
            tb.Top = centre - tb.Height / 2;
        }

        /// <summary>
        /// A label on top of its input: 11.5 px medium, then 4 px, then the input's painted frame, which spans
        /// <paramref name="x"/> to <paramref name="x"/> + <paramref name="width"/>. The theme paints a borderless box's frame
        /// a few px outside the box itself, so placing the box straight under a label let the frame run into the label.
        /// <paramref name="height"/> is the frame height of a multi-line box (single-line boxes use the input height token).
        /// <paramref name="labelWidth"/> &gt; 0 gives the label a fixed width (one line, ellipsis), for grids of fields.
        /// Returns the frame's bottom edge.
        /// </summary>
        public static int PlaceField(Label label, Control input, int x, int y, int width, int height = 0, int labelWidth = 0)
        {
            label.Font = Font(Tokens.FieldLabel, label);
            label.ForeColor = Tokens.TextLabel;
            if (labelWidth > 0)
            {
                label.AutoSize = false;
                label.AutoEllipsis = true;
                label.SetBounds(x, y, labelWidth, label.PreferredHeight);
            }
            else
            {
                label.AutoSize = true;
                label.Location = new Point(x, y);
            }
            var top = label.Bottom + Px(label, 4);
            if (input is TextBox multi && multi.Multiline && Borderless.TryGetValue(input, out _))
            {
                var inset = Px(input, 4);   // FrameBounds draws a multi-line frame 4 px outside the box
                var h = Math.Max(height, Px(input, Tokens.HInput));
                input.SetBounds(x + inset, top + inset, width - inset * 2, h - inset * 2);
                return top + h;
            }
            if (Borderless.TryGetValue(input, out _))
            {
                var m = InputMetrics(input);
                var h = Math.Max(m.Height, input.Height + m.Pad);   // the same frame height FrameBounds paints
                input.SetBounds(x + m.Pad, top + (h - input.Height) / 2, width - m.Pad * 2, input.Height);
                return top + h;
            }
            if (input is ComboBox || input is DateTimePicker || input is NumericUpDown)
            {
                var fh = Math.Max(InputMetrics(input).Height, input.Height + Px(input, 2));   // FrameBounds: flush inside, 1 px each side
                input.SetBounds(x + 1, top + (fh - input.Height) / 2, width - 2, input.Height);
                return top + fh;
            }
            input.SetBounds(x, top, width, height > 0 ? height : input.Height);
            return input.Bottom;
        }

        internal static void StyleInput(Control input)
        {
            input.Font = Body(input);
            input.ForeColor = Tokens.Text;
            input.BackColor = Tokens.Surface;
            if (input is TextBox tb && !tb.Multiline)
            {
                // Borderless text inside a painted rounded border (keeps its place in the layout).
                if (FirstTime(tb, "borderless"))
                {
                    var before = tb.Height;
                    tb.BorderStyle = BorderStyle.None;
                    tb.Top += Math.Max(0, (before - tb.Height) / 2);
                    Borderless.Add(tb, Marker);
                }
                if (tb.UseSystemPasswordChar || tb.PasswordChar != '\0' || PasswordBoxes.TryGetValue(tb, out _))
                {
                    if (!PasswordBoxes.TryGetValue(tb, out _)) PasswordBoxes.Add(tb, Marker);
                    var masked = tb.UseSystemPasswordChar || tb.PasswordChar != '\0';
                    tb.UseSystemPasswordChar = false;
                    SetMasked(tb, masked);
                }
            }
            else if (input is TextBox mtb)
            {
                // Multi-line: borderless too; the frame is drawn 4 px outside it and the text is inset.
                if (FirstTime(mtb, "borderless"))
                {
                    mtb.BorderStyle = BorderStyle.None;
                    Borderless.Add(mtb, Marker);
                    void inset()
                    {
                        var r = new RECT
                        {
                            Left = Px(mtb, 4), Top = Px(mtb, 3),
                            Right = Math.Max(Px(mtb, 5), mtb.ClientSize.Width - Px(mtb, 4)),
                            Bottom = Math.Max(Px(mtb, 4), mtb.ClientSize.Height - Px(mtb, 3))
                        };
                        SendMessage(mtb.Handle, EM_SETRECT, IntPtr.Zero, ref r);
                    }
                    if (mtb.IsHandleCreated) inset();
                    mtb.HandleCreated += (s, e) => inset();
                    mtb.Resize += (s, e) => { if (mtb.IsHandleCreated) inset(); };
                }
            }
            else
            {
                RoundEdges(input);   // ComboBox, DateTimePicker, NumericUpDown keep their native box
                if (!(input is DateTimePicker)) input.BackColor = Tokens.Surface;   // a picker's typing box and an empty list: paper, not white (D3)
            }
            if (input is ComboBox list && list.DropDownStyle == ComboBoxStyle.DropDownList) StyleDropDownList(list);
            SetPlaceholder(input);
            AttachFocusRing(input);
            input.Parent?.Invalidate();
        }

        /// <summary>
        /// A plain dropdown: UiKit draws its items, so the closed box is the field's height and its text starts
        /// where a text box's text starts; the list rows are the grid's row height.
        /// </summary>
        private static void StyleDropDownList(ComboBox cb)
        {
            cb.DrawMode = DrawMode.OwnerDrawFixed;
            cb.ItemHeight = Math.Max(cb.Font.Height + Px(cb, 2), Px(cb, Tokens.HInput) - Px(cb, 8));
            if (!FirstTime(cb, "listdraw")) return;
            cb.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                var edit = (e.State & DrawItemState.ComboBoxEdit) != 0;
                var selected = (e.State & DrawItemState.Selected) != 0 && !edit;
                using (var back = new SolidBrush(selected ? Tokens.Selected : cb.Enabled ? Tokens.Surface : Tokens.Page)) e.Graphics.FillRectangle(back, e.Bounds);
                var text = cb.GetItemText(cb.Items[e.Index]);
                var r = new Rectangle(e.Bounds.X + Px(cb, Tokens.PadInput) - 2, e.Bounds.Y, e.Bounds.Width - Px(cb, Tokens.PadInput), e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, text, cb.Font, r, cb.Enabled ? Tokens.Text : Tokens.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            };
        }

        [DllImport("user32.dll")] private static extern bool GetComboBoxInfo(IntPtr hwnd, ref COMBOBOXINFO info);

        [StructLayout(LayoutKind.Sequential)]
        private struct COMBOBOXINFO
        {
            public int cbSize;
            public RECT rcItem, rcButton;
            public int stateButton;
            public IntPtr hwndCombo, hwndItem, hwndList;
        }

        /// <summary>A picker's typing box starts its text where a text box's text starts.</summary>
        internal static void InsetComboEdit(ComboBox cb)
        {
            void inset()
            {
                var info = new COMBOBOXINFO { cbSize = Marshal.SizeOf(typeof(COMBOBOXINFO)) };
                if (GetComboBoxInfo(cb.Handle, ref info) && info.hwndItem != IntPtr.Zero)
                    SendMessage(info.hwndItem, EM_SETMARGINS, (IntPtr)EC_LEFTMARGIN, (IntPtr)Px(cb, Tokens.PadInput - 3));
            }
            if (cb.IsHandleCreated) inset();
            if (FirstTime(cb, "editinset")) cb.HandleCreated += (s, e) => inset();
        }

        // ---------------- Rounded edges for controls Windows draws itself ----------------
        [DllImport("user32.dll")] private static extern IntPtr GetWindowDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        internal const int WM_PAINT = 0x000F, WM_NCPAINT = 0x0085, WM_SETFOCUS = 0x0007, WM_KILLFOCUS = 0x0008,
                          WM_MOUSEMOVE = 0x0200, WM_MOUSELEAVE = 0x02A3, WM_TIMER = 0x0113, WM_ENABLE = 0x000A, WM_PRINT = 0x0317;

        /// <summary>
        /// ComboBox, DateTimePicker and NumericUpDown are painted by Windows, at a height set by their font.
        /// After Windows paints, this listener hides their square border in the field color, so the control
        /// sits flush inside the H.Input-tall rounded frame its parent paints (like a text box); the date
        /// picker's calendar button becomes the same chevron as a dropdown.
        /// </summary>
        private sealed class RoundEdge : NativeWindow
        {
            private readonly Control _c;

            public RoundEdge(Control c)
            {
                _c = c;
                if (c.IsHandleCreated) AssignHandle(c.Handle);
                c.HandleCreated += (s, e) => AssignHandle(c.Handle);
                c.HandleDestroyed += (s, e) => ReleaseHandle();
            }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                switch (m.Msg)
                {
                    case WM_PAINT: case WM_NCPAINT: case WM_SETFOCUS: case WM_KILLFOCUS:
                    case WM_MOUSEMOVE: case WM_MOUSELEAVE: case WM_TIMER: case WM_ENABLE:
                        Draw();
                        break;
                    case WM_PRINT:   // DrawToBitmap and printing ask the control to paint into a given DC
                        if (m.WParam != IntPtr.Zero)
                            using (var g = Graphics.FromHdc(m.WParam)) PaintRoundEdge(_c, g);
                        break;
                }
            }

            private void Draw()
            {
                if (Handle == IntPtr.Zero || _c.Width < 4 || _c.Height < 4) return;
                var dc = GetWindowDC(Handle);
                if (dc == IntPtr.Zero) return;
                try
                {
                    using (var g = Graphics.FromHdc(dc)) PaintRoundEdge(_c, g);
                }
                finally { ReleaseDC(Handle, dc); }
            }
        }

        private static readonly ConditionalWeakTable<Control, RoundEdge> RoundEdgeHooks = new ConditionalWeakTable<Control, RoundEdge>();

        internal static void RoundEdges(Control c)
        {
            if (FirstTime(c, "roundedge")) RoundEdgeHooks.Add(c, new RoundEdge(c));
        }

        private static void PaintRoundEdge(Control c, Graphics g)
        {
            int w = c.Width, h = c.Height;
            var field = c.Enabled ? Tokens.Surface : Tokens.Page;
            var band = Math.Max(2, Px(c, 2));
            using (var pen = new Pen(field, band))
                g.DrawRectangle(pen, band / 2, band / 2, w - band, h - band);   // hides the square native line
            if (c is ComboBox cb && cb.IsHandleCreated)
            {
                // D3: Windows draws the drop button white; paint it in the field color with the theme's chevron
                var info = new COMBOBOXINFO { cbSize = Marshal.SizeOf(typeof(COMBOBOXINFO)) };
                if (GetComboBoxInfo(cb.Handle, ref info) && info.rcButton.Right > info.rcButton.Left)
                {
                    var button = Rectangle.FromLTRB(Math.Max(band, Math.Min(info.rcItem.Right, info.rcButton.Left) - Px(c, 3)), band, w - band, h - band);   // and the white seam before it
                    using (var fill = new SolidBrush(field)) g.FillRectangle(fill, button);
                    DrawChevron(g, new Rectangle(button.X, 0, button.Width, h), c);
                }
                return;
            }
            if (!(c is DateTimePicker dtp)) return;
            var bw = Px(c, Tokens.HInput - 2);
            if (!dtp.Focused && !dtp.ShowCheckBox)   // a picker with its own check box keeps Windows' face
            {
                // D3: the native face is white and can't be recolored; while not being typed in, the field draws its own face.
                // Focused, Windows' face comes back so the part being edited stays highlighted.
                var face = new Rectangle(band, band, w - band * 2, h - band * 2);
                using (var fill = new SolidBrush(field)) g.FillRectangle(fill, face);
                var text = dtp.Text;
                var r = new Rectangle(Px(c, Tokens.PadInput) - 2, 0, Math.Max(0, w - bw - Px(c, Tokens.PadInput)), h);
                TextRenderer.DrawText(g, text, dtp.Font, r, dtp.Enabled ? Tokens.Text : Tokens.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
            using (var fill = new SolidBrush(field)) g.FillRectangle(fill, w - bw - band, band, bw, h - band * 2);
            DrawChevron(g, new Rectangle(w - bw - band, 0, bw, h), c);
        }

        private static void DrawChevron(Graphics g, Rectangle area, Control c)
        {
            Hq(g);
            var half = Px(c, 4);
            var cx = area.X + area.Width / 2f; var cy = area.Y + area.Height / 2f;
            using (var pen = new Pen(Tokens.Muted, Math.Max(1.4f, Px(c, 1.5f))) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { new PointF(cx - half, cy - half / 2f), new PointF(cx, cy + half / 2f), new PointF(cx + half, cy - half / 2f) });
        }

        /// <summary>Changes a box's placeholder (cue banner) after the designer set it.</summary>
        public static void SetPlaceholder(Control c, string text)
        {
            c.AccessibleDescription = text;
            SetPlaceholder(c);
        }

        /// <summary>
        /// A yes/no setting drawn as a switch (Tag "switch" on a CheckBox; plan 5.12 Required): a pill track, amber when on,
        /// with a white knob, and the label after it.
        /// </summary>
        private static void StyleSwitch(CheckBox cb)
        {
            cb.AutoSize = false;
            cb.Font = Body(cb);
            cb.ForeColor = Tokens.Text;
            cb.Cursor = Cursors.Hand;
            cb.Height = Math.Max(cb.Height, Px(cb, 28));
            if (!FirstTime(cb, "switch")) return;
            cb.CheckedChanged += (s, e) => cb.Invalidate();
            cb.EnabledChanged += (s, e) => cb.Invalidate();
            cb.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Color back = Tokens.Surface;
                for (var p = cb.Parent; p != null; p = p.Parent) if (p.BackColor.A == 255) { back = p.BackColor; break; }
                g.Clear(back);
                Hq(g);
                int w = Px(cb, 36), h = Px(cb, 20), y = (cb.Height - h) / 2;
                var track = new Rectangle(0, y, w, h);
                using (var path = Rounded(Half(track), h / 2f))
                using (var fill = new SolidBrush(cb.Checked ? Tokens.Graphite : Tokens.LineStrong))
                    g.FillPath(fill, path);
                var d = h - Px(cb, 4);
                var knob = new RectangleF(cb.Checked ? w - d - Px(cb, 2) : Px(cb, 2), y + Px(cb, 2), d, d);
                using (var white = new SolidBrush(Tokens.Surface)) g.FillEllipse(white, knob);
                var text = new Rectangle(w + Px(cb, 10), 0, Math.Max(0, cb.Width - w - Px(cb, 10)), cb.Height);
                TextRenderer.DrawText(g, cb.Text, cb.Font, text, cb.Enabled ? Tokens.Text : Tokens.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                if (cb.Focused)
                    using (var ring = new Pen(Tokens.FocusRingColor, Px(cb, Tokens.FocusEdge))) using (var path = Rounded(Half(new Rectangle(0, y, w - 1, h - 1)), h / 2f)) g.DrawPath(ring, path);
            };
        }

        /// <summary>Placeholder text comes from the control's AccessibleDescription (a cue banner).</summary>
        internal static void SetPlaceholder(Control c)
        {
            var text = c.AccessibleDescription;
            if (string.IsNullOrEmpty(text)) return;
            void set()
            {
                if (c is TextBox) SendMessage(c.Handle, EM_SETCUEBANNER, (IntPtr)1, text);
                else if (c is ComboBox) SendMessage(c.Handle, CB_SETCUEBANNER, IntPtr.Zero, text);
            }
            if (c.IsHandleCreated) set();
            if (FirstTime(c, "cue")) c.HandleCreated += (s, e) => set();   // e.g. a password box recreated by "reveal"
        }

        internal static void AttachFocusRing(Control input)
        {
            if (!FirstTime(input, "ring")) return;
            void hook(Control parent)
            {
                if (parent == null || !FirstTime(parent, "inputpaint")) return;
                parent.Paint += (s, e) => PaintInputFrames(parent, e.Graphics);
            }
            hook(input.Parent);
            input.ParentChanged += (s, e) => hook(input.Parent);
            input.Enter += (s, e) => input.Parent?.Invalidate();
            input.Leave += (s, e) => input.Parent?.Invalidate();
            input.VisibleChanged += (s, e) => input.Parent?.Invalidate();
        }

        /// <summary>The parent paints a rounded border round each borderless box and a soft grey halo round the focused input.</summary>
        private static void PaintInputFrames(Control parent, Graphics g)
        {
            Hq(g);
            foreach (Control c in parent.Controls)
            {
                if (!c.Visible || !(c is TextBox || c is ComboBox || c is DateTimePicker || c is NumericUpDown)) continue;
                var bounds = FrameBounds(c);
                var radius = InputMetrics(c).Radius;
                var bad = FieldErrors.TryGetValue(c, out _);   // a field with an error: red border and a soft red ring
                if (Borderless.TryGetValue(c, out _) || RoundEdgeHooks.TryGetValue(c, out _))
                {
                    using (var path = Rounded(Half(new Rectangle(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1)), radius))
                    using (var fill = new SolidBrush(c.Enabled ? Tokens.Surface : Tokens.Page))
                    using (var pen = new Pen(bad ? Tokens.ErrorLine : c.ContainsFocus ? Tokens.FocusRingColor : Tokens.InputBorder, c.ContainsFocus && !bad ? Px(c, Tokens.FocusEdge) : 1))
                    {
                        g.FillPath(fill, path);
                        g.DrawPath(pen, path);
                    }
                }
                if (bad || c.ContainsFocus)
                {
                    var ring = Px(c, Tokens.FocusRing);
                    var grow = ring / 2 + 1;
                    var ringRect = Rectangle.Inflate(bounds, grow, grow);
                    using (var path = Rounded(Half(new Rectangle(ringRect.X, ringRect.Y, ringRect.Width - 1, ringRect.Height - 1)), radius + grow))
                    using (var pen = new Pen(bad ? Tokens.Bad.Back : Tokens.Mist, ring))   // U1: a soft grey halo outside the graphite edge
                        g.DrawPath(pen, path);
                }
            }
        }

        internal static Rectangle FrameBounds(Control c)
        {
            var r = c.Bounds;
            if (c is TextBox multi && multi.Multiline && Borderless.TryGetValue(c, out _))
                return Rectangle.Inflate(r, Px(c, 4), Px(c, 4));
            var m = InputMetrics(c);
            if (Borderless.TryGetValue(c, out _))
            {
                var h = Math.Max(m.Height, r.Height + m.Pad);
                var frame = new Rectangle(r.X - m.Pad, r.Y + r.Height / 2 - h / 2, r.Width + m.Pad * 2, h);
                if (RoleOf(c) == "nav-search")   // search icon on the left, Ctrl K on the right
                    frame = new Rectangle(r.X - Px(c, 30), frame.Y, r.Width + Px(c, 30) + Px(c, 62), h);
                // a password box with an eye button: the frame runs on round the button
                var reveal = c.Parent?.Controls.OfType<Button>().FirstOrDefault(b => RoleOf(b) == "reveal" && RevealTarget(b) == c);
                if (reveal != null) frame.Width = Math.Max(frame.Width, reveal.Right + m.Pad - Px(c, Tokens.S1) - frame.X);
                return frame;
            }
            // ComboBox, DateTimePicker, NumericUpDown: the same field height, the control flush inside it
            var fh = Math.Max(m.Height, r.Height + Px(c, 2));
            return new Rectangle(r.X - 1, r.Y + r.Height / 2 - fh / 2, r.Width + 2, fh);
        }

        // =====================================================================================
        // Live search (Tag "search")
        // =====================================================================================
        private static void StyleSearch(TextBox tb)
        {
            if (string.IsNullOrEmpty(tb.AccessibleDescription)) tb.AccessibleDescription = "Search";
            StyleInput(tb);
            void margin() => SendMessage(tb.Handle, EM_SETMARGINS, (IntPtr)EC_LEFTMARGIN, (IntPtr)Px(tb, 22));
            if (tb.IsHandleCreated) margin();
            var existing = tb.Controls.OfType<MagnifierGlyph>().FirstOrDefault();
            if (existing != null) existing.Size = new Size(Px(tb, 18), tb.Height);
            if (!FirstTime(tb, "search")) return;

            // Magnifier inside the box, text starts after it.
            var glyph = new MagnifierGlyph { Size = new Size(Px(tb, 18), tb.Height), Location = new Point(0, 0) };
            tb.Controls.Add(glyph);
            tb.HandleCreated += (s, e) => margin();

            var timer = new System.Windows.Forms.Timer { Interval = Tokens.SearchDebounceMs };
            SearchTimers.Add(tb, timer);
            tb.Disposed += (s, e) => timer.Dispose();
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                FindHost(tb)?.OnSearch(tb.Text.Trim());
            };
            tb.TextChanged += (s, e) => { timer.Stop(); timer.Start(); };   // every key restarts 250 ms
            tb.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Escape) return;
                e.SuppressKeyPress = true;
                timer.Stop();
                tb.Clear();
                FindHost(tb)?.OnSearch("");
            };
        }

        private static readonly ConditionalWeakTable<TextBox, System.Windows.Forms.Timer> SearchTimers =
            new ConditionalWeakTable<TextBox, System.Windows.Forms.Timer>();

        /// <summary>Empties a search box without starting another search (the caller reloads).</summary>
        public static void ClearSearch(TextBox tb)
        {
            if (tb == null) return;
            tb.Clear();
            if (SearchTimers.TryGetValue(tb, out var timer)) timer.Stop();
        }

        private sealed class MagnifierGlyph : Control
        {
            public MagnifierGlyph()
            {
                SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
                BackColor = Tokens.Surface;
                Cursor = Cursors.IBeam;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Hq(e.Graphics);
                var s = Dpi(this) / 96f;
                var cy = Height / 2f;
                using (var pen = new Pen(Tokens.Muted, 1.6f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    e.Graphics.DrawEllipse(pen, 3 * s, cy - 6 * s, 9 * s, 9 * s);
                    e.Graphics.DrawLine(pen, 11 * s, cy + 2 * s, 15 * s, cy + 6 * s);
                }
            }

            protected override void OnClick(EventArgs e) => Parent?.Focus();
        }

        internal static IListHost FindHost(Control c)
        {
            for (var p = c.Parent; p != null; p = p.Parent)
                if (p is IListHost host) return host;
            return null;
        }

        // =====================================================================================
        // Hints with key caps (Tag "hint"): "Double-click a row · [Esc] to clear"
        // =====================================================================================
        private static void StyleHint(Label l)
        {
            l.Font = Font(Tokens.Caption, l);
            l.BackColor = Color.Transparent;
            l.ForeColor = Tokens.Muted;
            if (l.Text.Contains("[")) l.Padding = Pad(l, 0, Tokens.S1, Tokens.S2, Tokens.S1);   // room for the key cap
            if (!FirstTime(l, "hint") || !l.Text.Contains("[")) return;
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                // erase the label's own text first, then draw it again with key caps
                var under = l.Parent?.BackColor ?? Tokens.Page;
                for (var p = l.Parent; p != null && under.A == 0; p = p.Parent) under = p.BackColor;
                using (var erase = new SolidBrush(under)) g.FillRectangle(erase, l.ClientRectangle);
                Hq(g);
                var x = 0;
                var font = l.Font;
                int pad = Px(l, 4), gap = Px(l, 2);
                foreach (var part in System.Text.RegularExpressions.Regex.Split(l.Text, @"(\[[^\]]+\])"))
                {
                    if (part.Length == 0) continue;
                    var isKey = part.StartsWith("[") && part.EndsWith("]");
                    var text = isKey ? part.Substring(1, part.Length - 2) : part;
                    var size = TextRenderer.MeasureText(g, text, font, Size.Empty, TextFormatFlags.NoPadding);
                    if (isKey)
                    {
                        var capH = Math.Min(l.Height - 1, size.Height + pad * 2);
                        var cap = new Rectangle(x, (l.Height - capH) / 2, size.Width + pad * 2, capH);
                        using (var path = Rounded(Half(cap), pad))
                        using (var fill = new SolidBrush(Tokens.Surface))
                        using (var pen = new Pen(Tokens.Line))
                        { g.FillPath(fill, path); g.DrawPath(pen, path); }
                        TextRenderer.DrawText(g, text, font, cap, Tokens.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                        x += cap.Width + gap;
                    }
                    else
                    {
                        TextRenderer.DrawText(g, text, font, new Point(x, (l.Height - size.Height) / 2), Tokens.Muted, TextFormatFlags.NoPadding);
                        x += size.Width;
                    }
                }
            };
        }

        /// <summary>Shows a success or error line in a "message" label.</summary>
        public static void ShowMessage(Label label, string text, bool isError)
        {
            if (label == null) return;
            label.Text = text ?? "";
            label.ForeColor = isError ? Tokens.Danger : Tokens.Good.Fore;
            label.Visible = !string.IsNullOrEmpty(text);
        }

        // =====================================================================================
        // Field errors (Tag "field-error"): red text under the field; the field gets a red border and a soft red ring.
        // An error label belongs to the field with the same name after its prefix: txtMobile -> errMobile.
        // =====================================================================================
        private static readonly ConditionalWeakTable<Control, object> FieldErrors = new ConditionalWeakTable<Control, object>();

        private static void StyleFieldError(Label l)
        {
            l.Font = Font(Tokens.FieldError, l);
            l.ForeColor = Tokens.Error;
            l.BackColor = Color.Transparent;
        }

        /// <summary>Shows message under the field (plan section 7 wording) and marks the field; null clears it.</summary>
        public static void SetFieldError(Control field, string message)
        {
            if (field == null) return;
            MarkField(field, !string.IsNullOrEmpty(message));
            var label = ErrorLabelFor(field);
            if (label != null) label.Text = message ?? "";
        }

        /// <summary>One message for several fields, in an error label of its own (e.g. under the lines of a sale).</summary>
        public static void ShowFieldError(Label errorLabel, string message, params Control[] fields)
        {
            if (errorLabel != null) errorLabel.Text = message ?? "";
            foreach (var f in fields ?? new Control[0]) MarkField(f, !string.IsNullOrEmpty(message));
        }

        /// <summary>Clears every field error under root (before saving again).</summary>
        public static void ClearFieldErrors(Control root)
        {
            foreach (var c in AllUnder(root).ToList())
            {
                if (FieldErrors.TryGetValue(c, out _)) MarkField(c, false);
                if (c is Label l && RoleOf(l) == "field-error") l.Text = "";
            }
        }

        /// <summary>True when the field shows an error.</summary>
        public static bool HasFieldError(Control field) => field != null && FieldErrors.TryGetValue(field, out _);

        private static void MarkField(Control field, bool on)
        {
            if (field == null) return;
            FieldErrors.Remove(field);
            if (on) FieldErrors.Add(field, Marker);
            if (FirstTime(field, "errorclear"))   // typing a fix clears the red
                field.TextChanged += (s, e) =>
                {
                    if (!FieldErrors.TryGetValue(field, out _) || !field.ContainsFocus) return;
                    SetFieldError(field, null);
                };
            field.Parent?.Invalidate();
            field.Invalidate();
        }

        private static Label ErrorLabelFor(Control field)
        {
            var name = field.Name ?? "";
            var i = 0;
            while (i < name.Length && char.IsLower(name[i])) i++;
            if (i == name.Length) return null;
            var wanted = "err" + name.Substring(i);
            for (var p = field.Parent; p != null; p = p.Parent)
            {
                var hit = p.Controls.Find(wanted, true).OfType<Label>().FirstOrDefault(l => RoleOf(l) == "field-error");
                if (hit != null) return hit;
                if (p is Form || p is UserControl) break;
            }
            return null;
        }

        private static IEnumerable<Control> AllUnder(Control root)
        {
            foreach (Control c in root.Controls)
            {
                yield return c;
                foreach (var d in AllUnder(c)) yield return d;
            }
        }
    }
}
