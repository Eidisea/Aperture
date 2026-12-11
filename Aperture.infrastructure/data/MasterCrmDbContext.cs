using Aperture.domain.entities;
using Aperture.infrastructure.identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Aperture.infrastructure.data
{
    public class MasterCrmDbContext : IdentityDbContext<ApplicationUser>
    {
        public DbSet<Company> Companies => Set<Company>();

        public DbSet<CompanyDatabase> CompanyDatabases => Set<CompanyDatabase>();


        public DbSet<Plan> Plans => Set<Plan>();

        public MasterCrmDbContext(DbContextOptions<MasterCrmDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Company>(entity =>
            {
                entity.HasKey(x => x.CompanyId);

                entity.Property(x => x.CompanyCode)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.CompanyName)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.HasIndex(x => x.CompanyCode)
                    .IsUnique();

                entity.Property(x => x.PlanCode)
                    .HasMaxLength(10)
                    .IsRequired()
                    .HasDefaultValue(PlanCodes.Basic);

                entity.Property(x => x.Status)
                    .HasMaxLength(10)
                    .IsRequired()
                    .HasDefaultValue(CompanyStatus.Active);

                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_Companies_Status", "[Status] IN ('Active', 'Suspended')"));

                entity.HasOne(x => x.Plan)
                    .WithMany()
                    .HasForeignKey(x => x.PlanCode)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(x => x.FullName).HasMaxLength(100).IsRequired();
                entity.Property(x => x.BranchId).HasDefaultValue(1);
                entity.Property(x => x.IsActive).HasDefaultValue(true);
                entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(x => x.CompanyId);
            });

            builder.Entity<Plan>(entity =>
            {
                entity.HasKey(x => x.PlanCode);

                entity.Property(x => x.PlanCode)
                    .HasMaxLength(10);

                entity.Property(x => x.PlanName)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.MonthlyFee)
                    .HasPrecision(10, 2);

                entity.HasData(
                    new Plan { PlanCode = PlanCodes.Basic, PlanName = "Basic", MonthlyFee = 1499m },
                    new Plan { PlanCode = PlanCodes.Standard, PlanName = "Standard", MonthlyFee = 2999m },
                    new Plan { PlanCode = PlanCodes.Premium, PlanName = "Premium", MonthlyFee = 5999m });
            });

            builder.Entity<CompanyDatabase>(entity =>
            {
                entity.HasKey(x => x.CompanyDatabaseId);

                entity.Property(x => x.ServerName)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.DatabaseName)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.SqlUserId)
                    .HasMaxLength(128);

                entity.Property(x => x.SqlPasswordEnc)
                    .HasMaxLength(512);

                entity.HasOne(x => x.Company)
                    .WithMany()
                    .HasForeignKey(x => x.CompanyId)
                    .OnDelete(DeleteBehavior.Restrict);

            });


        }

    }
}
