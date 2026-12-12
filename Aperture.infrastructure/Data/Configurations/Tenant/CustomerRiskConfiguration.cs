using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class CustomerRiskConfiguration : IEntityTypeConfiguration<CustomerRisk>
    {
        public void Configure(EntityTypeBuilder<CustomerRisk> e)
        {
            e.HasNoKey();
            e.ToView("vw_CustomerRisk");
            e.Property(x => x.LifetimeValue).HasPrecision(18, 2);
            e.Property(x => x.ExpectedCycleDays).HasPrecision(9, 1);
            e.Property(x => x.RecentAvgRating).HasPrecision(4, 2);
        }
    }
}
