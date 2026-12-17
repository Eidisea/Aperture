using Aperture.Domain.Entities;
using Aperture.Domain.Entities.AdminClient.StoreAdministration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    /// <summary>Final round P6 (note 2): retention rules as data.</summary>
    public sealed class RetentionRuleConfiguration : IEntityTypeConfiguration<RetentionRule>
    {
        public void Configure(EntityTypeBuilder<RetentionRule> e)
        {
            e.ToTable("RetentionRules", t =>
            {
                t.HasCheckConstraint("CK_RetentionRules_TargetSegment", "[TargetSegment] IN (N'At risk', N'Lost')");
                t.HasCheckConstraint("CK_RetentionRules_ReasonKind", "[ReasonKind] IS NULL OR [ReasonKind] IN (N'Recency', N'Complaint', N'Rating')");
                t.HasCheckConstraint("CK_RetentionRules_CooldownDays", "[CooldownDays] IS NULL OR [CooldownDays] BETWEEN 0 AND 365");
                t.HasCheckConstraint("CK_RetentionRules_Priority", "[Priority] BETWEEN 1 AND 9999");
                t.HasCheckConstraint("CK_RetentionRules_MinLifetimeValue", "[MinLifetimeValue] IS NULL OR [MinLifetimeValue] >= 0");
                t.HasCheckConstraint("CK_RetentionRules_ExecutionMode", "[ExecutionMode] IN (N'Manual', N'AutoQueue', N'Autonomous')");
            });
            e.HasKey(x => x.RuleId).HasName("PK_RetentionRules");
            e.Property(x => x.Name).HasMaxLength(80).IsRequired();
            e.Property(x => x.Description).HasMaxLength(300);
            e.Property(x => x.BusinessReason).HasMaxLength(500).IsRequired();
            e.Property(x => x.TargetSegment).HasMaxLength(20).IsRequired();
            e.Property(x => x.ReasonKind).HasMaxLength(20);
            e.Property(x => x.MinLifetimeValue).HasPrecision(12, 2);
            e.Property(x => x.BlockIfOpenComplaint).HasDefaultValue(true, "DF_RetentionRules_BlockIfOpenComplaint");
            e.Property(x => x.ExecutionMode).HasMaxLength(20).IsRequired().HasDefaultValue(RuleExecutionModes.Manual, "DF_RetentionRules_ExecutionMode");
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.IsSystemDefault).HasDefaultValue(false);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())", "DF_RetentionRules_CreatedAt");
            e.Property(x => x.UpdatedByUserId).HasMaxLength(450);
            e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UQ_RetentionRules_Name");
            e.HasIndex(x => new { x.IsActive, x.Priority }).HasDatabaseName("IX_RetentionRules_IsActive_Priority");
            e.HasIndex(x => x.RecommendedActionTypeId).HasDatabaseName("IX_RetentionRules_RecommendedActionTypeId");
            e.HasIndex(x => x.DefaultTemplateId).HasDatabaseName("IX_RetentionRules_DefaultTemplateId");
            e.HasIndex(x => x.AutoSendTemplateId).HasDatabaseName("IX_RetentionRules_AutoSendTemplateId");
            e.HasIndex(x => x.UpdatedByUserId).HasDatabaseName("IX_RetentionRules_UpdatedByUserId");
            e.HasOne(x => x.RecommendedActionType).WithMany().HasForeignKey(x => x.RecommendedActionTypeId)
                .HasConstraintName("FK_RetentionRules_RetentionActionTypes_RecommendedActionTypeId").OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DefaultTemplate).WithMany().HasForeignKey(x => x.DefaultTemplateId)
                .HasConstraintName("FK_RetentionRules_EmailTemplates_DefaultTemplateId").OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AutoSendTemplate).WithMany().HasForeignKey(x => x.AutoSendTemplateId)
                .HasConstraintName("FK_RetentionRules_EmailTemplates_AutoSendTemplateId").OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.UpdatedByUser).WithMany().HasForeignKey(x => x.UpdatedByUserId)
                .HasConstraintName("FK_RetentionRules_Users_UpdatedByUserId").OnDelete(DeleteBehavior.Restrict);
        }
    }

    public sealed class RetentionRuleConditionConfiguration : IEntityTypeConfiguration<RetentionRuleCondition>
    {
        public void Configure(EntityTypeBuilder<RetentionRuleCondition> e)
        {
            e.ToTable("RetentionRuleConditions", t =>
            {
                t.HasCheckConstraint("CK_RetentionRuleConditions_Metric",
                    "[Metric] IN (N'CycleRatio', N'DaysSinceLastPurchase', N'EngagedInWindow', N'OpenComplaintDays', N'RecentAvgRating', N'LifetimeValue', N'ReceiptsCount')");
                t.HasCheckConstraint("CK_RetentionRuleConditions_Operator", "[Operator] IN (N'GT', N'GTE', N'LT', N'LTE', N'EQ', N'NEQ')");
                t.HasCheckConstraint("CK_RetentionRuleConditions_Setting",
                    "[CompareToSetting] IS NULL OR [CompareToSetting] IN (N'RecencyMultiplier', N'LostMultiplier', N'ComplaintTimeLimitDays', N'LowRatingThreshold', N'EngagementWindowDays', N'NewCustomerDays')");
                t.HasCheckConstraint("CK_RetentionRuleConditions_Threshold", "[ThresholdValue] IS NOT NULL OR [CompareToSetting] IS NOT NULL");
                t.HasCheckConstraint("CK_RetentionRuleConditions_LogicalGroup", "[LogicalGroup] BETWEEN 1 AND 9");
            });
            e.HasKey(x => x.ConditionId).HasName("PK_RetentionRuleConditions");
            e.Property(x => x.Metric).HasMaxLength(40).IsRequired();
            e.Property(x => x.Operator).HasMaxLength(12).IsRequired();
            e.Property(x => x.ThresholdValue).HasPrecision(18, 4);
            e.Property(x => x.CompareToSetting).HasMaxLength(40);
            e.Property(x => x.LogicalGroup).HasDefaultValue((byte)1);
            e.HasIndex(x => x.RuleId).HasDatabaseName("IX_RetentionRuleConditions_RuleId");
            e.HasOne(x => x.Rule).WithMany(r => r.Conditions).HasForeignKey(x => x.RuleId)
                .HasConstraintName("FK_RetentionRuleConditions_RetentionRules_RuleId").OnDelete(DeleteBehavior.Cascade);
        }
    }

    public sealed class RetentionRuleAuditConfiguration : IEntityTypeConfiguration<RetentionRuleAudit>
    {
        public void Configure(EntityTypeBuilder<RetentionRuleAudit> e)
        {
            e.ToTable("RetentionRuleAudits", t =>
                t.HasCheckConstraint("CK_RetentionRuleAudits_Action", "[Action] IN (N'Created', N'Updated', N'Reordered', N'Toggled')"));
            e.HasKey(x => x.AuditId).HasName("PK_RetentionRuleAudits");
            e.Property(x => x.Action).HasMaxLength(20).IsRequired();
            e.Property(x => x.ChangedByUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.ChangedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())", "DF_RetentionRuleAudits_ChangedAt");
            e.HasIndex(x => new { x.RuleId, x.ChangedAt }).HasDatabaseName("IX_RetentionRuleAudits_RuleId_ChangedAt");
            e.HasIndex(x => x.ChangedByUserId).HasDatabaseName("IX_RetentionRuleAudits_ChangedByUserId");
            e.HasOne(x => x.Rule).WithMany().HasForeignKey(x => x.RuleId)
                .HasConstraintName("FK_RetentionRuleAudits_RetentionRules_RuleId").OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.ChangedByUser).WithMany().HasForeignKey(x => x.ChangedByUserId)
                .HasConstraintName("FK_RetentionRuleAudits_Users_ChangedByUserId").OnDelete(DeleteBehavior.Restrict);
        }
    }

    public sealed class RetentionAutomationRunConfiguration : IEntityTypeConfiguration<RetentionAutomationRun>
    {
        public void Configure(EntityTypeBuilder<RetentionAutomationRun> e)
        {
            e.ToTable("RetentionAutomationRuns", t =>
            {
                t.HasCheckConstraint("CK_RetentionAutomationRuns_TriggerKind", "[TriggerKind] IN (N'Scheduled', N'ManualRun')");
                t.HasCheckConstraint("CK_RetentionAutomationRuns_Status", "[Status] IN (N'Running', N'Completed', N'Halted', N'Failed')");
            });
            e.HasKey(x => x.RunId).HasName("PK_RetentionAutomationRuns");
            e.Property(x => x.StartedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())", "DF_RetentionAutomationRuns_StartedAt");
            e.Property(x => x.TriggerKind).HasMaxLength(20).IsRequired();
            e.Property(x => x.RulesEvaluated).HasDefaultValue(0, "DF_RetentionAutomationRuns_RulesEvaluated");
            e.Property(x => x.ActionsQueued).HasDefaultValue(0, "DF_RetentionAutomationRuns_ActionsQueued");
            e.Property(x => x.EmailsAutoSent).HasDefaultValue(0, "DF_RetentionAutomationRuns_EmailsAutoSent");
            e.Property(x => x.HoldoutsAssigned).HasDefaultValue(0, "DF_RetentionAutomationRuns_HoldoutsAssigned");
            e.Property(x => x.SkippedCount).HasDefaultValue(0, "DF_RetentionAutomationRuns_SkippedCount");
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.Summary).HasMaxLength(500);
            e.HasIndex(x => x.StartedAt).HasDatabaseName("IX_RetentionAutomationRuns_StartedAt");
        }
    }
}
