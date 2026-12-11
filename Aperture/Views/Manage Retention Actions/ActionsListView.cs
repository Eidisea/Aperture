using System;
using System.Collections.Generic;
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
        }

        /// <summary>Listens for changes only at run time (the designer never subscribes), and stops when disposed.</summary>
        protected override void OnLoad(EventArgs e)
        {
            if (IsRuntime)
            {
                AppEvents.Changed -= OnChanged;
                AppEvents.Changed += OnChanged;
                Disposed -= StopListening;
                Disposed += StopListening;
            }
            base.OnLoad(e);
        }

        private void StopListening(object sender, EventArgs e) => AppEvents.Changed -= OnChanged;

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
            if (AppEvents.Is(what, AppEvents.Retention) && !IsDisposed) await RefreshWhenShownAsync();
        }


        protected override IReadOnlyDictionary<string, string> SortKeys { get; } = new Dictionary<string, string>
        {
            ["Date"] = "createdAt", ["CustomerName"] = "customerName", ["Due"] = "dueDate", ["Status"] = "status",
        };

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var (rows, total) = await _controller.ActionsPageAsync(query, page, size, ct, FilterValue("status"), rbMine.Checked, Sort,
                FilterValue("outcome") as Tuple<DateTime, DateTime>);
            dgvMain.ShowRows(rows);
            return total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query) ? $"No actions match \"{Query}\"."
            : IsFiltered ? "No actions match these filters."
            : rbMine.Checked ? "No actions assigned to you." : "No retention actions yet.";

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
            ResetFilters();
            if (!_controller.StartsOnMine) { _loadingWhose = true; rbMine.Checked = false; rbEveryone.Checked = true; _loadingWhose = false; }
            cboStatus.SelectedItem = status;
            SetFilterSilently("status", "Status: " + status, status);
            txtSearch.Text = actionType;   // the search box runs the search, as when typed
        }

        /// <summary>
        /// Opens from the dashboard's Retention success tile (Phase 7, Task 7.1): everyone's actions given an outcome in the
        /// period (outcomeFrom, outcomeTo), as one removable chip.
        /// </summary>
        public void ShowOutcomes(DateTime from, DateTime to)
        {
            if (cboStatus.Items.Count == 0) cboStatus.BindStrings(ManageRetentionActionsController.Statuses, "All");
            ResetFilters();
            if (!_controller.StartsOnMine) { _loadingWhose = true; rbMine.Checked = false; rbEveryone.Checked = true; _loadingWhose = false; }
            SetFilterSilently("outcome", "Outcome given: " + Formats.Period(from, to), Tuple.Create(from.Date, to.Date));
            _ = RefreshAsync();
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
