using Aperture.Domain.Entities.Shared.Auth;
using Aperture.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Master
{
    public sealed class TermsVersionConfiguration : IEntityTypeConfiguration<TermsVersion>
    {
        public void Configure(EntityTypeBuilder<TermsVersion> e)
        {
            e.ToTable("TermsVersions");
            e.HasKey(x => x.TermsVersionId).HasName("PK_TermsVersions");
            e.Property(x => x.VersionCode).HasMaxLength(20).IsRequired();
            e.Property(x => x.Title).HasMaxLength(120).IsRequired();
            e.Property(x => x.SummaryBullets).HasMaxLength(1000).IsRequired();
            e.Property(x => x.ContentMarkdown).IsRequired();
            e.Property(x => x.IsCurrent).HasDefaultValue(false, "DF_TermsVersions_IsCurrent");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()", "DF_TermsVersions_CreatedAt");
            e.HasIndex(x => x.VersionCode).IsUnique().HasDatabaseName("UQ_TermsVersions_VersionCode");
            e.HasIndex(x => x.IsCurrent).IsUnique().HasFilter("[IsCurrent] = 1").HasDatabaseName("UQ_TermsVersions_SingleCurrent");
        }
    }

    public sealed class UserTermsAcceptanceConfiguration : IEntityTypeConfiguration<UserTermsAcceptance>
    {
        public void Configure(EntityTypeBuilder<UserTermsAcceptance> e)
        {
            e.ToTable("UserTermsAcceptances");
            e.HasKey(x => x.AcceptanceId).HasName("PK_UserTermsAcceptances");
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.AcceptedAt).HasDefaultValueSql("SYSUTCDATETIME()", "DF_UserTermsAcceptances_AcceptedAt");
            e.Property(x => x.AppVersion).HasMaxLength(40);
            e.Property(x => x.UserAgent).HasMaxLength(200);
            e.HasIndex(x => new { x.UserId, x.TermsVersionId }).IsUnique().HasDatabaseName("UQ_UserTermsAcceptances_User_Version");
            e.HasIndex(x => x.TermsVersionId).HasDatabaseName("IX_UserTermsAcceptances_TermsVersionId");
            e.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .HasConstraintName("FK_UserTermsAcceptances_AspNetUsers_UserId")
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.TermsVersion)
                .WithMany(v => v.Acceptances)
                .HasForeignKey(x => x.TermsVersionId)
                .HasConstraintName("FK_UserTermsAcceptances_TermsVersions_TermsVersionId")
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
