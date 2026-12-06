using System;
using System.Collections.Generic;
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

namespace Aperture_CRM.Views.Log_Customer_Interaction
{
    /// <summary>
    /// Interactions (plan 5.8): Date, Type, Customer, Summary, Status, Logged by. Search customer or text; filters Type,
    /// Status and Overdue only. Log interaction opens the Log interaction panel; a row opens the interaction panel.
    /// </summary>
    public partial class LogCustomerInteractionView : ViewBase
    {
        private static readonly string[] Types = { "All", "Inquiry", "Complaint", "Feedback" };
        private static readonly (string Label, string Value)[] Statuses =
        {
            ("All", null), ("Open", "Open"), ("Waiting for stock", "Waiting for Stock"), ("In progress", "In Progress"),
            ("Converted", "Converted"), ("Resolved", "Resolved"), ("Closed", "Closed"), ("Recorded", "Recorded")
        };

        private sealed class Row
        {
            public string Kind { get; set; }
            public int Id { get; set; }
            public string Date { get; set; }
            public string Type { get; set; }
            public string CustomerName { get; set; }
            public string Summary { get; set; }
            public string Status { get; set; }
            public string LoggedBy { get; set; }
        }

        public LogCustomerInteractionView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        protected override string CountNoun => "interactions";

        protected override Task OnFirstShownAsync()
        {
            cboType.BindStrings(Types, "All");
            cboStatus.BindStrings(Statuses.Select(s => s.Label), "All");
            return RefreshAsync();
        }

        private async void OnChanged(string what)
        {
            if (what == AppEvents.Interactions && !IsDisposed) await RefreshAsync();
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            Paged<InteractionRow> result;
            try
            {
                result = await Lookups.PageAsync<InteractionRow>("tenant/interactions", query, page, size, ct,
                    ("type", FilterValue("type")), ("status", FilterValue("status")), ("overdueOnly", FilterValue("overdue")),
                    ("from", (FilterValue("period") as Tuple<DateTime, DateTime>)?.Item1), ("to", (FilterValue("period") as Tuple<DateTime, DateTime>)?.Item2),
                    ("categoryId", FilterValue("category")), ("complaintType", FilterValue("complaintType")));
            }
            catch (ApiException ex) when (ex.IsUnreachable) { result = new Paged<InteractionRow>(); }   // offline: only this computer's rows
            // Revisions R1: interactions saved offline, Not synced until they upload (first page; the Type filter still applies)
            var type = FilterValue("type") as string;
            var local = page != 1 || FilterValue("status") != null || FilterValue("overdue") != null || FilterValue("period") != null
                        || FilterValue("category") != null || FilterValue("complaintType") != null
                ? new List<Row>()
                : Services.Offline.Offline.Unsynced(Services.Offline.OfflineStore.Interactions).Select(o => (o, s: Services.Offline.Offline.SummaryOf(o)))
                    .Where(x => (type == null || string.Equals((string)x.s["type"], type, StringComparison.OrdinalIgnoreCase))
                                && (string.IsNullOrEmpty(query) || ((string)x.s["customerName"] ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                                    || ((string)x.s["text"] ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                    .Select(x => new Row
                    {
                        Kind = null, Id = -(int)x.o.Id, Date = CustomerPanel.ShortDate(x.o.CreatedAt), Type = (string)x.s["type"],
                        CustomerName = (string)x.s["customerName"], Summary = (string)x.s["text"], Status = Services.Offline.Offline.NotSynced, LoggedBy = Session.FullName
                    }).ToList();
            dgvMain.ShowRows(local.Concat(result.Items.Select(r => new Row
                {
                    Kind = r.Kind, Id = r.Id, Date = CustomerPanel.ShortDate(r.CreatedAt), Type = r.Kind, CustomerName = r.CustomerName,
                    Summary = r.Kind == "Complaint" ? $"{r.Details} · {r.Priority}" : r.Kind == "Feedback"
                        ? $"{r.Rating} of 5" + (string.IsNullOrEmpty(r.Details) ? "" : " · " + r.Details) : r.Details,
                    Status = Lookups.StatusLabel(r.Status), LoggedBy = r.CreatedByName
                })).ToList(),
                new Col(nameof(Row.Date), "Date", weight: 60),
                new Col(nameof(Row.Type), "Type", weight: 70),
                new Col(nameof(Row.CustomerName), "Customer", weight: 120),
                new Col(nameof(Row.Summary), "Summary", weight: 220),
                new Col(nameof(Row.Status), "Status", weight: 90),
                new Col(nameof(Row.LoggedBy), "Logged by", weight: 90));
            return result.Total + local.Count;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query)
            ? $"Nothing matches \"{Query}\". Check the customer's name or the words used."
            : FilterValue("overdue") != null ? "No complaints are past the time limit." : "No interactions yet. Log one from the button above.";

        /// <summary>
        /// Opens filtered from the dashboard (Lab 2, Phase 13): a type, the dashboard's period, and for Graph 2 an inquiry
        /// category, for Graph 3 a complaint type. Each shows as a filter chip that can be removed.
        /// </summary>
        public void ShowFiltered(string type, DateTime from, DateTime to, int? categoryId = null, string complaintType = null, string chip = null)
        {
            if (cboType.Items.Count == 0) cboType.BindStrings(Types, "All");
            if (cboStatus.Items.Count == 0) cboStatus.BindStrings(Statuses.Select(s => s.Label), "All");
            cboType.SelectedItem = type;
            SetFilterSilently("type", "Type: " + type, type);
            SetFilterSilently("period", $"Period: {from:MMM d, yyyy} to {to:MMM d, yyyy}", Tuple.Create(from, to));
            SetFilterSilently("category", "Category: " + chip, categoryId);
            SetFilterSilently("complaintType", "Complaint type: " + complaintType, complaintType);
            _ = RefreshAsync();
        }

        private void cboType_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var type = (string)cboType.SelectedItem;
            SetFilter("type", "Type: " + type, type == "All" ? null : type);
        }

        private void cboStatus_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var s = Statuses[Math.Max(0, cboStatus.SelectedIndex)];
            SetFilter("status", "Status: " + s.Label, s.Value);
        }

        private void chkOverdue_CheckedChanged(object sender, EventArgs e) =>
            SetFilter("overdue", "Overdue only", chkOverdue.Checked ? (object)true : null);

        protected override void OnFilterRemoved(string key)
        {
            if (key == "type") cboType.SelectedIndex = 0;
            if (key == "status") cboStatus.SelectedIndex = 0;
            if (key == "overdue") { chkOverdue.CheckedChanged -= chkOverdue_CheckedChanged; chkOverdue.Checked = false; chkOverdue.CheckedChanged += chkOverdue_CheckedChanged; }
        }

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
            MainShellForm.Current?.OpenPanel(row.Kind == null ? (SidePanelBase)new SyncIssuesPanel() : new InteractionPanel(row.Kind, row.Id));
        }

        private void btnLog_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new LogInteractionPanel((PickItem)null));
    }
}
