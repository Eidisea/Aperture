namespace Aperture_CRM.Views.Record_Customer_Transaction
{
    partial class VoidSaleDialog
    {
        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblReason = new System.Windows.Forms.Label();
            this.txtReason = new System.Windows.Forms.TextBox();
            this.errReason = new System.Windows.Forms.Label();
            this.lblHelp = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // lblReason
            // 
            this.lblReason.AutoSize = true;
            this.lblReason.Location = new System.Drawing.Point(24, 8);
            this.lblReason.Size = new System.Drawing.Size(42, 17);
            this.lblReason.Tag = "field";
            this.lblReason.Text = "Reason";
            this.lblReason.Name = "lblReason";
            // 
            // txtReason
            // 
            this.txtReason.Location = new System.Drawing.Point(28, 36);
            this.txtReason.MaxLength = 200;
            this.txtReason.Multiline = true;
            this.txtReason.Size = new System.Drawing.Size(464, 54);
            this.txtReason.Name = "txtReason";
            // 
            // errReason
            // 
            this.errReason.AutoSize = true;
            this.errReason.Location = new System.Drawing.Point(24, 98);
            this.errReason.Size = new System.Drawing.Size(20, 17);
            this.errReason.Tag = "field-error";
            this.errReason.Text = "";
            this.errReason.Name = "errReason";
            // 
            // lblHelp
            // 
            this.lblHelp.Location = new System.Drawing.Point(24, 118);
            this.lblHelp.Size = new System.Drawing.Size(472, 17);
            this.lblHelp.Tag = "hint";
            this.lblHelp.Text = "Stock for these items is returned. This can't be undone.";
            this.lblHelp.Name = "lblHelp";
            // 
            // VoidSaleDialog
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(520, 300);
            this.btnSave.Text = "Void sale";
            this.btnSave.Tag = "danger";
            this.btnCancel.Text = "Keep sale";
            this.lblTitle.Text = "Void this sale?";
            this.lblSubtitle.Text = "Sales are never edited. A mistake is voided and recorded again.";
            this.Name = "VoidSaleDialog";
            this.pnlFields.Controls.Add(this.lblReason);
            this.pnlFields.Controls.Add(this.txtReason);
            this.pnlFields.Controls.Add(this.errReason);
            this.pnlFields.Controls.Add(this.lblHelp);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblReason;
        private System.Windows.Forms.TextBox txtReason;
        private System.Windows.Forms.Label errReason;
        private System.Windows.Forms.Label lblHelp;
    }
}
