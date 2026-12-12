namespace Aperture.Domain.Entities
{
    /// <summary>UC-02 complaint. Staff resolve Low and Medium; only a Manager resolves High.</summary>
    public class Complaint : ISyncTracked
    {
        // ----- sync (Revisions R1): see ISyncTracked -----
        public System.DateTime? SyncedAt { get; set; }
        public System.Guid? ClientRowId { get; set; }

        public int ComplaintId { get; set; }

        public int BranchId { get; set; } = Branch.MainBranchId;

        public int CustomerId { get; set; }

        public int ComplaintTypeId { get; set; }

        public string Priority { get; set; } = ComplaintPriority.Low;

        public string Details { get; set; } = string.Empty;

        public string Status { get; set; } = ComplaintStatus.Open;

        public string? ResolutionNotes { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? ResolvedAt { get; set; }

        public string CreatedBy { get; set; } = string.Empty;

        public string? ResolvedBy { get; set; }

        /// <summary>Optional receipt header FK (D5).</summary>
        public int? ReceiptId { get; set; }

        public Customer? Customer { get; set; }

        public ComplaintType? ComplaintType { get; set; }

        public Receipt? Receipt { get; set; }

        public TenantUser? CreatedByUser { get; set; }

        public TenantUser? ResolvedByUser { get; set; }
    }

    public static class ComplaintPriority
    {
        public const string Low = "Low";
        public const string Medium = "Medium";
        public const string High = "High";
        public static readonly string[] All = { Low, Medium, High };
    }

    public static class ComplaintStatus
    {
        public const string Open = "Open";
        public const string InProgress = "In Progress";
        public const string Resolved = "Resolved";
        public static readonly string[] All = { Open, InProgress, Resolved };
    }
}
