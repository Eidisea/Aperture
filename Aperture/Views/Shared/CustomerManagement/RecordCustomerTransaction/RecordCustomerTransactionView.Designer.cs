namespace Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction
{
    partial class RecordCustomerTransactionView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            this.btnRecordSale = new System.Windows.Forms.Button();
            this.pnlGrid = new System.Windows.Forms.Panel();
            this.dgvMain = new System.Windows.Forms.DataGridView();
            this.colDate = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colOrNumber = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCustomerName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colItems = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colPayment = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colTotal = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.flpPager = new Aperture_CRM.Views.Shared.Components.Pager();
            this.flpFilters = new Aperture_CRM.Views.Shared.Components.FilterChips();
            this.pnlTools = new System.Windows.Forms.Panel();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.lblFilter = new System.Windows.Forms.Label();
            this.cboPeriod = new System.Windows.Forms.ComboBox();
            this.lblCount = new System.Windows.Forms.Label();
            this.lblHint = new System.Windows.Forms.Label();
            this.lblPayment = new System.Windows.Forms.Label();
            this.cboPayment = new System.Windows.Forms.ComboBox();
            this.dtpFrom = new System.Windows.Forms.DateTimePicker();
            this.dtpTo = new System.Windows.Forms.DateTimePicker();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMain)).BeginInit();
            this.pnlGrid.SuspendLayout();
            this.flpPager.SuspendLayout();
            this.pnlTools.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnRecordSale
            // 
            this.btnRecordSale.Size = new System.Drawing.Size(128, 36);
            this.btnRecordSale.Tag = "primary";
            this.btnRecordSale.Text = "Record sale";
            this.btnRecordSale.Name = "btnRecordSale";
            this.btnRecordSale.Click += new System.EventHandler(this.btnRecordSale_Click);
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
            this.colOrNumber,
            this.colCustomerName,
            this.colItems,
            this.colPayment,
            this.colTotal,
            this.colStatus});
            this.dgvMain.AccessibleDescription = "No sales match.";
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
            this.colDate.FillWeight = 62F;
            this.colDate.HeaderText = "Date";
            this.colDate.MinimumWidth = 60;
            this.colDate.Name = "colDate";
            this.colDate.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colOrNumber
            // 
            this.colOrNumber.DataPropertyName = "OrNumber";
            this.colOrNumber.FillWeight = 125F;
            this.colOrNumber.HeaderText = "OR number";
            this.colOrNumber.MinimumWidth = 60;
            this.colOrNumber.Name = "colOrNumber";
            this.colOrNumber.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colCustomerName
            // 
            this.colCustomerName.DataPropertyName = "CustomerName";
            this.colCustomerName.FillWeight = 165F;
            this.colCustomerName.HeaderText = "Customer";
            this.colCustomerName.MinimumWidth = 110;
            this.colCustomerName.Name = "colCustomerName";
            this.colCustomerName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colItems
            // 
            this.colItems.DataPropertyName = "Items";
            this.colItems.FillWeight = 160F;
            this.colItems.HeaderText = "Items";
            this.colItems.MinimumWidth = 60;
            this.colItems.Name = "colItems";
            this.colItems.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colPayment
            // 
            this.colPayment.DataPropertyName = "Payment";
            this.colPayment.FillWeight = 100F;
            this.colPayment.HeaderText = "Payment";
            this.colPayment.MinimumWidth = 60;
            this.colPayment.Name = "colPayment";
            this.colPayment.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colTotal
            // 
            this.colTotal.DataPropertyName = "Total";
            dataGridViewCellStyle1.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle1.Format = "\u20B1#,##0.00";
            this.colTotal.DefaultCellStyle = dataGridViewCellStyle1;
            this.colTotal.FillWeight = 100F;
            this.colTotal.HeaderText = "Total";
            this.colTotal.MinimumWidth = 112;
            this.colTotal.Name = "colTotal";
            this.colTotal.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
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
            this.pnlTools.Controls.Add(this.cboPeriod);
            this.pnlTools.Controls.Add(this.lblCount);
            this.pnlTools.Controls.Add(this.lblPayment);
            this.pnlTools.Controls.Add(this.cboPayment);
            this.pnlTools.Controls.Add(this.dtpFrom);
            this.pnlTools.Controls.Add(this.dtpTo);
            this.pnlTools.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTools.Location = new System.Drawing.Point(20, 76);
            this.pnlTools.Size = new System.Drawing.Size(860, 46);
            this.pnlTools.Name = "pnlTools";
            // 
            // txtSearch
            // 
            this.txtSearch.AccessibleDescription = "Search customer, OR number or item";
            this.txtSearch.Location = new System.Drawing.Point(8, 8);
            this.txtSearch.Size = new System.Drawing.Size(240, 25);
            this.txtSearch.Tag = "search";
            this.txtSearch.Name = "txtSearch";
            // 
            // lblFilter
            // 
            this.lblFilter.AutoSize = true;
            this.lblFilter.Location = new System.Drawing.Point(268, 12);
            this.lblFilter.Size = new System.Drawing.Size(42, 17);
            this.lblFilter.Tag = "field";
            this.lblFilter.Text = "Period";
            this.lblFilter.Name = "lblFilter";
            // 
            // cboPeriod
            // 
            this.cboPeriod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboPeriod.Location = new System.Drawing.Point(326, 8);
            this.cboPeriod.Size = new System.Drawing.Size(140, 25);
            this.cboPeriod.Name = "cboPeriod";
            this.cboPeriod.SelectionChangeCommitted += new System.EventHandler(this.cboPeriod_SelectionChangeCommitted);
            // 
            // lblCount
            // 
            this.lblCount.Location = new System.Drawing.Point(700, 12);
            this.lblCount.Size = new System.Drawing.Size(150, 17);
            this.lblCount.Tag = "subtitle";
            this.lblCount.Text = "";
            this.lblCount.Name = "lblCount";
            // 
            // lblHint
            // 
            this.lblHint.AutoSize = true;
            this.lblHint.Location = new System.Drawing.Point(0, 0);
            this.lblHint.Size = new System.Drawing.Size(203, 17);
            this.lblHint.Tag = "hint";
            this.lblHint.Text = "Click a sale to see its items";
            this.lblHint.Name = "lblHint";
            // 
            // lblPayment
            // 
            this.lblPayment.AutoSize = true;
            this.lblPayment.Location = new System.Drawing.Point(486, 12);
            this.lblPayment.Size = new System.Drawing.Size(49, 17);
            this.lblPayment.Tag = "field";
            this.lblPayment.Text = "Payment";
            this.lblPayment.Name = "lblPayment";
            // 
            // cboPayment
            // 
            this.cboPayment.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboPayment.Location = new System.Drawing.Point(552, 8);
            this.cboPayment.Size = new System.Drawing.Size(130, 25);
            this.cboPayment.Name = "cboPayment";
            this.cboPayment.SelectionChangeCommitted += new System.EventHandler(this.cboPayment_SelectionChangeCommitted);
            // 
            // dtpFrom
            // 
            this.dtpFrom.CustomFormat = "MMM d, yyyy";
            this.dtpFrom.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpFrom.Location = new System.Drawing.Point(420, 46);
            this.dtpFrom.Size = new System.Drawing.Size(130, 25);
            this.dtpFrom.Visible = false;
            this.dtpFrom.Name = "dtpFrom";
            this.dtpFrom.CloseUp += new System.EventHandler(this.dtpRange_CloseUp);
            // 
            // dtpTo
            // 
            this.dtpTo.CustomFormat = "MMM d, yyyy";
            this.dtpTo.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpTo.Location = new System.Drawing.Point(560, 46);
            this.dtpTo.Size = new System.Drawing.Size(130, 25);
            this.dtpTo.Visible = false;
            this.dtpTo.Name = "dtpTo";
            this.dtpTo.CloseUp += new System.EventHandler(this.dtpRange_CloseUp);
            // 
            // RecordCustomerTransactionView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.lblTitle.Text = "Sales";
            this.lblSubtitle.Text = "One row per receipt, newest first";
            this.Name = "RecordCustomerTransactionView";
            this.Size = new System.Drawing.Size(1040, 600);
            this.Controls.Add(this.pnlGrid);
            this.Controls.Add(this.flpFilters);
            this.Controls.Add(this.pnlTools);
            this.flpActions.Controls.Add(this.btnRecordSale);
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

        private System.Windows.Forms.Button btnRecordSale;
        private System.Windows.Forms.Panel pnlGrid;
        private System.Windows.Forms.DataGridView dgvMain;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDate;
        private System.Windows.Forms.DataGridViewTextBoxColumn colOrNumber;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCustomerName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colItems;
        private System.Windows.Forms.DataGridViewTextBoxColumn colPayment;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTotal;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStatus;
        private Aperture_CRM.Views.Shared.Components.Pager flpPager;
        private Aperture_CRM.Views.Shared.Components.FilterChips flpFilters;
        private System.Windows.Forms.Panel pnlTools;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Label lblFilter;
        private System.Windows.Forms.ComboBox cboPeriod;
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.Label lblHint;
        private System.Windows.Forms.Label lblPayment;
        private System.Windows.Forms.ComboBox cboPayment;
        private System.Windows.Forms.DateTimePicker dtpFrom;
        private System.Windows.Forms.DateTimePicker dtpTo;
    }
}
