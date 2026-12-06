using System.Threading.Tasks;
using Aperture_CRM.Controllers;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Shared.Dialogs
{
    /// <summary>The user card's Change password: current password, new password twice. Errors show under the field.</summary>
    public partial class ChangePasswordDialog : DialogBase
    {
        private readonly SessionController _controller = new SessionController();

        private readonly string _temporary;

        public ChangePasswordDialog() : this(null) { }

        /// <summary>
        /// With a temporary password (plan 5.11, first sign-in): the current-password field is filled in and hidden, and the
        /// dialog asks the user to choose their own before they continue.
        /// </summary>
        public ChangePasswordDialog(string temporaryPassword)
        {
            InitializeComponent();
            _temporary = temporaryPassword;
            if (_temporary == null) return;
            lblTitle.Text = "Choose your password";
            lblSubtitle.Text = "You signed in with a temporary password. Choose your own to continue.";
            txtCurrent.Text = _temporary;
            lblCurrent.Visible = txtCurrent.Visible = errCurrent.Visible = false;
            var shift = lblNew.Top - lblCurrent.Top;
            foreach (System.Windows.Forms.Control c in pnlFields.Controls) if (c.Top >= lblNew.Top) c.Top -= shift;
            ClientSize = new System.Drawing.Size(ClientSize.Width, ClientSize.Height - shift);
            btnSave.Text = "Save and continue";
            btnCancel.Text = "Sign out";
        }

        protected override async Task<bool> SaveAsync()
        {
            UiTheme.ClearFieldErrors(pnlFields);
            try
            {
                await _controller.ChangePasswordAsync(txtCurrent.Text, txtNew.Text, txtConfirm.Text);
                return true;
            }
            catch (InputException ex) { return FieldError(ex.Field == "currentPassword" ? txtCurrent : ex.Field == "newPassword" ? txtNew : txtConfirm, ex.Message); }
            catch (ApiException ex) when (ex.Field == "currentPassword") { return FieldError(txtCurrent, ex.Message); }
            catch (ApiException ex) when (ex.Field == "newPassword") { return FieldError(txtNew, ex.Message); }
        }

        private bool FieldError(System.Windows.Forms.Control field, string message)
        {
            UiTheme.SetFieldError(field, message);
            field.Focus();
            return false;
        }
    }
}
