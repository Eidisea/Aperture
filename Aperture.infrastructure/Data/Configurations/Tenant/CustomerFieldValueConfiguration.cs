using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class CustomerFieldValueConfiguration : IEntityTypeConfiguration<CustomerFieldValue>
    {
        public void Configure(EntityTypeBuilder<CustomerFieldValue> e)
        {
            e.HasKey(x => new { x.CustomerId, x.FieldId });
            e.Property(x => x.Value).HasMaxLength(200).IsRequired();
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Field).WithMany().HasForeignKey(x => x.FieldId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
