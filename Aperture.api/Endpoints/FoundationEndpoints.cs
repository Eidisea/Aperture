using Aperture.api.Auth;
using Aperture.domain.entities;
using Aperture.infrastructure.data;

namespace Aperture.api.Endpoints
{
    /// <summary>
    /// The professor's foundation endpoints that the Final Lab still needs (Super Admin onboarding): companies and
    /// their databases. Super Admin only. The routes that picked a tenant from the URL (/test-tenant/{companyId},
    /// /tenant/{companyId}/...) and /devices were removed in Lab 2 Phase 9: every tenant call takes its company from
    /// the token (/tenant/...).
    /// </summary>
    public static class FoundationEndpoints
    {
        public static void MapFoundationEndpoints(this IEndpointRouteBuilder app)
        {
            var masterApi = app.MapGroup("").RequireAuthorization(Policies.SuperAdmin).WithTags("Master");

            masterApi.MapPost("/companies", async (Company company, MasterCrmDbContext db) =>
            {
                db.Companies.Add(company);
                await db.SaveChangesAsync();
                return Results.Created($"/companies/{company.CompanyId}", company);
            });

            masterApi.MapPost("/company-databases", async (CompanyDatabase companyDatabase, MasterCrmDbContext db) =>
            {
                db.CompanyDatabases.Add(companyDatabase);
                await db.SaveChangesAsync();
                return Results.Created($"/company-databases/{companyDatabase.CompanyDatabaseId}", companyDatabase);
            });
        }
    }
}
