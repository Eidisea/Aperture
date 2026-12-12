using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Themes;
using static Aperture_CRM.Themes.UiTheme;

namespace Aperture_CRM.Views.Manage_Retention_Actions
{
    /// <summary>
    /// U6 (redesign spec, Retention): the Actions tab's Board view. Four columns, Pending, Retained, No response and Lost,
    /// one card per action. Dragging a Pending card to another column asks for Record outcome with that outcome chosen
    /// (<see cref="OutcomeDropped"/>); nothing changes until it is saved there. The selected card turns graphite and shows
    /// the risk reason, the KPI or graph it came from and any email sent for it (<see cref="DetailLoader"/>).
    /// Click selects, double-click or Enter opens; the arrow keys move between cards and columns.
    /// </summary>
    public sealed class ActionBoard : Control
    {
        public static readonly string[] Columns = { "Pending", "Retained", "No response", "Lost" };

        private List<ActionListRow> _rows = new List<ActionListRow>();
        private readonly Dictionary<int, string[]> _details = new Dictionary<int, string[]>();
        private ActionListRow _selected, _hot, _drag;
        private Point _down;
        private bool _dragging;
        private Point _dragAt;
        private int _scroll;
        private string _note;

        /// <summary>A Pending card dropped on another column: (row, outcome).</summary>
        public event Action<ActionListRow, string> OutcomeDropped;

        /// <summary>Double-click or Enter on a card.</summary>
        public event Action<ActionListRow> Opened;

        /// <summary>Loads the selected card's extra lines (risk reason, source, email), once per card.</summary>
        public Func<int, Task<string[]>> DetailLoader { get; set; }

        public ActionBoard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                     | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            AccessibleRole = AccessibleRole.List;
            AccessibleName = "Retention actions board";
        }

        public ActionListRow Selected => _selected;

        /// <summary>The cards, and a note under the board ("Showing the latest 100 of 240").</summary>
        public void SetRows(IEnumerable<ActionListRow> rows, string note = null)
        {
            var keep = _selected?.ActionId;
            _rows = (rows ?? Enumerable.Empty<ActionListRow>()).ToList();
            _note = note;
            _selected = _rows.FirstOrDefault(r => r.ActionId == keep);
            _details.Clear();
            _scroll = 0;
            if (_selected != null) _ = LoadDetailAsync(_selected);
            Invalidate();
        }

        // ---------------- geometry ----------------
        private int P(float v) => Px(this, v);
        private int ColGap => P(Tokens.S3);
        private int HeadH => P(36);
        private int Pad => P(10);

        private Rectangle Column(int i)
        {
            var w = (Width - ColGap * (Columns.Length - 1)) / Columns.Length;
            return new Rectangle(i * (w + ColGap), 0, w, Height - (string.IsNullOrEmpty(_note) ? 0 : P(24)));
        }

        private IEnumerable<ActionListRow> In(int col) => _rows.Where(r => ColumnOf(r) == col);

        private static int ColumnOf(ActionListRow r)
        {
            var i = Array.IndexOf(Columns, r.Status);
            return i < 0 ? 0 : i;
        }

        private string[] Lines(ActionListRow r)
        {
            var lines = new List<string> { r.Action, string.IsNullOrEmpty(r.Due) ? r.AssignedTo : $"Due {r.Due} · {r.AssignedTo}" };
            if (r == _selected) lines.AddRange(_details.TryGetValue(r.ActionId, out var d) ? d : new[] { "Loading…" });
            return lines.ToArray();
        }

        private int CardHeight(ActionListRow r, int width)
        {
            using (var g = CreateGraphics())
            {
                var body = Font(Tokens.Caption, this);
                var h = Pad + TextRenderer.MeasureText(g, r.CustomerName, Font(Tokens.BodyStrong, this)).Height + P(2);
                foreach (var line in Lines(r))
                    h += TextRenderer.MeasureText(g, line, body, new Size(width - Pad * 2, 0), TextFormatFlags.WordBreak).Height + P(1);
                return h + Pad;
            }
        }

        /// <summary>Each card's rectangle, column by column, with the board's scroll applied.</summary>
        private IEnumerable<(ActionListRow Row, Rectangle Rect)> Cards()
        {
            for (var c = 0; c < Columns.Length; c++)
            {
                var col = Column(c);
                var y = col.Top + HeadH - _scroll;
                foreach (var r in In(c))
                {
                    var h = CardHeight(r, col.Width - P(12));
                    yield return (r, new Rectangle(col.Left + P(6), y, col.Width - P(12), h));
                    y += h + P(6);
                }
            }
        }

        private int ContentHeight()
        {
            var most = 0;
            for (var c = 0; c < Columns.Length; c++)
            {
                var col = Column(c);
                most = Math.Max(most, HeadH + In(c).Sum(r => CardHeight(r, col.Width - P(12)) + P(6)));
            }
            return most;
        }

        private ActionListRow CardAt(Point p) => Cards().Where(x => x.Rect.Contains(p) && x.Rect.Top >= Column(0).Top + HeadH - P(2)).Select(x => x.Row).FirstOrDefault();

        private int ColumnAt(Point p)
        {
            for (var c = 0; c < Columns.Length; c++) if (Column(c).Contains(p)) return c;
            return -1;
        }

        // ---------------- painting ----------------
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? Tokens.Surface);
            var target = _dragging ? ColumnAt(_dragAt) : -1;
            for (var c = 0; c < Columns.Length; c++)
            {
                var col = Column(c);
                var drop = _dragging && target == c && c != 0 && _drag != null && _drag.Status == "Pending";
                using (var path = Rounded(col, P(Tokens.RCard)))
                using (var fill = new SolidBrush(drop ? Tokens.AmberSoft : Tokens.Tile))
                {
                    g.FillPath(fill, path);
                    if (drop) using (var pen = new Pen(Tokens.Amber, P(1.5f)) { DashStyle = DashStyle.Dash }) g.DrawPath(pen, path);
                }
                var head = new Rectangle(col.Left + P(12), col.Top, col.Width - P(24), HeadH);
                var title = Font(Tokens.CardTitle, this);
                var size = TextRenderer.MeasureText(g, Columns[c], title);
                TextRenderer.DrawText(g, Columns[c], title, head, Tokens.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
                var count = In(c).Count().ToString();
                var small = Font(Tokens.Caption, this);
                TextRenderer.DrawText(g, count, small, new Rectangle(head.Left + size.Width + P(6), head.Top, P(40), head.Height), Tokens.Muted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
                if (!In(c).Any())
                    TextRenderer.DrawText(g, c == 0 ? "Nothing pending" : "None yet", small, new Rectangle(col.Left, col.Top + HeadH, col.Width, P(40)), Tokens.Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            var clip = new Rectangle(0, HeadH, Width, Column(0).Bottom - HeadH - P(6));
            g.SetClip(clip);
            foreach (var (row, rect) in Cards())
            {
                if (rect.Bottom < clip.Top || rect.Top > clip.Bottom) continue;
                if (_dragging && row == _drag) { DrawGhostSlot(g, rect); continue; }
                DrawCard(g, row, rect);
            }
            g.ResetClip();

            if (_dragging && _drag != null)
            {
                var w = Column(0).Width - P(12);
                var rect = new Rectangle(_dragAt.X - w / 2, _dragAt.Y - P(16), w, CardHeight(_drag, w));
                DrawCard(g, _drag, rect, lifted: true);
            }
            if (!string.IsNullOrEmpty(_note))
                TextRenderer.DrawText(g, _note, Font(Tokens.Caption, this), new Rectangle(0, Height - P(22), Width, P(22)), Tokens.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private void DrawGhostSlot(Graphics g, Rectangle rect)
        {
            using (var path = Rounded(rect, P(Tokens.RControl)))
            using (var pen = new Pen(Tokens.LineStrong, P(1)) { DashStyle = DashStyle.Dash })
                g.DrawPath(pen, path);
        }

        private void DrawCard(Graphics g, ActionListRow row, Rectangle rect, bool lifted = false)
        {
            var selected = row == _selected && !lifted;
            var back = selected ? Tokens.Graphite : row == _hot ? Tokens.RowHover : Tokens.Surface;
            using (var path = Rounded(rect, P(Tokens.RControl)))
            {
                if (lifted) using (var shadow = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) { g.TranslateTransform(0, P(3)); g.FillPath(shadow, path); g.ResetTransform(); }
                using (var fill = new SolidBrush(back)) g.FillPath(fill, path);
                if (!selected) using (var pen = new Pen(Focused && row == _selected ? Tokens.Graphite : Tokens.Line, P(1))) g.DrawPath(pen, path);
            }
            var fore = selected ? Tokens.OnGraphite : Tokens.Text;
            var muted = selected ? Tokens.OnGraphiteMuted : Tokens.Muted;
            var inner = Rectangle.Inflate(rect, -Pad, -Pad);
            var name = Font(Tokens.BodyStrong, this);
            var y = inner.Top;
            var nameH = TextRenderer.MeasureText(g, row.CustomerName, name).Height;
            var overdue = (row.Due ?? "").Contains("overdue");
            var tag = overdue && !selected ? "Overdue" : null;
            var tagW = tag == null ? 0 : TextRenderer.MeasureText(g, tag, Font(Tokens.Chip, this)).Width + P(14);
            TextRenderer.DrawText(g, row.CustomerName, name, new Rectangle(inner.Left, y, inner.Width - tagW, nameH), fore,
                TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            if (tag != null) DrawPill(g, new Rectangle(inner.Right - tagW + P(4), y, tagW - P(4), nameH), tag, Tokens.Bad, this);
            y += nameH + P(2);
            var body = Font(Tokens.Caption, this);
            var lines = Lines(row);
            for (var i = 0; i < lines.Length; i++)
            {
                var h = TextRenderer.MeasureText(g, lines[i], body, new Size(inner.Width, 0), TextFormatFlags.WordBreak).Height;
                TextRenderer.DrawText(g, lines[i], body, new Rectangle(inner.Left, y, inner.Width, h), i == 0 ? fore : muted,
                    TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                y += h + P(1);
            }
        }

        // ---------------- selection and details ----------------
        private void Select(ActionListRow row)
        {
            if (row == _selected) return;
            _selected = row;
            AccessibleDescription = row == null ? null : $"{row.CustomerName}, {row.Action}, {row.Status}";
            if (row != null) { _ = LoadDetailAsync(row); ScrollIntoView(row); }
            Invalidate();
        }

        private async Task LoadDetailAsync(ActionListRow row)
        {
            if (DetailLoader == null || _details.ContainsKey(row.ActionId)) return;
            try
            {
                var lines = await DetailLoader(row.ActionId);
                if (IsDisposed) return;
                _details[row.ActionId] = lines ?? new string[0];
            }
            catch (Exception ex) when (ex is Services.ApiException || ex is InvalidOperationException)
            {
                _details[row.ActionId] = new[] { "Couldn't load the details. Open the action to see them." };
            }
            Invalidate();
        }

        private void ScrollIntoView(ActionListRow row)
        {
            var card = Cards().FirstOrDefault(x => x.Row == row);
            if (card.Row == null) return;
            var bottom = Column(0).Bottom - P(6);
            if (card.Rect.Top < HeadH) _scroll -= HeadH - card.Rect.Top;
            else if (card.Rect.Bottom > bottom) _scroll += card.Rect.Bottom - bottom;
            ClampScroll();
        }

        private void ClampScroll() => _scroll = Math.Max(0, Math.Min(_scroll, Math.Max(0, ContentHeight() - (Column(0).Height - P(6)))));

        // ---------------- mouse ----------------
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left) return;
            var row = CardAt(e.Location);
            Select(row);
            _drag = row;
            _down = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_drag != null && e.Button == MouseButtons.Left)
            {
                if (!_dragging && (Math.Abs(e.X - _down.X) > SystemInformation.DragSize.Width || Math.Abs(e.Y - _down.Y) > SystemInformation.DragSize.Height))
                    _dragging = _drag.Status == "Pending";   // only a Pending action can be given an outcome
                if (_dragging) { _dragAt = e.Location; Cursor = Cursors.SizeAll; Invalidate(); return; }
            }
            var hot = CardAt(e.Location);
            if (hot != _hot) { _hot = hot; Cursor = hot != null ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging && _drag != null)
            {
                var col = ColumnAt(e.Location);
                var row = _drag;
                _dragging = false;
                _drag = null;
                Cursor = Cursors.Default;
                Invalidate();
                if (col > 0) OutcomeDropped?.Invoke(row, Columns[col]);
                return;
            }
            _drag = null;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hot != null) { _hot = null; Invalidate(); }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            var row = CardAt(e.Location);
            if (row != null) Opened?.Invoke(row);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _scroll -= e.Delta / 120 * P(48);
            ClampScroll();
            Invalidate();
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); ClampScroll(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        // ---------------- keyboard ----------------
        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Up: case Keys.Down: case Keys.Left: case Keys.Right: return true;
            }
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_rows.Count == 0) return;
            if (_selected == null) { Select(_rows.OrderBy(ColumnOf).First()); e.Handled = true; return; }
            var col = ColumnOf(_selected);
            var list = In(col).ToList();
            var at = list.IndexOf(_selected);
            switch (e.KeyCode)
            {
                case Keys.Up: if (at > 0) Select(list[at - 1]); break;
                case Keys.Down: if (at < list.Count - 1) Select(list[at + 1]); break;
                case Keys.Left: case Keys.Right:
                    var step = e.KeyCode == Keys.Left ? -1 : 1;
                    for (var c = col + step; c >= 0 && c < Columns.Length; c += step)
                    {
                        var other = In(c).ToList();
                        if (other.Count == 0) continue;
                        Select(other[Math.Min(at, other.Count - 1)]);
                        break;
                    }
                    break;
                case Keys.Enter: Opened?.Invoke(_selected); break;
                default: return;
            }
            e.Handled = true;
        }
    }
}
