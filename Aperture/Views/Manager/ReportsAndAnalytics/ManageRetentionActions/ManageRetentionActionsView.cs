using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    /// <summary>
    /// Retention (UC-07; Lab 2 plan, Phase 12; UI Guide S8, S9 + Phase E Unified Pipeline):
    /// Three tabs under one header: At risk (rule-matched risk queue), Actions (pending/completed actions),
    /// and Promotions & lift (sent emails, holdout lift summary, and 4-Pillar Promotion Grounds Dossier).
    /// </summary>
    public partial class ManageRetentionActionsView : ViewBase
    {
        private TabPage _tabPromos;
        private PromotionsLiftView _promosView;
        private bool _promosLoaded;

        public ManageRetentionActionsView()
        {
            InitializeComponent();
            if (new RetentionEmailClient().ShowsEmail)
            {
                _tabPromos = new TabPage("Promotions & lift") { Name = "tabPromotionsLift", UseVisualStyleBackColor = false };
                _promosView = new PromotionsLiftView { Dock = DockStyle.Fill };
                _tabPromos.Controls.Add(_promosView);
                tabRetention.TabPages.Add(_tabPromos);
            }
        }

        protected override Task OnFirstShownAsync() => Task.CompletedTask;   // each tab loads when first shown

        /// <summary>Opens a tab: "At risk" (Graph 6), "Actions", or "Promotions & lift".</summary>
        public void ShowTab(string text)
        {
            if (text == "Actions") tabRetention.SelectedTab = tabActions;
            else if (text == "Promotions & lift" && _tabPromos != null) tabRetention.SelectedTab = _tabPromos;
            else tabRetention.SelectedTab = tabAtRisk;
        }

        public RiskListView AtRisk => listRisk;
        public ActionsListView Actions => listActions;

        private async void tabRetention_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_tabPromos != null && tabRetention.SelectedTab == _tabPromos && !_promosLoaded)
            {
                _promosLoaded = true;
                await _promosView.LoadAsync();
            }
        }
    }
}
