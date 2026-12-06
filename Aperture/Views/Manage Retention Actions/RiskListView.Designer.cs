namespace Aperture_CRM.Views.Manage_Retention_Actions
{
    partial class RiskListView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.pnlGrid = new System.Windows.Forms.Panel();
            this.dgvMain = new System.Windows.Forms.DataGridView();
            this.flpPager = new Aperture_CRM.Views.Shared.Components.Pager();
            this.lblHint = new System.Windows.Forms.Label();
            this.flpFilters = new Aperture_CRM.Views.Shared.Components.FilterChips();
            this.pnlTools = new System.Windows.Forms.Panel();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.lblShow = new System.Windows.Forms.Label();
            this.cboSegment = new System.Windows.Forms.ComboBox();
            this.lblCount = new System.Windows.Forms.Label();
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
            this.pnlGrid.Location = new System.Drawing.Point(0, 52);
            this.pnlGrid.Size = new System.Drawing.Size(900, 420);
            this.pnlGrid.Tag = "card";
            this.pnlGrid.Name = "pnlGrid";
            // 
            // dgvMain
            // 
            this.dgvMain.AccessibleDescription = "Nothing here yet.";
            this.dgvMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvMain.Location = new System.Drawing.Point(12, 12);
            this.dgvMain.Size = new System.Drawing.Size(600, 300);
            this.dgvMain.Name = "dgvMain";
            this.dgvMain.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvMain_CellClick);
            // 
            // flpPager
            // 
            this.flpPager.Controls.Add(this.lblHint);
            this.flpPager.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.flpPager.Location = new System.Drawing.Point(12, 366);
            this.flpPager.Size = new System.Drawing.Size(876, 44);
            this.flpPager.Tag = "pager";
            this.flpPager.Name = "flpPager";
            // 
            // lblHint
            // 
            this.lblHint.AutoSize = true;
            this.lblHint.Location = new System.Drawing.Point(0, 0);
            this.lblHint.Size = new System.Drawing.Size(20, 17);
            this.lblHint.Tag = "hint";
            this.lblHint.Text = "";
            this.lblHint.Name = "lblHint";
            // 
            // flpFilters
            // 
            this.flpFilters.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpFilters.Location = new System.Drawing.Point(0, 46);
            this.flpFilters.Size = new System.Drawing.Size(900, 6);
            this.flpFilters.Tag = "filter-chips";
            this.flpFilters.Name = "flpFilters";
            // 
            // pnlTools
            // 
            this.pnlTools.Controls.Add(this.txtSearch);
            this.pnlTools.Controls.Add(this.lblShow);
            this.pnlTools.Controls.Add(this.cboSegment);
            this.pnlTools.Controls.Add(this.lblCount);
            this.pnlTools.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTools.Location = new System.Drawing.Point(0, 0);
            this.pnlTools.Size = new System.Drawing.Size(900, 46);
            this.pnlTools.Name = "pnlTools";
            // 
            // txtSearch
            // 
            this.txtSearch.AccessibleDescription = "Search customers";
            this.txtSearch.Location = new System.Drawing.Point(8, 8);
            this.txtSearch.Size = new System.Drawing.Size(240, 25);
            this.txtSearch.Tag = "search";
            this.txtSearch.Name = "txtSearch";
            // 
            // lblShow
            // 
            this.lblShow.AutoSize = true;
            this.lblShow.Location = new System.Drawing.Point(268, 12);
            this.lblShow.Size = new System.Drawing.Size(28, 17);
            this.lblShow.Tag = "field";
            this.lblShow.Text = "Show";
            this.lblShow.Name = "lblShow";
            // 
            // cboSegment
            // 
            this.cboSegment.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboSegment.Location = new System.Drawing.Point(314, 8);
            this.cboSegment.Size = new System.Drawing.Size(150, 25);
            this.cboSegment.Name = "cboSegment";
            this.cboSegment.SelectionChangeCommitted += new System.EventHandler(this.cboSegment_SelectionChangeCommitted);
            // 
            // lblCount
            // 
            this.lblCount.Location = new System.Drawing.Point(484, 12);
            this.lblCount.Size = new System.Drawing.Size(200, 17);
            this.lblCount.Tag = "subtitle";
            this.lblCount.Text = "";
            this.lblCount.Name = "lblCount";
            // 
            // RiskListView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.pnlTop.Visible = false;
            this.Name = "RiskListView";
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
        private Aperture_CRM.Views.Shared.Components.Pager flpPager;
        private System.Windows.Forms.Label lblHint;
        private Aperture_CRM.Views.Shared.Components.FilterChips flpFilters;
        private System.Windows.Forms.Panel pnlTools;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Label lblShow;
        private System.Windows.Forms.ComboBox cboSegment;
        private System.Windows.Forms.Label lblCount;
    }
}
