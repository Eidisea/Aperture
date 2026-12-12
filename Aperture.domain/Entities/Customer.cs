namespace Aperture.Domain.Entities
{
    public class Customer : ISyncTracked
    {
        // ----- sync (Revisions R1): see ISyncTracked -----
        public bool IsSynced { get; set; } = true;
        public System.DateTime? SyncedAt { get; set; }
        public System.Guid? ClientRowId { get; set; }

        public int CustomerId { get; set; }

        public string CustomerCode { get; set; } = string.Empty;

        public string CustomerName { get; set; } = string.Empty;

        public string ContactNumber { get; set; } = string.Empty;

        public string? EmailAddress { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; }

        public int BranchId { get; set; } = Branch.MainBranchId;   // home branch

        // ----- promo-email consent (FLD-02, phase 8; RA 10173): never pre-ticked, given only with an email on file -----

        /// <summary>The customer agreed to receive offers by email. False for everyone until a person ticks it.</summary>
        public bool EmailOptIn { get; set; }

        /// <summary>Store time when consent was last given.</summary>
        public DateTime? EmailOptInAt { get; set; }

        /// <summary><see cref="ConsentSources"/>: Counter (asked when the contact was added) or Edit (changed later).</summary>
        public string? EmailOptInSource { get; set; }

        /// <summary>Who ticked it (legacy display name; dual-written in R6, dropped in R7).</summary>
        public string? EmailOptInBy { get; set; }

        /// <summary>User who recorded consent (D2 FK -> dbo.Users).</summary>
        public string? EmailOptInByUserId { get; set; }

        /// <summary>Set by the unsubscribe link or by unticking. A customer with this date can't be emailed.</summary>
        public DateTime? EmailOptOutAt { get; set; }

        /// <summary>The secret in the unsubscribe link; set when consent is first given, never shown on a screen.</summary>
        public Guid? UnsubscribeToken { get; set; }

        public TenantUser? EmailOptInByUser { get; set; }
    }

    public static class ConsentSources
    {
        public const string Counter = "Counter", Edit = "Edit";
    }
}
