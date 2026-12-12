using Aperture.Api.Auth;
using Aperture.Api.Services;
using static Aperture.Api.Endpoints.Tenant.TenantApi;

namespace Aperture.Api.Endpoints
{
    /// <summary>UC-09 & UC-10 Master Admin Panel & Master BI routes (SuperAdmin only; DTOs only).</summary>
    public static class MasterEndpoints
    {
        public static void MapMasterEndpoints(this IEndpointRouteBuilder app)
        {
            var master = app.MapGroup("/master")
                .RequireAuthorization(Policies.SuperAdmin)
                .WithTags("Master");

            master.MapGet("/plans", async (MasterTenantService svc, CancellationToken ct) =>
                Results.Ok(await svc.GetPlansAsync(ct)));

            master.MapGet("/tenants", (string? q, string? plan, string? status, int? expiringWithinDays,
                int? page, int? size, string? sortBy, string? sortDir, MasterTenantService svc, CancellationToken ct) =>
                svc.ListTenantsAsync(q, plan, status, expiringWithinDays, page, size, sortBy, sortDir, ct));

            master.MapGet("/tenants/{id:int}", async (int id, MasterTenantService svc, CancellationToken ct) =>
            {
                var detail = await svc.GetDetailAsync(id, ct);
                return detail == null ? NotFound("The tenant") : Results.Ok(detail);
            });

            // UC-09 Mode B onboarding (LF-R4, LF-R7): register pre-created DB, migrate, encrypt SQL creds, create first AdminClient.
            master.MapPost("/tenants", (TenantOnboardRequest body, OnboardingService svc, CancellationToken ct) =>
                svc.OnboardModeBAsync(body, ct));

            master.MapPut("/tenants/{id:int}/plan", (int id, TenantPlanChange body, MasterTenantService svc, CancellationToken ct) =>
                svc.ChangePlanAsync(id, body, ct));

            master.MapPut("/tenants/{id:int}/subscription", (int id, TenantSubscriptionChange body, MasterTenantService svc, CancellationToken ct) =>
                svc.ChangeSubscriptionAsync(id, body, ct));

            master.MapPost("/tenants/{id:int}/suspend", (int id, MasterTenantService svc, CancellationToken ct) =>
                svc.SetSuspendedAsync(id, true, ct));

            master.MapPost("/tenants/{id:int}/reactivate", (int id, MasterTenantService svc, CancellationToken ct) =>
                svc.SetSuspendedAsync(id, false, ct));

            master.MapGet("/dashboard", async (MasterDashboardService svc, CancellationToken ct) =>
                Results.Ok(await svc.BuildAsync(ct)));
        }
    }
}
