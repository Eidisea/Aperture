using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    /// <summary>
    /// Retention (UC-07; Lab 2 plan, Phase 12; UI Guide S8, S9 + Phase E Unified Pipeline):
    /// Four tabs under one header: At risk (rule-matched risk queue), Actions (pending/completed actions),
    /// Promotions & lift (sent emails, holdout lift summary, 4-Pillar Grounds), and Rules & offer guide (active DB rules & recommended offers).
    /// </summary>
    public partial class ManageRetentionActionsView : ViewBase
    {
        private TabPage _tabPromos;
        private PromotionsLiftView _promosView;
        private bool _promosLoaded;

        private TabPage _tabRulesGuide;
        private RetentionRulesPanel _rulesGuide;
        private bool _rulesLoaded;

        public ManageRetentionActionsView()
        {
            InitializeComponent();
            if (new RetentionEmailClient().ShowsEmail)
            {
                _tabPromos = new TabPage("Promotions & lift") { Name = "tabPromotionsLift", UseVisualStyleBackColor = false };
                _promosView = new PromotionsLiftView { Dock = DockStyle.Fill };
                _tabPromos.Controls.Add(_promosView);
                tabRetention.TabPages.Add(_tabPromos);

                _tabRulesGuide = new TabPage("Rules & offer guide") { Name = "tabRulesOfferGuide", UseVisualStyleBackColor = false };
                _rulesGuide = new RetentionRulesPanel { Dock = DockStyle.Fill };
                _tabRulesGuide.Controls.Add(_rulesGuide);
                tabRetention.TabPages.Add(_tabRulesGuide);
            }
        }

        protected override Task OnFirstShownAsync() => Task.CompletedTask;   // each tab loads when first shown

        /// <summary>Opens a tab: "At risk" (Graph 6), "Actions", "Promotions & lift", or "Rules & offer guide".</summary>
        public void ShowTab(string text)
        {
            if (text == "Actions") tabRetention.SelectedTab = tabActions;
            else if (text == "Promotions & lift" && _tabPromos != null) tabRetention.SelectedTab = _tabPromos;
            else if (text == "Rules & offer guide" && _tabRulesGuide != null) tabRetention.SelectedTab = _tabRulesGuide;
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
                return;
            }
            if (_tabRulesGuide != null && tabRetention.SelectedTab == _tabRulesGuide && !_rulesLoaded)
            {
                _rulesLoaded = true;
                await _rulesGuide.LoadAsync();
            }
        }
    }
}
