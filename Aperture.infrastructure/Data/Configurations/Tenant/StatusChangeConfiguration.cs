using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class StatusChangeConfiguration : IEntityTypeConfiguration<StatusChange>
    {
        public void Configure(EntityTypeBuilder<StatusChange> e)
        {
            e.HasKey(x => x.StatusChangeId);
            e.Property(x => x.RecordKind).HasMaxLength(12).IsRequired();
            e.Property(x => x.FromStatus).HasMaxLength(20);
            e.Property(x => x.ToStatus).HasMaxLength(20).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.ChangedBy).HasMaxLength(450).IsRequired();
            e.Property(x => x.ChangedByName).HasMaxLength(100).IsRequired();
            e.HasIndex(x => new { x.RecordKind, x.RecordId, x.ChangedAt });
            e.ToTable(t => t.HasCheckConstraint("CK_StatusChanges_RecordKind", "[RecordKind] IN ('Inquiry', 'Complaint')"));
        }
    }
}
