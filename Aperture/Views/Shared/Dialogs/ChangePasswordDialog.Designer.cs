namespace Aperture_CRM.Views.Shared.Dialogs
{
    partial class ChangePasswordDialog
    {
        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblCurrent = new System.Windows.Forms.Label();
            this.txtCurrent = new System.Windows.Forms.TextBox();
            this.errCurrent = new System.Windows.Forms.Label();
            this.lblNew = new System.Windows.Forms.Label();
            this.txtNew = new System.Windows.Forms.TextBox();
            this.errNew = new System.Windows.Forms.Label();
            this.lblNewHelp = new System.Windows.Forms.Label();
            this.lblConfirm = new System.Windows.Forms.Label();
            this.txtConfirm = new System.Windows.Forms.TextBox();
            this.errConfirm = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // lblCurrent
            // 
            this.lblCurrent.AutoSize = true;
            this.lblCurrent.Location = new System.Drawing.Point(24, 12);
            this.lblCurrent.Size = new System.Drawing.Size(112, 17);
            this.lblCurrent.Tag = "field";
            this.lblCurrent.Text = "Current password";
            this.lblCurrent.Name = "lblCurrent";
            // 
            // txtCurrent
            // 
            this.txtCurrent.Location = new System.Drawing.Point(36, 40);
            this.txtCurrent.MaxLength = 128;
            this.txtCurrent.Size = new System.Drawing.Size(448, 25);
            this.txtCurrent.UseSystemPasswordChar = true;
            this.txtCurrent.Name = "txtCurrent";
            // 
            // errCurrent
            // 
            this.errCurrent.AutoSize = true;
            this.errCurrent.Location = new System.Drawing.Point(24, 70);
            this.errCurrent.Size = new System.Drawing.Size(20, 17);
            this.errCurrent.Tag = "field-error";
            this.errCurrent.Text = "";
            this.errCurrent.Name = "errCurrent";
            // 
            // lblNew
            // 
            this.lblNew.AutoSize = true;
            this.lblNew.Location = new System.Drawing.Point(24, 98);
            this.lblNew.Size = new System.Drawing.Size(84, 17);
            this.lblNew.Tag = "field";
            this.lblNew.Text = "New password";
            this.lblNew.Name = "lblNew";
            // 
            // txtNew
            // 
            this.txtNew.Location = new System.Drawing.Point(36, 126);
            this.txtNew.MaxLength = 128;
            this.txtNew.Size = new System.Drawing.Size(448, 25);
            this.txtNew.UseSystemPasswordChar = true;
            this.txtNew.Name = "txtNew";
            // 
            // errNew
            // 
            this.errNew.AutoSize = true;
            this.errNew.Location = new System.Drawing.Point(24, 156);
            this.errNew.Size = new System.Drawing.Size(20, 17);
            this.errNew.Tag = "field-error";
            this.errNew.Text = "";
            this.errNew.Name = "errNew";
            // 
            // lblNewHelp
            // 
            this.lblNewHelp.Location = new System.Drawing.Point(24, 174);
            this.lblNewHelp.Size = new System.Drawing.Size(472, 17);
            this.lblNewHelp.Tag = "hint";
            this.lblNewHelp.Text = "At least 8 characters, with a capital letter, a small letter, a number and a symbol.";
            this.lblNewHelp.Name = "lblNewHelp";
            // 
            // lblConfirm
            // 
            this.lblConfirm.AutoSize = true;
            this.lblConfirm.Location = new System.Drawing.Point(24, 204);
            this.lblConfirm.Size = new System.Drawing.Size(189, 17);
            this.lblConfirm.Tag = "field";
            this.lblConfirm.Text = "Type the new password again";
            this.lblConfirm.Name = "lblConfirm";
            // 
            // txtConfirm
            // 
            this.txtConfirm.Location = new System.Drawing.Point(36, 232);
            this.txtConfirm.MaxLength = 128;
            this.txtConfirm.Size = new System.Drawing.Size(448, 25);
            this.txtConfirm.UseSystemPasswordChar = true;
            this.txtConfirm.Name = "txtConfirm";
            // 
            // errConfirm
            // 
            this.errConfirm.AutoSize = true;
            this.errConfirm.Location = new System.Drawing.Point(24, 262);
            this.errConfirm.Size = new System.Drawing.Size(20, 17);
            this.errConfirm.Tag = "field-error";
            this.errConfirm.Text = "";
            this.errConfirm.Name = "errConfirm";
            // 
            // ChangePasswordDialog
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(520, 430);
            this.btnSave.Text = "Change password";
            this.lblTitle.Text = "Change password";
            this.lblSubtitle.Text = "You'll use the new password the next time you sign in.";
            this.Name = "ChangePasswordDialog";
            this.pnlFields.Controls.Add(this.lblCurrent);
            this.pnlFields.Controls.Add(this.txtCurrent);
            this.pnlFields.Controls.Add(this.errCurrent);
            this.pnlFields.Controls.Add(this.lblNew);
            this.pnlFields.Controls.Add(this.txtNew);
            this.pnlFields.Controls.Add(this.errNew);
            this.pnlFields.Controls.Add(this.lblNewHelp);
            this.pnlFields.Controls.Add(this.lblConfirm);
            this.pnlFields.Controls.Add(this.txtConfirm);
            this.pnlFields.Controls.Add(this.errConfirm);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblCurrent;
        private System.Windows.Forms.TextBox txtCurrent;
        private System.Windows.Forms.Label errCurrent;
        private System.Windows.Forms.Label lblNew;
        private System.Windows.Forms.TextBox txtNew;
        private System.Windows.Forms.Label errNew;
        private System.Windows.Forms.Label lblNewHelp;
        private System.Windows.Forms.Label lblConfirm;
        private System.Windows.Forms.TextBox txtConfirm;
        private System.Windows.Forms.Label errConfirm;
    }
}
