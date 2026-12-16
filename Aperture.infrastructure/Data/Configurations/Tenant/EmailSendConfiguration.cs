using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class EmailSendConfiguration : IEntityTypeConfiguration<EmailSend>
    {
        public void Configure(EntityTypeBuilder<EmailSend> e)
        {
            e.HasKey(x => x.SendId);
            e.HasOne(x => x.Action).WithMany().HasForeignKey(x => x.ActionId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.ActionId).IsUnique();
            e.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.CustomerId, x.SentAt });
            e.HasOne<Receipt>().WithMany().HasForeignKey(x => x.ConvertedReceiptId)
                .HasConstraintName("FK_EmailSends_Receipts_ConvertedReceiptId").OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.ConvertedReceiptId).HasDatabaseName("IX_EmailSends_ConvertedReceiptId");
            e.HasIndex(x => new { x.Status, x.SentAt });
            e.Property(x => x.ToAddress).HasMaxLength(256).IsRequired();
            e.Property(x => x.IntendedAddress).HasMaxLength(256).IsRequired();
            e.Property(x => x.Subject).HasMaxLength(200).IsRequired();
            e.Property(x => x.Body).HasMaxLength(6000).IsRequired();
            e.Property(x => x.GmailMessageId).HasMaxLength(64);
            e.Property(x => x.Status).HasMaxLength(12).IsRequired();
            e.HasOne<EmailSendStatusLookup>().WithMany().HasForeignKey(x => x.Status).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Error).HasMaxLength(300);
            e.Property(x => x.SentByUserId).HasMaxLength(450).IsRequired();
            e.HasOne(x => x.SentByUser).WithMany().HasForeignKey(x => x.SentByUserId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
