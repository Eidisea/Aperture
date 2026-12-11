namespace Aperture_CRM.Views.Shared
{
    partial class LoginForm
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
            this.tlpSplit = new System.Windows.Forms.TableLayoutPanel();
            this.pnlBrand = new System.Windows.Forms.Panel();
            this.picMark = new System.Windows.Forms.Panel();
            this.lblWordmark = new System.Windows.Forms.Label();
            this.lblLockupCaption = new System.Windows.Forms.Label();
            this.lblHeadline = new System.Windows.Forms.Label();
            this.pnlForm = new System.Windows.Forms.Panel();
            this.pnlFields = new System.Windows.Forms.Panel();
            this.lblSignIn = new System.Windows.Forms.Label();
            this.lblHint = new System.Windows.Forms.Label();
            this.lblUsername = new System.Windows.Forms.Label();
            this.txtUsername = new System.Windows.Forms.TextBox();
            this.lblPassword = new System.Windows.Forms.Label();
            this.txtPassword = new System.Windows.Forms.TextBox();
            this.btnReveal = new System.Windows.Forms.Button();
            this.lblError = new System.Windows.Forms.Label();
            this.errUsername = new System.Windows.Forms.Label();
            this.errPassword = new System.Windows.Forms.Label();
            this.btnSignIn = new System.Windows.Forms.Button();
            this.lblForgot = new System.Windows.Forms.Label();
            this.tlpSplit.SuspendLayout();
            this.pnlBrand.SuspendLayout();
            this.pnlForm.SuspendLayout();
            this.pnlFields.SuspendLayout();
            this.SuspendLayout();
            // 
            // tlpSplit
            // 
            this.tlpSplit.Controls.Add(this.pnlBrand, 0, 0);
            this.tlpSplit.Controls.Add(this.pnlForm, 1, 0);
            this.tlpSplit.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpSplit.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpSplit.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpSplit.ColumnCount = 2;
            this.tlpSplit.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpSplit.Location = new System.Drawing.Point(0, 0);
            this.tlpSplit.RowCount = 1;
            this.tlpSplit.Size = new System.Drawing.Size(860, 520);
            this.tlpSplit.Name = "tlpSplit";
            // 
            // pnlBrand
            // 
            this.pnlBrand.Controls.Add(this.picMark);
            this.pnlBrand.Controls.Add(this.lblWordmark);
            this.pnlBrand.Controls.Add(this.lblLockupCaption);
            this.pnlBrand.Controls.Add(this.lblHeadline);
            this.pnlBrand.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlBrand.Location = new System.Drawing.Point(0, 0);
            this.pnlBrand.Size = new System.Drawing.Size(430, 520);
            this.pnlBrand.Margin = new System.Windows.Forms.Padding(0);
            this.pnlBrand.Tag = "brand";
            this.pnlBrand.Name = "pnlBrand";
            // 
            // picMark
            // 
            this.picMark.Location = new System.Drawing.Point(40, 40);
            this.picMark.Size = new System.Drawing.Size(40, 40);
            this.picMark.Tag = "mark";
            this.picMark.Name = "picMark";
            // 
            // lblWordmark
            // 
            this.lblWordmark.AutoSize = true;
            this.lblWordmark.Location = new System.Drawing.Point(90, 38);
            this.lblWordmark.Size = new System.Drawing.Size(56, 17);
            this.lblWordmark.Tag = "wordmark";
            this.lblWordmark.Text = "aperture";
            this.lblWordmark.Name = "lblWordmark";
            // 
            // lblLockupCaption
            // 
            this.lblLockupCaption.Location = new System.Drawing.Point(92, 68);
            this.lblLockupCaption.Size = new System.Drawing.Size(230, 14);
            this.lblLockupCaption.Tag = "lockup-caption";
            this.lblLockupCaption.Text = "CRM for camera stores";
            this.lblLockupCaption.Name = "lblLockupCaption";
            // 
            // lblHeadline
            // 
            this.lblHeadline.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left));
            this.lblHeadline.Location = new System.Drawing.Point(40, 392);
            this.lblHeadline.Size = new System.Drawing.Size(340, 88);
            this.lblHeadline.Tag = "title";
            this.lblHeadline.Text = "Every customer,\r\nin focus.";
            this.lblHeadline.Name = "lblHeadline";
            // 
            // pnlForm
            // 
            this.pnlForm.Controls.Add(this.pnlFields);
            this.pnlForm.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlForm.Location = new System.Drawing.Point(430, 0);
            this.pnlForm.Size = new System.Drawing.Size(430, 520);
            this.pnlForm.Margin = new System.Windows.Forms.Padding(0);
            this.pnlForm.Tag = "signin";
            this.pnlForm.Name = "pnlForm";
            // 
            // pnlFields
            // 
            this.pnlFields.Controls.Add(this.lblSignIn);
            this.pnlFields.Controls.Add(this.lblHint);
            this.pnlFields.Controls.Add(this.lblUsername);
            this.pnlFields.Controls.Add(this.txtUsername);
            this.pnlFields.Controls.Add(this.errUsername);
            this.pnlFields.Controls.Add(this.lblPassword);
            this.pnlFields.Controls.Add(this.txtPassword);
            this.pnlFields.Controls.Add(this.btnReveal);
            this.pnlFields.Controls.Add(this.errPassword);
            this.pnlFields.Controls.Add(this.lblError);
            this.pnlFields.Controls.Add(this.btnSignIn);
            this.pnlFields.Controls.Add(this.lblForgot);
            this.pnlFields.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.pnlFields.Location = new System.Drawing.Point(35, 72);
            this.pnlFields.Size = new System.Drawing.Size(360, 376);
            this.pnlFields.Name = "pnlFields";
            // 
            // lblSignIn
            // 
            this.lblSignIn.Location = new System.Drawing.Point(0, 0);
            this.lblSignIn.Size = new System.Drawing.Size(200, 34);
            this.lblSignIn.Tag = "title";
            this.lblSignIn.Text = "Sign in";
            this.lblSignIn.Name = "lblSignIn";
            // 
            // lblHint
            // 
            this.lblHint.Location = new System.Drawing.Point(0, 40);
            this.lblHint.Size = new System.Drawing.Size(360, 36);
            this.lblHint.Tag = "subtitle";
            this.lblHint.Text = "Use the username and password your administrator gave you.";
            this.lblHint.Name = "lblHint";
            // 
            // lblUsername
            // 
            this.lblUsername.AutoSize = true;
            this.lblUsername.Location = new System.Drawing.Point(0, 90);
            this.lblUsername.Size = new System.Drawing.Size(56, 17);
            this.lblUsername.Tag = "field";
            this.lblUsername.Text = "Username";
            this.lblUsername.Name = "lblUsername";
            // 
            // txtUsername
            // 
            this.txtUsername.Location = new System.Drawing.Point(12, 119);
            this.txtUsername.MaxLength = 256;
            this.txtUsername.Size = new System.Drawing.Size(336, 25);
            this.txtUsername.Name = "txtUsername";
            // 
            // errUsername
            // 
            this.errUsername.AutoSize = true;
            this.errUsername.Location = new System.Drawing.Point(0, 147);
            this.errUsername.Size = new System.Drawing.Size(20, 17);
            this.errUsername.Tag = "field-error";
            this.errUsername.Text = "";
            this.errUsername.Name = "errUsername";
            // 
            // lblPassword
            // 
            this.lblPassword.AutoSize = true;
            this.lblPassword.Location = new System.Drawing.Point(0, 168);
            this.lblPassword.Size = new System.Drawing.Size(56, 17);
            this.lblPassword.Tag = "field";
            this.lblPassword.Text = "Password";
            this.lblPassword.Name = "lblPassword";
            // 
            // txtPassword
            // 
            this.txtPassword.Location = new System.Drawing.Point(12, 197);
            this.txtPassword.MaxLength = 128;
            this.txtPassword.Size = new System.Drawing.Size(300, 25);
            this.txtPassword.UseSystemPasswordChar = true;
            this.txtPassword.Name = "txtPassword";
            // 
            // btnReveal
            // 
            this.btnReveal.Location = new System.Drawing.Point(320, 196);
            this.btnReveal.Size = new System.Drawing.Size(32, 28);
            this.btnReveal.Tag = "reveal";
            this.btnReveal.Text = "";
            this.btnReveal.TabStop = false;
            this.btnReveal.Name = "btnReveal";
            // 
            // errPassword
            // 
            this.errPassword.AutoSize = true;
            this.errPassword.Location = new System.Drawing.Point(0, 225);
            this.errPassword.Size = new System.Drawing.Size(20, 17);
            this.errPassword.Tag = "field-error";
            this.errPassword.Text = "";
            this.errPassword.Name = "errPassword";
            // 
            // lblError
            // 
            this.lblError.Location = new System.Drawing.Point(0, 245);
            this.lblError.Size = new System.Drawing.Size(360, 36);
            this.lblError.Tag = "message";
            this.lblError.Text = "";
            this.lblError.Name = "lblError";
            // 
            // btnSignIn
            // 
            this.btnSignIn.Location = new System.Drawing.Point(0, 282);
            this.btnSignIn.Size = new System.Drawing.Size(360, 44);
            this.btnSignIn.Tag = "primary";
            this.btnSignIn.Text = "Sign in";
            this.btnSignIn.Name = "btnSignIn";
            this.btnSignIn.Click += new System.EventHandler(this.btnSignIn_Click);
            // 
            // lblForgot
            // 
            this.lblForgot.Location = new System.Drawing.Point(0, 340);
            this.lblForgot.Size = new System.Drawing.Size(360, 20);
            this.lblForgot.Tag = "hint";
            this.lblForgot.Text = "Forgot your password? Ask your store administrator.";
            this.lblForgot.Name = "lblForgot";
            // 
            // LoginForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.AcceptButton = this.btnSignIn;
            this.ClientSize = new System.Drawing.Size(860, 520);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "LoginForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Aperture CRM";
            this.Controls.Add(this.tlpSplit);
            this.tlpSplit.ResumeLayout(false);
            this.pnlBrand.ResumeLayout(false);
            this.pnlBrand.PerformLayout();
            this.pnlForm.ResumeLayout(false);
            this.pnlForm.PerformLayout();
            this.pnlFields.ResumeLayout(false);
            this.pnlFields.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpSplit;
        private System.Windows.Forms.Panel pnlBrand;
        private System.Windows.Forms.Panel picMark;
        private System.Windows.Forms.Label lblWordmark;
        private System.Windows.Forms.Label lblLockupCaption;
        private System.Windows.Forms.Label lblHeadline;
        private System.Windows.Forms.Panel pnlForm;
        private System.Windows.Forms.Panel pnlFields;
        private System.Windows.Forms.Label lblSignIn;
        private System.Windows.Forms.Label lblHint;
        private System.Windows.Forms.Label lblUsername;
        private System.Windows.Forms.TextBox txtUsername;
        private System.Windows.Forms.Label lblPassword;
        private System.Windows.Forms.TextBox txtPassword;
        private System.Windows.Forms.Button btnReveal;
        private System.Windows.Forms.Label lblError;
        private System.Windows.Forms.Label errUsername;
        private System.Windows.Forms.Label errPassword;
        private System.Windows.Forms.Button btnSignIn;
        private System.Windows.Forms.Label lblForgot;
    }
}
