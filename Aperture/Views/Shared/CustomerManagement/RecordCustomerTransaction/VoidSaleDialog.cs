using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Rules;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction
{
    /// <summary>
    /// Void sale (plan 5.6; Phase 7): "Void OR 1042?", one click on a reason (Wrong item, Wrong amount, Customer returned it,
    /// Duplicate entry, Other), an optional one-line note, "Stock for these items is returned. This can't be undone.",
    /// Void sale / Keep sale. Saving calls POST /tenant/sales/{receiptNo}/void with reason and voidNote.
    /// </summary>
    public partial class VoidSaleDialog : DialogBase
    {
        private readonly RecordCustomerTransactionClient _client = new RecordCustomerTransactionClient();

        private readonly string _receiptNo;

        public VoidSaleDialog() : this("") { }

        public VoidSaleDialog(string receiptNo)
        {
            InitializeComponent();
            _receiptNo = receiptNo;
            lblTitle.Text = $"Void {FieldRules.ReceiptTitle(receiptNo)}?";
            foreach (System.Windows.Forms.RadioButton chip in flpReason.Controls)
                chip.CheckedChanged += (s, e) => { if (chip.Checked) UiTheme.SetFieldError(flpReason, null); };
        }

        protected override async Task<bool> SaveAsync()
        {
            UiTheme.ClearFieldErrors(pnlFields);
            try
            {
                await _client.VoidSaleAsync(_receiptNo, ChipGroup.SelectedChip(flpReason), txtVoidNote.Text);
                return true;
            }
            catch (InputException ex) { return Show(ex.Field, ex.Message); }
            catch (ApiException ex) when (ex.Errors.Count > 0)
            {
                foreach (var e in ex.Errors) Show(e.Key, e.Value);   // errors.reason, errors.voidNote
                return false;
            }
        }

        private bool Show(string field, string message)
        {
            var at = field == "voidNote" ? (System.Windows.Forms.Control)txtVoidNote : flpReason;
            UiTheme.SetFieldError(at, message);
            at.Focus();
            return false;
        }
    }
}
