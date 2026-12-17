using Aperture_CRM.Views.AdminClient.StoreAdministration.ManageBranches;
namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers
{
    partial class UserPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.lblBranch = new System.Windows.Forms.Label();
            this.cboBranch = new System.Windows.Forms.ComboBox();
            this.errBranch = new System.Windows.Forms.Label();
            this.lblMoveBranch = new System.Windows.Forms.Label();
            this.cboMoveBranch = new System.Windows.Forms.ComboBox();
            this.errMoveBranch = new System.Windows.Forms.Label();
            this.btnDisable = new System.Windows.Forms.Button();
            this.btnEnable = new System.Windows.Forms.Button();
            this.pnlAdd = new System.Windows.Forms.Panel();
            this.lblName = new System.Windows.Forms.Label();
            this.txtName = new System.Windows.Forms.TextBox();
            this.errName = new System.Windows.Forms.Label();
            this.lblUsername = new System.Windows.Forms.Label();
            this.txtUsername = new System.Windows.Forms.TextBox();
            this.lblUsernameHelp = new System.Windows.Forms.Label();
            this.errUsername = new System.Windows.Forms.Label();
            this.lblRole = new System.Windows.Forms.Label();
            this.flpRole = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.chipStaff = new System.Windows.Forms.RadioButton();
            this.chipManager = new System.Windows.Forms.RadioButton();
            this.lblRoleHelp = new System.Windows.Forms.Label();
            this.pnlPassword = new System.Windows.Forms.Panel();
            this.lblPasswordCaption = new System.Windows.Forms.Label();
            this.lblPassword = new System.Windows.Forms.Label();
            this.btnCopy = new System.Windows.Forms.Button();
            this.lblPasswordHelp = new System.Windows.Forms.Label();
            this.pnlInfo = new System.Windows.Forms.Panel();
            this.lblInfoNote = new System.Windows.Forms.Label();
            this.pnlAdd.SuspendLayout();
            this.pnlPassword.SuspendLayout();
            this.flpRole.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnDisable
            // 
            this.btnDisable.Location = new System.Drawing.Point(0, 0);
            this.btnDisable.Size = new System.Drawing.Size(120, 32);
            this.btnDisable.Tag = "danger";
            this.btnDisable.Text = "Disable user";
            this.btnDisable.Name = "btnDisable";
            this.btnDisable.Click += new System.EventHandler(this.btnDisable_Click);
            // 
            // btnEnable
            // 
            this.btnEnable.Location = new System.Drawing.Point(0, 0);
            this.btnEnable.Size = new System.Drawing.Size(120, 32);
            this.btnEnable.Tag = "secondary";
            this.btnEnable.Text = "Enable user";
            this.btnEnable.Name = "btnEnable";
            this.btnEnable.Click += new System.EventHandler(this.btnEnable_Click);
            // 
            // pnlAdd
            // 
            this.pnlAdd.Controls.Add(this.lblName);
            this.pnlAdd.Controls.Add(this.txtName);
            this.pnlAdd.Controls.Add(this.errName);
            this.pnlAdd.Controls.Add(this.lblUsername);
            this.pnlAdd.Controls.Add(this.txtUsername);
            this.pnlAdd.Controls.Add(this.lblUsernameHelp);
            this.pnlAdd.Controls.Add(this.errUsername);
            this.pnlAdd.Controls.Add(this.lblRole);
            this.pnlAdd.Controls.Add(this.flpRole);
            this.pnlAdd.Controls.Add(this.lblRoleHelp);
            this.pnlAdd.Controls.Add(this.lblBranch);
            this.pnlAdd.Controls.Add(this.cboBranch);
            this.pnlAdd.Controls.Add(this.errBranch);
            this.pnlAdd.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlAdd.Location = new System.Drawing.Point(18, 16);
            this.pnlAdd.Size = new System.Drawing.Size(404, 360);
            this.pnlAdd.Name = "pnlAdd";
            // 
            // lblName
            // 
            this.lblName.AutoSize = true;
            this.lblName.Location = new System.Drawing.Point(0, 0);
            this.lblName.Size = new System.Drawing.Size(63, 17);
            this.lblName.Tag = "field";
            this.lblName.Text = "Full name";
            this.lblName.Name = "lblName";
            // 
            // txtName
            // 
            this.txtName.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtName.Location = new System.Drawing.Point(8, 26);
            this.txtName.MaxLength = 100;
            this.txtName.Size = new System.Drawing.Size(388, 25);
            this.txtName.Name = "txtName";
            this.txtName.TextChanged += new System.EventHandler(this.txtName_TextChanged);
            // 
            // errName
            // 
            this.errName.AutoSize = true;
            this.errName.Location = new System.Drawing.Point(0, 54);
            this.errName.Size = new System.Drawing.Size(20, 17);
            this.errName.Tag = "field-error";
            this.errName.Text = "";
            this.errName.Name = "errName";
            // 
            // lblUsername
            // 
            this.lblUsername.AutoSize = true;
            this.lblUsername.Location = new System.Drawing.Point(0, 76);
            this.lblUsername.Size = new System.Drawing.Size(56, 17);
            this.lblUsername.Tag = "field";
            this.lblUsername.Text = "Username";
            this.lblUsername.Name = "lblUsername";
            // 
            // txtUsername
            // 
            this.txtUsername.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtUsername.Location = new System.Drawing.Point(8, 102);
            this.txtUsername.MaxLength = 40;
            this.txtUsername.Size = new System.Drawing.Size(388, 25);
            this.txtUsername.Name = "txtUsername";
            this.txtUsername.TextChanged += new System.EventHandler(this.txtUsername_TextChanged);
            // 
            // lblUsernameHelp
            // 
            this.lblUsernameHelp.Location = new System.Drawing.Point(0, 132);
            this.lblUsernameHelp.Size = new System.Drawing.Size(404, 17);
            this.lblUsernameHelp.Tag = "hint";
            this.lblUsernameHelp.Text = "Suggested from the name. Unique across all Aperture stores.";
            this.lblUsernameHelp.Name = "lblUsernameHelp";
            // 
            // errUsername
            // 
            this.errUsername.AutoSize = true;
            this.errUsername.Location = new System.Drawing.Point(0, 150);
            this.errUsername.Size = new System.Drawing.Size(20, 17);
            this.errUsername.Tag = "field-error";
            this.errUsername.Text = "";
            this.errUsername.Name = "errUsername";
            // 
            // lblRole
            // 
            this.lblRole.AutoSize = true;
            this.lblRole.Location = new System.Drawing.Point(0, 172);
            this.lblRole.Size = new System.Drawing.Size(28, 17);
            this.lblRole.Tag = "field";
            this.lblRole.Text = "Role";
            this.lblRole.Name = "lblRole";
            // 
            // flpRole
            // 
            this.flpRole.Controls.Add(this.chipStaff);
            this.flpRole.Controls.Add(this.chipManager);
            this.flpRole.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.flpRole.Location = new System.Drawing.Point(0, 196);
            this.flpRole.Size = new System.Drawing.Size(404, 36);
            this.flpRole.Tag = "chips";
            this.flpRole.Name = "flpRole";
            // 
            // chipStaff
            // 
            this.chipStaff.AutoSize = true;
            this.chipStaff.Checked = true;
            this.chipStaff.Text = "Staff";
            this.chipStaff.Name = "chipStaff";
            // 
            // chipManager
            // 
            this.chipManager.AutoSize = true;
            this.chipManager.Text = "Manager";
            this.chipManager.Name = "chipManager";
            // 
            // lblRoleHelp
            // 
            this.lblRoleHelp.Location = new System.Drawing.Point(0, 236);
            this.lblRoleHelp.Size = new System.Drawing.Size(404, 34);
            this.lblRoleHelp.Tag = "hint";
            this.lblRoleHelp.Text = "Staff record sales and interactions. Managers also resolve high complaints and see reports.";
            this.lblRoleHelp.Name = "lblRoleHelp";
            // 
            // lblBranch
            // 
            this.lblBranch.AutoSize = true;
            this.lblBranch.Location = new System.Drawing.Point(0, 280);
            this.lblBranch.Size = new System.Drawing.Size(46, 17);
            this.lblBranch.Tag = "field";
            this.lblBranch.Text = "Branch";
            this.lblBranch.Visible = false;
            this.lblBranch.Name = "lblBranch";
            // 
            // cboBranch
            // 
            this.cboBranch.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboBranch.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboBranch.Location = new System.Drawing.Point(8, 306);
            this.cboBranch.Size = new System.Drawing.Size(388, 25);
            this.cboBranch.Visible = false;
            this.cboBranch.Name = "cboBranch";
            // 
            // errBranch
            // 
            this.errBranch.AutoSize = true;
            this.errBranch.Location = new System.Drawing.Point(0, 334);
            this.errBranch.Size = new System.Drawing.Size(20, 17);
            this.errBranch.Tag = "field-error";
            this.errBranch.Text = "";
            this.errBranch.Name = "errBranch";
            // 
            // lblMoveBranch
            // 
            this.lblMoveBranch.AutoSize = true;
            this.lblMoveBranch.Location = new System.Drawing.Point(18, 200);
            this.lblMoveBranch.Size = new System.Drawing.Size(46, 17);
            this.lblMoveBranch.Tag = "field";
            this.lblMoveBranch.Text = "Branch";
            this.lblMoveBranch.Visible = false;
            this.lblMoveBranch.Name = "lblMoveBranch";
            // 
            // cboMoveBranch
            // 
            this.cboMoveBranch.AccessibleDescription = "Picking another branch moves them there at once.";
            this.cboMoveBranch.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboMoveBranch.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboMoveBranch.Location = new System.Drawing.Point(26, 226);
            this.cboMoveBranch.Size = new System.Drawing.Size(388, 25);
            this.cboMoveBranch.Visible = false;
            this.cboMoveBranch.Name = "cboMoveBranch";
            this.cboMoveBranch.SelectionChangeCommitted += new System.EventHandler(this.cboMoveBranch_SelectionChangeCommitted);
            this.cboMoveBranch.KeyDown += new System.Windows.Forms.KeyEventHandler(this.cboMoveBranch_KeyDown);
            // 
            // errMoveBranch
            // 
            this.errMoveBranch.AutoSize = true;
            this.errMoveBranch.Location = new System.Drawing.Point(18, 254);
            this.errMoveBranch.Size = new System.Drawing.Size(20, 17);
            this.errMoveBranch.Tag = "field-error";
            this.errMoveBranch.Text = "";
            this.errMoveBranch.Name = "errMoveBranch";
            // 
            // pnlPassword
            // 
            this.pnlPassword.Controls.Add(this.lblPasswordCaption);
            this.pnlPassword.Controls.Add(this.lblPassword);
            this.pnlPassword.Controls.Add(this.btnCopy);
            this.pnlPassword.Controls.Add(this.lblPasswordHelp);
            this.pnlPassword.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlPassword.Location = new System.Drawing.Point(18, 290);
            this.pnlPassword.Size = new System.Drawing.Size(404, 112);
            this.pnlPassword.Tag = "callout-info";
            this.pnlPassword.Visible = false;
            this.pnlPassword.Name = "pnlPassword";
            // 
            // lblPasswordCaption
            // 
            this.lblPasswordCaption.AutoSize = true;
            this.lblPasswordCaption.Location = new System.Drawing.Point(12, 10);
            this.lblPasswordCaption.Size = new System.Drawing.Size(126, 17);
            this.lblPasswordCaption.Tag = "field";
            this.lblPasswordCaption.Text = "Temporary password";
            this.lblPasswordCaption.Name = "lblPasswordCaption";
            // 
            // lblPassword
            // 
            this.lblPassword.Location = new System.Drawing.Point(12, 34);
            this.lblPassword.Size = new System.Drawing.Size(260, 30);
            this.lblPassword.Tag = "total-value";
            this.lblPassword.Text = "";
            this.lblPassword.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblPassword.Name = "lblPassword";
            // 
            // btnCopy
            // 
            this.btnCopy.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.btnCopy.Location = new System.Drawing.Point(300, 32);
            this.btnCopy.Size = new System.Drawing.Size(90, 32);
            this.btnCopy.Tag = "secondary";
            this.btnCopy.Text = "Copy";
            this.btnCopy.Name = "btnCopy";
            this.btnCopy.Click += new System.EventHandler(this.btnCopy_Click);
            // 
            // lblPasswordHelp
            // 
            this.lblPasswordHelp.Location = new System.Drawing.Point(12, 72);
            this.lblPasswordHelp.Size = new System.Drawing.Size(380, 34);
            this.lblPasswordHelp.Tag = "hint";
            this.lblPasswordHelp.Text = "";
            this.lblPasswordHelp.Name = "lblPasswordHelp";
            // 
            // pnlInfo
            // 
            this.pnlInfo.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlInfo.Location = new System.Drawing.Point(18, 16);
            this.pnlInfo.Size = new System.Drawing.Size(404, 120);
            this.pnlInfo.Tag = "kv";
            this.pnlInfo.Visible = false;
            this.pnlInfo.Name = "pnlInfo";
            // 
            // lblInfoNote
            // 
            this.lblInfoNote.Location = new System.Drawing.Point(18, 150);
            this.lblInfoNote.Size = new System.Drawing.Size(404, 34);
            this.lblInfoNote.Tag = "hint";
            this.lblInfoNote.Text = "";
            this.lblInfoNote.Name = "lblInfoNote";
            // 
            // UserPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "UserPanel";
            this.flpActions.Controls.Add(this.btnDisable);
            this.flpActions.Controls.Add(this.btnEnable);
            this.pnlBody.Controls.Add(this.pnlAdd);
            this.pnlBody.Controls.Add(this.pnlPassword);
            this.pnlBody.Controls.Add(this.pnlInfo);
            this.pnlBody.Controls.Add(this.lblInfoNote);
            this.pnlBody.Controls.Add(this.lblMoveBranch);
            this.pnlBody.Controls.Add(this.cboMoveBranch);
            this.pnlBody.Controls.Add(this.errMoveBranch);
            this.pnlAdd.ResumeLayout(false);
            this.pnlAdd.PerformLayout();
            this.pnlPassword.ResumeLayout(false);
            this.pnlPassword.PerformLayout();
            this.flpRole.ResumeLayout(false);
            this.flpRole.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnDisable;
        private System.Windows.Forms.Button btnEnable;
        private System.Windows.Forms.Panel pnlAdd;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.Label errName;
        private System.Windows.Forms.Label lblUsername;
        private System.Windows.Forms.TextBox txtUsername;
        private System.Windows.Forms.Label lblUsernameHelp;
        private System.Windows.Forms.Label errUsername;
        private System.Windows.Forms.Label lblRole;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpRole;
        private System.Windows.Forms.RadioButton chipStaff;
        private System.Windows.Forms.RadioButton chipManager;
        private System.Windows.Forms.Label lblRoleHelp;
        private System.Windows.Forms.Panel pnlPassword;
        private System.Windows.Forms.Label lblPasswordCaption;
        private System.Windows.Forms.Label lblPassword;
        private System.Windows.Forms.Button btnCopy;
        private System.Windows.Forms.Label lblPasswordHelp;
        private System.Windows.Forms.Panel pnlInfo;
        private System.Windows.Forms.Label lblInfoNote;
        private System.Windows.Forms.Label lblBranch;
        private System.Windows.Forms.ComboBox cboBranch;
        private System.Windows.Forms.Label errBranch;
        private System.Windows.Forms.Label lblMoveBranch;
        private System.Windows.Forms.ComboBox cboMoveBranch;
        private System.Windows.Forms.Label errMoveBranch;
    }
}
