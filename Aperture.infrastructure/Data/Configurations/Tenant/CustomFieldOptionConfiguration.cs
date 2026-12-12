using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class CustomFieldOptionConfiguration : IEntityTypeConfiguration<CustomFieldOption>
    {
        public void Configure(EntityTypeBuilder<CustomFieldOption> e)
        {
            e.ToTable("CustomFieldOptions");
            e.HasKey(x => x.CustomFieldOptionId);
            e.Property(x => x.OptionValue).HasMaxLength(80).IsRequired();
            e.HasOne(x => x.Field)
                .WithMany(f => f.Options)
                .HasForeignKey(x => x.FieldId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.FieldId, x.OptionValue })
                .IsUnique()
                .HasDatabaseName("UQ_CustomFieldOptions_FieldId_OptionValue");
        }
    }
}
