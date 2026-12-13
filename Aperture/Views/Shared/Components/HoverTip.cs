using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Aperture_CRM.Themes;
using static Aperture_CRM.Themes.UiTheme;

namespace Aperture_CRM.Views.Shared.Components
{
    /// <summary>
    /// A small one-line hover tip in the app's own style: 11 px text (Caption), 6 px by 8 px padding, 6 px corners, a thin
    /// border. Windows' own tooltip uses the system font, which reads larger than the grid rows behind it. Like the chart
    /// card, it sits on the form, never takes the mouse and flips to stay inside the window.
    /// </summary>
    public static class HoverTip
    {
        private static readonly ConditionalWeakTable<Form, Tip> Tips = new ConditionalWeakTable<Form, Tip>();

        /// <summary>Shows <paramref name="text"/> just below <paramref name="anchor"/>, left edges aligned (client coordinates of <paramref name="over"/>).</summary>
        public static void Show(Control over, Rectangle anchor, string text)
        {
            var form = over?.FindForm();
            if (form == null || string.IsNullOrEmpty(text)) { Hide(over); return; }
            var tip = Tips.GetValue(form, f => new Tip());
            if (tip.Parent != form) form.Controls.Add(tip);
            tip.Set(text);
            var gap = Px(over, Tokens.S1);
            var at = form.PointToClient(over.PointToScreen(new Point(anchor.Left, anchor.Bottom)));
            var x = at.X;
            var y = at.Y + gap;
            if (y + tip.Height > form.ClientSize.Height - gap)
                y = form.PointToClient(over.PointToScreen(new Point(0, anchor.Top))).Y - gap - tip.Height;
            x = Math.Max(gap, Math.Min(x, form.ClientSize.Width - tip.Width - gap));
            tip.Location = new Point(x, Math.Max(0, y));
            tip.Visible = true;
            tip.BringToFront();
        }

        public static void Hide(Control over)
        {
            var form = over?.FindForm();
            if (form != null && Tips.TryGetValue(form, out var tip)) tip.Visible = false;
        }

        /// <summary>What the tip shows now, or null when hidden (for checks).</summary>
        public static string Text(Control over)
        {
            var form = over?.FindForm();
            return form != null && Tips.TryGetValue(form, out var tip) && tip.Visible ? tip.Text : null;
        }

        private sealed class Tip : Control
        {
            public Tip()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                Visible = false;
                TabStop = false;
                Name = "tipHover";
            }

            public void Set(string text)
            {
                Text = text;
                Font = UiTheme.Font(Tokens.Caption, this);
                var size = TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                Size = new Size(size.Width + Px(this, 8) * 2, size.Height + Px(this, 6) * 2);
                using (var path = Rounded(new Rectangle(0, 0, Width, Height), Px(this, 6))) Region = new Region(path);
                Invalidate();
            }

            protected override void WndProc(ref Message m)
            {
                const int WM_NCHITTEST = 0x84, HTTRANSPARENT = -1;
                if (m.Msg == WM_NCHITTEST) { m.Result = (IntPtr)HTTRANSPARENT; return; }
                base.WndProc(ref m);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                Hq(g);
                g.Clear(Tokens.Surface);
                using (var path = Rounded(Half(new Rectangle(0, 0, Width - 1, Height - 1)), Px(this, 6)))
                using (var pen = new Pen(Tokens.LineStrong)) g.DrawPath(pen, path);
                TextRenderer.DrawText(g, Text, Font, new Rectangle(Px(this, 8), Px(this, 6), Width - Px(this, 16), Height - Px(this, 12)),
                    Tokens.Text, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
            }
        }
    }
}
