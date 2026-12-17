using System;
using System.Collections.Generic;

namespace Aperture_CRM.Models.AdminClient.StoreAdministration
{
    public sealed class RuleConditionView
    {
        public byte LogicalGroup { get; set; } = 1;
        public string Metric { get; set; } = "DaysSinceLastPurchase";
        public string Operator { get; set; } = "GTE";
        public decimal? ThresholdValue { get; set; }
        public string CompareToSetting { get; set; }
    }

    public sealed class RetentionRuleView
    {
        public int RuleId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string BusinessReason { get; set; }
        public short Priority { get; set; }
        public bool IsActive { get; set; }
        public string TargetSegment { get; set; }
        public string ReasonKind { get; set; }
        public int? RecommendedActionTypeId { get; set; }
        public string RecommendedActionType { get; set; }
        public int? DefaultTemplateId { get; set; }
        public string DefaultTemplate { get; set; }
        public int? CooldownDays { get; set; }
        public bool IsSystemDefault { get; set; }
        public List<RuleConditionView> Conditions { get; set; } = new List<RuleConditionView>();
        public int MatchedCustomers { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string UpdatedByName { get; set; }
        public decimal? MinLifetimeValue { get; set; }
        public bool BlockIfOpenComplaint { get; set; } = true;
        public string ExecutionMode { get; set; } = "Manual";
        public int? AutoSendTemplateId { get; set; }
        public string AutoSendTemplate { get; set; }
    }

    public sealed class RetentionRuleSaveDto
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string BusinessReason { get; set; }
        public short? Priority { get; set; }
        public bool? IsActive { get; set; }
        public string TargetSegment { get; set; }
        public int? RecommendedActionTypeId { get; set; }
        public int? DefaultTemplateId { get; set; }
        public int? CooldownDays { get; set; }
        public List<RuleConditionView> Conditions { get; set; } = new List<RuleConditionView>();
        public decimal? MinLifetimeValue { get; set; }
        public bool? BlockIfOpenComplaint { get; set; }
        public string ExecutionMode { get; set; }
        public int? AutoSendTemplateId { get; set; }
    }

    public sealed class RetentionRuleAuditView
    {
        public int AuditId { get; set; }
        public int? RuleId { get; set; }
        public string RuleName { get; set; }
        public string Action { get; set; }
        public string ChangedByName { get; set; }
        public DateTime ChangedAt { get; set; }
        public string BeforeJson { get; set; }
        public string AfterJson { get; set; }
    }

    public sealed class AutomationRunView
    {
        public int RunId { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public string TriggerKind { get; set; }
        public int RulesEvaluated { get; set; }
        public int ActionsQueued { get; set; }
        public int EmailsAutoSent { get; set; }
        public int HoldoutsAssigned { get; set; }
        public int SkippedCount { get; set; }
        public string Status { get; set; }
        public string Summary { get; set; }
    }

    public sealed class AutomationStatusView
    {
        public bool AutoRetentionEnabled { get; set; }
        public byte AutoRetentionRunHour { get; set; } = 8;
        public bool GmailConnected { get; set; }
        public int SentToday { get; set; }
        public int DailyCap { get; set; }
        public List<AutomationRunView> RecentRuns { get; set; } = new List<AutomationRunView>();
    }
}
