using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class RetentionActionConfiguration : IEntityTypeConfiguration<RetentionAction>
    {
        public void Configure(EntityTypeBuilder<RetentionAction> e)
        {
            e.HasKey(x => x.ActionId);
            e.Property(x => x.InsightSource).HasMaxLength(40).IsRequired();
            e.Property(x => x.RiskReasons).HasMaxLength(500);
            e.Property(x => x.Justification).HasMaxLength(500).IsRequired();
            e.Property(x => x.AssignedToUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.DueDate).HasColumnType("date");
            e.Property(x => x.Status).HasMaxLength(20).IsRequired().HasDefaultValue(RetentionStatus.Pending);
            e.Property(x => x.OutcomeNotes).HasMaxLength(500);
            e.Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.OutcomeByUserId).HasMaxLength(450);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.Property(x => x.BranchId).HasDefaultValue(Branch.MainBranchId);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ActionType).WithMany().HasForeignKey(x => x.ActionTypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AssignedToUser).WithMany().HasForeignKey(x => x.AssignedToUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.OutcomeByUser).WithMany().HasForeignKey(x => x.OutcomeByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<RetentionStatusLookup>().WithMany().HasForeignKey(x => x.Status).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<InsightSourceLookup>().WithMany().HasForeignKey(x => x.InsightSource).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.CustomerId).IsUnique().HasFilter("[Status] = N'Pending'").HasDatabaseName("UX_RetentionActions_OnePending");
            e.HasIndex(x => new { x.Status, x.AssignedToUserId, x.DueDate });
            e.HasIndex(x => x.OutcomeAt);
            e.HasIndex(x => x.TriggeredRuleId).HasDatabaseName("IX_RetentionActions_TriggeredRuleId");
            e.HasOne<Aperture.Domain.Entities.AdminClient.StoreAdministration.RetentionRule>().WithMany().HasForeignKey(x => x.TriggeredRuleId)
                .HasConstraintName("FK_RetentionActions_RetentionRules_TriggeredRuleId").OnDelete(DeleteBehavior.SetNull);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_RetentionActions_Justification", "LEN([Justification]) >= 15");
                t.HasCheckConstraint("CK_RetentionActions_LostNotes", "[Status] <> N'Lost' OR LEN(ISNULL([OutcomeNotes], N'')) > 0");
            });
        }
    }
}
