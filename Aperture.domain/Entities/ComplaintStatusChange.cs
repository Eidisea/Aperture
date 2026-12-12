namespace Aperture.Domain.Entities
{
    /// <summary>Dedicated status-change audit trail for Complaints (D4), replacing polymorphic StatusChanges.</summary>
    public class ComplaintStatusChange
    {
        public int ComplaintStatusChangeId { get; set; }
        public int ComplaintId { get; set; }
        public string? FromStatus { get; set; }
        public string ToStatus { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public DateTime ChangedAt { get; set; }
        public string ChangedBy { get; set; } = string.Empty;
        public Guid? ClientRowId { get; set; }
        public DateTime? SyncedAt { get; set; }

        public Complaint? Complaint { get; set; }
        public TenantUser? ChangedByUser { get; set; }
    }
}
