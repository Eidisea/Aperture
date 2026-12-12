using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class EmailBlockTypeConfiguration : IEntityTypeConfiguration<EmailBlockType>
    {
        public void Configure(EntityTypeBuilder<EmailBlockType> e)
        {
            e.ToTable("EmailBlockTypes");
            e.HasKey(x => x.BlockTypeId);
            e.Property(x => x.BlockTypeId).ValueGeneratedNever();
            e.Property(x => x.Name).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UQ_EmailBlockTypes_Name");
            e.HasData(
                new EmailBlockType { BlockTypeId = EmailBlockTypeCodes.HeaderImageId, Name = EmailBlockTypeCodes.HeaderImage },
                new EmailBlockType { BlockTypeId = EmailBlockTypeCodes.HeadingId, Name = EmailBlockTypeCodes.Heading },
                new EmailBlockType { BlockTypeId = EmailBlockTypeCodes.TextId, Name = EmailBlockTypeCodes.Text },
                new EmailBlockType { BlockTypeId = EmailBlockTypeCodes.ImageId, Name = EmailBlockTypeCodes.Image },
                new EmailBlockType { BlockTypeId = EmailBlockTypeCodes.ButtonId, Name = EmailBlockTypeCodes.Button },
                new EmailBlockType { BlockTypeId = EmailBlockTypeCodes.DividerId, Name = EmailBlockTypeCodes.Divider });
        }
    }

    public sealed class EmailImageConfiguration : IEntityTypeConfiguration<EmailImage>
    {
        public void Configure(EntityTypeBuilder<EmailImage> e)
        {
            e.ToTable("EmailImages", t =>
            {
                t.HasCheckConstraint("CK_EmailImages_ContentType", "[ContentType] IN (N'image/jpeg', N'image/png')");
                t.HasCheckConstraint("CK_EmailImages_SizeBytes", "[SizeBytes] > 0 AND [SizeBytes] <= 409600");
                t.HasCheckConstraint("CK_EmailImages_Dimensions", "[Width] > 0 AND [Height] > 0");
            });
            e.HasKey(x => x.ImageId);
            e.Property(x => x.FileName).HasMaxLength(120).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(20).IsRequired();
            e.Property(x => x.Bytes).HasColumnType("varbinary(max)").IsRequired();
            e.Property(x => x.UploadedAt).HasColumnType("datetime2").HasDefaultValueSql("DATEADD(HOUR, 8, SYSUTCDATETIME())");
            e.Property(x => x.UploadedByUserId).HasMaxLength(450).IsRequired();
            e.HasOne(x => x.UploadedByUser).WithMany().HasForeignKey(x => x.UploadedByUserId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public sealed class EmailTemplateBlockConfiguration : IEntityTypeConfiguration<EmailTemplateBlock>
    {
        public void Configure(EntityTypeBuilder<EmailTemplateBlock> e)
        {
            e.ToTable("EmailTemplateBlocks", t =>
            {
                t.HasCheckConstraint(
                    "CK_EmailTemplateBlocks_ImageFields",
                    "[BlockTypeId] NOT IN (1, 4) OR ([ImageId] IS NOT NULL AND [AltText] IS NOT NULL AND LEN(LTRIM(RTRIM([AltText]))) > 0)");
                t.HasCheckConstraint(
                    "CK_EmailTemplateBlocks_ButtonFields",
                    "[BlockTypeId] <> 5 OR ([Text] IS NOT NULL AND LEN(LTRIM(RTRIM([Text]))) > 0 AND [LinkUrl] LIKE N'https://%')");
            });
            e.HasKey(x => x.BlockId);
            e.Property(x => x.Text).HasMaxLength(2000);
            e.Property(x => x.AltText).HasMaxLength(200);
            e.Property(x => x.LinkUrl).HasMaxLength(500);
            e.HasOne(x => x.Template).WithMany(t => t.Blocks).HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.BlockType).WithMany().HasForeignKey(x => x.BlockTypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Image).WithMany().HasForeignKey(x => x.ImageId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.TemplateId, x.SortOrder }).IsUnique().HasDatabaseName("UX_EmailTemplateBlocks_TemplateId_SortOrder");
        }
    }
}
