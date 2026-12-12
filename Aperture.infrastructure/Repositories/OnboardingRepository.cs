using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Master;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class OnboardingRepository : IOnboardingRepository
    {
        private readonly MasterCrmDbContext _master;
        private readonly UserManager<ApplicationUser> _users;
        private readonly IMasterTenantRepository _tenants;
        private readonly ITenantStatusRepository _tenantStatus;
        private readonly ILogger<OnboardingRepository> _logger;

        public OnboardingRepository(
            MasterCrmDbContext master,
            UserManager<ApplicationUser> users,
            IMasterTenantRepository tenants,
            ITenantStatusRepository tenantStatus,
            ILogger<OnboardingRepository> logger)
        {
            _master = master;
            _users = users;
            _tenants = tenants;
            _tenantStatus = tenantStatus;
            _logger = logger;
        }

        public async Task<RepoResult<TenantOnboarded>> OnboardModeBAsync(
            string companyCode,
            string companyName,
            string planCode,
            DateTime subscriptionStart,
            DateTime subscriptionEnd,
            string adminFullName,
            string adminUsernameRaw,
            string serverName,
            string databaseName,
            string sqlUserId,
            string sqlPasswordPlain,
            string sqlPasswordEncrypted,
            string temporaryPassword,
            CancellationToken ct = default)
        {
            if (!await _master.Plans.AsNoTracking().AnyAsync(p => p.PlanCode == planCode, ct))
                return RepoResult<TenantOnboarded>.Fail(RepoErrors.Field("planCode", $"Unknown plan '{planCode}'."));
            if (await _master.Companies.AsNoTracking().AnyAsync(c => c.CompanyCode == companyCode, ct))
                return RepoResult<TenantOnboarded>.Fail(RepoErrors.Field("companyCode", $"Company code '{companyCode}' already exists.", statusCode: 409));

            var adminUsername = ApplicationUser.ToUserName(adminUsernameRaw);
            if (await _users.FindByNameAsync(adminUsername) != null)
            {
                var free = await RepoHelpers.FirstFreeUsernameAsync(_users, adminUsername);
                return RepoResult<TenantOnboarded>.Fail(RepoErrors.Field(
                    "adminUsername",
                    $"{adminUsername} is taken. Use {free}.",
                    statusCode: 409,
                    extra: new Dictionary<string, object?> { ["suggestion"] = free }));
            }

            // 1. Test SQL connection to pre-created tenant DB (Mode B)
            var csBuilder = new SqlConnectionStringBuilder
            {
                DataSource = serverName,
                InitialCatalog = databaseName,
                UserID = sqlUserId,
                Password = sqlPasswordPlain,
                Encrypt = true,
                TrustServerCertificate = false,
                MultipleActiveResultSets = true,
                ConnectTimeout = 15
            };
            var connStr = csBuilder.ConnectionString;

            try
            {
                await using var conn = new SqlConnection(connStr);
                await conn.OpenAsync(ct);
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT 1";
                await cmd.ExecuteScalarAsync(ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Onboarding DB connectivity check failed for {Code} ({Db}): {Msg}", companyCode, databaseName, ex.Message);
                return RepoResult<TenantOnboarded>.Fail(RepoErrors.Field("database", "Could not connect to the tenant database with the supplied SQL login."));
            }

            // 2. Run TenantCrmDbContext migrations and ensure default seed rows exist
            try
            {
                var tenantOpts = new DbContextOptionsBuilder<TenantCrmDbContext>()
                    .UseSqlServer(connStr)
                    .Options;
                await using var tenantDb = new TenantCrmDbContext(tenantOpts);
                await tenantDb.Database.MigrateAsync(ct);
                await EnsureTenantDefaultsAsync(tenantDb, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Onboarding tenant migration/seed failed for {Code} ({Db})", companyCode, databaseName);
                return RepoResult<TenantOnboarded>.Fail(RepoErrors.Field("database", "Connected to the database, but applying tenant schema migrations failed."));
            }

            // 3. Insert MasterCrm + Identity rows with compensating rollback
            Company? createdCompany = null;
            CompanyDatabase? createdDb = null;
            ApplicationUser? createdUser = null;

            try
            {
                createdCompany = new Company
                {
                    CompanyCode = companyCode,
                    CompanyName = companyName,
                    PlanCode = planCode,
                    Status = CompanyStatus.Active,
                    IsActive = true,
                    SubscriptionStart = subscriptionStart,
                    SubscriptionEnd = subscriptionEnd,
                    CreatedAt = DateTime.UtcNow
                };
                _master.Companies.Add(createdCompany);
                await _master.SaveChangesAsync(ct);

                createdDb = new CompanyDatabase
                {
                    CompanyId = createdCompany.CompanyId,
                    ServerName = serverName,
                    DatabaseName = databaseName,
                    CredentialKey = companyCode,
                    SqlUserId = sqlUserId,
                    SqlPasswordEnc = sqlPasswordEncrypted,
                    IsActive = true
                };
                _master.CompanyDatabases.Add(createdDb);
                await _master.SaveChangesAsync(ct);

                createdUser = new ApplicationUser
                {
                    UserName = adminUsername,
                    FullName = adminFullName,
                    CompanyId = createdCompany.CompanyId,
                    BranchId = Branch.MainBranchId,
                    EmailConfirmed = true,
                    LockoutEnabled = true,
                    MustChangePassword = true
                };
                var createResult = await _users.CreateAsync(createdUser, temporaryPassword);
                if (!createResult.Succeeded)
                {
                    createdUser = null;
                    throw new InvalidOperationException(string.Join(" ", createResult.Errors.Select(e => e.Description)));
                }
                var roleResult = await _users.AddToRoleAsync(createdUser, AppRoles.AdminClient);
                if (!roleResult.Succeeded)
                    throw new InvalidOperationException(string.Join(" ", roleResult.Errors.Select(e => e.Description)));

                // D2: mirror the initial AdminClient into the tenant's dbo.Users table
                var syncOpts = new DbContextOptionsBuilder<TenantCrmDbContext>().UseSqlServer(connStr).Options;
                await using (var syncDb = new TenantCrmDbContext(syncOpts))
                {
                    await RepoHelpers.UpsertTenantUserAsync(syncDb, createdUser, AppRoles.AdminClient, ct);
                }

                _tenantStatus.Invalidate(createdCompany.CompanyId);
                _logger.LogInformation("Onboarded tenant {Code} (CompanyId {Id}, Admin {User})",
                    createdCompany.CompanyCode, createdCompany.CompanyId, createdUser.ShortName);

                var detail = (await _tenants.GetDetailAsync(createdCompany.CompanyId, ct))!;
                return RepoResult<TenantOnboarded>.Ok(new TenantOnboarded(
                    detail, createdUser.Id, createdUser.ShortName, createdUser.FullName, temporaryPassword));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Onboarding failed for {Code}; compensating master/Identity rows (database untouched).", companyCode);
                if (createdUser != null)
                {
                    try { await _users.DeleteAsync(createdUser); } catch { /* best-effort rollback */ }
                }
                if (createdDb != null)
                {
                    try
                    {
                        _master.CompanyDatabases.Remove(createdDb);
                        await _master.SaveChangesAsync(CancellationToken.None);
                    }
                    catch { /* best-effort rollback */ }
                }
                if (createdCompany != null)
                {
                    try
                    {
                        _master.Companies.Remove(createdCompany);
                        await _master.SaveChangesAsync(CancellationToken.None);
                    }
                    catch { /* best-effort rollback */ }
                }
                return RepoResult<TenantOnboarded>.Fail(RepoErrors.Problem(500, $"Onboarding failed and was rolled back: {ex.Message}"));
            }
        }

        private static async Task EnsureTenantDefaultsAsync(TenantCrmDbContext db, CancellationToken ct)
        {
            if (!await db.TenantSettings.AnyAsync(ct))
            {
                db.TenantSettings.Add(new TenantSetting());
                await db.SaveChangesAsync(ct);
            }
            if (!await db.ProductCategories.AnyAsync(ct))
            {
                db.ProductCategories.AddRange(
                    new ProductCategory { Name = "Cameras", Kind = CategoryKinds.Product, SortOrder = 1, IsActive = true },
                    new ProductCategory { Name = "Lenses", Kind = CategoryKinds.Product, SortOrder = 2, IsActive = true },
                    new ProductCategory { Name = "Accessories", Kind = CategoryKinds.Product, SortOrder = 3, IsActive = true },
                    new ProductCategory { Name = "Services", Kind = CategoryKinds.Service, SortOrder = 4, IsActive = true });
                await db.SaveChangesAsync(ct);
            }
            if (!await db.ComplaintTypes.AnyAsync(ct))
            {
                db.ComplaintTypes.AddRange(
                    new ComplaintType { Name = "Delay", SortOrder = 1, IsActive = true },
                    new ComplaintType { Name = "Product defect", SortOrder = 2, IsActive = true },
                    new ComplaintType { Name = "Staff service", SortOrder = 3, IsActive = true },
                    new ComplaintType { Name = "Pricing", SortOrder = 4, IsActive = true });
                await db.SaveChangesAsync(ct);
            }
        }
    }
}
