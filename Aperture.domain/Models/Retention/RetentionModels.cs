namespace Aperture.Domain.Models.Retention
{
    public sealed record ActionTypeSave(string Name, short SortOrder, bool IsActive);
    public sealed record RetentionActionTypeDto(int ActionTypeId, string Name, string? Code, short SortOrder, bool IsActive);

    public sealed record ActionSave(int CustomerId, int ActionTypeId, string? InsightSource, string? Justification,
        string? AssignedToUserId, DateTime? DueDate);

    public sealed record OutcomeSave(string? Outcome, string? Notes);

    public sealed record Assignee(string UserId, string FullName, string Role);

    public sealed record RetentionActionView(int ActionId, int CustomerId, string CustomerName, int ActionTypeId, string ActionType,
        string InsightSource, string? RiskReasons, string Justification, string AssignedToUserId, string AssignedToName,
        DateTime DueDate, string Status, bool Overdue, string? OutcomeNotes, DateTime? OutcomeAt, string? OutcomeByName,
        string CreatedByName, DateTime CreatedAt);

    public sealed record RiskRow(int CustomerId, string CustomerName, string? ContactNumber, string Segment, decimal LifetimeValue,
        DateTime FirstSaleAt, DateTime LastSaleAt, int Receipts, int DaysSinceLast, decimal ExpectedCycleDays, string CycleSource,
        bool Overdue, bool OpenComplaintPastLimit, decimal? RecentAvgRating, string? Reasons,
        int? PendingActionId = null, string? PendingAction = null,
        // final round P6 (additive): the retention rule that decided the segment, and what it recommends
        int? MatchedRuleId = null, string? MatchedRule = null, int? RecommendedActionTypeId = null, int? RecommendedTemplateId = null);

    public sealed record RiskSegmentCounts(int AtRisk, int Lost, int New, int Active);
    public sealed record RiskListResponse(IReadOnlyList<RiskRow> Items, int Total, RiskSegmentCounts Counts);
}
