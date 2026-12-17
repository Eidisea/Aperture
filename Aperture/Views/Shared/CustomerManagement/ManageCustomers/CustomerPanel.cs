using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Rules;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;

namespace Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers
{
    /// <summary>
    /// The customer panel (plan 5.4, UI Guide S2): header with name, Contact/Customer pill, mobile · email and
    /// "Customer since"; Record sale, Log interaction, Edit; the summary row; Details and Additional details;
    /// one History timeline with chips to show one kind.
    /// U5 (redesign spec, Customers): docked beside the list, one pane follows the selected row. The row's own data shows
    /// at once (Preview); the record and its history load after a 250 ms pause, so arrowing through 20 rows sends a few
    /// requests, not 40. Actions from the docked pane open over the screen, so the pane stays where it is.
    /// </summary>
    public partial class CustomerPanel : SidePanelBase
    {
        private readonly ManageCustomersClient _client = new ManageCustomersClient();

        /// <summary>The history chips: Retention joins them on Standard and up (Lab 2).</summary>
        private (string Chip, string Kind)[] Chips => _client.HistoryChips;

        private int _customerId;
        private CustomerDetail _c;
        private readonly bool _follows;   // the docked pane that follows the list's selection (U5)
        private int _version;             // the latest Preview: older loads finishing late are dropped
        private Timer _delay;

        public CustomerPanel() : this(0) { }

        public CustomerPanel(int customerId)
        {
            InitializeComponent();
            _customerId = customerId;
        }

        /// <summary>U5: a pane that follows the list; it shows nothing until <see cref="Preview"/>.</summary>
        public static CustomerPanel Following() => new CustomerPanel(0, follows: true);

        private CustomerPanel(int customerId, bool follows) : this(customerId) { _follows = follows; }

        public int CustomerId => _customerId;

        /// <summary>
        /// U5: show this row now (name, pills, mobile, the list's numbers) and load the full record after the pause.
        /// </summary>
        public void Preview(int customerId, string name, string status, string segment, string mobile, decimal lifetime, string lastSale)
        {
            var version = ++_version;
            _customerId = customerId;
            _c = null;
            SetHeader(name, status, Formats.Mobile(mobile), avatarName: name);
            SetSecondStatus(segment);
            lblWhy.Visible = pnlMissing.Visible = false;
            btnLogAction.Visible = false;
            UiTheme.SetSummary(pnlSummary, new[]
            {
                Pair("Lifetime value", Formats.Peso(lifetime)), Pair("Sales", "…"), Pair("Last sale", string.IsNullOrEmpty(lastSale) ? "—" : lastSale), Pair("Open complaints", "…"),
            });
            UiTheme.SetKeyValues(pnlDetails, new[] { Pair("Mobile number", Formats.Mobile(mobile)), Pair("Email", "…") });
            lblSecMore.Visible = pnlMore.Visible = false;
            TimelineView.SetTimeline(pnlHistory, new TimelineEntry[0], OpenEntry, "Loading history…");
            Relayout();
            if (_delay == null)
            {
                _delay = new Timer { Interval = Tokens.PaneLoadDelayMs };
                Disposed += (s, e) => _delay.Dispose();
            }
            _delay.Stop();
            _delay.Tag = version;
            _delay.Tick -= Delay_Tick;
            _delay.Tick += Delay_Tick;
            _delay.Start();
        }

        private async void Delay_Tick(object sender, EventArgs e)
        {
            _delay.Stop();
            var version = (int)_delay.Tag;
            if (version != _version || IsDisposed) return;
            try { await LoadAllAsync(version); }
            catch (ApiException ex) { if (version == _version && !IsDisposed) Fail(ex.Message); }
        }

        protected override async Task OnLoadDataAsync()
        {
            HideCloseFooter = true;   // the header's × closes it; no Close footer
            if (_follows) { SetViewOnly(); PrepareChips(); return; }   // waits for Preview
            await LoadAllAsync(_version);
        }

        private void PrepareChips()
        {
            foreach (var chip in flpHistoryChips.Controls.OfType<RadioButton>())
                chip.Visible = Chips.Any(h => h.Chip == chip.Text);   // Retention joins on Standard and up
            flpHistoryChips.AutoSize = true;   // six chips wrap onto a second row
            flpHistoryChips.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flpHistoryChips.MaximumSize = new System.Drawing.Size(flpHistoryChips.Width, 0);
            flpHistoryChips.MinimumSize = new System.Drawing.Size(flpHistoryChips.Width, 0);
        }

        /// <summary>How many full loads (record and history) have started: the U5 check reads it while arrowing through rows.</summary>
        public static int RecordLoads { get; private set; }

        private async Task LoadAllAsync(int version)
        {
            RecordLoads++;
            if (!_follows) { SetViewOnly(); PrepareChips(); }
            // PERF-09: the record brings the history's first page (All); another chip, or an older API, loads its own beside it
            var all = (ChipGroup.SelectedChip(flpHistoryChips) ?? "All") == "All";
            await Task.WhenAll(LoadRecordAsync(version), all ? Task.CompletedTask : LoadHistoryAsync());
            if (version != _version || IsDisposed) return;
            if (all) { if (_c?.History != null) ShowHistory(_c.History, "All", null); else await LoadHistoryAsync(); }
        }

        private async Task LoadRecordAsync(int version)
        {
            var c = await _client.CustomerAsync(_customerId);
            if (version != _version || IsDisposed) return;   // the selection moved on while this loaded
            _c = c;
            var since = _c.FirstSaleDate != null && _c.Status == "Customer" ? $"Customer since {_c.FirstSaleDate:MMM yyyy}" : $"Added {_c.CreatedAt:MMM d, yyyy}";
            var subtitle = string.Join(" · ", new[] { Formats.Mobile(_c.ContactNumber), _c.EmailAddress, since }.Where(x => !string.IsNullOrWhiteSpace(x)));
            SetHeader(_c.CustomerName, _c.Status, subtitle, avatarName: _c.CustomerName);
            SetSecondStatus(_client.SegmentOf(_c));   // New, Active, At risk, Lost (Lab 2)
            var flagged = _client.IsFlagged(_c);
            lblWhy.Visible = flagged;
            lblWhy.Text = flagged ? "Why: " + _c.RiskReasons : "";
            btnRecordSale.Visible = btnLogInteraction.Visible = _c.IsActive;
            await ShowLogActionAsync();

            UiTheme.SetSummary(pnlSummary, new[]
            {
                Pair("Lifetime value", Formats.Peso(_c.LifetimeValue)),
                Pair("Sales", _c.SalesCount.ToString("N0")),
                Pair("Last sale", Formats.ShortDate(_c.LastPurchaseDate)),
                Pair("Open complaints", _c.OpenComplaints.ToString("N0")),
            });
            // flag and nudge: a Required custom field the record still lacks (the short "+ Add contact" skips them)
            pnlMissing.Visible = _c.MissingRequired.Count > 0;
            lblMissing.Text = "Missing: " + string.Join(", ", _c.MissingRequired);
            btnCompleteDetails.Visible = _c.IsActive;
            UiTheme.SetKeyValues(pnlDetails, new[] { Pair("Mobile number", Formats.Mobile(_c.ContactNumber)), Pair("Email", _c.EmailAddress) });
            var more = _c.FieldValues.Where(f => f.IsActive || !string.IsNullOrEmpty(f.Value)).Select(f => Pair(f.Label, f.Value)).ToList();
            lblSecMore.Visible = pnlMore.Visible = more.Count > 0;
            UiTheme.SetKeyValues(pnlMore, more);
            Relayout();
        }

        /// <summary>History: newest first, one kind at a time when a chip is chosen.</summary>
        private async void chipHistory_CheckedChanged(object sender, EventArgs e)
        {
            if (((RadioButton)sender).Checked) await LoadHistoryAsync();
        }

        private async Task LoadHistoryAsync()
        {
            var chip = ChipGroup.SelectedChip(flpHistoryChips) ?? "All";
            var kind = Chips.First(h => h.Chip == chip).Kind;
            var id = _customerId;
            var page = await _client.HistoryAsync(id, kind);
            if (IsDisposed || id != _customerId) return;
            ShowHistory(page, chip, kind);
        }

        private void ShowHistory(Paged<HistoryEntry> page, string chip, string kind)
        {
            TimelineView.SetTimeline(pnlHistory, page.Items.Select(ToEntry), OpenEntry,
                kind == null ? "Nothing here yet. Sales, inquiries and complaints will show up here." : $"No {chip.ToLowerInvariant()} yet.");
            Relayout();
        }

        /// <summary>"Sale · OR 1042", "Complaint · repair came back late", "Waitlist · Fujifilm XF 23mm" (UI Guide S2).</summary>
        private static TimelineEntry ToEntry(HistoryEntry h)
        {
            var when = h.At.ToString("MMM d", CultureInfo.InvariantCulture);
            switch (h.Kind)
            {
                case "Sale":
                    var receipt = FieldRules.ReceiptTitle(h.Ref);   // "OR 1042", "OR-2026-0188", "S-2026-0001"
                    return new TimelineEntry($"Sale · {receipt}", h.Amount != null ? $"{h.Detail} · {Formats.Peso(h.Amount.Value, full: true)}" : h.Detail,
                        when, h.Status, TimelineDot.Amber, value: h);
                case "Complaint":
                    return new TimelineEntry($"Complaint · {h.Detail}", $"{h.Title} · logged by {h.By}", when, h.Status, TimelineDot.Red, "complaint", h);
                case "Waitlist":
                    var item = h.Title.StartsWith("Waiting for ") ? h.Title.Substring(12) : h.Title;
                    return new TimelineEntry($"Waitlist · {item}", $"Waiting since {when}", when, h.Status, value: h);
                case "Feedback":
                    return new TimelineEntry($"Feedback · {h.Title}", h.Detail, when, null, value: h);
                default:
                    return new TimelineEntry($"Inquiry · {h.Title}", string.IsNullOrEmpty(h.Detail) ? $"Logged by {h.By}" : h.Detail, when, h.Status, value: h);
            }
        }

        /// <summary>Each entry opens its own panel (plan 5.4).</summary>
        private void OpenEntry(TimelineEntry entry)
        {
            if (!(entry.Value is HistoryEntry h)) return;
            if (h.Kind == "Sale") Go(new SalePanel(h.Ref));
            else if (h.Kind == "Retention" && int.TryParse(h.Ref, out var actionId)) Go(new ActionPanel(actionId));
            else if (int.TryParse(h.Ref, out var id))
                Go(new InteractionPanel(h.Kind == "Complaint" ? InteractionPanel.Complaint : h.Kind == "Feedback" ? InteractionPanel.Feedback : InteractionPanel.Inquiry, id));
        }

        /// <summary>Sections stack under each other, 20 px apart (plan 8.5).</summary>
        private void Relayout()
        {
            int px(float v) => UiTheme.Px(this, v);
            var y = pnlSummary.Bottom + px(20);
            var under = pnlSummary.Bottom + px(12);
            if (lblWhy.Visible)
            {
                lblWhy.Top = under;
                lblWhy.Height = TextRenderer.MeasureText(lblWhy.Text, lblWhy.Font, new System.Drawing.Size(lblWhy.Width, 0), TextFormatFlags.WordBreak).Height;
                under = lblWhy.Bottom + px(10);
                y = under + px(8);
            }
            if (pnlMissing.Visible) { pnlMissing.Top = under; y = pnlMissing.Bottom + px(20); }
            void place(Control label, Control body, int gap = 8)
            {
                if (!label.Visible) return;
                label.Top = y;
                body.Top = label.Bottom + px(gap);
                y = body.Bottom + px(20);
            }
            place(lblSecDetails, pnlDetails);
            place(lblSecMore, pnlMore);
            lblSecHistory.Top = y;
            flpHistoryChips.Top = lblSecHistory.Bottom + px(8);
            pnlHistory.Top = flpHistoryChips.Bottom + px(4);
        }

        // ---------------- actions ----------------
        /// <summary>Docked (U5), the next panel opens over the screen and this pane stays; otherwise it takes this panel's place.</summary>
        private void Go(SidePanelBase next)
        {
            if (IsDocked) Shared.MainShellForm.Current?.OpenPanel(next);
            else SwitchTo(next);
        }

        /// <summary>Record sale for this customer (F2 on the Customers screen while the pane shows one).</summary>
        public void RecordSaleForThis() { if (_c != null && btnRecordSale.Visible) btnRecordSale_Click(this, EventArgs.Empty); }

        /// <summary>F2 records a sale for this customer (the pane's first action).</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F2 && _c != null && btnRecordSale.Visible) { btnRecordSale_Click(this, EventArgs.Empty); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private PickItem Pick() => new PickItem(_c.CustomerId, _c.CustomerName, _c.ContactNumber, _c.Status) { ShowInitials = true };

        private void btnRecordSale_Click(object sender, EventArgs e)
        {
            if (_c == null) return;
            Go(new RecordSalePanel(Pick()));   // the customer is already filled (plan 5.5)
        }

        private void btnLogInteraction_Click(object sender, EventArgs e)
        {
            if (_c == null) return;
            Go(new LogInteractionPanel(Pick()));   // the customer is already filled (plan 5.7)
        }

        private void btnEdit_Click(object sender, EventArgs e) => Go(new ContactPanel(_customerId));

        // ---------------- Log action (Lab 2): a Manager, Standard and up, a customer At risk or Lost ----------------
        private int? _pendingActionId;

        private async Task ShowLogActionAsync()
        {
            btnLogAction.Visible = false;
            var (show, pending) = await _client.LogActionAsync(_c);
            if (!show) return;
            _pendingActionId = pending;
            btnLogAction.Text = _pendingActionId != null ? "Open action" : "Log action";
            btnLogAction.Visible = true;
            RelayoutHeader();
        }

        private void btnLogAction_Click(object sender, EventArgs e)
        {
            if (_pendingActionId is int id) { Go(new ActionPanel(id)); return; }
            Go(new LogActionPanel(_c.ToRisk(), null));
        }

        private void btnCompleteDetails_Click(object sender, EventArgs e) => Go(new ContactPanel(_customerId));

        // ---------------- formatting ----------------
        private static KeyValuePair<string, string> Pair(string k, string v) => new KeyValuePair<string, string>(k, v);
    }
}
