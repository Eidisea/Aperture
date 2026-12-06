namespace Aperture_CRM.Views.Manage_Customers
{
    partial class ManageCustomersView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.btnAdd = new System.Windows.Forms.Button();
            this.pnlGrid = new System.Windows.Forms.Panel();
            this.dgvMain = new System.Windows.Forms.DataGridView();
            this.flpPager = new Aperture_CRM.Views.Shared.Components.Pager();
            this.flpFilters = new Aperture_CRM.Views.Shared.Components.FilterChips();
            this.pnlTools = new System.Windows.Forms.Panel();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.lblFilter = new System.Windows.Forms.Label();
            this.cboStatus = new System.Windows.Forms.ComboBox();
            this.lblCount = new System.Windows.Forms.Label();
            this.lblHint = new System.Windows.Forms.Label();
            this.chkMissing = new System.Windows.Forms.CheckBox();
            this.lblSegment = new System.Windows.Forms.Label();
            this.cboSegment = new System.Windows.Forms.ComboBox();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMain)).BeginInit();
            this.pnlGrid.SuspendLayout();
            this.flpPager.SuspendLayout();
            this.pnlTools.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnAdd
            // 
            this.btnAdd.Size = new System.Drawing.Size(140, 36);
            this.btnAdd.Tag = "primary";
            this.btnAdd.Text = "Add contact";
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);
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
            this.dgvMain.AccessibleDescription = "No one matches. Check the spelling or add them as a contact.";
            this.dgvMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvMain.Location = new System.Drawing.Point(12, 12);
            this.dgvMain.Size = new System.Drawing.Size(600, 300);
            this.dgvMain.Name = "dgvMain";
            this.dgvMain.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvMain_CellClick);
            this.dgvMain.KeyDown += new System.Windows.Forms.KeyEventHandler(this.dgvMain_KeyDown);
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
            this.pnlTools.Controls.Add(this.cboStatus);
            this.pnlTools.Controls.Add(this.lblCount);
            this.pnlTools.Controls.Add(this.chkMissing);
            this.pnlTools.Controls.Add(this.lblSegment);
            this.pnlTools.Controls.Add(this.cboSegment);
            this.pnlTools.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTools.Location = new System.Drawing.Point(20, 76);
            this.pnlTools.Size = new System.Drawing.Size(860, 46);
            this.pnlTools.Name = "pnlTools";
            // 
            // txtSearch
            // 
            this.txtSearch.AccessibleDescription = "Search name, mobile or details";
            this.txtSearch.Location = new System.Drawing.Point(8, 8);
            this.txtSearch.Size = new System.Drawing.Size(210, 25);
            this.txtSearch.Tag = "search";
            this.txtSearch.Name = "txtSearch";
            // 
            // lblFilter
            // 
            this.lblFilter.AutoSize = true;
            this.lblFilter.Location = new System.Drawing.Point(232, 12);
            this.lblFilter.Size = new System.Drawing.Size(42, 17);
            this.lblFilter.Tag = "field";
            this.lblFilter.Text = "Status";
            this.lblFilter.Name = "lblFilter";
            // 
            // cboStatus
            // 
            this.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboStatus.Location = new System.Drawing.Point(284, 8);
            this.cboStatus.Size = new System.Drawing.Size(130, 25);
            this.cboStatus.Name = "cboStatus";
            this.cboStatus.SelectionChangeCommitted += new System.EventHandler(this.cboStatus_SelectionChangeCommitted);
            // 
            // lblCount
            // 
            this.lblCount.Location = new System.Drawing.Point(762, 12);
            this.lblCount.Size = new System.Drawing.Size(84, 17);
            this.lblCount.Tag = "subtitle";
            this.lblCount.Text = "";
            this.lblCount.Name = "lblCount";
            // 
            // lblHint
            // 
            this.lblHint.AutoSize = true;
            this.lblHint.Location = new System.Drawing.Point(0, 0);
            this.lblHint.Size = new System.Drawing.Size(287, 17);
            this.lblHint.Tag = "hint";
            this.lblHint.Text = "Click a name to open the customer's panel";
            this.lblHint.Name = "lblHint";
            // 
            // chkMissing
            // 
            this.chkMissing.AutoSize = true;
            this.chkMissing.Location = new System.Drawing.Point(632, 11);
            this.chkMissing.Size = new System.Drawing.Size(120, 21);
            this.chkMissing.Text = "Details missing";
            this.chkMissing.Name = "chkMissing";
            this.chkMissing.CheckedChanged += new System.EventHandler(this.chkMissing_CheckedChanged);
            // 
            // lblSegment
            // 
            this.lblSegment.AutoSize = true;
            this.lblSegment.Location = new System.Drawing.Point(432, 12);
            this.lblSegment.Size = new System.Drawing.Size(49, 17);
            this.lblSegment.Tag = "field";
            this.lblSegment.Text = "Segment";
            this.lblSegment.Name = "lblSegment";
            // 
            // cboSegment
            // 
            this.cboSegment.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboSegment.Location = new System.Drawing.Point(496, 8);
            this.cboSegment.Size = new System.Drawing.Size(120, 25);
            this.cboSegment.Name = "cboSegment";
            this.cboSegment.SelectionChangeCommitted += new System.EventHandler(this.cboSegment_SelectionChangeCommitted);
            // 
            // ManageCustomersView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.lblTitle.Text = "Customers";
            this.lblSubtitle.Text = "Contacts and customers at Main Branch";
            this.Name = "ManageCustomersView";
            this.Size = new System.Drawing.Size(900, 600);
            this.Controls.Add(this.pnlGrid);
            this.Controls.Add(this.flpFilters);
            this.Controls.Add(this.pnlTools);
            this.flpActions.Controls.Add(this.btnAdd);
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

        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.Panel pnlGrid;
        private System.Windows.Forms.DataGridView dgvMain;
        private Aperture_CRM.Views.Shared.Components.Pager flpPager;
        private Aperture_CRM.Views.Shared.Components.FilterChips flpFilters;
        private System.Windows.Forms.Panel pnlTools;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Label lblFilter;
        private System.Windows.Forms.ComboBox cboStatus;
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.Label lblHint;
        private System.Windows.Forms.CheckBox chkMissing;
        private System.Windows.Forms.Label lblSegment;
        private System.Windows.Forms.ComboBox cboSegment;
    }
}
