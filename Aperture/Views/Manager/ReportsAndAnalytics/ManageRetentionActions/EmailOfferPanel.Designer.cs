namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    partial class EmailOfferPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.lblTestMode = new System.Windows.Forms.Label();
            this.lblRecipients = new System.Windows.Forms.Label();
            this.lblTemplate = new System.Windows.Forms.Label();
            this.cboTemplate = new System.Windows.Forms.ComboBox();
            this.errTemplate = new System.Windows.Forms.Label();
            this.lblVoucher = new System.Windows.Forms.Label();
            this.txtVoucher = new System.Windows.Forms.TextBox();
            this.errVoucher = new System.Windows.Forms.Label();
            this.lblValid = new System.Windows.Forms.Label();
            this.dtpValid = new System.Windows.Forms.DateTimePicker();
            this.errValid = new System.Windows.Forms.Label();
            this.lblSource = new System.Windows.Forms.Label();
            this.cboSource = new System.Windows.Forms.ComboBox();
            this.errSource = new System.Windows.Forms.Label();
            this.lblWhy = new System.Windows.Forms.Label();
            this.txtWhy = new System.Windows.Forms.TextBox();
            this.errWhy = new System.Windows.Forms.Label();
            this.lblAssigned = new System.Windows.Forms.Label();
            this.cboAssigned = new System.Windows.Forms.ComboBox();
            this.errAssigned = new System.Windows.Forms.Label();
            this.lblDue = new System.Windows.Forms.Label();
            this.dtpDue = new System.Windows.Forms.DateTimePicker();
            this.errDue = new System.Windows.Forms.Label();
            this.lblSecPreview = new System.Windows.Forms.Label();
            this.cboPreview = new System.Windows.Forms.ComboBox();
            this.txtPreview = new System.Windows.Forms.TextBox();
            this.lblLimits = new System.Windows.Forms.Label();
            this.lblSecResults = new System.Windows.Forms.Label();
            this.lstResults = new System.Windows.Forms.ListBox();
            this.btnRetry = new System.Windows.Forms.Button();
            this.lblResultsMessage = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // lblTestMode
            // 
            this.lblTestMode.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblTestMode.Location = new System.Drawing.Point(18, 12);
            this.lblTestMode.Size = new System.Drawing.Size(404, 34);
            this.lblTestMode.Tag = "hint";
            this.lblTestMode.Text = "";
            this.lblTestMode.Name = "lblTestMode";
            // 
            // lblRecipients
            // 
            this.lblRecipients.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblRecipients.Location = new System.Drawing.Point(18, 50);
            this.lblRecipients.Size = new System.Drawing.Size(404, 34);
            this.lblRecipients.Tag = "hint";
            this.lblRecipients.Text = "";
            this.lblRecipients.Name = "lblRecipients";
            // 
            // lblTemplate
            // 
            this.lblTemplate.AutoSize = true;
            this.lblTemplate.Location = new System.Drawing.Point(18, 92);
            this.lblTemplate.Size = new System.Drawing.Size(200, 17);
            this.lblTemplate.Tag = "field";
            this.lblTemplate.Text = "Template";
            this.lblTemplate.Name = "lblTemplate";
            // 
            // cboTemplate
            // 
            this.cboTemplate.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboTemplate.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboTemplate.Location = new System.Drawing.Point(18, 116);
            this.cboTemplate.Size = new System.Drawing.Size(404, 25);
            this.cboTemplate.Name = "cboTemplate";
            this.cboTemplate.SelectionChangeCommitted += new System.EventHandler(this.cboTemplate_SelectionChangeCommitted);
            // 
            // errTemplate
            // 
            this.errTemplate.AutoSize = true;
            this.errTemplate.Location = new System.Drawing.Point(18, 144);
            this.errTemplate.Size = new System.Drawing.Size(20, 17);
            this.errTemplate.Tag = "field-error";
            this.errTemplate.Text = "";
            this.errTemplate.Name = "errTemplate";
            // 
            // lblVoucher
            // 
            this.lblVoucher.AutoSize = true;
            this.lblVoucher.Location = new System.Drawing.Point(18, 168);
            this.lblVoucher.Size = new System.Drawing.Size(200, 17);
            this.lblVoucher.Tag = "field";
            this.lblVoucher.Text = "Voucher code (optional)";
            this.lblVoucher.Name = "lblVoucher";
            // 
            // txtVoucher
            // 
            this.txtVoucher.Location = new System.Drawing.Point(18, 192);
            this.txtVoucher.MaxLength = 30;
            this.txtVoucher.Size = new System.Drawing.Size(190, 25);
            this.txtVoucher.Name = "txtVoucher";
            this.txtVoucher.Leave += new System.EventHandler(this.Offer_Leave);
            // 
            // errVoucher
            // 
            this.errVoucher.AutoSize = true;
            this.errVoucher.Location = new System.Drawing.Point(18, 220);
            this.errVoucher.Size = new System.Drawing.Size(20, 17);
            this.errVoucher.Tag = "field-error";
            this.errVoucher.Text = "";
            this.errVoucher.Name = "errVoucher";
            // 
            // lblValid
            // 
            this.lblValid.AutoSize = true;
            this.lblValid.Location = new System.Drawing.Point(232, 168);
            this.lblValid.Size = new System.Drawing.Size(200, 17);
            this.lblValid.Tag = "field";
            this.lblValid.Text = "Valid until (optional)";
            this.lblValid.Name = "lblValid";
            // 
            // dtpValid
            // 
            this.dtpValid.CustomFormat = "MMM d, yyyy";
            this.dtpValid.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpValid.ShowCheckBox = true;
            this.dtpValid.Location = new System.Drawing.Point(232, 192);
            this.dtpValid.Size = new System.Drawing.Size(190, 25);
            this.dtpValid.Name = "dtpValid";
            this.dtpValid.Leave += new System.EventHandler(this.Offer_Leave);
            // 
            // errValid
            // 
            this.errValid.AutoSize = true;
            this.errValid.Location = new System.Drawing.Point(232, 220);
            this.errValid.Size = new System.Drawing.Size(20, 17);
            this.errValid.Tag = "field-error";
            this.errValid.Text = "";
            this.errValid.Name = "errValid";
            // 
            // lblSource
            // 
            this.lblSource.AutoSize = true;
            this.lblSource.Location = new System.Drawing.Point(18, 244);
            this.lblSource.Size = new System.Drawing.Size(200, 17);
            this.lblSource.Tag = "field";
            this.lblSource.Text = "Based on";
            this.lblSource.Name = "lblSource";
            // 
            // cboSource
            // 
            this.cboSource.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboSource.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboSource.Location = new System.Drawing.Point(18, 268);
            this.cboSource.Size = new System.Drawing.Size(404, 25);
            this.cboSource.Name = "cboSource";
            // 
            // errSource
            // 
            this.errSource.AutoSize = true;
            this.errSource.Location = new System.Drawing.Point(18, 296);
            this.errSource.Size = new System.Drawing.Size(20, 17);
            this.errSource.Tag = "field-error";
            this.errSource.Text = "";
            this.errSource.Name = "errSource";
            // 
            // lblWhy
            // 
            this.lblWhy.AutoSize = true;
            this.lblWhy.Location = new System.Drawing.Point(18, 320);
            this.lblWhy.Size = new System.Drawing.Size(200, 17);
            this.lblWhy.Tag = "field";
            this.lblWhy.Text = "Why this offer";
            this.lblWhy.Name = "lblWhy";
            // 
            // txtWhy
            // 
            this.txtWhy.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtWhy.Location = new System.Drawing.Point(18, 344);
            this.txtWhy.MaxLength = 500;
            this.txtWhy.Multiline = true;
            this.txtWhy.Size = new System.Drawing.Size(404, 64);
            this.txtWhy.Name = "txtWhy";
            // 
            // errWhy
            // 
            this.errWhy.AutoSize = true;
            this.errWhy.Location = new System.Drawing.Point(18, 412);
            this.errWhy.Size = new System.Drawing.Size(20, 17);
            this.errWhy.Tag = "field-error";
            this.errWhy.Text = "";
            this.errWhy.Name = "errWhy";
            // 
            // lblAssigned
            // 
            this.lblAssigned.AutoSize = true;
            this.lblAssigned.Location = new System.Drawing.Point(18, 436);
            this.lblAssigned.Size = new System.Drawing.Size(200, 17);
            this.lblAssigned.Tag = "field";
            this.lblAssigned.Text = "Follow up by";
            this.lblAssigned.Name = "lblAssigned";
            // 
            // cboAssigned
            // 
            this.cboAssigned.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboAssigned.Location = new System.Drawing.Point(18, 460);
            this.cboAssigned.Size = new System.Drawing.Size(250, 25);
            this.cboAssigned.Name = "cboAssigned";
            // 
            // errAssigned
            // 
            this.errAssigned.AutoSize = true;
            this.errAssigned.Location = new System.Drawing.Point(18, 488);
            this.errAssigned.Size = new System.Drawing.Size(20, 17);
            this.errAssigned.Tag = "field-error";
            this.errAssigned.Text = "";
            this.errAssigned.Name = "errAssigned";
            // 
            // lblDue
            // 
            this.lblDue.AutoSize = true;
            this.lblDue.Location = new System.Drawing.Point(286, 436);
            this.lblDue.Size = new System.Drawing.Size(200, 17);
            this.lblDue.Tag = "field";
            this.lblDue.Text = "Record the outcome by";
            this.lblDue.Name = "lblDue";
            // 
            // dtpDue
            // 
            this.dtpDue.CustomFormat = "MMM d, yyyy";
            this.dtpDue.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpDue.Location = new System.Drawing.Point(286, 460);
            this.dtpDue.Size = new System.Drawing.Size(136, 25);
            this.dtpDue.Name = "dtpDue";
            // 
            // errDue
            // 
            this.errDue.AutoSize = true;
            this.errDue.Location = new System.Drawing.Point(286, 488);
            this.errDue.Size = new System.Drawing.Size(20, 17);
            this.errDue.Tag = "field-error";
            this.errDue.Text = "";
            this.errDue.Name = "errDue";
            // 
            // lblSecPreview
            // 
            this.lblSecPreview.AutoSize = true;
            this.lblSecPreview.Location = new System.Drawing.Point(18, 520);
            this.lblSecPreview.Size = new System.Drawing.Size(200, 17);
            this.lblSecPreview.Tag = "section-label";
            this.lblSecPreview.Text = "Preview";
            this.lblSecPreview.Name = "lblSecPreview";
            // 
            // cboPreview
            // 
            this.cboPreview.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboPreview.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboPreview.Location = new System.Drawing.Point(18, 546);
            this.cboPreview.Size = new System.Drawing.Size(404, 25);
            this.cboPreview.Name = "cboPreview";
            this.cboPreview.SelectionChangeCommitted += new System.EventHandler(this.cboPreview_SelectionChangeCommitted);
            // 
            // txtPreview
            // 
            this.txtPreview.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtPreview.Location = new System.Drawing.Point(18, 578);
            this.txtPreview.Multiline = true;
            this.txtPreview.ReadOnly = true;
            this.txtPreview.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtPreview.Size = new System.Drawing.Size(404, 160);
            this.txtPreview.Name = "txtPreview";
            // 
            // lblLimits
            // 
            this.lblLimits.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblLimits.Location = new System.Drawing.Point(18, 744);
            this.lblLimits.Size = new System.Drawing.Size(404, 34);
            this.lblLimits.Tag = "hint";
            this.lblLimits.Text = "";
            this.lblLimits.Name = "lblLimits";
            // 
            // lblSecResults
            // 
            this.lblSecResults.AutoSize = true;
            this.lblSecResults.Location = new System.Drawing.Point(18, 788);
            this.lblSecResults.Size = new System.Drawing.Size(200, 17);
            this.lblSecResults.Tag = "section-label";
            this.lblSecResults.Text = "Results";
            this.lblSecResults.Visible = false;
            this.lblSecResults.Name = "lblSecResults";
            // 
            // lstResults
            // 
            this.lstResults.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lstResults.Location = new System.Drawing.Point(18, 814);
            this.lstResults.Size = new System.Drawing.Size(404, 104);
            this.lstResults.Visible = false;
            this.lstResults.Name = "lstResults";
            this.lstResults.SelectedIndexChanged += new System.EventHandler(this.lstResults_SelectedIndexChanged);
            // 
            // btnRetry
            // 
            this.btnRetry.Location = new System.Drawing.Point(18, 926);
            this.btnRetry.Size = new System.Drawing.Size(140, 32);
            this.btnRetry.Tag = "secondary";
            this.btnRetry.Text = "Send again";
            this.btnRetry.Visible = false;
            this.btnRetry.Name = "btnRetry";
            this.btnRetry.Click += new System.EventHandler(this.btnRetry_Click);
            // 
            // lblResultsMessage
            // 
            this.lblResultsMessage.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblResultsMessage.Location = new System.Drawing.Point(170, 932);
            this.lblResultsMessage.Size = new System.Drawing.Size(252, 34);
            this.lblResultsMessage.Tag = "message";
            this.lblResultsMessage.Text = "";
            this.lblResultsMessage.Visible = false;
            this.lblResultsMessage.Name = "lblResultsMessage";
            // 
            // EmailOfferPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "EmailOfferPanel";
            this.pnlBody.Controls.Add(this.lblTestMode);
            this.pnlBody.Controls.Add(this.lblRecipients);
            this.pnlBody.Controls.Add(this.lblTemplate);
            this.pnlBody.Controls.Add(this.cboTemplate);
            this.pnlBody.Controls.Add(this.errTemplate);
            this.pnlBody.Controls.Add(this.lblVoucher);
            this.pnlBody.Controls.Add(this.txtVoucher);
            this.pnlBody.Controls.Add(this.errVoucher);
            this.pnlBody.Controls.Add(this.lblValid);
            this.pnlBody.Controls.Add(this.dtpValid);
            this.pnlBody.Controls.Add(this.errValid);
            this.pnlBody.Controls.Add(this.lblSource);
            this.pnlBody.Controls.Add(this.cboSource);
            this.pnlBody.Controls.Add(this.errSource);
            this.pnlBody.Controls.Add(this.lblWhy);
            this.pnlBody.Controls.Add(this.txtWhy);
            this.pnlBody.Controls.Add(this.errWhy);
            this.pnlBody.Controls.Add(this.lblAssigned);
            this.pnlBody.Controls.Add(this.cboAssigned);
            this.pnlBody.Controls.Add(this.errAssigned);
            this.pnlBody.Controls.Add(this.lblDue);
            this.pnlBody.Controls.Add(this.dtpDue);
            this.pnlBody.Controls.Add(this.errDue);
            this.pnlBody.Controls.Add(this.lblSecPreview);
            this.pnlBody.Controls.Add(this.cboPreview);
            this.pnlBody.Controls.Add(this.txtPreview);
            this.pnlBody.Controls.Add(this.lblLimits);
            this.pnlBody.Controls.Add(this.lblSecResults);
            this.pnlBody.Controls.Add(this.lstResults);
            this.pnlBody.Controls.Add(this.btnRetry);
            this.pnlBody.Controls.Add(this.lblResultsMessage);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblTestMode;
        private System.Windows.Forms.Label lblRecipients;
        private System.Windows.Forms.Label lblTemplate;
        private System.Windows.Forms.ComboBox cboTemplate;
        private System.Windows.Forms.Label errTemplate;
        private System.Windows.Forms.Label lblVoucher;
        private System.Windows.Forms.TextBox txtVoucher;
        private System.Windows.Forms.Label errVoucher;
        private System.Windows.Forms.Label lblValid;
        private System.Windows.Forms.DateTimePicker dtpValid;
        private System.Windows.Forms.Label errValid;
        private System.Windows.Forms.Label lblSource;
        private System.Windows.Forms.ComboBox cboSource;
        private System.Windows.Forms.Label errSource;
        private System.Windows.Forms.Label lblWhy;
        private System.Windows.Forms.TextBox txtWhy;
        private System.Windows.Forms.Label errWhy;
        private System.Windows.Forms.Label lblAssigned;
        private System.Windows.Forms.ComboBox cboAssigned;
        private System.Windows.Forms.Label errAssigned;
        private System.Windows.Forms.Label lblDue;
        private System.Windows.Forms.DateTimePicker dtpDue;
        private System.Windows.Forms.Label errDue;
        private System.Windows.Forms.Label lblSecPreview;
        private System.Windows.Forms.ComboBox cboPreview;
        private System.Windows.Forms.TextBox txtPreview;
        private System.Windows.Forms.Label lblLimits;
        private System.Windows.Forms.Label lblSecResults;
        private System.Windows.Forms.ListBox lstResults;
        private System.Windows.Forms.Button btnRetry;
        private System.Windows.Forms.Label lblResultsMessage;
    }
}
