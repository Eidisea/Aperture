namespace Aperture_CRM.Views.Shared.Debug
{
    partial class GalleryPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.btnRecordSale = new System.Windows.Forms.Button();
            this.btnLogInteraction = new System.Windows.Forms.Button();
            this.btnEdit = new System.Windows.Forms.Button();
            this.lblSecDetails = new System.Windows.Forms.Label();
            this.lblPCustomer = new System.Windows.Forms.Label();
            this.cboPCustomer = new Aperture_CRM.Views.Shared.Components.SearchPicker();
            this.lblPriority = new System.Windows.Forms.Label();
            this.flpPriority = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.lblDetails = new System.Windows.Forms.Label();
            this.txtDetails = new System.Windows.Forms.TextBox();
            this.errDetails = new System.Windows.Forms.Label();
            this.lblSecHistory = new System.Windows.Forms.Label();
            this.flpHistory = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.pnlHistory = new System.Windows.Forms.Panel();
            this.SuspendLayout();
            // 
            // btnRecordSale
            // 
            this.btnRecordSale.Size = new System.Drawing.Size(112, 34);
            this.btnRecordSale.Tag = "primary";
            this.btnRecordSale.Text = "Record sale";
            this.btnRecordSale.Name = "btnRecordSale";
            // 
            // btnLogInteraction
            // 
            this.btnLogInteraction.Size = new System.Drawing.Size(128, 34);
            this.btnLogInteraction.Tag = "secondary";
            this.btnLogInteraction.Text = "Log interaction";
            this.btnLogInteraction.Name = "btnLogInteraction";
            // 
            // btnEdit
            // 
            this.btnEdit.Size = new System.Drawing.Size(60, 34);
            this.btnEdit.Tag = "ghost";
            this.btnEdit.Text = "Edit";
            this.btnEdit.Name = "btnEdit";
            // 
            // lblSecDetails
            // 
            this.lblSecDetails.AutoSize = true;
            this.lblSecDetails.Location = new System.Drawing.Point(18, 14);
            this.lblSecDetails.Size = new System.Drawing.Size(49, 17);
            this.lblSecDetails.Tag = "section-label";
            this.lblSecDetails.Text = "Details";
            this.lblSecDetails.Name = "lblSecDetails";
            // 
            // lblPCustomer
            // 
            this.lblPCustomer.AutoSize = true;
            this.lblPCustomer.Location = new System.Drawing.Point(18, 38);
            this.lblPCustomer.Size = new System.Drawing.Size(56, 17);
            this.lblPCustomer.Tag = "field";
            this.lblPCustomer.Text = "Customer";
            this.lblPCustomer.Name = "lblPCustomer";
            // 
            // cboPCustomer
            // 
            this.cboPCustomer.AccessibleDescription = "Search name or mobile";
            this.cboPCustomer.Location = new System.Drawing.Point(18, 58);
            this.cboPCustomer.Size = new System.Drawing.Size(404, 25);
            this.cboPCustomer.Tag = "picker";
            this.cboPCustomer.Name = "cboPCustomer";
            // 
            // lblPriority
            // 
            this.lblPriority.AutoSize = true;
            this.lblPriority.Location = new System.Drawing.Point(18, 98);
            this.lblPriority.Size = new System.Drawing.Size(56, 17);
            this.lblPriority.Tag = "field";
            this.lblPriority.Text = "Priority";
            this.lblPriority.Name = "lblPriority";
            // 
            // flpPriority
            // 
            this.flpPriority.Location = new System.Drawing.Point(18, 118);
            this.flpPriority.Size = new System.Drawing.Size(404, 36);
            this.flpPriority.Tag = "chips";
            this.flpPriority.Name = "flpPriority";
            // 
            // lblDetails
            // 
            this.lblDetails.AutoSize = true;
            this.lblDetails.Location = new System.Drawing.Point(18, 160);
            this.lblDetails.Size = new System.Drawing.Size(49, 17);
            this.lblDetails.Tag = "field";
            this.lblDetails.Text = "Details";
            this.lblDetails.Name = "lblDetails";
            // 
            // txtDetails
            // 
            this.txtDetails.AccessibleDescription = "What went wrong";
            this.txtDetails.Location = new System.Drawing.Point(22, 184);
            this.txtDetails.Multiline = true;
            this.txtDetails.Size = new System.Drawing.Size(396, 46);
            this.txtDetails.Name = "txtDetails";
            // 
            // errDetails
            // 
            this.errDetails.AutoSize = true;
            this.errDetails.Location = new System.Drawing.Point(18, 238);
            this.errDetails.Size = new System.Drawing.Size(20, 17);
            this.errDetails.Tag = "field-error";
            this.errDetails.Text = "";
            this.errDetails.Name = "errDetails";
            // 
            // lblSecHistory
            // 
            this.lblSecHistory.AutoSize = true;
            this.lblSecHistory.Location = new System.Drawing.Point(18, 266);
            this.lblSecHistory.Size = new System.Drawing.Size(49, 17);
            this.lblSecHistory.Tag = "section-label";
            this.lblSecHistory.Text = "History";
            this.lblSecHistory.Name = "lblSecHistory";
            // 
            // flpHistory
            // 
            this.flpHistory.Location = new System.Drawing.Point(18, 288);
            this.flpHistory.Size = new System.Drawing.Size(404, 36);
            this.flpHistory.Tag = "chips";
            this.flpHistory.Name = "flpHistory";
            // 
            // pnlHistory
            // 
            this.pnlHistory.Location = new System.Drawing.Point(18, 328);
            this.pnlHistory.Size = new System.Drawing.Size(404, 163);
            this.pnlHistory.Tag = "timeline";
            this.pnlHistory.Name = "pnlHistory";
            // 
            // GalleryPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "GalleryPanel";
            this.flpActions.Controls.Add(this.btnRecordSale);
            this.flpActions.Controls.Add(this.btnLogInteraction);
            this.flpActions.Controls.Add(this.btnEdit);
            this.pnlBody.Controls.Add(this.lblSecDetails);
            this.pnlBody.Controls.Add(this.lblPCustomer);
            this.pnlBody.Controls.Add(this.cboPCustomer);
            this.pnlBody.Controls.Add(this.lblPriority);
            this.pnlBody.Controls.Add(this.flpPriority);
            this.pnlBody.Controls.Add(this.lblDetails);
            this.pnlBody.Controls.Add(this.txtDetails);
            this.pnlBody.Controls.Add(this.errDetails);
            this.pnlBody.Controls.Add(this.lblSecHistory);
            this.pnlBody.Controls.Add(this.flpHistory);
            this.pnlBody.Controls.Add(this.pnlHistory);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnRecordSale;
        private System.Windows.Forms.Button btnLogInteraction;
        private System.Windows.Forms.Button btnEdit;
        private System.Windows.Forms.Label lblSecDetails;
        private System.Windows.Forms.Label lblPCustomer;
        private Aperture_CRM.Views.Shared.Components.SearchPicker cboPCustomer;
        private System.Windows.Forms.Label lblPriority;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpPriority;
        private System.Windows.Forms.Label lblDetails;
        private System.Windows.Forms.TextBox txtDetails;
        private System.Windows.Forms.Label errDetails;
        private System.Windows.Forms.Label lblSecHistory;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpHistory;
        private System.Windows.Forms.Panel pnlHistory;
    }
}
