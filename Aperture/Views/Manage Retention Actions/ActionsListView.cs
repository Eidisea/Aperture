using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Views.Manage_Customers;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Manage_Retention_Actions
{
    /// <summary>
    /// Retention → Actions (Lab 2 plan, Phase 12; UI Guide S9): Date, Customer, Action, Based on, Assigned to, Due, Status
    /// (Pending amber, Retained green, No response grey, Lost red). Filters: Status, and My actions or Everyone.
    /// A row opens the action panel, where the outcome is recorded.
    /// </summary>
    public partial class ActionsListView : ViewBase
    {
        private static readonly string[] Statuses = { "All", "Pending", "Retained", "No response", "Lost" };
        private bool _loadingWhose;

        private sealed class Row
        {
            public int ActionId { get; set; }
            public string Date { get; set; }
            public string CustomerName { get; set; }
            public string Action { get; set; }
            public string BasedOn { get; set; }
            public string AssignedTo { get; set; }
            public string Due { get; set; }
            public string Status { get; set; }
        }

        public ActionsListView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        protected override string CountNoun => "actions";

        protected override Task OnFirstShownAsync()
        {
            cboStatus.BindStrings(Statuses, "All");
            _loadingWhose = true;
            rbEveryone.Checked = !Session.IsInRole(Roles.Staff);
            rbMine.Checked = Session.IsInRole(Roles.Staff);
            _loadingWhose = false;
            lblHint.Text = "Newest first · click an action to record its outcome";
            return RefreshAsync();
        }

        private async void OnChanged(string what)
        {
            if (what == AppEvents.Retention && !IsDisposed && Visible) await RefreshAsync();
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var r = await ApiClient.GetAsync<Paged<RetentionActionView>>(Lookups.Url("tenant/retention/actions", query, page, size,
                ("status", FilterValue("status")), ("assigned", rbMine.Checked ? "mine" : "everyone")), ct);
            var en = CultureInfo.InvariantCulture;
            dgvMain.ShowRows(r.Items.Select(a => new Row
                {
                    ActionId = a.ActionId, Date = CustomerPanel.ShortDate(a.CreatedAt), CustomerName = a.CustomerName, Action = a.ActionType,
                    BasedOn = InsightSources.ChipFor(a.InsightSource), AssignedTo = a.AssignedToName,
                    Due = a.DueDate.ToString(a.DueDate.Year == DateTime.Today.Year ? "MMM d" : "MMM d, yyyy", en) + (a.Overdue ? " · overdue" : ""),
                    Status = a.Status
                }).ToList(),
                new Col(nameof(Row.Date), "Date", weight: 60),
                new Col(nameof(Row.CustomerName), "Customer", weight: 130),
                new Col(nameof(Row.Action), "Action", weight: 110),
                new Col(nameof(Row.BasedOn), "Based on", weight: 105),
                new Col(nameof(Row.AssignedTo), "Assigned to", weight: 95),
                new Col(nameof(Row.Due), "Due", weight: 120),
                new Col(nameof(Row.Status), "Status", weight: 80));
            return r.Total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query) ? $"No actions match \"{Query}\"."
            : rbMine.Checked ? "No actions assigned to you." : "No retention actions yet. Log one from the At risk tab.";

        private void cboStatus_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var status = (string)cboStatus.SelectedItem;
            SetFilter("status", "Status: " + status, status == "All" ? null : status);
        }

        protected override void OnFilterRemoved(string key)
        {
            if (key == "status") cboStatus.SelectedItem = "All";
        }

        /// <summary>
        /// Opens filtered (Revisions R3: Open full list from the dashboard's Graph 4): an outcome, and the action type as the search,
        /// so the list shows that type's actions with that outcome. Both can be removed like any filter.
        /// </summary>
        public void ShowFiltered(string status, string actionType)
        {
            if (cboStatus.Items.Count == 0) cboStatus.BindStrings(Statuses, "All");
            cboStatus.SelectedItem = status;
            SetFilterSilently("status", "Status: " + status, status);
            txtSearch.Text = actionType;   // the search box runs the search, as when typed
        }

        private async void rbWhose_CheckedChanged(object sender, EventArgs e)
        {
            if (_loadingWhose || !((RadioButton)sender).Checked) return;
            await RefreshAsync();
        }

        private void dgvMain_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && dgvMain.Rows[e.RowIndex].DataBoundItem is Row row)
                MainShellForm.Current?.OpenPanel(new ActionPanel(row.ActionId));
        }
    }
}
