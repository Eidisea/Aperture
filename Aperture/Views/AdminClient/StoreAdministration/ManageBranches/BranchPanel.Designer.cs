using Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers;
namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ManageBranches
{
    partial class BranchPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.lblBranchName = new System.Windows.Forms.Label();
            this.txtBranchName = new System.Windows.Forms.TextBox();
            this.errBranchName = new System.Windows.Forms.Label();
            this.lblAddress = new System.Windows.Forms.Label();
            this.txtAddress = new System.Windows.Forms.TextBox();
            this.errAddress = new System.Windows.Forms.Label();
            this.chkIsActive = new System.Windows.Forms.CheckBox();
            this.errIsActive = new System.Windows.Forms.Label();
            this.lblActiveHelp = new System.Windows.Forms.Label();
            this.lblUsersNote = new System.Windows.Forms.Label();
            this.btnShowUsers = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // lblBranchName
            // 
            this.lblBranchName.AutoSize = true;
            this.lblBranchName.Location = new System.Drawing.Point(18, 16);
            this.lblBranchName.Size = new System.Drawing.Size(84, 17);
            this.lblBranchName.Tag = "field";
            this.lblBranchName.Text = "Branch name";
            this.lblBranchName.Name = "lblBranchName";
            // 
            // txtBranchName
            // 
            this.txtBranchName.AccessibleDescription = "IT Park Branch";
            this.txtBranchName.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtBranchName.Location = new System.Drawing.Point(26, 42);
            this.txtBranchName.MaxLength = 100;
            this.txtBranchName.Size = new System.Drawing.Size(388, 25);
            this.txtBranchName.Name = "txtBranchName";
            // 
            // errBranchName
            // 
            this.errBranchName.AutoSize = true;
            this.errBranchName.Location = new System.Drawing.Point(18, 70);
            this.errBranchName.Size = new System.Drawing.Size(20, 17);
            this.errBranchName.Tag = "field-error";
            this.errBranchName.Text = "";
            this.errBranchName.Name = "errBranchName";
            // 
            // lblAddress
            // 
            this.lblAddress.AutoSize = true;
            this.lblAddress.Location = new System.Drawing.Point(18, 94);
            this.lblAddress.Size = new System.Drawing.Size(54, 17);
            this.lblAddress.Tag = "field";
            this.lblAddress.Text = "Address";
            this.lblAddress.Name = "lblAddress";
            // 
            // txtAddress
            // 
            this.txtAddress.AccessibleDescription = "Optional";
            this.txtAddress.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtAddress.Location = new System.Drawing.Point(26, 120);
            this.txtAddress.MaxLength = 200;
            this.txtAddress.Size = new System.Drawing.Size(388, 25);
            this.txtAddress.Name = "txtAddress";
            // 
            // errAddress
            // 
            this.errAddress.AutoSize = true;
            this.errAddress.Location = new System.Drawing.Point(18, 148);
            this.errAddress.Size = new System.Drawing.Size(20, 17);
            this.errAddress.Tag = "field-error";
            this.errAddress.Text = "";
            this.errAddress.Name = "errAddress";
            // 
            // chkIsActive
            // 
            this.chkIsActive.Checked = true;
            this.chkIsActive.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkIsActive.Location = new System.Drawing.Point(18, 176);
            this.chkIsActive.Size = new System.Drawing.Size(300, 28);
            this.chkIsActive.Tag = "switch";
            this.chkIsActive.Text = "Open";
            this.chkIsActive.Name = "chkIsActive";
            // 
            // errIsActive
            // 
            this.errIsActive.AutoSize = true;
            this.errIsActive.Location = new System.Drawing.Point(18, 206);
            this.errIsActive.Size = new System.Drawing.Size(20, 17);
            this.errIsActive.Tag = "field-error";
            this.errIsActive.Text = "";
            this.errIsActive.Name = "errIsActive";
            // 
            // lblActiveHelp
            // 
            this.lblActiveHelp.AutoSize = false;
            this.lblActiveHelp.Location = new System.Drawing.Point(18, 206);
            this.lblActiveHelp.Size = new System.Drawing.Size(404, 34);
            this.lblActiveHelp.Tag = "hint";
            this.lblActiveHelp.Text = "Closed branches stay in reports. Nobody new can be added to them.";
            this.lblActiveHelp.Name = "lblActiveHelp";
            // 
            // lblUsersNote
            // 
            this.lblUsersNote.AutoSize = false;
            this.lblUsersNote.Location = new System.Drawing.Point(18, 252);
            this.lblUsersNote.Size = new System.Drawing.Size(404, 34);
            this.lblUsersNote.Tag = "hint";
            this.lblUsersNote.Text = "";
            this.lblUsersNote.Name = "lblUsersNote";
            // 
            // btnShowUsers
            // 
            this.btnShowUsers.Location = new System.Drawing.Point(18, 292);
            this.btnShowUsers.Size = new System.Drawing.Size(170, 32);
            this.btnShowUsers.Tag = "secondary";
            this.btnShowUsers.Text = "See its users";
            this.btnShowUsers.Visible = false;
            this.btnShowUsers.Name = "btnShowUsers";
            this.btnShowUsers.Click += new System.EventHandler(this.btnShowUsers_Click);
            // 
            // BranchPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "BranchPanel";
            this.pnlBody.Controls.Add(this.lblBranchName);
            this.pnlBody.Controls.Add(this.txtBranchName);
            this.pnlBody.Controls.Add(this.errBranchName);
            this.pnlBody.Controls.Add(this.lblAddress);
            this.pnlBody.Controls.Add(this.txtAddress);
            this.pnlBody.Controls.Add(this.errAddress);
            this.pnlBody.Controls.Add(this.chkIsActive);
            this.pnlBody.Controls.Add(this.errIsActive);
            this.pnlBody.Controls.Add(this.lblActiveHelp);
            this.pnlBody.Controls.Add(this.lblUsersNote);
            this.pnlBody.Controls.Add(this.btnShowUsers);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblBranchName;
        private System.Windows.Forms.TextBox txtBranchName;
        private System.Windows.Forms.Label errBranchName;
        private System.Windows.Forms.Label lblAddress;
        private System.Windows.Forms.TextBox txtAddress;
        private System.Windows.Forms.Label errAddress;
        private System.Windows.Forms.CheckBox chkIsActive;
        private System.Windows.Forms.Label errIsActive;
        private System.Windows.Forms.Label lblActiveHelp;
        private System.Windows.Forms.Label lblUsersNote;
        private System.Windows.Forms.Button btnShowUsers;
    }
}
