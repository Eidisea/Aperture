namespace Aperture_CRM.Views.Shared
{
    partial class SyncIssuesPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.lblSummary = new System.Windows.Forms.Label();
            this.lblSecIssues = new System.Windows.Forms.Label();
            this.dgvIssues = new System.Windows.Forms.DataGridView();
            this.lblSecWaiting = new System.Windows.Forms.Label();
            this.dgvWaiting = new System.Windows.Forms.DataGridView();
            ((System.ComponentModel.ISupportInitialize)(this.dgvIssues)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvWaiting)).BeginInit();
            this.SuspendLayout();
            // 
            // lblSummary
            // 
            this.lblSummary.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblSummary.Location = new System.Drawing.Point(18, 16);
            this.lblSummary.Size = new System.Drawing.Size(404, 34);
            this.lblSummary.Tag = "hint";
            this.lblSummary.Text = "";
            this.lblSummary.Name = "lblSummary";
            // 
            // lblSecIssues
            // 
            this.lblSecIssues.AutoSize = true;
            this.lblSecIssues.Location = new System.Drawing.Point(18, 60);
            this.lblSecIssues.Size = new System.Drawing.Size(140, 17);
            this.lblSecIssues.Tag = "section-label";
            this.lblSecIssues.Text = "Needs your attention";
            this.lblSecIssues.Name = "lblSecIssues";
            // 
            // dgvIssues
            // 
            this.dgvIssues.AccessibleDescription = "Nothing to fix. Every record the server checked went in.";
            this.dgvIssues.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvIssues.Location = new System.Drawing.Point(18, 84);
            this.dgvIssues.Size = new System.Drawing.Size(404, 260);
            this.dgvIssues.Name = "dgvIssues";
            this.dgvIssues.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvIssues_CellClick);
            // 
            // lblSecWaiting
            // 
            this.lblSecWaiting.AutoSize = true;
            this.lblSecWaiting.Location = new System.Drawing.Point(18, 360);
            this.lblSecWaiting.Size = new System.Drawing.Size(119, 17);
            this.lblSecWaiting.Tag = "section-label";
            this.lblSecWaiting.Text = "Waiting to upload";
            this.lblSecWaiting.Name = "lblSecWaiting";
            // 
            // dgvWaiting
            // 
            this.dgvWaiting.AccessibleDescription = "Nothing waiting. Everything saved offline is in the cloud.";
            this.dgvWaiting.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvWaiting.Location = new System.Drawing.Point(18, 384);
            this.dgvWaiting.Size = new System.Drawing.Size(404, 180);
            this.dgvWaiting.Name = "dgvWaiting";
            // 
            // SyncIssuesPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "SyncIssuesPanel";
            this.pnlBody.Controls.Add(this.lblSummary);
            this.pnlBody.Controls.Add(this.lblSecIssues);
            this.pnlBody.Controls.Add(this.dgvIssues);
            this.pnlBody.Controls.Add(this.lblSecWaiting);
            this.pnlBody.Controls.Add(this.dgvWaiting);
            ((System.ComponentModel.ISupportInitialize)(this.dgvIssues)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvWaiting)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblSummary;
        private System.Windows.Forms.Label lblSecIssues;
        private System.Windows.Forms.DataGridView dgvIssues;
        private System.Windows.Forms.Label lblSecWaiting;
        private System.Windows.Forms.DataGridView dgvWaiting;
    }
}
