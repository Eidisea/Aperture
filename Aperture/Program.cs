using System;
using System.Linq;
using System.Windows.Forms;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;

namespace Aperture_CRM
{
    internal static class Program
    {
        /// <summary>
        /// Fonts first (before any form exists), then sign in, then the shell. "Sign out" returns to sign-in.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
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
    }
}
