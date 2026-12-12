using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class PurchaseConfiguration : IEntityTypeConfiguration<Purchase>
    {
        public void Configure(EntityTypeBuilder<Purchase> e)
        {
            e.HasKey(x => x.PurchaseId);
            e.Property(x => x.ItemName).HasMaxLength(200).IsRequired();
            e.Property(x => x.SerialNo).HasMaxLength(40);
            e.Property(x => x.Amount).HasPrecision(12, 2);
            e.Property(x => x.VoidReason).HasMaxLength(200);
            e.Property(x => x.VoidNote).HasMaxLength(200);
            e.Property(x => x.VoidedBy).HasMaxLength(450);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.HasOne(x => x.Receipt).WithMany(r => r.Lines).HasForeignKey(x => x.ReceiptId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.VoidedByUser).WithMany().HasForeignKey(x => x.VoidedBy).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.ReceiptId, x.IsVoided }).IncludeProperties(x => new { x.Amount }).HasDatabaseName("IX_Purchases_ReceiptId_IsVoided");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Purchases_Quantity", "[Quantity] > 0");
                t.HasCheckConstraint("CK_Purchases_Amount", "[Amount] > 0");
            });
        }
    }
}
