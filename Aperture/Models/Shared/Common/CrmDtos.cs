using System;
using System.Collections.Generic;
using System.Linq;
using Aperture_CRM.Properties;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Models.Shared.Common
{
    // Client-side shapes of the /tenant API. Names match the API's JSON.

    /// <summary>List contract: one page of rows and the total number of matching rows.</summary>
    /// <summary>A list's order for the API (?sortBy=&amp;sortDir=); the keys each list accepts are in FRONTEND-HANDOFF §3.</summary>
    public sealed class ListSort
    {
        public ListSort(string by, string dir) { By = by; Dir = dir; }
        public string By { get; }
        public string Dir { get; }
    }

    public class Paged<T>
    {
        public List<T> Items { get; set; } = new List<T>();
        public int Total { get; set; }
    }

    /// <summary>One row of the combined interaction history.</summary>
    public sealed class InteractionRow
    {
        public string Kind { get; set; }
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string Details { get; set; }
        public string Topic { get; set; }
        public string Status { get; set; }
        public string Priority { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedByName { get; set; }
        public byte Rating { get; set; }
        public string Summary => Kind == "Feedback" ? $"{Rating} of 5" + (string.IsNullOrEmpty(Details) ? "" : " · " + Details)
            : Kind == "Complaint" ? $"{Topic} · {Priority} · {Details}"
            : string.IsNullOrEmpty(Topic) ? Details : $"{Details} · {Topic}";
    }

    public sealed class Category
    {
        public int CategoryId { get; set; }
        public string Name { get; set; }
        public string Kind { get; set; }
        public short SortOrder { get; set; }
        public bool IsActive { get; set; }
        public string Display => IsActive ? $"{Name} ({Kind})" : $"{Name} ({Kind}, inactive)";
        public string ItemCategoryName => Kind == "Service" ? $"{Name} · service" : Name;   // Add item: products and services
        public string Status => IsActive ? "Active" : "Inactive";
    }

    public sealed class ComplaintTypeItem
    {
        public int ComplaintTypeId { get; set; }
        public string Name { get; set; }
        public short SortOrder { get; set; }
        public bool IsActive { get; set; }
        public string Status => IsActive ? "Active" : "Inactive";
    }

    public sealed class CustomFieldItem
    {
        public int FieldId { get; set; }
        public string Label { get; set; }
        public string FieldType { get; set; }
        public string Choices { get; set; }
        public short SortOrder { get; set; }
        public bool IsActive { get; set; }
        public bool IsRequired { get; set; }
        public string Status => IsActive ? "Active" : "Inactive";
        public string Required => IsRequired ? "Required" : "Optional";
        public string ChoiceList => FieldType == "Choice" ? string.Join(", ", (Choices ?? "").Split('|')) : "";
    }

    public sealed class CustomerSummary
    {
        public int CustomerId { get; set; }
        public string CustomerCode { get; set; }
        public string CustomerName { get; set; }
        public string ContactNumber { get; set; }
        public string EmailAddress { get; set; }
        public bool IsActive { get; set; }
        public int PurchaseCount { get; set; }
        public decimal LifetimeValue { get; set; }
        public DateTime? LastPurchaseDate { get; set; }
        public string Segment { get; set; }
        /// <summary>Contact, Customer or Inactive (worked out by the API from sales).</summary>
        public string Status { get; set; }
        public int SalesCount { get; set; }
        public string Display => $"{CustomerName}  [{CustomerCode}]";
    }

    public sealed class FieldValue
    {
        public int FieldId { get; set; }
        public string Label { get; set; }
        public string FieldType { get; set; }
        public string Choices { get; set; }
        public bool IsActive { get; set; }
        public string Value { get; set; }
    }

    public sealed class CustomerDetail
    {
        public int CustomerId { get; set; }
        public string CustomerCode { get; set; }
        public string CustomerName { get; set; }
        public string ContactNumber { get; set; }
        public string EmailAddress { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public int PurchaseCount { get; set; }
        public decimal LifetimeValue { get; set; }
        public DateTime? LastPurchaseDate { get; set; }
        public string Status { get; set; }
        public int SalesCount { get; set; }
        public DateTime? FirstSaleDate { get; set; }
        // FLD-02 (phase 8): promo-email consent
        public bool EmailOptIn { get; set; }
        public DateTime? EmailOptInAt { get; set; }
        public string EmailOptInSource { get; set; }
        public string EmailOptInBy { get; set; }
        public DateTime? EmailOptOutAt { get; set; }
        public int OpenComplaints { get; set; }
        public List<string> MissingRequired { get; set; } = new List<string>();   // Required custom fields with no value
        public string Segment { get; set; }       // New, Active, At risk, Lost (Standard and up; null otherwise)
        public string RiskReasons { get; set; }   // "No purchase in 75 days (usually every 40)" for At risk and Lost
        public int BranchId { get; set; }
        public List<FieldValue> FieldValues { get; set; } = new List<FieldValue>();
        public List<InquiryView> Inquiries { get; set; } = new List<InquiryView>();
        public List<ComplaintView> Complaints { get; set; } = new List<ComplaintView>();
        public List<FeedbackView> Feedback { get; set; } = new List<FeedbackView>();
        public int? PendingActionId { get; set; }          // the pending retention action (Standard and up), PERF-09
        public Paged<HistoryEntry> History { get; set; }   // the history's first page, All, 50 rows (null from an older API)

        /// <summary>The customer as Log action shows them (segment, value, last sale, why at risk), like a row from GET /risk.</summary>
        public RiskRow ToRisk() => new RiskRow
        {
            CustomerId = CustomerId, CustomerName = CustomerName, Segment = Segment, LifetimeValue = LifetimeValue,
            LastSaleAt = LastPurchaseDate ?? DateTime.Today, Reasons = RiskReasons
        };
    }

    public sealed class CustomerSave
    {
        public string CustomerName { get; set; }
        public string ContactNumber { get; set; }
        public string EmailAddress { get; set; }
        /// <summary>Null when the form has no Additional details (the short "+ Add contact" box), so the store's Required fields don't block it (FLD-01).</summary>
        public Dictionary<int, string> FieldValues { get; set; }
        /// <summary>FLD-02: null leaves consent as it is (the short "+ Add contact" box doesn't ask).</summary>
        public bool? EmailOptIn { get; set; }
    }

    public sealed class InquiryView
    {
        public int InquiryId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public int? CategoryId { get; set; }
        public string CategoryName { get; set; }
        public int? ProductId { get; set; }
        public string ProductName { get; set; }
        /// <summary>The waitlist entry's own status: Waiting, Contacted, Sold or Not interested (null when not on a waitlist).</summary>
        public string WaitlistStatus { get; set; }
        public string Subject { get; set; }
        public string Channel { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedByName { get; set; }
        /// <summary>The sale it became, when one was linked on Mark converted (Phase 7).</summary>
        public string ConvertedReceiptNo { get; set; }
    }

    public sealed class ComplaintView
    {
        public int ComplaintId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public int ComplaintTypeId { get; set; }
        public string ComplaintTypeName { get; set; }
        public string Priority { get; set; }
        public string Details { get; set; }
        public string Status { get; set; }
        public string ResolutionNotes { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedByName { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public string ResolvedByName { get; set; }
        /// <summary>The sale the complaint is about, when one was chosen.</summary>
        public string ReceiptNo { get; set; }
    }

    public sealed class FeedbackView
    {
        public int FeedbackId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public byte Rating { get; set; }
        public string Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedByName { get; set; }
        public string Stars => new string('★', Rating) + new string('☆', 5 - Rating);
    }

    public sealed class AvailabilityView
    {
        public int ProductId { get; set; }
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public int? CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string Kind { get; set; }   // Product or Service
        public int QuantityOnHand { get; set; }
        public string Availability { get; set; }
        public int WaitingCustomers { get; set; }
        public decimal UnitPrice { get; set; }
        public string RestockStatus { get; set; }   // "On order" while a stock request is open, else null
        public DateTime? ExpectedOn { get; set; }
    }

    /// <summary>An open (or just closed) stock request: Request stock on the Stock list or the item panel.</summary>
    public sealed class RestockView
    {
        public int ProductId { get; set; }
        public string Status { get; set; }   // On order, Received, Cancelled
        public int? Quantity { get; set; }
        public DateTime? ExpectedOn { get; set; }
        public DateTime RequestedAt { get; set; }
        public string RequestedByName { get; set; }
    }

    public sealed class NotifyWaitingResult
    {
        public int ProductId { get; set; }
        public int Notified { get; set; }
    }

    public sealed class WaitingCustomer
    {
        public int InquiryId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string ContactNumber { get; set; }
        public string EmailAddress { get; set; }
        public string Subject { get; set; }
        public DateTime CreatedAt { get; set; }
        public string WaitlistStatus { get; set; }   // Waiting, Contacted, Sold, Not interested
    }

    /// <summary>The item panel (plan 5.9): stock at this branch, how many are waiting, and the last shelf count.</summary>
    public sealed class ItemDetail
    {
        public int ProductId { get; set; }
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public int? CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string Kind { get; set; }
        public int QuantityOnHand { get; set; }
        public string Availability { get; set; }
        public int WaitingCustomers { get; set; }
        public LastCount LastCount { get; set; }
        public decimal UnitPrice { get; set; }
        public RestockView Restock { get; set; }   // the open request at this branch, or null

        public AvailabilityView ToAvailability() => new AvailabilityView
        {
            ProductId = ProductId, ProductCode = ProductCode, ProductName = ProductName, CategoryId = CategoryId, CategoryName = CategoryName,
            Kind = Kind, QuantityOnHand = QuantityOnHand, Availability = Availability, WaitingCustomers = WaitingCustomers
        };
    }

    public sealed class LastCount
    {
        public DateTime CountedAt { get; set; }
        public string CountedByName { get; set; }
        public int CountedQty { get; set; }
    }

    /// <summary>One line of an item's stock history. Kind: Count, Start (the starting count), Sale, Void.</summary>
    public sealed class StockMove
    {
        public DateTime At { get; set; }
        public string Kind { get; set; }
        public int Quantity { get; set; }
        public int? PreviousQty { get; set; }
        public string ReceiptNo { get; set; }
        public string CustomerName { get; set; }
        public string ByName { get; set; }
    }

    public sealed class ItemCreated
    {
        public int ProductId { get; set; }
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public string Kind { get; set; }
    }

    public sealed class StockCountResult
    {
        public int ProductId { get; set; }
        public int QuantityOnHand { get; set; }
        public string Availability { get; set; }
        public List<WaitingCustomer> WaitingCustomers { get; set; } = new List<WaitingCustomer>();
    }

    public sealed class UserView
    {
        public string UserId { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public bool IsActive { get; set; }
        public int BranchId { get; set; }
        public DateTime? LastSignInAt { get; set; }
        public string BranchName { get; set; }
        public string Status => IsActive ? "Active" : "Disabled";
        public string RoleName => Role == "AdminClient" ? "Admin Client" : Role;
    }

    /// <summary>POST /tenant/users: the new user and their temporary password (shown once).</summary>
    public sealed class UserCreated
    {
        public UserView User { get; set; }
        public string TemporaryPassword { get; set; }
    }

    /// <summary>Store settings, Thresholds tab.</summary>
    public sealed class StoreThresholds
    {
        public int InquiryFollowUpDays { get; set; }
        public int LowStockThreshold { get; set; }
        public int ComplaintTimeLimitDays { get; set; }
        // At-risk rules (Lab 2)
        public int MinPurchasesForPersonalCycle { get; set; }
        public int DefaultCycleDays { get; set; }
        public int MinCycleDays { get; set; }
        public decimal RecencyMultiplier { get; set; }
        public decimal LostMultiplier { get; set; }
        public int EngagementWindowDays { get; set; }
        public int RatingWindow { get; set; }
        public decimal LowRatingThreshold { get; set; }
        public int NewCustomerDays { get; set; }
        // Phase D / P7: Autonomous retention & promotion attribution
        public bool AutoRetentionEnabled { get; set; }
        public byte AutoRetentionRunHour { get; set; } = 8;
        public int PromoConversionWindowDays { get; set; } = 30;
        public byte PromoHoldoutPercent { get; set; }
    }

    /// <summary>GET /tenant/risk: one customer from vw_CustomerRisk.</summary>
    public sealed class RiskRow
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string ContactNumber { get; set; }
        public string Segment { get; set; }
        public decimal LifetimeValue { get; set; }
        public DateTime FirstSaleAt { get; set; }
        public DateTime LastSaleAt { get; set; }
        public int Receipts { get; set; }
        public int DaysSinceLast { get; set; }
        public decimal ExpectedCycleDays { get; set; }
        public string CycleSource { get; set; }
        public string Reasons { get; set; }
        public int? PendingActionId { get; set; }   // the Pending retention action, if any
        public string PendingAction { get; set; }
        public int? MatchedRuleId { get; set; }
        public string MatchedRule { get; set; }
        public int? RecommendedActionTypeId { get; set; }
        public int? RecommendedTemplateId { get; set; }
    }

    /// <summary>A retention action (UC-07, Lab 2 Phase 12).</summary>
    public sealed class RetentionActionView
    {
        public int ActionId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public int ActionTypeId { get; set; }
        public string ActionType { get; set; }
        public string InsightSource { get; set; }
        public string RiskReasons { get; set; }
        public string Justification { get; set; }
        public string AssignedToUserId { get; set; }
        public string AssignedToName { get; set; }
        public DateTime DueDate { get; set; }
        public string Status { get; set; }
        public bool Overdue { get; set; }
        public string OutcomeNotes { get; set; }
        public DateTime? OutcomeAt { get; set; }
        public string OutcomeByName { get; set; }
        public string CreatedByName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public sealed class RetentionActionType
    {
        public int ActionTypeId { get; set; }
        public string Name { get; set; }
        public short SortOrder { get; set; }
        public bool IsActive { get; set; }
        /// <summary>Phase 8: set on a type the program uses (EMAIL_OFFER); such a type can't be picked in Log action.</summary>
        public string Code { get; set; }
        public string Status => IsActive ? "Active" : "Inactive";
    }

    public sealed class Assignee
    {
        public string UserId { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public string Display => $"{FullName} · {Role}";
    }

    /// <summary>"Based on": the 7 KPIs and the 6 graphs (the final six, Revisions R2), stored by name; the chips show the graphs by their topic.</summary>
    public static class InsightSources
    {
        public static readonly string[] Kpis =
            { "Active customers", "Repeat customer rate", "Inquiry conversion", "Complaint resolution", "Average rating", "At-risk customers", "Retention success" };
        public static readonly (string Value, string Chip)[] Graphs =
        {
            ("Graph 1", "Returning vs new"), ("Graph 2", "Inquiry topics"), ("Graph 3", "Complaint types"),
            ("Graph 4", "Retention outcomes"), ("Graph 5", "Resolution speed"), ("Graph 6", "Value at risk")
        };

        public static string ChipFor(string value) => Graphs.FirstOrDefault(g => g.Value == value).Chip ?? value;
        public static string ValueFor(string chip) => Graphs.FirstOrDefault(g => g.Chip == chip).Value ?? chip;
    }

    public sealed class RiskCounts
    {
        public int AtRisk { get; set; }
        public int Lost { get; set; }
        public int New { get; set; }
        public int Active { get; set; }
    }

    public sealed class RiskPage : Paged<RiskRow>
    {
        public RiskCounts Counts { get; set; } = new RiskCounts();
    }

    /// <summary>The Reports preview line: "42 interactions · 27 sales · ₱318,400.00".</summary>
    public sealed class ReportPreview
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public int Interactions { get; set; }
        public int Sales { get; set; }
        public int VoidedSales { get; set; }   // included in Sales: the PDF lists them, marked Voided
        public decimal SalesTotal { get; set; }
        public int OpenComplaints { get; set; }
    }

    /// <summary>Fixed option lists that match the API's check constraints.</summary>
    public static class Options
    {
        public static readonly string[] Channels = { "Walk-in", "Phone", "Chat", "Email" };
        public static readonly string[] InquiryStatuses = { "Open", "Waiting for Stock", "Closed" };   // Converted is automatic
        public static readonly string[] Priorities = { "Low", "Medium", "High" };
        public static readonly string[] ComplaintStatuses = { "Open", "In Progress", "Resolved" };
        public static readonly string[] PaymentMethods = { "Cash", "Card", "E-Wallet", "Bank Transfer" };
        public static readonly string[] CategoryKinds = { "Product", "Service" };
        public static readonly string[] FieldTypes = { "Text", "Number", "Date", "Choice" };
        public static readonly string[] UserRoles = { "Staff", "Manager", "AdminClient" };
    }

    /// <summary>GET /tenant/follow-ups, counts only: the sidebar badge and shortcuts.</summary>
    public sealed class FollowUpSummary
    {
        public string Scope { get; set; }
        public int Total { get; set; }
        public FollowUpGroup Complaints { get; set; } = new FollowUpGroup();
        public FollowUpGroup ReadyToCall { get; set; } = new FollowUpGroup();
        public FollowUpGroup Inquiries { get; set; } = new FollowUpGroup();
    }

    public sealed class FollowUpGroup
    {
        public int Total { get; set; }
        public int Overdue { get; set; }
    }

    /// <summary>One person in the offline copy (GET /tenant/customers/picks: every active person, one call).</summary>
    public sealed class CustomerPick
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string ContactNumber { get; set; }
        public string EmailAddress { get; set; }
        public string Status { get; set; }
    }

    /// <summary>GET /tenant/customers/by-mobile/{n}: the person who already has this number.</summary>
    public sealed class MobileMatch
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string ContactNumber { get; set; }
        public bool IsActive { get; set; }
        public string Status { get; set; }
    }

    /// <summary>One entry of GET /tenant/customers/{id}/history. Ref is the receipt number for a sale, otherwise the id.</summary>
    public sealed class HistoryEntry
    {
        public string Kind { get; set; }
        public string Ref { get; set; }
        public DateTime At { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }
        public string Status { get; set; }
        public decimal? Amount { get; set; }
        public string By { get; set; }
    }

    /// <summary>One row per receipt (GET /tenant/sales).</summary>
    public sealed class SaleSummary
    {
        public string ReceiptNo { get; set; }
        public DateTime SaleDate { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string Items { get; set; }
        public int LineCount { get; set; }
        public string PaymentMethod { get; set; }
        public decimal Total { get; set; }
        public string Status { get; set; }
        public string RecordedBy { get; set; }
    }

    public sealed class SalePage : Paged<SaleSummary>
    {
        public decimal TotalAmount { get; set; }
    }

    /// <summary>GET /tenant/follow-ups with its rows (Home's "Needs you today").</summary>
    public sealed class FollowUpPage
    {
        public string Scope { get; set; }
        public FollowUpSettings Settings { get; set; } = new FollowUpSettings();
        public int Total { get; set; }
        public FollowUpList<ComplaintFollowUp> Complaints { get; set; } = new FollowUpList<ComplaintFollowUp>();
        public FollowUpList<ReadyToCallRow> ReadyToCall { get; set; } = new FollowUpList<ReadyToCallRow>();
        public FollowUpList<InquiryFollowUp> Inquiries { get; set; } = new FollowUpList<InquiryFollowUp>();
        public FollowUpList<RetentionActionView> RetentionDue { get; set; } = new FollowUpList<RetentionActionView>();   // Lab 2
    }

    /// <summary>
    /// GET /tenant/home: Home in one request (revision task 4.4). Numbers: Manager and Admin Client (null for Staff); Needs and
    /// TodaySales: Staff and Manager (null for the Admin Client); Counts: the shell's badge, Shortcuts and bell.
    /// </summary>
    public sealed class HomeSummary
    {
        public HomeNumbers Numbers { get; set; }
        public FollowUpPage Needs { get; set; }
        public SalePage TodaySales { get; set; }
        public FollowUpSummary Counts { get; set; } = new FollowUpSummary();
    }

    /// <summary>Home's number row inputs: recorded sales, people added (inactive ones too), open complaints, waiting for stock.</summary>
    public sealed class HomeNumbers
    {
        public decimal SalesThisMonth { get; set; }
        public decimal SalesLastMonth { get; set; }
        public int NewThisMonth { get; set; }
        public int NewLastMonth { get; set; }
        public int OpenComplaints { get; set; }
        public int WaitingForStock { get; set; }
    }

    public sealed class FollowUpSettings
    {
        public int InquiryFollowUpDays { get; set; } = 3;
        public int ComplaintTimeLimitDays { get; set; } = 7;
    }

    public sealed class FollowUpList<T>
    {
        public List<T> Items { get; set; } = new List<T>();
        public int Total { get; set; }
        public int Overdue { get; set; }
    }

    public sealed class ComplaintFollowUp
    {
        public int ComplaintId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string ComplaintType { get; set; }
        public string Priority { get; set; }
        public string Details { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public int AgeDays { get; set; }
        public bool Overdue { get; set; }
    }

    public sealed class ReadyToCallRow
    {
        public int InquiryId { get; set; }
        public int ProductId { get; set; }
        public int QuantityOnHand { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string ContactNumber { get; set; }
        public string ItemName { get; set; }
        public string WaitlistStatus { get; set; }
        public int WaitedDays { get; set; }
    }

    public sealed class InquiryFollowUp
    {
        public int InquiryId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string Subject { get; set; }
        public string ItemName { get; set; }
        public int AgeDays { get; set; }
    }

    /// <summary>GET /tenant/sales/{receiptNo}: one sale with its lines.</summary>
    public sealed class SaleDetail
    {
        public string ReceiptNo { get; set; }
        public DateTime SaleDate { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string ContactNumber { get; set; }
        public string PaymentMethod { get; set; }
        public decimal Total { get; set; }
        public string Status { get; set; }
        public string RecordedBy { get; set; }
        public DateTime RecordedAt { get; set; }
        public string VoidReason { get; set; }
        public DateTime? VoidedAt { get; set; }
        public List<SaleLine> Lines { get; set; } = new List<SaleLine>();
        /// <summary>The optional note given with the void reason (Phase 7).</summary>
        public string VoidNote { get; set; }
    }

    public sealed class SaleLine
    {
        public int PurchaseId { get; set; }
        public int? ProductId { get; set; }
        public string ItemName { get; set; }
        public string CategoryName { get; set; }
        public string Kind { get; set; }
        public short Quantity { get; set; }
        public decimal Amount { get; set; }
        public bool IsVoided { get; set; }
        public string SerialNo { get; set; }
    }

    /// <summary>POST /tenant/sales: what was saved.</summary>
    public sealed class SaleSaved
    {
        public string ReceiptNo { get; set; }
        public decimal Total { get; set; }
        public int Lines { get; set; }
        public int WaitlistClosed { get; set; }
        public string Message { get; set; }
    }

    /// <summary>One step in an inquiry's or complaint's status history.</summary>
    public sealed class StatusChangeView
    {
        public string FromStatus { get; set; }
        public string ToStatus { get; set; }
        public string Notes { get; set; }
        public DateTime ChangedAt { get; set; }
        public string ChangedByName { get; set; }
    }
}
