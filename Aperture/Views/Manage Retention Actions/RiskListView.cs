using System;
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
    /// Retention → At risk (Lab 2 plan, Phase 12; UI Guide S8): Customer, Segment, Lifetime value, Last sale, Why, and Action
    /// ("Log action", or the customer's Pending action). Sorted by lifetime value. Filter: At risk, Lost or Both. Search.
    /// A row opens the customer panel; Log action opens the Log action panel.
    /// </summary>
    public partial class RiskListView : ViewBase
    {
        private readonly ManageRetentionActionsController _controller = new ManageRetentionActionsController();

        public RiskListView()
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

        protected override string CountNoun => "customers";

        protected override Task OnFirstShownAsync()
        {
            cboSegment.BindStrings(ManageRetentionActionsController.Shows, "Both");
            lblHint.Text = "Sorted by lifetime value · click a name to open the customer";
            return RefreshAsync();
        }

        private async void OnChanged(string what)
        {
            if ((AppEvents.Is(what, AppEvents.Retention) || AppEvents.Is(what, AppEvents.Sales) || AppEvents.Is(what, AppEvents.Interactions)) && !IsDisposed) await RefreshWhenShownAsync();
        }

        /// <summary>Filters the list the way the dashboard's Graph 6 click asks for.</summary>
        public void ShowSegment(string segment)
        {
            cboSegment.SelectedItem = ManageRetentionActionsController.Shows.Contains(segment) ? segment : "Both";
            cboSegment_SelectionChangeCommitted(cboSegment, EventArgs.Empty);
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var (rows, total) = await _controller.RiskPageAsync(query, page, size, ct, FilterValue("show") as string);
            dgvMain.ShowRows(rows);   // the row's button (Log action, or Open action when one is Pending) ends the row
            return total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query) ? $"No one at risk matches \"{Query}\"." : "No one is at risk right now.";

        private void cboSegment_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var show = (string)cboSegment.SelectedItem;
            SetFilter("show", "Show: " + show, show == "Both" ? null : show);
        }

        protected override void OnFilterRemoved(string key)
        {
            if (key == "show") cboSegment.SelectedItem = "Both";
        }

        private void dgvMain_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || !(dgvMain.Rows[e.RowIndex].DataBoundItem is RiskListRow row)) return;
            var shell = MainShellForm.Current;
            if (dgvMain.Columns[e.ColumnIndex].Name == "colLogAction")
            {
                if (row.Risk.PendingActionId is int id) shell?.OpenPanel(new ActionPanel(id));
                else shell?.OpenPanel(new LogActionPanel(row.Risk, null));
                return;
            }
            shell?.OpenPanel(new CustomerPanel(row.CustomerId));
        }
    }
}
