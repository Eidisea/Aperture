using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Services.Offline;
using Newtonsoft.Json.Linq;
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
    /// UC Log customer interaction: the Interactions list, Log interaction (inquiry, complaint, feedback; online, offline or
    /// fixed from Sync issues), an interaction's panel and its status transitions, and the waitlist steps
    /// (LogCustomerInteractionView, LogInteractionPanel, InteractionPanel; Follow-ups and Home use the status changes).
    /// </summary>
    public sealed class LogCustomerInteractionClient
    {
        public const string WaitingForStock = "Waiting for Stock";

        public LogCustomerInteractionClient() { }

        // ---------------- the list ----------------
        /// <summary>One page of interactions; filter gives the list's filter values by key (type, status, overdue, period, category, complaintType).</summary>
        public async Task<(List<InteractionListRow> Rows, int Total)> PageAsync(string query, int page, int size, CancellationToken ct, Func<string, object> filter, ListSort sort = null)
        {
            Paged<InteractionRow> result;
            var period = filter("period") as Tuple<DateTime, DateTime>;
            try
            {
                result = await Lookups.PageAsync<InteractionRow>("tenant/interactions", query, page, size, ct,
                    ("type", filter("type")), ("status", filter("status")), ("overdueOnly", filter("overdue")),
                    ("from", period?.Item1), ("to", period?.Item2),
                    ("categoryId", filter("category")), ("complaintType", filter("complaintType")), ("sortBy", sort?.By), ("sortDir", sort?.Dir));
            }
            catch (ApiException ex) when (ex.IsUnreachable) { result = new Paged<InteractionRow>(); }   // offline: only this computer's rows
            // Revisions R1: interactions saved offline, Not synced until they upload (first page; the Type filter still applies)
            var type = filter("type") as string;
            var local = page != 1 || filter("status") != null || filter("overdue") != null || filter("period") != null
                        || filter("category") != null || filter("complaintType") != null
                ? new List<InteractionListRow>()
                : Offline.Unsynced(OfflineStore.Interactions).Select(o => (o, s: Offline.SummaryOf(o)))
                    .Where(x => (type == null || string.Equals((string)x.s["type"], type, StringComparison.OrdinalIgnoreCase))
                                && (string.IsNullOrEmpty(query) || ((string)x.s["customerName"] ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                                    || ((string)x.s["text"] ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                    .Select(x => new InteractionListRow
                    {
                        Kind = null, Id = -(int)x.o.Id, Date = Formats.ShortDate(x.o.CreatedAt), Type = (string)x.s["type"],
                        CustomerName = (string)x.s["customerName"], Summary = (string)x.s["text"], Status = Offline.NotSynced, LoggedBy = Session.FullName
                    }).ToList();
            var rows = local.Concat(result.Items.Select(r => new InteractionListRow
            {
                Kind = r.Kind, Id = r.Id, Date = Formats.ShortDate(r.CreatedAt), Type = r.Kind, CustomerName = r.CustomerName,
                Summary = r.Kind == "Complaint" ? $"{r.Details} · {r.Priority}" : r.Kind == "Feedback"
                    ? $"{r.Rating} of 5" + (string.IsNullOrEmpty(r.Details) ? "" : " · " + r.Details) : r.Details,
                Status = Lookups.StatusLabel(r.Status), LoggedBy = r.CreatedByName
            })).ToList();
            return (rows, result.Total + local.Count);
        }

        // ---------------- Log interaction ----------------
        public Task<IList<PickItem>> CustomerPicksAsync(string q, CancellationToken ct) => Lookups.CustomerPicksAsync(q, ct);
        public Task<IList<PickItem>> ItemPicksAsync(string q, CancellationToken ct) => Lookups.ItemPicksAsync(q, ct);
        public PickItem ItemPick(AvailabilityView item) => Lookups.ToPick(item);
        public Task<List<Category>> CategoriesAsync() => Lookups.CategoriesAsync();
        public Task<List<ComplaintTypeItem>> ComplaintTypesAsync() => Lookups.ComplaintTypesAsync();

        /// <summary>Sync issues → Fix: the customer the offline record points at (a contact made offline has a negative id).</summary>
        public PickItem FixCustomer(OfflineRow fix) => Offline.CustomerOf(fix);

        /// <summary>An item from this computer's copy, for a record being fixed.</summary>
        public PickItem OfflineItemPick(int productId) => Offline.Item(productId) is AvailabilityView item ? Lookups.ToPick(item) : null;

        /// <summary>Related sale: this customer's receipts, newest first ("OR 1045 · Nov 20 · ₱2,000.00").</summary>
        public async Task<List<RelatedSaleChoice>> RelatedSalesAsync(int customerId)
        {
            var page = await ApiClient.GetAsync<SalePage>(Lookups.Url("tenant/sales", null, 1, 30, ("customerId", customerId), ("status", "Recorded")));
            return page.Items.Select(s => new RelatedSaleChoice
            {
                ReceiptNo = s.ReceiptNo,
                Text = $"{FieldRules.ReceiptTitle(s.ReceiptNo)} · {s.SaleDate.ToString("MMM d", CultureInfo.InvariantCulture)} · ₱{s.Total.ToString("#,##0.00", CultureInfo.InvariantCulture)}"
            }).ToList();
        }

        /// <summary>Logs a complaint; returns the footer's saved message.</summary>
        public Task<string> LogComplaintAsync(PickItem customer, ComplaintTypeItem type, string priority, string details, string receiptNo, OfflineRow fix)
        {
            RequireCustomer(customer);
            if (type == null) throw new InputException("complaintTypeId", "Choose the complaint type.");
            details = (details ?? "").Trim();
            if (details.Length == 0) throw new InputException("details", "Describe what happened.");
            return SendAsync("tenant/complaints", "complaint", new
            {
                customerId = (int)customer.Value, complaintTypeId = type.ComplaintTypeId, priority = priority ?? "Medium", details, receiptNo
            }, customer, $"{type.Name} · {details}", "Complaint logged. It's in Follow-ups.", fix);
        }

        /// <summary>Records feedback (1 to 5 stars); returns the footer's saved message.</summary>
        public Task<string> LogFeedbackAsync(PickItem customer, int rating, string comment, OfflineRow fix)
        {
            RequireCustomer(customer);
            if (rating == 0) throw new InputException("rating", "Choose a rating from 1 to 5 stars.");
            comment = (comment ?? "").Trim();
            return SendAsync("tenant/feedback", "feedback", new { customerId = (int)customer.Value, rating = (byte)rating, comment },
                customer, $"{rating} of 5 · {comment}", $"Thanks recorded: {rating} of 5.", fix);
        }

        /// <summary>Logs an inquiry, on the waitlist when waiting is true; returns the footer's saved message.</summary>
        public Task<string> LogInquiryAsync(PickItem customer, Category category, AvailabilityView item, string subject, string channel, bool waiting, OfflineRow fix)
        {
            RequireCustomer(customer);
            subject = (subject ?? "").Trim();
            if (subject.Length == 0) throw new InputException("subject", "Enter what they asked about.");
            return SendAsync("tenant/inquiries", "inquiry", new
            {
                customerId = (int)customer.Value, categoryId = category?.CategoryId ?? item?.CategoryId, productId = item?.ProductId,
                subject, channel = channel ?? "Walk-in", status = waiting ? WaitingForStock : "Open"
            }, customer, subject, waiting ? "Inquiry saved. They're on the waitlist for this item." : "Inquiry saved.", fix);
        }

        private static void RequireCustomer(PickItem customer)
        {
            if (customer == null) throw new InputException("customerId", "Choose the customer. Type their name or mobile number.");
        }

        /// <summary>
        /// Saves online, or (Revisions R1) on this computer when offline or when the customer is a contact made offline.
        /// In Fix mode it sends the edited record again under its ClientRowId.
        /// </summary>
        private static async Task<string> SendAsync(string path, string kind, object body, PickItem customer, string text, string onlineMessage, OfflineRow fix)
        {
            var json = ApiClient.ToJObject(body);
            var summary = new JObject { ["type"] = char.ToUpper(kind[0]) + kind.Substring(1), ["customerName"] = customer.Text, ["text"] = text };
            if (fix != null)
            {
                await Offline.ResendAsync(fix, json, summary);
                return "Sent again. If the server still refuses it, it stays in Sync issues.";
            }
            return await Offline.PostOrQueueAsync<JObject>(path, kind, json, customer, summary) == null ? Offline.SavedOfflineMessage : onlineMessage;
        }

        // ---------------- an interaction's panel ----------------
        public Task<ComplaintView> ComplaintAsync(int id) => ApiClient.GetAsync<ComplaintView>("tenant/complaints/" + id);
        public Task<FeedbackView> FeedbackAsync(int id) => ApiClient.GetAsync<FeedbackView>("tenant/feedback/" + id);
        public Task<InquiryView> InquiryAsync(int id) => ApiClient.GetAsync<InquiryView>("tenant/inquiries/" + id);

        /// <summary>The record's status changes, oldest first; feedback has none.</summary>
        public Task<List<StatusChangeView>> ChangesAsync(string kind, int id) => kind == "Feedback"
            ? Task.FromResult(new List<StatusChangeView>())
            : ApiClient.GetAsync<List<StatusChangeView>>($"tenant/interactions/{kind.ToLowerInvariant()}/{id}/changes");

        /// <summary>
        /// Only the next allowed statuses (plan 5.8). On a High complaint only a Manager resolves, so Staff get Mark in progress
        /// only and ManagerOnly says why. CanRecordSale: a waitlist entry can end as Sold through Record sale.
        /// </summary>
        public (List<NextStatus> Next, bool ManagerOnly, bool CanRecordSale) NextStatuses(ComplaintView complaint, InquiryView inquiry)
        {
            var next = new List<NextStatus>();
            var managerOnly = false;
            var canRecordSale = false;
            if (complaint != null)
            {
                var staffOnHigh = complaint.Priority == "High" && !Session.IsInRole(Roles.Manager);
                if (complaint.Status == "Open") next.Add(new NextStatus { Label = "In progress", Action = "Mark in progress", Value = "In Progress" });
                if (complaint.Status != "Resolved")
                {
                    if (staffOnHigh) managerOnly = true;
                    else next.Add(new NextStatus { Label = "Resolved", Action = "Resolve", Value = "Resolved" });
                }
            }
            else if (inquiry != null)
            {
                var w = inquiry.WaitlistStatus;
                if (w == "Waiting" || w == "Contacted")
                {
                    if (w == "Waiting") next.Add(new NextStatus { Label = "Contacted", Action = "Mark contacted", Value = "Contacted", Waitlist = true });
                    if (w == "Contacted") next.Add(new NextStatus { Label = "Waiting", Action = "Back to waiting", Value = "Waiting", Waitlist = true });
                    next.Add(new NextStatus { Label = "Not interested", Action = "Mark not interested", Value = "Not interested", Waitlist = true });
                    canRecordSale = true;   // Sold: record the sale (it closes the entry as Sold)
                }
                else if (inquiry.Status == "Open")
                {
                    next.Add(new NextStatus { Label = "Converted", Action = "Mark converted", Value = "Converted" });
                    next.Add(new NextStatus { Label = "Closed", Action = "Close inquiry", Value = "Closed" });
                    if (inquiry.ProductId != null) next.Add(new NextStatus { Label = "Waiting for stock", Action = "Add to the waitlist", Value = WaitingForStock });
                }
            }
            return (next, managerOnly, canRecordSale);
        }

        /// <summary>Moves a complaint or an inquiry (or its waitlist entry) to the next status; resolving a complaint needs notes.</summary>
        public async Task ChangeStatusAsync(bool isComplaint, int id, NextStatus next, string notes, string convertedReceiptNo = null)
        {
            notes = (notes ?? "").Trim();
            if (isComplaint && next.Value == "Resolved" && notes.Length == 0)
                throw new InputException("resolutionNotes", "Enter resolution notes before resolving.");
            if (isComplaint)
                await ApiClient.PutAsync<ComplaintView>($"tenant/complaints/{id}/status", new { status = next.Value, resolutionNotes = notes.Length == 0 ? null : notes });
            else if (next.Waitlist)
                await SetWaitlistStatusAsync(id, next.Value);
            else
                await ApiClient.PutAsync<InquiryView>($"tenant/inquiries/{id}/status", new { status = next.Value, resolutionNotes = notes.Length == 0 ? null : notes,
                    convertedReceiptNo = string.IsNullOrEmpty(convertedReceiptNo) ? null : convertedReceiptNo });
        }

        // ---------------- status changes (Follow-ups, Home) ----------------
        public Task<ComplaintView> SetComplaintStatusAsync(int complaintId, string status) =>
            ApiClient.PutAsync<ComplaintView>($"tenant/complaints/{complaintId}/status", new { status });

        public Task<InquiryView> SetInquiryStatusAsync(int inquiryId, string status) =>
            ApiClient.PutAsync<InquiryView>($"tenant/inquiries/{inquiryId}/status", new { status });

        /// <summary>A waitlist entry: Contacted, Not interested, back to Waiting (Sold is set by the sale).</summary>
        public Task SetWaitlistStatusAsync(int inquiryId, string status) =>
            ApiClient.PostAsync<object>($"tenant/waitlist/{inquiryId}/status", new { status });
    }
}
