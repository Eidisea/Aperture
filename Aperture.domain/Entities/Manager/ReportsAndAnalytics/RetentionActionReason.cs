using Aperture.Domain.Entities;

namespace Aperture.Domain.Entities.Manager.ReportsAndAnalytics
{
    /// <summary>Canonical risk-reason codes explaining why a customer was flagged at risk or lost (Note 1).</summary>
    public static class RiskReasonCodes
    {
        public const byte OverdueCycleId = 1;
        public const byte LostCycleId = 2;
        public const byte OpenComplaintPastLimitId = 3;
        public const byte LowRecentRatingId = 4;
        public const byte RuleCustomId = 5;

        public const string OverdueCycle = "OVERDUE_CYCLE";
        public const string LostCycle = "LOST_CYCLE";
        public const string OpenComplaintPastLimit = "OPEN_COMPLAINT_PAST_LIMIT";
        public const string LowRecentRating = "LOW_RECENT_RATING";
        public const string RuleCustom = "RULE_CUSTOM";
    }

    /// <summary>Lookup table of structured risk reasons normalized out of RetentionActions.RiskReasons (Note 1).</summary>
    public sealed class RiskReason
    {
        public byte ReasonId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public short SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>Many-to-many junction linking a retention action to the structured risk reasons that triggered it (Note 1).</summary>
    public sealed class RetentionActionReason
    {
        public int ActionId { get; set; }
        public byte ReasonId { get; set; }
        /// <summary>Point-in-time human-readable reading for this specific reason (e.g., "No purchase in 206 days (usually every 128)").</summary>
        public string? ObservedSummary { get; set; }

        public RetentionAction? Action { get; set; }
        public RiskReason? Reason { get; set; }
    }
}
