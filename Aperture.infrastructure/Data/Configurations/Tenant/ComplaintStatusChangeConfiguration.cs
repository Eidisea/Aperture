using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class ComplaintStatusChangeConfiguration : IEntityTypeConfiguration<ComplaintStatusChange>
    {
        public void Configure(EntityTypeBuilder<ComplaintStatusChange> e)
        {
            e.ToTable("ComplaintStatusChanges");
            e.HasKey(x => x.ComplaintStatusChangeId);
            e.Property(x => x.FromStatus).HasMaxLength(12);
            e.Property(x => x.ToStatus).HasMaxLength(12).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.ChangedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.Property(x => x.ChangedBy).HasMaxLength(450).IsRequired();
            e.Property(x => x.SyncedAt).HasColumnType("datetime2");
            e.HasIndex(x => x.ClientRowId).IsUnique().HasFilter("[ClientRowId] IS NOT NULL").HasDatabaseName("UQ_ComplaintStatusChanges_ClientRowId");
            e.HasIndex(x => new { x.ComplaintId, x.ChangedAt }).HasDatabaseName("IX_ComplaintStatusChanges_ComplaintId_ChangedAt");

            e.HasOne(x => x.Complaint).WithMany().HasForeignKey(x => x.ComplaintId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ChangedByUser).WithMany().HasForeignKey(x => x.ChangedBy).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ComplaintStatusLookup>().WithMany().HasForeignKey(x => x.FromStatus).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ComplaintStatusLookup>().WithMany().HasForeignKey(x => x.ToStatus).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
