using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Aperture_CRM.Themes;
using static Aperture_CRM.Themes.UiTheme;

namespace Aperture_CRM.Views.Shared.MessageStaff
{
    /// <summary>
    /// The Messages composer, Messenger style: a 36 px borderless pill (#F3F1EE, radius 18) with a "Message..." hint at
    /// 12.5 px, a smiley inside its right end that opens a small emoji picker, and an 18 px paper-plane Send icon 8 px
    /// outside the pill: muted while the pill is empty, warm amber (#E09F3E) once there is text. Enter sends (the view
    /// handles it, with the @mention list); Shift+Enter adds a line, and the pill grows to four lines at most.
    /// It paints itself (Tag "own"), so the theme leaves the box inside it alone.
    /// </summary>
    public sealed class PillComposer : Control
    {
        public static readonly Color PillFill = Color.FromArgb(0xF3, 0xF1, 0xEE);
        public static readonly Color SendReady = Color.FromArgb(0xE0, 0x9F, 0x3E);

        private const float PillH = 36f, Radius = 18f, IconSize = 18f, IconPad = 10f, SendGap = 8f, SendHit = 32f, TextLeft = 14f;
        private const int MaxLines = 4;

        private readonly TextBox _box = new TextBox
        {
            Name = "txtMessage", Multiline = true, AcceptsReturn = true, WordWrap = true, ScrollBars = ScrollBars.None,
            BorderStyle = BorderStyle.None, BackColor = PillFill
        };
        private readonly Label _hint = new Label { Name = "lblMessageHint", Text = "Message...", AutoSize = false, BackColor = PillFill };
        private readonly IconButton _emoji = new IconButton(IconButton.Glyph.Smiley) { Name = "btnEmoji", AccessibleName = "Emoji" };
        private readonly IconButton _send = new IconButton(IconButton.Glyph.Send) { Name = "btnSend", AccessibleName = "Send" };
        private int _lines = 1;
        private ToolStripDropDown _picker;   // the emoji picker while it is open

        /// <summary>Send was clicked (Enter is handled by the view, so the @mention list can take it first).</summary>
        public event Action SendClicked;

        /// <summary>The height changed (a line was added or removed): the view lays out again.</summary>
        public event Action HeightNeeded;

        public PillComposer()
        {
            Tag = "own";
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Controls.Add(_box);
            Controls.Add(_hint);
            Controls.Add(_emoji);
            Controls.Add(_send);
            _hint.BringToFront();
            _hint.Click += (s, e) => _box.Focus();
            _box.TextChanged += (s, e) => { _hint.Visible = _box.TextLength == 0; _send.Active = _box.Text.Trim().Length > 0; Fit(); };
            _box.Resize += (s, e) => Fit();
            _emoji.Click += (s, e) => ShowEmoji();
            _send.Click += (s, e) => SendClicked?.Invoke();
        }

        /// <summary>The text box itself: the view reads and edits it for @mentions, Enter and the caret.</summary>
        public TextBox Box => _box;

        /// <summary>One line is 36 px; each extra line adds a line's height, up to four lines.</summary>
        public int NeededHeight => Px(this, PillH) + (_lines - 1) * LineHeight;

        private int LineHeight => TextRenderer.MeasureText("Xg", _box.Font).Height;

        /// <summary>Sets the fonts (12.5 px for the text and the hint) once the view's DPI is known.</summary>
        public void ApplyFonts()
        {
            var body = Font(Tokens.Body, this);
            var f = new Font(body.FontFamily, body.Size * 12.5f / 12f, body.Style, body.Unit);
            _box.Font = f;
            _hint.Font = f;
            _hint.ForeColor = Tokens.Muted;
            _box.ForeColor = Tokens.Text;
            BackColor = Parent?.BackColor ?? Tokens.Surface;
            Fit();
        }

        private void Fit()
        {
            var lines = Math.Max(1, Math.Min(MaxLines, _box.GetLineFromCharIndex(_box.TextLength) + 1 + (_box.Text.EndsWith("\n") ? 1 : 0)));
            if (lines != _lines) { _lines = lines; HeightNeeded?.Invoke(); }
            LayoutParts();
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutParts(); }

        private Rectangle PillRect => new Rectangle(0, 0, Math.Max(0, Width - Px(this, SendGap) - Px(this, SendHit) + (Px(this, SendHit) - Px(this, IconSize)) / 2), Height);

        private void LayoutParts()
        {
            int px(float v) => Px(this, v);
            var pill = PillRect;
            var hit = px(SendHit);
            // the plane's 18 px icon sits 8 px right of the pill; its hit area is a little larger, centred on it
            _send.SetBounds(pill.Right + px(SendGap) - (hit - px(IconSize)) / 2, Height - px(PillH) + (px(PillH) - hit) / 2, hit, hit);
            var emoji = px(IconSize) + px(6);
            _emoji.SetBounds(pill.Right - px(IconPad) - px(IconSize) - px(3), Height - px(PillH) + (px(PillH) - emoji) / 2, emoji, emoji);
            _emoji.BackColor = PillFill;
            var line = LineHeight;
            var textW = Math.Max(px(20), _emoji.Left - px(6) - px(TextLeft));
            var top = (px(PillH) - line) / 2;
            _box.SetBounds(px(TextLeft), top, textW, Math.Max(line, Height - top * 2));
            _hint.SetBounds(px(TextLeft) - px(2.5f), top, textW, line);   // a label draws its text a little further in than a text box
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Hq(g);
            var pill = PillRect;
            if (pill.Width <= 0) return;
            var radius = Math.Min(Px(this, Radius), pill.Height / 2);
            using (var path = Rounded(new RectangleF(pill.X, pill.Y, pill.Width - 1, pill.Height - 1), radius))
            using (var fill = new SolidBrush(PillFill)) g.FillPath(fill, path);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); _box.Focus(); }

        // ---------------- the emoji picker ----------------
        private static readonly string[] Emoji =
        {
            "\U0001F600", "\U0001F604", "\U0001F602", "\U0001F60A", "\U0001F60D", "\U0001F914", "\U0001F62E", "\U0001F622",
            "\U0001F44D", "\U0001F44E", "\U0001F44F", "\U0001F64F", "\U0001F4AA", "\U0001F44B", "\U0001F389", "\U0001F525",
            "❤️", "✅", "❌", "⭐", "\U0001F4F7", "\U0001F4E6", "\U0001F4B0", "⏰",
        };

        private void ShowEmoji()
        {
            int px(float v) => Px(this, v);
            var cell = px(34);
            var grid = new TableLayoutPanel { ColumnCount = 8, RowCount = Emoji.Length / 8, Padding = new Padding(px(6)), BackColor = Tokens.Surface, Margin = Padding.Empty };
            var drop = new ToolStripDropDown { Padding = Padding.Empty, DropShadowEnabled = true };
            var emojiFont = new Font("Segoe UI Emoji", 9.75f * Px(this, 100) / 100f, GraphicsUnit.Point);
            foreach (var em in Emoji)
            {
                var chosen = em;
                var l = new Label { Text = em, Font = emojiFont, Size = new Size(cell, cell), TextAlign = ContentAlignment.MiddleCenter, Margin = Padding.Empty, Cursor = Cursors.Hand };
                l.MouseEnter += (s, e) => l.BackColor = PillFill;
                l.MouseLeave += (s, e) => l.BackColor = Tokens.Surface;
                l.Click += (s, e) => { drop.Close(); Insert(chosen); };
                grid.Controls.Add(l);
            }
            grid.Size = new Size(cell * 8 + px(12), cell * grid.RowCount + px(12));
            var host = new ToolStripControlHost(grid) { Padding = Padding.Empty, Margin = Padding.Empty, AutoSize = false, Size = grid.Size };
            drop.Items.Add(host);
            drop.Closed += (s, e) => { _picker = null; BeginInvoke(new Action(() => { drop.Dispose(); emojiFont.Dispose(); })); };
            _picker = drop;
            var at = PointToScreen(new Point(Math.Max(0, PillRect.Right - grid.Width), -grid.Height - px(6)));
            drop.Show(at);
        }

        private void Insert(string text)
        {
            var at = _box.SelectionStart;
            _box.SelectedText = text;
            _box.SelectionStart = at + text.Length;
            _box.Focus();
        }

        // =====================================================================================
        // A small icon button (smiley, paper plane): drawn, so the theme's button styling never touches it
        // =====================================================================================
        private sealed class IconButton : Control
        {
            public enum Glyph { Smiley, Send }

            private readonly Glyph _glyph;
            private bool _hot, _active;

            public IconButton(Glyph glyph)
            {
                _glyph = glyph;
                Tag = "own";
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
                Cursor = Cursors.Hand;
                AccessibleRole = AccessibleRole.PushButton;
            }

            /// <summary>The plane turns amber once there is something to send.</summary>
            public bool Active
            {
                get => _active;
                set { if (_active == value) return; _active = value; Invalidate(); }
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hot = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = false; Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(BackColor.A == 0 ? Parent?.BackColor ?? Tokens.Surface : BackColor);
                Hq(g);
                var s = Px(this, IconSize);
                var r = new RectangleF((Width - s) / 2f, (Height - s) / 2f, s, s);
                var color = _glyph == Glyph.Send ? (_active ? SendReady : _hot ? Tokens.Text : Tokens.Muted) : (_hot ? Tokens.Text : Tokens.Muted);
                using (var pen = new Pen(color, Math.Max(1.3f, Px(this, 1.5f))) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    if (_glyph == Glyph.Smiley)
                    {
                        var inset = s * 0.06f;
                        var face = RectangleF.Inflate(r, -inset, -inset);
                        g.DrawEllipse(pen, face);
                        var eye = s * 0.09f;
                        using (var b = new SolidBrush(color))
                        {
                            g.FillEllipse(b, face.X + face.Width * 0.33f - eye / 2, face.Y + face.Height * 0.38f - eye / 2, eye, eye);
                            g.FillEllipse(b, face.X + face.Width * 0.67f - eye / 2, face.Y + face.Height * 0.38f - eye / 2, eye, eye);
                        }
                        g.DrawArc(pen, face.X + face.Width * 0.28f, face.Y + face.Height * 0.36f, face.Width * 0.44f, face.Height * 0.36f, 20, 140);
                    }
                    else
                    {
                        // a paper plane pointing up-right: the outline and the fold to its tail
                        var tip = new PointF(r.Right - s * 0.04f, r.Top + s * 0.04f);
                        var left = new PointF(r.Left + s * 0.04f, r.Top + s * 0.42f);
                        var tail = new PointF(r.Left + s * 0.58f, r.Bottom - s * 0.04f);
                        var fold = new PointF(r.Left + s * 0.44f, r.Top + s * 0.56f);
                        using (var plane = new GraphicsPath())
                        {
                            plane.AddPolygon(new[] { tip, left, fold, tail });
                            if (_active) using (var b = new SolidBrush(Color.FromArgb(40, color))) g.FillPath(b, plane);
                            g.DrawPath(pen, plane);
                        }
                        g.DrawLine(pen, fold, tip);
                    }
                }
            }
        }
    }
}
