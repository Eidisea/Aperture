using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
    {
        public void Configure(EntityTypeBuilder<Branch> entity)
        {
            entity.HasKey(x => x.BranchId);
            entity.Property(x => x.BranchName).HasMaxLength(80).IsRequired();
            entity.HasIndex(x => x.BranchName).IsUnique().HasDatabaseName("UQ_Branches_BranchName");
            entity.Property(x => x.Address).HasMaxLength(200);
            entity.HasData(new Branch
            {
                BranchId = Branch.MainBranchId,
                BranchName = "Main Branch",
                IsActive = true
            });
        }
    }
}
