using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions;
namespace Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard
{
    partial class PlatformOverviewView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.tlpKpis = new System.Windows.Forms.TableLayoutPanel();
            this.pnlKpi1 = new System.Windows.Forms.Panel();
            this.lblKpi1Caption = new System.Windows.Forms.Label();
            this.lblKpi1Value = new System.Windows.Forms.Label();
            this.lblKpi1Change = new System.Windows.Forms.Label();
            this.pnlKpi2 = new System.Windows.Forms.Panel();
            this.lblKpi2Caption = new System.Windows.Forms.Label();
            this.lblKpi2Value = new System.Windows.Forms.Label();
            this.lblKpi2Change = new System.Windows.Forms.Label();
            this.pnlKpi3 = new System.Windows.Forms.Panel();
            this.lblKpi3Caption = new System.Windows.Forms.Label();
            this.lblKpi3Value = new System.Windows.Forms.Label();
            this.lblKpi3Change = new System.Windows.Forms.Label();
            this.pnlKpi4 = new System.Windows.Forms.Panel();
            this.lblKpi4Caption = new System.Windows.Forms.Label();
            this.lblKpi4Value = new System.Windows.Forms.Label();
            this.lblKpi4Change = new System.Windows.Forms.Label();
            this.tlpBottom = new System.Windows.Forms.TableLayoutPanel();
            this.pnlPlans = new System.Windows.Forms.Panel();
            this.lblPlansTitle = new System.Windows.Forms.Label();
            this.lblPlansDesc = new System.Windows.Forms.Label();
            this.dgvPlans = new System.Windows.Forms.DataGridView();
            this.colPlan = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFee = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colTenants = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colActive = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRevenue = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlRevenue = new System.Windows.Forms.Panel();
            this.lblRevenueTitle = new System.Windows.Forms.Label();
            this.lblRevenueDesc = new System.Windows.Forms.Label();
            this.plotRevenue = new ScottPlot.WinForms.FormsPlot();
            this.lblLoading = new System.Windows.Forms.Label();
            this.tlpKpis.SuspendLayout();
            this.pnlKpi1.SuspendLayout();
            this.pnlKpi2.SuspendLayout();
            this.pnlKpi3.SuspendLayout();
            this.pnlKpi4.SuspendLayout();
            this.tlpBottom.SuspendLayout();
            this.pnlPlans.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPlans)).BeginInit();
            this.pnlRevenue.SuspendLayout();
            this.SuspendLayout();
            // 
            // tlpKpis
            // 
            this.tlpKpis.Controls.Add(this.pnlKpi1, 0, 0);
            this.tlpKpis.Controls.Add(this.pnlKpi2, 1, 0);
            this.tlpKpis.Controls.Add(this.pnlKpi3, 2, 0);
            this.tlpKpis.Controls.Add(this.pnlKpi4, 3, 0);
            this.tlpKpis.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpKpis.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpKpis.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpKpis.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpKpis.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpKpis.ColumnCount = 4;
            this.tlpKpis.Dock = System.Windows.Forms.DockStyle.Top;
            this.tlpKpis.Location = new System.Drawing.Point(20, 20);
            this.tlpKpis.RowCount = 1;
            this.tlpKpis.Size = new System.Drawing.Size(1000, 96);
            this.tlpKpis.Name = "tlpKpis";
            // 
            // pnlKpi1
            // 
            this.pnlKpi1.Controls.Add(this.lblKpi1Caption);
            this.pnlKpi1.Controls.Add(this.lblKpi1Value);
            this.pnlKpi1.Controls.Add(this.lblKpi1Change);
            this.pnlKpi1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlKpi1.Location = new System.Drawing.Point(0, 0);
            this.pnlKpi1.Margin = new System.Windows.Forms.Padding(0, 0, 10, 12);
            this.pnlKpi1.Size = new System.Drawing.Size(240, 84);
            this.pnlKpi1.Tag = "kpi";
            this.pnlKpi1.Name = "pnlKpi1";
            this.pnlKpi1.Click += new System.EventHandler(this.kpi_Click);
            // 
            // lblKpi1Caption
            // 
            this.lblKpi1Caption.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblKpi1Caption.AutoEllipsis = true;
            this.lblKpi1Caption.Location = new System.Drawing.Point(12, 10);
            this.lblKpi1Caption.Size = new System.Drawing.Size(216, 17);
            this.lblKpi1Caption.Text = "Tenants";
            this.lblKpi1Caption.Name = "lblKpi1Caption";
            // 
            // lblKpi1Value
            // 
            this.lblKpi1Value.Location = new System.Drawing.Point(12, 30);
            this.lblKpi1Value.Size = new System.Drawing.Size(216, 30);
            this.lblKpi1Value.Text = "—";
            this.lblKpi1Value.Name = "lblKpi1Value";
            // 
            // lblKpi1Change
            // 
            this.lblKpi1Change.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblKpi1Change.AutoEllipsis = true;
            this.lblKpi1Change.Location = new System.Drawing.Point(12, 62);
            this.lblKpi1Change.Size = new System.Drawing.Size(216, 17);
            this.lblKpi1Change.Tag = "hint";
            this.lblKpi1Change.Text = "";
            this.lblKpi1Change.Name = "lblKpi1Change";
            // 
            // pnlKpi2
            // 
            this.pnlKpi2.Controls.Add(this.lblKpi2Caption);
            this.pnlKpi2.Controls.Add(this.lblKpi2Value);
            this.pnlKpi2.Controls.Add(this.lblKpi2Change);
            this.pnlKpi2.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlKpi2.Location = new System.Drawing.Point(0, 0);
            this.pnlKpi2.Margin = new System.Windows.Forms.Padding(0, 0, 10, 12);
            this.pnlKpi2.Size = new System.Drawing.Size(240, 84);
            this.pnlKpi2.Tag = "kpi";
            this.pnlKpi2.Name = "pnlKpi2";
            this.pnlKpi2.Click += new System.EventHandler(this.kpi_Click);
            // 
            // lblKpi2Caption
            // 
            this.lblKpi2Caption.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblKpi2Caption.AutoEllipsis = true;
            this.lblKpi2Caption.Location = new System.Drawing.Point(12, 10);
            this.lblKpi2Caption.Size = new System.Drawing.Size(216, 17);
            this.lblKpi2Caption.Text = "Active";
            this.lblKpi2Caption.Name = "lblKpi2Caption";
            // 
            // lblKpi2Value
            // 
            this.lblKpi2Value.Location = new System.Drawing.Point(12, 30);
            this.lblKpi2Value.Size = new System.Drawing.Size(216, 30);
            this.lblKpi2Value.Text = "—";
            this.lblKpi2Value.Name = "lblKpi2Value";
            // 
            // lblKpi2Change
            // 
            this.lblKpi2Change.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblKpi2Change.AutoEllipsis = true;
            this.lblKpi2Change.Location = new System.Drawing.Point(12, 62);
            this.lblKpi2Change.Size = new System.Drawing.Size(216, 17);
            this.lblKpi2Change.Tag = "hint";
            this.lblKpi2Change.Text = "";
            this.lblKpi2Change.Name = "lblKpi2Change";
            // 
            // pnlKpi3
            // 
            this.pnlKpi3.Controls.Add(this.lblKpi3Caption);
            this.pnlKpi3.Controls.Add(this.lblKpi3Value);
            this.pnlKpi3.Controls.Add(this.lblKpi3Change);
            this.pnlKpi3.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlKpi3.Location = new System.Drawing.Point(0, 0);
            this.pnlKpi3.Margin = new System.Windows.Forms.Padding(0, 0, 10, 12);
            this.pnlKpi3.Size = new System.Drawing.Size(240, 84);
            this.pnlKpi3.Tag = "kpi";
            this.pnlKpi3.Name = "pnlKpi3";
            this.pnlKpi3.Click += new System.EventHandler(this.kpi_Click);
            // 
            // lblKpi3Caption
            // 
            this.lblKpi3Caption.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblKpi3Caption.AutoEllipsis = true;
            this.lblKpi3Caption.Location = new System.Drawing.Point(12, 10);
            this.lblKpi3Caption.Size = new System.Drawing.Size(216, 17);
            this.lblKpi3Caption.Text = "Expiring ≤ 30 days";
            this.lblKpi3Caption.Name = "lblKpi3Caption";
            // 
            // lblKpi3Value
            // 
            this.lblKpi3Value.Location = new System.Drawing.Point(12, 30);
            this.lblKpi3Value.Size = new System.Drawing.Size(216, 30);
            this.lblKpi3Value.Text = "—";
            this.lblKpi3Value.Name = "lblKpi3Value";
            // 
            // lblKpi3Change
            // 
            this.lblKpi3Change.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblKpi3Change.AutoEllipsis = true;
            this.lblKpi3Change.Location = new System.Drawing.Point(12, 62);
            this.lblKpi3Change.Size = new System.Drawing.Size(216, 17);
            this.lblKpi3Change.Tag = "hint";
            this.lblKpi3Change.Text = "";
            this.lblKpi3Change.Name = "lblKpi3Change";
            // 
            // pnlKpi4
            // 
            this.pnlKpi4.Controls.Add(this.lblKpi4Caption);
            this.pnlKpi4.Controls.Add(this.lblKpi4Value);
            this.pnlKpi4.Controls.Add(this.lblKpi4Change);
            this.pnlKpi4.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlKpi4.Location = new System.Drawing.Point(0, 0);
            this.pnlKpi4.Margin = new System.Windows.Forms.Padding(0, 0, 10, 12);
            this.pnlKpi4.Size = new System.Drawing.Size(240, 84);
            this.pnlKpi4.Tag = "kpi";
            this.pnlKpi4.Name = "pnlKpi4";
            // 
            // lblKpi4Caption
            // 
            this.lblKpi4Caption.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblKpi4Caption.AutoEllipsis = true;
            this.lblKpi4Caption.Location = new System.Drawing.Point(12, 10);
            this.lblKpi4Caption.Size = new System.Drawing.Size(216, 17);
            this.lblKpi4Caption.Text = "Monthly revenue";
            this.lblKpi4Caption.Name = "lblKpi4Caption";
            // 
            // lblKpi4Value
            // 
            this.lblKpi4Value.Location = new System.Drawing.Point(12, 30);
            this.lblKpi4Value.Size = new System.Drawing.Size(216, 30);
            this.lblKpi4Value.Text = "—";
            this.lblKpi4Value.Name = "lblKpi4Value";
            // 
            // lblKpi4Change
            // 
            this.lblKpi4Change.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblKpi4Change.AutoEllipsis = true;
            this.lblKpi4Change.Location = new System.Drawing.Point(12, 62);
            this.lblKpi4Change.Size = new System.Drawing.Size(216, 17);
            this.lblKpi4Change.Tag = "hint";
            this.lblKpi4Change.Text = "";
            this.lblKpi4Change.Name = "lblKpi4Change";
            // 
            // tlpBottom
            // 
            this.tlpBottom.Controls.Add(this.pnlPlans, 0, 0);
            this.tlpBottom.Controls.Add(this.pnlRevenue, 1, 0);
            this.tlpBottom.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpBottom.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpBottom.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpBottom.ColumnCount = 2;
            this.tlpBottom.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpBottom.Location = new System.Drawing.Point(20, 116);
            this.tlpBottom.RowCount = 1;
            this.tlpBottom.Size = new System.Drawing.Size(1000, 360);
            this.tlpBottom.Name = "tlpBottom";
            // 
            // pnlPlans
            // 
            this.pnlPlans.Controls.Add(this.dgvPlans);
            this.pnlPlans.Controls.Add(this.lblPlansDesc);
            this.pnlPlans.Controls.Add(this.lblPlansTitle);
            this.pnlPlans.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlPlans.Location = new System.Drawing.Point(0, 0);
            this.pnlPlans.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.pnlPlans.Padding = new System.Windows.Forms.Padding(12);
            this.pnlPlans.Size = new System.Drawing.Size(450, 360);
            this.pnlPlans.Tag = "card";
            this.pnlPlans.Name = "pnlPlans";
            // 
            // lblPlansTitle
            // 
            this.lblPlansTitle.AutoEllipsis = true;
            this.lblPlansTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblPlansTitle.Location = new System.Drawing.Point(12, 12);
            this.lblPlansTitle.Size = new System.Drawing.Size(426, 24);
            this.lblPlansTitle.Tag = "card-title";
            this.lblPlansTitle.Text = "Plans";
            this.lblPlansTitle.Name = "lblPlansTitle";
            // 
            // lblPlansDesc
            // 
            this.lblPlansDesc.AutoEllipsis = true;
            this.lblPlansDesc.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblPlansDesc.Location = new System.Drawing.Point(12, 36);
            this.lblPlansDesc.Size = new System.Drawing.Size(426, 40);
            this.lblPlansDesc.Tag = "hint";
            this.lblPlansDesc.Text = "What each plan brings in a month. Click a plan to see its stores.";
            this.lblPlansDesc.Name = "lblPlansDesc";
            // 
            // dgvPlans
            // 
            this.dgvPlans.AccessibleDescription = "No plans yet.";
            this.dgvPlans.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colPlan,
            this.colFee,
            this.colTenants,
            this.colActive,
            this.colRevenue});
            this.dgvPlans.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvPlans.Location = new System.Drawing.Point(12, 76);
            this.dgvPlans.Size = new System.Drawing.Size(426, 272);
            this.dgvPlans.Name = "dgvPlans";
            this.dgvPlans.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvPlans_CellClick);
            this.dgvPlans.KeyDown += new System.Windows.Forms.KeyEventHandler(this.dgvPlans_KeyDown);
            // 
            // colPlan
            // 
            this.colPlan.DataPropertyName = "Plan";
            this.colPlan.FillWeight = 100F;
            this.colPlan.HeaderText = "Plan";
            this.colPlan.MinimumWidth = 70;
            this.colPlan.Name = "colPlan";
            this.colPlan.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colFee
            // 
            this.colFee.DataPropertyName = "Fee";
            this.colFee.FillWeight = 110F;
            this.colFee.HeaderText = "Fee";
            this.colFee.MinimumWidth = 70;
            this.colFee.Name = "colFee";
            this.colFee.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colTenants
            // 
            this.colTenants.DataPropertyName = "Tenants";
            this.colTenants.FillWeight = 70F;
            this.colTenants.HeaderText = "Tenants";
            this.colTenants.MinimumWidth = 72;
            this.colTenants.Name = "colTenants";
            this.colTenants.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colActive
            // 
            this.colActive.DataPropertyName = "Active";
            this.colActive.FillWeight = 60F;
            this.colActive.HeaderText = "Active";
            this.colActive.MinimumWidth = 56;
            this.colActive.Name = "colActive";
            this.colActive.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colRevenue
            // 
            this.colRevenue.DataPropertyName = "Revenue";
            this.colRevenue.FillWeight = 100F;
            this.colRevenue.HeaderText = "Revenue";
            this.colRevenue.MinimumWidth = 80;
            this.colRevenue.Name = "colRevenue";
            this.colRevenue.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // pnlRevenue
            // 
            this.pnlRevenue.Controls.Add(this.plotRevenue);
            this.pnlRevenue.Controls.Add(this.lblRevenueDesc);
            this.pnlRevenue.Controls.Add(this.lblRevenueTitle);
            this.pnlRevenue.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlRevenue.Location = new System.Drawing.Point(0, 0);
            this.pnlRevenue.Margin = new System.Windows.Forms.Padding(0);
            this.pnlRevenue.Padding = new System.Windows.Forms.Padding(12);
            this.pnlRevenue.Size = new System.Drawing.Size(450, 360);
            this.pnlRevenue.Tag = "card";
            this.pnlRevenue.Name = "pnlRevenue";
            // 
            // lblRevenueTitle
            // 
            this.lblRevenueTitle.AutoEllipsis = true;
            this.lblRevenueTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblRevenueTitle.Location = new System.Drawing.Point(12, 12);
            this.lblRevenueTitle.Size = new System.Drawing.Size(426, 24);
            this.lblRevenueTitle.Tag = "card-title";
            this.lblRevenueTitle.Text = "Subscription revenue by month";
            this.lblRevenueTitle.Name = "lblRevenueTitle";
            // 
            // lblRevenueDesc
            // 
            this.lblRevenueDesc.AutoEllipsis = true;
            this.lblRevenueDesc.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblRevenueDesc.Location = new System.Drawing.Point(12, 36);
            this.lblRevenueDesc.Size = new System.Drawing.Size(426, 40);
            this.lblRevenueDesc.Tag = "hint";
            this.lblRevenueDesc.Text = "The monthly fees of the stores active in each month, for the last 12 months.";
            this.lblRevenueDesc.Name = "lblRevenueDesc";
            // 
            // plotRevenue
            // 
            this.plotRevenue.Dock = System.Windows.Forms.DockStyle.Fill;
            this.plotRevenue.Location = new System.Drawing.Point(12, 76);
            this.plotRevenue.Size = new System.Drawing.Size(500, 272);
            this.plotRevenue.Name = "plotRevenue";
            this.plotRevenue.MouseMove += new System.Windows.Forms.MouseEventHandler(this.plotRevenue_MouseMove);
            this.plotRevenue.MouseLeave += new System.EventHandler(this.plotRevenue_MouseLeave);
            // 
            // lblLoading
            // 
            this.lblLoading.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblLoading.Location = new System.Drawing.Point(20, 0);
            this.lblLoading.Size = new System.Drawing.Size(1000, 24);
            this.lblLoading.Tag = "hint";
            this.lblLoading.Text = "";
            this.lblLoading.Visible = false;
            this.lblLoading.Name = "lblLoading";
            // 
            // PlatformOverviewView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.pnlTop.Visible = false;
            this.Name = "PlatformOverviewView";
            this.Size = new System.Drawing.Size(1040, 500);
            this.Controls.Add(this.tlpBottom);
            this.Controls.Add(this.tlpKpis);
            this.Controls.Add(this.lblLoading);
            this.pnlKpi1.ResumeLayout(false);
            this.pnlKpi2.ResumeLayout(false);
            this.pnlKpi3.ResumeLayout(false);
            this.pnlKpi4.ResumeLayout(false);
            this.tlpKpis.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvPlans)).EndInit();
            this.pnlPlans.ResumeLayout(false);
            this.pnlRevenue.ResumeLayout(false);
            this.tlpBottom.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpKpis;
        private System.Windows.Forms.Panel pnlKpi1;
        private System.Windows.Forms.Label lblKpi1Caption;
        private System.Windows.Forms.Label lblKpi1Value;
        private System.Windows.Forms.Label lblKpi1Change;
        private System.Windows.Forms.Panel pnlKpi2;
        private System.Windows.Forms.Label lblKpi2Caption;
        private System.Windows.Forms.Label lblKpi2Value;
        private System.Windows.Forms.Label lblKpi2Change;
        private System.Windows.Forms.Panel pnlKpi3;
        private System.Windows.Forms.Label lblKpi3Caption;
        private System.Windows.Forms.Label lblKpi3Value;
        private System.Windows.Forms.Label lblKpi3Change;
        private System.Windows.Forms.Panel pnlKpi4;
        private System.Windows.Forms.Label lblKpi4Caption;
        private System.Windows.Forms.Label lblKpi4Value;
        private System.Windows.Forms.Label lblKpi4Change;
        private System.Windows.Forms.TableLayoutPanel tlpBottom;
        private System.Windows.Forms.Panel pnlPlans;
        private System.Windows.Forms.Label lblPlansTitle;
        private System.Windows.Forms.Label lblPlansDesc;
        private System.Windows.Forms.DataGridView dgvPlans;
        private System.Windows.Forms.DataGridViewTextBoxColumn colPlan;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFee;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTenants;
        private System.Windows.Forms.DataGridViewTextBoxColumn colActive;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRevenue;
        private System.Windows.Forms.Panel pnlRevenue;
        private System.Windows.Forms.Label lblRevenueTitle;
        private System.Windows.Forms.Label lblRevenueDesc;
        private ScottPlot.WinForms.FormsPlot plotRevenue;
        private System.Windows.Forms.Label lblLoading;
    }
}
