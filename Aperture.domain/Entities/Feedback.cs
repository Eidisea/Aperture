namespace Aperture.Domain.Entities
{
    /// <summary>UC-02 feedback: a 1 to 5 rating with an optional comment.</summary>
    public class Feedback : ISyncTracked
    {
        // ----- sync (Revisions R1): see ISyncTracked -----
        public bool IsSynced { get; set; } = true;
        public System.DateTime? SyncedAt { get; set; }
        public System.Guid? ClientRowId { get; set; }

        public int FeedbackId { get; set; }

        public int BranchId { get; set; } = Branch.MainBranchId;

        public int CustomerId { get; set; }

        public byte Rating { get; set; }

        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; }

        public string CreatedBy { get; set; } = string.Empty;

        public string CreatedByName { get; set; } = string.Empty;

        public Customer? Customer { get; set; }

        public TenantUser? CreatedByUser { get; set; }
    }
}
