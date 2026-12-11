using Aperture.api.Auth;
using Aperture.api.Services;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints
{
    public sealed record CompanyCreateRequest(
        string? CompanyCode,
        string? CompanyName,
        string? PlanCode = PlanCodes.Basic,
        DateTime? SubscriptionStart = null,
        DateTime? SubscriptionEnd = null);

    public sealed record CompanyView(
        int CompanyId, string CompanyCode, string CompanyName, string PlanCode, string Status,
        bool IsActive, DateTime SubscriptionStart, DateTime SubscriptionEnd, DateTime CreatedAt);

    public sealed record CompanyDatabaseCreateRequest(
        int CompanyId,
        string? ServerName,
        string? DatabaseName,
        string? CredentialKey,
        bool IsActive = true);

    public sealed record CompanyDatabaseView(
        int CompanyDatabaseId, int CompanyId, string ServerName, string DatabaseName,
        bool IsActive, string CredentialKey);

    /// <summary>
    /// UC-09 Manage Tenants and Subscriptions (Final Lab): foundation endpoints for Super Admin companies and databases.
    /// Hardened in Phase 5 to bind validated DTOs instead of raw EF entities (prevents mass assignment).
    /// </summary>
    public static class FoundationEndpoints
    {
        public static void MapFoundationEndpoints(this IEndpointRouteBuilder app)
        {
            var masterApi = app.MapGroup("").RequireAuthorization(Policies.SuperAdmin).WithTags("Master");

            // UC-09: add a company (tenant).
            masterApi.MapPost("/companies", async (CompanyCreateRequest body, MasterCrmDbContext db, CancellationToken ct) =>
            {
                var code = Clean(body.CompanyCode)?.ToUpperInvariant();
                var name = Clean(body.CompanyName);
                var planCode = (Clean(body.PlanCode) ?? PlanCodes.Basic).ToUpperInvariant();
                if (code == null || code.Length > 20) return FieldError("companyCode", "Enter a company code (20 characters or fewer).");
                if (name == null || name.Length > 150) return FieldError("companyName", "Enter a company name (150 characters or fewer).");

                var start = (body.SubscriptionStart ?? StoreClock.Today).Date;
                var end = (body.SubscriptionEnd ?? start.AddYears(1)).Date;
                if (end < start) return FieldError("subscriptionEnd", "Subscription end date must be on or after the start date.");

                if (!await db.Plans.AsNoTracking().AnyAsync(p => p.PlanCode == planCode, ct))
                    return FieldError("planCode", $"Unknown plan '{planCode}'.");
                if (await db.Companies.AsNoTracking().AnyAsync(c => c.CompanyCode == code, ct))
                    return FieldError("companyCode", $"Company code '{code}' already exists.", status: 409);

                var company = new Company
                {
                    CompanyCode = code,
                    CompanyName = name,
                    PlanCode = planCode,
                    Status = CompanyStatus.Active,
                    IsActive = true,
                    SubscriptionStart = start,
                    SubscriptionEnd = end,
                    CreatedAt = DateTime.UtcNow
                };
                db.Companies.Add(company);
                await db.SaveChangesAsync(ct);

                var view = new CompanyView(company.CompanyId, company.CompanyCode, company.CompanyName, company.PlanCode,
                    company.Status, company.IsActive, company.SubscriptionStart, company.SubscriptionEnd, company.CreatedAt);
                return Results.Created($"/companies/{company.CompanyId}", view);
            });

            // UC-09: register the database that holds a company's data.
            masterApi.MapPost("/company-databases", async (CompanyDatabaseCreateRequest body, MasterCrmDbContext db, IMemoryCache cache, CancellationToken ct) =>
            {
                var server = Clean(body.ServerName);
                var database = Clean(body.DatabaseName);
                var key = Clean(body.CredentialKey);
                if (body.CompanyId <= 0 || !await db.Companies.AsNoTracking().AnyAsync(c => c.CompanyId == body.CompanyId, ct))
                    return FieldError("companyId", "Company was not found.", status: 404);
                if (server == null || server.Length > 200) return FieldError("serverName", "Enter a valid server name.");
                if (database == null || database.Length > 128) return FieldError("databaseName", "Enter a valid database name.");
                if (key == null || key.Length > 64) return FieldError("credentialKey", "Enter a credential key.");

                var row = new CompanyDatabase
                {
                    CompanyId = body.CompanyId,
                    ServerName = server,
                    DatabaseName = database,
                    CredentialKey = key,
                    IsActive = body.IsActive
                };
                db.CompanyDatabases.Add(row);
                await db.SaveChangesAsync(ct);
                TenantStatusGuard.Invalidate(cache, row.CompanyId);

                var view = new CompanyDatabaseView(row.CompanyDatabaseId, row.CompanyId, row.ServerName, row.DatabaseName,
                    row.IsActive, row.CredentialKey);
                return Results.Created($"/company-databases/{row.CompanyDatabaseId}", view);
            });
        }
    }
}
