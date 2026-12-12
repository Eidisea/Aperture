using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Master
{
    public sealed class CompanyDatabaseConfiguration : IEntityTypeConfiguration<CompanyDatabase>
    {
        public void Configure(EntityTypeBuilder<CompanyDatabase> entity)
        {
            entity.HasKey(x => x.CompanyDatabaseId);

            entity.Property(x => x.ServerName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.DatabaseName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.CredentialKey)
                .HasMaxLength(60)
                .IsRequired()
                .HasDefaultValue("");

            entity.Property(x => x.SqlUserId)
                .HasMaxLength(128);

            entity.Property(x => x.SqlPasswordEnc)
                .HasMaxLength(512);

            entity.HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.CompanyId)
                .IsUnique()
                .HasFilter("[IsActive] = 1")
                .HasDatabaseName("UQ_CompanyDatabases_ActiveCompany");

            entity.ToTable(t => t.HasCheckConstraint(
                "CK_CompanyDatabases_Encrypted",
                "[SqlPasswordEnc] IS NULL OR [SqlPasswordEnc] LIKE N'v1:%'"));
        }
    }
}
