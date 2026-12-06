namespace Aperture_CRM.Views.Shared.Components
{
    partial class NewContactBox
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

        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.lblNewContact = new System.Windows.Forms.Label();
            this.lblNewName = new System.Windows.Forms.Label();
            this.txtNewName = new System.Windows.Forms.TextBox();
            this.lblNewMobile = new System.Windows.Forms.Label();
            this.txtNewMobile = new System.Windows.Forms.TextBox();
            this.btnNewSave = new System.Windows.Forms.Button();
            this.btnNewCancel = new System.Windows.Forms.Button();
            this.errNewContact = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // lblNewContact
            // 
            this.lblNewContact.AutoSize = true;
            this.lblNewContact.Location = new System.Drawing.Point(14, 10);
            this.lblNewContact.Size = new System.Drawing.Size(77, 17);
            this.lblNewContact.Tag = "section-label";
            this.lblNewContact.Text = "New contact";
            this.lblNewContact.Name = "lblNewContact";
            // 
            // lblNewName
            // 
            this.lblNewName.AutoSize = true;
            this.lblNewName.Location = new System.Drawing.Point(14, 30);
            this.lblNewName.Size = new System.Drawing.Size(63, 17);
            this.lblNewName.Tag = "field";
            this.lblNewName.Text = "Full name";
            this.lblNewName.Name = "lblNewName";
            // 
            // txtNewName
            // 
            this.txtNewName.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtNewName.Location = new System.Drawing.Point(22, 54);
            this.txtNewName.MaxLength = 200;
            this.txtNewName.Size = new System.Drawing.Size(360, 25);
            this.txtNewName.Name = "txtNewName";
            // 
            // lblNewMobile
            // 
            this.lblNewMobile.AutoSize = true;
            this.lblNewMobile.Location = new System.Drawing.Point(14, 84);
            this.lblNewMobile.Size = new System.Drawing.Size(91, 17);
            this.lblNewMobile.Tag = "field";
            this.lblNewMobile.Text = "Mobile number";
            this.lblNewMobile.Name = "lblNewMobile";
            // 
            // txtNewMobile
            // 
            this.txtNewMobile.AccessibleDescription = "0917 555 0142";
            this.txtNewMobile.Location = new System.Drawing.Point(22, 108);
            this.txtNewMobile.MaxLength = 20;
            this.txtNewMobile.Size = new System.Drawing.Size(180, 25);
            this.txtNewMobile.Name = "txtNewMobile";
            // 
            // btnNewSave
            // 
            this.btnNewSave.Location = new System.Drawing.Point(218, 102);
            this.btnNewSave.Size = new System.Drawing.Size(104, 32);
            this.btnNewSave.Tag = "secondary";
            this.btnNewSave.Text = "Save contact";
            this.btnNewSave.Name = "btnNewSave";
            this.btnNewSave.Click += new System.EventHandler(this.btnNewSave_Click);
            // 
            // btnNewCancel
            // 
            this.btnNewCancel.Location = new System.Drawing.Point(324, 102);
            this.btnNewCancel.Size = new System.Drawing.Size(66, 32);
            this.btnNewCancel.Tag = "ghost";
            this.btnNewCancel.Text = "Cancel";
            this.btnNewCancel.Name = "btnNewCancel";
            this.btnNewCancel.Click += new System.EventHandler(this.btnNewCancel_Click);
            // 
            // errNewContact
            // 
            this.errNewContact.AutoSize = true;
            this.errNewContact.Location = new System.Drawing.Point(14, 136);
            this.errNewContact.Size = new System.Drawing.Size(20, 17);
            this.errNewContact.Tag = "field-error";
            this.errNewContact.Text = "";
            this.errNewContact.Name = "errNewContact";
            // 
            // NewContactBox
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "NewContactBox";
            this.Size = new System.Drawing.Size(404, 158);
            this.Tag = "card";
            this.Controls.Add(this.lblNewContact);
            this.Controls.Add(this.lblNewName);
            this.Controls.Add(this.txtNewName);
            this.Controls.Add(this.lblNewMobile);
            this.Controls.Add(this.txtNewMobile);
            this.Controls.Add(this.btnNewSave);
            this.Controls.Add(this.btnNewCancel);
            this.Controls.Add(this.errNewContact);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblNewContact;
        private System.Windows.Forms.Label lblNewName;
        private System.Windows.Forms.TextBox txtNewName;
        private System.Windows.Forms.Label lblNewMobile;
        private System.Windows.Forms.TextBox txtNewMobile;
        private System.Windows.Forms.Button btnNewSave;
        private System.Windows.Forms.Button btnNewCancel;
        private System.Windows.Forms.Label errNewContact;
    }
}
