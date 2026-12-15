using Aperture.Domain.Entities.Shared.CustomerManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
    {
        public void Configure(EntityTypeBuilder<Supplier> e)
        {
            e.ToTable("Suppliers");
            e.HasKey(x => x.SupplierId).HasName("PK_Suppliers");
            e.Property(x => x.SupplierCode).HasMaxLength(20).IsRequired();
            e.Property(x => x.SupplierName).HasMaxLength(150).IsRequired();
            e.Property(x => x.ContactPerson).HasMaxLength(100);
            e.Property(x => x.ContactNumber).HasMaxLength(20);
            e.Property(x => x.EmailAddress).HasMaxLength(256);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.HasIndex(x => x.SupplierCode).IsUnique().HasDatabaseName("UQ_Suppliers_SupplierCode");
            e.HasIndex(x => x.SupplierName).HasDatabaseName("IX_Suppliers_SupplierName");
        }
    }

    public sealed class ProductSupplierConfiguration : IEntityTypeConfiguration<ProductSupplier>
    {
        public void Configure(EntityTypeBuilder<ProductSupplier> e)
        {
            e.ToTable("ProductSuppliers", t =>
            {
                t.HasCheckConstraint("CK_ProductSuppliers_LastCost", "[LastCost] IS NULL OR [LastCost] >= 0");
            });
            e.HasKey(x => new { x.ProductId, x.SupplierId }).HasName("PK_ProductSuppliers");
            e.Property(x => x.IsPreferred).HasDefaultValue(false);
            e.Property(x => x.SupplierProductCode).HasMaxLength(40);
            e.Property(x => x.LastCost).HasPrecision(12, 2);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId)
                .HasConstraintName("FK_ProductSuppliers_Products_ProductId")
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Supplier).WithMany(s => s.ProductSuppliers).HasForeignKey(x => x.SupplierId)
                .HasConstraintName("FK_ProductSuppliers_Suppliers_SupplierId")
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.SupplierId).HasDatabaseName("IX_ProductSuppliers_SupplierId");
        }
    }
}
