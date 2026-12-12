using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class ReceiptConfiguration : IEntityTypeConfiguration<Receipt>
    {
        public void Configure(EntityTypeBuilder<Receipt> e)
        {
            e.ToTable("Receipts");
            e.HasKey(x => x.ReceiptId);
            e.Property(x => x.BranchId).HasDefaultValue(Branch.MainBranchId);
            e.Property(x => x.ReceiptNo).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.ReceiptNo).IsUnique().HasDatabaseName("UQ_Receipts_ReceiptNo");
            e.Property(x => x.PurchaseDate).HasColumnType("date");
            e.Property(x => x.PaymentMethod).HasMaxLength(15).IsRequired().HasDefaultValue(PaymentMethods.Cash);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.Property(x => x.CreatedBy).HasMaxLength(450).IsRequired();
            e.Property(x => x.SyncedAt).HasColumnType("datetime2");
            e.HasIndex(x => x.ClientRowId).IsUnique().HasFilter("[ClientRowId] IS NOT NULL").HasDatabaseName("UQ_Receipts_ClientRowId");
            e.HasIndex(x => new { x.CustomerId, x.PurchaseDate }).HasDatabaseName("IX_Receipts_CustomerId_PurchaseDate");
            e.HasIndex(x => new { x.BranchId, x.PurchaseDate }).HasDatabaseName("IX_Receipts_BranchId_PurchaseDate");

            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PaymentMethodLookup>().WithMany().HasForeignKey(x => x.PaymentMethod).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
