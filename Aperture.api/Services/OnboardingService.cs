using Aperture.api.Auth;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.identity;
using Aperture.infrastructure.services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Services
{
    public sealed record TenantOnboardRequest(
        string? CompanyCode,
        string? CompanyName,
        string? PlanCode,
        DateTime? SubscriptionStart,
        DateTime? SubscriptionEnd,
        string? AdminFullName,
        string? AdminUsername,
        string? ServerName,
        string? DatabaseName,
        string? SqlUserId,
        string? SqlPassword);

    public sealed record TenantOnboarded(
        TenantDetail Tenant,
        string AdminUserId,
        string AdminUsername,
        string AdminFullName,
        string TemporaryPassword);

    /// <summary>
    /// UC-09 Mode B Onboarding (LF-R4, LF-R7): registers a pre-created tenant database and SQL login on MonsterASP,
    /// tests connectivity, applies TenantCrmDbContext migrations + default seeds, encrypts the SQL password with
    /// SecretProtector, and creates the Company, CompanyDatabase, and first AdminClient (MustChangePassword = true).
    /// All-or-nothing from the caller's side: compensates master/Identity rows on failure and NEVER drops any database.
    /// </summary>
    public sealed class OnboardingService
    {
        private readonly MasterCrmDbContext _master;
        private readonly UserManager<ApplicationUser> _users;
        private readonly MasterTenantService _tenants;
        private readonly IConfiguration _config;
        private readonly IMemoryCache _cache;
        private readonly ILogger<OnboardingService> _logger;

        public OnboardingService(
            MasterCrmDbContext master,
            UserManager<ApplicationUser> users,
            MasterTenantService tenants,
            IConfiguration config,
            IMemoryCache cache,
            ILogger<OnboardingService> logger)
        {
            _master = master;
            _users = users;
            _tenants = tenants;
            _config = config;
            _cache = cache;
            _logger = logger;
        }

        public async Task<IResult> OnboardModeBAsync(TenantOnboardRequest body, CancellationToken ct = default)
        {
            var code = Clean(body.CompanyCode)?.ToUpperInvariant();
            var name = Clean(body.CompanyName);
            var planCode = (Clean(body.PlanCode) ?? "").ToUpperInvariant();
            var adminFull = Clean(body.AdminFullName);
            var adminRaw = Clean(body.AdminUsername);
            var server = Clean(body.ServerName);
            var database = Clean(body.DatabaseName);
            var sqlUser = Clean(body.SqlUserId);
            var sqlPass = body.SqlPassword;

            var errors = new Dictionary<string, string[]>();
            if (code == null || code.Length > 20 || !code.All(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_'))
                errors["companyCode"] = new[] { "Enter a company code using letters, numbers, dashes or underscores (20 chars max)." };
            if (name == null || name.Length > 150)
                errors["companyName"] = new[] { "Enter a company name (150 characters or fewer)." };
            if (string.IsNullOrEmpty(planCode))
                errors["planCode"] = new[] { "Pick a subscription plan." };
            if (body.SubscriptionStart == null)
                errors["subscriptionStart"] = new[] { "Enter a subscription start date." };
            if (body.SubscriptionEnd == null)
                errors["subscriptionEnd"] = new[] { "Enter a subscription end date." };
            else if (body.SubscriptionStart != null && body.SubscriptionEnd.Value.Date < body.SubscriptionStart.Value.Date)
                errors["subscriptionEnd"] = new[] { "Subscription end date must be on or after the start date." };
            if (adminFull == null || adminFull.Length > 100)
                errors["adminFullName"] = new[] { "Enter the first Admin Client's full name (100 characters or fewer)." };
            if (adminRaw == null || adminRaw.Length > 40 || !adminRaw.All(ch => char.IsLetterOrDigit(ch) || ch is '.' or '-' or '_'))
                errors["adminUsername"] = new[] { "Use letters, numbers, dots, dashes or underscores, 40 at most." };
            if (server == null || server.Length > 200)
                errors["serverName"] = new[] { "Enter the SQL server name." };
            if (database == null || database.Length > 128)
                errors["databaseName"] = new[] { "Enter the SQL database name." };
            if (sqlUser == null || sqlUser.Length > 128)
                errors["sqlUserId"] = new[] { "Enter the tenant SQL login user ID." };
            if (string.IsNullOrWhiteSpace(sqlPass))
                errors["sqlPassword"] = new[] { "Enter the tenant SQL login password." };

            if (errors.Count > 0) return ValidationErrors(errors);

            var protector = SecretProtector.FromBase64(_config[SecretProtector.ConfigKey]);
            if (protector == null)
                return Results.Problem($"Server encryption key ({SecretProtector.ConfigKey}) is not configured.", statusCode: 503);

            if (!await _master.Plans.AsNoTracking().AnyAsync(p => p.PlanCode == planCode, ct))
                return FieldError("planCode", $"Unknown plan '{planCode}'.");
            if (await _master.Companies.AsNoTracking().AnyAsync(c => c.CompanyCode == code, ct))
                return FieldError("companyCode", $"Company code '{code}' already exists.", status: 409);

            var adminUsername = ApplicationUser.ToUserName(adminRaw!);
            if (await _users.FindByNameAsync(adminUsername) != null)
            {
                var free = await UsernameRules.FirstFreeAsync(_users, adminUsername);
                return FieldError("adminUsername", $"{adminUsername} is taken. Use {free}.", status: 409,
                    extra: new Dictionary<string, object?> { ["suggestion"] = free });
            }

            // 1. Test SQL connection to pre-created tenant DB (Mode B)
            var csBuilder = new SqlConnectionStringBuilder
            {
                DataSource = server,
                InitialCatalog = database,
                UserID = sqlUser,
                Password = sqlPass,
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
                _logger.LogWarning("Onboarding DB connectivity check failed for {Code} ({Db}): {Msg}", code, database, ex.Message);
                return FieldError("database", "Could not connect to the tenant database with the supplied SQL login.");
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
                _logger.LogWarning(ex, "Onboarding tenant migration/seed failed for {Code} ({Db})", code, database);
                return FieldError("database", "Connected to the database, but applying tenant schema migrations failed.");
            }

            // 3. Encrypt SQL password and insert MasterCrm + Identity rows with compensating rollback
            var encryptedPassword = protector.Protect(sqlPass!);
            var tempPassword = PasswordGenerator.TemporaryPassword();
            Company? createdCompany = null;
            CompanyDatabase? createdDb = null;
            ApplicationUser? createdUser = null;

            try
            {
                createdCompany = new Company
                {
                    CompanyCode = code!,
                    CompanyName = name!,
                    PlanCode = planCode,
                    Status = CompanyStatus.Active,
                    IsActive = true,
                    SubscriptionStart = body.SubscriptionStart!.Value.Date,
                    SubscriptionEnd = body.SubscriptionEnd!.Value.Date,
                    CreatedAt = DateTime.UtcNow
                };
                _master.Companies.Add(createdCompany);
                await _master.SaveChangesAsync(ct);

                createdDb = new CompanyDatabase
                {
                    CompanyId = createdCompany.CompanyId,
                    ServerName = server!,
                    DatabaseName = database!,
                    CredentialKey = code!,
                    SqlUserId = sqlUser,
                    SqlPasswordEnc = encryptedPassword,
                    IsActive = true
                };
                _master.CompanyDatabases.Add(createdDb);
                await _master.SaveChangesAsync(ct);

                createdUser = new ApplicationUser
                {
                    UserName = adminUsername,
                    FullName = adminFull!,
                    CompanyId = createdCompany.CompanyId,
                    BranchId = Branch.MainBranchId,
                    EmailConfirmed = true,
                    LockoutEnabled = true,
                    MustChangePassword = true
                };
                var createResult = await _users.CreateAsync(createdUser, tempPassword);
                if (!createResult.Succeeded)
                {
                    createdUser = null;
                    throw new InvalidOperationException(string.Join(" ", createResult.Errors.Select(e => e.Description)));
                }
                var roleResult = await _users.AddToRoleAsync(createdUser, AppRoles.AdminClient);
                if (!roleResult.Succeeded)
                    throw new InvalidOperationException(string.Join(" ", roleResult.Errors.Select(e => e.Description)));

                TenantStatusGuard.Invalidate(_cache, createdCompany.CompanyId);
                _logger.LogInformation("Onboarded tenant {Code} (CompanyId {Id}, Admin {User})",
                    createdCompany.CompanyCode, createdCompany.CompanyId, createdUser.ShortName);

                var detail = (await _tenants.GetDetailAsync(createdCompany.CompanyId, ct))!;
                return Results.Created($"/master/tenants/{createdCompany.CompanyId}", new TenantOnboarded(
                    detail, createdUser.Id, createdUser.ShortName, createdUser.FullName, tempPassword));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Onboarding failed for {Code}; compensating master/Identity rows (database untouched).", code);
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
                return Results.Problem($"Onboarding failed and was rolled back: {ex.Message}", statusCode: 500);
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
