using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;

namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings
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
            await Task.WhenAll(_cards.Select(c => c.LoadAsync()).Concat(new[] { LoadThresholdsAsync(), LoadAutomationAsync() }));
        }

        /// <summary>Opens a tab by its text. Preserves legacy names ("Email", "Custom fields", "Thresholds") and new sections.</summary>
        public void ShowTab(string text)
        {
            if (_lists == null) BuildListsAndRules();
            if (text == "Email" && tabSettings.TabPages.Contains(tabEmail)) tabSettings.SelectedTab = tabEmail;
            else if (text == "Retention rules" && _tabDynamicRules != null && tabSettings.TabPages.Contains(_tabDynamicRules)) tabSettings.SelectedTab = _tabDynamicRules;
            else if ((text == "Catalogs" || text == "Categories" || text == "Custom fields") && _tabCatalogs != null && tabSettings.TabPages.Contains(_tabCatalogs)) tabSettings.SelectedTab = _tabCatalogs;
            else tabSettings.SelectedTab = _lists;
        }

        // ---------------- Unified Settings Hub (Thresholds & Automation + Dynamic Rules + Email + Catalogs) ----------------
        private TabPage _lists, _tabDynamicRules, _tabCatalogs;
        private Panel _listsHost, _catalogsHost, _pnlAutomation;
        private RetentionRulesPanel _rulesPanel;
        private readonly List<StoreListCard> _cards = new List<StoreListCard>();
        private Label _rulesTitle, _ruleHelp, _lblAutoTitle, _lblAutoStatus, _lblAutoRunMsg;
        private CheckBox _chkAutoEnabled;
        private NumericUpDown _nudAutoHour, _nudConvWindow, _nudHoldoutPct;
        private Button _btnRunAutoNow;
        private DataGridView _dgvAutoRuns;
        private (Label Label, NumericUpDown Box, Label Help)[] _followRules, _riskRules;
        private const string RuleHelpDefault = "Select a field to see what it changes.";

        private void BuildListsAndRules()
        {
            if (_lists != null) return;
            _lists = new TabPage("Thresholds & automation") { Name = "tabListsRules", UseVisualStyleBackColor = false };
            _listsHost = new Panel { Name = "pnlListsRules", Dock = DockStyle.Fill, AutoScroll = true };
            _lists.Controls.Add(_listsHost);

            _tabCatalogs = new TabPage("Catalogs") { Name = "tabCatalogs", UseVisualStyleBackColor = false };
            _catalogsHost = new Panel { Name = "pnlCatalogs", Dock = DockStyle.Fill, AutoScroll = true };
            _tabCatalogs.Controls.Add(_catalogsHost);

            var modes = new List<ListEditorMode> { ListEditorMode.Categories, ListEditorMode.ComplaintTypes, ListEditorMode.CustomFields };
            if (_client.ShowsRetention) modes.Add(ListEditorMode.RetentionActionTypes);
            foreach (var m in modes) { var card = new StoreListCard(m); _cards.Add(card); _catalogsHost.Controls.Add(card); }

            // the old one-list tabs and the Thresholds tab give way to the unified workspace
            foreach (var old in new[] { tabCategories, tabComplaintTypes, tabFields, tabRetentionTypes, tabThresholds })
                if (tabSettings.TabPages.Contains(old)) tabSettings.TabPages.Remove(old);
            tabSettings.TabPages.Insert(0, _lists);

            if (_client.ShowsRetention)
            {
                _tabDynamicRules = new TabPage("Retention rules") { Name = "tabDynamicRules", UseVisualStyleBackColor = false };
                _rulesPanel = new RetentionRulesPanel { Dock = DockStyle.Fill };
                _tabDynamicRules.Controls.Add(_rulesPanel);
                tabSettings.TabPages.Insert(1, _tabDynamicRules);
            }
            tabSettings.TabPages.Add(_tabCatalogs);
            tabSettings.SelectedTab = _lists;

            BuildAutomationCard();

            pnlThresholds.Parent = _listsHost;
            pnlThresholds.Dock = DockStyle.None;
            pnlThresholds.AutoScroll = false;
            _rulesTitle = new Label { Name = "lblRulesTitle", Text = "Thresholds & scoring rules", Tag = "card-title", AutoSize = true };
            _ruleHelp = new Label { Name = "lblRuleHelp", Text = RuleHelpDefault, Tag = "hint", AutoSize = false, AutoEllipsis = true };
            pnlThresholds.Controls.Add(_rulesTitle);
            pnlThresholds.Controls.Add(_ruleHelp);
            UiTheme.Apply(_rulesTitle);
            UiTheme.Apply(_ruleHelp);
            // the selected field's help: a tinted banner across the card under the header
            _ruleHelp.BackColor = Tokens.Tile;
            _ruleHelp.ForeColor = Tokens.TextLabel;
            _ruleHelp.TextAlign = ContentAlignment.MiddleLeft;
            _ruleHelp.Padding = new Padding(UiTheme.Px(this, 10), 0, UiTheme.Px(this, 10), 0);
            _ruleHelp.SizeChanged += (s, e) => { using (var path = UiTheme.Rounded(new Rectangle(0, 0, _ruleHelp.Width, _ruleHelp.Height), UiTheme.Px(this, Tokens.RControl))) _ruleHelp.Region = new Region(path); };
            pnlThresholds.Paint += (s, e) =>
            {
                using (var line = new SolidBrush(Tokens.Line))
                    foreach (var d in _ruleDividers) e.Graphics.FillRectangle(line, d.X, d.Y, d.Width, 1);
            };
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
            _catalogsHost.Resize += (s, e) => LayoutCatalogs();
            LayoutListsAndRules();
            LayoutCatalogs();
        }

        private void BuildAutomationCard()
        {
            _pnlAutomation = new Panel { Name = "pnlAutomation", Tag = "card", BackColor = Tokens.Surface, Visible = _client.ShowsRetention };
            _lblAutoTitle = new Label { Text = "Autonomous retention & promotion attribution", Tag = "card-title", AutoSize = true };
            _lblAutoStatus = new Label { Name = "lblAutoStatus", Text = "Safe mode: automation disabled.", Tag = "hint", AutoSize = true };
            _chkAutoEnabled = new CheckBox { Name = "chkAutoRetentionEnabled", Text = "Enable daily autonomous retention sweep (respects daily cap && Gmail kill-switch)", UseMnemonic = false, AutoSize = true };
            _nudAutoHour = new NumericUpDown { Name = "nudAutoRunHour", Minimum = 0, Maximum = 23, Value = 8, Width = 72 };
            _nudConvWindow = new NumericUpDown { Name = "nudConvWindowDays", Minimum = 1, Maximum = 365, Value = 30, Width = 72 };
            _nudHoldoutPct = new NumericUpDown { Name = "nudHoldoutPct", Minimum = 0, Maximum = 50, Value = 0, Width = 72 };
            _btnRunAutoNow = new Button { Name = "btnRunAutomationNow", Text = "Run automation now", Tag = "secondary", Width = 156, Height = 32 };
            _lblAutoRunMsg = new Label { Name = "lblAutoRunMsg", AutoSize = true };
            _dgvAutoRuns = new DataGridView
            {
                Name = "dgvAutoRuns",
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Tokens.Surface,
                BorderStyle = BorderStyle.FixedSingle
            };
            _dgvAutoRuns.Columns.Add("colRunAt", "Started");
            _dgvAutoRuns.Columns.Add("colTrigger", "Trigger");
            _dgvAutoRuns.Columns.Add("colQueued", "Queued");
            _dgvAutoRuns.Columns.Add("colSent", "Auto-sent");
            _dgvAutoRuns.Columns.Add("colHoldout", "Holdouts");
            _dgvAutoRuns.Columns.Add("colStatus", "Status");
            _dgvAutoRuns.Columns.Add("colSummary", "Summary");

            _btnRunAutoNow.Click += async (s, e) => await RunAutomationNowAsync();

            var lblHour = new Label { Name = "lblAutoHour", Text = "Daily run hour (UTC+8)", Tag = "field-label", AutoSize = true };
            var lblWin = new Label { Name = "lblConvWindow", Text = "Conversion window (days)", Tag = "field-label", AutoSize = true };
            var lblHold = new Label { Name = "lblHoldoutPct", Text = "Holdout control group (%)", Tag = "field-label", AutoSize = true };

            _pnlAutomation.Controls.AddRange(new Control[]
            {
                _lblAutoTitle, _lblAutoStatus, _chkAutoEnabled,
                lblHour, _nudAutoHour, lblWin, _nudConvWindow, lblHold, _nudHoldoutPct,
                _btnRunAutoNow, _lblAutoRunMsg, _dgvAutoRuns
            });
            UiTheme.Apply(_pnlAutomation);
            _listsHost.Controls.Add(_pnlAutomation);
        }

        private void LayoutCatalogs()
        {
            if (_catalogsHost == null || _catalogsHost.ClientSize.Width <= 0) return;
            int px(float v) => UiTheme.Px(this, v);
            var gap = px(Tokens.S3);
            var width = _catalogsHost.ClientSize.Width - px(4);
            var cardWidth = (width - gap * (_cards.Count - 1)) / Math.Max(1, _cards.Count);
            var h = Math.Max(px(360), _catalogsHost.ClientSize.Height - gap * 2);
            for (var i = 0; i < _cards.Count; i++)
                _cards[i].SetBounds(i * (cardWidth + gap), gap - _catalogsHost.VerticalScroll.Value, cardWidth, h);
        }

        private void LayoutListsAndRules()
        {
            if (_listsHost == null || _listsHost.ClientSize.Width <= 0) return;
            int px(float v) => UiTheme.Px(this, v);
            var gap = px(Tokens.S3);
            var width = _listsHost.ClientSize.Width - px(18);
            var rulesHeight = LayoutRules(width);
            var y = gap - _listsHost.VerticalScroll.Value;
            pnlThresholds.SetBounds(0, y, width, rulesHeight);

            if (_pnlAutomation != null && _pnlAutomation.Visible)
            {
                var pad = px(16);
                _pnlAutomation.SetBounds(0, pnlThresholds.Bottom + gap, width, px(268));
                _lblAutoTitle.Location = new Point(pad, px(12));
                _btnRunAutoNow.SetBounds(width - pad - px(158), px(10), px(158), px(Tokens.HButton));
                _lblAutoStatus.Location = new Point(pad, _lblAutoTitle.Bottom + px(4));
                _chkAutoEnabled.Location = new Point(pad, _lblAutoStatus.Bottom + px(10));

                var rowY = _chkAutoEnabled.Bottom + px(10);
                var colW = Math.Max(px(160), (width - pad * 2) / 3);
                var lblHour = _pnlAutomation.Controls["lblAutoHour"];
                var lblWin = _pnlAutomation.Controls["lblConvWindow"];
                var lblHold = _pnlAutomation.Controls["lblHoldoutPct"];
                lblHour.Location = new Point(pad, rowY);
                _nudAutoHour.Location = new Point(pad, lblHour.Bottom + px(3));
                lblWin.Location = new Point(pad + colW, rowY);
                _nudConvWindow.Location = new Point(pad + colW, lblWin.Bottom + px(3));
                lblHold.Location = new Point(pad + colW * 2, rowY);
                _nudHoldoutPct.Location = new Point(pad + colW * 2, lblHold.Bottom + px(3));

                _lblAutoRunMsg.Location = new Point(pad, _nudAutoHour.Bottom + px(6));
                var gridY = _lblAutoRunMsg.Bottom + px(6);
                _dgvAutoRuns.SetBounds(pad, gridY, width - pad * 2, Math.Max(px(80), _pnlAutomation.Height - gridY - px(12)));
            }
        }

        private readonly List<Rectangle> _ruleDividers = new List<Rectangle>();

        /// <summary>
        /// The Rules card: a header (title, Save rules), the selected field's help as a banner, then each group under a
        /// divider as an aligned 3-column grid: label on top, 120 px box under it, every row the same height.
        /// </summary>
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
            var y = btnSaveThresholds.Bottom + px(12);
            _ruleHelp.SetBounds(pad, y, inner, px(32));
            y = _ruleHelp.Bottom + px(14);
            var cols = inner >= px(3 * 200) ? 3 : 2;   // 3 columns; 2 only on a very narrow window
            var colWidth = inner / cols;
            _ruleDividers.Clear();

            int group(Label head, Label extra, (Label Label, NumericUpDown Box, Label Help)[] rules, int at)
            {
                if (!head.Visible) return at;
                _ruleDividers.Add(new Rectangle(pad, at, inner, 1));   // a thin line above each section
                at += px(12);
                head.Location = new Point(pad, at);
                if (extra != null && extra.Visible) { extra.AutoSize = true; extra.Location = new Point(head.Right + px(12), at + (head.Height - extra.Height) / 2); }
                at = head.Bottom + px(10);
                var rowHeight = 0;
                for (var i = 0; i < rules.Length; i++)   // every row the height of the tallest cell, so nothing staggers
                {
                    var (label, box, _) = rules[i];
                    var bottom = UiTheme.PlaceField(label, box, pad + (i % cols) * colWidth, at, Math.Min(px(120), colWidth - px(16)), labelWidth: colWidth - px(16));
                    rowHeight = Math.Max(rowHeight, bottom - at + px(14));
                }
                for (var i = 0; i < rules.Length; i++)
                {
                    var (label, box, _) = rules[i];
                    UiTheme.PlaceField(label, box, pad + (i % cols) * colWidth, at + (i / cols) * rowHeight, Math.Min(px(120), colWidth - px(16)), labelWidth: colWidth - px(16));
                }
                return at + (rules.Length + cols - 1) / cols * rowHeight;
            }

            y = group(lblSecFollowUps, null, _followRules, y);
            if (lblSecAtRisk.Visible || !_thresholdsLoaded) y = group(lblSecAtRisk, lblRiskLive, _riskRules, y + px(4));
            pnlThresholds.Invalidate();
            return y + px(6);
        }

        private bool _emailLoaded, _rulesTabLoaded;

        private async void tabSettings_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabSettings.SelectedTab == tabEmail && !_emailLoaded) { _emailLoaded = true; await pnlEmail.LoadAsync(); return; }
            if (tabSettings.SelectedTab == _tabDynamicRules && !_rulesTabLoaded && _rulesPanel != null) { _rulesTabLoaded = true; await _rulesPanel.LoadAsync(); return; }
            if (tabSettings.SelectedTab == _tabCatalogs) { LayoutCatalogs(); return; }
            if (tabSettings.SelectedTab != tabThresholds || _thresholdsLoaded) return;
            _thresholdsLoaded = true;
            await LoadThresholdsAsync();
        }

        private async Task LoadAutomationAsync()
        {
            if (!_client.ShowsRetention || _pnlAutomation == null) return;
            try
            {
                var st = await _client.AutomationStatusAsync();
                if (IsDisposed || st == null) return;
                _lblAutoStatus.Text = $"{(st.AutoRetentionEnabled ? "Active" : "Paused")} · Gmail {(st.GmailConnected ? "connected" : "not connected")} · {st.SentToday}/{st.DailyCap} sent today";
                _dgvAutoRuns.Rows.Clear();
                foreach (var r in st.RecentRuns ?? new List<AutomationRunView>())
                    _dgvAutoRuns.Rows.Add(r.StartedAt.ToString("MMM d HH:mm"), r.TriggerKind, r.ActionsQueued, r.EmailsAutoSent, r.HoldoutsAssigned, r.Status, r.Summary ?? "");
            }
            catch (ApiException ex) { if (!IsDisposed) _lblAutoStatus.Text = ex.Message; }
        }

        private async Task RunAutomationNowAsync()
        {
            _btnRunAutoNow.Enabled = false;
            UiTheme.ShowMessage(_lblAutoRunMsg, "Running retention sweep…", false);
            try
            {
                var run = await _client.RunAutomationNowAsync();
                if (IsDisposed) return;
                UiTheme.ShowMessage(_lblAutoRunMsg, $"Run #{run.RunId} {run.Status}: {run.ActionsQueued} queued, {run.EmailsAutoSent} auto-sent, {run.HoldoutsAssigned} held out.", false);
                await LoadAutomationAsync();
                AppEvents.Raise(AppEvents.Interactions);
            }
            catch (ApiException ex) { if (!IsDisposed) UiTheme.ShowMessage(_lblAutoRunMsg, ex.Message, true); }
            finally { if (!IsDisposed) _btnRunAutoNow.Enabled = true; }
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
            if (_chkAutoEnabled != null)
            {
                _chkAutoEnabled.Checked = t.AutoRetentionEnabled;
                _nudAutoHour.Value = Clamp(_nudAutoHour, t.AutoRetentionRunHour);
                _nudConvWindow.Value = Clamp(_nudConvWindow, t.PromoConversionWindowDays > 0 ? t.PromoConversionWindowDays : 30);
                _nudHoldoutPct.Value = Clamp(_nudHoldoutPct, t.PromoHoldoutPercent);
            }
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
                    RatingWindow = (int)nudRatingWindow.Value, LowRatingThreshold = nudLowRating.Value, NewCustomerDays = (int)nudNewDays.Value,
                    AutoRetentionEnabled = _chkAutoEnabled?.Checked ?? false,
                    AutoRetentionRunHour = (byte)(_nudAutoHour?.Value ?? 8),
                    PromoConversionWindowDays = (int)(_nudConvWindow?.Value ?? 30),
                    PromoHoldoutPercent = (byte)(_nudHoldoutPct?.Value ?? 0)
                });
                if (_client.ShowsRetention) { await ShowRiskCountsAsync(); await LoadAutomationAsync(); }
                UiTheme.ShowMessage(lblThresholdsMessage, saved, isError: false);
                AppEvents.Raise(AppEvents.StoreLists);
                AppEvents.Raise(AppEvents.Interactions);   // Follow-ups and the sidebar counts
            }
            catch (ApiException ex) { UiTheme.ShowMessage(lblThresholdsMessage, ex.Message, isError: true); }
            finally { if (!IsDisposed) btnSaveThresholds.Enabled = true; }
        }
    }
}
