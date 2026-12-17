namespace Aperture.Domain.Entities
{
    /// <summary>Dedicated status-change audit trail for Inquiries (D4), replacing polymorphic StatusChanges.</summary>
    public class InquiryStatusChange
    {
        public int InquiryStatusChangeId { get; set; }
        public int InquiryId { get; set; }
        public string? FromStatus { get; set; }
        public string ToStatus { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public DateTime ChangedAt { get; set; }
        public string ChangedBy { get; set; } = string.Empty;
        public Guid? ClientRowId { get; set; }
        public DateTime? SyncedAt { get; set; }

        public Inquiry? Inquiry { get; set; }
        public TenantUser? ChangedByUser { get; set; }
    }

    public static class StatusChangeKinds
    {
        public const string Inquiry = "Inquiry";
        public const string Complaint = "Complaint";
    }
}
