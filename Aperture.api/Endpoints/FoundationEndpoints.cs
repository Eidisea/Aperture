using Aperture.api.Auth;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.services;
using Microsoft.Extensions.Caching.Memory;

namespace Aperture.api.Endpoints
{
    /// <summary>
    /// UC-09 Manage Tenants and Subscriptions (Final Lab; no screen calls these yet): the professor's foundation endpoints
    /// for Super Admin onboarding, companies and their databases. Super Admin only. The routes that picked a tenant from the URL (/test-tenant/{companyId},
    /// /tenant/{companyId}/...) and /devices were removed in Lab 2 Phase 9: every tenant call takes its company from
    /// the token (/tenant/...).
    /// </summary>
    public static class FoundationEndpoints
    {
        public static void MapFoundationEndpoints(this IEndpointRouteBuilder app)
        {
            var masterApi = app.MapGroup("").RequireAuthorization(Policies.SuperAdmin).WithTags("Master");

            // UC-09: add a company (tenant).
            masterApi.MapPost("/companies", async (Company company, MasterCrmDbContext db) =>
            {
                db.Companies.Add(company);
                await db.SaveChangesAsync();
                return Results.Created($"/companies/{company.CompanyId}", company);
            });

            // UC-09: register the database that holds a company's data.
            masterApi.MapPost("/company-databases", async (CompanyDatabase companyDatabase, MasterCrmDbContext db, IMemoryCache cache) =>
            {
                db.CompanyDatabases.Add(companyDatabase);
                await db.SaveChangesAsync();
                cache.Remove(TenantDatabaseResolver.CacheKey(companyDatabase.CompanyId));   // the next request reads master again
                return Results.Created($"/company-databases/{companyDatabase.CompanyDatabaseId}", companyDatabase);
            });
        }
    }
}
