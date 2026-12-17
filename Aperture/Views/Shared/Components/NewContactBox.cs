using System;
using System.Linq;
using System.Windows.Forms;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;

namespace Aperture_CRM.Views.Shared.Components
{
    /// <summary>
    /// "+ Add contact", inline (plan 5.5, 5.7): the short contact form (Full name, Mobile number) inside the panel that
    /// needs a customer. Saving creates the contact and hands it back as a picker item; the panel picks it and carries on.
    /// </summary>
    public partial class NewContactBox : UserControl
    {
        private readonly ManageCustomersClient _client = new ManageCustomersClient();

        /// <summary>The new contact, ready to pick.</summary>
        public event Action<PickItem> ContactCreated;

        /// <summary>Cancel: the panel hides the box and goes back to the picker.</summary>
        public event Action Cancelled;

        public NewContactBox()
        {
            InitializeComponent();
        }

        /// <summary>Opens the box, starting from what was typed in the picker when it looks like a name.</summary>
        public void Start(string typed)
        {
            UiTheme.ShowFieldError(errNewContact, null, txtNewName, txtNewMobile);
            txtNewName.Text = string.IsNullOrWhiteSpace(typed) || typed.Contains(" · ") || typed.Any(char.IsDigit) ? "" : typed.Trim();
            txtNewMobile.Text = !string.IsNullOrWhiteSpace(typed) && typed.Count(char.IsDigit) >= 7 ? typed.Trim() : "";
            Visible = true;
            if (!IsDisposed && IsHandleCreated)
            {
                BeginInvoke(new Action(() =>
                {
                    if (IsDisposed || txtNewName.IsDisposed || txtNewMobile.IsDisposed) return;
                    (txtNewName.TextLength == 0 ? txtNewName : txtNewMobile).Focus();
                }));
            }
        }

        private void btnNewCancel_Click(object sender, EventArgs e)
        {
            Visible = false;
            Cancelled?.Invoke();
        }

        private async void btnNewSave_Click(object sender, EventArgs e)
        {
            UiTheme.ShowFieldError(errNewContact, null, txtNewName, txtNewMobile);
            btnNewSave.Enabled = false;
            try
            {
                // Revisions R1: offline, the contact is kept on this computer; the sale or interaction then points at it
                var pick = await _client.AddContactAsync(txtNewName.Text, txtNewMobile.Text);
                AppEvents.Raise(AppEvents.Customers);
                if (IsDisposed) return;
                Visible = false;
                ContactCreated?.Invoke(pick);
            }
            catch (InputException ex)
            {
                if (IsDisposed || txtNewName.IsDisposed || txtNewMobile.IsDisposed) return;
                var field = ex.Field == "customerName" ? (Control)txtNewName : txtNewMobile;
                UiTheme.ShowFieldError(errNewContact, ex.Message, field);
                field.Focus();
            }
            catch (ApiException ex)
            {
                if (IsDisposed || txtNewName.IsDisposed || txtNewMobile.IsDisposed) return;
                var message = ex.IsConflict ? ex.Message + " Pick them from the list above." : ex.Message;
                UiTheme.ShowFieldError(errNewContact, message, ex.Field == "customerName" ? (Control)txtNewName : txtNewMobile);
            }
            finally { if (!IsDisposed) btnNewSave.Enabled = true; }
        }
    }
}
