using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class ComplaintConfiguration : IEntityTypeConfiguration<Complaint>
    {
        public void Configure(EntityTypeBuilder<Complaint> e)
        {
            e.HasKey(x => x.ComplaintId);
            e.Property(x => x.BranchId).HasDefaultValue(Branch.MainBranchId);
            e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Priority).HasMaxLength(6).IsRequired();
            e.Property(x => x.Details).HasMaxLength(500).IsRequired();
            e.Property(x => x.Status).HasMaxLength(12).IsRequired().HasDefaultValue(ComplaintStatus.Open);
            e.Property(x => x.ResolutionNotes).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(450).IsRequired();
            e.Property(x => x.CreatedByName).HasMaxLength(100).IsRequired();
            e.Property(x => x.ResolvedBy).HasMaxLength(450);
            e.Property(x => x.ResolvedByName).HasMaxLength(100);
            e.Property(x => x.ReceiptNo).HasMaxLength(30);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ComplaintType).WithMany().HasForeignKey(x => x.ComplaintTypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Receipt).WithMany().HasForeignKey(x => x.ReceiptId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ResolvedByUser).WithMany().HasForeignKey(x => x.ResolvedBy).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ComplaintPriorityLookup>().WithMany().HasForeignKey(x => x.Priority).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ComplaintStatusLookup>().WithMany().HasForeignKey(x => x.Status).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.CreatedAt);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Complaints_Priority", "[Priority] IN ('Low', 'Medium', 'High')");
                t.HasCheckConstraint("CK_Complaints_Status", "[Status] IN ('Open', 'In Progress', 'Resolved')");
            });
        }
    }
}
