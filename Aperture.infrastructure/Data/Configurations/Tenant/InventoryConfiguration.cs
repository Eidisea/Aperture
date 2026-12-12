using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class InventoryConfiguration : IEntityTypeConfiguration<Inventory>
    {
        public void Configure(EntityTypeBuilder<Inventory> entity)
        {
            entity.Property(x => x.QuantityOnHand).HasPrecision(18, 2);
            entity.Property(x => x.ReorderLevel).HasPrecision(18, 2);
            entity.Property(x => x.LastUpdatedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            entity.Property(x => x.BranchId).HasDefaultValue(Branch.MainBranchId);
            entity.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.ProductId, x.BranchId }).IsUnique();
            entity.ToTable(t => t.HasCheckConstraint("CK_Inventories_Qty", "[QuantityOnHand] >= 0"));
        }
    }
}
