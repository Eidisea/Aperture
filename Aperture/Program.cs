using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;
using static Aperture_CRM.Themes.UiTheme;

namespace Aperture_CRM
{
    internal static class Program
    {
        private static readonly object LogLock = new object();
        private static bool _handlingError;

        private static string CrashLogPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Aperture CRM", "crash.log");

        /// <summary>
        /// Fonts first (before any form exists), then sign in, then the shell. "Sign out" returns to sign-in.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
            UiTheme.LoadFonts();

#if DEBUG
            // Debug builds only: the Phase 2 component gallery ("Aperture CRM.exe --gallery").
            if (Environment.GetCommandLineArgs().Contains("--gallery"))
            {
                Application.Run(new Views.Shared.Debug.ComponentGallery());
                return;
            }
#endif

            string notice = null;   // why the last session ended (a suspended store), shown on the sign-in window
            while (true)
            {
                using (var login = new LoginForm { Notice = notice })
                {
                    if (login.ShowDialog() != DialogResult.OK) return;
                }

                using (var shell = new MainShellForm())
                {
                    Application.Run(shell);
                    if (!shell.LoggedOut) return;
                    notice = shell.EndedMessage;
                }
            }
        }

        private static void OnThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            HandleUnhandled("UI thread", e.Exception, isTerminating: false);
        }

        private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception ?? new Exception(Convert.ToString(e.ExceptionObject));
            HandleUnhandled("AppDomain", ex, e.IsTerminating);
        }

        private static void HandleUnhandled(string source, Exception ex, bool isTerminating)
        {
            LogException(source, ex);
            if (isTerminating || _handlingError) return;
            _handlingError = true;
            try
            {
                var form = FindActiveForm();
                if (form == null) return;
                Action show = () =>
                {
                    if (form.IsDisposed || !form.IsHandleCreated) return;
                    ErrorBannerToast.Show(form, "Something went wrong. The error was logged, so you can keep working or try again.");
                };
                if (form.InvokeRequired) form.BeginInvoke(show);
                else show();
            }
            catch { /* never recurse out of the global error handler */ }
            finally { _handlingError = false; }
        }

        private static Form FindActiveForm()
        {
            var active = Form.ActiveForm;
            if (active != null && !active.IsDisposed && active.IsHandleCreated) return active;
            for (var i = Application.OpenForms.Count - 1; i >= 0; i--)
            {
                var f = Application.OpenForms[i];
                if (f != null && !f.IsDisposed && f.IsHandleCreated) return f;
            }
            return null;
        }

        private static void LogException(string source, Exception ex)
        {
            try
            {
                var path = CrashLogPath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var entry = $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}] [{source}] {ex?.GetType().FullName}: {ex?.Message}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}";
                lock (LogLock) File.AppendAllText(path, entry);
            }
            catch { /* logging must never crash the app */ }
        }

        /// <summary>
        /// In-app dismissible error banner styled with Tokens.Bad / ErrorLine (same bottom-center strip pattern as UndoToast;
        /// never uses MessageBox). Keeps the application running after a caught UI exception.
        /// </summary>
        private sealed class ErrorBannerToast : Control
        {
            private static ErrorBannerToast _current;
            private readonly string _message;
            private readonly Timer _timer = new Timer { Interval = 8000 };
            private Rectangle _dismissRect;
            private bool _hotDismiss, _closed;

            private ErrorBannerToast(string message)
            {
                _message = message;
                Name = "toastGlobalError";
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
                AccessibleRole = AccessibleRole.Alert;
                AccessibleName = message;
                _timer.Tick += (s, e) => Dismiss();
            }

            public static void Show(Form form, string message)
            {
                _current?.Dismiss();
                var toast = new ErrorBannerToast(message);
                _current = toast;
                form.Controls.Add(toast);
                toast.Place(form);
                toast.BringToFront();
                form.Resize += toast.OnFormResize;
                form.FormClosing += toast.OnFormClosing;
                toast._timer.Start();
            }

            private void OnFormResize(object sender, EventArgs e) => Place((Form)sender);
            private void OnFormClosing(object sender, FormClosingEventArgs e) => Dismiss();

            private void Place(Form form)
            {
                if (_closed || form.IsDisposed) return;
                var body = Font(Tokens.Body, form);
                var strong = Font(Tokens.BodyStrong, form);
                var dismissW = TextRenderer.MeasureText("Dismiss", strong).Width + Px(form, 16);
                var maxW = Math.Max(Px(form, 260), form.ClientSize.Width - Px(form, 48));
                var desiredW = TextRenderer.MeasureText(_message, body).Width + dismissW + Px(form, 48);
                var w = Math.Min(maxW, desiredW);
                var h = Px(form, 44);
                Size = new Size(w, h);
                Location = new Point(Math.Max(Px(form, 16), (form.ClientSize.Width - w) / 2), Math.Max(Px(form, 16), form.ClientSize.Height - h - Px(form, 24)));
                _dismissRect = new Rectangle(w - Px(form, 12) - dismissW, Px(form, 8), dismissW, h - Px(form, 16));
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(ParentBack(this));
                Hq(g);
                var rect = Half(new Rectangle(0, 0, Width - 1, Height - 1));
                using (var path = Rounded(rect, Px(this, Tokens.RControl)))
                using (var fill = new SolidBrush(Tokens.Bad.Back))
                using (var pen = new Pen(Tokens.ErrorLine, 1f))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(pen, path);
                }
                TextRenderer.DrawText(g, _message, Font(Tokens.Body, this), new Rectangle(Px(this, 16), 0, Math.Max(10, _dismissRect.Left - Px(this, 20)), Height),
                    Tokens.Bad.Fore, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                if (_hotDismiss)
                    using (var path = Rounded(Half(_dismissRect), Px(this, 6)))
                    using (var fill = new SolidBrush(Color.FromArgb(24, Tokens.Bad.Fore))) g.FillPath(fill, path);
                TextRenderer.DrawText(g, "Dismiss", Font(Tokens.BodyStrong, this), _dismissRect, Tokens.Bad.Fore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                var hot = _dismissRect.Contains(e.Location);
                if (hot != _hotDismiss) { _hotDismiss = hot; Cursor = hot ? Cursors.Hand : Cursors.Default; Invalidate(); }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (_hotDismiss) { _hotDismiss = false; Invalidate(); }
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                if (_dismissRect.Contains(e.Location)) Dismiss();
            }

            private void Dismiss()
            {
                if (_closed) return;
                _closed = true;
                _timer.Stop();
                _timer.Dispose();
                if (_current == this) _current = null;
                if (Parent is Form form)
                {
                    form.Resize -= OnFormResize;
                    form.FormClosing -= OnFormClosing;
                    form.Controls.Remove(this);
                }
                Dispose();
            }
        }
    }
}
