namespace Aperture.Domain.Entities
{
    public class Company
    {
        public int CompanyId { get; set; }

        public string CompanyCode { get; set; } = string.Empty;

        public string CompanyName { get; set; } = string.Empty;

        /// <summary>Derived from Status (D9: single source of truth; Companies.IsActive dropped in R7).</summary>
        public bool IsActive => Status == CompanyStatus.Active;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // ---------- Subscription (Task 4) ----------
        public string PlanCode { get; set; } = "BASIC";

        public string Status { get; set; } = CompanyStatus.Active;   // Active or Suspended

        public DateTime SubscriptionStart { get; set; } = DateTime.UtcNow.Date;

        public DateTime SubscriptionEnd { get; set; } = DateTime.UtcNow.Date.AddYears(1);

        public Plan? Plan { get; set; }
    }

    public static class CompanyStatus
    {
        public const string Active = "Active";
        public const string Suspended = "Suspended";
    }

    public static class PlanCodes
    {
        public const string Basic = "BASIC";
        public const string Standard = "STANDARD";
        public const string Premium = "PREMIUM";
    }
}
