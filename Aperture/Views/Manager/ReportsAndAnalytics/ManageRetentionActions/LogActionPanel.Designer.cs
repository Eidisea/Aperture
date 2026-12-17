namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    partial class LogActionPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.pnlPick = new System.Windows.Forms.Panel();
            this.lblCustomer = new System.Windows.Forms.Label();
            this.cboCustomer = new System.Windows.Forms.ComboBox();
            this.errCustomer = new System.Windows.Forms.Label();
            this.pnlReasons = new System.Windows.Forms.Panel();
            this.lblReasonsCaption = new System.Windows.Forms.Label();
            this.lblReasons = new System.Windows.Forms.Label();
            this.lblAction = new System.Windows.Forms.Label();
            this.cboAction = new System.Windows.Forms.ComboBox();
            this.errAction = new System.Windows.Forms.Label();
            this.lblSource = new System.Windows.Forms.Label();
            this.flpSource = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.chipActiveCustomers = new System.Windows.Forms.RadioButton();
            this.chipRepeatCustomerRate = new System.Windows.Forms.RadioButton();
            this.chipInquiryConversion = new System.Windows.Forms.RadioButton();
            this.chipComplaintResolution = new System.Windows.Forms.RadioButton();
            this.chipAverageRating = new System.Windows.Forms.RadioButton();
            this.chipAtRiskCustomers = new System.Windows.Forms.RadioButton();
            this.chipRetentionSuccess = new System.Windows.Forms.RadioButton();
            this.chipReturningVsNew = new System.Windows.Forms.RadioButton();
            this.chipInquiryTopics = new System.Windows.Forms.RadioButton();
            this.chipComplaintTypes = new System.Windows.Forms.RadioButton();
            this.chipRetentionOutcomes = new System.Windows.Forms.RadioButton();
            this.chipResolutionSpeed = new System.Windows.Forms.RadioButton();
            this.chipValueAtRisk = new System.Windows.Forms.RadioButton();
            this.errSource = new System.Windows.Forms.Label();
            this.lblWhy = new System.Windows.Forms.Label();
            this.txtWhy = new System.Windows.Forms.TextBox();
            this.lblWhyHelp = new System.Windows.Forms.Label();
            this.errWhy = new System.Windows.Forms.Label();
            this.lblAssigned = new System.Windows.Forms.Label();
            this.cboAssigned = new System.Windows.Forms.ComboBox();
            this.errAssigned = new System.Windows.Forms.Label();
            this.lblDue = new System.Windows.Forms.Label();
            this.dtpDue = new System.Windows.Forms.DateTimePicker();
            this.errDue = new System.Windows.Forms.Label();
            this.pnlPick.SuspendLayout();
            this.pnlReasons.SuspendLayout();
            this.flpSource.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlPick
            // 
            this.pnlPick.Controls.Add(this.lblCustomer);
            this.pnlPick.Controls.Add(this.cboCustomer);
            this.pnlPick.Controls.Add(this.errCustomer);
            this.pnlPick.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlPick.Location = new System.Drawing.Point(18, 16);
            this.pnlPick.Size = new System.Drawing.Size(404, 74);
            this.pnlPick.Visible = false;
            this.pnlPick.Name = "pnlPick";
            // 
            // lblCustomer
            // 
            this.lblCustomer.AutoSize = true;
            this.lblCustomer.Location = new System.Drawing.Point(0, 0);
            this.lblCustomer.Size = new System.Drawing.Size(56, 17);
            this.lblCustomer.Tag = "field";
            this.lblCustomer.Text = "Customer";
            this.lblCustomer.Name = "lblCustomer";
            // 
            // cboCustomer
            // 
            this.cboCustomer.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboCustomer.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboCustomer.Location = new System.Drawing.Point(0, 24);
            this.cboCustomer.Size = new System.Drawing.Size(404, 25);
            this.cboCustomer.Name = "cboCustomer";
            this.cboCustomer.SelectionChangeCommitted += new System.EventHandler(this.cboCustomer_SelectionChangeCommitted);
            // 
            // errCustomer
            // 
            this.errCustomer.AutoSize = true;
            this.errCustomer.Location = new System.Drawing.Point(0, 54);
            this.errCustomer.Size = new System.Drawing.Size(20, 17);
            this.errCustomer.Tag = "field-error";
            this.errCustomer.Text = "";
            this.errCustomer.Name = "errCustomer";
            // 
            // pnlReasons
            // 
            this.pnlReasons.Controls.Add(this.lblReasonsCaption);
            this.pnlReasons.Controls.Add(this.lblReasons);
            this.pnlReasons.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlReasons.Location = new System.Drawing.Point(18, 16);
            this.pnlReasons.Size = new System.Drawing.Size(404, 64);
            this.pnlReasons.Tag = "callout";
            this.pnlReasons.Name = "pnlReasons";
            // 
            // lblReasonsCaption
            // 
            this.lblReasonsCaption.AutoSize = true;
            this.lblReasonsCaption.Location = new System.Drawing.Point(10, 6);
            this.lblReasonsCaption.Size = new System.Drawing.Size(133, 17);
            this.lblReasonsCaption.Tag = "section-label";
            this.lblReasonsCaption.Text = "Why they're at risk";
            this.lblReasonsCaption.Name = "lblReasonsCaption";
            // 
            // lblReasons
            // 
            this.lblReasons.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblReasons.Location = new System.Drawing.Point(10, 26);
            this.lblReasons.Size = new System.Drawing.Size(384, 34);
            this.lblReasons.Text = "";
            this.lblReasons.Name = "lblReasons";
            // 
            // lblAction
            // 
            this.lblAction.AutoSize = true;
            this.lblAction.Location = new System.Drawing.Point(18, 94);
            this.lblAction.Size = new System.Drawing.Size(42, 17);
            this.lblAction.Tag = "field";
            this.lblAction.Text = "Action";
            this.lblAction.Name = "lblAction";
            // 
            // cboAction
            // 
            this.cboAction.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboAction.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboAction.Location = new System.Drawing.Point(18, 118);
            this.cboAction.Size = new System.Drawing.Size(404, 25);
            this.cboAction.Name = "cboAction";
            // 
            // errAction
            // 
            this.errAction.AutoSize = true;
            this.errAction.Location = new System.Drawing.Point(18, 148);
            this.errAction.Size = new System.Drawing.Size(20, 17);
            this.errAction.Tag = "field-error";
            this.errAction.Text = "";
            this.errAction.Name = "errAction";
            // 
            // lblSource
            // 
            this.lblSource.AutoSize = true;
            this.lblSource.Location = new System.Drawing.Point(18, 168);
            this.lblSource.Size = new System.Drawing.Size(56, 17);
            this.lblSource.Tag = "field";
            this.lblSource.Text = "Based on";
            this.lblSource.Name = "lblSource";
            // 
            // flpSource
            // 
            this.flpSource.Controls.Add(this.chipActiveCustomers);
            this.flpSource.Controls.Add(this.chipRepeatCustomerRate);
            this.flpSource.Controls.Add(this.chipInquiryConversion);
            this.flpSource.Controls.Add(this.chipComplaintResolution);
            this.flpSource.Controls.Add(this.chipAverageRating);
            this.flpSource.Controls.Add(this.chipAtRiskCustomers);
            this.flpSource.Controls.Add(this.chipRetentionSuccess);
            this.flpSource.Controls.Add(this.chipReturningVsNew);
            this.flpSource.Controls.Add(this.chipInquiryTopics);
            this.flpSource.Controls.Add(this.chipComplaintTypes);
            this.flpSource.Controls.Add(this.chipRetentionOutcomes);
            this.flpSource.Controls.Add(this.chipResolutionSpeed);
            this.flpSource.Controls.Add(this.chipValueAtRisk);
            this.flpSource.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.flpSource.Location = new System.Drawing.Point(18, 192);
            this.flpSource.Size = new System.Drawing.Size(404, 36);
            this.flpSource.Tag = "chips";
            this.flpSource.Name = "flpSource";
            // 
            // chipActiveCustomers
            // 
            this.chipActiveCustomers.AutoSize = true;
            this.chipActiveCustomers.Text = "Active customers";
            this.chipActiveCustomers.Name = "chipActiveCustomers";
            // 
            // chipRepeatCustomerRate
            // 
            this.chipRepeatCustomerRate.AutoSize = true;
            this.chipRepeatCustomerRate.Text = "Repeat customer rate";
            this.chipRepeatCustomerRate.Name = "chipRepeatCustomerRate";
            // 
            // chipInquiryConversion
            // 
            this.chipInquiryConversion.AutoSize = true;
            this.chipInquiryConversion.Text = "Inquiry conversion";
            this.chipInquiryConversion.Name = "chipInquiryConversion";
            // 
            // chipComplaintResolution
            // 
            this.chipComplaintResolution.AutoSize = true;
            this.chipComplaintResolution.Text = "Complaint resolution";
            this.chipComplaintResolution.Name = "chipComplaintResolution";
            // 
            // chipAverageRating
            // 
            this.chipAverageRating.AutoSize = true;
            this.chipAverageRating.Text = "Average rating";
            this.chipAverageRating.Name = "chipAverageRating";
            // 
            // chipAtRiskCustomers
            // 
            this.chipAtRiskCustomers.AutoSize = true;
            this.chipAtRiskCustomers.Text = "At-risk customers";
            this.chipAtRiskCustomers.Name = "chipAtRiskCustomers";
            // 
            // chipRetentionSuccess
            // 
            this.chipRetentionSuccess.AutoSize = true;
            this.chipRetentionSuccess.Text = "Retention success";
            this.chipRetentionSuccess.Name = "chipRetentionSuccess";
            // 
            // chipReturningVsNew
            // 
            this.chipReturningVsNew.AutoSize = true;
            this.chipReturningVsNew.Text = "Returning vs new";
            this.chipReturningVsNew.Name = "chipReturningVsNew";
            // 
            // chipInquiryTopics
            // 
            this.chipInquiryTopics.AutoSize = true;
            this.chipInquiryTopics.Text = "Inquiry topics";
            this.chipInquiryTopics.Name = "chipInquiryTopics";
            // 
            // chipComplaintTypes
            // 
            this.chipComplaintTypes.AutoSize = true;
            this.chipComplaintTypes.Text = "Complaint types";
            this.chipComplaintTypes.Name = "chipComplaintTypes";
            // 
            // chipRetentionOutcomes
            // 
            this.chipRetentionOutcomes.AutoSize = true;
            this.chipRetentionOutcomes.Text = "Retention outcomes";
            this.chipRetentionOutcomes.Name = "chipRetentionOutcomes";
            // 
            // chipResolutionSpeed
            // 
            this.chipResolutionSpeed.AutoSize = true;
            this.chipResolutionSpeed.Text = "Resolution speed";
            this.chipResolutionSpeed.Name = "chipResolutionSpeed";
            // 
            // chipValueAtRisk
            // 
            this.chipValueAtRisk.AutoSize = true;
            this.chipValueAtRisk.Text = "Value at risk";
            this.chipValueAtRisk.Name = "chipValueAtRisk";
            // 
            // errSource
            // 
            this.errSource.AutoSize = true;
            this.errSource.Location = new System.Drawing.Point(18, 232);
            this.errSource.Size = new System.Drawing.Size(20, 17);
            this.errSource.Tag = "field-error";
            this.errSource.Text = "";
            this.errSource.Name = "errSource";
            // 
            // lblWhy
            // 
            this.lblWhy.AutoSize = true;
            this.lblWhy.Location = new System.Drawing.Point(18, 252);
            this.lblWhy.Size = new System.Drawing.Size(105, 17);
            this.lblWhy.Tag = "field";
            this.lblWhy.Text = "Why this action";
            this.lblWhy.Name = "lblWhy";
            // 
            // txtWhy
            // 
            this.txtWhy.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtWhy.Location = new System.Drawing.Point(22, 278);
            this.txtWhy.MaxLength = 500;
            this.txtWhy.Multiline = true;
            this.txtWhy.Size = new System.Drawing.Size(396, 64);
            this.txtWhy.Name = "txtWhy";
            // 
            // lblWhyHelp
            // 
            this.lblWhyHelp.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblWhyHelp.Location = new System.Drawing.Point(18, 348);
            this.lblWhyHelp.Size = new System.Drawing.Size(404, 34);
            this.lblWhyHelp.Tag = "hint";
            this.lblWhyHelp.Text = "One sentence a manager would accept, e.g. 'High-value Sony shooter, 2× past his usual cycle; voucher for a sensor clean.'";
            this.lblWhyHelp.Name = "lblWhyHelp";
            // 
            // errWhy
            // 
            this.errWhy.AutoSize = true;
            this.errWhy.Location = new System.Drawing.Point(18, 384);
            this.errWhy.Size = new System.Drawing.Size(20, 17);
            this.errWhy.Tag = "field-error";
            this.errWhy.Text = "";
            this.errWhy.Name = "errWhy";
            // 
            // lblAssigned
            // 
            this.lblAssigned.AutoSize = true;
            this.lblAssigned.Location = new System.Drawing.Point(18, 406);
            this.lblAssigned.Size = new System.Drawing.Size(77, 17);
            this.lblAssigned.Tag = "field";
            this.lblAssigned.Text = "Assigned to";
            this.lblAssigned.Name = "lblAssigned";
            // 
            // cboAssigned
            // 
            this.cboAssigned.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboAssigned.Location = new System.Drawing.Point(18, 430);
            this.cboAssigned.Size = new System.Drawing.Size(250, 25);
            this.cboAssigned.Name = "cboAssigned";
            // 
            // errAssigned
            // 
            this.errAssigned.AutoSize = true;
            this.errAssigned.Location = new System.Drawing.Point(18, 460);
            this.errAssigned.Size = new System.Drawing.Size(20, 17);
            this.errAssigned.Tag = "field-error";
            this.errAssigned.Text = "";
            this.errAssigned.Name = "errAssigned";
            // 
            // lblDue
            // 
            this.lblDue.AutoSize = true;
            this.lblDue.Location = new System.Drawing.Point(286, 406);
            this.lblDue.Size = new System.Drawing.Size(21, 17);
            this.lblDue.Tag = "field";
            this.lblDue.Text = "Due";
            this.lblDue.Name = "lblDue";
            // 
            // dtpDue
            // 
            this.dtpDue.CustomFormat = "MMM d, yyyy";
            this.dtpDue.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpDue.Location = new System.Drawing.Point(286, 430);
            this.dtpDue.Size = new System.Drawing.Size(136, 25);
            this.dtpDue.Name = "dtpDue";
            // 
            // errDue
            // 
            this.errDue.AutoSize = true;
            this.errDue.Location = new System.Drawing.Point(286, 460);
            this.errDue.Size = new System.Drawing.Size(20, 17);
            this.errDue.Tag = "field-error";
            this.errDue.Text = "";
            this.errDue.Name = "errDue";
            // 
            // LogActionPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "LogActionPanel";
            this.pnlBody.Controls.Add(this.pnlPick);
            this.pnlBody.Controls.Add(this.pnlReasons);
            this.pnlBody.Controls.Add(this.lblAction);
            this.pnlBody.Controls.Add(this.cboAction);
            this.pnlBody.Controls.Add(this.errAction);
            this.pnlBody.Controls.Add(this.lblSource);
            this.pnlBody.Controls.Add(this.flpSource);
            this.pnlBody.Controls.Add(this.errSource);
            this.pnlBody.Controls.Add(this.lblWhy);
            this.pnlBody.Controls.Add(this.txtWhy);
            this.pnlBody.Controls.Add(this.lblWhyHelp);
            this.pnlBody.Controls.Add(this.errWhy);
            this.pnlBody.Controls.Add(this.lblAssigned);
            this.pnlBody.Controls.Add(this.cboAssigned);
            this.pnlBody.Controls.Add(this.errAssigned);
            this.pnlBody.Controls.Add(this.lblDue);
            this.pnlBody.Controls.Add(this.dtpDue);
            this.pnlBody.Controls.Add(this.errDue);
            this.pnlPick.ResumeLayout(false);
            this.pnlPick.PerformLayout();
            this.pnlReasons.ResumeLayout(false);
            this.pnlReasons.PerformLayout();
            this.flpSource.ResumeLayout(false);
            this.flpSource.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Panel pnlPick;
        private System.Windows.Forms.Label lblCustomer;
        private System.Windows.Forms.ComboBox cboCustomer;
        private System.Windows.Forms.Label errCustomer;
        private System.Windows.Forms.Panel pnlReasons;
        private System.Windows.Forms.Label lblReasonsCaption;
        private System.Windows.Forms.Label lblReasons;
        private System.Windows.Forms.Label lblAction;
        private System.Windows.Forms.ComboBox cboAction;
        private System.Windows.Forms.Label errAction;
        private System.Windows.Forms.Label lblSource;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpSource;
        private System.Windows.Forms.RadioButton chipActiveCustomers;
        private System.Windows.Forms.RadioButton chipRepeatCustomerRate;
        private System.Windows.Forms.RadioButton chipInquiryConversion;
        private System.Windows.Forms.RadioButton chipComplaintResolution;
        private System.Windows.Forms.RadioButton chipAverageRating;
        private System.Windows.Forms.RadioButton chipAtRiskCustomers;
        private System.Windows.Forms.RadioButton chipRetentionSuccess;
        private System.Windows.Forms.RadioButton chipReturningVsNew;
        private System.Windows.Forms.RadioButton chipInquiryTopics;
        private System.Windows.Forms.RadioButton chipComplaintTypes;
        private System.Windows.Forms.RadioButton chipRetentionOutcomes;
        private System.Windows.Forms.RadioButton chipResolutionSpeed;
        private System.Windows.Forms.RadioButton chipValueAtRisk;
        private System.Windows.Forms.Label errSource;
        private System.Windows.Forms.Label lblWhy;
        private System.Windows.Forms.TextBox txtWhy;
        private System.Windows.Forms.Label lblWhyHelp;
        private System.Windows.Forms.Label errWhy;
        private System.Windows.Forms.Label lblAssigned;
        private System.Windows.Forms.ComboBox cboAssigned;
        private System.Windows.Forms.Label errAssigned;
        private System.Windows.Forms.Label lblDue;
        private System.Windows.Forms.DateTimePicker dtpDue;
        private System.Windows.Forms.Label errDue;
    }
}
