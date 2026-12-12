using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Master
{
    public sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
    {
        public void Configure(EntityTypeBuilder<Company> entity)
        {
            entity.HasKey(x => x.CompanyId);

            entity.Property(x => x.CompanyCode)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.CompanyName)
                .HasMaxLength(200)
                .IsRequired();

            entity.HasIndex(x => x.CompanyCode)
                .IsUnique();

            entity.Property(x => x.PlanCode)
                .HasMaxLength(10)
                .IsRequired()
                .HasDefaultValue(PlanCodes.Basic);

            entity.Property(x => x.CreatedAt)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.Property(x => x.Status)
                .HasMaxLength(10)
                .IsRequired()
                .HasDefaultValue(CompanyStatus.Active);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Companies_Status", "[Status] IN ('Active', 'Suspended')");
                t.HasCheckConstraint("CK_Companies_SubscriptionDates", "[SubscriptionEnd] >= [SubscriptionStart]");
            });

            entity.HasOne<CompanyStatusLookup>()
                .WithMany()
                .HasForeignKey(x => x.Status)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Plan)
                .WithMany()
                .HasForeignKey(x => x.PlanCode)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
