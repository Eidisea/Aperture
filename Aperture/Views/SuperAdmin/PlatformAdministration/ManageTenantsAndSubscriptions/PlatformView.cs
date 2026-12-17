using System;
using System.Threading.Tasks;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard;

namespace Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions
{
    /// <summary>
    /// Platform (Super Admin; FRONTEND-HANDOFF §6.1 item 2): two tabs under one header. Overview (UC-10) shows the numbers;
    /// its tiles and plan rows open Tenants &amp; Subscriptions (UC-09) already filtered. A store opens in a slide-in panel;
    /// Onboard tenant opens the Mode B onboarding panel.
    /// </summary>
    public partial class PlatformView : ViewBase
    {
        public PlatformView()
        {
            InitializeComponent();
            viewOverview.OpenTenants += ShowTenants;
        }

        protected override Task OnFirstShownAsync() => Task.CompletedTask;   // each tab loads when first shown

        public PlatformOverviewView Overview => viewOverview;
        public TenantsListView Tenants => listTenants;

        /// <summary>The page shown changed ("Overview" or "Tenants"); the Super Admin's header marks its tab.</summary>
        public event Action<string> TabShown;

        private bool _topTabs;

        /// <summary>
        /// The Super Admin's shell has the two tabs in its header: this screen drops its own tab bar, shows one page at a time
        /// and titles itself after it. (The designer keeps the TabStrip, so the screen still opens in Visual Studio.)
        /// </summary>
        public void UseTopTabs()
        {
            if (_topTabs) return;
            _topTabs = true;
            Controls.Remove(tabPlatform);
            tabOverview.Controls.Remove(viewOverview);
            tabTenants.Controls.Remove(listTenants);
            Controls.Add(viewOverview);
            Controls.Add(listTenants);
            // in front of the header in z-order, so they dock after it and fill only what is left below it
            Controls.SetChildIndex(listTenants, 0);
            Controls.SetChildIndex(viewOverview, 0);
            var gap = Themes.UiTheme.Px(this, Themes.Tokens.S3);
            viewOverview.Padding = listTenants.Padding = new System.Windows.Forms.Padding(0, gap, 0, 0);   // as the tab pages had, lined up with the title
            ShowTab("Overview");
        }

        /// <summary>Opens a page: "Overview" or "Tenants".</summary>
        public void ShowTab(string text)
        {
            var tenants = text == "Tenants";
            if (!_topTabs) { tabPlatform.SelectedTab = tenants ? tabTenants : tabOverview; return; }
            viewOverview.Visible = !tenants;
            listTenants.Visible = tenants;
            lblTitle.Text = tenants ? "Tenants & Subscriptions" : "Overview";
            lblSubtitle.Text = tenants ? "Every store, its plan and status, and when its subscription ends" : "Every store on Aperture: what they pay, and until when";
            TabShown?.Invoke(tenants ? "Tenants" : "Overview");
        }

        /// <summary>Tenants &amp; Subscriptions with a plan and/or status filter (null clears it).</summary>
        public void ShowTenants(string planCode, string status)
        {
            listTenants.Filter(planCode, status);
            ShowTab("Tenants");
        }

        private void btnOnboard_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new OnboardPanel());
    }
}
