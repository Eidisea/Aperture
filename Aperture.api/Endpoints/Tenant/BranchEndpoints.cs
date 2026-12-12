using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Api.Services;

namespace Aperture.Api.Endpoints.Tenant
{
    /// <summary>UC-08 Branch management endpoints (Final Lab, LF-R1 / LF-R2).</summary>
    public static class BranchEndpoints
    {
        public static void MapBranchEndpoints(this RouteGroupBuilder tenant)
        {
            // Any tenant user can read active branches (for pickers); includeInactive=true is honored for AdminClient only.
            tenant.MapGet("/branches", async (string? q, bool? includeInactive, int? page, int? size,
                BranchService svc, ClaimsPrincipal u, CancellationToken ct) =>
                Results.Ok(await svc.ListAsync(u, q, includeInactive, page, size, ct)));

            // Creating and editing branches requires AdminClient on the Premium plan (403 otherwise).
            tenant.MapPost("/branches", (BranchSave body, BranchService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.CreateAsync(u, body, ct))
                .RequireAuthorization(Policies.AdminClient);

            tenant.MapPut("/branches/{id:int}", (int id, BranchSave body, BranchService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.UpdateAsync(u, id, body, ct))
                .RequireAuthorization(Policies.AdminClient);
        }
    }
}
