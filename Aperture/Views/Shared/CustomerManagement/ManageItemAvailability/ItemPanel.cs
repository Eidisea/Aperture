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
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;

namespace Aperture_CRM.Views.Shared.CustomerManagement.ManageItemAvailability
{
    /// <summary>
    /// The item panel (plan 5.9; UI Guide S6): stock at this branch (On hand, Waiting, Last count), a callout when
    /// people are waiting, the waitlist (Waiting → Mark contacted → Sold or Not interested) and the stock history
    /// (counts, sales and voids). Count stock opens the Count stock dialog for this item.
    /// The right-side drawer of the Stock list also shows the unit price, the restock state (Request stock, or On order
    /// with its expected date, which can be set or the request cancelled) and Notify waiting, which marks everyone
    /// still Waiting as Contacted in one click once the item is back in stock.
    /// </summary>
    public partial class ItemPanel : SidePanelBase
    {
        private readonly ManageItemAvailabilityClient _client = new ManageItemAvailabilityClient();

        private const int HistorySize = 8, ClosedShown = 5;
        private readonly int _productId;
        private ItemDetail _item;
        private IList<WaitingCustomer> _waitlist = new List<WaitingCustomer>();

        public ItemPanel() : this(0) { }

        public ItemPanel(int productId)
        {
            InitializeComponent();
            _productId = productId;
            BuildRestock();
            pnlBody.ClientSizeChanged += (s, e) => { if (_item != null && !_fitting) Relayout(); };
        }

        // ---------------- restock and Notify waiting (built at run time; the designer file stays plain) ----------------
        private Button _btnRestock, _btnNotify;
        private Panel _pnlRestock;
        private Label _lblRestock, _lnkEta, _lnkCancel;
        private DateTimePicker _dtpEta;

        private void BuildRestock()
        {
            // the same size and spacing as Count stock (the theme scales all three together)
            _btnRestock = new Button { Name = "btnRestock", Text = "Request stock", Tag = "secondary", Size = new System.Drawing.Size(132, btnCount.Height), Margin = btnCount.Margin, Visible = false };
            _btnNotify = new Button { Name = "btnNotify", Text = "Notify waiting", Tag = "primary", Size = new System.Drawing.Size(144, btnCount.Height), Margin = btnCount.Margin, Visible = false };
            _btnRestock.Click += async (s, e) => await RestockAsync(() => _client.RequestRestockAsync(_productId), "On order. Add the expected date below.");
            _btnNotify.Click += async (s, e) => await NotifyAsync();
            flpActions.Controls.Add(_btnNotify);
            flpActions.Controls.Add(_btnRestock);
            flpActions.Controls.SetChildIndex(_btnNotify, 0);

            _pnlRestock = new Panel { Name = "pnlRestock", Left = pnlSummary.Left, Width = pnlSummary.Width, Height = 64, Anchor = pnlSummary.Anchor, Visible = false };
            _lblRestock = new Label { Name = "lblRestock", AutoSize = false, Left = 0, Top = 0, Width = pnlSummary.Width, Height = 20, AutoEllipsis = true };
            _dtpEta = new DateTimePicker { Name = "dtpEta", Format = DateTimePickerFormat.Custom, CustomFormat = "MMM d, yyyy", Left = 0, Top = 26, Width = 150 };
            _lnkEta = new Label { Name = "lnkEta", Text = "Save expected date", Tag = "link", AutoSize = true, Top = 30, Cursor = Cursors.Hand };
            _lnkCancel = new Label { Name = "lnkCancelRestock", Text = "Cancel request", Tag = "link", AutoSize = true, Top = 30, Cursor = Cursors.Hand };
            _lnkEta.Click += async (s, e) => await RestockAsync(() => _client.RequestRestockAsync(_productId, _item?.Restock?.Quantity, _dtpEta.Value.Date), "Expected date saved.");
            _lnkCancel.Click += async (s, e) => await RestockAsync(() => _client.CancelRestockAsync(_productId), "Stock request cancelled.");
            _pnlRestock.Controls.AddRange(new Control[] { _lblRestock, _dtpEta, _lnkEta, _lnkCancel });
            pnlBody.Controls.Add(_pnlRestock);
        }

        private void ShowRestock(bool service)
        {
            var r = _item.Restock;
            _btnRestock.Visible = !service && r == null;
            var waitingNow = _waitlist.Count(w => w.WaitlistStatus == "Waiting");
            _btnNotify.Visible = !service && _item.QuantityOnHand > 0 && waitingNow > 0;
            _btnNotify.Text = waitingNow == 1 ? "Notify 1 waiting" : $"Notify {waitingNow} waiting";
            // the theme sized Count stock for this screen; the two added buttons match it (height, and width to fit)
            foreach (var b in new[] { _btnRestock, _btnNotify })
            {
                b.Margin = btnCount.Margin;
                b.Size = new System.Drawing.Size(Math.Max(btnCount.Width, TextRenderer.MeasureText(b.Text, b.Font).Width + UiTheme.Px(this, 40)), btnCount.Height);
            }
            _pnlRestock.Visible = !service && r != null;
            if (r == null) return;
            var by = string.IsNullOrEmpty(r.RequestedByName) ? "" : " by " + FieldRules.FirstName(r.RequestedByName);
            _lblRestock.Text = $"On order{(r.ExpectedOn is DateTime eta ? " · ETA " + eta.ToString("MMM d", CultureInfo.InvariantCulture) : " · no expected date yet")}"
                + $"{(r.Quantity is int q ? $" · {q} ordered" : "")} · requested {Day(r.RequestedAt).ToLowerInvariant()}{by}";
            _dtpEta.MinDate = DateTime.Today;
            _dtpEta.Value = r.ExpectedOn is DateTime d && d >= DateTime.Today ? d : DateTime.Today.AddDays(7);
            int px(float v) => UiTheme.Px(this, v);
            _lblRestock.Width = _pnlRestock.Width;
            _lblRestock.Height = _lblRestock.PreferredHeight;
            _dtpEta.Top = _lblRestock.Bottom + px(6);
            _lnkEta.Left = _dtpEta.Right + px(12);
            _lnkCancel.Left = _lnkEta.Right + px(16);
            _lnkEta.Top = _lnkCancel.Top = _dtpEta.Top + (_dtpEta.Height - _lnkEta.Height) / 2;
            _pnlRestock.Height = _dtpEta.Bottom + px(2);
        }

        private async Task RestockAsync(Func<Task> call, string done)
        {
            try
            {
                await call();
                AppEvents.Raise(AppEvents.Stock);
                await LoadItemAsync();
                UiTheme.ShowMessage(lblMessage, done, isError: false);
            }
            catch (ApiException ex) { Fail(ex.Message); }
        }

        private async Task NotifyAsync()
        {
            try
            {
                var n = await _client.NotifyWaitingAsync(_productId);
                AppEvents.Raise(AppEvents.Interactions);   // Follow-ups, Home and the sidebar counts
                await LoadItemAsync();
                UiTheme.ShowMessage(lblMessage, n == 1 ? "1 customer marked contacted." : $"{n} customers marked contacted.", isError: false);
            }
            catch (ApiException ex) { Fail(ex.Message); }
        }

        protected override async Task OnLoadDataAsync()
        {
            SetViewOnly();
            await LoadItemAsync();
        }

        private async Task LoadItemAsync()
        {
            var (item, waitlist, history) = await _client.ItemAsync(_productId, HistorySize);
            _item = item;
            _waitlist = waitlist ?? new List<WaitingCustomer>();
            var service = _item.Kind == "Service";
            ShowRestock(service);   // before SetHeader: the header lays out the action buttons

            var counted = _item.LastCount == null ? "not counted yet"
                : $"counted {Day(_item.LastCount.CountedAt).ToLowerInvariant()} by {FieldRules.FirstName(_item.LastCount.CountedByName)}";
            SetHeader(_item.ProductName, service ? "Service" : Lookups.StatusLabel(_item.Availability),
                $"{_item.CategoryName ?? "No category"} · {(service ? "a service has no stock" : counted)}");
            btnCount.Visible = !service;

            UiTheme.SetSummary(pnlSummary, new[]
            {
                Pair("On hand", service ? "—" : _item.QuantityOnHand.ToString("N0", CultureInfo.InvariantCulture)),
                Pair("Unit price", _item.UnitPrice > 0 ? Formats.Peso(_item.UnitPrice, full: true) : "—"),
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

            ShowWaitlist(waitlist);
            ShowHistory(history);
            Relayout();
        }

        private void ShowWaitlist(IList<WaitingCustomer> rows)
        {
            bool open(WaitingCustomer w) => ManageItemAvailabilityClient.IsOpen(w);
            var shown = rows.Where(open).OrderBy(w => w.CreatedAt)
                .Concat(rows.Where(w => !open(w)).OrderByDescending(w => w.CreatedAt).Take(ClosedShown));
            TimelineView.SetTimeline(pnlWaitlist, shown.Select(w => new TimelineEntry(w.CustomerName,
                    $"{(string.IsNullOrEmpty(w.ContactNumber) ? "no mobile" : Formats.Mobile(w.ContactNumber))} · waiting since {w.CreatedAt.ToString("MMM d", CultureInfo.InvariantCulture)}",
                    null, w.WaitlistStatus, open(w) ? TimelineDot.Amber : TimelineDot.Plain, value: w)
                {
                    Actions = _client.WaitlistActions(w.WaitlistStatus)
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
                case "Sale": return $"{FieldRules.ReceiptTitle(m.ReceiptNo)} · {m.CustomerName}";
                case "Void": return $"{FieldRules.ReceiptTitle(m.ReceiptNo)} voided · {m.CustomerName}";
                default: return "";
            }
        }

        /// <summary>
        /// Every section as wide as the body's visible area (less the same gutter on the right as on the left), so nothing
        /// reaches past it: at 150 % a few pixels did, and the body showed a stray horizontal scroll bar at the bottom.
        /// </summary>
        private void FitWidths()
        {
            var width = Math.Max(0, pnlBody.ClientSize.Width - pnlSummary.Left * 2);
            foreach (var c in new Control[] { pnlSummary, pnlCallout, pnlWaitlist, pnlHistory, lblHistoryMore, _pnlRestock })
            {
                c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                if (c.Width != width) c.Width = width;
            }
            lblCallout.Width = Math.Max(0, pnlCallout.ClientSize.Width - lblCallout.Left * 2);
            _lblRestock.Width = width;
        }

        private bool _fitting;

        private void Relayout()
        {
            int px(float v) => UiTheme.Px(this, v);
            if (!_fitting)
            {
                _fitting = true;
                try { FitWidths(); } finally { _fitting = false; }
            }
            var y = pnlSummary.Bottom + px(16);
            if (_pnlRestock.Visible) { _pnlRestock.Top = y; y = _pnlRestock.Bottom + px(16); }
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
            try
            {
                var status = await _client.WaitlistStepAsync(w.InquiryId, action);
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


        private static KeyValuePair<string, string> Pair(string k, string v) => new KeyValuePair<string, string>(k, v);
    }
}
