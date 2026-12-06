using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Controllers;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Views.Manage_Customers;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared;

namespace Aperture_CRM.Views.Manage_Retention_Actions
{
    /// <summary>
    /// Retention → Actions (Lab 2 plan, Phase 12; UI Guide S9): Date, Customer, Action, Based on, Assigned to, Due, Status
    /// (Pending amber, Retained green, No response grey, Lost red). Filters: Status, and My actions or Everyone.
    /// A row opens the action panel, where the outcome is recorded.
    /// </summary>
    public partial class ActionsListView : ViewBase
    {
        private readonly ManageRetentionActionsController _controller = new ManageRetentionActionsController();

        private bool _loadingWhose;

        public ActionsListView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        protected override string CountNoun => "actions";

        protected override Task OnFirstShownAsync()
        {
            cboStatus.BindStrings(ManageRetentionActionsController.Statuses, "All");
            _loadingWhose = true;
            rbEveryone.Checked = !_controller.StartsOnMine;
            rbMine.Checked = _controller.StartsOnMine;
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
            var (rows, total) = await _controller.ActionsPageAsync(query, page, size, ct, FilterValue("status"), rbMine.Checked);
            dgvMain.ShowRows(rows,
                new Col(nameof(ActionListRow.Date), "Date", weight: 60),
                new Col(nameof(ActionListRow.CustomerName), "Customer", weight: 130),
                new Col(nameof(ActionListRow.Action), "Action", weight: 110),
                new Col(nameof(ActionListRow.BasedOn), "Based on", weight: 105),
                new Col(nameof(ActionListRow.AssignedTo), "Assigned to", weight: 95),
                new Col(nameof(ActionListRow.Due), "Due", weight: 120),
                new Col(nameof(ActionListRow.Status), "Status", weight: 80));
            return total;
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
            if (cboStatus.Items.Count == 0) cboStatus.BindStrings(ManageRetentionActionsController.Statuses, "All");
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
            if (e.RowIndex >= 0 && dgvMain.Rows[e.RowIndex].DataBoundItem is ActionListRow row)
                MainShellForm.Current?.OpenPanel(new ActionPanel(row.ActionId));
        }
    }
}
