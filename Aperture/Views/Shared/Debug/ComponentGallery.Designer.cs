namespace Aperture_CRM.Views.Shared.Debug
{
    partial class ComponentGallery
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.pnlStage = new System.Windows.Forms.Panel();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.btnOpenPanel = new System.Windows.Forms.Button();
            this.pnlBigNums = new System.Windows.Forms.Panel();
            this.pnlKpiCustomers = new System.Windows.Forms.Panel();
            this.lblKpiCustomersCaption = new System.Windows.Forms.Label();
            this.lblKpiCustomersValue = new System.Windows.Forms.Label();
            this.pnlKpiComplaints = new System.Windows.Forms.Panel();
            this.lblKpiComplaintsCaption = new System.Windows.Forms.Label();
            this.lblKpiComplaintsValue = new System.Windows.Forms.Label();
            this.pnlKpiSales = new System.Windows.Forms.Panel();
            this.lblKpiSalesCaption = new System.Windows.Forms.Label();
            this.lblKpiSalesValue = new System.Windows.Forms.Label();
            this.pnlGrid = new System.Windows.Forms.Panel();
            this.dgvSample = new System.Windows.Forms.DataGridView();
            this.pnlTimelineCard = new System.Windows.Forms.Panel();
            this.lblSecHistory = new System.Windows.Forms.Label();
            this.pnlTimeline = new System.Windows.Forms.Panel();
            this.pnlFields = new System.Windows.Forms.Panel();
            this.lblSecFields = new System.Windows.Forms.Label();
            this.lblCustomer = new System.Windows.Forms.Label();
            this.cboCustomer = new Aperture_CRM.Views.Shared.Components.SearchPicker();
            this.lblPayment = new System.Windows.Forms.Label();
            this.flpPayment = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.lblMobile = new System.Windows.Forms.Label();
            this.txtMobile = new System.Windows.Forms.TextBox();
            this.errMobile = new System.Windows.Forms.Label();
            this.lblSecPills = new System.Windows.Forms.Label();
            this.flpPills = new System.Windows.Forms.FlowLayoutPanel();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSample)).BeginInit();
            this.pnlStage.SuspendLayout();
            this.pnlKpiCustomers.SuspendLayout();
            this.pnlKpiComplaints.SuspendLayout();
            this.pnlKpiSales.SuspendLayout();
            this.pnlGrid.SuspendLayout();
            this.pnlTimelineCard.SuspendLayout();
            this.pnlFields.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlStage
            // 
            this.pnlStage.Controls.Add(this.lblTitle);
            this.pnlStage.Controls.Add(this.lblSubtitle);
            this.pnlStage.Controls.Add(this.btnOpenPanel);
            this.pnlStage.Controls.Add(this.pnlBigNums);
            this.pnlStage.Controls.Add(this.pnlKpiCustomers);
            this.pnlStage.Controls.Add(this.pnlKpiComplaints);
            this.pnlStage.Controls.Add(this.pnlKpiSales);
            this.pnlStage.Controls.Add(this.pnlGrid);
            this.pnlStage.Controls.Add(this.pnlTimelineCard);
            this.pnlStage.Controls.Add(this.pnlFields);
            this.pnlStage.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlStage.Location = new System.Drawing.Point(0, 0);
            this.pnlStage.Size = new System.Drawing.Size(1040, 680);
            this.pnlStage.Name = "pnlStage";
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Location = new System.Drawing.Point(20, 12);
            this.lblTitle.Size = new System.Drawing.Size(119, 17);
            this.lblTitle.Tag = "title";
            this.lblTitle.Text = "Component gallery";
            this.lblTitle.Name = "lblTitle";
            // 
            // lblSubtitle
            // 
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Location = new System.Drawing.Point(20, 40);
            this.lblSubtitle.Size = new System.Drawing.Size(406, 17);
            this.lblSubtitle.Tag = "subtitle";
            this.lblSubtitle.Text = "Debug builds only · one of each shared component (Phase 2)";
            this.lblSubtitle.Name = "lblSubtitle";
            // 
            // btnOpenPanel
            // 
            this.btnOpenPanel.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.btnOpenPanel.Location = new System.Drawing.Point(870, 14);
            this.btnOpenPanel.Size = new System.Drawing.Size(150, 34);
            this.btnOpenPanel.Tag = "primary";
            this.btnOpenPanel.Text = "Open side panel";
            this.btnOpenPanel.Name = "btnOpenPanel";
            this.btnOpenPanel.Click += new System.EventHandler(this.btnOpenPanel_Click);
            // 
            // pnlBigNums
            // 
            this.pnlBigNums.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlBigNums.Location = new System.Drawing.Point(20, 72);
            this.pnlBigNums.Size = new System.Drawing.Size(1000, 80);
            this.pnlBigNums.Tag = "bignums";
            this.pnlBigNums.Name = "pnlBigNums";
            // 
            // pnlKpiCustomers
            // 
            this.pnlKpiCustomers.Controls.Add(this.lblKpiCustomersCaption);
            this.pnlKpiCustomers.Controls.Add(this.lblKpiCustomersValue);
            this.pnlKpiCustomers.Location = new System.Drawing.Point(20, 164);
            this.pnlKpiCustomers.Size = new System.Drawing.Size(190, 64);
            this.pnlKpiCustomers.Tag = "kpi";
            this.pnlKpiCustomers.Name = "pnlKpiCustomers";
            // 
            // lblKpiCustomersCaption
            // 
            this.lblKpiCustomersCaption.AutoSize = true;
            this.lblKpiCustomersCaption.Location = new System.Drawing.Point(14, 10);
            this.lblKpiCustomersCaption.Size = new System.Drawing.Size(63, 17);
            this.lblKpiCustomersCaption.Text = "Customers";
            this.lblKpiCustomersCaption.Name = "lblKpiCustomersCaption";
            // 
            // lblKpiCustomersValue
            // 
            this.lblKpiCustomersValue.AutoSize = true;
            this.lblKpiCustomersValue.Location = new System.Drawing.Point(14, 28);
            this.lblKpiCustomersValue.Size = new System.Drawing.Size(20, 17);
            this.lblKpiCustomersValue.Text = "45";
            this.lblKpiCustomersValue.Name = "lblKpiCustomersValue";
            // 
            // pnlKpiComplaints
            // 
            this.pnlKpiComplaints.Controls.Add(this.lblKpiComplaintsCaption);
            this.pnlKpiComplaints.Controls.Add(this.lblKpiComplaintsValue);
            this.pnlKpiComplaints.Location = new System.Drawing.Point(222, 164);
            this.pnlKpiComplaints.Size = new System.Drawing.Size(190, 64);
            this.pnlKpiComplaints.Tag = "kpi";
            this.pnlKpiComplaints.Name = "pnlKpiComplaints";
            // 
            // lblKpiComplaintsCaption
            // 
            this.lblKpiComplaintsCaption.AutoSize = true;
            this.lblKpiComplaintsCaption.Location = new System.Drawing.Point(14, 10);
            this.lblKpiComplaintsCaption.Size = new System.Drawing.Size(105, 17);
            this.lblKpiComplaintsCaption.Text = "Open complaints";
            this.lblKpiComplaintsCaption.Name = "lblKpiComplaintsCaption";
            // 
            // lblKpiComplaintsValue
            // 
            this.lblKpiComplaintsValue.AutoSize = true;
            this.lblKpiComplaintsValue.Location = new System.Drawing.Point(14, 28);
            this.lblKpiComplaintsValue.Size = new System.Drawing.Size(20, 17);
            this.lblKpiComplaintsValue.Text = "6";
            this.lblKpiComplaintsValue.Name = "lblKpiComplaintsValue";
            // 
            // pnlKpiSales
            // 
            this.pnlKpiSales.Controls.Add(this.lblKpiSalesCaption);
            this.pnlKpiSales.Controls.Add(this.lblKpiSalesValue);
            this.pnlKpiSales.Location = new System.Drawing.Point(424, 164);
            this.pnlKpiSales.Size = new System.Drawing.Size(196, 64);
            this.pnlKpiSales.Tag = "kpi";
            this.pnlKpiSales.Name = "pnlKpiSales";
            // 
            // lblKpiSalesCaption
            // 
            this.lblKpiSalesCaption.AutoSize = true;
            this.lblKpiSalesCaption.Location = new System.Drawing.Point(14, 10);
            this.lblKpiSalesCaption.Size = new System.Drawing.Size(112, 17);
            this.lblKpiSalesCaption.Text = "Sales this month";
            this.lblKpiSalesCaption.Name = "lblKpiSalesCaption";
            // 
            // lblKpiSalesValue
            // 
            this.lblKpiSalesValue.AutoSize = true;
            this.lblKpiSalesValue.Location = new System.Drawing.Point(14, 28);
            this.lblKpiSalesValue.Size = new System.Drawing.Size(77, 17);
            this.lblKpiSalesValue.Text = "₱486,120.00";
            this.lblKpiSalesValue.Name = "lblKpiSalesValue";
            // 
            // pnlGrid
            // 
            this.pnlGrid.Controls.Add(this.dgvSample);
            this.pnlGrid.Location = new System.Drawing.Point(20, 240);
            this.pnlGrid.Size = new System.Drawing.Size(600, 250);
            this.pnlGrid.Tag = "card";
            this.pnlGrid.Name = "pnlGrid";
            // 
            // dgvSample
            // 
            this.dgvSample.AccessibleDescription = "No one matches. Check the spelling or add them as a contact.";
            this.dgvSample.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvSample.Location = new System.Drawing.Point(12, 12);
            this.dgvSample.Size = new System.Drawing.Size(600, 300);
            this.dgvSample.Name = "dgvSample";
            // 
            // pnlTimelineCard
            // 
            this.pnlTimelineCard.Controls.Add(this.lblSecHistory);
            this.pnlTimelineCard.Controls.Add(this.pnlTimeline);
            this.pnlTimelineCard.Location = new System.Drawing.Point(20, 502);
            this.pnlTimelineCard.Size = new System.Drawing.Size(600, 158);
            this.pnlTimelineCard.Tag = "card";
            this.pnlTimelineCard.Name = "pnlTimelineCard";
            // 
            // lblSecHistory
            // 
            this.lblSecHistory.AutoSize = true;
            this.lblSecHistory.Location = new System.Drawing.Point(16, 12);
            this.lblSecHistory.Size = new System.Drawing.Size(49, 17);
            this.lblSecHistory.Tag = "section-label";
            this.lblSecHistory.Text = "History";
            this.lblSecHistory.Name = "lblSecHistory";
            // 
            // pnlTimeline
            // 
            this.pnlTimeline.Location = new System.Drawing.Point(16, 34);
            this.pnlTimeline.Size = new System.Drawing.Size(568, 109);
            this.pnlTimeline.Tag = "timeline";
            this.pnlTimeline.Name = "pnlTimeline";
            // 
            // pnlFields
            // 
            this.pnlFields.Controls.Add(this.lblSecFields);
            this.pnlFields.Controls.Add(this.lblCustomer);
            this.pnlFields.Controls.Add(this.cboCustomer);
            this.pnlFields.Controls.Add(this.lblPayment);
            this.pnlFields.Controls.Add(this.flpPayment);
            this.pnlFields.Controls.Add(this.lblMobile);
            this.pnlFields.Controls.Add(this.txtMobile);
            this.pnlFields.Controls.Add(this.errMobile);
            this.pnlFields.Controls.Add(this.lblSecPills);
            this.pnlFields.Controls.Add(this.flpPills);
            this.pnlFields.Location = new System.Drawing.Point(640, 164);
            this.pnlFields.Size = new System.Drawing.Size(380, 496);
            this.pnlFields.Tag = "card";
            this.pnlFields.Name = "pnlFields";
            // 
            // lblSecFields
            // 
            this.lblSecFields.AutoSize = true;
            this.lblSecFields.Location = new System.Drawing.Point(16, 14);
            this.lblSecFields.Size = new System.Drawing.Size(49, 17);
            this.lblSecFields.Tag = "section-label";
            this.lblSecFields.Text = "Details";
            this.lblSecFields.Name = "lblSecFields";
            // 
            // lblCustomer
            // 
            this.lblCustomer.AutoSize = true;
            this.lblCustomer.Location = new System.Drawing.Point(16, 38);
            this.lblCustomer.Size = new System.Drawing.Size(56, 17);
            this.lblCustomer.Tag = "field";
            this.lblCustomer.Text = "Customer";
            this.lblCustomer.Name = "lblCustomer";
            // 
            // cboCustomer
            // 
            this.cboCustomer.AccessibleDescription = "Search name or mobile";
            this.cboCustomer.Location = new System.Drawing.Point(16, 58);
            this.cboCustomer.Size = new System.Drawing.Size(348, 25);
            this.cboCustomer.Tag = "picker";
            this.cboCustomer.Name = "cboCustomer";
            // 
            // lblPayment
            // 
            this.lblPayment.AutoSize = true;
            this.lblPayment.Location = new System.Drawing.Point(16, 98);
            this.lblPayment.Size = new System.Drawing.Size(49, 17);
            this.lblPayment.Tag = "field";
            this.lblPayment.Text = "Payment";
            this.lblPayment.Name = "lblPayment";
            // 
            // flpPayment
            // 
            this.flpPayment.Location = new System.Drawing.Point(16, 118);
            this.flpPayment.Size = new System.Drawing.Size(348, 36);
            this.flpPayment.Tag = "chips";
            this.flpPayment.Name = "flpPayment";
            // 
            // lblMobile
            // 
            this.lblMobile.AutoSize = true;
            this.lblMobile.Location = new System.Drawing.Point(16, 162);
            this.lblMobile.Size = new System.Drawing.Size(91, 17);
            this.lblMobile.Tag = "field";
            this.lblMobile.Text = "Mobile number";
            this.lblMobile.Name = "lblMobile";
            // 
            // txtMobile
            // 
            this.txtMobile.AccessibleDescription = "0917 555 0142";
            this.txtMobile.Location = new System.Drawing.Point(24, 186);
            this.txtMobile.Size = new System.Drawing.Size(332, 25);
            this.txtMobile.Name = "txtMobile";
            // 
            // errMobile
            // 
            this.errMobile.AutoSize = true;
            this.errMobile.Location = new System.Drawing.Point(16, 212);
            this.errMobile.Size = new System.Drawing.Size(20, 17);
            this.errMobile.Tag = "field-error";
            this.errMobile.Text = "";
            this.errMobile.Name = "errMobile";
            // 
            // lblSecPills
            // 
            this.lblSecPills.AutoSize = true;
            this.lblSecPills.Location = new System.Drawing.Point(16, 242);
            this.lblSecPills.Size = new System.Drawing.Size(203, 17);
            this.lblSecPills.Tag = "section-label";
            this.lblSecPills.Text = "Status pills · plan section 6";
            this.lblSecPills.Name = "lblSecPills";
            // 
            // flpPills
            // 
            this.flpPills.Location = new System.Drawing.Point(16, 264);
            this.flpPills.Size = new System.Drawing.Size(348, 220);
            this.flpPills.Name = "flpPills";
            // 
            // ComponentGallery
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(1040, 680);
            this.Name = "ComponentGallery";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Aperture CRM · Component gallery";
            this.Controls.Add(this.pnlStage);
            ((System.ComponentModel.ISupportInitialize)(this.dgvSample)).EndInit();
            this.pnlStage.ResumeLayout(false);
            this.pnlStage.PerformLayout();
            this.pnlKpiCustomers.ResumeLayout(false);
            this.pnlKpiCustomers.PerformLayout();
            this.pnlKpiComplaints.ResumeLayout(false);
            this.pnlKpiComplaints.PerformLayout();
            this.pnlKpiSales.ResumeLayout(false);
            this.pnlKpiSales.PerformLayout();
            this.pnlGrid.ResumeLayout(false);
            this.pnlGrid.PerformLayout();
            this.pnlTimelineCard.ResumeLayout(false);
            this.pnlTimelineCard.PerformLayout();
            this.pnlFields.ResumeLayout(false);
            this.pnlFields.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Panel pnlStage;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Button btnOpenPanel;
        private System.Windows.Forms.Panel pnlBigNums;
        private System.Windows.Forms.Panel pnlKpiCustomers;
        private System.Windows.Forms.Label lblKpiCustomersCaption;
        private System.Windows.Forms.Label lblKpiCustomersValue;
        private System.Windows.Forms.Panel pnlKpiComplaints;
        private System.Windows.Forms.Label lblKpiComplaintsCaption;
        private System.Windows.Forms.Label lblKpiComplaintsValue;
        private System.Windows.Forms.Panel pnlKpiSales;
        private System.Windows.Forms.Label lblKpiSalesCaption;
        private System.Windows.Forms.Label lblKpiSalesValue;
        private System.Windows.Forms.Panel pnlGrid;
        private System.Windows.Forms.DataGridView dgvSample;
        private System.Windows.Forms.Panel pnlTimelineCard;
        private System.Windows.Forms.Label lblSecHistory;
        private System.Windows.Forms.Panel pnlTimeline;
        private System.Windows.Forms.Panel pnlFields;
        private System.Windows.Forms.Label lblSecFields;
        private System.Windows.Forms.Label lblCustomer;
        private Aperture_CRM.Views.Shared.Components.SearchPicker cboCustomer;
        private System.Windows.Forms.Label lblPayment;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpPayment;
        private System.Windows.Forms.Label lblMobile;
        private System.Windows.Forms.TextBox txtMobile;
        private System.Windows.Forms.Label errMobile;
        private System.Windows.Forms.Label lblSecPills;
        private System.Windows.Forms.FlowLayoutPanel flpPills;
    }
}
