namespace Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers
{
    partial class ContactPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.btnDeactivate = new System.Windows.Forms.Button();
            this.lblName = new System.Windows.Forms.Label();
            this.txtName = new System.Windows.Forms.TextBox();
            this.errName = new System.Windows.Forms.Label();
            this.lblMobile = new System.Windows.Forms.Label();
            this.txtMobile = new System.Windows.Forms.TextBox();
            this.errMobile = new System.Windows.Forms.Label();
            this.pnlDuplicate = new System.Windows.Forms.Panel();
            this.lblDuplicate = new System.Windows.Forms.Label();
            this.lnkOpenProfile = new System.Windows.Forms.Label();
            this.lblEmail = new System.Windows.Forms.Label();
            this.txtEmail = new System.Windows.Forms.TextBox();
            this.errEmail = new System.Windows.Forms.Label();
            this.chkEmailOptIn = new System.Windows.Forms.CheckBox();
            this.lblConsent = new System.Windows.Forms.Label();
            this.lblSecMore = new System.Windows.Forms.Label();
            this.pnlCustomFields = new System.Windows.Forms.Panel();
            this.pnlDuplicate.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnDeactivate
            // 
            this.btnDeactivate.Size = new System.Drawing.Size(104, 32);
            this.btnDeactivate.Tag = "danger";
            this.btnDeactivate.Text = "Deactivate";
            this.btnDeactivate.Name = "btnDeactivate";
            this.btnDeactivate.Click += new System.EventHandler(this.btnDeactivate_Click);
            // 
            // lblName
            // 
            this.lblName.AutoSize = true;
            this.lblName.Location = new System.Drawing.Point(18, 16);
            this.lblName.Size = new System.Drawing.Size(63, 17);
            this.lblName.Tag = "field";
            this.lblName.Text = "Full name";
            this.lblName.Name = "lblName";
            // 
            // txtName
            // 
            this.txtName.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtName.Location = new System.Drawing.Point(26, 42);
            this.txtName.MaxLength = 200;
            this.txtName.Size = new System.Drawing.Size(388, 25);
            this.txtName.Name = "txtName";
            // 
            // errName
            // 
            this.errName.AutoSize = true;
            this.errName.Location = new System.Drawing.Point(18, 70);
            this.errName.Size = new System.Drawing.Size(20, 17);
            this.errName.Tag = "field-error";
            this.errName.Text = "";
            this.errName.Name = "errName";
            // 
            // lblMobile
            // 
            this.lblMobile.AutoSize = true;
            this.lblMobile.Location = new System.Drawing.Point(18, 94);
            this.lblMobile.Size = new System.Drawing.Size(91, 17);
            this.lblMobile.Tag = "field";
            this.lblMobile.Text = "Mobile number";
            this.lblMobile.Name = "lblMobile";
            // 
            // txtMobile
            // 
            this.txtMobile.AccessibleDescription = "0917 555 0142";
            this.txtMobile.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtMobile.Location = new System.Drawing.Point(26, 120);
            this.txtMobile.MaxLength = 20;
            this.txtMobile.Size = new System.Drawing.Size(388, 25);
            this.txtMobile.Name = "txtMobile";
            this.txtMobile.TextChanged += new System.EventHandler(this.txtMobile_TextChanged);
            // 
            // errMobile
            // 
            this.errMobile.AutoSize = true;
            this.errMobile.Location = new System.Drawing.Point(18, 148);
            this.errMobile.Size = new System.Drawing.Size(20, 17);
            this.errMobile.Tag = "field-error";
            this.errMobile.Text = "";
            this.errMobile.Name = "errMobile";
            // 
            // pnlDuplicate
            // 
            this.pnlDuplicate.Controls.Add(this.lblDuplicate);
            this.pnlDuplicate.Controls.Add(this.lnkOpenProfile);
            this.pnlDuplicate.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlDuplicate.Location = new System.Drawing.Point(18, 150);
            this.pnlDuplicate.Size = new System.Drawing.Size(404, 40);
            this.pnlDuplicate.Tag = "callout";
            this.pnlDuplicate.Visible = false;
            this.pnlDuplicate.Name = "pnlDuplicate";
            // 
            // lblDuplicate
            // 
            this.lblDuplicate.Location = new System.Drawing.Point(10, 11);
            this.lblDuplicate.Size = new System.Drawing.Size(290, 18);
            this.lblDuplicate.Text = "This number belongs to someone else.";
            this.lblDuplicate.Name = "lblDuplicate";
            // 
            // lnkOpenProfile
            // 
            this.lnkOpenProfile.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.lnkOpenProfile.Location = new System.Drawing.Point(310, 11);
            this.lnkOpenProfile.Size = new System.Drawing.Size(84, 18);
            this.lnkOpenProfile.Tag = "link";
            this.lnkOpenProfile.Text = "Open profile";
            this.lnkOpenProfile.Name = "lnkOpenProfile";
            this.lnkOpenProfile.Click += new System.EventHandler(this.lnkOpenProfile_Click);
            // 
            // lblEmail
            // 
            this.lblEmail.AutoSize = true;
            this.lblEmail.Location = new System.Drawing.Point(18, 198);
            this.lblEmail.Size = new System.Drawing.Size(35, 17);
            this.lblEmail.Tag = "field";
            this.lblEmail.Text = "Email";
            this.lblEmail.Name = "lblEmail";
            // 
            // txtEmail
            // 
            this.txtEmail.AccessibleDescription = "Optional";
            this.txtEmail.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtEmail.Location = new System.Drawing.Point(26, 224);
            this.txtEmail.MaxLength = 256;
            this.txtEmail.Size = new System.Drawing.Size(388, 25);
            this.txtEmail.Name = "txtEmail";
            // 
            // errEmail
            // 
            this.errEmail.AutoSize = true;
            this.errEmail.Location = new System.Drawing.Point(18, 252);
            this.errEmail.Size = new System.Drawing.Size(20, 17);
            this.errEmail.Tag = "field-error";
            this.errEmail.Text = "";
            this.errEmail.Name = "errEmail";
            // 
            // chkEmailOptIn
            // 
            this.chkEmailOptIn.Enabled = false;
            this.chkEmailOptIn.Location = new System.Drawing.Point(18, 256);
            this.chkEmailOptIn.Size = new System.Drawing.Size(300, 28);
            this.chkEmailOptIn.Tag = "switch";
            this.chkEmailOptIn.Text = "OK to send promos by email";
            this.chkEmailOptIn.AccessibleDescription = "Ask the customer first. Needs an email address.";
            this.chkEmailOptIn.Name = "chkEmailOptIn";
            // 
            // lblConsent
            // 
            this.lblConsent.AutoSize = true;
            this.lblConsent.Location = new System.Drawing.Point(18, 286);
            this.lblConsent.Size = new System.Drawing.Size(20, 17);
            this.lblConsent.Tag = "hint";
            this.lblConsent.Text = "";
            this.lblConsent.Name = "lblConsent";
            // 
            // lblSecMore
            // 
            this.lblSecMore.AutoSize = true;
            this.lblSecMore.Location = new System.Drawing.Point(18, 282);
            this.lblSecMore.Size = new System.Drawing.Size(126, 17);
            this.lblSecMore.Tag = "section-label";
            this.lblSecMore.Text = "Additional details";
            this.lblSecMore.Name = "lblSecMore";
            // 
            // pnlCustomFields
            // 
            this.pnlCustomFields.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlCustomFields.Location = new System.Drawing.Point(18, 304);
            this.pnlCustomFields.Size = new System.Drawing.Size(404, 120);
            this.pnlCustomFields.Name = "pnlCustomFields";
            // 
            // ContactPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "ContactPanel";
            this.flpActions.Controls.Add(this.btnDeactivate);
            this.pnlBody.Controls.Add(this.lblName);
            this.pnlBody.Controls.Add(this.txtName);
            this.pnlBody.Controls.Add(this.errName);
            this.pnlBody.Controls.Add(this.lblMobile);
            this.pnlBody.Controls.Add(this.txtMobile);
            this.pnlBody.Controls.Add(this.errMobile);
            this.pnlBody.Controls.Add(this.pnlDuplicate);
            this.pnlBody.Controls.Add(this.lblEmail);
            this.pnlBody.Controls.Add(this.txtEmail);
            this.pnlBody.Controls.Add(this.errEmail);
            this.pnlBody.Controls.Add(this.chkEmailOptIn);
            this.pnlBody.Controls.Add(this.lblConsent);
            this.pnlBody.Controls.Add(this.lblSecMore);
            this.pnlBody.Controls.Add(this.pnlCustomFields);
            this.pnlDuplicate.ResumeLayout(false);
            this.pnlDuplicate.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnDeactivate;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.Label errName;
        private System.Windows.Forms.Label lblMobile;
        private System.Windows.Forms.TextBox txtMobile;
        private System.Windows.Forms.Label errMobile;
        private System.Windows.Forms.Panel pnlDuplicate;
        private System.Windows.Forms.Label lblDuplicate;
        private System.Windows.Forms.Label lnkOpenProfile;
        private System.Windows.Forms.Label lblEmail;
        private System.Windows.Forms.TextBox txtEmail;
        private System.Windows.Forms.Label errEmail;
        private System.Windows.Forms.CheckBox chkEmailOptIn;
        private System.Windows.Forms.Label lblConsent;
        private System.Windows.Forms.Label lblSecMore;
        private System.Windows.Forms.Panel pnlCustomFields;
    }
}
