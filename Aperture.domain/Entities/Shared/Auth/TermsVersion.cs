namespace Aperture.Domain.Entities.Shared.Auth
{
    /// <summary>
    /// Platform-wide Terms of Service and RA 10173 Data Privacy Policy version stored in MasterCrm.
    /// Exactly one row has <see cref="IsCurrent"/> = true at any time.
    /// </summary>
    public class TermsVersion
    {
        public int TermsVersionId { get; set; }
        public string VersionCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string SummaryBullets { get; set; } = string.Empty;
        public string ContentMarkdown { get; set; } = string.Empty;
        public DateTime EffectiveAt { get; set; }
        public bool IsCurrent { get; set; }
        public DateTime CreatedAt { get; set; }

        public List<UserTermsAcceptance> Acceptances { get; set; } = new();
    }

    /// <summary>
    /// Immutable clickwrap acceptance record linking an AspNetUsers account to a <see cref="TermsVersion"/>.
    /// </summary>
    public class UserTermsAcceptance
    {
        public long AcceptanceId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public int TermsVersionId { get; set; }
        public DateTime AcceptedAt { get; set; }
        public string? AppVersion { get; set; }
        public string? UserAgent { get; set; }

        public TermsVersion? TermsVersion { get; set; }
    }
}
