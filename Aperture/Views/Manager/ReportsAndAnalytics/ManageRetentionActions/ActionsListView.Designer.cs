namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    partial class ActionsListView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.pnlGrid = new System.Windows.Forms.Panel();
            this.dgvMain = new System.Windows.Forms.DataGridView();
            this.colDate = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCustomerName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAction = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colBasedOn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAssignedTo = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDue = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.flpPager = new Aperture_CRM.Views.Shared.Components.Pager();
            this.lblHint = new System.Windows.Forms.Label();
            this.flpFilters = new Aperture_CRM.Views.Shared.Components.FilterChips();
            this.pnlTools = new System.Windows.Forms.Panel();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.lblStatus = new System.Windows.Forms.Label();
            this.cboStatus = new System.Windows.Forms.ComboBox();
            this.flpWhose = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.rbMine = new System.Windows.Forms.RadioButton();
            this.rbEveryone = new System.Windows.Forms.RadioButton();
            this.lblCount = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMain)).BeginInit();
            this.pnlGrid.SuspendLayout();
            this.flpPager.SuspendLayout();
            this.pnlTools.SuspendLayout();
            this.flpWhose.SuspendLayout();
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
            this.colDate,
            this.colCustomerName,
            this.colAction,
            this.colBasedOn,
            this.colAssignedTo,
            this.colDue,
            this.colStatus});
            this.dgvMain.AccessibleDescription = "Nothing here yet.";
            this.dgvMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvMain.Location = new System.Drawing.Point(12, 12);
            this.dgvMain.Size = new System.Drawing.Size(600, 300);
            this.dgvMain.Name = "dgvMain";
            this.dgvMain.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvMain_CellClick);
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
            // colCustomerName
            // 
            this.colCustomerName.DataPropertyName = "CustomerName";
            this.colCustomerName.FillWeight = 130F;
            this.colCustomerName.HeaderText = "Customer";
            this.colCustomerName.MinimumWidth = 110;
            this.colCustomerName.Name = "colCustomerName";
            this.colCustomerName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colAction
            // 
            this.colAction.DataPropertyName = "Action";
            this.colAction.FillWeight = 110F;
            this.colAction.HeaderText = "Action";
            this.colAction.MinimumWidth = 60;
            this.colAction.Name = "colAction";
            this.colAction.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colBasedOn
            // 
            this.colBasedOn.DataPropertyName = "BasedOn";
            this.colBasedOn.FillWeight = 105F;
            this.colBasedOn.HeaderText = "Based on";
            this.colBasedOn.MinimumWidth = 60;
            this.colBasedOn.Name = "colBasedOn";
            this.colBasedOn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colAssignedTo
            // 
            this.colAssignedTo.DataPropertyName = "AssignedTo";
            this.colAssignedTo.FillWeight = 95F;
            this.colAssignedTo.HeaderText = "Assigned to";
            this.colAssignedTo.MinimumWidth = 60;
            this.colAssignedTo.Name = "colAssignedTo";
            this.colAssignedTo.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colDue
            // 
            this.colDue.DataPropertyName = "Due";
            this.colDue.FillWeight = 120F;
            this.colDue.HeaderText = "Due";
            this.colDue.MinimumWidth = 60;
            this.colDue.Name = "colDue";
            this.colDue.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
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
            this.pnlTools.Controls.Add(this.lblStatus);
            this.pnlTools.Controls.Add(this.cboStatus);
            this.pnlTools.Controls.Add(this.flpWhose);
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
            // lblStatus
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.Location = new System.Drawing.Point(268, 12);
            this.lblStatus.Size = new System.Drawing.Size(42, 17);
            this.lblStatus.Tag = "field";
            this.lblStatus.Text = "Status";
            this.lblStatus.Name = "lblStatus";
            // 
            // cboStatus
            // 
            this.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboStatus.Location = new System.Drawing.Point(322, 8);
            this.cboStatus.Size = new System.Drawing.Size(140, 25);
            this.cboStatus.Name = "cboStatus";
            this.cboStatus.SelectionChangeCommitted += new System.EventHandler(this.cboStatus_SelectionChangeCommitted);
            // 
            // flpWhose
            // 
            this.flpWhose.Controls.Add(this.rbMine);
            this.flpWhose.Controls.Add(this.rbEveryone);
            this.flpWhose.Location = new System.Drawing.Point(480, 4);
            this.flpWhose.Size = new System.Drawing.Size(250, 38);
            this.flpWhose.Tag = "segmented";
            this.flpWhose.WrapContents = false;
            this.flpWhose.Name = "flpWhose";
            // 
            // rbMine
            // 
            this.rbMine.Size = new System.Drawing.Size(118, 30);
            this.rbMine.Text = "My actions";
            this.rbMine.Name = "rbMine";
            this.rbMine.CheckedChanged += new System.EventHandler(this.rbWhose_CheckedChanged);
            // 
            // rbEveryone
            // 
            this.rbEveryone.Size = new System.Drawing.Size(118, 30);
            this.rbEveryone.Text = "Everyone";
            this.rbEveryone.Name = "rbEveryone";
            this.rbEveryone.CheckedChanged += new System.EventHandler(this.rbWhose_CheckedChanged);
            // 
            // lblCount
            // 
            this.lblCount.Location = new System.Drawing.Point(746, 12);
            this.lblCount.Size = new System.Drawing.Size(150, 17);
            this.lblCount.Tag = "subtitle";
            this.lblCount.Text = "";
            this.lblCount.Name = "lblCount";
            // 
            // ActionsListView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.pnlTop.Visible = false;
            this.Name = "ActionsListView";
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
            this.flpWhose.ResumeLayout(false);
            this.flpWhose.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Panel pnlGrid;
        private System.Windows.Forms.DataGridView dgvMain;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDate;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCustomerName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAction;
        private System.Windows.Forms.DataGridViewTextBoxColumn colBasedOn;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAssignedTo;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDue;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStatus;
        private Aperture_CRM.Views.Shared.Components.Pager flpPager;
        private System.Windows.Forms.Label lblHint;
        private Aperture_CRM.Views.Shared.Components.FilterChips flpFilters;
        private System.Windows.Forms.Panel pnlTools;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.ComboBox cboStatus;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpWhose;
        private System.Windows.Forms.RadioButton rbMine;
        private System.Windows.Forms.RadioButton rbEveryone;
        private System.Windows.Forms.Label lblCount;
    }
}
