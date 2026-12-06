using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models.Rules;
using Aperture_CRM.Models;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Log_Customer_Interaction
{
    /// <summary>
    /// Log interaction (plan 5.7, UI Guide S5): the type switch in the header (Inquiry, Complaint, Feedback) changes the
    /// fields below, so fields that cannot apply never show. Defaults: Walk-in, Medium. "Waiting for stock" is offered
    /// only for an item that is out of stock. The button names the result ("Log complaint").
    /// </summary>
    public partial class LogInteractionPanel : SidePanelBase
    {
        private const string WaitingForStock = "Waiting for Stock";

        private readonly PickItem _fixedCustomer;
        private readonly string _startType;
        private readonly AvailabilityView _startItem;

        private sealed class SaleChoice
        {
            public string ReceiptNo;
            public string Text;
            public override string ToString() => Text;
        }

        private readonly OfflineRow _fix;   // Revisions R1: an interaction saved offline that the server refused, being fixed

        public LogInteractionPanel() : this((PickItem)null) { }

        /// <summary>Sync issues → Fix: the interaction as it was saved offline; saving sends it again under the same ClientRowId.</summary>
        public LogInteractionPanel(OfflineRow fix) : this((PickItem)null, fix.Kind == "complaint" ? "Complaint" : fix.Kind == "feedback" ? "Feedback" : "Inquiry")
        {
            _fix = fix;
            AllowRecordAnother = false;
        }

        /// <summary>customer: from a customer's panel; type: "Inquiry" (default), "Complaint" or "Feedback"; item: from a waitlist.</summary>
        public LogInteractionPanel(PickItem customer, string type = "Inquiry", AvailabilityView item = null)
        {
            InitializeComponent();
            _fixedCustomer = customer;
            _startType = type;
            _startItem = item;
            AllowRecordAnother = true;
        }

        private string Type => rbComplaint.Checked ? "Complaint" : rbFeedback.Checked ? "Feedback" : "Inquiry";

        protected override async Task OnLoadDataAsync()
        {
            SetHeader("Log interaction", null, "Pick the type first; the fields below change with it");
            foreach (var rb in new[] { rbInquiry, rbComplaint, rbFeedback })
                rb.CheckedChanged += (s, e) => { if (((RadioButton)s).Checked) ShowType(); };
            newContact.ContactCreated += async c => { SearchPicker.SetPicked(cboCustomer, c); UiTheme.SetFieldError(cboCustomer, null); Relayout(); await LoadSalesAsync(); };
            newContact.Cancelled += Relayout;
            SearchPicker.BindPicker(cboCustomer, Lookups.CustomerPicksAsync, "Add contact", () => { newContact.Start(cboCustomer.Text); Relayout(); return Task.FromResult<PickItem>(null); });
            cboCustomer.SelectionChangeCommitted += async (s, e) => { if (SearchPicker.Picked(cboCustomer) != null) { UiTheme.SetFieldError(cboCustomer, null); await LoadSalesAsync(); } };
            SearchPicker.BindPicker(cboItem, Lookups.ItemPicksAsync, null, null);
            cboItem.SelectionChangeCommitted += async (s, e) => { await Task.Yield(); ShowInquiryStatuses(); };
            cboItem.TextChanged += (s, e) => { if (cboItem.Text.Length == 0) ShowInquiryStatuses(); };
            ChipGroup.SetChips(flpChannel, Options.Channels, "Walk-in");
            ChipGroup.SetChips(flpPriority, Options.Priorities, "Medium");
            StarRating.OnStarsChanged(pnlStars, () => UiTheme.ShowFieldError(errRating, null));

            var categories = await Lookups.CategoriesAsync();
            cboCategory.Items.Clear();
            cboCategory.Items.Add("No category");
            foreach (var c in categories) cboCategory.Items.Add(c);
            cboCategory.SelectedIndex = 0;
            var types = await Lookups.ComplaintTypesAsync();
            cboComplaintType.Items.Clear();
            foreach (var t in types) cboComplaintType.Items.Add(t);
            cboComplaintType.DisplayMember = nameof(ComplaintTypeItem.Name);
            cboCategory.DisplayMember = nameof(Category.Name);

            if (_fixedCustomer != null) SearchPicker.SetPicked(cboCustomer, _fixedCustomer);
            if (_startItem != null) SearchPicker.SetPicked(cboItem, Lookups.ToPick(_startItem));
            (_startType == "Complaint" ? rbComplaint : _startType == "Feedback" ? rbFeedback : rbInquiry).Checked = true;
            ShowType();
            ShowInquiryStatuses();
            if (_fix != null) Prefill();
            await LoadSalesAsync();
            (_fixedCustomer == null ? (Control)cboCustomer : FirstFieldOfType()).Focus();
        }

        /// <summary>Sync issues → Fix: puts back what was saved offline.</summary>
        private void Prefill()
        {
            var p = Newtonsoft.Json.Linq.JObject.Parse(_fix.Payload);
            var summary = Offline.SummaryOf(_fix);
            var id = (int?)p["customerId"] ?? 0;
            if (id <= 0 && _fix.CustomerClientRowId is Guid local)
                id = -(int)(OfflineStore.Rows(OfflineStore.Contacts).FirstOrDefault(r => r.ClientRowId == local)?.Id ?? 0);
            SearchPicker.SetPicked(cboCustomer, new PickItem(id, (string)summary["customerName"], null) { ShowInitials = true });
            switch (_fix.Kind)
            {
                case "complaint":
                    cboComplaintType.SelectedItem = cboComplaintType.Items.Cast<object>().OfType<ComplaintTypeItem>().FirstOrDefault(t => t.ComplaintTypeId == (int?)p["complaintTypeId"]);
                    ChipGroup.SelectChip(flpPriority, (string)p["priority"] ?? "Medium");
                    txtWhat.Text = (string)p["details"] ?? "";
                    break;
                case "feedback":
                    StarRating.SetStars(pnlStars, (int?)p["rating"] ?? 0);
                    txtComment.Text = (string)p["comment"] ?? "";
                    break;
                default:
                    txtSubject.Text = (string)p["subject"] ?? "";
                    ChipGroup.SelectChip(flpChannel, (string)p["channel"] ?? "Walk-in");
                    cboCategory.SelectedItem = cboCategory.Items.Cast<object>().OfType<Category>().FirstOrDefault(c => c.CategoryId == (int?)p["categoryId"]) ?? cboCategory.Items[0];
                    if ((int?)p["productId"] is int pid && Offline.Item(pid) is AvailabilityView item) SearchPicker.SetPicked(cboItem, Lookups.ToPick(item));
                    ShowInquiryStatuses();
                    break;
            }
            SetHeader("Fix interaction", Offline.NotSynced, _fix.LastError);
            btnSave.Text = "Send again";
        }

        /// <summary>
        /// Saves online, or (Revisions R1) on this computer when offline or when the customer is a contact made offline.
        /// In Fix mode it sends the edited record again under its ClientRowId.
        /// </summary>
        private async Task SendAsync(string path, string kind, object body, PickItem customer, string text, string onlineMessage)
        {
            var json = ApiClient.ToJObject(body);
            var summary = new Newtonsoft.Json.Linq.JObject { ["type"] = char.ToUpper(kind[0]) + kind.Substring(1), ["customerName"] = customer.Text, ["text"] = text };
            if (_fix != null)
            {
                await Offline.ResendAsync(_fix, json, summary);
                SavedMessage = "Sent again. If the server still refuses it, it stays in Sync issues.";
                return;
            }
            SavedMessage = await Offline.PostOrQueueAsync<Newtonsoft.Json.Linq.JObject>(path, kind, json, customer, summary) == null
                ? Offline.SavedOfflineMessage : onlineMessage;
        }

        private Control FirstFieldOfType() => Type == "Complaint" ? (Control)cboComplaintType : Type == "Feedback" ? pnlStars : txtSubject;

        /// <summary>Only the chosen type's fields show; the button says what will happen.</summary>
        private void ShowType()
        {
            pnlInquiry.Visible = Type == "Inquiry";
            pnlComplaint.Visible = Type == "Complaint";
            pnlFeedback.Visible = Type == "Feedback";
            btnSave.Text = Type == "Complaint" ? "Log complaint" : Type == "Feedback" ? "Save feedback" : "Save inquiry";
            UiTheme.ClearFieldErrors(pnlBody);
            Relayout();
        }

        /// <summary>Open, and "Waiting for stock" only when the chosen item is out of stock (plan 5.7).</summary>
        private void ShowInquiryStatuses()
        {
            var item = SearchPicker.Picked(cboItem)?.Value as AvailabilityView;
            var current = cboInquiryStatus.SelectedItem as string;
            cboInquiryStatus.Items.Clear();
            cboInquiryStatus.Items.Add("Open");
            if (item != null && item.QuantityOnHand <= 0) cboInquiryStatus.Items.Add("Waiting for stock");
            cboInquiryStatus.SelectedItem = current != null && cboInquiryStatus.Items.Contains(current) ? current
                : item != null && item.QuantityOnHand <= 0 ? "Waiting for stock" : "Open";
        }

        /// <summary>Related sale: this customer's receipts, newest first ("OR 1045 · Nov 20 · ₱2,000.00").</summary>
        private async Task LoadSalesAsync()
        {
            cboSale.Items.Clear();
            cboSale.Items.Add(new SaleChoice { Text = "No related sale" });
            cboSale.SelectedIndex = 0;
            if (!(SearchPicker.Picked(cboCustomer)?.Value is int customerId)) return;
            try
            {
                var page = await ApiClient.GetAsync<SalePage>(Lookups.Url("tenant/sales", null, 1, 30, ("customerId", customerId), ("status", "Recorded")));
                foreach (var s in page.Items)
                    cboSale.Items.Add(new SaleChoice
                    {
                        ReceiptNo = s.ReceiptNo,
                        Text = $"{FieldRules.ReceiptTitle(s.ReceiptNo)} · {s.SaleDate.ToString("MMM d", CultureInfo.InvariantCulture)} · ₱{s.Total.ToString("#,##0.00", CultureInfo.InvariantCulture)}"
                    });
            }
            catch (ApiException) { /* optional field: leave it with "No related sale" */ }
        }

        // ---------------- save ----------------
        protected override async Task<bool> SaveAsync()
        {
            var customer = SearchPicker.Picked(cboCustomer);
            if (customer == null) { UiTheme.SetFieldError(cboCustomer, "Choose the customer. Type their name or mobile number."); Relayout(); cboCustomer.Focus(); return false; }
            var customerId = (int)customer.Value;
            try
            {
                switch (Type)
                {
                    case "Complaint":
                        if (!(cboComplaintType.SelectedItem is ComplaintTypeItem type)) return FieldError(cboComplaintType, "Choose the complaint type.");
                        if (txtWhat.Text.Trim().Length == 0) return FieldError(txtWhat, "Describe what happened.");
                        await SendAsync("tenant/complaints", "complaint", new
                        {
                            customerId, complaintTypeId = type.ComplaintTypeId, priority = ChipGroup.SelectedChip(flpPriority) ?? "Medium",
                            details = txtWhat.Text.Trim(), receiptNo = (cboSale.SelectedItem as SaleChoice)?.ReceiptNo
                        }, customer, $"{type.Name} · {txtWhat.Text.Trim()}", "Complaint logged. It's in Follow-ups.");
                        break;
                    case "Feedback":
                        var rating = StarRating.GetStars(pnlStars);
                        if (rating == 0) { UiTheme.ShowFieldError(errRating, "Choose a rating from 1 to 5 stars."); Relayout(); return false; }
                        await SendAsync("tenant/feedback", "feedback", new { customerId, rating = (byte)rating, comment = txtComment.Text.Trim() },
                            customer, $"{rating} of 5 · {txtComment.Text.Trim()}", $"Thanks recorded: {rating} of 5.");
                        break;
                    default:
                        if (txtSubject.Text.Trim().Length == 0) return FieldError(txtSubject, "Enter what they asked about.");
                        var item = SearchPicker.Picked(cboItem)?.Value as AvailabilityView;
                        var waiting = (cboInquiryStatus.SelectedItem as string) == "Waiting for stock";
                        await SendAsync("tenant/inquiries", "inquiry", new
                        {
                            customerId, categoryId = (cboCategory.SelectedItem as Category)?.CategoryId ?? item?.CategoryId, productId = item?.ProductId,
                            subject = txtSubject.Text.Trim(), channel = ChipGroup.SelectedChip(flpChannel) ?? "Walk-in", status = waiting ? WaitingForStock : "Open"
                        }, customer, txtSubject.Text.Trim(), waiting ? "Inquiry saved. They're on the waitlist for this item." : "Inquiry saved.");
                        break;
                }
            }
            catch (ApiException ex) when (ex.Field == "receiptNo")
            {
                return FieldError(cboSale, ex.Message);
            }
            AppEvents.Raise(AppEvents.Interactions);
            AppEvents.Raise(AppEvents.Customers);
            return true;
        }

        private bool FieldError(Control field, string message)
        {
            UiTheme.SetFieldError(field, message);
            Relayout();
            field.Focus();
            return false;
        }

        protected override void ResetForAnother()
        {
            txtSubject.Clear();
            txtWhat.Clear();
            txtComment.Clear();
            StarRating.SetStars(pnlStars, 0);
            SearchPicker.SetPicked(cboItem, null);
            ChipGroup.SelectChip(flpChannel, "Walk-in");
            ChipGroup.SelectChip(flpPriority, "Medium");
            if (_fixedCustomer == null) SearchPicker.SetPicked(cboCustomer, null);
            ShowInquiryStatuses();
            UiTheme.ClearFieldErrors(pnlBody);
            Relayout();
        }

        // ---------------- layout ----------------
        private void Relayout()
        {
            int px(float v) => UiTheme.Px(this, v);
            var y = cboCustomer.Bottom + px(6);
            if (!string.IsNullOrEmpty(errCustomer.Text)) { errCustomer.Top = y; y = errCustomer.Bottom + px(4); }
            if (newContact.Visible) { newContact.Top = y + px(4); y = newContact.Bottom + px(8); }
            foreach (var group in new Control[] { pnlInquiry, pnlComplaint, pnlFeedback }) group.Top = y + px(12);

            // inside the complaint group: an error line pushes the rest down
            var c = txtWhat.Bottom + px(6);
            if (!string.IsNullOrEmpty(errWhat.Text)) { errWhat.Top = c; c = errWhat.Bottom; }
            lblSale.Top = c + px(12);
            cboSale.Top = lblSale.Bottom + px(6);
            pnlComplaintNote.Top = cboSale.Bottom + px(16);
            pnlComplaint.Height = pnlComplaintNote.Bottom + px(4);
            var i = txtSubject.Bottom + px(6);
            if (!string.IsNullOrEmpty(errSubject.Text)) { errSubject.Top = i; i = errSubject.Bottom; }
            lblChannel.Top = i + px(12);
            flpChannel.Top = lblChannel.Bottom + px(6);
            lblInquiryStatus.Top = flpChannel.Bottom + px(8);
            cboInquiryStatus.Top = lblInquiryStatus.Bottom + px(6);
            pnlInquiry.Height = cboInquiryStatus.Bottom + px(8);
            pnlBody.Invalidate(true);
        }
    }
}
