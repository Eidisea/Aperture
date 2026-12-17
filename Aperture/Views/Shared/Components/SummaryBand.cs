using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Aperture_CRM.Themes;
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
    /// U3 (redesign spec, Home): the sage summary band at the top of Home. On the left, sales for the last seven days as
    /// bars (today solid graphite, the other days hatched); then four numbers, each a door to the records behind it
    /// ("every number is a door"). Hover shows the hand and a tint; Tab focuses the band, the arrows pick a number,
    /// Enter opens it.
    /// </summary>
    public sealed class SummaryBand : Control
    {
        private IList<(DateTime Day, decimal Amount)> _days = new List<(DateTime, decimal)>();
        private IList<BigNum> _numbers = new List<BigNum>();
        private Action[] _open = new Action[0];
        private int _hot = -1, _focus = 0;
        private readonly ToolTip _tip = new ToolTip { InitialDelay = 300 };
        private int _tipBar = -1;

        public SummaryBand()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                     | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            TabStop = true;
            AccessibleRole = AccessibleRole.Grouping;
            AccessibleName = "Summary";
            Disposed += (s, e) => _tip.Dispose();
        }

        /// <summary>The bars: one entry per day, oldest first, today last.</summary>
        public void SetDays(IList<(DateTime Day, decimal Amount)> days)
        {
            _days = days ?? new List<(DateTime, decimal)>();
            Invalidate();
        }

        /// <summary>The numbers and what each opens (null: not a door for this role).</summary>
        public void SetNumbers(IList<BigNum> numbers, Action[] open)
        {
            _numbers = numbers ?? new List<BigNum>();
            _open = open ?? new Action[0];
            AccessibleDescription = string.Join(". ", _numbers.Select(n => $"{n.Label}: {n.Value}"));
            Invalidate();
        }

        // ---------------- geometry ----------------
        private int Gap => Px(this, Tokens.S3);                      // space under the band, before the cards
        private Rectangle Band => new Rectangle(0, 0, Width - 1, Height - 1 - Gap);
        private int ChartWidth => _days.Count == 0 ? 0 : Px(this, 220);

        private Rectangle Cell(int i)
        {
            var band = Band;
            var pad = Px(this, 20);
            var left = band.X + pad + (ChartWidth > 0 ? ChartWidth + pad : 0);
            var w = (band.Right - pad - left) / (float)Math.Max(1, _numbers.Count);
            return new Rectangle((int)(left + i * w), band.Y + Px(this, 4), (int)w, band.Height - Px(this, 8));
        }

        private bool IsDoor(int i) => i >= 0 && i < _open.Length && _open[i] != null;

        private int HitNumber(Point p)
        {
            for (var i = 0; i < _numbers.Count; i++) if (Cell(i).Contains(p)) return i;
            return -1;
        }

        private RectangleF Bar(int i, out RectangleF slot)
        {
            var band = Band;
            var pad = Px(this, 20);
            var top = band.Y + Px(this, 32);
            var bottom = band.Bottom - Px(this, 22);
            var w = ChartWidth / (float)_days.Count;
            slot = new RectangleF(band.X + pad + i * w, top, w, bottom - top);
            var max = Math.Max(1m, _days.Max(d => d.Amount));
            var h = Math.Max(Px(this, 3), (float)(_days[i].Amount / max) * (bottom - top));
            var barW = Math.Min(w - Px(this, 8), Px(this, 22));
            return new RectangleF(slot.X + (w - barW) / 2, bottom - h, barW, h);
        }

        // ---------------- painting ----------------
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(ParentBack(this));
            Hq(g);
            var band = Band;
            using (var path = Rounded(Half(band), Px(this, Tokens.RBand)))
            using (var fill = new SolidBrush(Tokens.Sage))
            using (var pen = new Pen(Tokens.SageLine))
            { g.FillPath(fill, path); g.DrawPath(pen, path); }

            if (_days.Count > 0) PaintChart(g);
            PaintNumbers(g);
        }

        private void PaintChart(Graphics g)
        {
            var band = Band;
            var pad = Px(this, 20);
            const TextFormatFlags left = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            var label = Font(Tokens.Label, this);
            TextRenderer.DrawText(g, "Last 7 days", label, new Point(band.X + pad, band.Y + Px(this, 11)), Tokens.TextLabel, left);
            var total = "₱" + _days.Sum(d => d.Amount).ToString("#,##0", CultureInfo.InvariantCulture);
            var strong = Font(Tokens.BodyStrong, this);
            var tw = TextRenderer.MeasureText(g, total, strong, Size.Empty, left).Width;
            TextRenderer.DrawText(g, total, strong, new Point(band.X + pad + ChartWidth - tw, band.Y + Px(this, 10)), Tokens.Text, left);

            var day = Font(Tokens.Caption, this);
            for (var i = 0; i < _days.Count; i++)
            {
                var bar = Bar(i, out var slot);
                var today = i == _days.Count - 1;
                using (var path = TopRounded(bar, Px(this, 4)))
                {
                    if (today)
                        using (var fill = new SolidBrush(Tokens.Graphite)) g.FillPath(fill, path);
                    else
                    {
                        using (var back = new SolidBrush(Tokens.Surface)) g.FillPath(back, path);
                        using (var hatch = new HatchBrush(HatchStyle.WideUpwardDiagonal, Tokens.InputBorder, Tokens.Surface)) g.FillPath(hatch, path);
                        using (var pen = new Pen(Tokens.InputBorder)) g.DrawPath(pen, path);
                    }
                }
                var letter = today ? "Today" : _days[i].Day.ToString("ddd", CultureInfo.InvariantCulture).Substring(0, 2);
                TextRenderer.DrawText(g, letter, day, new Rectangle((int)slot.X - Px(this, 6), (int)slot.Bottom + Px(this, 4), (int)slot.Width + Px(this, 12), day.Height),
                    today ? Tokens.Text : Tokens.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }
            using (var line = new SolidBrush(Tokens.SageLine))
                g.FillRectangle(line, band.X + pad + ChartWidth + pad, band.Y + Px(this, 16), 1, band.Height - Px(this, 32));
        }

        private void PaintNumbers(Graphics g)
        {
            Font value = Font(Tokens.BigNum, this), label = Font(Tokens.BigNumLabel, this), change = Font(Tokens.BigNumChange, this);
            const TextFormatFlags one = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            for (var i = 0; i < _numbers.Count; i++)
            {
                var n = _numbers[i];
                var cell = Cell(i);
                if (IsDoor(i) && (i == _hot || (Focused && i == _focus)))
                {
                    var tint = Rectangle.Inflate(cell, -Px(this, 4), 0);
                    using (var path = Rounded(Half(tint), Px(this, Tokens.RControl)))
                    {
                        if (i == _hot) using (var fill = new SolidBrush(Color.FromArgb(150, Tokens.Surface))) g.FillPath(fill, path);
                        if (Focused && i == _focus && ShowFocusCues)
                            using (var pen = new Pen(Tokens.FocusRingColor, Px(this, Tokens.FocusEdge))) g.DrawPath(pen, path);
                    }
                }
                if (i > 0)
                    using (var line = new SolidBrush(Tokens.SageLine)) g.FillRectangle(line, cell.X, cell.Y + Px(this, 10), 1, cell.Height - Px(this, 20));
                var x = cell.X + Px(this, 18);
                var width = Math.Max(0, cell.Right - x - Px(this, 12));
                var y = cell.Y + Px(this, 7);
                TextRenderer.DrawText(g, n.Label ?? "", label, new Rectangle(x, y, width, label.Height), Tokens.TextLabel, one);
                y += label.Height + Px(this, 2);
                var valueH = (int)Math.Round(value.Size * 1.2 * DeviceDpi / 72f);
                TextRenderer.DrawText(g, n.Value ?? "", value, new Rectangle(x, y, width, valueH), Tokens.Text, one | TextFormatFlags.VerticalCenter);
                if (string.IsNullOrEmpty(n.Change)) continue;
                y += valueH;
                var color = n.Trend == Trend.Up ? Tokens.Good.Fore : n.Trend == Trend.Down ? Tokens.Error : Tokens.Muted;
                TextRenderer.DrawText(g, n.Change, change, new Rectangle(x, y, width, change.Height), color, one);
            }
        }

        private static GraphicsPath TopRounded(RectangleF r, float radius)
        {
            var d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            var p = new GraphicsPath();
            if (d < 1) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            p.CloseFigure();
            return p;
        }

        // ---------------- mouse and keys ----------------
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var hot = HitNumber(e.Location);
            if (!IsDoor(hot)) hot = -1;
            if (hot != _hot) { _hot = hot; Cursor = hot >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            var bar = -1;
            for (var i = 0; i < _days.Count; i++) { Bar(i, out var slot); if (slot.Contains(e.Location)) bar = i; }
            if (bar != _tipBar)
            {
                _tipBar = bar;
                if (bar < 0) _tip.Hide(this);
                else _tip.Show($"{_days[bar].Day.ToString("ddd, MMM d", CultureInfo.InvariantCulture)}: ₱{_days[bar].Amount.ToString("#,##0.00", CultureInfo.InvariantCulture)}",
                    this, e.X + Px(this, 12), e.Y + Px(this, 12), 4000);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _tipBar = -1;
            _tip.Hide(this);
            if (_hot >= 0) { _hot = -1; Cursor = Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            var i = HitNumber(e.Location);
            if (IsDoor(i)) _open[i]();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            if (!IsDoor(_focus)) _focus = Enumerable.Range(0, _numbers.Count).FirstOrDefault(IsDoor);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override bool IsInputKey(Keys keyData) =>
            keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            var step = e.KeyCode == Keys.Right ? 1 : e.KeyCode == Keys.Left ? -1 : 0;
            if (step != 0)
            {
                for (var i = _focus + step; i >= 0 && i < _numbers.Count; i += step)
                    if (IsDoor(i)) { _focus = i; Invalidate(); break; }
                e.Handled = true;
            }
            else if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && IsDoor(_focus))
            {
                _open[_focus]();
                e.Handled = e.SuppressKeyPress = true;
            }
        }
    }
}
