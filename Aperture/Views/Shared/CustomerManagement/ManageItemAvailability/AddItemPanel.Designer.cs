using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared.CustomerManagement.ManageItemAvailability
{
    partial class AddItemPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.lblName = new System.Windows.Forms.Label();
            this.txtName = new System.Windows.Forms.TextBox();
            this.errName = new System.Windows.Forms.Label();
            this.lblCategory = new System.Windows.Forms.Label();
            this.cboCategory = new System.Windows.Forms.ComboBox();
            this.errCategory = new System.Windows.Forms.Label();
            this.pnlStart = new System.Windows.Forms.Panel();
            this.lblStart = new System.Windows.Forms.Label();
            this.nudStart = new System.Windows.Forms.NumericUpDown();
            this.lblStartHelp = new System.Windows.Forms.Label();
            this.pnlServiceNote = new System.Windows.Forms.Panel();
            this.lblServiceNote = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.nudStart)).BeginInit();
            this.pnlStart.SuspendLayout();
            this.pnlServiceNote.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblName
            // 
            this.lblName.AutoSize = true;
            this.lblName.Location = new System.Drawing.Point(18, 16);
            this.lblName.Size = new System.Drawing.Size(28, 17);
            this.lblName.Tag = "field";
            this.lblName.Text = "Name";
            this.lblName.Name = "lblName";
            // 
            // txtName
            // 
            this.txtName.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtName.Location = new System.Drawing.Point(22, 42);
            this.txtName.MaxLength = 200;
            this.txtName.Size = new System.Drawing.Size(396, 25);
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
            // lblCategory
            // 
            this.lblCategory.AutoSize = true;
            this.lblCategory.Location = new System.Drawing.Point(18, 92);
            this.lblCategory.Size = new System.Drawing.Size(56, 17);
            this.lblCategory.Tag = "field";
            this.lblCategory.Text = "Category";
            this.lblCategory.Name = "lblCategory";
            // 
            // cboCategory
            // 
            this.cboCategory.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboCategory.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboCategory.Location = new System.Drawing.Point(18, 116);
            this.cboCategory.Size = new System.Drawing.Size(404, 25);
            this.cboCategory.Name = "cboCategory";
            this.cboCategory.SelectionChangeCommitted += new System.EventHandler(this.cboCategory_SelectionChangeCommitted);
            // 
            // errCategory
            // 
            this.errCategory.AutoSize = true;
            this.errCategory.Location = new System.Drawing.Point(18, 146);
            this.errCategory.Size = new System.Drawing.Size(20, 17);
            this.errCategory.Tag = "field-error";
            this.errCategory.Text = "";
            this.errCategory.Name = "errCategory";
            // 
            // pnlStart
            // 
            this.pnlStart.Controls.Add(this.lblStart);
            this.pnlStart.Controls.Add(this.nudStart);
            this.pnlStart.Controls.Add(this.lblStartHelp);
            this.pnlStart.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlStart.Location = new System.Drawing.Point(18, 168);
            this.pnlStart.Size = new System.Drawing.Size(404, 90);
            this.pnlStart.Name = "pnlStart";
            // 
            // lblStart
            // 
            this.lblStart.AutoSize = true;
            this.lblStart.Location = new System.Drawing.Point(0, 0);
            this.lblStart.Size = new System.Drawing.Size(98, 17);
            this.lblStart.Tag = "field";
            this.lblStart.Text = "Starting count";
            this.lblStart.Name = "lblStart";
            // 
            // nudStart
            // 
            this.nudStart.Location = new System.Drawing.Point(0, 24);
            this.nudStart.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            this.nudStart.Size = new System.Drawing.Size(140, 25);
            this.nudStart.Name = "nudStart";
            // 
            // lblStartHelp
            // 
            this.lblStartHelp.Location = new System.Drawing.Point(0, 56);
            this.lblStartHelp.Size = new System.Drawing.Size(404, 17);
            this.lblStartHelp.Tag = "hint";
            this.lblStartHelp.Text = "What is on the shelf now. You can count it again any time.";
            this.lblStartHelp.Name = "lblStartHelp";
            // 
            // pnlServiceNote
            // 
            this.pnlServiceNote.Controls.Add(this.lblServiceNote);
            this.pnlServiceNote.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlServiceNote.Location = new System.Drawing.Point(18, 168);
            this.pnlServiceNote.Size = new System.Drawing.Size(404, 40);
            this.pnlServiceNote.Tag = "callout-info";
            this.pnlServiceNote.Visible = false;
            this.pnlServiceNote.Name = "pnlServiceNote";
            // 
            // lblServiceNote
            // 
            this.lblServiceNote.Location = new System.Drawing.Point(10, 4);
            this.lblServiceNote.Size = new System.Drawing.Size(384, 32);
            this.lblServiceNote.Text = "A service has no stock. It shows in the sale and inquiry pickers, not in this list.";
            this.lblServiceNote.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblServiceNote.Name = "lblServiceNote";
            // 
            // AddItemPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "AddItemPanel";
            this.pnlBody.Controls.Add(this.lblName);
            this.pnlBody.Controls.Add(this.txtName);
            this.pnlBody.Controls.Add(this.errName);
            this.pnlBody.Controls.Add(this.lblCategory);
            this.pnlBody.Controls.Add(this.cboCategory);
            this.pnlBody.Controls.Add(this.errCategory);
            this.pnlBody.Controls.Add(this.pnlStart);
            this.pnlBody.Controls.Add(this.pnlServiceNote);
            ((System.ComponentModel.ISupportInitialize)(this.nudStart)).EndInit();
            this.pnlStart.ResumeLayout(false);
            this.pnlStart.PerformLayout();
            this.pnlServiceNote.ResumeLayout(false);
            this.pnlServiceNote.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.Label errName;
        private System.Windows.Forms.Label lblCategory;
        private System.Windows.Forms.ComboBox cboCategory;
        private System.Windows.Forms.Label errCategory;
        private System.Windows.Forms.Panel pnlStart;
        private System.Windows.Forms.Label lblStart;
        private System.Windows.Forms.NumericUpDown nudStart;
        private System.Windows.Forms.Label lblStartHelp;
        private System.Windows.Forms.Panel pnlServiceNote;
        private System.Windows.Forms.Label lblServiceNote;
    }
}
