using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Master
{
    public sealed class CompanyStatusLookupConfiguration : IEntityTypeConfiguration<CompanyStatusLookup>
    {
        public void Configure(EntityTypeBuilder<CompanyStatusLookup> e)
        {
            e.ToTable("CompanyStatuses");
            e.HasKey(x => x.StatusCode);
            e.Property(x => x.StatusCode).HasMaxLength(10).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(40).IsRequired();
            e.HasData(
                new CompanyStatusLookup { StatusCode = CompanyStatus.Active, DisplayName = "Active", SortOrder = 1 },
                new CompanyStatusLookup { StatusCode = CompanyStatus.Suspended, DisplayName = "Suspended", SortOrder = 2 });
        }
    }
}
