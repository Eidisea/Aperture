namespace Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard
{
    partial class GraphDetailPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.btnLogAction = new System.Windows.Forms.Button();
            this.btnFullList = new System.Windows.Forms.Button();
            this.lblSecSource = new System.Windows.Forms.Label();
            this.lblSource = new System.Windows.Forms.Label();
            this.lblSecRecords = new System.Windows.Forms.Label();
            this.lblCount = new System.Windows.Forms.Label();
            this.dgvRecords = new System.Windows.Forms.DataGridView();
            this.flpPager = new Aperture_CRM.Views.Shared.Components.Pager();
            this.lblSecSuggest = new System.Windows.Forms.Label();
            this.lblInsight = new System.Windows.Forms.Label();
            this.lblSuggestions = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.dgvRecords)).BeginInit();
            this.SuspendLayout();
            // 
            // btnLogAction
            // 
            this.btnLogAction.Location = new System.Drawing.Point(0, 0);
            this.btnLogAction.Size = new System.Drawing.Size(180, 32);
            this.btnLogAction.Tag = "secondary";
            this.btnLogAction.Text = "Log retention action";
            this.btnLogAction.Name = "btnLogAction";
            this.btnLogAction.Click += new System.EventHandler(this.btnLogAction_Click);
            // 
            // btnFullList
            // 
            this.btnFullList.Location = new System.Drawing.Point(0, 0);
            this.btnFullList.Size = new System.Drawing.Size(130, 32);
            this.btnFullList.Tag = "ghost";
            this.btnFullList.Text = "Open full list";
            this.btnFullList.Name = "btnFullList";
            this.btnFullList.Click += new System.EventHandler(this.btnFullList_Click);
            // 
            // lblSecSource
            // 
            this.lblSecSource.AutoSize = true;
            this.lblSecSource.Location = new System.Drawing.Point(18, 16);
            this.lblSecSource.Size = new System.Drawing.Size(147, 17);
            this.lblSecSource.Tag = "section-label";
            this.lblSecSource.Text = "Where this comes from";
            this.lblSecSource.Name = "lblSecSource";
            // 
            // lblSource
            // 
            this.lblSource.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblSource.Location = new System.Drawing.Point(18, 38);
            this.lblSource.Size = new System.Drawing.Size(524, 50);
            this.lblSource.Text = "";
            this.lblSource.Name = "lblSource";
            // 
            // lblSecRecords
            // 
            this.lblSecRecords.AutoSize = true;
            this.lblSecRecords.Location = new System.Drawing.Point(18, 100);
            this.lblSecRecords.Size = new System.Drawing.Size(133, 17);
            this.lblSecRecords.Tag = "section-label";
            this.lblSecRecords.Text = "The records counted";
            this.lblSecRecords.Name = "lblSecRecords";
            // 
            // lblCount
            // 
            this.lblCount.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.lblCount.Location = new System.Drawing.Point(262, 98);
            this.lblCount.Size = new System.Drawing.Size(280, 20);
            this.lblCount.Tag = "hint";
            this.lblCount.Text = "";
            this.lblCount.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.lblCount.Name = "lblCount";
            // 
            // dgvRecords
            // 
            this.dgvRecords.AccessibleDescription = "No records behind this part of the graph.";
            this.dgvRecords.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvRecords.Location = new System.Drawing.Point(18, 124);
            this.dgvRecords.Size = new System.Drawing.Size(524, 396);
            this.dgvRecords.Name = "dgvRecords";
            this.dgvRecords.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvRecords_CellClick);
            // 
            // flpPager
            // 
            this.flpPager.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.flpPager.Location = new System.Drawing.Point(18, 522);
            this.flpPager.Size = new System.Drawing.Size(524, 44);
            this.flpPager.Tag = "pager";
            this.flpPager.Name = "flpPager";
            // 
            // lblSecSuggest
            // 
            this.lblSecSuggest.AutoSize = true;
            this.lblSecSuggest.Location = new System.Drawing.Point(18, 580);
            this.lblSecSuggest.Size = new System.Drawing.Size(126, 17);
            this.lblSecSuggest.Tag = "section-label";
            this.lblSecSuggest.Text = "What this suggests";
            this.lblSecSuggest.Name = "lblSecSuggest";
            // 
            // lblInsight
            // 
            this.lblInsight.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblInsight.Location = new System.Drawing.Point(18, 602);
            this.lblInsight.Size = new System.Drawing.Size(524, 36);
            this.lblInsight.Text = "";
            this.lblInsight.Name = "lblInsight";
            // 
            // lblSuggestions
            // 
            this.lblSuggestions.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblSuggestions.Location = new System.Drawing.Point(18, 644);
            this.lblSuggestions.Size = new System.Drawing.Size(524, 60);
            this.lblSuggestions.Tag = "hint";
            this.lblSuggestions.Text = "";
            this.lblSuggestions.Name = "lblSuggestions";
            // 
            // GraphDetailPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "GraphDetailPanel";
            this.Size = new System.Drawing.Size(560, 640);
            this.flpActions.Controls.Add(this.btnLogAction);
            this.flpActions.Controls.Add(this.btnFullList);
            this.pnlBody.Controls.Add(this.lblSecSource);
            this.pnlBody.Controls.Add(this.lblSource);
            this.pnlBody.Controls.Add(this.lblSecRecords);
            this.pnlBody.Controls.Add(this.lblCount);
            this.pnlBody.Controls.Add(this.dgvRecords);
            this.pnlBody.Controls.Add(this.flpPager);
            this.pnlBody.Controls.Add(this.lblSecSuggest);
            this.pnlBody.Controls.Add(this.lblInsight);
            this.pnlBody.Controls.Add(this.lblSuggestions);
            ((System.ComponentModel.ISupportInitialize)(this.dgvRecords)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnLogAction;
        private System.Windows.Forms.Button btnFullList;
        private System.Windows.Forms.Label lblSecSource;
        private System.Windows.Forms.Label lblSource;
        private System.Windows.Forms.Label lblSecRecords;
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.DataGridView dgvRecords;
        private Aperture_CRM.Views.Shared.Components.Pager flpPager;
        private System.Windows.Forms.Label lblSecSuggest;
        private System.Windows.Forms.Label lblInsight;
        private System.Windows.Forms.Label lblSuggestions;
    }
}
