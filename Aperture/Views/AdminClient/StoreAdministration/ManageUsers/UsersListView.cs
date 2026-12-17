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
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.AdminClient.StoreAdministration.ManageBranches;

namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers
{
    /// <summary>
    /// The Users tab (plan 5.11; Admin Client): Name, Username, Role, Last sign-in, Status, and on Premium the Branch column
    /// and a Branch filter. Search name or username; filter Role. A row opens that user, where they can be moved to another
    /// branch, disabled or enabled again. Add user is the screen's button (ManageUsersView).
    /// </summary>
    public partial class UsersListView : ViewBase
    {
        private readonly ManageUsersClient _client = new ManageUsersClient();
        private const string AllBranches = "All branches";

        public UsersListView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        protected override string CountNoun => "users";

        /// <summary>Set by the screen when there is no tab bar: the list then lines up with the title, with no gutter of its own.</summary>
        public bool FillsScreen
        {
            get => _fillsScreen;
            set { _fillsScreen = value; if (value) Padding = Padding.Empty; }   // a nested list loads before its screen, so now as well
        }
        private bool _fillsScreen;

        /// <summary>The theme gives every screen a page gutter, again whenever it restyles; a list that fills its screen keeps none.</summary>
        protected override void OnPaddingChanged(EventArgs e)
        {
            if (_fillsScreen && Padding != Padding.Empty) { Padding = Padding.Empty; return; }
            base.OnPaddingChanged(e);
        }

        protected override Task OnFirstShownAsync()
        {
            if (FillsScreen) Padding = Padding.Empty;   // the screen's gutter is enough
            cboRole.BindStrings(ManageUsersClient.RoleFilters, "All");
            var branches = ManageUsersClient.ShowsBranches;
            colBranch.Visible = lblBranchFilter.Visible = cboBranch.Visible = branches;
            if (branches)
            {
                FillBranches();
                if (FilterValue("branch") is int id) cboBranch.SelectedItem = Session.NameOfBranch(id);   // set before the first load
                lblCount.Left = cboBranch.Right + UiTheme.Px(this, 20);
            }
            // U10: Role as pills; Branch stays a list (branches come and go), moved up beside the search
            if (branches)
            {
                lblBranchFilter.Left = txtSearch.Right + UiTheme.Px(this, 16);
                cboBranch.Left = lblBranchFilter.Right + UiTheme.Px(this, 8);
            }
            FilterPills.Build(pnlTools, branches ? (Control)cboBranch : txtSearch, lblCount,
                new FilterPills.Group { Combo = cboRole, Label = lblFilter, Commit = () => cboRole_SelectionChangeCommitted(cboRole, EventArgs.Empty) });
            return RefreshAsync();
        }

        /// <summary>Only this branch's users (a branch panel's "See its users"); before the first load it waits for it.</summary>
        public void FilterToBranch(int branchId, string branchName)
        {
            if (cboBranch.Items.Contains(branchName)) cboBranch.SelectedItem = branchName;
            if (cboBranch.Items.Count == 0) SetFilterSilently("branch", "Branch: " + branchName, branchId);
            else SetFilter("branch", "Branch: " + branchName, branchId);
        }

        /// <summary>The Branch filter's names: All branches, then the store's active branches.</summary>
        private void FillBranches()
        {
            var selected = cboBranch.SelectedItem as string;
            cboBranch.BindStrings(new[] { AllBranches }.Concat(Session.Branches.Select(b => b.BranchName)),
                selected != null && cboBranch.Items.Contains(selected) ? selected : AllBranches);
        }

        private async void OnChanged(string what)
        {
            if (AppEvents.Is(what, AppEvents.Branches) && cboBranch.Visible) FillBranches();
            if ((AppEvents.Is(what, AppEvents.Users) || AppEvents.Is(what, AppEvents.Branches)) && !IsDisposed) await RefreshWhenShownAsync();
        }

        protected override IReadOnlyDictionary<string, string> SortKeys { get; } = new Dictionary<string, string>
        {
            ["FullName"] = "fullName", ["Username"] = "username", ["Role"] = "role", ["Branch"] = "branchId",
            ["LastSignIn"] = "lastSignInAt", ["Status"] = "isActive",
        };

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var (rows, total) = await _client.PageAsync(query, page, size, ct, FilterValue("role"), Sort, FilterValue("branch"));
            dgvMain.ShowRows(rows);
            return total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query)
            ? $"No users match \"{Query}\"."
            : FilterValue("branch") != null && FilterValue("role") == null ? "No users at this branch yet."
            : IsFiltered ? "No users match these filters." : "No users yet.";

        private void cboRole_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var label = (string)cboRole.SelectedItem;
            SetFilter("role", "Role: " + label, _client.RoleValue(label));
        }

        private void cboBranch_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var name = (string)cboBranch.SelectedItem;
            var branch = Session.Branches.FirstOrDefault(b => b.BranchName == name);
            SetFilter("branch", "Branch: " + name, branch?.BranchId);
        }

        protected override void OnFilterRemoved(string key)
        {
            if (key == "role") cboRole.SelectedIndex = 0;
            if (key == "branch") cboBranch.SelectedItem = AllBranches;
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
            if (dgvMain.Selected<UserListRow>() is UserListRow row) MainShellForm.Current?.OpenPanel(new UserPanel(row.User));
        }
    }
}
