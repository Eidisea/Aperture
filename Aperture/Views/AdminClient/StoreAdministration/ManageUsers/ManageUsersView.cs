using System;
using System.Threading.Tasks;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.AdminClient.StoreAdministration.ManageBranches;

namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers
{
    /// <summary>
    /// Users (plan 5.11; Admin Client). On Premium it is "Users &amp; Branches" (FRONTEND-HANDOFF §6.1, UC-08): two tabs under
    /// one header, Users and Branches, so a branch added on one tab takes a user on the other without leaving the screen.
    /// On Basic and Standard there is no tab bar: the Users list fills the screen as before. The header's button adds
    /// whatever the open tab lists.
    /// </summary>
    public partial class ManageUsersView : ViewBase
    {
        public ManageUsersView()
        {
            InitializeComponent();
        }

        protected override Task OnFirstShownAsync()
        {
            if (ManageUsersClient.ShowsBranches)
            {
                lblTitle.Text = "Users & Branches";
                lblSubtitle.Text = "Who can sign in, and the branch each one works at";
            }
            else
            {
                // one branch: no tab bar, the list as the whole screen
                listUsers.FillsScreen = true;
                tabUsers.Controls.Remove(listUsers);
                Controls.Add(listUsers);
                listUsers.BringToFront();
                tabUsersBranches.Visible = false;
            }
            ShowButton();
            return Task.CompletedTask;   // each tab loads when first shown
        }

        public UsersListView Users => listUsers;
        public BranchesListView Branches => listBranches;
        public bool ShowsTabs => tabUsersBranches.Visible;

        /// <summary>Opens a tab: "Branches" or "Users".</summary>
        public void ShowTab(string text)
        {
            if (!ShowsTabs) return;
            tabUsersBranches.SelectedTab = text == "Branches" ? tabBranches : tabUsers;
        }

        /// <summary>The Users tab filtered to one branch (from a branch's panel).</summary>
        public void ShowBranchUsers(int branchId, string branchName)
        {
            ShowTab("Users");
            listUsers.FilterToBranch(branchId, branchName);
        }

        private bool OnBranches => ShowsTabs && tabUsersBranches.SelectedTab == tabBranches;

        private void ShowButton() => btnAdd.Text = OnBranches ? "Add branch" : "Add user";

        private void tabUsersBranches_SelectedIndexChanged(object sender, EventArgs e) => ShowButton();

        private void btnAdd_Click(object sender, EventArgs e) =>
            MainShellForm.Current?.OpenPanel(OnBranches ? (SidePanelBase)new BranchPanel(null) : new UserPanel(null));
    }
}
