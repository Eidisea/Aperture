namespace Aperture_CRM.Views.Shared.Dialogs
{
    partial class ConfirmDialog
    {
        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblText = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // lblText
            // 
            this.lblText.Location = new System.Drawing.Point(24, 8);
            this.lblText.Size = new System.Drawing.Size(472, 60);
            this.lblText.Text = "";
            this.lblText.Name = "lblText";
            // 
            // ConfirmDialog
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(520, 220);
            this.Name = "ConfirmDialog";
            this.pnlFields.Controls.Add(this.lblText);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblText;
    }
}
