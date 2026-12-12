using Aperture.Domain.Entities;
using Aperture.Infrastructure.Data.Configurations.Master;
using Aperture.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Infrastructure.Data
{
    public class MasterCrmDbContext : IdentityDbContext<ApplicationUser>
    {
        public DbSet<Company> Companies => Set<Company>();

        public DbSet<CompanyDatabase> CompanyDatabases => Set<CompanyDatabase>();

        public DbSet<Plan> Plans => Set<Plan>();

        public DbSet<CompanyStatusLookup> CompanyStatuses => Set<CompanyStatusLookup>();

        public MasterCrmDbContext(DbContextOptions<MasterCrmDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.ApplyConfiguration(new CompanyConfiguration());
            builder.ApplyConfiguration(new ApplicationUserConfiguration());
            builder.ApplyConfiguration(new PlanConfiguration());
            builder.ApplyConfiguration(new CompanyStatusLookupConfiguration());
            builder.ApplyConfiguration(new CompanyDatabaseConfiguration());
        }
    }
}
