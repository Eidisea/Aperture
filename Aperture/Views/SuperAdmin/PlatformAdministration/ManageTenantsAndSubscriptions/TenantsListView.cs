using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;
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
using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard;

namespace Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions
{
    /// <summary>
    /// Tenants &amp; Subscriptions (UC-09; Super Admin): Company, Code, Plan, Status, Subscription ends, Days left, Users. Search the
    /// company or code; filter Plan and Status (Active, Expiring soon = 30 days or fewer, Suspended, Expired). A row opens the
    /// tenant's panel. The Overview's tiles and plan rows land here already filtered.
    /// </summary>
    public partial class TenantsListView : ViewBase
    {
        private readonly ManageTenantsClient _client = new ManageTenantsClient();
        private List<PlanView> _plans = new List<PlanView>();
        private const string AllPlans = "All";

        public TenantsListView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        protected override string CountNoun => "stores";

        protected override async Task OnFirstShownAsync()
        {
            cboStatus.BindStrings(ManageTenantsClient.StatusFilters, StatusLabel());
            colUsers.DefaultCellStyle.Alignment = colDaysLeft.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colUsers.HeaderCell.Style.Alignment = colDaysLeft.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            try { _plans = await _client.PlansAsync(); } catch (ApiException) { _plans = new List<PlanView>(); }
            cboPlan.BindStrings(new[] { AllPlans }.Concat(_plans.Select(p => p.PlanName)), PlanLabel());
            await RefreshAsync();
        }

        private string StatusLabel() => FilterValue("status") as string ?? "All";
        private string PlanLabel() => _plans.FirstOrDefault(p => p.PlanCode == FilterValue("plan") as string)?.PlanName ?? AllPlans;

        private async void OnChanged(string what)
        {
            if (AppEvents.Is(what, AppEvents.Tenants) && !IsDisposed) await RefreshWhenShownAsync();
        }

        protected override IReadOnlyDictionary<string, string> SortKeys { get; } = new Dictionary<string, string>
        {
            ["CompanyName"] = "companyName", ["Code"] = "companyCode", ["Plan"] = "planCode", ["Status"] = "status",
            ["Ends"] = "subscriptionEnd", ["DaysLeft"] = "daysRemaining",
        };

        protected override bool SortStartsDescending(string sortBy) => false;   // names A–Z, soonest end first

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var (rows, total) = await _client.PageAsync(query, page, size, ct, FilterValue("plan"), FilterValue("status"), Sort);
            dgvMain.ShowRows(rows);
            return total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query)
            ? $"No stores match \"{Query}\"."
            : (FilterValue("status") as string) == "Expiring soon" ? "No subscription ends in the next 30 days."
            : "No stores with this plan and status.";

        /// <summary>Shows the stores of one plan and status (from the Overview); null clears that filter.</summary>
        public void Filter(string planCode, string status)
        {
            var plan = _plans.FirstOrDefault(p => p.PlanCode == planCode);
            if (cboPlan.Items.Count > 0) cboPlan.SelectedItem = plan?.PlanName ?? AllPlans;
            if (cboStatus.Items.Count > 0) cboStatus.SelectedItem = status ?? "All";
            SetFilterSilently("plan", "Plan: " + (plan?.PlanName ?? planCode), planCode);
            SetFilterSilently("status", "Status: " + status, status);
            if (cboStatus.Items.Count > 0) _ = RefreshAsync();   // before the first load, that load reads them
        }

        private void cboPlan_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var plan = _plans.FirstOrDefault(p => p.PlanName == (string)cboPlan.SelectedItem);
            SetFilter("plan", "Plan: " + plan?.PlanName, plan?.PlanCode);
        }

        private void cboStatus_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var label = (string)cboStatus.SelectedItem;
            SetFilter("status", "Status: " + label, label == "All" ? null : label);
        }

        protected override void OnFilterRemoved(string key)
        {
            if (key == "plan") cboPlan.SelectedItem = AllPlans;
            if (key == "status") cboStatus.SelectedItem = "All";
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
            if (dgvMain.Selected<TenantListRow>() is TenantListRow row) MainShellForm.Current?.OpenPanel(new TenantPanel(row.Tenant.CompanyId));
        }
    }
}
