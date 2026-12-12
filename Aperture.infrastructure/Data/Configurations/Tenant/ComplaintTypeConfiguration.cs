using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class ComplaintTypeConfiguration : IEntityTypeConfiguration<ComplaintType>
    {
        public void Configure(EntityTypeBuilder<ComplaintType> e)
        {
            e.HasKey(x => x.ComplaintTypeId);
            e.Property(x => x.Name).HasMaxLength(60).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
        }
    }
}
