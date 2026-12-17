using Aperture_CRM.Views.AdminClient.StoreAdministration.ManageBranches;
namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers
{
    partial class ManageUsersView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.btnAdd = new System.Windows.Forms.Button();
            this.tabUsersBranches = new Aperture_CRM.Views.Shared.Components.TabStrip();
            this.tabUsers = new System.Windows.Forms.TabPage();
            this.listUsers = new Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers.UsersListView();
            this.tabBranches = new System.Windows.Forms.TabPage();
            this.listBranches = new Aperture_CRM.Views.AdminClient.StoreAdministration.ManageBranches.BranchesListView();
            this.tabUsersBranches.SuspendLayout();
            this.tabUsers.SuspendLayout();
            this.tabBranches.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnAdd
            // 
            this.btnAdd.Size = new System.Drawing.Size(112, 36);
            this.btnAdd.Tag = "primary";
            this.btnAdd.Text = "Add user";
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);
            // 
            // tabUsersBranches
            // 
            this.tabUsersBranches.Controls.Add(this.tabUsers);
            this.tabUsersBranches.Controls.Add(this.tabBranches);
            this.tabUsersBranches.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabUsersBranches.Location = new System.Drawing.Point(20, 76);
            this.tabUsersBranches.Size = new System.Drawing.Size(860, 504);
            this.tabUsersBranches.Name = "tabUsersBranches";
            this.tabUsersBranches.SelectedIndexChanged += new System.EventHandler(this.tabUsersBranches_SelectedIndexChanged);
            // 
            // tabUsers
            // 
            this.tabUsers.Controls.Add(this.listUsers);
            this.tabUsers.Location = new System.Drawing.Point(4, 26);
            this.tabUsers.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.tabUsers.Size = new System.Drawing.Size(852, 474);
            this.tabUsers.Text = "Users";
            this.tabUsers.Name = "tabUsers";
            // 
            // listUsers
            // 
            this.listUsers.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listUsers.Location = new System.Drawing.Point(0, 12);
            this.listUsers.Size = new System.Drawing.Size(852, 462);
            this.listUsers.Name = "listUsers";
            // 
            // tabBranches
            // 
            this.tabBranches.Controls.Add(this.listBranches);
            this.tabBranches.Location = new System.Drawing.Point(4, 26);
            this.tabBranches.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.tabBranches.Size = new System.Drawing.Size(852, 474);
            this.tabBranches.Text = "Branches";
            this.tabBranches.Name = "tabBranches";
            // 
            // listBranches
            // 
            this.listBranches.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listBranches.Location = new System.Drawing.Point(0, 12);
            this.listBranches.Size = new System.Drawing.Size(852, 462);
            this.listBranches.Name = "listBranches";
            // 
            // ManageUsersView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.lblTitle.Text = "Users";
            this.lblSubtitle.Text = "Who can sign in to this store";
            this.Name = "ManageUsersView";
            this.Size = new System.Drawing.Size(1040, 600);
            this.Controls.Add(this.tabUsersBranches);
            this.flpActions.Controls.Add(this.btnAdd);
            this.tabUsersBranches.ResumeLayout(false);
            this.tabUsers.ResumeLayout(false);
            this.tabUsers.PerformLayout();
            this.tabBranches.ResumeLayout(false);
            this.tabBranches.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnAdd;
        private Aperture_CRM.Views.Shared.Components.TabStrip tabUsersBranches;
        private System.Windows.Forms.TabPage tabUsers;
        private Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers.UsersListView listUsers;
        private System.Windows.Forms.TabPage tabBranches;
        private Aperture_CRM.Views.AdminClient.StoreAdministration.ManageBranches.BranchesListView listBranches;
    }
}
