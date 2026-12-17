using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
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
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;

namespace Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction
{
    /// <summary>
    /// Sales (plan 5.6): one row per receipt, newest first. Date, OR number, Customer, Items ("Sensor cleaning + 2 more"),
    /// Payment, Total, Status. Search customer, OR number or item; filters Period (Today, This week, This month, Custom)
    /// and Payment. Record sale opens the Record sale panel; a row opens the sale panel.
    /// </summary>
    public partial class RecordCustomerTransactionView : ViewBase
    {
        private readonly RecordCustomerTransactionClient _client = new RecordCustomerTransactionClient();

        private static readonly string[] Periods = { "All time", "Today", "This week", "This month", "Custom" };
        private const string DefaultPeriod = "This month";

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
            // One toolbar row: search, Period, the two Custom dates (only for Custom), Payment. The chips, Clear all and the
            // count share the strip under it, shown only while a filter is on.
            lblFilter.Visible = lblPayment.Visible = false;
            FilterBar.Use(cboPeriod);
            FilterBar.Use(cboPayment, t => t == "All" ? "All payments" : t);
            FilterBar.CountInStrip(flpFilters, lblCount);
            dtpFrom.VisibleChanged += (s, e) => LayoutTools();
            pnlTools.Resize += (s, e) => LayoutTools();
            LayoutTools();
            dgvMain.CellFormatting += MuteVoided;
            Disposed += (s, e) => _struck?.Dispose();
            return RefreshAsync();
        }

        private void LayoutTools()
        {
            var right = FilterBar.Row(txtSearch, new Control[] { cboPeriod, dtpFrom, dtpTo, cboPayment });
            var height = Math.Max(txtSearch.Bottom, right > 0 ? cboPayment.Bottom : 0) + Themes.UiTheme.Px(this, Themes.Tokens.S2);
            if (pnlTools.Height != height) pnlTools.Height = height;
        }

        private System.Drawing.Font _struck;

        /// <summary>U10 status rules: a voided sale's row is muted and its amount struck through.</summary>
        private void MuteVoided(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || !(dgvMain.Rows[e.RowIndex].DataBoundItem is SaleListRow row) || row.Status != "Voided") return;
            e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = Themes.Tokens.Muted;
            if (dgvMain.Columns[e.ColumnIndex] == colTotal)
            {
                var font = e.CellStyle.Font ?? dgvMain.DefaultCellStyle.Font;
                if (_struck == null || _struck.Size != font.Size) { _struck?.Dispose(); _struck = new System.Drawing.Font(font, System.Drawing.FontStyle.Strikeout); }
                e.CellStyle.Font = _struck;
            }
        }

        private async void OnChanged(string what)
        {
            if (AppEvents.Is(what, AppEvents.Sales) && !IsDisposed) await RefreshWhenShownAsync();
        }

        protected override IReadOnlyDictionary<string, string> SortKeys { get; } = new Dictionary<string, string>
        {
            ["Date"] = "saleDate", ["OrNumber"] = "receiptNo", ["CustomerName"] = "customerName", ["Payment"] = "paymentMethod", ["Total"] = "total", ["Status"] = "status",
        };

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            // Revisions R1: sales saved offline show first, Not synced until they upload; a blank receipt reads "Number on upload"
            var (rows, total) = await _client.PageAsync(query, page, size, ct,
                FilterValue("period") as Tuple<DateTime?, DateTime?>, FilterValue("payment") as string, Sort);
            dgvMain.ShowRows(rows);   // the OR number column is wide enough for "Number on upload" (Revisions R1)
            return total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query)
            ? $"No sales match \"{Query}\"."
            : IsFiltered ? "No sales match these filters." : "No sales yet.";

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
            ResetFilters();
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
            if (!(dgvMain.Selected<SaleListRow>() is SaleListRow row)) return;
            MainShellForm.Current?.OpenPanel(row.ReceiptNo == null ? (SidePanelBase)new SyncIssuesPanel() : new SalePanel(row.ReceiptNo));
        }

        private void btnRecordSale_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new RecordSalePanel((PickItem)null));
    }
}
