using System;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Dialogs;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>
    /// Shell 1 (plan 5.1): espresso brand panel with the Aperture lockup on the left, the sign-in form on the
    /// right. Username and password only: usernames are unique across all stores, so the API finds the store.
    /// </summary>
    public partial class LoginForm : Form
    {
        // Messages exactly as in plan 5.1 (the API sends the other two).
        private const string Unreachable = "Can't reach the server. Check your internet connection.";

        public LoginForm()
        {
            InitializeComponent();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            UiTheme.Apply(this);
            var area = Screen.FromControl(this).WorkingArea;   // never wider than the screen
            if (Width > area.Width) { Width = area.Width; Left = area.Left; }
            ApplySplit();
            txtUsername.Focus();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ApplySplit();
        }

        /// <summary>
        /// Small screens: below 760 px the brand panel shrinks to a 120 px strip that keeps only the mark,
        /// and the form side takes the rest (it never gets narrower than its 340 px fields).
        /// </summary>
        private void ApplySplit()
        {
            if (tlpSplit == null || tlpSplit.ColumnStyles.Count < 2) return;
            var narrow = ClientSize.Width < LogicalToDeviceUnits(760);
            tlpSplit.SuspendLayout();
            tlpSplit.ColumnStyles[0] = narrow ? new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(120)) : new ColumnStyle(SizeType.Percent, 50F);
            tlpSplit.ColumnStyles[1] = narrow ? new ColumnStyle(SizeType.Percent, 100F) : new ColumnStyle(SizeType.Percent, 50F);
            lblWordmark.Visible = lblLockupCaption.Visible = lblHeadline.Visible = !narrow;   // the strip keeps only the mark
            tlpSplit.ResumeLayout(true);
        }

        private async void btnSignIn_Click(object sender, EventArgs e)
        {
            UiTheme.ShowMessage(lblError, "", isError: true);
            if (string.IsNullOrWhiteSpace(txtUsername.Text) || txtPassword.TextLength == 0)
            {
                UiTheme.ShowMessage(lblError, "Enter your username and password.", isError: true);
                (string.IsNullOrWhiteSpace(txtUsername.Text) ? txtUsername : txtPassword).Focus();
                return;
            }

            btnSignIn.Enabled = false;
            UseWaitCursor = true;
            try
            {
                var login = await ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest
                {
                    Username = txtUsername.Text.Trim(),
                    Password = txtPassword.Text
                });
                Session.Start(login);
                if (login.MustChangePassword)
                {
                    // a temporary password from the admin: the user chooses their own before the app opens (plan 5.11)
                    using (var choose = new Aperture_CRM.Views.Shared.Dialogs.ChangePasswordDialog(txtPassword.Text))
                        if (choose.ShowDialog(this) != DialogResult.OK)
                        {
                            Session.End();
                            txtPassword.Clear();
                            UiTheme.ShowMessage(lblError, "Choose your own password to finish signing in.", isError: true);
                            return;
                        }
                }
                txtPassword.Clear();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (ApiException ex)
            {
                txtPassword.Clear();
                txtPassword.Focus();
                UiTheme.ShowMessage(lblError, ex.IsUnreachable ? Unreachable : ex.Message, isError: true);
            }
            finally
            {
                UseWaitCursor = false;
                btnSignIn.Enabled = true;
            }
        }
    }
}
