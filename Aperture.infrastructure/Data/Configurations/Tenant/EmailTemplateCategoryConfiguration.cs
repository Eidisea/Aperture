using Aperture.Domain.Entities.Shared.ReportsAndAnalytics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class EmailTemplateCategoryConfiguration : IEntityTypeConfiguration<EmailTemplateCategory>
    {
        public void Configure(EntityTypeBuilder<EmailTemplateCategory> e)
        {
            e.ToTable("EmailTemplateCategories");
            e.HasKey(x => new { x.TemplateId, x.CategoryId }).HasName("PK_EmailTemplateCategories");
            e.HasOne(x => x.Template).WithMany().HasForeignKey(x => x.TemplateId)
                .HasConstraintName("FK_EmailTemplateCategories_EmailTemplates_TemplateId")
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId)
                .HasConstraintName("FK_EmailTemplateCategories_ProductCategories_CategoryId")
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.CategoryId).HasDatabaseName("IX_EmailTemplateCategories_CategoryId");
        }
    }
}
