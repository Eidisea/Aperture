using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Rules;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;

namespace Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction
{
    /// <summary>
    /// The sale panel (plan 5.6): the receipt's number, date, customer and status; its items, the total and who
    /// recorded it. Sales are never edited: Void sale (with a reason) returns the stock, and the sale is recorded again.
    /// </summary>
    public partial class SalePanel : SidePanelBase
    {
        private readonly RecordCustomerTransactionClient _client = new RecordCustomerTransactionClient();

        private readonly string _receiptNo;
        private SaleDetail _sale;

        public SalePanel() : this("") { }

        public SalePanel(string receiptNo)
        {
            InitializeComponent();
            _receiptNo = receiptNo;
        }

        protected override async Task OnLoadDataAsync()
        {
            SetViewOnly();
            dgvLines.AutoGenerateColumns = false;   // the designer's three columns only
            await LoadSaleAsync();
        }

        private async Task LoadSaleAsync()
        {
            _sale = await _client.SaleAsync(_receiptNo);
            var voided = _sale.Status == "Voided";
            SetHeader(FieldRules.ReceiptTitle(_sale.ReceiptNo), _sale.Status,
                $"{_sale.SaleDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)} · {_sale.CustomerName}");
            btnVoid.Visible = !voided;
            btnCustomer.Text = $"Open {_sale.CustomerName}";

            UiTheme.SetKeyValues(pnlInfo, new[]
            {
                Pair("Customer", _sale.CustomerName),
                Pair("Payment", Lookups.PaymentLabel(_sale.PaymentMethod)),
                Pair("Recorded by", _sale.RecordedBy),
            });
            pnlVoided.Visible = voided;
            lblVoided.Text = voided ? RecordCustomerTransactionClient.VoidLine(_sale) : "";

            dgvLines.DataSource = _client.LineRows(_sale);
            dgvLines.RowTemplate.MinimumHeight = UiTheme.Px(this, Tokens.HRow);
            colItem.DefaultCellStyle.WrapMode = DataGridViewTriState.True;   // a long serial wraps under the item instead of cutting
            dgvLines.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            dgvLines.ClearSelection();   // a read-only list: no row is chosen
            lblTotalCaption.Text = _sale.Lines.Count == 1 ? "Total · 1 line" : $"Total · {_sale.Lines.Count} lines";
            lblTotal.Text = "₱" + _sale.Total.ToString("#,##0.00", CultureInfo.InvariantCulture);
            lblRecorded.Text = $"Recorded by {_sale.RecordedBy} on {_sale.RecordedAt.ToString("MMM d, yyyy 'at' h:mm tt", CultureInfo.InvariantCulture)}."
                + (voided ? " Voided sales stay in the history with their reason." : " Sales are never edited; a mistake is voided and recorded again.");
            Relayout();
        }

        private void Relayout()
        {
            int px(float v) => UiTheme.Px(this, v);
            var y = px(16);
            if (pnlVoided.Visible)
            {
                // the reason and its note can run to a few lines
                var text = TextRenderer.MeasureText(lblVoided.Text, lblVoided.Font, new System.Drawing.Size(lblVoided.Width, int.MaxValue), TextFormatFlags.WordBreak);
                lblVoided.Height = Math.Max(px(32), text.Height + px(4));
                pnlVoided.Height = lblVoided.Height + px(8);
                pnlVoided.Top = y; y = pnlVoided.Bottom + px(16);
            }
            pnlInfo.Top = y;
            lblSecItems.Top = pnlInfo.Bottom + px(20);
            dgvLines.Top = lblSecItems.Bottom + px(8);
            var rows = dgvLines.Rows.Cast<DataGridViewRow>().Sum(r => Math.Max(r.Height, px(Tokens.HRow)));
            dgvLines.Height = Math.Max(px(Tokens.HRow), rows) + 2;
            pnlTotal.Top = dgvLines.Bottom + px(8);
            lblRecorded.Top = pnlTotal.Bottom + px(12);
        }

        private async void btnVoid_Click(object sender, EventArgs e)
        {
            if (_sale == null) return;
            using (var dialog = new VoidSaleDialog(_sale.ReceiptNo))
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
            AppEvents.Raise(AppEvents.Sales);
            AppEvents.Raise(AppEvents.Customers);
            try { await LoadSaleAsync(); }
            catch (ApiException ex) { Fail(ex.Message); }
        }

        private void btnCustomer_Click(object sender, EventArgs e)
        {
            if (_sale != null) SwitchTo(new CustomerPanel(_sale.CustomerId));
        }

        private static KeyValuePair<string, string> Pair(string k, string v) => new KeyValuePair<string, string>(k, v);
    }
}
