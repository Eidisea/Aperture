using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Aperture_CRM.Themes;

namespace Aperture_CRM.Views.Shared.Components
{
    /// <summary>
    /// A 14 px circle-info (ⓘ) mark: muted, darker on hover or keyboard focus, and while either lasts a popover beside it
    /// shows the longer text (at most 260 px wide, 11.5 px type, 10 x 12 px padding, 8 px corners, a soft shadow).
    /// Used where a card keeps only a one-line title and summary (the dashboard's graphs) and the "how to read it" text
    /// is still one hover away. Built in code; nothing here runs in the designer.
    /// </summary>
    public sealed class InfoTip : Control
    {
        private bool _hot;

        public InfoTip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Help;
            TabStop = true;
            AccessibleRole = AccessibleRole.HelpBalloon;
            AccessibleName = "About this graph";
        }

        /// <summary>The popover's text (also the accessible description).</summary>
        public string TipText { get => AccessibleDescription; set => AccessibleDescription = value; }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); SetHot(true); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (!Focused) SetHot(false); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); SetHot(true); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); SetHot(false); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); }
        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Escape) SetHot(false); }
        protected override void Dispose(bool disposing) { if (disposing) Popover.HideFor(this); base.Dispose(disposing); }

        private void SetHot(bool hot)
        {
            if (_hot == hot) return;
            _hot = hot;
            Invalidate();
            if (hot && !string.IsNullOrWhiteSpace(TipText)) Popover.ShowFor(this, TipText);
            else Popover.HideFor(this);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var color = _hot ? Tokens.Text : Tokens.Muted;
            var d = Math.Min(Width, Height) - 2;
            var box = new RectangleF((Width - d) / 2f, (Height - d) / 2f, d, d);
            var stroke = Math.Max(1f, UiTheme.Px(this, 1.25f));
            using (var pen = new Pen(color, stroke)) g.DrawEllipse(pen, box);
            using (var b = new SolidBrush(color))
            {
                var cx = box.Left + box.Width / 2f;
                var dot = Math.Max(1.5f, d * 0.12f);
                g.FillEllipse(b, cx - dot / 2f, box.Top + d * 0.24f, dot, dot);
                g.FillRectangle(b, cx - stroke / 2f, box.Top + d * 0.42f, stroke, d * 0.34f);
            }
            if (Focused && ShowFocusCues)
                using (var pen = new Pen(Tokens.Amber, 1f)) g.DrawEllipse(pen, 0, 0, Width - 1, Height - 1);
        }

        /// <summary>The one popover window, moved to whichever mark is hot.</summary>
        private sealed class Popover : Form
        {
            private static Popover _one;
            private static InfoTip _owner;
            private string _text = "";

            [DllImport("gdi32.dll")] private static extern IntPtr CreateRoundRectRgn(int l, int t, int r, int b, int w, int h);

            private Popover()
            {
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                BackColor = Tokens.Surface;
                DoubleBuffered = true;
            }

            protected override bool ShowWithoutActivation => true;

            protected override CreateParams CreateParams
            {
                get
                {
                    var cp = base.CreateParams;
                    cp.ClassStyle |= 0x20000;                 // CS_DROPSHADOW: the subtle shadow
                    cp.ExStyle |= 0x08000000 | 0x00000080;    // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
                    return cp;
                }
            }

            public static void ShowFor(InfoTip anchor, string text)
            {
                if (_one == null || _one.IsDisposed) _one = new Popover();
                _owner = anchor;
                _one._text = text;
                int px(float v) => UiTheme.Px(anchor, v);
                var font = UiTheme.Font(Tokens.Tip, anchor);
                _one.Font = font;
                var padX = px(12); var padY = px(10);
                var size = TextRenderer.MeasureText(text, font, new Size(px(260) - padX * 2, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                _one.Size = new Size(Math.Min(px(260), size.Width + padX * 2 + 1), size.Height + padY * 2);
                var at = anchor.PointToScreen(new Point(0, anchor.Height + px(6)));
                var screen = Screen.FromControl(anchor).WorkingArea;
                if (at.X + _one.Width > screen.Right) at.X = screen.Right - _one.Width - px(4);
                if (at.Y + _one.Height > screen.Bottom) at.Y = anchor.PointToScreen(Point.Empty).Y - _one.Height - px(6);
                _one.Location = at;
                _one.Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, _one.Width + 1, _one.Height + 1, px(16), px(16)));
                if (!_one.Visible) _one.Show(anchor.FindForm());
                _one.Invalidate();
            }

            public static void HideFor(InfoTip anchor)
            {
                if (_one == null || _one.IsDisposed || _owner != anchor) return;
                _one.Hide();
                _owner = null;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                int px(float v) => UiTheme.Px(this, v);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Tokens.Line)) e.Graphics.DrawPath(pen, Rounded(new Rectangle(0, 0, Width - 1, Height - 1), px(8)));
                TextRenderer.DrawText(e.Graphics, _text, Font, new Rectangle(px(12), px(10), Width - px(24), Height - px(20)), Tokens.Text,
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            }

            private static GraphicsPath Rounded(Rectangle r, int radius)
            {
                var p = new GraphicsPath();
                var d = radius * 2;
                p.AddArc(r.Left, r.Top, d, d, 180, 90);
                p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
                p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
                p.CloseFigure();
                return p;
            }
        }
    }
}
