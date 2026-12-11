using System;
using System.Threading.Tasks;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Manage_Tenants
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

        /// <summary>Opens a tab: "Overview" or "Tenants".</summary>
        public void ShowTab(string text) => tabPlatform.SelectedTab = text == "Tenants" ? tabTenants : tabOverview;

        /// <summary>Tenants &amp; Subscriptions with a plan and/or status filter (null clears it).</summary>
        public void ShowTenants(string planCode, string status)
        {
            listTenants.Filter(planCode, status);
            ShowTab("Tenants");
        }

        private void btnOnboard_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new OnboardPanel());
    }
}
