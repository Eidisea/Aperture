using System.Threading.Tasks;
using Aperture_CRM.Models.Rules;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Record_Customer_Transaction
{
    /// <summary>
    /// Void sale (plan 5.6): "Void OR 1042?", a required reason, "Stock for these items is returned. This can't be
    /// undone.", Void sale / Keep sale. Saving calls POST /tenant/sales/{receiptNo}/void.
    /// </summary>
    public partial class VoidSaleDialog : DialogBase
    {
        private readonly string _receiptNo;

        public VoidSaleDialog() : this("") { }

        public VoidSaleDialog(string receiptNo)
        {
            InitializeComponent();
            _receiptNo = receiptNo;
            lblTitle.Text = $"Void {FieldRules.ReceiptTitle(receiptNo)}?";
        }

        protected override async Task<bool> SaveAsync()
        {
            UiTheme.ClearFieldErrors(pnlFields);
            var reason = txtReason.Text.Trim();
            if (reason.Length == 0)
            {
                UiTheme.SetFieldError(txtReason, "Enter why this sale is voided.");
                txtReason.Focus();
                return false;
            }
            try
            {
                await ApiClient.PostAsync<SaleDetail>($"tenant/sales/{System.Uri.EscapeDataString(_receiptNo)}/void", new { reason });
                return true;
            }
            catch (ApiException ex) when (ex.Field == "reason")
            {
                UiTheme.SetFieldError(txtReason, ex.Message);
                return false;
            }
        }
    }
}
