namespace Aperture.Domain.Models.Retention
{
    /// <summary>Final round P6 (note 2): one condition of a retention rule, as sent and returned by tenant/retention/rules.</summary>
    public sealed record RuleConditionDto(byte LogicalGroup, string Metric, string Operator, decimal? ThresholdValue, string? CompareToSetting);

    public sealed record RetentionRuleDto(int RuleId, string Name, string? Description, string BusinessReason, short Priority,
        bool IsActive, string TargetSegment, string? ReasonKind, int? RecommendedActionTypeId, string? RecommendedActionType,
        int? DefaultTemplateId, string? DefaultTemplate, int? CooldownDays, bool IsSystemDefault,
        IReadOnlyList<RuleConditionDto> Conditions, int MatchedCustomers, DateTime CreatedAt, DateTime? UpdatedAt, string? UpdatedByName,
        decimal? MinLifetimeValue = null, bool BlockIfOpenComplaint = true, string ExecutionMode = "Manual",
        int? AutoSendTemplateId = null, string? AutoSendTemplate = null);

    public sealed record RetentionRuleSave(string? Name, string? Description, string? BusinessReason, short? Priority, bool? IsActive,
        string? TargetSegment, int? RecommendedActionTypeId, int? DefaultTemplateId, int? CooldownDays,
        IReadOnlyList<RuleConditionDto>? Conditions,
        decimal? MinLifetimeValue = null, bool? BlockIfOpenComplaint = null, string? ExecutionMode = null, int? AutoSendTemplateId = null);

    /// <summary>The rule ids in the new order; priorities become 10, 20, 30 and so on.</summary>
    public sealed record RuleReorder(IReadOnlyList<int>? RuleIds);

    public sealed record RuleActiveSave(bool? IsActive);

    public sealed record RetentionRuleAuditDto(int AuditId, int? RuleId, string? RuleName, string Action, string ChangedByName,
        DateTime ChangedAt, string? BeforeJson, string? AfterJson);

    // ---------- Phase D: Autonomous Retention Engine ----------

    public sealed record AutomationRunDto(
        int RunId, DateTime StartedAt, DateTime? FinishedAt, string TriggerKind,
        int RulesEvaluated, int ActionsQueued, int EmailsAutoSent, int HoldoutsAssigned, int SkippedCount,
        string Status, string? Summary);

    public sealed record AutomationStatusDto(
        bool AutoRetentionEnabled, byte AutoRetentionRunHour, bool GmailConnected,
        int SentToday, int DailyCap, IReadOnlyList<AutomationRunDto> RecentRuns);
}
