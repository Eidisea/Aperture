namespace Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers
{
    partial class CustomerPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.btnRecordSale = new System.Windows.Forms.Button();
            this.btnLogInteraction = new System.Windows.Forms.Button();
            this.btnEdit = new System.Windows.Forms.Button();
            this.btnLogAction = new System.Windows.Forms.Button();
            this.pnlSummary = new System.Windows.Forms.Panel();
            this.lblWhy = new System.Windows.Forms.Label();
            this.pnlMissing = new System.Windows.Forms.Panel();
            this.lblMissing = new System.Windows.Forms.Label();
            this.btnCompleteDetails = new System.Windows.Forms.Button();
            this.lblSecDetails = new System.Windows.Forms.Label();
            this.pnlDetails = new System.Windows.Forms.Panel();
            this.lblSecMore = new System.Windows.Forms.Label();
            this.pnlMore = new System.Windows.Forms.Panel();
            this.lblSecHistory = new System.Windows.Forms.Label();
            this.flpHistoryChips = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.chipAll = new System.Windows.Forms.RadioButton();
            this.chipSales = new System.Windows.Forms.RadioButton();
            this.chipInquiries = new System.Windows.Forms.RadioButton();
            this.chipComplaints = new System.Windows.Forms.RadioButton();
            this.chipWaitlist = new System.Windows.Forms.RadioButton();
            this.chipFeedback = new System.Windows.Forms.RadioButton();
            this.chipRetention = new System.Windows.Forms.RadioButton();
            this.pnlHistory = new System.Windows.Forms.Panel();
            this.pnlMissing.SuspendLayout();
            this.flpHistoryChips.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnRecordSale
            // 
            this.btnRecordSale.Size = new System.Drawing.Size(112, 32);
            this.btnRecordSale.Tag = "primary";
            this.btnRecordSale.Text = "Record sale";
            this.btnRecordSale.Name = "btnRecordSale";
            this.btnRecordSale.Click += new System.EventHandler(this.btnRecordSale_Click);
            // 
            // btnLogInteraction
            // 
            this.btnLogInteraction.Size = new System.Drawing.Size(128, 32);
            this.btnLogInteraction.Tag = "secondary";
            this.btnLogInteraction.Text = "Log interaction";
            this.btnLogInteraction.Name = "btnLogInteraction";
            this.btnLogInteraction.Click += new System.EventHandler(this.btnLogInteraction_Click);
            // 
            // btnEdit
            // 
            this.btnEdit.Size = new System.Drawing.Size(60, 32);
            this.btnEdit.Tag = "ghost";
            this.btnEdit.Text = "Edit";
            this.btnEdit.Name = "btnEdit";
            this.btnEdit.Click += new System.EventHandler(this.btnEdit_Click);
            // 
            // btnLogAction
            // 
            this.btnLogAction.Size = new System.Drawing.Size(104, 32);
            this.btnLogAction.Tag = "secondary";
            this.btnLogAction.Text = "Log action";
            this.btnLogAction.Name = "btnLogAction";
            this.btnLogAction.Click += new System.EventHandler(this.btnLogAction_Click);
            // 
            // pnlSummary
            // 
            this.pnlSummary.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlSummary.Location = new System.Drawing.Point(18, 16);
            this.pnlSummary.Size = new System.Drawing.Size(404, 54);
            this.pnlSummary.Tag = "summary";
            this.pnlSummary.Name = "pnlSummary";
            // 
            // lblWhy
            // 
            this.lblWhy.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblWhy.Location = new System.Drawing.Point(18, 78);
            this.lblWhy.Size = new System.Drawing.Size(404, 34);
            this.lblWhy.Tag = "hint";
            this.lblWhy.Text = "";
            this.lblWhy.Name = "lblWhy";
            // 
            // pnlMissing
            // 
            this.pnlMissing.Controls.Add(this.lblMissing);
            this.pnlMissing.Controls.Add(this.btnCompleteDetails);
            this.pnlMissing.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlMissing.Location = new System.Drawing.Point(18, 82);
            this.pnlMissing.Size = new System.Drawing.Size(404, 44);
            this.pnlMissing.Tag = "callout";
            this.pnlMissing.Visible = false;
            this.pnlMissing.Name = "pnlMissing";
            // 
            // lblMissing
            // 
            this.lblMissing.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblMissing.Location = new System.Drawing.Point(10, 4);
            this.lblMissing.Size = new System.Drawing.Size(250, 36);
            this.lblMissing.Text = "";
            this.lblMissing.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblMissing.Name = "lblMissing";
            // 
            // btnCompleteDetails
            // 
            this.btnCompleteDetails.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.btnCompleteDetails.Location = new System.Drawing.Point(268, 6);
            this.btnCompleteDetails.Size = new System.Drawing.Size(128, 32);
            this.btnCompleteDetails.Tag = "secondary";
            this.btnCompleteDetails.Text = "Complete details";
            this.btnCompleteDetails.Name = "btnCompleteDetails";
            this.btnCompleteDetails.Click += new System.EventHandler(this.btnCompleteDetails_Click);
            // 
            // lblSecDetails
            // 
            this.lblSecDetails.AutoSize = true;
            this.lblSecDetails.Location = new System.Drawing.Point(18, 86);
            this.lblSecDetails.Size = new System.Drawing.Size(49, 17);
            this.lblSecDetails.Tag = "section-label";
            this.lblSecDetails.Text = "Details";
            this.lblSecDetails.Name = "lblSecDetails";
            // 
            // pnlDetails
            // 
            this.pnlDetails.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlDetails.Location = new System.Drawing.Point(18, 106);
            this.pnlDetails.Size = new System.Drawing.Size(404, 48);
            this.pnlDetails.Tag = "kv";
            this.pnlDetails.Name = "pnlDetails";
            // 
            // lblSecMore
            // 
            this.lblSecMore.AutoSize = true;
            this.lblSecMore.Location = new System.Drawing.Point(18, 166);
            this.lblSecMore.Size = new System.Drawing.Size(126, 17);
            this.lblSecMore.Tag = "section-label";
            this.lblSecMore.Text = "Additional details";
            this.lblSecMore.Name = "lblSecMore";
            // 
            // pnlMore
            // 
            this.pnlMore.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlMore.Location = new System.Drawing.Point(18, 186);
            this.pnlMore.Size = new System.Drawing.Size(404, 48);
            this.pnlMore.Tag = "kv";
            this.pnlMore.Name = "pnlMore";
            // 
            // lblSecHistory
            // 
            this.lblSecHistory.AutoSize = true;
            this.lblSecHistory.Location = new System.Drawing.Point(18, 246);
            this.lblSecHistory.Size = new System.Drawing.Size(49, 17);
            this.lblSecHistory.Tag = "section-label";
            this.lblSecHistory.Text = "History";
            this.lblSecHistory.Name = "lblSecHistory";
            // 
            // flpHistoryChips
            // 
            this.flpHistoryChips.Controls.Add(this.chipAll);
            this.flpHistoryChips.Controls.Add(this.chipSales);
            this.flpHistoryChips.Controls.Add(this.chipInquiries);
            this.flpHistoryChips.Controls.Add(this.chipComplaints);
            this.flpHistoryChips.Controls.Add(this.chipWaitlist);
            this.flpHistoryChips.Controls.Add(this.chipFeedback);
            this.flpHistoryChips.Controls.Add(this.chipRetention);
            this.flpHistoryChips.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.flpHistoryChips.Location = new System.Drawing.Point(18, 268);
            this.flpHistoryChips.Size = new System.Drawing.Size(404, 36);
            this.flpHistoryChips.Tag = "chips";
            this.flpHistoryChips.Name = "flpHistoryChips";
            // 
            // chipAll
            // 
            this.chipAll.AutoSize = true;
            this.chipAll.Checked = true;
            this.chipAll.Text = "All";
            this.chipAll.Name = "chipAll";
            this.chipAll.CheckedChanged += new System.EventHandler(this.chipHistory_CheckedChanged);
            // 
            // chipSales
            // 
            this.chipSales.AutoSize = true;
            this.chipSales.Text = "Sales";
            this.chipSales.Name = "chipSales";
            this.chipSales.CheckedChanged += new System.EventHandler(this.chipHistory_CheckedChanged);
            // 
            // chipInquiries
            // 
            this.chipInquiries.AutoSize = true;
            this.chipInquiries.Text = "Inquiries";
            this.chipInquiries.Name = "chipInquiries";
            this.chipInquiries.CheckedChanged += new System.EventHandler(this.chipHistory_CheckedChanged);
            // 
            // chipComplaints
            // 
            this.chipComplaints.AutoSize = true;
            this.chipComplaints.Text = "Complaints";
            this.chipComplaints.Name = "chipComplaints";
            this.chipComplaints.CheckedChanged += new System.EventHandler(this.chipHistory_CheckedChanged);
            // 
            // chipWaitlist
            // 
            this.chipWaitlist.AutoSize = true;
            this.chipWaitlist.Text = "Waitlist";
            this.chipWaitlist.Name = "chipWaitlist";
            this.chipWaitlist.CheckedChanged += new System.EventHandler(this.chipHistory_CheckedChanged);
            // 
            // chipFeedback
            // 
            this.chipFeedback.AutoSize = true;
            this.chipFeedback.Text = "Feedback";
            this.chipFeedback.Name = "chipFeedback";
            this.chipFeedback.CheckedChanged += new System.EventHandler(this.chipHistory_CheckedChanged);
            // 
            // chipRetention
            // 
            this.chipRetention.AutoSize = true;
            this.chipRetention.Text = "Retention";
            this.chipRetention.Name = "chipRetention";
            this.chipRetention.CheckedChanged += new System.EventHandler(this.chipHistory_CheckedChanged);
            // 
            // pnlHistory
            // 
            this.pnlHistory.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlHistory.Location = new System.Drawing.Point(18, 308);
            this.pnlHistory.Size = new System.Drawing.Size(404, 162);
            this.pnlHistory.Tag = "timeline";
            this.pnlHistory.Name = "pnlHistory";
            // 
            // CustomerPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "CustomerPanel";
            this.flpActions.Controls.Add(this.btnRecordSale);
            this.flpActions.Controls.Add(this.btnLogInteraction);
            this.flpActions.Controls.Add(this.btnEdit);
            this.flpActions.Controls.Add(this.btnLogAction);
            this.pnlBody.Controls.Add(this.pnlSummary);
            this.pnlBody.Controls.Add(this.lblWhy);
            this.pnlBody.Controls.Add(this.pnlMissing);
            this.pnlBody.Controls.Add(this.lblSecDetails);
            this.pnlBody.Controls.Add(this.pnlDetails);
            this.pnlBody.Controls.Add(this.lblSecMore);
            this.pnlBody.Controls.Add(this.pnlMore);
            this.pnlBody.Controls.Add(this.lblSecHistory);
            this.pnlBody.Controls.Add(this.flpHistoryChips);
            this.pnlBody.Controls.Add(this.pnlHistory);
            this.pnlMissing.ResumeLayout(false);
            this.pnlMissing.PerformLayout();
            this.flpHistoryChips.ResumeLayout(false);
            this.flpHistoryChips.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnRecordSale;
        private System.Windows.Forms.Button btnLogInteraction;
        private System.Windows.Forms.Button btnEdit;
        private System.Windows.Forms.Button btnLogAction;
        private System.Windows.Forms.Panel pnlSummary;
        private System.Windows.Forms.Label lblWhy;
        private System.Windows.Forms.Panel pnlMissing;
        private System.Windows.Forms.Label lblMissing;
        private System.Windows.Forms.Button btnCompleteDetails;
        private System.Windows.Forms.Label lblSecDetails;
        private System.Windows.Forms.Panel pnlDetails;
        private System.Windows.Forms.Label lblSecMore;
        private System.Windows.Forms.Panel pnlMore;
        private System.Windows.Forms.Label lblSecHistory;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpHistoryChips;
        private System.Windows.Forms.RadioButton chipAll;
        private System.Windows.Forms.RadioButton chipSales;
        private System.Windows.Forms.RadioButton chipInquiries;
        private System.Windows.Forms.RadioButton chipComplaints;
        private System.Windows.Forms.RadioButton chipWaitlist;
        private System.Windows.Forms.RadioButton chipFeedback;
        private System.Windows.Forms.RadioButton chipRetention;
        private System.Windows.Forms.Panel pnlHistory;
    }
}
