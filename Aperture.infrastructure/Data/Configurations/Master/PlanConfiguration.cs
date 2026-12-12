using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Master
{
    public sealed class PlanConfiguration : IEntityTypeConfiguration<Plan>
    {
        public void Configure(EntityTypeBuilder<Plan> entity)
        {
            entity.HasKey(x => x.PlanCode);

            entity.Property(x => x.PlanCode)
                .HasMaxLength(10);

            entity.Property(x => x.PlanName)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.MonthlyFee)
                .HasPrecision(10, 2);

            entity.HasData(
                new Plan { PlanCode = PlanCodes.Basic, PlanName = "Basic", MonthlyFee = 1499m },
                new Plan { PlanCode = PlanCodes.Standard, PlanName = "Standard", MonthlyFee = 2999m },
                new Plan { PlanCode = PlanCodes.Premium, PlanName = "Premium", MonthlyFee = 5999m });
        }
    }
}
