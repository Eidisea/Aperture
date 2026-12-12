using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Themes;
using static Aperture_CRM.Themes.UiTheme;

namespace Aperture_CRM.Views.Shared.Components
{
    /// <summary>
    /// U3 (redesign spec, status rules): a one-click change waits 5 seconds with an Undo toast before it is sent.
    /// The toast is a graphite strip at the bottom centre of the window. Undo (or Ctrl Z) cancels the call; a second change,
    /// or closing the window, sends the waiting one at once so nothing is lost.
    /// </summary>
    public sealed class UndoToast : Control
    {
        private static UndoToast _current;

        private readonly Func<Task> _commit;
        private readonly Action _undo;
        private readonly Timer _timer = new Timer { Interval = Tokens.UndoMs };
        private readonly string _message;
        private Rectangle _undoRect;
        private bool _done, _hotUndo;

        private UndoToast(string message, Func<Task> commit, Action undo)
        {
            _message = message;
            _commit = commit;
            _undo = undo;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            AccessibleRole = AccessibleRole.Alert;
            AccessibleName = message + ". Undo with Ctrl+Z.";
            _timer.Tick += async (s, e) => await CommitAsync();
        }

        /// <summary>Shows the toast over <paramref name="form"/>; <paramref name="commit"/> runs after 5 s unless Undo is pressed.</summary>
        public static void Show(Form form, string message, Func<Task> commit, Action undo)
        {
            if (form == null) { _ = commit(); return; }
            _ = _current?.CommitAsync();   // a waiting change goes now
            var toast = new UndoToast(message, commit, undo);
            _current = toast;
            form.Controls.Add(toast);
            toast.Place(form);
            toast.BringToFront();
            form.Resize += toast.OnFormResize;
            form.FormClosing += toast.OnFormClosing;
            toast._timer.Start();
        }

        /// <summary>Ctrl Z while a change waits: undo it. Returns false when nothing waits.</summary>
        public static bool UndoCurrent()
        {
            if (_current == null || _current._done) return false;
            _current.Undo();
            return true;
        }

        private void OnFormResize(object sender, EventArgs e) => Place((Form)sender);
        private void OnFormClosing(object sender, FormClosingEventArgs e) => _ = CommitAsync();

        private void Place(Form form)
        {
            var font = Font(Tokens.Body, form);
            var strong = Font(Tokens.BodyStrong, form);
            var w = TextRenderer.MeasureText(_message, font).Width + TextRenderer.MeasureText("Undo", strong).Width + Px(form, 16 + 28 + 16 + 4);
            var h = Px(form, 44);
            Size = new Size(w, h);
            Location = new Point((form.ClientSize.Width - w) / 2 + Px(form, Tokens.WSidebarLight) / 2, form.ClientSize.Height - h - Px(form, 24));
            _undoRect = new Rectangle(w - Px(form, 16) - TextRenderer.MeasureText("Undo", strong).Width - Px(form, 8), Px(form, 8), TextRenderer.MeasureText("Undo", strong).Width + Px(form, 16), h - Px(form, 16));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(ParentBack(this));
            Hq(g);
            using (var path = Rounded(Half(new Rectangle(0, 0, Width - 1, Height - 1)), Px(this, Tokens.RControl)))
            using (var fill = new SolidBrush(Tokens.Graphite)) g.FillPath(fill, path);
            TextRenderer.DrawText(g, _message, Font(Tokens.Body, this), new Rectangle(Px(this, 16), 0, _undoRect.Left - Px(this, 16), Height), Tokens.OnGraphite,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            if (_hotUndo)
                using (var path = Rounded(Half(_undoRect), Px(this, 6)))
                using (var fill = new SolidBrush(Tokens.GraphiteHover)) g.FillPath(fill, path);
            TextRenderer.DrawText(g, "Undo", Font(Tokens.BodyStrong, this), _undoRect, Tokens.Amber,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var hot = _undoRect.Contains(e.Location);
            if (hot != _hotUndo) { _hotUndo = hot; Cursor = hot ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (_hotUndo) { _hotUndo = false; Invalidate(); } }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_undoRect.Contains(e.Location)) Undo();
        }

        private void Undo()
        {
            if (_done) return;
            _done = true;
            _undo?.Invoke();
            Close();
        }

        private async Task CommitAsync()
        {
            if (_done) return;
            _done = true;
            Close();
            await _commit();
        }

        private void Close()
        {
            _timer.Stop();
            if (_current == this) _current = null;
            Visible = false;
            if (Parent is Form form)
            {
                form.Resize -= OnFormResize;
                form.FormClosing -= OnFormClosing;
                if (form.IsHandleCreated && !form.Disposing)   // not inside this control's own click or tick
                {
                    form.BeginInvoke(new Action(() => { form.Controls.Remove(this); _timer.Dispose(); Dispose(); }));
                    return;
                }
            }
            _timer.Dispose();
        }
    }
}
