using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class RestockRequestConfiguration : IEntityTypeConfiguration<RestockRequest>
    {
        public void Configure(EntityTypeBuilder<RestockRequest> e)
        {
            e.HasKey(x => x.RestockRequestId);
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.HasOne<RestockStatusLookup>().WithMany().HasForeignKey(x => x.Status).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.Status).HasDatabaseName("IX_RestockRequests_Status");
            e.Property(x => x.ExpectedOn).HasColumnType("date");
            e.Property(x => x.RequestedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.Property(x => x.RequestedBy).HasMaxLength(450).IsRequired();
            e.HasOne(x => x.RequestedByUser).WithMany().HasForeignKey(x => x.RequestedBy).OnDelete(DeleteBehavior.Restrict);
            // at most one open request per item and branch
            e.HasIndex(x => new { x.ProductId, x.BranchId }).IsUnique().HasFilter("[Status] = N'On order'");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_RestockRequests_Status", "[Status] IN (N'On order', N'Received', N'Cancelled')");
                t.HasCheckConstraint("CK_RestockRequests_Quantity", "[Quantity] IS NULL OR [Quantity] > 0");
            });
        }
    }
}
