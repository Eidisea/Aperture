namespace Aperture.Domain.Entities
{
    /// <summary>UC-02 inquiry: a customer's question, optionally about a listed product.</summary>
    public class Inquiry : ISyncTracked
    {
        // ----- sync (Revisions R1): see ISyncTracked -----
        public bool IsSynced { get; set; } = true;
        public System.DateTime? SyncedAt { get; set; }
        public System.Guid? ClientRowId { get; set; }

        public int InquiryId { get; set; }

        public int BranchId { get; set; } = Branch.MainBranchId;

        public int CustomerId { get; set; }

        public int? CategoryId { get; set; }          // null = general question

        public int? ProductId { get; set; }           // the item asked about, if listed

        public string Subject { get; set; } = string.Empty;

        public string Channel { get; set; } = InquiryChannels.WalkIn;

        public string Status { get; set; } = InquiryStatus.Open;

        /// <summary>
        /// The waitlist entry's own status (null = this inquiry is not on a waitlist). It starts as Waiting
        /// when the inquiry is logged as "Waiting for Stock", then moves Contacted, Sold or Not interested.
        /// </summary>
        public string? WaitlistStatus { get; set; }
        public DateTime? WaitlistUpdatedAt { get; set; }

        /// <summary>Optional receipt header FK when the inquiry is marked Converted (D5).</summary>
        public int? ConvertedReceiptId { get; set; }

        /// <summary>Legacy receipt number text (dual-written in R6, dropped in R7).</summary>
        public string? ConvertedReceiptNo { get; set; }

        public DateTime CreatedAt { get; set; }

        public string CreatedBy { get; set; } = string.Empty;        // user id (FK -> dbo.Users)

        public string CreatedByName { get; set; } = string.Empty;

        public Customer? Customer { get; set; }

        public ProductCategory? Category { get; set; }

        public Product? Product { get; set; }

        public Receipt? ConvertedReceipt { get; set; }

        public TenantUser? CreatedByUser { get; set; }
    }

    public static class InquiryStatus
    {
        public const string Open = "Open";
        public const string WaitingForStock = "Waiting for Stock";
        public const string Converted = "Converted";
        public const string Closed = "Closed";
        public static readonly string[] All = { Open, WaitingForStock, Converted, Closed };
    }

    /// <summary>Waitlist entry statuses (plan section 6: Waiting · Contacted · Sold · Not interested).</summary>
    public static class WaitlistStatus
    {
        public const string Waiting = "Waiting";
        public const string Contacted = "Contacted";
        public const string Sold = "Sold";
        public const string NotInterested = "Not interested";
        public static readonly string[] All = { Waiting, Contacted, Sold, NotInterested };
        public static readonly string[] Open = { Waiting, Contacted };   // still waiting on someone
    }

    public static class InquiryChannels
    {
        public const string WalkIn = "Walk-in";
        public const string Phone = "Phone";
        public const string Chat = "Chat";
        public const string Email = "Email";
        public static readonly string[] All = { WalkIn, Phone, Chat, Email };
    }
}
