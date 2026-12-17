using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard;
namespace Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions
{
    partial class TenantsListView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.pnlGrid = new System.Windows.Forms.Panel();
            this.dgvMain = new System.Windows.Forms.DataGridView();
            this.colCompanyName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCode = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colPlan = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colEnds = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDaysLeft = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colUsers = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.flpPager = new Aperture_CRM.Views.Shared.Components.Pager();
            this.flpFilters = new Aperture_CRM.Views.Shared.Components.FilterChips();
            this.pnlTools = new System.Windows.Forms.Panel();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.lblFilter = new System.Windows.Forms.Label();
            this.cboPlan = new System.Windows.Forms.ComboBox();
            this.lblStatusFilter = new System.Windows.Forms.Label();
            this.cboStatus = new System.Windows.Forms.ComboBox();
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
            this.colCompanyName,
            this.colCode,
            this.colPlan,
            this.colStatus,
            this.colEnds,
            this.colDaysLeft,
            this.colUsers});
            this.dgvMain.AccessibleDescription = "No stores match.";
            this.dgvMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvMain.Location = new System.Drawing.Point(12, 12);
            this.dgvMain.Size = new System.Drawing.Size(600, 300);
            this.dgvMain.Name = "dgvMain";
            this.dgvMain.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvMain_CellClick);
            this.dgvMain.KeyDown += new System.Windows.Forms.KeyEventHandler(this.dgvMain_KeyDown);
            // 
            // colCompanyName
            // 
            this.colCompanyName.DataPropertyName = "CompanyName";
            this.colCompanyName.FillWeight = 190F;
            this.colCompanyName.HeaderText = "Company";
            this.colCompanyName.MinimumWidth = 120;
            this.colCompanyName.Name = "colCompanyName";
            this.colCompanyName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colCode
            // 
            this.colCode.DataPropertyName = "Code";
            this.colCode.FillWeight = 80F;
            this.colCode.HeaderText = "Code";
            this.colCode.MinimumWidth = 70;
            this.colCode.Name = "colCode";
            this.colCode.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colPlan
            // 
            this.colPlan.DataPropertyName = "Plan";
            this.colPlan.FillWeight = 80F;
            this.colPlan.HeaderText = "Plan";
            this.colPlan.MinimumWidth = 70;
            this.colPlan.Name = "colPlan";
            this.colPlan.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colStatus
            // 
            this.colStatus.DataPropertyName = "Status";
            this.colStatus.FillWeight = 100F;
            this.colStatus.HeaderText = "Status";
            this.colStatus.MinimumWidth = 110;
            this.colStatus.Name = "colStatus";
            this.colStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colEnds
            // 
            this.colEnds.DataPropertyName = "Ends";
            this.colEnds.FillWeight = 110F;
            this.colEnds.HeaderText = "Ends";
            this.colEnds.MinimumWidth = 100;
            this.colEnds.Name = "colEnds";
            this.colEnds.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colDaysLeft
            // 
            this.colDaysLeft.DataPropertyName = "DaysLeft";
            this.colDaysLeft.FillWeight = 80F;
            this.colDaysLeft.HeaderText = "Days left";
            this.colDaysLeft.MinimumWidth = 70;
            this.colDaysLeft.Name = "colDaysLeft";
            this.colDaysLeft.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colUsers
            // 
            this.colUsers.DataPropertyName = "Users";
            this.colUsers.FillWeight = 60F;
            this.colUsers.HeaderText = "Users";
            this.colUsers.MinimumWidth = 60;
            this.colUsers.Name = "colUsers";
            this.colUsers.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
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
            this.pnlTools.Controls.Add(this.cboPlan);
            this.pnlTools.Controls.Add(this.lblStatusFilter);
            this.pnlTools.Controls.Add(this.cboStatus);
            this.pnlTools.Controls.Add(this.lblCount);
            this.pnlTools.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTools.Location = new System.Drawing.Point(20, 76);
            this.pnlTools.Size = new System.Drawing.Size(860, 46);
            this.pnlTools.Name = "pnlTools";
            // 
            // txtSearch
            // 
            this.txtSearch.AccessibleDescription = "Search company or code";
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
            this.lblFilter.Text = "Plan";
            this.lblFilter.Name = "lblFilter";
            // 
            // cboPlan
            // 
            this.cboPlan.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboPlan.Location = new System.Drawing.Point(330, 8);
            this.cboPlan.Size = new System.Drawing.Size(150, 25);
            this.cboPlan.Name = "cboPlan";
            this.cboPlan.SelectionChangeCommitted += new System.EventHandler(this.cboPlan_SelectionChangeCommitted);
            // 
            // lblStatusFilter
            // 
            this.lblStatusFilter.AutoSize = true;
            this.lblStatusFilter.Location = new System.Drawing.Point(500, 12);
            this.lblStatusFilter.Size = new System.Drawing.Size(42, 17);
            this.lblStatusFilter.Tag = "field";
            this.lblStatusFilter.Text = "Status";
            this.lblStatusFilter.Name = "lblStatusFilter";
            // 
            // cboStatus
            // 
            this.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboStatus.Location = new System.Drawing.Point(556, 8);
            this.cboStatus.Size = new System.Drawing.Size(170, 25);
            this.cboStatus.Name = "cboStatus";
            this.cboStatus.SelectionChangeCommitted += new System.EventHandler(this.cboStatus_SelectionChangeCommitted);
            // 
            // lblCount
            // 
            this.lblCount.Location = new System.Drawing.Point(744, 12);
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
            this.lblHint.Text = "Click a store to change its plan or dates, or to suspend it";
            this.lblHint.Name = "lblHint";
            // 
            // TenantsListView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.pnlTop.Visible = false;
            this.Name = "TenantsListView";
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
        private System.Windows.Forms.DataGridViewTextBoxColumn colCompanyName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCode;
        private System.Windows.Forms.DataGridViewTextBoxColumn colPlan;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colEnds;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDaysLeft;
        private System.Windows.Forms.DataGridViewTextBoxColumn colUsers;
        private Aperture_CRM.Views.Shared.Components.Pager flpPager;
        private Aperture_CRM.Views.Shared.Components.FilterChips flpFilters;
        private System.Windows.Forms.Panel pnlTools;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Label lblFilter;
        private System.Windows.Forms.ComboBox cboPlan;
        private System.Windows.Forms.Label lblStatusFilter;
        private System.Windows.Forms.ComboBox cboStatus;
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.Label lblHint;
    }
}
