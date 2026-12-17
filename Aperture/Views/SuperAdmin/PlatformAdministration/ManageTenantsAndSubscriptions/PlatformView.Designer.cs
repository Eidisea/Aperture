using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard;
namespace Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions
{
    partial class PlatformView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.btnOnboard = new System.Windows.Forms.Button();
            this.tabPlatform = new Aperture_CRM.Views.Shared.Components.TabStrip();
            this.tabOverview = new System.Windows.Forms.TabPage();
            this.viewOverview = new Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard.PlatformOverviewView();
            this.tabTenants = new System.Windows.Forms.TabPage();
            this.listTenants = new Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions.TenantsListView();
            this.tabPlatform.SuspendLayout();
            this.tabOverview.SuspendLayout();
            this.tabTenants.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnOnboard
            // 
            this.btnOnboard.Size = new System.Drawing.Size(140, 36);
            this.btnOnboard.Tag = "primary";
            this.btnOnboard.Text = "Onboard tenant";
            this.btnOnboard.Name = "btnOnboard";
            this.btnOnboard.Click += new System.EventHandler(this.btnOnboard_Click);
            // 
            // tabPlatform
            // 
            this.tabPlatform.Controls.Add(this.tabOverview);
            this.tabPlatform.Controls.Add(this.tabTenants);
            this.tabPlatform.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabPlatform.Location = new System.Drawing.Point(20, 76);
            this.tabPlatform.Size = new System.Drawing.Size(860, 504);
            this.tabPlatform.Name = "tabPlatform";
            // 
            // tabOverview
            // 
            this.tabOverview.Controls.Add(this.viewOverview);
            this.tabOverview.Location = new System.Drawing.Point(4, 26);
            this.tabOverview.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.tabOverview.Size = new System.Drawing.Size(852, 474);
            this.tabOverview.Text = "Overview";
            this.tabOverview.Name = "tabOverview";
            // 
            // viewOverview
            // 
            this.viewOverview.Dock = System.Windows.Forms.DockStyle.Fill;
            this.viewOverview.Location = new System.Drawing.Point(0, 12);
            this.viewOverview.Size = new System.Drawing.Size(852, 462);
            this.viewOverview.Name = "viewOverview";
            // 
            // tabTenants
            // 
            this.tabTenants.Controls.Add(this.listTenants);
            this.tabTenants.Location = new System.Drawing.Point(4, 26);
            this.tabTenants.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.tabTenants.Size = new System.Drawing.Size(852, 474);
            this.tabTenants.Text = "Tenants & Subscriptions";
            this.tabTenants.Name = "tabTenants";
            // 
            // listTenants
            // 
            this.listTenants.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listTenants.Location = new System.Drawing.Point(0, 12);
            this.listTenants.Size = new System.Drawing.Size(852, 462);
            this.listTenants.Name = "listTenants";
            // 
            // PlatformView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.lblTitle.Text = "Platform";
            this.lblSubtitle.Text = "Every store on Aperture: what they pay, and until when";
            this.Name = "PlatformView";
            this.Size = new System.Drawing.Size(1040, 600);
            this.Controls.Add(this.tabPlatform);
            this.flpActions.Controls.Add(this.btnOnboard);
            this.tabPlatform.ResumeLayout(false);
            this.tabOverview.ResumeLayout(false);
            this.tabOverview.PerformLayout();
            this.tabTenants.ResumeLayout(false);
            this.tabTenants.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnOnboard;
        private Aperture_CRM.Views.Shared.Components.TabStrip tabPlatform;
        private System.Windows.Forms.TabPage tabOverview;
        private Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard.PlatformOverviewView viewOverview;
        private System.Windows.Forms.TabPage tabTenants;
        private Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions.TenantsListView listTenants;
    }
}
