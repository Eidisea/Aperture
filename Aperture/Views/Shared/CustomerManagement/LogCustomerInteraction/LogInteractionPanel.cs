using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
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

namespace Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction
{
    /// <summary>
    /// Log interaction (plan 5.7, UI Guide S5): the type switch in the header (Inquiry, Complaint, Feedback) changes the
    /// fields below, so fields that cannot apply never show. Defaults: Walk-in, Medium. "Waiting for stock" is offered
    /// only for an item that is out of stock. The button names the result ("Log complaint").
    /// </summary>
    public partial class LogInteractionPanel : SidePanelBase
    {
        private readonly LogCustomerInteractionClient _client = new LogCustomerInteractionClient();


        private readonly PickItem _fixedCustomer;
        private readonly string _startType;
        private readonly AvailabilityView _startItem;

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
            SearchPicker.BindPicker(cboCustomer, _client.CustomerPicksAsync, "Add contact", () => { newContact.Start(cboCustomer.Text); Relayout(); return Task.FromResult<PickItem>(null); });
            cboCustomer.SelectionChangeCommitted += async (s, e) => { if (SearchPicker.Picked(cboCustomer) != null) { UiTheme.SetFieldError(cboCustomer, null); await LoadSalesAsync(); } };
            SearchPicker.BindPicker(cboItem, _client.ItemPicksAsync, null, null);
            cboItem.SelectionChangeCommitted += async (s, e) => { await Task.Yield(); ShowInquiryStatuses(); };
            cboItem.TextChanged += (s, e) => { if (cboItem.Text.Length == 0) ShowInquiryStatuses(); };
            StarRating.OnStarsChanged(pnlStars, () => UiTheme.ShowFieldError(errRating, null));

            // both lists at once (PERF-19); offline, both come from this computer's copy as before
            var categoriesTask = _client.CategoriesAsync();
            var typesTask = _client.ComplaintTypesAsync();
            await Task.WhenAll(categoriesTask, typesTask);
            var categories = categoriesTask.Result;
            cboCategory.Items.Clear();
            cboCategory.Items.Add("No category");
            foreach (var c in categories) cboCategory.Items.Add(c);
            cboCategory.SelectedIndex = 0;
            var types = typesTask.Result;
            cboComplaintType.Items.Clear();
            foreach (var t in types) cboComplaintType.Items.Add(t);
            cboComplaintType.DisplayMember = nameof(ComplaintTypeItem.Name);
            cboCategory.DisplayMember = nameof(Category.Name);

            if (_fixedCustomer != null) SearchPicker.SetPicked(cboCustomer, _fixedCustomer);
            if (_startItem != null) SearchPicker.SetPicked(cboItem, _client.ItemPick(_startItem));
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
            SearchPicker.SetPicked(cboCustomer, _client.FixCustomer(_fix));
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
                    if ((int?)p["productId"] is int pid && _client.OfflineItemPick(pid) is PickItem item) SearchPicker.SetPicked(cboItem, item);
                    ShowInquiryStatuses();
                    break;
            }
            SetHeader("Fix interaction", Offline.NotSynced, _fix.LastError);
            btnSave.Text = "Send again";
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
            cboSale.Items.Add(new RelatedSaleChoice { Text = "No related sale" });
            cboSale.SelectedIndex = 0;
            if (!(SearchPicker.Picked(cboCustomer)?.Value is int customerId)) return;
            try
            {
                foreach (var s in await _client.RelatedSalesAsync(customerId)) cboSale.Items.Add(s);
            }
            catch (ApiException) { /* optional field: leave it with "No related sale" */ }
        }

        // ---------------- save ----------------
        protected override async Task<bool> SaveAsync()
        {
            var customer = SearchPicker.Picked(cboCustomer);
            try
            {
                switch (Type)
                {
                    case "Complaint":
                        SavedMessage = await _client.LogComplaintAsync(customer, cboComplaintType.SelectedItem as ComplaintTypeItem,
                            ChipGroup.SelectedChip(flpPriority), txtWhat.Text, (cboSale.SelectedItem as RelatedSaleChoice)?.ReceiptNo, _fix);
                        break;
                    case "Feedback":
                        SavedMessage = await _client.LogFeedbackAsync(customer, StarRating.GetStars(pnlStars), txtComment.Text, _fix);
                        break;
                    default:
                        SavedMessage = await _client.LogInquiryAsync(customer, cboCategory.SelectedItem as Category, SearchPicker.Picked(cboItem)?.Value as AvailabilityView,
                            txtSubject.Text, ChipGroup.SelectedChip(flpChannel), (cboInquiryStatus.SelectedItem as string) == "Waiting for stock", _fix);
                        break;
                }
            }
            catch (InputException ex) when (ex.Field == "rating")
            {
                UiTheme.ShowFieldError(errRating, ex.Message);
                Relayout();
                return false;
            }
            catch (InputException ex)
            {
                return FieldError(ex.Field == "customerId" ? cboCustomer : ex.Field == "complaintTypeId" ? cboComplaintType : ex.Field == "details" ? (Control)txtWhat : txtSubject, ex.Message);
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
