using System;
using System.Threading.Tasks;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Configure_Store_Settings
{
    /// <summary>
    /// Store settings (plan 5.12; UI Guide P5; Admin Client): Categories (with Kind), Complaint types and Custom fields,
    /// each a small list with Add, Rename and Deactivate, and Thresholds: inquiry follow-up days, the complaint time
    /// limit and the low-stock level. The At-risk rules and Retention actions come with Retention in the Second Lab.
    /// </summary>
    public partial class ConfigureStoreSettingsView : ViewBase
    {
        private bool _thresholdsLoaded;

        public ConfigureStoreSettingsView()
        {
            InitializeComponent();
        }

        protected override Task OnFirstShownAsync()   // each tab loads when first shown
        {
            if (!Features.StandardOrUp) tabSettings.TabPages.Remove(tabRetentionTypes);   // Retention is Lab 2, Standard and up
            return Task.CompletedTask;
        }

        /// <summary>Opens a tab by its text ("Custom fields").</summary>
        public void ShowTab(string text)
        {
            foreach (System.Windows.Forms.TabPage page in tabSettings.TabPages)
                if (page.Text == text) tabSettings.SelectedTab = page;
        }

        private async void tabSettings_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabSettings.SelectedTab != tabThresholds || _thresholdsLoaded) return;
            _thresholdsLoaded = true;
            await LoadThresholdsAsync();
        }

        private async Task LoadThresholdsAsync()
        {
            try
            {
                var t = await ApiClient.GetAsync<StoreThresholds>("tenant/settings");
                nudFollowUp.Value = Clamp(nudFollowUp, t.InquiryFollowUpDays);
                nudComplaint.Value = Clamp(nudComplaint, t.ComplaintTimeLimitDays);
                nudLowStock.Value = Clamp(nudLowStock, t.LowStockThreshold);
                ShowRiskRules(t);
            }
            catch (ApiException ex) { UiTheme.ShowMessage(lblThresholdsMessage, ex.Message, isError: true); }
        }

        // ---------------- At-risk rules (Lab 2, Standard and up) ----------------
        private System.Windows.Forms.Control[] RiskControls => new System.Windows.Forms.Control[]
        {
            lblSecAtRisk, lblRiskLive,
            lblRecency, nudRecency, lblRecencyHelp, lblLost, nudLost, lblLostHelp, lblMinPurchases, nudMinPurchases, lblMinPurchasesHelp,
            lblDefaultCycle, nudDefaultCycle, lblDefaultCycleHelp, lblMinCycle, nudMinCycle, lblMinCycleHelp,
            lblEngagement, nudEngagement, lblEngagementHelp, lblRatingWindow, nudRatingWindow, lblRatingWindowHelp,
            lblLowRating, nudLowRating, lblLowRatingHelp, lblNewDays, nudNewDays, lblNewDaysHelp
        };

        private void ShowRiskRules(StoreThresholds t)
        {
            var on = Features.StandardOrUp;
            foreach (var c in RiskControls) c.Visible = on;
            if (!on) return;
            nudRecency.Value = Math.Max(nudRecency.Minimum, Math.Min(nudRecency.Maximum, t.RecencyMultiplier));
            nudLost.Value = Math.Max(nudLost.Minimum, Math.Min(nudLost.Maximum, t.LostMultiplier));
            nudMinPurchases.Value = Clamp(nudMinPurchases, t.MinPurchasesForPersonalCycle);
            nudDefaultCycle.Value = Clamp(nudDefaultCycle, t.DefaultCycleDays);
            nudMinCycle.Value = Clamp(nudMinCycle, t.MinCycleDays);
            nudEngagement.Value = Clamp(nudEngagement, t.EngagementWindowDays);
            nudRatingWindow.Value = Clamp(nudRatingWindow, t.RatingWindow);
            nudLowRating.Value = Math.Max(nudLowRating.Minimum, Math.Min(nudLowRating.Maximum, t.LowRatingThreshold));
            nudNewDays.Value = Clamp(nudNewDays, t.NewCustomerDays);
            if (!_rulesWired)
            {
                _rulesWired = true;
                foreach (var n in new[] { nudRecency, nudLost, nudRatingWindow }) n.ValueChanged += (s, e) => ExplainRules();
            }
            ExplainRules();
            _ = ShowRiskCountsAsync();
        }

        private bool _rulesWired;

        /// <summary>The help lines carry the current numbers: "Overdue after 1.5 × the customer's usual time between purchases."</summary>
        private void ExplainRules()
        {
            var en = System.Globalization.CultureInfo.InvariantCulture;
            lblRecencyHelp.Text = $"Overdue after {nudRecency.Value.ToString("0.0", en)} × the customer's usual time between purchases.";
            lblLostHelp.Text = $"Lost after {nudLost.Value.ToString("0.0", en)} × their usual time between purchases.";
            lblRatingWindowHelp.Text = nudRatingWindow.Value == 1 ? "Only the latest rating counts." : $"The latest {nudRatingWindow.Value:0} ratings are averaged.";
        }

        /// <summary>"With these rules: 9 at risk · 3 lost", from GET /risk (the saved rules).</summary>
        private async Task ShowRiskCountsAsync()
        {
            try
            {
                var r = await ApiClient.GetAsync<RiskPage>("tenant/risk?page=1&size=1");
                lblRiskLive.Text = $"With these rules: {r.Counts.AtRisk} at risk · {r.Counts.Lost} lost";
            }
            catch (ApiException) { lblRiskLive.Text = ""; }
        }

        private static decimal Clamp(System.Windows.Forms.NumericUpDown n, int v) => Math.Max(n.Minimum, Math.Min(n.Maximum, v));

        private async void btnSaveThresholds_Click(object sender, EventArgs e)
        {
            UiTheme.ShowMessage(lblThresholdsMessage, "", isError: false);
            btnSaveThresholds.Enabled = false;
            try
            {
                object body = Features.StandardOrUp
                    ? (object)new
                    {
                        inquiryFollowUpDays = (int)nudFollowUp.Value, complaintTimeLimitDays = (int)nudComplaint.Value,
                        lowStockThreshold = (int)nudLowStock.Value,
                        recencyMultiplier = nudRecency.Value, lostMultiplier = nudLost.Value,
                        minPurchasesForPersonalCycle = (int)nudMinPurchases.Value, defaultCycleDays = (int)nudDefaultCycle.Value,
                        minCycleDays = (int)nudMinCycle.Value, engagementWindowDays = (int)nudEngagement.Value,
                        ratingWindow = (int)nudRatingWindow.Value, lowRatingThreshold = nudLowRating.Value, newCustomerDays = (int)nudNewDays.Value
                    }
                    : new { inquiryFollowUpDays = (int)nudFollowUp.Value, complaintTimeLimitDays = (int)nudComplaint.Value, lowStockThreshold = (int)nudLowStock.Value };
                await ApiClient.PutAsync<StoreThresholds>("tenant/settings", body);
                if (Features.StandardOrUp) await ShowRiskCountsAsync();
                UiTheme.ShowMessage(lblThresholdsMessage, Features.StandardOrUp ? "Saved. Follow-ups, Stock and the at-risk list use the new values now." : "Saved. Follow-ups and Stock use the new values now.", isError: false);
                AppEvents.Raise(AppEvents.StoreLists);
                AppEvents.Raise(AppEvents.Interactions);   // Follow-ups and the sidebar counts
            }
            catch (ApiException ex) { UiTheme.ShowMessage(lblThresholdsMessage, ex.Message, isError: true); }
            finally { if (!IsDisposed) btnSaveThresholds.Enabled = true; }
        }
    }
}
