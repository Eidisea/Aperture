using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Log_Customer_Interaction;
using Aperture_CRM.Views.Record_Customer_Transaction;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Manage_Item_Availability
{
    /// <summary>
    /// The item panel (plan 5.9; UI Guide S6): stock at this branch (On hand, Waiting, Last count), a callout when
    /// people are waiting, the waitlist (Waiting → Mark contacted → Sold or Not interested) and the stock history
    /// (counts, sales and voids). Count stock opens the Count stock dialog for this item.
    /// </summary>
    public partial class ItemPanel : SidePanelBase
    {
        private const int HistorySize = 8, ClosedShown = 5;
        private readonly int _productId;
        private ItemDetail _item;

        public ItemPanel() : this(0) { }

        public ItemPanel(int productId)
        {
            InitializeComponent();
            _productId = productId;
        }

        protected override async Task OnLoadDataAsync()
        {
            SetViewOnly();
            await LoadItemAsync();
        }

        private async Task LoadItemAsync()
        {
            var detail = ApiClient.GetAsync<ItemDetail>($"tenant/items/{_productId}");
            var waitlist = ApiClient.GetAsync<Paged<WaitingCustomer>>($"tenant/items/{_productId}/waitlist?status=All&page=1&size=100");
            var history = ApiClient.GetAsync<Paged<StockMove>>($"tenant/items/{_productId}/history?page=1&size={HistorySize}");
            await Task.WhenAll(detail, waitlist, history);
            _item = detail.Result;
            var service = _item.Kind == "Service";

            var counted = _item.LastCount == null ? "not counted yet"
                : $"counted {Day(_item.LastCount.CountedAt).ToLowerInvariant()} by {FirstName(_item.LastCount.CountedByName)}";
            SetHeader(_item.ProductName, service ? "Service" : Lookups.StatusLabel(_item.Availability),
                $"{_item.CategoryName ?? "No category"} · {(service ? "a service has no stock" : counted)}");
            btnCount.Visible = !service;

            UiTheme.SetSummary(pnlSummary, new[]
            {
                Pair("On hand", service ? "—" : _item.QuantityOnHand.ToString("N0", CultureInfo.InvariantCulture)),
                Pair("Waiting", _item.WaitingCustomers.ToString("N0", CultureInfo.InvariantCulture)),
                Pair("Last count", _item.LastCount == null ? "—" : Day(_item.LastCount.CountedAt)),
            });

            // who is waiting: in Follow-ups now (back in stock), or once it is counted back in
            var waiting = _item.WaitingCustomers;
            pnlCallout.Visible = waiting > 0;
            var people = waiting == 1 ? "1 person is" : $"{waiting} people are";
            lblCallout.Text = _item.QuantityOnHand > 0
                ? $"{people} waiting for this item. They're in Follow-ups under Ready to call."
                : $"{people} waiting for this item. When a count puts it back in stock, they move to Follow-ups under Ready to call.";

            ShowWaitlist(waitlist.Result.Items);
            ShowHistory(history.Result);
            Relayout();
        }

        private void ShowWaitlist(IList<WaitingCustomer> rows)
        {
            bool open(WaitingCustomer w) => w.WaitlistStatus == "Waiting" || w.WaitlistStatus == "Contacted";
            var shown = rows.Where(open).OrderBy(w => w.CreatedAt)
                .Concat(rows.Where(w => !open(w)).OrderByDescending(w => w.CreatedAt).Take(ClosedShown));
            TimelineView.SetTimeline(pnlWaitlist, shown.Select(w => new TimelineEntry(w.CustomerName,
                    $"{(string.IsNullOrEmpty(w.ContactNumber) ? "no mobile" : w.ContactNumber)} · waiting since {w.CreatedAt.ToString("MMM d", CultureInfo.InvariantCulture)}",
                    null, w.WaitlistStatus, open(w) ? TimelineDot.Amber : TimelineDot.Plain, value: w)
                {
                    Actions = w.WaitlistStatus == "Waiting" ? new[] { "Mark contacted" }
                        : w.WaitlistStatus == "Contacted" ? new[] { "Sold", "Not interested" } : null
                }),
                e => SwitchTo(new InteractionPanel(InteractionPanel.Inquiry, ((WaitingCustomer)e.Value).InquiryId)),
                "Nobody is waiting for this item.", OnWaitlistAction);
        }

        private void ShowHistory(Paged<StockMove> page)
        {
            TimelineView.SetTimeline(pnlHistory, page.Items.Select(m => new TimelineEntry(MoveTitle(m), MoveDetail(m),
                Day(m.At) + " · " + m.At.ToString("h:mm tt", CultureInfo.InvariantCulture))), null, "No counts or sales yet.");
            lblHistoryMore.Text = page.Total > page.Items.Count ? $"Showing the latest {page.Items.Count} of {page.Total}." : "";
            lblHistoryMore.Visible = lblHistoryMore.Text.Length > 0;
        }

        private static string MoveTitle(StockMove m)
        {
            switch (m.Kind)
            {
                case "Start": return $"Added with {m.Quantity} on hand";
                case "Count": return $"Counted {m.Quantity} on hand";
                case "Sale": return $"Sold {m.Quantity}";
                case "Void": return $"Put back {m.Quantity}";
                default: return m.Kind;
            }
        }

        private static string MoveDetail(StockMove m)
        {
            switch (m.Kind)
            {
                case "Start": return m.ByName;
                case "Count": return m.PreviousQty is int was && was != m.Quantity ? $"{m.ByName} · was {was}" : $"{m.ByName} · no change";
                case "Sale": return $"{Lookups.ReceiptTitle(m.ReceiptNo)} · {m.CustomerName}";
                case "Void": return $"{Lookups.ReceiptTitle(m.ReceiptNo)} voided · {m.CustomerName}";
                default: return "";
            }
        }

        private void Relayout()
        {
            int px(float v) => UiTheme.Px(this, v);
            var y = pnlSummary.Bottom + px(16);
            if (pnlCallout.Visible) { pnlCallout.Top = y; y = pnlCallout.Bottom + px(20); }
            lblSecWaitlist.Top = y;
            pnlWaitlist.Top = lblSecWaitlist.Bottom + px(8);
            lblSecHistory.Top = pnlWaitlist.Bottom + px(20);
            pnlHistory.Top = lblSecHistory.Bottom + px(8);
            lblHistoryMore.Top = pnlHistory.Bottom + px(8);
        }

        // ---------------- waitlist actions ----------------
        private async void OnWaitlistAction(TimelineEntry entry, string action)
        {
            var w = (WaitingCustomer)entry.Value;
            if (action == "Sold")
            {
                // Record sale with the customer and the item filled in; saving closes the entry as Sold
                SwitchTo(new RecordSalePanel(new PickItem(w.CustomerId, w.CustomerName, w.ContactNumber, "Contact") { ShowInitials = true },
                    _item.ToAvailability()));
                return;
            }
            var status = action == "Mark contacted" ? "Contacted" : "Not interested";
            try
            {
                await ApiClient.PostAsync<object>($"tenant/waitlist/{w.InquiryId}/status", new { status });
                AppEvents.Raise(AppEvents.Interactions);   // Follow-ups, Home and the sidebar counts
                await LoadItemAsync();
                UiTheme.ShowMessage(lblMessage, $"{w.CustomerName}: {status}.", isError: false);
            }
            catch (ApiException ex) { Fail(ex.Message); }
        }

        private async void btnCount_Click(object sender, EventArgs e)
        {
            if (_item == null || !CountStockDialog.Run(FindForm(), _item.ToAvailability())) return;
            try { await LoadItemAsync(); }
            catch (ApiException ex) { Fail(ex.Message); }
        }

        // ---------------- words ----------------
        private static string Day(DateTime at) =>
            at.Date == DateTime.Today ? "Today" : at.Date == DateTime.Today.AddDays(-1) ? "Yesterday"
            : at.ToString(at.Year == DateTime.Today.Year ? "MMM d" : "MMM d, yyyy", CultureInfo.InvariantCulture);

        private static string FirstName(string name) => (name ?? "").Split(' ').FirstOrDefault(p => p.Length > 0) ?? name;

        private static KeyValuePair<string, string> Pair(string k, string v) => new KeyValuePair<string, string>(k, v);
    }
}
