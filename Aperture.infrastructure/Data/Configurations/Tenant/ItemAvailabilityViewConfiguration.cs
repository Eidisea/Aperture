using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class ItemAvailabilityViewConfiguration : IEntityTypeConfiguration<ItemAvailabilityView>
    {
        public void Configure(EntityTypeBuilder<ItemAvailabilityView> e)
        {
            e.HasNoKey();
            e.ToView("vw_ItemAvailability");
            e.Property(x => x.QuantityOnHand).HasPrecision(18, 2);
        }
    }
}
