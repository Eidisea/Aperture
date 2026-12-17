namespace Aperture_CRM.Views.Shared.CustomerManagement.ManageItemAvailability
{
    partial class ItemPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.btnCount = new System.Windows.Forms.Button();
            this.pnlSummary = new System.Windows.Forms.Panel();
            this.pnlCallout = new System.Windows.Forms.Panel();
            this.lblCallout = new System.Windows.Forms.Label();
            this.lblSecWaitlist = new System.Windows.Forms.Label();
            this.pnlWaitlist = new System.Windows.Forms.Panel();
            this.lblSecHistory = new System.Windows.Forms.Label();
            this.pnlHistory = new System.Windows.Forms.Panel();
            this.lblHistoryMore = new System.Windows.Forms.Label();
            this.pnlCallout.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnCount
            // 
            this.btnCount.Location = new System.Drawing.Point(0, 0);
            this.btnCount.Size = new System.Drawing.Size(120, 32);
            this.btnCount.Tag = "secondary";
            this.btnCount.Text = "Count stock";
            this.btnCount.Name = "btnCount";
            this.btnCount.Click += new System.EventHandler(this.btnCount_Click);
            // 
            // pnlSummary
            // 
            this.pnlSummary.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlSummary.Location = new System.Drawing.Point(18, 16);
            this.pnlSummary.Size = new System.Drawing.Size(404, 54);
            this.pnlSummary.Tag = "summary";
            this.pnlSummary.Name = "pnlSummary";
            // 
            // pnlCallout
            // 
            this.pnlCallout.Controls.Add(this.lblCallout);
            this.pnlCallout.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlCallout.Location = new System.Drawing.Point(18, 82);
            this.pnlCallout.Size = new System.Drawing.Size(404, 40);
            this.pnlCallout.Tag = "callout";
            this.pnlCallout.Visible = false;
            this.pnlCallout.Name = "pnlCallout";
            // 
            // lblCallout
            // 
            this.lblCallout.Location = new System.Drawing.Point(10, 4);
            this.lblCallout.Size = new System.Drawing.Size(384, 32);
            this.lblCallout.Text = "";
            this.lblCallout.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblCallout.Name = "lblCallout";
            // 
            // lblSecWaitlist
            // 
            this.lblSecWaitlist.AutoSize = true;
            this.lblSecWaitlist.Location = new System.Drawing.Point(18, 134);
            this.lblSecWaitlist.Size = new System.Drawing.Size(56, 17);
            this.lblSecWaitlist.Tag = "section-label";
            this.lblSecWaitlist.Text = "Waitlist";
            this.lblSecWaitlist.Name = "lblSecWaitlist";
            // 
            // pnlWaitlist
            // 
            this.pnlWaitlist.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlWaitlist.Location = new System.Drawing.Point(18, 156);
            this.pnlWaitlist.Size = new System.Drawing.Size(404, 82);
            this.pnlWaitlist.Tag = "timeline";
            this.pnlWaitlist.Name = "pnlWaitlist";
            // 
            // lblSecHistory
            // 
            this.lblSecHistory.AutoSize = true;
            this.lblSecHistory.Location = new System.Drawing.Point(18, 250);
            this.lblSecHistory.Size = new System.Drawing.Size(91, 17);
            this.lblSecHistory.Tag = "section-label";
            this.lblSecHistory.Text = "Stock history";
            this.lblSecHistory.Name = "lblSecHistory";
            // 
            // pnlHistory
            // 
            this.pnlHistory.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlHistory.Location = new System.Drawing.Point(18, 272);
            this.pnlHistory.Size = new System.Drawing.Size(404, 54);
            this.pnlHistory.Tag = "timeline";
            this.pnlHistory.Name = "pnlHistory";
            // 
            // lblHistoryMore
            // 
            this.lblHistoryMore.Location = new System.Drawing.Point(18, 334);
            this.lblHistoryMore.Size = new System.Drawing.Size(404, 17);
            this.lblHistoryMore.Tag = "hint";
            this.lblHistoryMore.Text = "";
            this.lblHistoryMore.Name = "lblHistoryMore";
            // 
            // ItemPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "ItemPanel";
            this.flpActions.Controls.Add(this.btnCount);
            this.pnlBody.Controls.Add(this.pnlSummary);
            this.pnlBody.Controls.Add(this.pnlCallout);
            this.pnlBody.Controls.Add(this.lblSecWaitlist);
            this.pnlBody.Controls.Add(this.pnlWaitlist);
            this.pnlBody.Controls.Add(this.lblSecHistory);
            this.pnlBody.Controls.Add(this.pnlHistory);
            this.pnlBody.Controls.Add(this.lblHistoryMore);
            this.pnlCallout.ResumeLayout(false);
            this.pnlCallout.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnCount;
        private System.Windows.Forms.Panel pnlSummary;
        private System.Windows.Forms.Panel pnlCallout;
        private System.Windows.Forms.Label lblCallout;
        private System.Windows.Forms.Label lblSecWaitlist;
        private System.Windows.Forms.Panel pnlWaitlist;
        private System.Windows.Forms.Label lblSecHistory;
        private System.Windows.Forms.Panel pnlHistory;
        private System.Windows.Forms.Label lblHistoryMore;
    }
}
