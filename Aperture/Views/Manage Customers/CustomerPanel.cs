using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Log_Customer_Interaction;
using Aperture_CRM.Views.Manage_Retention_Actions;
using Aperture_CRM.Views.Record_Customer_Transaction;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Manage_Customers
{
    /// <summary>
    /// The customer panel (plan 5.4, UI Guide S2): header with name, Contact/Customer pill, mobile · email and
    /// "Customer since"; Record sale, Log interaction, Edit; the summary row; Details and Additional details;
    /// one History timeline with chips to show one kind.
    /// </summary>
    public partial class CustomerPanel : SidePanelBase
    {
        private static readonly (string Chip, string Kind)[] HistoryChips =
        {
            ("All", null), ("Sales", "Sale"), ("Inquiries", "Inquiry"), ("Complaints", "Complaint"), ("Waitlist", "Waitlist"), ("Feedback", "Feedback")
        };

        /// <summary>The history chips: Retention joins them on Standard and up (Lab 2).</summary>
        private static (string Chip, string Kind)[] Chips =>
            Features.StandardOrUp ? HistoryChips.Concat(new[] { ("Retention", "Retention") }).ToArray() : HistoryChips;

        private readonly int _customerId;
        private CustomerDetail _c;

        public CustomerPanel() : this(0) { }

        public CustomerPanel(int customerId)
        {
            InitializeComponent();
            _customerId = customerId;
        }

        public int CustomerId => _customerId;

        protected override async Task OnLoadDataAsync()
        {
            SetViewOnly();
            ChipGroup.SetChips(flpHistoryChips, Chips.Select(h => h.Chip), "All");
            flpHistoryChips.AutoSize = true;   // six chips wrap onto a second row
            flpHistoryChips.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flpHistoryChips.MaximumSize = new System.Drawing.Size(flpHistoryChips.Width, 0);
            flpHistoryChips.MinimumSize = new System.Drawing.Size(flpHistoryChips.Width, 0);
            foreach (var chip in flpHistoryChips.Controls.OfType<RadioButton>())
                chip.CheckedChanged += async (s, e) => { if (((RadioButton)s).Checked) await LoadHistoryAsync(); };
            await Task.WhenAll(LoadRecordAsync(), LoadHistoryAsync());   // the record and its history load together
        }

        private async Task LoadRecordAsync()
        {
            _c = await Lookups.CustomerAsync(_customerId);
            var since = _c.FirstSaleDate != null && _c.Status == "Customer" ? $"Customer since {_c.FirstSaleDate:MMM yyyy}" : $"Added {_c.CreatedAt:MMM d, yyyy}";
            var subtitle = string.Join(" · ", new[] { _c.ContactNumber, _c.EmailAddress, since }.Where(x => !string.IsNullOrWhiteSpace(x)));
            SetHeader(_c.CustomerName, _c.Status, subtitle, avatarName: _c.CustomerName);
            SetSecondStatus(Features.StandardOrUp ? _c.Segment : null);   // New, Active, At risk, Lost (Lab 2)
            var flagged = Features.StandardOrUp && !string.IsNullOrEmpty(_c.RiskReasons) && (_c.Segment == "At risk" || _c.Segment == "Lost");
            lblWhy.Visible = flagged;
            lblWhy.Text = flagged ? "Why: " + _c.RiskReasons : "";
            btnRecordSale.Visible = btnLogInteraction.Visible = _c.IsActive;
            await ShowLogActionAsync();

            UiTheme.SetSummary(pnlSummary, new[]
            {
                Pair("Lifetime value", Peso(_c.LifetimeValue)),
                Pair("Sales", _c.SalesCount.ToString("N0")),
                Pair("Last sale", ShortDate(_c.LastPurchaseDate)),
                Pair("Open complaints", _c.OpenComplaints.ToString("N0")),
            });
            // flag and nudge: a Required custom field the record still lacks (the short "+ Add contact" skips them)
            pnlMissing.Visible = _c.MissingRequired.Count > 0;
            lblMissing.Text = "Missing: " + string.Join(", ", _c.MissingRequired);
            btnCompleteDetails.Visible = _c.IsActive;
            UiTheme.SetKeyValues(pnlDetails, new[] { Pair("Mobile number", _c.ContactNumber), Pair("Email", _c.EmailAddress) });
            var more = _c.FieldValues.Where(f => f.IsActive || !string.IsNullOrEmpty(f.Value)).Select(f => Pair(f.Label, f.Value)).ToList();
            lblSecMore.Visible = pnlMore.Visible = more.Count > 0;
            UiTheme.SetKeyValues(pnlMore, more);
            Relayout();
        }

        /// <summary>History: newest first, one kind at a time when a chip is chosen.</summary>
        private async Task LoadHistoryAsync()
        {
            var chip = ChipGroup.SelectedChip(flpHistoryChips) ?? "All";
            var kind = Chips.First(h => h.Chip == chip).Kind;
            var page = await ApiClient.GetAsync<Paged<HistoryEntry>>(Lookups.Url($"tenant/customers/{_customerId}/history", null, 1, 50, ("kind", kind)));
            if (IsDisposed) return;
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
                    var receipt = h.Ref.Length > 0 && char.IsDigit(h.Ref[0]) ? "OR " + h.Ref : h.Ref;   // "OR 1042", "OR-2026-0188", "S-2026-0001"
                    return new TimelineEntry($"Sale · {receipt}", h.Amount != null ? $"{h.Detail} · {Peso(h.Amount.Value, full: true)}" : h.Detail,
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
            if (h.Kind == "Sale") SwitchTo(new SalePanel(h.Ref));
            else if (h.Kind == "Retention" && int.TryParse(h.Ref, out var actionId)) SwitchTo(new ActionPanel(actionId));
            else if (int.TryParse(h.Ref, out var id))
                SwitchTo(new InteractionPanel(h.Kind == "Complaint" ? InteractionPanel.Complaint : h.Kind == "Feedback" ? InteractionPanel.Feedback : InteractionPanel.Inquiry, id));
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
        private PickItem Pick() => new PickItem(_c.CustomerId, _c.CustomerName, _c.ContactNumber, _c.Status) { ShowInitials = true };

        private void btnRecordSale_Click(object sender, EventArgs e)
        {
            if (_c == null) return;
            SwitchTo(new RecordSalePanel(Pick()));   // the customer is already filled (plan 5.5)
        }

        private void btnLogInteraction_Click(object sender, EventArgs e)
        {
            if (_c == null) return;
            SwitchTo(new LogInteractionPanel(Pick()));   // the customer is already filled (plan 5.7)
        }

        private void btnEdit_Click(object sender, EventArgs e) => SwitchTo(new ContactPanel(_customerId));

        // ---------------- Log action (Lab 2): a Manager, Standard and up, a customer At risk or Lost ----------------
        private int? _pendingActionId;

        private async Task ShowLogActionAsync()
        {
            var flagged = _c.Segment == "At risk" || _c.Segment == "Lost";
            btnLogAction.Visible = false;
            if (!Features.StandardOrUp || !Session.IsInRole(Roles.Manager) || !_c.IsActive || !flagged) return;
            var pending = await ApiClient.GetAsync<Paged<RetentionActionView>>($"tenant/retention/actions?customerId={_customerId}&status=Pending&page=1&size=1");
            _pendingActionId = pending.Items.FirstOrDefault()?.ActionId;
            btnLogAction.Text = _pendingActionId != null ? "Open action" : "Log action";
            btnLogAction.Visible = true;
        }

        private void btnLogAction_Click(object sender, EventArgs e)
        {
            if (_pendingActionId is int id) { SwitchTo(new ActionPanel(id)); return; }
            SwitchTo(new LogActionPanel(new RiskRow
            {
                CustomerId = _c.CustomerId, CustomerName = _c.CustomerName, Segment = _c.Segment, LifetimeValue = _c.LifetimeValue,
                LastSaleAt = _c.LastPurchaseDate ?? DateTime.Today, Reasons = _c.RiskReasons
            }, null));
        }

        private void btnCompleteDetails_Click(object sender, EventArgs e) => SwitchTo(new ContactPanel(_customerId));

        // ---------------- formatting ----------------
        private static KeyValuePair<string, string> Pair(string k, string v) => new KeyValuePair<string, string>(k, v);

        /// <summary>₱184,370 in the summary row (whole pesos), ₱92,990.00 in lists.</summary>
        public static string Peso(decimal amount, bool full = false) =>
            "₱" + amount.ToString(full || amount != Math.Round(amount) ? "#,##0.00" : "#,##0", CultureInfo.InvariantCulture);

        /// <summary>"Today", "Nov 2", or "—".</summary>
        public static string ShortDate(DateTime? date) =>
            date == null ? "—" : date.Value.Date == DateTime.Today ? "Today" : date.Value.ToString(date.Value.Year == DateTime.Today.Year ? "MMM d" : "MMM d, yyyy", CultureInfo.InvariantCulture);
    }
}
