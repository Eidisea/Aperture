namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings
{
    partial class EmailSettingsPanel
    {
        private System.ComponentModel.IContainer components = null;
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.lblSecGmail = new System.Windows.Forms.Label();
            this.lblGmailStatus = new System.Windows.Forms.Label();
            this.btnConnect = new System.Windows.Forms.Button();
            this.btnDisconnect = new System.Windows.Forms.Button();
            this.lblGmailMessage = new System.Windows.Forms.Label();
            this.lblSecLimits = new System.Windows.Forms.Label();
            this.lblCooldown = new System.Windows.Forms.Label();
            this.nudCooldown = new System.Windows.Forms.NumericUpDown();
            this.lblCap = new System.Windows.Forms.Label();
            this.nudCap = new System.Windows.Forms.NumericUpDown();
            this.lblLimitsHelp = new System.Windows.Forms.Label();
            this.btnSaveLimits = new System.Windows.Forms.Button();
            this.lblLimitsMessage = new System.Windows.Forms.Label();
            this.lblSecTemplates = new System.Windows.Forms.Label();
            this.lstTemplates = new System.Windows.Forms.ListBox();
            this.lblTplName = new System.Windows.Forms.Label();
            this.txtTplName = new System.Windows.Forms.TextBox();
            this.lblTplSubject = new System.Windows.Forms.Label();
            this.txtTplSubject = new System.Windows.Forms.TextBox();
            this.lblTplBody = new System.Windows.Forms.Label();
            this.txtTplBody = new System.Windows.Forms.TextBox();
            this.lblPlaceholders = new System.Windows.Forms.Label();
            this.chkTplActive = new System.Windows.Forms.CheckBox();
            this.btnSaveTemplate = new System.Windows.Forms.Button();
            this.btnNewTemplate = new System.Windows.Forms.Button();
            this.lblTplMessage = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.nudCooldown)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudCap)).BeginInit();
            this.SuspendLayout();
            // 
            // lblSecGmail
            // 
            this.lblSecGmail.AutoSize = true;
            this.lblSecGmail.Tag = "section-label";
            this.lblSecGmail.Text = "Gmail connection";
            this.lblSecGmail.Location = new System.Drawing.Point(24, 16);
            this.lblSecGmail.Size = new System.Drawing.Size(300, 20);
            this.lblSecGmail.Name = "lblSecGmail";
            // 
            // lblGmailStatus
            // 
            this.lblGmailStatus.Tag = "field";
            this.lblGmailStatus.Text = "";
            this.lblGmailStatus.Location = new System.Drawing.Point(24, 44);
            this.lblGmailStatus.Size = new System.Drawing.Size(640, 20);
            this.lblGmailStatus.Name = "lblGmailStatus";
            // 
            // btnConnect
            // 
            this.btnConnect.Tag = "primary";
            this.btnConnect.Text = "Connect Gmail";
            this.btnConnect.Location = new System.Drawing.Point(24, 72);
            this.btnConnect.Size = new System.Drawing.Size(150, 34);
            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Click += new System.EventHandler(this.btnConnect_Click);
            // 
            // btnDisconnect
            // 
            this.btnDisconnect.Tag = "secondary";
            this.btnDisconnect.Text = "Disconnect";
            this.btnDisconnect.Location = new System.Drawing.Point(184, 72);
            this.btnDisconnect.Size = new System.Drawing.Size(120, 34);
            this.btnDisconnect.Name = "btnDisconnect";
            this.btnDisconnect.Click += new System.EventHandler(this.btnDisconnect_Click);
            // 
            // lblGmailMessage
            // 
            this.lblGmailMessage.Tag = "message";
            this.lblGmailMessage.Text = "";
            this.lblGmailMessage.Location = new System.Drawing.Point(24, 112);
            this.lblGmailMessage.Size = new System.Drawing.Size(640, 34);
            this.lblGmailMessage.Name = "lblGmailMessage";
            // 
            // lblSecLimits
            // 
            this.lblSecLimits.AutoSize = true;
            this.lblSecLimits.Tag = "section-label";
            this.lblSecLimits.Text = "Limits";
            this.lblSecLimits.Location = new System.Drawing.Point(24, 156);
            this.lblSecLimits.Size = new System.Drawing.Size(300, 20);
            this.lblSecLimits.Name = "lblSecLimits";
            // 
            // lblCooldown
            // 
            this.lblCooldown.Tag = "field";
            this.lblCooldown.Text = "Days between offers to one customer";
            this.lblCooldown.Location = new System.Drawing.Point(24, 186);
            this.lblCooldown.Size = new System.Drawing.Size(260, 17);
            this.lblCooldown.Name = "lblCooldown";
            // 
            // nudCooldown
            // 
            this.nudCooldown.Minimum = new decimal(new int[] { 7, 0, 0, 0 });
            this.nudCooldown.Maximum = new decimal(new int[] { 365, 0, 0, 0 });
            this.nudCooldown.Value = new decimal(new int[] { 30, 0, 0, 0 });
            this.nudCooldown.Location = new System.Drawing.Point(24, 210);
            this.nudCooldown.Size = new System.Drawing.Size(120, 25);
            this.nudCooldown.Name = "nudCooldown";
            // 
            // lblCap
            // 
            this.lblCap.Tag = "field";
            this.lblCap.Text = "Offers a day";
            this.lblCap.Location = new System.Drawing.Point(300, 186);
            this.lblCap.Size = new System.Drawing.Size(200, 17);
            this.lblCap.Name = "lblCap";
            // 
            // nudCap
            // 
            this.nudCap.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudCap.Maximum = new decimal(new int[] { 400, 0, 0, 0 });
            this.nudCap.Value = new decimal(new int[] { 100, 0, 0, 0 });
            this.nudCap.Location = new System.Drawing.Point(300, 210);
            this.nudCap.Size = new System.Drawing.Size(120, 25);
            this.nudCap.Name = "nudCap";
            // 
            // lblLimitsHelp
            // 
            this.lblLimitsHelp.Tag = "hint";
            this.lblLimitsHelp.Text = "Gmail lets a personal account send about 500 emails a day. The store's limit stays below that.";
            this.lblLimitsHelp.Location = new System.Drawing.Point(24, 242);
            this.lblLimitsHelp.Size = new System.Drawing.Size(640, 34);
            this.lblLimitsHelp.Name = "lblLimitsHelp";
            // 
            // btnSaveLimits
            // 
            this.btnSaveLimits.Tag = "secondary";
            this.btnSaveLimits.Text = "Save limits";
            this.btnSaveLimits.Location = new System.Drawing.Point(24, 280);
            this.btnSaveLimits.Size = new System.Drawing.Size(130, 34);
            this.btnSaveLimits.Name = "btnSaveLimits";
            this.btnSaveLimits.Click += new System.EventHandler(this.btnSaveLimits_Click);
            // 
            // lblLimitsMessage
            // 
            this.lblLimitsMessage.Tag = "message";
            this.lblLimitsMessage.Text = "";
            this.lblLimitsMessage.Location = new System.Drawing.Point(170, 284);
            this.lblLimitsMessage.Size = new System.Drawing.Size(494, 30);
            this.lblLimitsMessage.Name = "lblLimitsMessage";
            // 
            // lblSecTemplates
            // 
            this.lblSecTemplates.AutoSize = true;
            this.lblSecTemplates.Tag = "section-label";
            this.lblSecTemplates.Text = "Templates";
            this.lblSecTemplates.Location = new System.Drawing.Point(24, 334);
            this.lblSecTemplates.Size = new System.Drawing.Size(300, 20);
            this.lblSecTemplates.Name = "lblSecTemplates";
            // 
            // lstTemplates
            // 
            this.lstTemplates.IntegralHeight = false;
            this.lstTemplates.Location = new System.Drawing.Point(24, 362);
            this.lstTemplates.Size = new System.Drawing.Size(200, 294);
            this.lstTemplates.Name = "lstTemplates";
            this.lstTemplates.SelectedIndexChanged += new System.EventHandler(this.lstTemplates_SelectedIndexChanged);
            // 
            // lblTplName
            // 
            this.lblTplName.Tag = "field";
            this.lblTplName.Text = "Name";
            this.lblTplName.Location = new System.Drawing.Point(244, 362);
            this.lblTplName.Size = new System.Drawing.Size(200, 17);
            this.lblTplName.Name = "lblTplName";
            // 
            // txtTplName
            // 
            this.txtTplName.MaxLength = 60;
            this.txtTplName.Location = new System.Drawing.Point(244, 384);
            this.txtTplName.Size = new System.Drawing.Size(420, 25);
            this.txtTplName.Name = "txtTplName";
            // 
            // lblTplSubject
            // 
            this.lblTplSubject.Tag = "field";
            this.lblTplSubject.Text = "Subject";
            this.lblTplSubject.Location = new System.Drawing.Point(244, 418);
            this.lblTplSubject.Size = new System.Drawing.Size(200, 17);
            this.lblTplSubject.Name = "lblTplSubject";
            // 
            // txtTplSubject
            // 
            this.txtTplSubject.MaxLength = 150;
            this.txtTplSubject.Location = new System.Drawing.Point(244, 440);
            this.txtTplSubject.Size = new System.Drawing.Size(420, 25);
            this.txtTplSubject.Name = "txtTplSubject";
            // 
            // lblTplBody
            // 
            this.lblTplBody.Tag = "field";
            this.lblTplBody.Text = "Email";
            this.lblTplBody.Location = new System.Drawing.Point(244, 474);
            this.lblTplBody.Size = new System.Drawing.Size(200, 17);
            this.lblTplBody.Name = "lblTplBody";
            // 
            // txtTplBody
            // 
            this.txtTplBody.Multiline = true;
            this.txtTplBody.MaxLength = 4000;
            this.txtTplBody.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtTplBody.AcceptsReturn = true;
            this.txtTplBody.Location = new System.Drawing.Point(244, 496);
            this.txtTplBody.Size = new System.Drawing.Size(420, 160);
            this.txtTplBody.Name = "txtTplBody";
            // 
            // lblPlaceholders
            // 
            this.lblPlaceholders.Tag = "hint";
            this.lblPlaceholders.Text = "Placeholders: {FirstName} {StoreName} {LastCategory} {VoucherCode} {ValidUntil}. The unsubscribe line is added to every email.";
            this.lblPlaceholders.Location = new System.Drawing.Point(244, 660);
            this.lblPlaceholders.Size = new System.Drawing.Size(420, 34);
            this.lblPlaceholders.Name = "lblPlaceholders";
            // 
            // chkTplActive
            // 
            this.chkTplActive.Tag = "switch";
            this.chkTplActive.Text = "Active";
            this.chkTplActive.Checked = true;
            this.chkTplActive.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkTplActive.Location = new System.Drawing.Point(244, 696);
            this.chkTplActive.Size = new System.Drawing.Size(200, 28);
            this.chkTplActive.Name = "chkTplActive";
            // 
            // btnSaveTemplate
            // 
            this.btnSaveTemplate.Tag = "primary";
            this.btnSaveTemplate.Text = "Save template";
            this.btnSaveTemplate.Location = new System.Drawing.Point(244, 732);
            this.btnSaveTemplate.Size = new System.Drawing.Size(150, 34);
            this.btnSaveTemplate.Name = "btnSaveTemplate";
            this.btnSaveTemplate.Click += new System.EventHandler(this.btnSaveTemplate_Click);
            // 
            // btnNewTemplate
            // 
            this.btnNewTemplate.Tag = "secondary";
            this.btnNewTemplate.Text = "New template";
            this.btnNewTemplate.Location = new System.Drawing.Point(404, 732);
            this.btnNewTemplate.Size = new System.Drawing.Size(130, 34);
            this.btnNewTemplate.Name = "btnNewTemplate";
            this.btnNewTemplate.Click += new System.EventHandler(this.btnNewTemplate_Click);
            // 
            // lblTplMessage
            // 
            this.lblTplMessage.Tag = "message";
            this.lblTplMessage.Text = "";
            this.lblTplMessage.Location = new System.Drawing.Point(244, 772);
            this.lblTplMessage.Size = new System.Drawing.Size(420, 34);
            this.lblTplMessage.Name = "lblTplMessage";
            // 
            // EmailSettingsPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.AutoScroll = true;
            this.Controls.Add(this.lblSecGmail);
            this.Controls.Add(this.lblGmailStatus);
            this.Controls.Add(this.btnConnect);
            this.Controls.Add(this.btnDisconnect);
            this.Controls.Add(this.lblGmailMessage);
            this.Controls.Add(this.lblSecLimits);
            this.Controls.Add(this.lblCooldown);
            this.Controls.Add(this.nudCooldown);
            this.Controls.Add(this.lblCap);
            this.Controls.Add(this.nudCap);
            this.Controls.Add(this.lblLimitsHelp);
            this.Controls.Add(this.btnSaveLimits);
            this.Controls.Add(this.lblLimitsMessage);
            this.Controls.Add(this.lblSecTemplates);
            this.Controls.Add(this.lstTemplates);
            this.Controls.Add(this.lblTplName);
            this.Controls.Add(this.txtTplName);
            this.Controls.Add(this.lblTplSubject);
            this.Controls.Add(this.txtTplSubject);
            this.Controls.Add(this.lblTplBody);
            this.Controls.Add(this.txtTplBody);
            this.Controls.Add(this.lblPlaceholders);
            this.Controls.Add(this.chkTplActive);
            this.Controls.Add(this.btnSaveTemplate);
            this.Controls.Add(this.btnNewTemplate);
            this.Controls.Add(this.lblTplMessage);
            this.Size = new System.Drawing.Size(852, 820);
            this.Name = "EmailSettingsPanel";
            ((System.ComponentModel.ISupportInitialize)(this.nudCooldown)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudCap)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblSecGmail;
        private System.Windows.Forms.Label lblGmailStatus;
        private System.Windows.Forms.Button btnConnect;
        private System.Windows.Forms.Button btnDisconnect;
        private System.Windows.Forms.Label lblGmailMessage;
        private System.Windows.Forms.Label lblSecLimits;
        private System.Windows.Forms.Label lblCooldown;
        private System.Windows.Forms.NumericUpDown nudCooldown;
        private System.Windows.Forms.Label lblCap;
        private System.Windows.Forms.NumericUpDown nudCap;
        private System.Windows.Forms.Label lblLimitsHelp;
        private System.Windows.Forms.Button btnSaveLimits;
        private System.Windows.Forms.Label lblLimitsMessage;
        private System.Windows.Forms.Label lblSecTemplates;
        private System.Windows.Forms.ListBox lstTemplates;
        private System.Windows.Forms.Label lblTplName;
        private System.Windows.Forms.TextBox txtTplName;
        private System.Windows.Forms.Label lblTplSubject;
        private System.Windows.Forms.TextBox txtTplSubject;
        private System.Windows.Forms.Label lblTplBody;
        private System.Windows.Forms.TextBox txtTplBody;
        private System.Windows.Forms.Label lblPlaceholders;
        private System.Windows.Forms.CheckBox chkTplActive;
        private System.Windows.Forms.Button btnSaveTemplate;
        private System.Windows.Forms.Button btnNewTemplate;
        private System.Windows.Forms.Label lblTplMessage;
    }
}
