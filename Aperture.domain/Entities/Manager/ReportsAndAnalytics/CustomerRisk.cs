namespace Aperture.Domain.Entities
{
    /// <summary>
    /// One row of dbo.vw_CustomerRisk (Lab 2, Phase 11): an active customer with at least one non-voided sale, their
    /// expected buying cycle, and the segment the store's At-risk rules give them today. Read-only; computed in SQL.
    /// </summary>
    public class CustomerRisk
    {
        public int CustomerId { get; set; }
        public DateTime FirstSaleAt { get; set; }
        public DateTime LastSaleAt { get; set; }
        public int Receipts { get; set; }
        public decimal LifetimeValue { get; set; }
        public decimal ExpectedCycleDays { get; set; }
        public string CycleSource { get; set; } = "";       // Personal, Category or Default
        public int DaysSinceLast { get; set; }
        public bool Overdue { get; set; }
        public bool OpenComplaintPastLimit { get; set; }
        public decimal? RecentAvgRating { get; set; }
        public string Segment { get; set; } = "";            // New, Active, At risk, Lost
        public string? Reasons { get; set; }                 // plain sentences joined with " · "
        /// <summary>Final round P6: the active RetentionRule that decided the segment (lowest priority that matched); null for New and Active.</summary>
        public int? MatchedRuleId { get; set; }
    }

    public static class RiskSegments
    {
        public const string New = "New";
        public const string Active = "Active";
        public const string AtRisk = "At risk";
        public const string Lost = "Lost";
    }
}
