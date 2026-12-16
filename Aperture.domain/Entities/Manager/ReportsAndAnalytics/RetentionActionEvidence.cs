namespace Aperture.Domain.Entities.Manager.ReportsAndAnalytics
{
    /// <summary>
    /// Final round P7 (notes 6 and 7): one fact behind a retention action, frozen when the action is created and never
    /// updated. A rule condition stores the value seen, the threshold and the rule; context rows store the value band and
    /// the records the measure came from (receipt, complaint, feedback).
    /// </summary>
    public sealed class RetentionActionEvidence
    {
        public long EvidenceId { get; set; }
        public int ActionId { get; set; }
        /// <summary><see cref="EvidenceTypes"/>.</summary>
        public string EvidenceType { get; set; } = EvidenceTypes.RuleCondition;
        public string Metric { get; set; } = string.Empty;
        public string? Operator { get; set; }
        public decimal? ObservedValue { get; set; }
        public decimal? Threshold { get; set; }
        /// <summary>The TenantSettings column the threshold came from, if any.</summary>
        public string? ThresholdSetting { get; set; }
        public int? RuleId { get; set; }
        /// <summary>The table of the record the value came from (Receipts, Complaints, Feedback), when there is one.</summary>
        public string? SourceTable { get; set; }
        public int? SourceId { get; set; }
        public string Summary { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; }

        public RetentionAction? Action { get; set; }
    }

    public static class EvidenceTypes
    {
        /// <summary>A condition of the rule that put the customer at risk, with the value seen and the threshold.</summary>
        public const string RuleCondition = "RuleCondition";
        /// <summary>A measure that explains the customer without deciding the segment (value band, receipts, last purchase).</summary>
        public const string Context = "Context";
        public static readonly string[] All = { RuleCondition, Context };
    }
}
