namespace Aperture.domain.entities
{
    /// <summary>
    /// One step in an inquiry's or a complaint's life (plan 5.8, the interaction panel's history): logged, then each
    /// status change with who made it, when, and the notes given (a complaint's resolution notes).
    /// </summary>
    public class StatusChange : ISyncTracked
    {
        // ----- sync (Revisions R1): see ISyncTracked -----
        public bool IsSynced { get; set; } = true;
        public System.DateTime? SyncedAt { get; set; }
        public System.Guid? ClientRowId { get; set; }

        public int StatusChangeId { get; set; }

        public string RecordKind { get; set; } = StatusChangeKinds.Inquiry;   // Inquiry or Complaint

        public int RecordId { get; set; }

        public string? FromStatus { get; set; }      // null when the record was logged

        public string ToStatus { get; set; } = string.Empty;

        public string? Notes { get; set; }

        public DateTime ChangedAt { get; set; } = DateTime.Now;

        public string ChangedBy { get; set; } = string.Empty;

        public string ChangedByName { get; set; } = string.Empty;
    }

    public static class StatusChangeKinds
    {
        public const string Inquiry = "Inquiry";
        public const string Complaint = "Complaint";
    }
}
