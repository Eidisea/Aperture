using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Manage_Customers;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Record_Customer_Transaction
{
    /// <summary>
    /// Sales (plan 5.6): one row per receipt, newest first. Date, OR number, Customer, Items ("Sensor cleaning + 2 more"),
    /// Payment, Total, Status. Search customer, OR number or item; filters Period (Today, This week, This month, Custom)
    /// and Payment. Record sale opens the Record sale panel; a row opens the sale panel.
    /// </summary>
    public partial class RecordCustomerTransactionView : ViewBase
    {
        private static readonly string[] Periods = { "All time", "Today", "This week", "This month", "Custom" };
        private const string DefaultPeriod = "This month";

        private sealed class Row
        {
            public string ReceiptNo { get; set; }
            public string Date { get; set; }
            public string OrNumber { get; set; }
            public string CustomerName { get; set; }
            public string Items { get; set; }
            public string Payment { get; set; }
            public decimal Total { get; set; }
            public string Status { get; set; }
        }

        public RecordCustomerTransactionView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        protected override string CountNoun => "sales";

        protected override Task OnFirstShownAsync()
        {
            cboPeriod.BindStrings(Periods, DefaultPeriod);
            cboPayment.BindStrings(new[] { "All" }.Concat(Lookups.Payments.Select(p => p.Label)), "All");
            dtpFrom.MaxDate = dtpTo.MaxDate = DateTime.Today;
            dtpFrom.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dtpTo.Value = DateTime.Today;
            ApplyPeriod(DefaultPeriod, reload: false);
            return RefreshAsync();
        }

        private async void OnChanged(string what)
        {
            if (what == AppEvents.Sales && !IsDisposed) await RefreshAsync();
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var period = FilterValue("period") as Tuple<DateTime?, DateTime?>;
            SalePage result;
            try
            {
                result = await ApiClient.GetAsync<SalePage>(Lookups.Url("tenant/sales", query, page, size,
                    ("from", period?.Item1), ("to", period?.Item2), ("payment", FilterValue("payment"))), ct);
            }
            catch (ApiException ex) when (ex.IsUnreachable) { result = new SalePage(); }   // offline: only this computer's rows
            // Revisions R1: sales saved offline, Not synced until they upload; a blank receipt reads "Number on upload"
            // offline sales are from today or earlier: they show when the period includes their date (the list opens on This month)
            var payment = FilterValue("payment") as string;
            var local = page != 1
                ? new List<Row>()
                : Services.Offline.Offline.Unsynced(Services.Offline.OfflineStore.Sales).Select(o => (o, s: Services.Offline.Offline.SummaryOf(o)))
                    .Where(x => (period?.Item1 == null || ((DateTime?)x.s["date"] ?? DateTime.Today) >= period.Item1.Value.Date)
                                && (period?.Item2 == null || ((DateTime?)x.s["date"] ?? DateTime.Today) <= period.Item2.Value.Date)
                                && (payment == null || (string)x.s["payment"] == payment)
                                && (string.IsNullOrEmpty(query) || ((string)x.s["customerName"] ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                                    || ((string)x.s["items"] ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                    .Select(x => new Row
                    {
                        ReceiptNo = null, Date = CustomerPanel.ShortDate((DateTime?)x.s["date"]), OrNumber = (string)x.s["receiptNo"],
                        CustomerName = (string)x.s["customerName"], Items = (string)x.s["items"], Payment = Lookups.PaymentLabel((string)x.s["payment"]),
                        Total = (decimal?)x.s["total"] ?? 0m, Status = Services.Offline.Offline.NotSynced
                    }).ToList();
            dgvMain.ShowRows(local.Concat(result.Items.Select(s => new Row
                {
                    ReceiptNo = s.ReceiptNo, Date = CustomerPanel.ShortDate(s.SaleDate), OrNumber = s.ReceiptNo, CustomerName = s.CustomerName,
                    Items = s.Items, Payment = Lookups.PaymentLabel(s.PaymentMethod), Total = s.Total, Status = s.Status
                })).ToList(),
                new Col(nameof(Row.Date), "Date", weight: 62),
                new Col(nameof(Row.OrNumber), "OR number", weight: 135),   // wide enough for "Number on upload" (Revisions R1)
                new Col(nameof(Row.CustomerName), "Customer", weight: 125),
                new Col(nameof(Row.Items), "Items", weight: 177),
                new Col(nameof(Row.Payment), "Payment", weight: 72),
                new Col(nameof(Row.Total), "Total", UiBinding.Money, 100),
                new Col(nameof(Row.Status), "Status", weight: 80));
            return result.Total + local.Count;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query)
            ? $"No sales match \"{Query}\". Check the OR number or the customer's name."
            : "No sales in this period. Record one from the button above.";

        // ---------------- filters ----------------
        private void cboPeriod_SelectionChangeCommitted(object sender, EventArgs e) => ApplyPeriod((string)cboPeriod.SelectedItem, reload: true);

        /// <summary>Today, This week (from Monday), This month, or Custom with two dates.</summary>
        private void ApplyPeriod(string period, bool reload)
        {
            var today = DateTime.Today;
            var custom = period == "Custom";
            dtpFrom.Visible = dtpTo.Visible = custom;
            DateTime? from = null, to = null;
            switch (period)
            {
                case "Today": from = to = today; break;
                case "This week": from = today.AddDays(-(((int)today.DayOfWeek + 6) % 7)); to = today; break;
                case "This month": from = new DateTime(today.Year, today.Month, 1); to = today; break;
                case "Custom": from = dtpFrom.Value.Date; to = dtpTo.Value.Date; break;
            }
            var chip = custom ? $"Period: {from:MMM d} – {to:MMM d, yyyy}" : "Period: " + period;
            var value = from == null ? null : Tuple.Create(from, to);
            if (reload) SetFilter("period", chip, value);
            else SetFilterSilently("period", chip, value);
        }

        private void dtpRange_CloseUp(object sender, EventArgs e)
        {
            if (dtpTo.Value < dtpFrom.Value) dtpTo.Value = dtpFrom.Value;
            ApplyPeriod("Custom", reload: true);
        }

        /// <summary>Opens on a date range (Revisions R3: Open full list from the dashboard's Graph 1 shows that month's sales).</summary>
        public void ShowRange(DateTime from, DateTime to)
        {
            if (cboPeriod.Items.Count == 0) cboPeriod.BindStrings(Periods, "Custom");
            cboPeriod.SelectedItem = "Custom";
            dtpFrom.MaxDate = dtpTo.MaxDate = DateTime.Today;
            dtpFrom.Value = from.Date > DateTime.Today ? DateTime.Today : from.Date;
            dtpTo.Value = to.Date > DateTime.Today ? DateTime.Today : to.Date;
            ApplyPeriod("Custom", reload: true);
        }

        private void cboPayment_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var label = (string)cboPayment.SelectedItem;
            SetFilter("payment", "Payment: " + label, label == "All" ? null : Lookups.PaymentValue(label));
        }

        protected override void OnFilterRemoved(string key)
        {
            if (key == "period") { cboPeriod.SelectedItem = "All time"; dtpFrom.Visible = dtpTo.Visible = false; }
            if (key == "payment") cboPayment.SelectedIndex = 0;
        }

        // ---------------- a row opens the sale panel ----------------
        private void dgvMain_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) OpenSelected();
        }

        private void dgvMain_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            OpenSelected();
        }

        private void OpenSelected()
        {
            if (!(dgvMain.Selected<Row>() is Row row)) return;
            MainShellForm.Current?.OpenPanel(row.ReceiptNo == null ? (SidePanelBase)new SyncIssuesPanel() : new SalePanel(row.ReceiptNo));
        }

        private void btnRecordSale_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new RecordSalePanel((PickItem)null));
    }
}
