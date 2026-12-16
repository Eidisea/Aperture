namespace Aperture.Domain.Entities.Shared.ReportsAndAnalytics
{
    /// <summary>
    /// Final round P7 (notes 6 and 7): why one promotional email was sent, frozen with the send (one row per EmailSends row).
    /// Why this customer: the action's RetentionActionEvidence. Why this offer: the template reason below. The eligibility
    /// checks hold what was true at send time (RA 10173 consent, opt-out, cooldown, daily cap, address).
    /// </summary>
    public sealed class EmailSendEvidence
    {
        public int SendId { get; set; }
        public DateTime CheckedAt { get; set; }

        // ----- eligibility at send time -----
        public bool ConsentOptIn { get; set; }
        public DateTime? ConsentAt { get; set; }
        public string? ConsentSource { get; set; }
        public bool Unsubscribed { get; set; }
        public bool AddressValid { get; set; }
        public int CooldownDays { get; set; }
        public DateTime? LastPromoAt { get; set; }
        public bool CooldownPassed { get; set; }
        public int SentTodayBefore { get; set; }
        public int DailyCap { get; set; }
        public string Segment { get; set; } = string.Empty;

        // ----- why this offer -----
        public int TemplateId { get; set; }
        public int? RuleId { get; set; }
        /// <summary><see cref="OfferReasons"/>: the rule's default template, a category match, or the staff member's choice.</summary>
        public string TemplateReason { get; set; } = OfferReasons.StaffChoice;
        public string? LastCategory { get; set; }
        public string? CategoryMatch { get; set; }
        public string? ValueBand { get; set; }
        public decimal? LifetimeValue { get; set; }

        public EmailSend? Send { get; set; }
    }

    public static class OfferReasons
    {
        public const string RuleDefault = "RuleDefault", CategoryMatch = "CategoryMatch", StaffChoice = "StaffChoice";
        public static readonly string[] All = { RuleDefault, CategoryMatch, StaffChoice };
    }
}
