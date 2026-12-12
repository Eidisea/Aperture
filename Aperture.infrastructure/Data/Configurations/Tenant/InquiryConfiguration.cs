using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class InquiryConfiguration : IEntityTypeConfiguration<Inquiry>
    {
        public void Configure(EntityTypeBuilder<Inquiry> e)
        {
            e.HasKey(x => x.InquiryId);
            e.Property(x => x.BranchId).HasDefaultValue(Branch.MainBranchId);
            e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Subject).HasMaxLength(150).IsRequired();
            e.Property(x => x.Channel).HasMaxLength(10).IsRequired();
            e.Property(x => x.Status).HasMaxLength(17).IsRequired().HasDefaultValue(InquiryStatus.Open);
            e.Property(x => x.CreatedBy).HasMaxLength(450).IsRequired();
            e.Property(x => x.CreatedByName).HasMaxLength(100).IsRequired();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ConvertedReceipt).WithMany().HasForeignKey(x => x.ConvertedReceiptId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<InquiryChannelLookup>().WithMany().HasForeignKey(x => x.Channel).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<InquiryStatusLookup>().WithMany().HasForeignKey(x => x.Status).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<WaitlistStatusLookup>().WithMany().HasForeignKey(x => x.WaitlistStatus).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.ProductId, x.Status });
            e.Property(x => x.WaitlistStatus).HasMaxLength(14);
            e.Property(x => x.ConvertedReceiptNo).HasMaxLength(20);
            e.HasIndex(x => new { x.ProductId, x.WaitlistStatus });
            e.HasIndex(x => x.CreatedAt);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Inquiries_WaitlistStatus",
                    "[WaitlistStatus] IS NULL OR [WaitlistStatus] IN ('Waiting', 'Contacted', 'Sold', 'Not interested')");
                t.HasCheckConstraint("CK_Inquiries_Channel", "[Channel] IN ('Walk-in', 'Phone', 'Chat', 'Email')");
                t.HasCheckConstraint("CK_Inquiries_Status", "[Status] IN ('Open', 'Waiting for Stock', 'Converted', 'Closed')");
                t.HasCheckConstraint("CK_Inquiries_Waiting", "[Status] <> 'Waiting for Stock' OR [ProductId] IS NOT NULL");
            });
        }
    }
}
