using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services.Offline;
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
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;

namespace Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction
{
    /// <summary>
    /// Interactions (plan 5.8): Date, Type, Customer, Summary, Status, Logged by. Search customer or text; filters Type,
    /// Status and Overdue only. Log interaction opens the Log interaction panel; a row opens the interaction panel.
    /// </summary>
    public partial class LogCustomerInteractionView : ViewBase
    {
        private readonly LogCustomerInteractionClient _client = new LogCustomerInteractionClient();

        private static readonly string[] Types = { "All", "Inquiry", "Complaint", "Feedback" };
        private static readonly (string Label, string Value)[] Statuses =
        {
            ("All", null), ("Open", "Open"), ("Waiting for stock", "Waiting for Stock"), ("In progress", "In Progress"),
            ("Converted", "Converted"), ("Resolved", "Resolved"), ("Closed", "Closed"), ("Recorded", "Recorded")
        };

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
            if (AppEvents.Is(what, AppEvents.Interactions) && !IsDisposed) await RefreshWhenShownAsync();
        }


        protected override IReadOnlyDictionary<string, string> SortKeys { get; } = new Dictionary<string, string>
        {
            ["Date"] = "createdAt", ["Type"] = "kind", ["CustomerName"] = "customerName", ["Status"] = "status",
        };

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var (rows, total) = await _client.PageAsync(query, page, size, ct, FilterValue, Sort);
            dgvMain.ShowRows(rows);
            return total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query)
            ? $"Nothing matches \"{Query}\"."
            : FilterValue("overdue") != null ? "No complaints are past the time limit."
            : IsFiltered ? "No interactions match these filters." : "No interactions yet.";

        /// <summary>
        /// Opens filtered from the dashboard (Lab 2, Phase 13): a type, the dashboard's period, and for Graph 2 an inquiry
        /// category, for Graph 3 a complaint type. Each shows as a filter chip that can be removed.
        /// </summary>
        public void ShowFiltered(string type, DateTime from, DateTime to, int? categoryId = null, string complaintType = null, string chip = null)
        {
            if (cboType.Items.Count == 0) cboType.BindStrings(Types, "All");
            if (cboStatus.Items.Count == 0) cboStatus.BindStrings(Statuses.Select(s => s.Label), "All");
            ResetFilters();
            cboType.SelectedItem = type;
            SetFilterSilently("type", "Type: " + type, type);
            SetFilterSilently("period", "Period: " + Formats.Period(from, to), Tuple.Create(from, to));
            SetFilterSilently("category", "Category: " + chip, categoryId);
            SetFilterSilently("complaintType", "Complaint type: " + complaintType, complaintType);
            _ = RefreshAsync();
        }

        /// <summary>
        /// Opens from a dashboard tile (Phase 7, Task 7.1): Inquiry conversion (Converted inquiries in the period), Complaint
        /// resolution (the period's complaints, open first) or Average rating (the period's feedback, lowest first).
        /// </summary>
        public void ShowKpi(string type, string status, DateTime from, DateTime to, string sortBy = null, string sortDir = null)
        {
            if (cboType.Items.Count == 0) cboType.BindStrings(Types, "All");
            if (cboStatus.Items.Count == 0) cboStatus.BindStrings(Statuses.Select(s => s.Label), "All");
            ResetFilters();
            cboType.SelectedItem = type;
            SetFilterSilently("type", "Type: " + type, type);
            if (status != null)
            {
                var s = Statuses.First(x => x.Value == status);
                cboStatus.SelectedItem = s.Label;
                SetFilterSilently("status", "Status: " + s.Label, s.Value);
            }
            SetFilterSilently("period", "Period: " + Formats.Period(from, to), Tuple.Create(from.Date, to.Date));
            SetSort(sortBy, sortDir);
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
            if (!(dgvMain.Selected<InteractionListRow>() is InteractionListRow row)) return;
            MainShellForm.Current?.OpenPanel(row.Kind == null ? (SidePanelBase)new SyncIssuesPanel() : new InteractionPanel(row.Kind, row.Id));
        }

        private void btnLog_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new LogInteractionPanel((PickItem)null));
    }
}
