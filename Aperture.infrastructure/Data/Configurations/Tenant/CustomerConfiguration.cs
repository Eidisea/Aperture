using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> entity)
        {
            entity.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.CustomerCode).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ContactNumber).HasMaxLength(11).IsRequired();
            entity.Property(x => x.EmailAddress).HasMaxLength(256);
            entity.HasIndex(x => x.ContactNumber).IsUnique();
            entity.HasIndex(x => x.CustomerCode).IsUnique();
            entity.HasIndex(x => x.CustomerName);
            entity.Property(x => x.BranchId).HasDefaultValue(Branch.MainBranchId);
            entity.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.CreatedAt);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            entity.Property(x => x.EmailOptIn).HasDefaultValue(false);
            entity.Property(x => x.EmailOptInSource).HasMaxLength(20);
            entity.Property(x => x.EmailOptInByUserId).HasMaxLength(450);
            entity.HasOne(x => x.EmailOptInByUser).WithMany().HasForeignKey(x => x.EmailOptInByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.UnsubscribeToken).IsUnique().HasFilter("[UnsubscribeToken] IS NOT NULL");
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Customers_EmailOptInSource", "[EmailOptInSource] IS NULL OR [EmailOptInSource] IN (N'Counter', N'Edit')");
            });
        }
    }
}
