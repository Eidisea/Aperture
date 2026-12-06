using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models.Rules;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Manage_Customers;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared;

namespace Aperture_CRM.Views.Record_Customer_Transaction
{
    /// <summary>
    /// The sale panel (plan 5.6): the receipt's number, date, customer and status; its items, the total and who
    /// recorded it. Sales are never edited: Void sale (with a reason) returns the stock, and the sale is recorded again.
    /// </summary>
    public partial class SalePanel : SidePanelBase
    {
        private readonly string _receiptNo;
        private SaleDetail _sale;

        private sealed class LineRow
        {
            public string ItemName { get; set; }
            public string Quantity { get; set; }
            public decimal Amount { get; set; }
        }

        public SalePanel() : this("") { }

        public SalePanel(string receiptNo)
        {
            InitializeComponent();
            _receiptNo = receiptNo;
        }

        protected override async Task OnLoadDataAsync()
        {
            SetViewOnly();
            dgvLines.AutoGenerateColumns = false;
            dgvLines.Columns.Clear();
            dgvLines.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(LineRow.ItemName), Name = "colItem", FillWeight = 220 });
            var qty = new DataGridViewTextBoxColumn { DataPropertyName = nameof(LineRow.Quantity), Name = "colQty", FillWeight = 40 };
            qty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvLines.Columns.Add(qty);
            var amount = new DataGridViewTextBoxColumn { DataPropertyName = nameof(LineRow.Amount), Name = "colAmount", FillWeight = 90 };
            amount.DefaultCellStyle.Format = UiBinding.Money;
            amount.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvLines.Columns.Add(amount);
            await LoadSaleAsync();
        }

        private async Task LoadSaleAsync()
        {
            _sale = await ApiClient.GetAsync<SaleDetail>("tenant/sales/" + Uri.EscapeDataString(_receiptNo));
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
            lblVoided.Text = voided ? $"Voided {_sale.VoidedAt?.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)} · {_sale.VoidReason}" : "";

            dgvLines.DataSource = _sale.Lines.Select(l => new LineRow
            {
                ItemName = l.Kind == "Service" ? $"{l.ItemName} · service" : l.ItemName,
                Quantity = "× " + l.Quantity,
                Amount = l.Amount
            }).ToList();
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
            if (pnlVoided.Visible) { pnlVoided.Top = y; y = pnlVoided.Bottom + px(16); }
            pnlInfo.Top = y;
            lblSecItems.Top = pnlInfo.Bottom + px(20);
            dgvLines.Top = lblSecItems.Bottom + px(8);
            dgvLines.Height = Math.Max(1, _sale?.Lines.Count ?? 1) * px(Tokens.HRow) + 2;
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
