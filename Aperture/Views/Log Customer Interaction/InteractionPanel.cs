using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models.Rules;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Manage_Customers;
using Aperture_CRM.Views.Record_Customer_Transaction;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Log_Customer_Interaction
{
    /// <summary>
    /// The interaction panel (plan 5.8): one inquiry, waitlist entry, complaint or feedback with its fields, its history
    /// of status changes, and Change status offering only the next allowed statuses. Resolving a complaint needs
    /// resolution notes; on a High complaint only a Manager can resolve, so Staff see Mark in progress.
    /// </summary>
    public partial class InteractionPanel : SidePanelBase
    {
        public const string Inquiry = "Inquiry", Complaint = "Complaint", Feedback = "Feedback";

        /// <summary>A next status: what the list shows, what the button says, the value the API takes.</summary>
        private sealed class Next
        {
            public string Label, Action, Value;
            public bool Waitlist;   // a waitlist step (POST /waitlist/{id}/status)
            public override string ToString() => Label;
        }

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
                    var c = _complaint = await ApiClient.GetAsync<ComplaintView>("tenant/complaints/" + _id);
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
                    var f = await ApiClient.GetAsync<FeedbackView>("tenant/feedback/" + _id);
                    _customerId = f.CustomerId; _customerName = f.CustomerName;
                    title = $"Feedback · {f.Rating} of 5";
                    status = null;
                    loggedAt = f.CreatedAt; loggedBy = f.CreatedByName;
                    info.Add(Pair("Customer", f.CustomerName));
                    info.Add(Pair("Rating", $"{f.Stars}  {f.Rating} of 5"));
                    info.Add(Pair("Comment", f.Comment));
                    break;
                default:
                    var q = _inquiry = await ApiClient.GetAsync<InquiryView>("tenant/inquiries/" + _id);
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
                    break;
            }
            SetHeader(title, status, $"{_customerName} · logged {loggedAt.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)} by {loggedBy}", statusKind);
            btnCustomer.Text = $"Open {_customerName}";
            UiTheme.SetKeyValues(pnlInfo, info);

            // the history of status changes, oldest first; "Logged" comes from the record itself
            var steps = new List<TimelineEntry>();
            var changes = _kind == Feedback ? new List<StatusChangeView>()
                : await ApiClient.GetAsync<List<StatusChangeView>>($"tenant/interactions/{_kind.ToLowerInvariant()}/{_id}/changes");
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
            var next = new List<Next>();
            var managerOnly = false;
            btnRecordSale.Visible = false;
            if (_complaint != null)
            {
                var staffOnHigh = _complaint.Priority == "High" && !Session.IsInRole(Roles.Manager);
                if (_complaint.Status == "Open") next.Add(new Next { Label = "In progress", Action = "Mark in progress", Value = "In Progress" });
                if (_complaint.Status != "Resolved")
                {
                    if (staffOnHigh) managerOnly = true;
                    else next.Add(new Next { Label = "Resolved", Action = "Resolve", Value = "Resolved" });
                }
            }
            else if (_inquiry != null)
            {
                var w = _inquiry.WaitlistStatus;
                if (w == "Waiting" || w == "Contacted")
                {
                    if (w == "Waiting") next.Add(new Next { Label = "Contacted", Action = "Mark contacted", Value = "Contacted", Waitlist = true });
                    if (w == "Contacted") next.Add(new Next { Label = "Waiting", Action = "Back to waiting", Value = "Waiting", Waitlist = true });
                    next.Add(new Next { Label = "Not interested", Action = "Mark not interested", Value = "Not interested", Waitlist = true });
                    btnRecordSale.Visible = true;   // Sold: record the sale (it closes the entry as Sold)
                }
                else if (_inquiry.Status == "Open")
                {
                    next.Add(new Next { Label = "Converted", Action = "Mark converted", Value = "Converted" });
                    next.Add(new Next { Label = "Closed", Action = "Close inquiry", Value = "Closed" });
                    if (_inquiry.ProductId != null) next.Add(new Next { Label = "Waiting for stock", Action = "Add to the waitlist", Value = "Waiting for Stock" });
                }
            }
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

        private void UpdateAction()
        {
            var n = cboNext.SelectedItem as Next;
            btnSave.Text = n?.Action ?? "Change status";
            lblNotes.Text = n?.Value == "Resolved" ? "Resolution notes" : "Notes (optional)";
            UiTheme.SetFieldError(txtNotes, null);
            Relayout();
        }

        protected override async Task<bool> SaveAsync()
        {
            if (!(cboNext.SelectedItem is Next n)) return false;
            var notes = txtNotes.Text.Trim();
            if (_complaint != null && n.Value == "Resolved" && notes.Length == 0)
            {
                UiTheme.SetFieldError(txtNotes, "Enter resolution notes before resolving.");
                Relayout();
                txtNotes.Focus();
                return false;
            }
            try
            {
                if (_complaint != null)
                    await ApiClient.PutAsync<ComplaintView>($"tenant/complaints/{_id}/status", new { status = n.Value, resolutionNotes = notes.Length == 0 ? null : notes });
                else if (n.Waitlist)
                    await ApiClient.PostAsync<object>($"tenant/waitlist/{_id}/status", new { status = n.Value });
                else
                    await ApiClient.PutAsync<InquiryView>($"tenant/inquiries/{_id}/status", new { status = n.Value, resolutionNotes = notes.Length == 0 ? null : notes });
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
                    _complaint = null; _inquiry = null;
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
            var item = (await ApiClient.GetAsync<Paged<AvailabilityView>>($"tenant/availability?productId={_inquiry.ProductId}&page=1&size=1")).Items.FirstOrDefault();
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
            lblNotes.Top = cboNext.Bottom + px(14);
            txtNotes.Top = lblNotes.Bottom + px(10);
            errNotes.Top = txtNotes.Bottom + px(8);
            pnlBody.Invalidate(true);
        }

        private static KeyValuePair<string, string> Pair(string k, string v) => new KeyValuePair<string, string>(k, v);
    }
}
