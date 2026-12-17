namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings
{
    partial class ListEditor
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
            this.lblCount = new System.Windows.Forms.Label();
            this.btnAdd = new System.Windows.Forms.Button();
            this.btnToggle = new System.Windows.Forms.Button();
            this.btnEdit = new System.Windows.Forms.Button();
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
            this.pnlGrid.Size = new System.Drawing.Size(860, 420);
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
            this.dgvMain.SelectionChanged += new System.EventHandler(this.dgvMain_SelectionChanged);
            this.dgvMain.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvMain_CellDoubleClick);
            // 
            // flpPager
            // 
            this.flpPager.Controls.Add(this.lblHint);
            this.flpPager.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.flpPager.Location = new System.Drawing.Point(12, 366);
            this.flpPager.Size = new System.Drawing.Size(836, 44);
            this.flpPager.Tag = "pager";
            this.flpPager.Name = "flpPager";
            // 
            // lblHint
            // 
            this.lblHint.AutoSize = true;
            this.lblHint.Location = new System.Drawing.Point(0, 0);
            this.lblHint.Size = new System.Drawing.Size(217, 17);
            this.lblHint.Tag = "hint";
            this.lblHint.Text = "Double-click a row to rename it";
            this.lblHint.Name = "lblHint";
            // 
            // flpFilters
            // 
            this.flpFilters.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpFilters.Location = new System.Drawing.Point(0, 46);
            this.flpFilters.Size = new System.Drawing.Size(860, 6);
            this.flpFilters.Tag = "filter-chips";
            this.flpFilters.Name = "flpFilters";
            // 
            // pnlTools
            // 
            this.pnlTools.Controls.Add(this.txtSearch);
            this.pnlTools.Controls.Add(this.lblCount);
            this.pnlTools.Controls.Add(this.btnAdd);
            this.pnlTools.Controls.Add(this.btnToggle);
            this.pnlTools.Controls.Add(this.btnEdit);
            this.pnlTools.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTools.Location = new System.Drawing.Point(0, 0);
            this.pnlTools.Size = new System.Drawing.Size(860, 46);
            this.pnlTools.Name = "pnlTools";
            // 
            // txtSearch
            // 
            this.txtSearch.AccessibleDescription = "Search";
            this.txtSearch.Location = new System.Drawing.Point(8, 8);
            this.txtSearch.Size = new System.Drawing.Size(260, 25);
            this.txtSearch.Tag = "search";
            this.txtSearch.Name = "txtSearch";
            // 
            // lblCount
            // 
            this.lblCount.Location = new System.Drawing.Point(288, 12);
            this.lblCount.Size = new System.Drawing.Size(150, 17);
            this.lblCount.Tag = "subtitle";
            this.lblCount.Text = "";
            this.lblCount.Name = "lblCount";
            // 
            // btnAdd
            // 
            this.btnAdd.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.btnAdd.Location = new System.Drawing.Point(724, 4);
            this.btnAdd.Size = new System.Drawing.Size(136, 34);
            this.btnAdd.Tag = "primary";
            this.btnAdd.Text = "Add";
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);
            // 
            // btnToggle
            // 
            this.btnToggle.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.btnToggle.Location = new System.Drawing.Point(600, 4);
            this.btnToggle.Size = new System.Drawing.Size(116, 34);
            this.btnToggle.Tag = "secondary";
            this.btnToggle.Text = "Deactivate";
            this.btnToggle.Name = "btnToggle";
            this.btnToggle.Click += new System.EventHandler(this.btnToggle_Click);
            // 
            // btnEdit
            // 
            this.btnEdit.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.btnEdit.Location = new System.Drawing.Point(500, 4);
            this.btnEdit.Size = new System.Drawing.Size(92, 34);
            this.btnEdit.Tag = "secondary";
            this.btnEdit.Text = "Rename";
            this.btnEdit.Name = "btnEdit";
            this.btnEdit.Click += new System.EventHandler(this.btnEdit_Click);
            // 
            // ListEditor
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.pnlTop.Visible = false;
            this.Name = "ListEditor";
            this.Size = new System.Drawing.Size(860, 472);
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
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.Button btnToggle;
        private System.Windows.Forms.Button btnEdit;
    }
}
