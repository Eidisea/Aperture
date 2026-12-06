namespace Aperture_CRM.Views.Shared
{
    partial class PlatformPlaceholderView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.pnlInfo = new System.Windows.Forms.Panel();
            this.lblInfo = new System.Windows.Forms.Label();
            this.pnlInfo.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlInfo
            // 
            this.pnlInfo.Controls.Add(this.lblInfo);
            this.pnlInfo.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlInfo.Location = new System.Drawing.Point(20, 76);
            this.pnlInfo.Size = new System.Drawing.Size(860, 120);
            this.pnlInfo.Tag = "card";
            this.pnlInfo.Name = "pnlInfo";
            // 
            // lblInfo
            // 
            this.lblInfo.Location = new System.Drawing.Point(16, 16);
            this.lblInfo.Size = new System.Drawing.Size(820, 60);
            this.lblInfo.Text = "Signed in as the Super Admin. Company onboarding, suspension and the master dashboard are built in the Final Lab (Tasks 22 and 23).";
            this.lblInfo.Name = "lblInfo";
            // 
            // PlatformPlaceholderView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.lblTitle.Text = "Platform";
            this.lblSubtitle.Text = "Companies, subscriptions and the master dashboard arrive in the Final Lab.";
            this.Name = "PlatformPlaceholderView";
            this.Size = new System.Drawing.Size(900, 600);
            this.Controls.Add(this.pnlInfo);
            this.pnlInfo.ResumeLayout(false);
            this.pnlInfo.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Panel pnlInfo;
        private System.Windows.Forms.Label lblInfo;
    }
}
