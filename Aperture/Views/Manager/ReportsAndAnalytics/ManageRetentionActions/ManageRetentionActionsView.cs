using System;
using System.Threading.Tasks;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Manage_Retention_Actions
{
    /// <summary>
    /// Retention (UC-07; Lab 2 plan, Phase 12; UI Guide S8, S9): "Customers we may be losing, and what we did about it".
    /// Two tabs under one header: At risk (from the risk view, by lifetime value) and Actions (what was done, and how it
    /// turned out). Standard and up, Manager.
    /// </summary>
    public partial class ManageRetentionActionsView : ViewBase
    {
        public ManageRetentionActionsView()
        {
            InitializeComponent();
        }

        protected override Task OnFirstShownAsync() => Task.CompletedTask;   // each tab loads when first shown

        /// <summary>Opens a tab: "At risk" (the dashboard's Graph 6 lands here) or "Actions".</summary>
        public void ShowTab(string text)
        {
            tabRetention.SelectedTab = text == "Actions" ? tabActions : tabAtRisk;
        }

        public RiskListView AtRisk => listRisk;
        public ActionsListView Actions => listActions;

        private void tabRetention_SelectedIndexChanged(object sender, EventArgs e) { }
    }
}
