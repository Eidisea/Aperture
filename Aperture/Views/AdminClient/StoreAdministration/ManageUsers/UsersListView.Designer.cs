using Aperture_CRM.Views.AdminClient.StoreAdministration.ManageBranches;
namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers
{
    partial class UsersListView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.pnlGrid = new System.Windows.Forms.Panel();
            this.dgvMain = new System.Windows.Forms.DataGridView();
            this.colFullName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colUsername = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRole = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colBranch = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLastSignIn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.flpPager = new Aperture_CRM.Views.Shared.Components.Pager();
            this.flpFilters = new Aperture_CRM.Views.Shared.Components.FilterChips();
            this.pnlTools = new System.Windows.Forms.Panel();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.lblFilter = new System.Windows.Forms.Label();
            this.cboRole = new System.Windows.Forms.ComboBox();
            this.lblBranchFilter = new System.Windows.Forms.Label();
            this.cboBranch = new System.Windows.Forms.ComboBox();
            this.lblCount = new System.Windows.Forms.Label();
            this.lblHint = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMain)).BeginInit();
            this.pnlGrid.SuspendLayout();
            this.flpPager.SuspendLayout();
            this.pnlTools.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlGrid
            // 
            this.pnlGrid.Controls.Add(this.dgvMain);
            this.pnlGrid.Controls.Add(this.flpPager);
            this.pnlGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlGrid.Location = new System.Drawing.Point(20, 186);
            this.pnlGrid.Size = new System.Drawing.Size(860, 394);
            this.pnlGrid.Tag = "card";
            this.pnlGrid.Name = "pnlGrid";
            // 
            // dgvMain
            // 
            this.dgvMain.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colFullName,
            this.colUsername,
            this.colRole,
            this.colBranch,
            this.colLastSignIn,
            this.colStatus});
            this.dgvMain.AccessibleDescription = "No users match.";
            this.dgvMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvMain.Location = new System.Drawing.Point(12, 12);
            this.dgvMain.Size = new System.Drawing.Size(600, 300);
            this.dgvMain.Name = "dgvMain";
            this.dgvMain.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvMain_CellClick);
            this.dgvMain.KeyDown += new System.Windows.Forms.KeyEventHandler(this.dgvMain_KeyDown);
            // 
            // colFullName
            // 
            this.colFullName.DataPropertyName = "FullName";
            this.colFullName.FillWeight = 170F;
            this.colFullName.HeaderText = "Name";
            this.colFullName.MinimumWidth = 110;
            this.colFullName.Name = "colFullName";
            this.colFullName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colUsername
            // 
            this.colUsername.DataPropertyName = "Username";
            this.colUsername.FillWeight = 110F;
            this.colUsername.HeaderText = "Username";
            this.colUsername.MinimumWidth = 60;
            this.colUsername.Name = "colUsername";
            this.colUsername.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colRole
            // 
            this.colRole.DataPropertyName = "Role";
            this.colRole.FillWeight = 90F;
            this.colRole.HeaderText = "Role";
            this.colRole.MinimumWidth = 60;
            this.colRole.Name = "colRole";
            this.colRole.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colBranch
            // 
            this.colBranch.DataPropertyName = "Branch";
            this.colBranch.FillWeight = 150F;
            this.colBranch.HeaderText = "Branch";
            this.colBranch.MinimumWidth = 80;
            this.colBranch.Name = "colBranch";
            this.colBranch.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colBranch.Visible = false;
            // 
            // colLastSignIn
            // 
            this.colLastSignIn.DataPropertyName = "LastSignIn";
            this.colLastSignIn.FillWeight = 115F;
            this.colLastSignIn.HeaderText = "Last sign-in";
            this.colLastSignIn.MinimumWidth = 60;
            this.colLastSignIn.Name = "colLastSignIn";
            this.colLastSignIn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colStatus
            // 
            this.colStatus.DataPropertyName = "Status";
            this.colStatus.FillWeight = 80F;
            this.colStatus.HeaderText = "Status";
            this.colStatus.MinimumWidth = 90;
            this.colStatus.Name = "colStatus";
            this.colStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // flpPager
            // 
            this.flpPager.Controls.Add(this.lblHint);
            this.flpPager.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.flpPager.Location = new System.Drawing.Point(12, 340);
            this.flpPager.Size = new System.Drawing.Size(836, 44);
            this.flpPager.Tag = "pager";
            this.flpPager.Name = "flpPager";
            // 
            // flpFilters
            // 
            this.flpFilters.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpFilters.Location = new System.Drawing.Point(20, 148);
            this.flpFilters.Size = new System.Drawing.Size(860, 34);
            this.flpFilters.Tag = "filter-chips";
            this.flpFilters.Name = "flpFilters";
            // 
            // pnlTools
            // 
            this.pnlTools.Controls.Add(this.txtSearch);
            this.pnlTools.Controls.Add(this.lblFilter);
            this.pnlTools.Controls.Add(this.cboRole);
            this.pnlTools.Controls.Add(this.lblBranchFilter);
            this.pnlTools.Controls.Add(this.cboBranch);
            this.pnlTools.Controls.Add(this.lblCount);
            this.pnlTools.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTools.Location = new System.Drawing.Point(20, 76);
            this.pnlTools.Size = new System.Drawing.Size(860, 46);
            this.pnlTools.Name = "pnlTools";
            // 
            // txtSearch
            // 
            this.txtSearch.AccessibleDescription = "Search name or username";
            this.txtSearch.Location = new System.Drawing.Point(8, 8);
            this.txtSearch.Size = new System.Drawing.Size(260, 25);
            this.txtSearch.Tag = "search";
            this.txtSearch.Name = "txtSearch";
            // 
            // lblFilter
            // 
            this.lblFilter.AutoSize = true;
            this.lblFilter.Location = new System.Drawing.Point(288, 12);
            this.lblFilter.Size = new System.Drawing.Size(28, 17);
            this.lblFilter.Tag = "field";
            this.lblFilter.Text = "Role";
            this.lblFilter.Name = "lblFilter";
            // 
            // cboRole
            // 
            this.cboRole.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboRole.Location = new System.Drawing.Point(330, 8);
            this.cboRole.Size = new System.Drawing.Size(150, 25);
            this.cboRole.Name = "cboRole";
            this.cboRole.SelectionChangeCommitted += new System.EventHandler(this.cboRole_SelectionChangeCommitted);
            // 
            // lblBranchFilter
            // 
            this.lblBranchFilter.AutoSize = true;
            this.lblBranchFilter.Location = new System.Drawing.Point(500, 12);
            this.lblBranchFilter.Size = new System.Drawing.Size(46, 17);
            this.lblBranchFilter.Tag = "field";
            this.lblBranchFilter.Text = "Branch";
            this.lblBranchFilter.Visible = false;
            this.lblBranchFilter.Name = "lblBranchFilter";
            // 
            // cboBranch
            // 
            this.cboBranch.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboBranch.Location = new System.Drawing.Point(556, 8);
            this.cboBranch.Size = new System.Drawing.Size(170, 25);
            this.cboBranch.Visible = false;
            this.cboBranch.Name = "cboBranch";
            this.cboBranch.SelectionChangeCommitted += new System.EventHandler(this.cboBranch_SelectionChangeCommitted);
            // 
            // lblCount
            // 
            this.lblCount.Location = new System.Drawing.Point(500, 12);
            this.lblCount.Size = new System.Drawing.Size(150, 17);
            this.lblCount.Tag = "subtitle";
            this.lblCount.Text = "";
            this.lblCount.Name = "lblCount";
            // 
            // lblHint
            // 
            this.lblHint.AutoSize = true;
            this.lblHint.Location = new System.Drawing.Point(0, 0);
            this.lblHint.Size = new System.Drawing.Size(280, 17);
            this.lblHint.Tag = "hint";
            this.lblHint.Text = "Click a user to see them or disable them";
            this.lblHint.Name = "lblHint";
            // 
            // UsersListView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.pnlTop.Visible = false;
            this.Name = "UsersListView";
            this.Size = new System.Drawing.Size(900, 472);
            this.Controls.Add(this.pnlGrid);
            this.Controls.Add(this.flpFilters);
            this.Controls.Add(this.pnlTools);
            ((System.ComponentModel.ISupportInitialize)(this.dgvMain)).EndInit();
            this.pnlGrid.ResumeLayout(false);
            this.pnlGrid.PerformLayout();
            this.flpPager.ResumeLayout(false);
            this.flpPager.PerformLayout();
            this.pnlTools.ResumeLayout(false);
            this.pnlTools.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Panel pnlGrid;
        private System.Windows.Forms.DataGridView dgvMain;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFullName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colUsername;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRole;
        private System.Windows.Forms.DataGridViewTextBoxColumn colBranch;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLastSignIn;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStatus;
        private Aperture_CRM.Views.Shared.Components.Pager flpPager;
        private Aperture_CRM.Views.Shared.Components.FilterChips flpFilters;
        private System.Windows.Forms.Panel pnlTools;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Label lblFilter;
        private System.Windows.Forms.ComboBox cboRole;
        private System.Windows.Forms.Label lblBranchFilter;
        private System.Windows.Forms.ComboBox cboBranch;
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.Label lblHint;
    }
}
