using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class InquiryStatusChangeConfiguration : IEntityTypeConfiguration<InquiryStatusChange>
    {
        public void Configure(EntityTypeBuilder<InquiryStatusChange> e)
        {
            e.ToTable("InquiryStatusChanges", t =>
            {
                t.HasCheckConstraint(
                    "CK_InquiryStatusChanges_FromStatus",
                    "[FromStatus] IS NULL OR [FromStatus] IN (N'Open', N'Waiting for Stock', N'Converted', N'Closed', N'Waiting', N'Contacted', N'Sold', N'Not interested')");
                t.HasCheckConstraint(
                    "CK_InquiryStatusChanges_ToStatus",
                    "[ToStatus] IN (N'Open', N'Waiting for Stock', N'Converted', N'Closed', N'Waiting', N'Contacted', N'Sold', N'Not interested')");
            });
            e.HasKey(x => x.InquiryStatusChangeId);
            e.Property(x => x.FromStatus).HasMaxLength(17);
            e.Property(x => x.ToStatus).HasMaxLength(17).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.ChangedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.Property(x => x.ChangedBy).HasMaxLength(450).IsRequired();
            e.Property(x => x.SyncedAt).HasColumnType("datetime2");
            e.HasIndex(x => x.ClientRowId).IsUnique().HasFilter("[ClientRowId] IS NOT NULL").HasDatabaseName("UQ_InquiryStatusChanges_ClientRowId");
            e.HasIndex(x => new { x.InquiryId, x.ChangedAt }).HasDatabaseName("IX_InquiryStatusChanges_InquiryId_ChangedAt");

            e.HasOne(x => x.Inquiry).WithMany().HasForeignKey(x => x.InquiryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ChangedByUser).WithMany().HasForeignKey(x => x.ChangedBy).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
