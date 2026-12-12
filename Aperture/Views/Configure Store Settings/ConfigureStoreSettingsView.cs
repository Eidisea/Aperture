using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Views.Manage_Retention_Actions;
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
    /// U6 (redesign spec, Store settings): two tabs instead of six. Lists and rules puts the lists side by side as cards
    /// edited in place (<see cref="StoreListCard"/>) with the twelve thresholds under them in two groups; the selected
    /// field's help shows in the Rules header, and Rules keeps its own Save rules button. Email keeps the Gmail connection,
    /// the limits and the templates.
    /// </summary>
    public partial class ConfigureStoreSettingsView : ViewBase
    {
        private readonly ConfigureStoreSettingsClient _client = new ConfigureStoreSettingsClient();

        private bool _thresholdsLoaded;

        public ConfigureStoreSettingsView()
        {
            InitializeComponent();
        }

        protected override async Task OnFirstShownAsync()
        {
            if (!new RetentionEmailClient().CanManage) tabSettings.TabPages.Remove(tabEmail);   // phase 8: Standard and up, Admin Client
            BuildListsAndRules();
            _thresholdsLoaded = true;
            await Task.WhenAll(_cards.Select(c => c.LoadAsync()).Concat(new[] { LoadThresholdsAsync() }));
        }

        /// <summary>Opens a tab by its text. The old tab names ("Custom fields", "Thresholds"…) open Lists and rules.</summary>
        public void ShowTab(string text)
        {
            if (_lists == null) BuildListsAndRules();
            tabSettings.SelectedTab = text == "Email" && tabSettings.TabPages.Contains(tabEmail) ? tabEmail : _lists;
        }

        // ---------------- U6: Lists and rules ----------------
        private TabPage _lists;
        private Panel _listsHost;
        private readonly List<StoreListCard> _cards = new List<StoreListCard>();
        private Label _rulesTitle, _ruleHelp;
        private (Label Label, NumericUpDown Box, Label Help)[] _followRules, _riskRules;
        private const string RuleHelpDefault = "Select a field to see what it changes.";

        private void BuildListsAndRules()
        {
            if (_lists != null) return;
            _lists = new TabPage("Lists and rules") { Name = "tabListsRules", UseVisualStyleBackColor = false };
            _listsHost = new Panel { Name = "pnlListsRules", Dock = DockStyle.Fill, AutoScroll = true };
            _lists.Controls.Add(_listsHost);
            var modes = new List<ListEditorMode> { ListEditorMode.Categories, ListEditorMode.ComplaintTypes, ListEditorMode.CustomFields };
            if (_client.ShowsRetention) modes.Add(ListEditorMode.RetentionActionTypes);
            foreach (var m in modes) { var card = new StoreListCard(m); _cards.Add(card); _listsHost.Controls.Add(card); }

            // the old one-list tabs and the Thresholds tab give way to this one
            foreach (var old in new[] { tabCategories, tabComplaintTypes, tabFields, tabRetentionTypes, tabThresholds })
                if (tabSettings.TabPages.Contains(old)) tabSettings.TabPages.Remove(old);
            tabSettings.TabPages.Insert(0, _lists);
            tabSettings.SelectedTab = _lists;

            pnlThresholds.Parent = _listsHost;
            pnlThresholds.Dock = DockStyle.None;
            pnlThresholds.AutoScroll = false;
            _rulesTitle = new Label { Name = "lblRulesTitle", Text = "Rules", Tag = "card-title", AutoSize = true };
            _ruleHelp = new Label { Name = "lblRuleHelp", Text = RuleHelpDefault, Tag = "hint", AutoSize = false, AutoEllipsis = true };
            pnlThresholds.Controls.Add(_rulesTitle);
            pnlThresholds.Controls.Add(_ruleHelp);
            UiTheme.Apply(_rulesTitle);
            UiTheme.Apply(_ruleHelp);
            btnSaveThresholds.Text = "Save rules";
            lblSecFollowUps.Text = "Follow-ups and stock";
            lblSecStock.Visible = false;
            _followRules = new[] { (lblFollowUp, nudFollowUp, lblFollowUpHelp), (lblComplaint, nudComplaint, lblComplaintHelp), (lblLowStock, nudLowStock, lblLowStockHelp) };
            _riskRules = new[]
            {
                (lblRecency, nudRecency, lblRecencyHelp), (lblLost, nudLost, lblLostHelp), (lblMinPurchases, nudMinPurchases, lblMinPurchasesHelp),
                (lblDefaultCycle, nudDefaultCycle, lblDefaultCycleHelp), (lblMinCycle, nudMinCycle, lblMinCycleHelp), (lblEngagement, nudEngagement, lblEngagementHelp),
                (lblRatingWindow, nudRatingWindow, lblRatingWindowHelp), (lblLowRating, nudLowRating, lblLowRatingHelp), (lblNewDays, nudNewDays, lblNewDaysHelp),
            };
            foreach (var r in _followRules.Concat(_riskRules))
            {
                r.Help.Visible = false;   // the selected field's help shows in the header instead
                var rule = r;
                rule.Box.Enter += (s, e) => _ruleHelp.Text = rule.Label.Text + ": " + rule.Help.Text;
                rule.Box.ValueChanged += (s, e) => { if (rule.Box.ContainsFocus) BeginInvoke(new Action(() => _ruleHelp.Text = rule.Label.Text + ": " + rule.Help.Text)); };
                rule.Box.Leave += (s, e) => _ruleHelp.Text = RuleHelpDefault;
            }
            _listsHost.Resize += (s, e) => LayoutListsAndRules();
            LayoutListsAndRules();
        }

        private void LayoutListsAndRules()
        {
            if (_listsHost == null || _listsHost.ClientSize.Width <= 0) return;
            int px(float v) => UiTheme.Px(this, v);
            var gap = px(Tokens.S3);
            var width = _listsHost.ClientSize.Width - px(2);
            var rulesHeight = LayoutRules(width);
            var cardsHeight = Math.Max(px(200), _listsHost.ClientSize.Height - rulesHeight - gap * 2);
            var top = gap;
            var cardWidth = (width - gap * (_cards.Count - 1)) / Math.Max(1, _cards.Count);
            for (var i = 0; i < _cards.Count; i++) _cards[i].SetBounds(i * (cardWidth + gap), top - _listsHost.VerticalScroll.Value, cardWidth, cardsHeight);
            pnlThresholds.SetBounds(0, top + cardsHeight + gap - _listsHost.VerticalScroll.Value, width, rulesHeight);
        }

        /// <summary>The Rules card: a header (title, the selected field's help, Save rules), then each group as a grid.</summary>
        private int LayoutRules(int width)
        {
            int px(float v) => UiTheme.Px(this, v);
            var pad = px(16);
            var inner = width - pad * 2;
            btnSaveThresholds.SetBounds(width - pad - btnSaveThresholds.Width, px(10), btnSaveThresholds.Width, btnSaveThresholds.Height);
            _rulesTitle.Location = new Point(pad, px(10) + (btnSaveThresholds.Height - _rulesTitle.Height) / 2);
            lblThresholdsMessage.AutoSize = false;
            lblThresholdsMessage.SetBounds(btnSaveThresholds.Left - px(260), btnSaveThresholds.Top, px(250), btnSaveThresholds.Height);
            lblThresholdsMessage.TextAlign = ContentAlignment.MiddleRight;
            _ruleHelp.SetBounds(_rulesTitle.Right + px(14), _rulesTitle.Top + (_rulesTitle.Height - _ruleHelp.PreferredHeight) / 2,
                Math.Max(px(80), lblThresholdsMessage.Left - _rulesTitle.Right - px(24)), _ruleHelp.PreferredHeight);
            var y = btnSaveThresholds.Bottom + px(12);
            var cols = Math.Max(2, Math.Min(5, inner / px(190)));
            var colWidth = inner / cols;

            int group(Label head, Label extra, (Label Label, NumericUpDown Box, Label Help)[] rules, int at)
            {
                if (!head.Visible) return at;
                head.Location = new Point(pad, at);
                if (extra != null && extra.Visible) { extra.AutoSize = true; extra.Location = new Point(head.Right + px(12), at + (head.Height - extra.Height) / 2); }
                at = head.Bottom + px(8);
                var rowHeight = 0;
                for (var i = 0; i < rules.Length; i++)
                {
                    var (label, box, _) = rules[i];
                    var x = pad + (i % cols) * colWidth;
                    var rowTop = at + (i / cols) * rowHeight;
                    label.AutoSize = false;
                    label.AutoEllipsis = true;
                    label.SetBounds(x, rowTop, colWidth - px(14), label.PreferredHeight);
                    box.SetBounds(x, label.Bottom + px(4), Math.Min(px(120), colWidth - px(14)), box.Height);
                    rowHeight = Math.Max(rowHeight, box.Bottom - rowTop + px(12));
                }
                return at + (rules.Length + cols - 1) / cols * rowHeight;
            }

            y = group(lblSecFollowUps, null, _followRules, y);
            if (lblSecAtRisk.Visible || !_thresholdsLoaded) y = group(lblSecAtRisk, lblRiskLive, _riskRules, y + px(6));
            return y + px(6);
        }

        private bool _emailLoaded;

        private async void tabSettings_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabSettings.SelectedTab == tabEmail && !_emailLoaded) { _emailLoaded = true; await pnlEmail.LoadAsync(); return; }
            if (tabSettings.SelectedTab != tabThresholds || _thresholdsLoaded) return;
            _thresholdsLoaded = true;
            await LoadThresholdsAsync();
        }

        private async Task LoadThresholdsAsync()
        {
            try
            {
                var t = await _client.ThresholdsAsync();
                nudFollowUp.Value = Clamp(nudFollowUp, t.InquiryFollowUpDays);
                nudComplaint.Value = Clamp(nudComplaint, t.ComplaintTimeLimitDays);
                nudLowStock.Value = Clamp(nudLowStock, t.LowStockThreshold);
                ShowRiskRules(t);
                LayoutListsAndRules();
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
            var on = _client.ShowsRetention;
            foreach (var c in RiskControls) c.Visible = on && (_riskRules == null || !_riskRules.Any(r => r.Help == c));   // U6: help shows in the Rules header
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
            lblRiskLive.Text = await _client.RiskCountsAsync();
        }

        private static decimal Clamp(System.Windows.Forms.NumericUpDown n, int v) => Math.Max(n.Minimum, Math.Min(n.Maximum, v));

        private async void btnSaveThresholds_Click(object sender, EventArgs e)
        {
            UiTheme.ShowMessage(lblThresholdsMessage, "", isError: false);
            btnSaveThresholds.Enabled = false;
            try
            {
                var saved = await _client.SaveThresholdsAsync(new StoreThresholds
                {
                    InquiryFollowUpDays = (int)nudFollowUp.Value, ComplaintTimeLimitDays = (int)nudComplaint.Value,
                    LowStockThreshold = (int)nudLowStock.Value,
                    RecencyMultiplier = nudRecency.Value, LostMultiplier = nudLost.Value,
                    MinPurchasesForPersonalCycle = (int)nudMinPurchases.Value, DefaultCycleDays = (int)nudDefaultCycle.Value,
                    MinCycleDays = (int)nudMinCycle.Value, EngagementWindowDays = (int)nudEngagement.Value,
                    RatingWindow = (int)nudRatingWindow.Value, LowRatingThreshold = nudLowRating.Value, NewCustomerDays = (int)nudNewDays.Value
                });
                if (_client.ShowsRetention) await ShowRiskCountsAsync();
                UiTheme.ShowMessage(lblThresholdsMessage, saved, isError: false);
                AppEvents.Raise(AppEvents.StoreLists);
                AppEvents.Raise(AppEvents.Interactions);   // Follow-ups and the sidebar counts
            }
            catch (ApiException ex) { UiTheme.ShowMessage(lblThresholdsMessage, ex.Message, isError: true); }
            finally { if (!IsDisposed) btnSaveThresholds.Enabled = true; }
        }
    }
}
