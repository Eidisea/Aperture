using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class CustomFieldConfiguration : IEntityTypeConfiguration<CustomField>
    {
        public void Configure(EntityTypeBuilder<CustomField> e)
        {
            e.HasKey(x => x.FieldId);
            e.Property(x => x.Label).HasMaxLength(60).IsRequired();
            e.HasIndex(x => x.Label).IsUnique();
            e.Property(x => x.FieldType).HasMaxLength(8).IsRequired().HasDefaultValue(CustomFieldTypes.Text);
            e.HasOne<CustomFieldTypeLookup>().WithMany().HasForeignKey(x => x.FieldType).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Choices).HasMaxLength(400);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_CustomFields_Type", "[FieldType] IN ('Text', 'Number', 'Date', 'Choice')");
                t.HasCheckConstraint("CK_CustomFields_Choices",
                    "([FieldType] = 'Choice' AND [Choices] IS NOT NULL) OR ([FieldType] <> 'Choice' AND [Choices] IS NULL)");
            });
        }
    }
}
