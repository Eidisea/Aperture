using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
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
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared.CustomerManagement.ManageItemAvailability
{
    /// <summary>
    /// Count stock (plan 5.9): Item (picker) · Counted on hand · "Enter what is on the shelf now." Saving calls
    /// POST /tenant/stock-count (usp_SetStockCount). When the count is above zero and people are waiting, the dialog
    /// stays open with "N people are waiting for this item. They're in Follow-ups." and Done closes it.
    /// </summary>
    public partial class CountStockDialog : DialogBase
    {
        private readonly ManageItemAvailabilityClient _client = new ManageItemAvailabilityClient();

        private readonly AvailabilityView _preset;
        private bool _done;

        public CountStockDialog() : this(null) { }

        public CountStockDialog(AvailabilityView preset)
        {
            InitializeComponent();
            _preset = preset;
        }

        public StockCountResult Result { get; private set; }

        /// <summary>Opens the dialog and, after a count, tells the open screens that stock changed.</summary>
        public static bool Run(IWin32Window owner, AvailabilityView preset)
        {
            using (var dialog = new CountStockDialog(preset))
            {
                var counted = dialog.ShowDialog(owner) == DialogResult.OK || dialog.Result != null;
                if (counted) AppEvents.Raise(AppEvents.Stock);
                return counted;
            }
        }

        protected override Task OnLoadDataAsync()
        {
            SearchPicker.BindPicker(cboItem, _client.ItemPicksAsync);
            if (_preset != null) SearchPicker.SetPicked(cboItem, _client.ItemPick(_preset));
            cboItem_SelectedIndexChanged(this, EventArgs.Empty);
            if (_preset != null) BeginInvoke(new Action(() => { nudCount.Focus(); nudCount.Select(0, nudCount.Text.Length); }));
            return Task.CompletedTask;
        }

        private void cboItem_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_done) return;
            var item = SearchPicker.Picked(cboItem)?.Value as AvailabilityView;
            lblNow.Text = item == null ? "" : item.WaitingCustomers > 0
                ? $"The system has {item.QuantityOnHand} on hand · {item.WaitingCustomers} waiting"
                : $"The system has {item.QuantityOnHand} on hand";
            if (item != null) nudCount.Value = Math.Max(0, item.QuantityOnHand);
        }

        protected override async Task<bool> SaveAsync()
        {
            if (_done) return true;   // Done
            UiTheme.ClearFieldErrors(pnlFields);
            var item = SearchPicker.Picked(cboItem)?.Value as AvailabilityView;
            try
            {
                Result = await _client.CountStockAsync(item, (int)nudCount.Value);
            }
            catch (InputException ex)
            {
                UiTheme.SetFieldError(cboItem, ex.Message);
                cboItem.Focus();
                return false;
            }

            var message = ManageItemAvailabilityClient.WaitingMessage(Result.QuantityOnHand, Result.WaitingCustomers.Count);
            if (message == null) return true;
            // stay open on the message: the count is saved, Done closes
            _done = true;
            lblWaiting.Text = message;
            pnlWaiting.Visible = true;
            lblNow.Text = $"Saved. {item.ProductName} now has {Result.QuantityOnHand} on hand.";
            cboItem.Enabled = nudCount.Enabled = false;
            btnSave.Text = "Done";
            btnCancel.Visible = false;
            return false;
        }
    }
}
