using System;
using System.Linq;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Themes;

namespace Aperture_CRM.Views.Shared.Components
{
    /// <summary>
    /// "+ Add contact", inline (plan 5.5, 5.7): the short contact form (Full name, Mobile number) inside the panel that
    /// needs a customer. Saving creates the contact and hands it back as a picker item; the panel picks it and carries on.
    /// </summary>
    public partial class NewContactBox : UserControl
    {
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
            BeginInvoke(new Action(() => (txtNewName.TextLength == 0 ? txtNewName : txtNewMobile).Focus()));
        }

        private void btnNewCancel_Click(object sender, EventArgs e)
        {
            Visible = false;
            Cancelled?.Invoke();
        }

        private async void btnNewSave_Click(object sender, EventArgs e)
        {
            UiTheme.ShowFieldError(errNewContact, null, txtNewName, txtNewMobile);
            var name = txtNewName.Text.Trim();
            var digits = new string(txtNewMobile.Text.Where(char.IsDigit).ToArray());
            if (name.Length == 0) { UiTheme.ShowFieldError(errNewContact, "Enter the full name.", txtNewName); txtNewName.Focus(); return; }
            if (digits.Length != 11 || !digits.StartsWith("09"))
            {
                UiTheme.ShowFieldError(errNewContact, "Enter the 11-digit mobile number, like 0917 555 0142.", txtNewMobile);
                txtNewMobile.Focus();
                return;
            }
            btnNewSave.Enabled = false;
            try
            {
                var body = new CustomerSave { CustomerName = name, ContactNumber = txtNewMobile.Text.Trim() };
                var summary = new Newtonsoft.Json.Linq.JObject { ["name"] = name, ["mobile"] = body.ContactNumber };
                // Revisions R1: offline, the contact is kept on this computer; the sale or interaction then points at it
                var created = await Services.Offline.Offline.PostOrQueueAsync<CustomerDetail>("tenant/customers", "contact", ApiClient.ToJObject(body), null, summary);
                AppEvents.Raise(AppEvents.Customers);
                Visible = false;
                var pick = created != null
                    ? new PickItem(created.CustomerId, created.CustomerName, created.ContactNumber, "Contact") { ShowInitials = true }
                    : Services.Offline.Offline.CustomerPicks(body.ContactNumber).First(x => (int)x.Value < 0);
                ContactCreated?.Invoke(pick);
            }
            catch (ApiException ex)
            {
                var message = ex.IsConflict ? ex.Message + " Pick them from the list above." : ex.Message;
                UiTheme.ShowFieldError(errNewContact, message, ex.Field == "customerName" ? (Control)txtNewName : txtNewMobile);
            }
            finally { if (!IsDisposed) btnNewSave.Enabled = true; }
        }
    }
}
