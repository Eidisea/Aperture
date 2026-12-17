namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    partial class RiskListView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            this.pnlGrid = new System.Windows.Forms.Panel();
            this.dgvMain = new System.Windows.Forms.DataGridView();
            this.colPick = new System.Windows.Forms.DataGridViewCheckBoxColumn();
            this.colCustomerName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSegment = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLifetimeValue = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLastSale = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colWhy = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colEmail = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLogAction = new System.Windows.Forms.DataGridViewButtonColumn();
            this.flpPager = new Aperture_CRM.Views.Shared.Components.Pager();
            this.lblHint = new System.Windows.Forms.Label();
            this.flpFilters = new Aperture_CRM.Views.Shared.Components.FilterChips();
            this.pnlTools = new System.Windows.Forms.Panel();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.lblShow = new System.Windows.Forms.Label();
            this.cboSegment = new System.Windows.Forms.ComboBox();
            this.lblCount = new System.Windows.Forms.Label();
            this.btnEmailOffer = new System.Windows.Forms.Button();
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
            this.dgvMain.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colPick,
            this.colCustomerName,
            this.colSegment,
            this.colLifetimeValue,
            this.colLastSale,
            this.colWhy,
            this.colEmail,
            this.colLogAction});
            this.dgvMain.AccessibleDescription = "Nothing here yet.";
            this.dgvMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvMain.Location = new System.Drawing.Point(12, 12);
            this.dgvMain.Size = new System.Drawing.Size(600, 300);
            this.dgvMain.Name = "dgvMain";
            this.dgvMain.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvMain_CellClick);
            // 
            // colPick
            // 
            this.colPick.FillWeight = 24F;
            this.colPick.HeaderText = "";
            this.colPick.MinimumWidth = 32;
            this.colPick.Name = "colPick";
            this.colPick.ToolTipText = "Tick to email an offer";
            this.colPick.Visible = false;
            // 
            // colCustomerName
            // 
            this.colCustomerName.DataPropertyName = "CustomerName";
            this.colCustomerName.FillWeight = 130F;
            this.colCustomerName.HeaderText = "Customer";
            this.colCustomerName.MinimumWidth = 110;
            this.colCustomerName.Name = "colCustomerName";
            this.colCustomerName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colSegment
            // 
            this.colSegment.DataPropertyName = "Segment";
            this.colSegment.FillWeight = 70F;
            this.colSegment.HeaderText = "Segment";
            this.colSegment.MinimumWidth = 90;
            this.colSegment.Name = "colSegment";
            this.colSegment.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colLifetimeValue
            // 
            this.colLifetimeValue.DataPropertyName = "LifetimeValue";
            dataGridViewCellStyle1.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle1.Format = "\u20B1#,##0.00";
            this.colLifetimeValue.DefaultCellStyle = dataGridViewCellStyle1;
            this.colLifetimeValue.FillWeight = 95F;
            this.colLifetimeValue.HeaderText = "Lifetime value";
            this.colLifetimeValue.MinimumWidth = 112;
            this.colLifetimeValue.Name = "colLifetimeValue";
            this.colLifetimeValue.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colLastSale
            // 
            this.colLastSale.DataPropertyName = "LastSale";
            this.colLastSale.FillWeight = 75F;
            this.colLastSale.HeaderText = "Last sale";
            this.colLastSale.MinimumWidth = 60;
            this.colLastSale.Name = "colLastSale";
            this.colLastSale.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colWhy
            // 
            this.colWhy.DataPropertyName = "Why";
            this.colWhy.FillWeight = 260F;
            this.colWhy.HeaderText = "Why";
            this.colWhy.MinimumWidth = 60;
            this.colWhy.Name = "colWhy";
            this.colWhy.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colEmail
            // 
            this.colEmail.FillWeight = 90F;
            this.colEmail.HeaderText = "Email consent";
            this.colEmail.MinimumWidth = 90;
            this.colEmail.Name = "colEmail";
            this.colEmail.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colEmail.Visible = false;
            // 
            // colLogAction
            // 
            this.colLogAction.DataPropertyName = "LogAction";
            this.colLogAction.FillWeight = 80F;
            this.colLogAction.HeaderText = "Action";
            this.colLogAction.MinimumWidth = 110;
            this.colLogAction.Name = "colLogAction";
            this.colLogAction.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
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
            this.pnlTools.Controls.Add(this.btnEmailOffer);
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
            // btnEmailOffer
            // 
            this.btnEmailOffer.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnEmailOffer.Enabled = false;
            this.btnEmailOffer.Location = new System.Drawing.Point(740, 6);
            this.btnEmailOffer.Size = new System.Drawing.Size(150, 32);
            this.btnEmailOffer.Tag = "secondary";
            this.btnEmailOffer.Text = "Email offer";
            this.btnEmailOffer.Visible = false;
            this.btnEmailOffer.Name = "btnEmailOffer";
            this.btnEmailOffer.Click += new System.EventHandler(this.btnEmailOffer_Click);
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
        private System.Windows.Forms.DataGridViewCheckBoxColumn colPick;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCustomerName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSegment;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLifetimeValue;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLastSale;
        private System.Windows.Forms.DataGridViewTextBoxColumn colWhy;
        private System.Windows.Forms.DataGridViewTextBoxColumn colEmail;
        private System.Windows.Forms.DataGridViewButtonColumn colLogAction;
        private Aperture_CRM.Views.Shared.Components.Pager flpPager;
        private System.Windows.Forms.Label lblHint;
        private Aperture_CRM.Views.Shared.Components.FilterChips flpFilters;
        private System.Windows.Forms.Panel pnlTools;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Label lblShow;
        private System.Windows.Forms.ComboBox cboSegment;
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.Button btnEmailOffer;
    }
}
