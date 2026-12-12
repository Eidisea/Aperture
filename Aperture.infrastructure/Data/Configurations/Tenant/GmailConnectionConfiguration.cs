using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class GmailConnectionConfiguration : IEntityTypeConfiguration<GmailConnection>
    {
        public void Configure(EntityTypeBuilder<GmailConnection> e)
        {
            e.HasKey(x => x.ConnectionId);
            e.Property(x => x.ConnectionId).ValueGeneratedNever();
            e.Property(x => x.RefreshTokenEnc).HasMaxLength(1024).IsRequired();
            e.Property(x => x.ConnectedByUserId).HasMaxLength(450);
            e.HasOne(x => x.ConnectedByUser).WithMany().HasForeignKey(x => x.ConnectedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.ConnectedByName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Status).HasMaxLength(12).IsRequired();
            e.HasOne<GmailConnectionStatusLookup>().WithMany().HasForeignKey(x => x.Status).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.LastError).HasMaxLength(300);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_GmailConnections_SingleRow", "[ConnectionId] = 1");
                t.HasCheckConstraint("CK_GmailConnections_Status", "[Status] IN (N'Connected', N'Expired')");
                t.HasCheckConstraint("CK_GmailConnections_Encrypted", "[RefreshTokenEnc] LIKE N'v1:%'");
            });
        }
    }
}
