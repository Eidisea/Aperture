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
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Rules;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;

namespace Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction
{
    /// <summary>
    /// The interaction panel (plan 5.8): one inquiry, waitlist entry, complaint or feedback with its fields, its history
    /// of status changes, and Change status offering only the next allowed statuses. Resolving a complaint needs
    /// resolution notes; on a High complaint only a Manager can resolve, so Staff see Mark in progress.
    /// </summary>
    public partial class InteractionPanel : SidePanelBase
    {
        private readonly LogCustomerInteractionClient _client = new LogCustomerInteractionClient();
        private readonly RecordCustomerTransactionClient _sales = new RecordCustomerTransactionClient();

        public const string Inquiry = "Inquiry", Complaint = "Complaint", Feedback = "Feedback";

        private readonly string _kind;
        private readonly int _id;
        private int _customerId;
        private string _customerName;
        private InquiryView _inquiry;
        private ComplaintView _complaint;

        public InteractionPanel() : this(Inquiry, 0) { }

        public InteractionPanel(string kind, int id)
        {
            InitializeComponent();
            _kind = kind;
            _id = id;
        }

        protected override async Task OnLoadDataAsync() => await LoadRecordAsync();

        private async Task LoadRecordAsync()
        {
            var info = new List<KeyValuePair<string, string>>();
            DateTime loggedAt;
            string loggedBy, title, status, statusKind = null;
            switch (_kind)
            {
                case Complaint:
                    var c = _complaint = await _client.ComplaintAsync(_id);
                    _customerId = c.CustomerId; _customerName = c.CustomerName;
                    title = $"Complaint · {c.ComplaintTypeName}";
                    status = Lookups.StatusLabel(c.Status); statusKind = "complaint";
                    loggedAt = c.CreatedAt; loggedBy = c.CreatedByName;
                    info.Add(Pair("Customer", c.CustomerName));
                    info.Add(Pair("Priority", c.Priority));
                    info.Add(Pair("What happened", c.Details));
                    if (!string.IsNullOrEmpty(c.ReceiptNo)) info.Add(Pair("Related sale", FieldRules.ReceiptTitle(c.ReceiptNo)));
                    if (!string.IsNullOrEmpty(c.ResolutionNotes)) info.Add(Pair("Resolution notes", c.ResolutionNotes));
                    if (c.ResolvedAt != null) info.Add(Pair("Resolved", $"{c.ResolvedAt:MMM d, yyyy} by {c.ResolvedByName}"));
                    break;
                case Feedback:
                    var f = await _client.FeedbackAsync(_id);
                    _customerId = f.CustomerId; _customerName = f.CustomerName;
                    title = $"Feedback · {f.Rating} of 5";
                    status = null;
                    loggedAt = f.CreatedAt; loggedBy = f.CreatedByName;
                    info.Add(Pair("Customer", f.CustomerName));
                    info.Add(Pair("Rating", $"{f.Stars}  {f.Rating} of 5"));
                    info.Add(Pair("Comment", f.Comment));
                    break;
                default:
                    var q = _inquiry = await _client.InquiryAsync(_id);
                    _customerId = q.CustomerId; _customerName = q.CustomerName;
                    var onWaitlist = !string.IsNullOrEmpty(q.WaitlistStatus);
                    title = onWaitlist ? $"Waitlist · {q.ProductName}" : "Inquiry";
                    status = onWaitlist ? q.WaitlistStatus : Lookups.StatusLabel(q.Status);
                    loggedAt = q.CreatedAt; loggedBy = q.CreatedByName;
                    info.Add(Pair("Customer", q.CustomerName));
                    info.Add(Pair("What they asked", q.Subject));
                    if (!string.IsNullOrEmpty(q.ProductName)) info.Add(Pair("Item", q.ProductName));
                    if (!string.IsNullOrEmpty(q.CategoryName)) info.Add(Pair("Category", q.CategoryName));
                    info.Add(Pair("Channel", q.Channel));
                    if (onWaitlist) info.Add(Pair("Inquiry status", Lookups.StatusLabel(q.Status)));
                    if (!string.IsNullOrEmpty(q.ConvertedReceiptNo)) info.Add(Pair("The sale it became", FieldRules.ReceiptTitle(q.ConvertedReceiptNo)));
                    break;
            }
            SetHeader(title, status, $"{_customerName} · logged {loggedAt.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)} by {loggedBy}", statusKind);
            btnCustomer.Text = $"Open {_customerName}";
            UiTheme.SetKeyValues(pnlInfo, info);

            // the history of status changes, oldest first; "Logged" comes from the record itself
            var steps = new List<TimelineEntry>();
            var changes = await _client.ChangesAsync(_kind, _id);
            var created = changes.FirstOrDefault(ch => ch.FromStatus == null && Math.Abs((ch.ChangedAt - loggedAt).TotalMinutes) < 2);
            steps.Add(new TimelineEntry(_kind == Feedback ? "Feedback recorded" : $"Logged as {Lookups.StatusLabel(created?.ToStatus ?? "Open")}",
                $"by {loggedBy}", loggedAt.ToString("MMM d", CultureInfo.InvariantCulture), null, TimelineDot.Plain));
            foreach (var ch in changes.Where(ch => ch != created))
                steps.Add(new TimelineEntry($"Changed to {Lookups.StatusLabel(ch.ToStatus)}",
                    string.IsNullOrEmpty(ch.Notes) ? $"by {ch.ChangedByName}" : $"by {ch.ChangedByName} · {ch.Notes}",
                    ch.ChangedAt.ToString("MMM d", CultureInfo.InvariantCulture), Lookups.StatusLabel(ch.ToStatus),
                    ch.ToStatus == "Resolved" || ch.ToStatus == "Sold" || ch.ToStatus == "Converted" ? TimelineDot.Amber : TimelineDot.Plain,
                    _kind == Complaint ? "complaint" : null));
            TimelineView.SetTimeline(pnlHistory, steps);

            ShowNextStatuses();
            Relayout();
        }

        /// <summary>Only the next allowed statuses (plan 5.8); Staff on a High complaint get Mark in progress only.</summary>
        private void ShowNextStatuses()
        {
            var (next, managerOnly, canRecordSale) = _client.NextStatuses(_complaint, _inquiry);
            btnRecordSale.Visible = canRecordSale;
            pnlManagerNote.Visible = managerOnly;
            cboNext.Items.Clear();
            foreach (var n in next) cboNext.Items.Add(n);
            var any = next.Count > 0;
            lblSecChange.Visible = any || managerOnly;
            lblNext.Visible = cboNext.Visible = any;
            lblNotes.Visible = txtNotes.Visible = any && _complaint != null;
            if (any) cboNext.SelectedIndex = 0;
            UpdateAction();
            if (!any) SetViewOnly();
        }

        private void cboNext_SelectionChangeCommitted(object sender, EventArgs e) => UpdateAction();

        private async void UpdateAction()
        {
            var n = cboNext.SelectedItem as NextStatus;
            var converting = IsConverting(n);
            lblConvertedReceiptNo.Visible = cboConvertedReceiptNo.Visible = lblReceiptHelp.Visible = converting;
            UiTheme.SetFieldError(cboConvertedReceiptNo, null);
            if (converting) await LoadReceiptsAsync();
            btnSave.Text = n?.Action ?? "Change status";
            lblNotes.Text = n?.Value == "Resolved" ? "Resolution notes" : "Notes (optional)";
            UiTheme.SetFieldError(txtNotes, null);
            Relayout();
        }

        // ---------------- Mark converted: the sale it became (Phase 7) ----------------
        private List<SaleSummary> _receipts;
        private const string NoReceipt = "No receipt";

        private bool IsConverting(NextStatus n) => _inquiry != null && n != null && !n.Waitlist && n.Value == "Converted";

        /// <summary>The customer's recorded receipts, newest first, once per panel; "No receipt" stays first and picked.</summary>
        private async Task LoadReceiptsAsync()
        {
            if (_receipts == null)
            {
                lblReceiptHelp.Text = "Loading their receipts…";
                try { _receipts = await _sales.ReceiptsOfAsync(_customerId); }
                catch (ApiException) { _receipts = new List<SaleSummary>(); }
                if (IsDisposed) return;
            }
            var picked = cboConvertedReceiptNo.SelectedItem as string;
            cboConvertedReceiptNo.BindStrings(new[] { NoReceipt }.Concat(_receipts.Select(RecordCustomerTransactionClient.ReceiptText)), picked ?? NoReceipt);
            cboConvertedReceiptNo.Enabled = _receipts.Count > 0;
            lblReceiptHelp.Text = _receipts.Count == 0
                ? $"{FieldRules.FirstName(_customerName ?? "")} has no recorded sales yet. Mark it converted now, or record the sale first."
                : "Link the receipt so the sale counts toward this inquiry.";
            Relayout();
        }

        private string PickedReceiptNo()
        {
            var i = cboConvertedReceiptNo.SelectedIndex - 1;   // 0 is "No receipt"
            return _receipts != null && i >= 0 && i < _receipts.Count ? _receipts[i].ReceiptNo : null;
        }

        private void cboConvertedReceiptNo_SelectionChangeCommitted(object sender, EventArgs e) => UiTheme.SetFieldError(cboConvertedReceiptNo, null);

        protected override async Task<bool> SaveAsync()
        {
            if (!(cboNext.SelectedItem is NextStatus n)) return false;
            try
            {
                await _client.ChangeStatusAsync(_complaint != null, _id, n, txtNotes.Text, IsConverting(n) ? PickedReceiptNo() : null);
            }
            catch (ApiException ex) when (ex.Field == "convertedReceiptNo" || (ex.Errors.ContainsKey("convertedReceiptNo")))
            {
                UiTheme.SetFieldError(cboConvertedReceiptNo, ex.Errors.TryGetValue("convertedReceiptNo", out var m) ? m : ex.Message);
                Relayout();
                cboConvertedReceiptNo.Focus();
                return false;
            }
            catch (InputException ex)
            {
                UiTheme.SetFieldError(txtNotes, ex.Message);
                Relayout();
                txtNotes.Focus();
                return false;
            }
            catch (ApiException ex) when (ex.IsForbidden)
            {
                pnlManagerNote.Visible = true;
                Relayout();
                return false;
            }
            SavedMessage = $"Changed to {n.Label}.";
            AppEvents.Raise(AppEvents.Interactions);
            txtNotes.Clear();
            BeginInvoke(new Action(async () =>
            {
                try
                {
                    _complaint = null; _inquiry = null; _receipts = null;
                    await LoadRecordAsync();
                    if (cboNext.Items.Count > 0) ResumeEditing($"Changed to {n.Label}.");
                }
                catch (ApiException ex) { Fail(ex.Message); }
            }));
            return true;
        }

        // ---------------- actions ----------------
        private void btnCustomer_Click(object sender, EventArgs e) => SwitchTo(new CustomerPanel(_customerId));

        /// <summary>Sold: Record sale with the customer and the item filled in; saving closes the entry as Sold (plan 5.3).</summary>
        private async void btnRecordSale_Click(object sender, EventArgs e)
        {
            if (_inquiry?.ProductId == null) return;
            var item = await _sales.AvailabilityAsync(_inquiry.ProductId.Value);
            SwitchTo(new RecordSalePanel(new PickItem(_customerId, _customerName, null, "Contact") { ShowInitials = true }, item));
        }

        private void Relayout()
        {
            int px(float v) => UiTheme.Px(this, v);
            lblSecHistory.Top = pnlInfo.Bottom + px(20);
            pnlHistory.Top = lblSecHistory.Bottom + px(8);
            var y = pnlHistory.Bottom + px(20);
            lblSecChange.Top = y;
            y = lblSecChange.Bottom + px(8);
            if (pnlManagerNote.Visible) { pnlManagerNote.Top = y; y = pnlManagerNote.Bottom + px(12); }
            lblNext.Top = y;
            cboNext.Top = lblNext.Bottom + px(6);
            var below = cboNext.Bottom;
            if (cboConvertedReceiptNo.Visible)
            {
                lblConvertedReceiptNo.Top = cboNext.Bottom + px(14);
                cboConvertedReceiptNo.Top = lblConvertedReceiptNo.Bottom + px(6);
                below = cboConvertedReceiptNo.Bottom + px(4);
                if (errConvertedReceiptNo.Text.Length > 0) { errConvertedReceiptNo.Top = below; below = errConvertedReceiptNo.Bottom + px(2); }
                lblReceiptHelp.Top = below + px(4);
                below = lblReceiptHelp.Bottom;
            }
            lblNotes.Top = below + px(14);
            txtNotes.Top = lblNotes.Bottom + px(10);
            errNotes.Top = txtNotes.Bottom + px(8);
            pnlBody.Invalidate(true);
        }

        private static KeyValuePair<string, string> Pair(string k, string v) => new KeyValuePair<string, string>(k, v);
    }
}
