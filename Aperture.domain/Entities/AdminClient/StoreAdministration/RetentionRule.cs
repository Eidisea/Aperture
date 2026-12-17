namespace Aperture.Domain.Entities.AdminClient.StoreAdministration
{
    /// <summary>
    /// A store's retention rule (final round, note 2): when its conditions hold for a customer, vw_CustomerRisk puts the
    /// customer in <see cref="TargetSegment"/>. Rules are data, so an Admin Client can add, edit, reorder and switch them
    /// off. The four system rules reproduce the risk logic the store had before rules were data.
    /// </summary>
    public class RetentionRule
    {
        public int RuleId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        /// <summary>Why the store watches for this (shown with the evidence and in STRATEGY.md).</summary>
        public string BusinessReason { get; set; } = string.Empty;
        /// <summary>Lower runs first; when several rules match, the lowest number decides the segment.</summary>
        public short Priority { get; set; }
        public bool IsActive { get; set; } = true;
        /// <summary><see cref="RiskSegments.AtRisk"/> or <see cref="RiskSegments.Lost"/>.</summary>
        public string TargetSegment { get; set; } = RiskSegments.AtRisk;
        /// <summary>Which sentence the risk view writes for this rule: one of <see cref="RuleReasonKinds"/>, or null for the rule's name.</summary>
        public string? ReasonKind { get; set; }
        public int? RecommendedActionTypeId { get; set; }
        public int? DefaultTemplateId { get; set; }
        public int? CooldownDays { get; set; }
        public decimal? MinLifetimeValue { get; set; }
        public bool BlockIfOpenComplaint { get; set; } = true;
        public string ExecutionMode { get; set; } = RuleExecutionModes.Manual;
        public int? AutoSendTemplateId { get; set; }
        public bool IsSystemDefault { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedByUserId { get; set; }

        public List<RetentionRuleCondition> Conditions { get; set; } = new();
        public RetentionActionType? RecommendedActionType { get; set; }
        public EmailTemplate? DefaultTemplate { get; set; }
        public EmailTemplate? AutoSendTemplate { get; set; }
        public TenantUser? UpdatedByUser { get; set; }
    }

    /// <summary>
    /// One test inside a rule: <c>Metric Operator Threshold</c>. Conditions with the same <see cref="LogicalGroup"/> must
    /// all hold (AND); the rule matches when any group holds (OR). The threshold is <see cref="CompareToSetting"/>'s value
    /// in TenantSettings when that is set, so the Store settings sliders keep working, otherwise <see cref="ThresholdValue"/>.
    /// </summary>
    public class RetentionRuleCondition
    {
        public int ConditionId { get; set; }
        public int RuleId { get; set; }
        public byte LogicalGroup { get; set; } = 1;
        public string Metric { get; set; } = string.Empty;
        public string Operator { get; set; } = RuleOperators.Gt;
        public decimal? ThresholdValue { get; set; }
        public string? CompareToSetting { get; set; }

        public RetentionRule? Rule { get; set; }
    }

    /// <summary>Who changed a rule, when, and what it looked like before and after (JSON).</summary>
    public class RetentionRuleAudit
    {
        public int AuditId { get; set; }
        public int? RuleId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string ChangedByUserId { get; set; } = string.Empty;
        public DateTime ChangedAt { get; set; }
        public string? BeforeJson { get; set; }
        public string? AfterJson { get; set; }

        public RetentionRule? Rule { get; set; }
        public TenantUser? ChangedByUser { get; set; }
    }

    /// <summary>The customer measures a condition can test; vw_CustomerRisk computes each one.</summary>
    public static class RuleMetrics
    {
        /// <summary>Days since the last purchase divided by the customer's expected cycle (1.5 = half a cycle overdue).</summary>
        public const string CycleRatio = "CycleRatio";
        public const string DaysSinceLastPurchase = "DaysSinceLastPurchase";
        /// <summary>1 when the customer had an inquiry, complaint, rating or action within the engagement window, else 0.</summary>
        public const string EngagedInWindow = "EngagedInWindow";
        /// <summary>Days the oldest unresolved complaint has been open (no open complaint: the condition never holds).</summary>
        public const string OpenComplaintDays = "OpenComplaintDays";
        /// <summary>Average of the last N ratings, N from TenantSettings.RatingWindow (no ratings: never holds).</summary>
        public const string RecentAvgRating = "RecentAvgRating";
        public const string LifetimeValue = "LifetimeValue";
        public const string ReceiptsCount = "ReceiptsCount";

        public static readonly string[] All =
            { CycleRatio, DaysSinceLastPurchase, EngagedInWindow, OpenComplaintDays, RecentAvgRating, LifetimeValue, ReceiptsCount };
    }

    public static class RuleOperators
    {
        public const string Gt = "GT", Gte = "GTE", Lt = "LT", Lte = "LTE", Eq = "EQ", Neq = "NEQ";
        public static readonly string[] All = { Gt, Gte, Lt, Lte, Eq, Neq };
    }

    /// <summary>The TenantSettings columns a condition may compare against.</summary>
    public static class RuleSettings
    {
        public static readonly string[] All =
            { "RecencyMultiplier", "LostMultiplier", "ComplaintTimeLimitDays", "LowRatingThreshold", "EngagementWindowDays", "NewCustomerDays" };
    }

    public static class RuleReasonKinds
    {
        public const string Recency = "Recency", Complaint = "Complaint", Rating = "Rating";
        public static readonly string[] All = { Recency, Complaint, Rating };
    }

    public static class RuleAuditActions
    {
        public const string Created = "Created", Updated = "Updated", Reordered = "Reordered", Toggled = "Toggled";
    }

    public static class RuleExecutionModes
    {
        public const string Manual = "Manual", AutoQueue = "AutoQueue", Autonomous = "Autonomous";
        public static readonly string[] All = { Manual, AutoQueue, Autonomous };
    }

    /// <summary>Audit log for each scheduled or manual autonomous retention engine run.</summary>
    public class RetentionAutomationRun
    {
        public int RunId { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public string TriggerKind { get; set; } = AutomationTriggerKinds.Scheduled;
        public int RulesEvaluated { get; set; }
        public int ActionsQueued { get; set; }
        public int EmailsAutoSent { get; set; }
        public int HoldoutsAssigned { get; set; }
        public int SkippedCount { get; set; }
        public string Status { get; set; } = AutomationRunStatuses.Running;
        public string? Summary { get; set; }
    }

    public static class AutomationTriggerKinds
    {
        public const string Scheduled = "Scheduled", ManualRun = "ManualRun";
    }

    public static class AutomationRunStatuses
    {
        public const string Running = "Running", Completed = "Completed", Halted = "Halted", Failed = "Failed";
    }
}
