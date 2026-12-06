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
            this.colWhat = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colProblem = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFix = new System.Windows.Forms.DataGridViewButtonColumn();
            this.colDiscard = new System.Windows.Forms.DataGridViewButtonColumn();
            this.lblSecWaiting = new System.Windows.Forms.Label();
            this.dgvWaiting = new System.Windows.Forms.DataGridView();
            this.colSaved = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colWaitingWhat = new System.Windows.Forms.DataGridViewTextBoxColumn();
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
            this.dgvIssues.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colWhat,
            this.colProblem,
            this.colFix,
            this.colDiscard});
            this.dgvIssues.AccessibleDescription = "Nothing to fix. Every record the server checked went in.";
            this.dgvIssues.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvIssues.Location = new System.Drawing.Point(18, 84);
            this.dgvIssues.Size = new System.Drawing.Size(404, 260);
            this.dgvIssues.Name = "dgvIssues";
            this.dgvIssues.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvIssues_CellClick);
            // 
            // colWhat
            // 
            this.colWhat.DataPropertyName = "What";
            this.colWhat.FillWeight = 140F;
            this.colWhat.HeaderText = "Record";
            this.colWhat.MinimumWidth = 60;
            this.colWhat.Name = "colWhat";
            this.colWhat.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colProblem
            // 
            this.colProblem.DataPropertyName = "Problem";
            this.colProblem.FillWeight = 160F;
            this.colProblem.HeaderText = "Reason";
            this.colProblem.MinimumWidth = 60;
            this.colProblem.Name = "colProblem";
            this.colProblem.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colFix
            // 
            this.colFix.DataPropertyName = "Fix";
            this.colFix.FillWeight = 45F;
            this.colFix.MinimumWidth = 70;
            this.colFix.Name = "colFix";
            this.colFix.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colDiscard
            // 
            this.colDiscard.DataPropertyName = "Discard";
            this.colDiscard.FillWeight = 45F;
            this.colDiscard.MinimumWidth = 70;
            this.colDiscard.Name = "colDiscard";
            this.colDiscard.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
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
            this.dgvWaiting.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colSaved,
            this.colWaitingWhat});
            this.dgvWaiting.AccessibleDescription = "Nothing waiting. Everything saved offline is in the cloud.";
            this.dgvWaiting.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvWaiting.Location = new System.Drawing.Point(18, 384);
            this.dgvWaiting.Size = new System.Drawing.Size(404, 180);
            this.dgvWaiting.Name = "dgvWaiting";
            // 
            // colSaved
            // 
            this.colSaved.DataPropertyName = "Saved";
            this.colSaved.FillWeight = 70F;
            this.colSaved.HeaderText = "Saved";
            this.colSaved.MinimumWidth = 60;
            this.colSaved.Name = "colSaved";
            this.colSaved.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colWaitingWhat
            // 
            this.colWaitingWhat.DataPropertyName = "What";
            this.colWaitingWhat.FillWeight = 200F;
            this.colWaitingWhat.HeaderText = "Record";
            this.colWaitingWhat.MinimumWidth = 60;
            this.colWaitingWhat.Name = "colWaitingWhat";
            this.colWaitingWhat.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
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
        private System.Windows.Forms.DataGridViewTextBoxColumn colWhat;
        private System.Windows.Forms.DataGridViewTextBoxColumn colProblem;
        private System.Windows.Forms.DataGridViewButtonColumn colFix;
        private System.Windows.Forms.DataGridViewButtonColumn colDiscard;
        private System.Windows.Forms.Label lblSecWaiting;
        private System.Windows.Forms.DataGridView dgvWaiting;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSaved;
        private System.Windows.Forms.DataGridViewTextBoxColumn colWaitingWhat;
    }
}
