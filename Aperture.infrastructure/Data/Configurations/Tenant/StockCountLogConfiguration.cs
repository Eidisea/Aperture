using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class StockCountLogConfiguration : IEntityTypeConfiguration<StockCountLog>
    {
        public void Configure(EntityTypeBuilder<StockCountLog> e)
        {
            e.HasKey(x => x.StockCountLogId);
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.CountedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.Property(x => x.CountedBy).HasMaxLength(450).IsRequired();
            e.Property(x => x.CountedByName).HasMaxLength(100).IsRequired();
            e.HasOne(x => x.CountedByUser).WithMany().HasForeignKey(x => x.CountedBy).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.ProductId, x.BranchId, x.CountedAt });
            e.ToTable(t => t.HasCheckConstraint("CK_StockCountLogs_Counted", "[CountedQty] >= 0"));
        }
    }
}
