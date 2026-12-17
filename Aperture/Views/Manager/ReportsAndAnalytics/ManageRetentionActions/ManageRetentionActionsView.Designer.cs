namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    partial class ManageRetentionActionsView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.tabRetention = new Aperture_CRM.Views.Shared.Components.TabStrip();
            this.tabAtRisk = new System.Windows.Forms.TabPage();
            this.listRisk = new Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions.RiskListView();
            this.tabActions = new System.Windows.Forms.TabPage();
            this.listActions = new Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions.ActionsListView();
            this.tabRetention.SuspendLayout();
            this.tabAtRisk.SuspendLayout();
            this.tabActions.SuspendLayout();
            this.SuspendLayout();
            // 
            // tabRetention
            // 
            this.tabRetention.Controls.Add(this.tabAtRisk);
            this.tabRetention.Controls.Add(this.tabActions);
            this.tabRetention.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabRetention.Location = new System.Drawing.Point(20, 76);
            this.tabRetention.Size = new System.Drawing.Size(860, 504);
            this.tabRetention.Name = "tabRetention";
            this.tabRetention.SelectedIndexChanged += new System.EventHandler(this.tabRetention_SelectedIndexChanged);
            // 
            // tabAtRisk
            // 
            this.tabAtRisk.Controls.Add(this.listRisk);
            this.tabAtRisk.Location = new System.Drawing.Point(4, 26);
            this.tabAtRisk.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.tabAtRisk.Size = new System.Drawing.Size(852, 474);
            this.tabAtRisk.Text = "At risk";
            this.tabAtRisk.Name = "tabAtRisk";
            // 
            // listRisk
            // 
            this.listRisk.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listRisk.Location = new System.Drawing.Point(0, 12);
            this.listRisk.Size = new System.Drawing.Size(852, 462);
            this.listRisk.Name = "listRisk";
            // 
            // tabActions
            // 
            this.tabActions.Controls.Add(this.listActions);
            this.tabActions.Location = new System.Drawing.Point(4, 26);
            this.tabActions.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.tabActions.Size = new System.Drawing.Size(852, 474);
            this.tabActions.Text = "Actions";
            this.tabActions.Name = "tabActions";
            // 
            // listActions
            // 
            this.listActions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listActions.Location = new System.Drawing.Point(0, 12);
            this.listActions.Size = new System.Drawing.Size(852, 462);
            this.listActions.Name = "listActions";
            // 
            // ManageRetentionActionsView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.lblTitle.Text = "Retention";
            this.lblSubtitle.Text = "Customers we may be losing, and what we did about it";
            this.Name = "ManageRetentionActionsView";
            this.Size = new System.Drawing.Size(1040, 600);
            this.Controls.Add(this.tabRetention);
            this.tabRetention.ResumeLayout(false);
            this.tabAtRisk.ResumeLayout(false);
            this.tabAtRisk.PerformLayout();
            this.tabActions.ResumeLayout(false);
            this.tabActions.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private Aperture_CRM.Views.Shared.Components.TabStrip tabRetention;
        private System.Windows.Forms.TabPage tabAtRisk;
        private Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions.RiskListView listRisk;
        private System.Windows.Forms.TabPage tabActions;
        private Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions.ActionsListView listActions;
    }
}
