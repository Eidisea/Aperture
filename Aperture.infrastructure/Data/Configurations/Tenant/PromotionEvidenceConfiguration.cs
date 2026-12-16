using Aperture.Domain.Entities;
using Aperture.Domain.Entities.AdminClient.StoreAdministration;
using Aperture.Domain.Entities.Manager.ReportsAndAnalytics;
using Aperture.Domain.Entities.Shared.ReportsAndAnalytics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    /// <summary>Final round P7 (notes 6 and 7): the frozen evidence behind retention actions and promotional emails.</summary>
    public sealed class RetentionActionEvidenceConfiguration : IEntityTypeConfiguration<RetentionActionEvidence>
    {
        public void Configure(EntityTypeBuilder<RetentionActionEvidence> e)
        {
            e.ToTable("RetentionActionEvidence", t =>
            {
                t.HasCheckConstraint("CK_RetentionActionEvidence_EvidenceType", "[EvidenceType] IN (N'RuleCondition', N'Context')");
                t.HasTrigger("TR_RetentionActionEvidence_Frozen");   // evidence is never edited (see the P7 migration)
            });
            e.HasKey(x => x.EvidenceId).HasName("PK_RetentionActionEvidence");
            e.Property(x => x.EvidenceType).HasMaxLength(20).IsRequired();
            e.Property(x => x.Metric).HasMaxLength(40).IsRequired();
            e.Property(x => x.Operator).HasMaxLength(12);
            e.Property(x => x.ObservedValue).HasPrecision(18, 4);
            e.Property(x => x.Threshold).HasPrecision(18, 4);
            e.Property(x => x.ThresholdSetting).HasMaxLength(40);
            e.Property(x => x.SourceTable).HasMaxLength(40);
            e.Property(x => x.Summary).HasMaxLength(300).IsRequired();
            e.Property(x => x.RecordedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())", "DF_RetentionActionEvidence_RecordedAt");
            e.HasIndex(x => x.ActionId).HasDatabaseName("IX_RetentionActionEvidence_ActionId");
            e.HasIndex(x => x.RuleId).HasDatabaseName("IX_RetentionActionEvidence_RuleId");
            e.HasOne(x => x.Action).WithMany().HasForeignKey(x => x.ActionId)
                .HasConstraintName("FK_RetentionActionEvidence_RetentionActions_ActionId").OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RetentionRule>().WithMany().HasForeignKey(x => x.RuleId)
                .HasConstraintName("FK_RetentionActionEvidence_RetentionRules_RuleId").OnDelete(DeleteBehavior.SetNull);
        }
    }

    public sealed class EmailSendEvidenceConfiguration : IEntityTypeConfiguration<EmailSendEvidence>
    {
        public void Configure(EntityTypeBuilder<EmailSendEvidence> e)
        {
            e.ToTable("EmailSendEvidence", t =>
            {
                t.HasCheckConstraint("CK_EmailSendEvidence_TemplateReason", "[TemplateReason] IN (N'RuleDefault', N'CategoryMatch', N'StaffChoice')");
                t.HasCheckConstraint("CK_EmailSendEvidence_DailyCap", "[SentTodayBefore] >= 0 AND [DailyCap] >= 0");
                t.HasTrigger("TR_EmailSendEvidence_Frozen");
            });
            e.HasKey(x => x.SendId).HasName("PK_EmailSendEvidence");
            e.Property(x => x.SendId).ValueGeneratedNever();
            e.Property(x => x.CheckedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())", "DF_EmailSendEvidence_CheckedAt");
            e.Property(x => x.ConsentSource).HasMaxLength(20);
            e.Property(x => x.Segment).HasMaxLength(20).IsRequired();
            e.Property(x => x.TemplateReason).HasMaxLength(20).IsRequired();
            e.Property(x => x.LastCategory).HasMaxLength(80);
            e.Property(x => x.CategoryMatch).HasMaxLength(80);
            e.Property(x => x.ValueBand).HasMaxLength(30);
            e.Property(x => x.LifetimeValue).HasPrecision(18, 2);
            e.HasIndex(x => x.TemplateId).HasDatabaseName("IX_EmailSendEvidence_TemplateId");
            e.HasIndex(x => x.RuleId).HasDatabaseName("IX_EmailSendEvidence_RuleId");
            e.HasOne(x => x.Send).WithOne().HasForeignKey<EmailSendEvidence>(x => x.SendId)
                .HasConstraintName("FK_EmailSendEvidence_EmailSends_SendId").OnDelete(DeleteBehavior.Cascade);
            e.HasOne<EmailTemplate>().WithMany().HasForeignKey(x => x.TemplateId)
                .HasConstraintName("FK_EmailSendEvidence_EmailTemplates_TemplateId").OnDelete(DeleteBehavior.Restrict);
            e.HasOne<RetentionRule>().WithMany().HasForeignKey(x => x.RuleId)
                .HasConstraintName("FK_EmailSendEvidence_RetentionRules_RuleId").OnDelete(DeleteBehavior.SetNull);
        }
    }

    public sealed class PromotionHoldoutConfiguration : IEntityTypeConfiguration<PromotionHoldout>
    {
        public void Configure(EntityTypeBuilder<PromotionHoldout> e)
        {
            e.ToTable("PromotionHoldouts", t =>
            {
                t.HasCheckConstraint("CK_PromotionHoldouts_Window", "[ConversionWindowDays] BETWEEN 1 AND 180");
            });
            e.HasKey(x => x.HoldoutId).HasName("PK_PromotionHoldouts");
            e.Property(x => x.HeldOutAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())", "DF_PromotionHoldouts_HeldOutAt");
            e.Property(x => x.HeldOutByUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Segment).HasMaxLength(20).IsRequired();
            e.Property(x => x.LifetimeValue).HasPrecision(18, 2);
            e.Property(x => x.ConversionWindowDays).HasDefaultValue((short)30, "DF_PromotionHoldouts_ConversionWindowDays");
            e.HasIndex(x => x.CustomerId).HasDatabaseName("IX_PromotionHoldouts_CustomerId");
            e.HasIndex(x => x.TemplateId).HasDatabaseName("IX_PromotionHoldouts_TemplateId");
            e.HasIndex(x => x.RuleId).HasDatabaseName("IX_PromotionHoldouts_RuleId");
            e.HasIndex(x => x.HeldOutByUserId).HasDatabaseName("IX_PromotionHoldouts_HeldOutByUserId");
            e.HasIndex(x => x.ConvertedReceiptId).HasDatabaseName("IX_PromotionHoldouts_ConvertedReceiptId");
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId)
                .HasConstraintName("FK_PromotionHoldouts_Customers_CustomerId").OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Template).WithMany().HasForeignKey(x => x.TemplateId)
                .HasConstraintName("FK_PromotionHoldouts_EmailTemplates_TemplateId").OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Rule).WithMany().HasForeignKey(x => x.RuleId)
                .HasConstraintName("FK_PromotionHoldouts_RetentionRules_RuleId").OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.HeldOutByUser).WithMany().HasForeignKey(x => x.HeldOutByUserId)
                .HasConstraintName("FK_PromotionHoldouts_Users_HeldOutByUserId").OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ConvertedReceipt).WithMany().HasForeignKey(x => x.ConvertedReceiptId)
                .HasConstraintName("FK_PromotionHoldouts_Receipts_ConvertedReceiptId").OnDelete(DeleteBehavior.SetNull);
        }
    }
}
