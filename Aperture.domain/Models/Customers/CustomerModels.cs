namespace Aperture.Domain.Models.Customers
{
    public sealed record CustomerSave(
        string CustomerName, string? ContactNumber, string? EmailAddress,
        Dictionary<int, string?>? FieldValues, bool? EmailOptIn = null);

    public sealed record CustomerSummary(
        int CustomerId, string CustomerCode, string CustomerName, string? ContactNumber, string? EmailAddress,
        bool IsActive, int PurchaseCount, decimal LifetimeValue, DateTime? LastPurchaseDate, string? Segment,
        string Status, int SalesCount, int BranchId = 1, string? BranchName = null);

    /// <summary>One sale line in a customer's detail (its Purchases list, and the totals worked out from it).</summary>
    public sealed record PurchaseView(int PurchaseId, int CustomerId, string CustomerName, string? ReceiptNo, int? ProductId,
        string ItemName, int CategoryId, string CategoryName, short Quantity, decimal Amount, string PaymentMethod,
        DateTime PurchaseDate, bool IsVoided, string? VoidReason, DateTime? VoidedAt, string CreatedByName);

    /// <summary>One person in the offline copy (GET /tenant/customers/picks).</summary>
    public sealed record CustomerPick(int CustomerId, string CustomerName, string? ContactNumber, string? EmailAddress, string Status);

    public static class PersonStatus
    {
        public const string Contact = "Contact";
        public const string Customer = "Customer";
        public const string Inactive = "Inactive";
    }

    public sealed record MobileMatch(int CustomerId, string CustomerCode, string CustomerName, string? ContactNumber,
        string? EmailAddress, bool IsActive, string Status);

    /// <summary>One entry of a customer's timeline. Ref is the receipt number for a sale, otherwise the record id.</summary>
    public sealed record HistoryEntry(string Kind, string Ref, DateTime At, string Title, string Detail, string Status,
        decimal? Amount, string By);

    public static class HistoryKinds
    {
        public const string Sale = "Sale", Inquiry = "Inquiry", Waitlist = "Waitlist", Complaint = "Complaint", Feedback = "Feedback",
            Retention = "Retention";
        public static readonly string[] All = { Sale, Inquiry, Waitlist, Complaint, Feedback, Retention };
    }

    public static class CustomerSegments
    {
        public const string Inactive = "Inactive";
    }

    public sealed record FieldValueDto(int FieldId, string Label, string FieldType, string? Choices, bool IsActive, string? Value);

    public sealed record CustomerPicksResponse(List<CustomerPick> Items, int Total);

    public sealed record CustomerDetail(
        int CustomerId, string CustomerCode, string CustomerName, string ContactNumber, string? EmailAddress,
        bool IsActive, DateTime CreatedAt, int BranchId,
        bool EmailOptIn, DateTime? EmailOptInAt, string? EmailOptInSource, string? EmailOptInBy, DateTime? EmailOptOutAt,
        int PurchaseCount, int SalesCount, DateTime? FirstSaleDate, int OpenComplaints, string Status,
        decimal LifetimeValue, DateTime? LastPurchaseDate, string? Segment, string? RiskReasons,
        List<string> MissingRequired, List<FieldValueDto> FieldValues,
        List<Aperture.Domain.Models.Interactions.InquiryView> Inquiries,
        List<Aperture.Domain.Models.Interactions.ComplaintView> Complaints,
        List<Aperture.Domain.Models.Interactions.FeedbackView> Feedback,
        List<PurchaseView> Purchases,
        int? PendingActionId,
        Aperture.Domain.Models.Common.Paged<HistoryEntry> History);
}
