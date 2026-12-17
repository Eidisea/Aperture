using System;
using System.Collections.Generic;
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

namespace Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers
{
    /// <summary>
    /// UC Manage customers: the list, a customer's panel and history, Add or Edit contact (with its rules and the offline
    /// queue), deactivating, and the quick New contact box (ManageCustomersView, CustomerPanel, ContactPanel, NewContactBox).
    /// </summary>
    public sealed class ManageCustomersClient
    {
        public ManageCustomersClient() { }

        /// <summary>Segments (New, Active, At risk, Lost) are Lab 2: Standard plan and up.</summary>
        public bool ShowsSegments => Features.StandardOrUp;

        // ---------------- the list ----------------
        public async Task<(List<CustomerListRow> Rows, int Total)> PageAsync(string query, int page, int size, CancellationToken ct,
            object status, object missing, object segment, ListSort sort = null, Tuple<DateTime, DateTime> repeat = null)
        {
            Paged<CustomerSummary> result;
            try
            {
                result = await Lookups.PageAsync<CustomerSummary>("tenant/customers", query, page, size, ct, ("status", status),
                    ("detailsMissing", missing), ("segment", segment), ("repeatFrom", repeat?.Item1), ("repeatTo", repeat?.Item2),
                    ("sortBy", sort?.By), ("sortDir", sort?.Dir));
            }
            catch (ApiException ex) when (ex.IsUnreachable) { result = new Paged<CustomerSummary>(); }   // offline: only this computer's rows
            var rows = result.Items.ConvertAll(c => new CustomerListRow
            {
                CustomerId = c.CustomerId, CustomerName = c.CustomerName, ContactNumber = Formats.Mobile(c.ContactNumber), Status = c.Status,
                Segment = c.Segment, LastSale = Formats.ShortDate(c.LastPurchaseDate), LifetimeValue = c.LifetimeValue
            });
            // Revisions R1: contacts saved offline, with a grey Not synced pill until they upload (first page, no filters)
            var local = page != 1 || status != null || segment != null || missing != null || repeat != null
                ? new List<CustomerListRow>()
                : Offline.Unsynced(OfflineStore.Contacts).Select(o => (o, s: Offline.SummaryOf(o)))
                    .Where(x => string.IsNullOrEmpty(query) || ((string)x.s["name"] ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                                || ((string)x.s["mobile"] ?? "").Contains(query))
                    .Select(x => new CustomerListRow { CustomerId = -(int)x.o.Id, CustomerName = (string)x.s["name"], ContactNumber = Formats.Mobile((string)x.s["mobile"]), Status = Offline.NotSynced })
                    .ToList();
            rows.InsertRange(0, local);
            return (rows, result.Total + local.Count);
        }

        // ---------------- a customer's panel ----------------
        public Task<CustomerDetail> CustomerAsync(int customerId) => Lookups.CustomerAsync(customerId);

        /// <summary>The history chips; Retention joins them on Standard and up (Lab 2).</summary>
        public (string Chip, string Kind)[] HistoryChips => Features.StandardOrUp
            ? BaseChips.Concat(new[] { ("Retention", "Retention") }).ToArray() : BaseChips;

        private static readonly (string Chip, string Kind)[] BaseChips =
        {
            ("All", null), ("Sales", "Sale"), ("Inquiries", "Inquiry"), ("Complaints", "Complaint"), ("Waitlist", "Waitlist"), ("Feedback", "Feedback")
        };

        public Task<Paged<HistoryEntry>> HistoryAsync(int customerId, string kind) =>
            ApiClient.GetAsync<Paged<HistoryEntry>>(Lookups.Url($"tenant/customers/{customerId}/history", null, 1, 50, ("kind", kind)));

        /// <summary>The segment pill: New, Active, At risk, Lost on Standard and up; none on Basic.</summary>
        public string SegmentOf(CustomerDetail c) => Features.StandardOrUp ? c.Segment : null;

        /// <summary>"Why" shows for an At risk or Lost customer the risk rules flagged (Standard and up).</summary>
        public bool IsFlagged(CustomerDetail c) =>
            Features.StandardOrUp && !string.IsNullOrEmpty(c.RiskReasons) && (c.Segment == "At risk" || c.Segment == "Lost");

        /// <summary>
        /// Log action (Lab 2): only a Manager, on Standard and up, for an active customer At risk or Lost. Show is false when
        /// the button stays hidden; PendingActionId is the action already pending, which the button opens instead. It comes
        /// with the record (PERF-09); an older API without it gets the separate call.
        /// </summary>
        public async Task<(bool Show, int? PendingActionId)> LogActionAsync(CustomerDetail c)
        {
            var flagged = c.Segment == "At risk" || c.Segment == "Lost";
            if (!Features.StandardOrUp || !Session.IsInRole(Roles.Manager) || !c.IsActive || !flagged) return (false, null);
            if (c.History != null) return (true, c.PendingActionId);
            var pending = await ApiClient.GetAsync<Paged<RetentionActionView>>($"tenant/retention/actions?customerId={c.CustomerId}&status=Pending&page=1&size=1");
            return (true, pending.Items.FirstOrDefault()?.ActionId);
        }

        // ---------------- Add or Edit contact ----------------
        public Task<List<CustomFieldItem>> CustomFieldsAsync(bool includeInactive) => Lookups.CustomFieldsAsync(includeInactive);

        /// <summary>
        /// Every rule a contact breaks, as (request field, message): the name, the mobile number, the email, and each of the
        /// store's Required fields left empty (its field is the field id). Empty when the contact can be saved.
        /// </summary>
        public List<(string Field, string Message)> ContactErrors(string name, string mobile, string email,
            IDictionary<int, string> given, IDictionary<int, string> required)
        {
            var errors = new List<(string, string)>();
            if (string.IsNullOrWhiteSpace(name)) errors.Add(("customerName", "Enter the full name."));
            if (FieldRules.MobileError(mobile) is string m) errors.Add(("contactNumber", m));
            if (FieldRules.EmailError(email) is string e) errors.Add(("emailAddress", e));
            foreach (var req in required)
                if (!given.TryGetValue(req.Key, out var v) || string.IsNullOrEmpty(v)) errors.Add((req.Key.ToString(), $"Enter {req.Value}."));
            return errors;
        }

        /// <summary>Who already has this mobile number; offline, only this computer's copy is searched.</summary>
        public async Task<MobileMatch> FindMobileAsync(string mobile)
        {
            var digits = FieldRules.Digits(mobile);
            try { return await ApiClient.GetAsync<MobileMatch>("tenant/customers/by-mobile/" + digits); }
            catch (ApiException ex) when (ex.IsUnreachable) { return Offline.FindMobile(digits); }
        }

        /// <summary>
        /// Saves a contact: PUT for an edit, sent again for a record fixed from Sync issues, otherwise POST, or kept on this
        /// computer while offline (Revisions R1). Returns the footer's saved message.
        /// </summary>
        public async Task<string> SaveContactAsync(int? customerId, OfflineRow fix, CustomerSave body)
        {
            var summary = new JObject { ["name"] = body.CustomerName, ["mobile"] = body.ContactNumber, ["email"] = body.EmailAddress };
            if (customerId != null)
            {
                await ApiClient.PutAsync<CustomerDetail>($"tenant/customers/{customerId}", body);
                return "Saved";
            }
            if (fix != null)
            {
                await Offline.ResendAsync(fix, ApiClient.ToJObject(body), summary);
                return "Sent again. If the server still refuses it, it stays in Sync issues.";
            }
            return await Offline.PostOrQueueAsync<CustomerDetail>("tenant/customers", "contact", ApiClient.ToJObject(body), null, summary) == null
                ? Offline.SavedOfflineMessage : "Saved";
        }

        public Task SetActiveAsync(int customerId, bool active) =>
            ApiClient.PostAsync($"tenant/customers/{customerId}/{(active ? "reactivate" : "deactivate")}", new { });

        // ---------------- the quick New contact box (Record sale, Log interaction) ----------------
        /// <summary>
        /// Adds a contact with a name and mobile number only (Required fields are asked for later). Offline it is kept on
        /// this computer and the sale or interaction points at it (Revisions R1). Returns the contact as a picker item.
        /// </summary>
        public async Task<PickItem> AddContactAsync(string name, string mobile)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) throw new InputException("customerName", "Enter the full name.");
            if (FieldRules.MobileError(mobile) is string m) throw new InputException("contactNumber", m);
            var body = new CustomerSave { CustomerName = name, ContactNumber = mobile.Trim() };
            var summary = new JObject { ["name"] = name, ["mobile"] = body.ContactNumber };
            var created = await Offline.PostOrQueueAsync<CustomerDetail>("tenant/customers", "contact", ApiClient.ToJObject(body), null, summary);
            return created != null
                ? new PickItem(created.CustomerId, created.CustomerName, created.ContactNumber, "Contact") { ShowInitials = true }
                : Offline.CustomerPicks(body.ContactNumber).First(x => (int)x.Value < 0);
        }
    }
}
