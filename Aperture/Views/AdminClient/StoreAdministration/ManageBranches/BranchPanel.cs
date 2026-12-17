using System;
using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers;

namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ManageBranches
{
    /// <summary>
    /// Add branch / Edit branch (UC-08; Premium, Admin Client): Branch name · Address (optional) · Open. Main Branch stays
    /// open. A saved branch appears at once in the top-bar switcher and the branch pickers; "See its users" opens the Users
    /// tab filtered to it, where a user is moved there from their panel.
    /// </summary>
    public partial class BranchPanel : SidePanelBase
    {
        private readonly ManageUsersClient _client = new ManageUsersClient();
        private BranchView _branch;

        public BranchPanel() : this(null) { }

        public BranchPanel(BranchView branch)
        {
            InitializeComponent();
            _branch = branch;
        }

        private bool IsAdd => _branch == null;

        protected override Task OnLoadDataAsync()
        {
            if (IsAdd)
            {
                SetHeader("Add branch", null, "Staff and managers work at one branch. Admins see every branch.");
                btnSave.Text = "Add branch";
                lblUsersNote.Text = "";
                return Task.CompletedTask;
            }
            ShowBranch(_branch);
            txtBranchName.Text = _branch.BranchName;
            txtAddress.Text = _branch.Address ?? "";
            chkIsActive.Checked = _branch.IsActive;
            chkIsActive.Enabled = !_branch.IsMain;
            lblActiveHelp.Text = _branch.IsMain ? "Main Branch is always open."
                : "Closed branches stay in reports. Nobody new can be added to them.";
            btnSave.Text = "Save branch";
            return Task.CompletedTask;
        }

        private void ShowBranch(BranchView b)
        {
            SetHeader(b.BranchName, b.IsActive ? "Active" : "Inactive", b.IsMain ? "The store's main branch · " + Count(b.UserCount) : Count(b.UserCount));
            lblUsersNote.Text = b.UserCount == 0 ? "Nobody works here yet. Open a user on the Users tab to move them here." : "";
            btnShowUsers.Visible = true;
            btnShowUsers.Top = (lblUsersNote.Text.Length > 0 ? lblUsersNote.Bottom : lblActiveHelp.Bottom) + UiTheme.Px(this, 12);
        }

        private static string Count(int users) => users == 1 ? "1 user" : $"{users} users";

        protected override async Task<bool> SaveAsync()
        {
            BranchView saved;
            try { saved = await _client.SaveBranchAsync(_branch, txtBranchName.Text, txtAddress.Text, chkIsActive.Checked); }
            catch (InputException ex) { return ShowError(ex); }
            catch (ApiException ex) { return ShowError(ex); }   // a taken name (409) comes back as errors.branchName

            var added = IsAdd;
            _branch = saved;
            ShowBranch(saved);
            SavedMessage = added ? $"Branch added. Move people here from the Users tab." : "Branch saved.";
            try { await ManageUsersClient.ReloadBranchesAsync(); } catch (ApiException) { /* the next sign-in reads it */ }
            AppEvents.Raise(AppEvents.Branches);   // the switcher, the pickers and both tabs read the new list
            return true;
        }

        /// <summary>The Users tab, filtered to this branch.</summary>
        private void btnShowUsers_Click(object sender, EventArgs e)
        {
            if (_branch == null) return;
            var branch = _branch;
            ClosePanel();
            if (MainShellForm.Current?.Open(Feature.Users) is ManageUsersView users) users.ShowBranchUsers(branch.BranchId, branch.BranchName);
        }
    }
}
