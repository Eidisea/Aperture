using Aperture.Domain.Entities.Manager.ReportsAndAnalytics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class RiskReasonConfiguration : IEntityTypeConfiguration<RiskReason>
    {
        public void Configure(EntityTypeBuilder<RiskReason> e)
        {
            e.ToTable("RiskReasons");
            e.HasKey(x => x.ReasonId).HasName("PK_RiskReasons");
            e.Property(x => x.ReasonId).ValueGeneratedNever();
            e.Property(x => x.Code).HasMaxLength(40).IsRequired();
            e.Property(x => x.Label).HasMaxLength(120).IsRequired();
            e.Property(x => x.Category).HasMaxLength(30).IsRequired();
            e.Property(x => x.SortOrder).HasDefaultValue((short)0);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UQ_RiskReasons_Code");

            e.HasData(
                new RiskReason { ReasonId = RiskReasonCodes.OverdueCycleId, Code = RiskReasonCodes.OverdueCycle, Label = "Overdue on purchase cycle", Category = "Recency", SortOrder = 1, IsActive = true },
                new RiskReason { ReasonId = RiskReasonCodes.LostCycleId, Code = RiskReasonCodes.LostCycle, Label = "Past lost recency threshold", Category = "Recency", SortOrder = 2, IsActive = true },
                new RiskReason { ReasonId = RiskReasonCodes.OpenComplaintPastLimitId, Code = RiskReasonCodes.OpenComplaintPastLimit, Label = "Open complaint past time limit", Category = "Service", SortOrder = 3, IsActive = true },
                new RiskReason { ReasonId = RiskReasonCodes.LowRecentRatingId, Code = RiskReasonCodes.LowRecentRating, Label = "Low recent feedback rating", Category = "Sentiment", SortOrder = 4, IsActive = true },
                new RiskReason { ReasonId = RiskReasonCodes.RuleCustomId, Code = RiskReasonCodes.RuleCustom, Label = "Custom store retention rule", Category = "Custom", SortOrder = 5, IsActive = true }
            );
        }
    }

    public sealed class RetentionActionReasonConfiguration : IEntityTypeConfiguration<RetentionActionReason>
    {
        public void Configure(EntityTypeBuilder<RetentionActionReason> e)
        {
            e.ToTable("RetentionActionReasons");
            e.HasKey(x => new { x.ActionId, x.ReasonId }).HasName("PK_RetentionActionReasons");
            e.Property(x => x.ObservedSummary).HasMaxLength(200);
            e.HasOne(x => x.Action).WithMany().HasForeignKey(x => x.ActionId)
                .HasConstraintName("FK_RetentionActionReasons_RetentionActions_ActionId")
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Reason).WithMany().HasForeignKey(x => x.ReasonId)
                .HasConstraintName("FK_RetentionActionReasons_RiskReasons_ReasonId")
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.ReasonId).HasDatabaseName("IX_RetentionActionReasons_ReasonId");
        }
    }
}
