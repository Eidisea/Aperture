namespace Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction
{
    partial class LogCustomerInteractionView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.btnLog = new System.Windows.Forms.Button();
            this.pnlGrid = new System.Windows.Forms.Panel();
            this.dgvMain = new System.Windows.Forms.DataGridView();
            this.colDate = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colType = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCustomerName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSummary = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLoggedBy = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.flpPager = new Aperture_CRM.Views.Shared.Components.Pager();
            this.flpFilters = new Aperture_CRM.Views.Shared.Components.FilterChips();
            this.pnlTools = new System.Windows.Forms.Panel();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.lblFilter = new System.Windows.Forms.Label();
            this.cboType = new System.Windows.Forms.ComboBox();
            this.lblCount = new System.Windows.Forms.Label();
            this.lblHint = new System.Windows.Forms.Label();
            this.lblStatus = new System.Windows.Forms.Label();
            this.cboStatus = new System.Windows.Forms.ComboBox();
            this.chkOverdue = new System.Windows.Forms.CheckBox();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMain)).BeginInit();
            this.pnlGrid.SuspendLayout();
            this.flpPager.SuspendLayout();
            this.pnlTools.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnLog
            // 
            this.btnLog.Size = new System.Drawing.Size(150, 36);
            this.btnLog.Tag = "primary";
            this.btnLog.Text = "Log interaction";
            this.btnLog.Name = "btnLog";
            this.btnLog.Click += new System.EventHandler(this.btnLog_Click);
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
            this.colDate,
            this.colType,
            this.colCustomerName,
            this.colSummary,
            this.colStatus,
            this.colLoggedBy});
            this.dgvMain.AccessibleDescription = "No interactions match.";
            this.dgvMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvMain.Location = new System.Drawing.Point(12, 12);
            this.dgvMain.Size = new System.Drawing.Size(600, 300);
            this.dgvMain.Name = "dgvMain";
            this.dgvMain.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvMain_CellClick);
            this.dgvMain.KeyDown += new System.Windows.Forms.KeyEventHandler(this.dgvMain_KeyDown);
            // 
            // colDate
            // 
            this.colDate.DataPropertyName = "Date";
            this.colDate.FillWeight = 60F;
            this.colDate.HeaderText = "Date";
            this.colDate.MinimumWidth = 60;
            this.colDate.Name = "colDate";
            this.colDate.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colType
            // 
            this.colType.DataPropertyName = "Type";
            this.colType.FillWeight = 70F;
            this.colType.HeaderText = "Type";
            this.colType.MinimumWidth = 60;
            this.colType.Name = "colType";
            this.colType.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colCustomerName
            // 
            this.colCustomerName.DataPropertyName = "CustomerName";
            this.colCustomerName.FillWeight = 120F;
            this.colCustomerName.HeaderText = "Customer";
            this.colCustomerName.MinimumWidth = 110;
            this.colCustomerName.Name = "colCustomerName";
            this.colCustomerName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colSummary
            // 
            this.colSummary.DataPropertyName = "Summary";
            this.colSummary.FillWeight = 220F;
            this.colSummary.HeaderText = "Summary";
            this.colSummary.MinimumWidth = 60;
            this.colSummary.Name = "colSummary";
            this.colSummary.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colStatus
            // 
            this.colStatus.DataPropertyName = "Status";
            this.colStatus.FillWeight = 90F;
            this.colStatus.HeaderText = "Status";
            this.colStatus.MinimumWidth = 90;
            this.colStatus.Name = "colStatus";
            this.colStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colLoggedBy
            // 
            this.colLoggedBy.DataPropertyName = "LoggedBy";
            this.colLoggedBy.FillWeight = 90F;
            this.colLoggedBy.HeaderText = "Logged by";
            this.colLoggedBy.MinimumWidth = 60;
            this.colLoggedBy.Name = "colLoggedBy";
            this.colLoggedBy.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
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
            this.pnlTools.Controls.Add(this.cboType);
            this.pnlTools.Controls.Add(this.lblCount);
            this.pnlTools.Controls.Add(this.lblStatus);
            this.pnlTools.Controls.Add(this.cboStatus);
            this.pnlTools.Controls.Add(this.chkOverdue);
            this.pnlTools.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTools.Location = new System.Drawing.Point(20, 76);
            this.pnlTools.Size = new System.Drawing.Size(860, 46);
            this.pnlTools.Name = "pnlTools";
            // 
            // txtSearch
            // 
            this.txtSearch.AccessibleDescription = "Search customer or text";
            this.txtSearch.Location = new System.Drawing.Point(8, 8);
            this.txtSearch.Size = new System.Drawing.Size(230, 25);
            this.txtSearch.Tag = "search";
            this.txtSearch.Name = "txtSearch";
            // 
            // lblFilter
            // 
            this.lblFilter.AutoSize = true;
            this.lblFilter.Location = new System.Drawing.Point(258, 12);
            this.lblFilter.Size = new System.Drawing.Size(28, 17);
            this.lblFilter.Tag = "field";
            this.lblFilter.Text = "Type";
            this.lblFilter.Name = "lblFilter";
            // 
            // cboType
            // 
            this.cboType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboType.Location = new System.Drawing.Point(306, 8);
            this.cboType.Size = new System.Drawing.Size(150, 25);
            this.cboType.Name = "cboType";
            this.cboType.SelectionChangeCommitted += new System.EventHandler(this.cboType_SelectionChangeCommitted);
            // 
            // lblCount
            // 
            this.lblCount.Location = new System.Drawing.Point(830, 12);
            this.lblCount.Size = new System.Drawing.Size(120, 17);
            this.lblCount.Tag = "subtitle";
            this.lblCount.Text = "";
            this.lblCount.Name = "lblCount";
            // 
            // lblHint
            // 
            this.lblHint.AutoSize = true;
            this.lblHint.Location = new System.Drawing.Point(0, 0);
            this.lblHint.Size = new System.Drawing.Size(154, 17);
            this.lblHint.Tag = "hint";
            this.lblHint.Text = "Click a row to open it";
            this.lblHint.Name = "lblHint";
            // 
            // lblStatus
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.Location = new System.Drawing.Point(486, 12);
            this.lblStatus.Size = new System.Drawing.Size(42, 17);
            this.lblStatus.Tag = "field";
            this.lblStatus.Text = "Status";
            this.lblStatus.Name = "lblStatus";
            // 
            // cboStatus
            // 
            this.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboStatus.Location = new System.Drawing.Point(540, 8);
            this.cboStatus.Size = new System.Drawing.Size(150, 25);
            this.cboStatus.Name = "cboStatus";
            this.cboStatus.SelectionChangeCommitted += new System.EventHandler(this.cboStatus_SelectionChangeCommitted);
            // 
            // chkOverdue
            // 
            this.chkOverdue.AutoSize = true;
            this.chkOverdue.Location = new System.Drawing.Point(706, 11);
            this.chkOverdue.Size = new System.Drawing.Size(110, 21);
            this.chkOverdue.Text = "Overdue only";
            this.chkOverdue.Name = "chkOverdue";
            this.chkOverdue.CheckedChanged += new System.EventHandler(this.chkOverdue_CheckedChanged);
            // 
            // LogCustomerInteractionView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.lblTitle.Text = "Interactions";
            this.lblSubtitle.Text = "Inquiries, complaints and feedback";
            this.Name = "LogCustomerInteractionView";
            this.Size = new System.Drawing.Size(1040, 600);
            this.Controls.Add(this.pnlGrid);
            this.Controls.Add(this.flpFilters);
            this.Controls.Add(this.pnlTools);
            this.flpActions.Controls.Add(this.btnLog);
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

        private System.Windows.Forms.Button btnLog;
        private System.Windows.Forms.Panel pnlGrid;
        private System.Windows.Forms.DataGridView dgvMain;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDate;
        private System.Windows.Forms.DataGridViewTextBoxColumn colType;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCustomerName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSummary;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLoggedBy;
        private Aperture_CRM.Views.Shared.Components.Pager flpPager;
        private Aperture_CRM.Views.Shared.Components.FilterChips flpFilters;
        private System.Windows.Forms.Panel pnlTools;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Label lblFilter;
        private System.Windows.Forms.ComboBox cboType;
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.Label lblHint;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.ComboBox cboStatus;
        private System.Windows.Forms.CheckBox chkOverdue;
    }
}
