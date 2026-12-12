using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Api.Services;

namespace Aperture.Api.Endpoints.Tenant
{
    /// <summary>UC-03 customer profiles (thin route map delegating to CustomerService).</summary>
    public static class CustomerEndpoints
    {
        public static void MapCustomerEndpoints(this RouteGroupBuilder tenant)
        {
            tenant.MapGet("/customers", (string? q, string? search, string? segment, string? status, bool? includeInactive,
                DateTime? addedFrom, DateTime? addedTo, DateTime? repeatFrom, DateTime? repeatTo, bool? detailsMissing,
                int? branchId, int? page, int? size, string? sortBy, string? sortDir,
                CustomerService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.ListAsync(q, search, segment, status, includeInactive, addedFrom, addedTo, repeatFrom, repeatTo,
                    detailsMissing, branchId, page, size, sortBy, sortDir, u, ct));

            tenant.MapGet("/customers/picks", (CustomerService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.PicksAsync(u, ct));

            tenant.MapGet("/customers/by-mobile/{n}", (string n, CustomerService svc, ClaimsPrincipal u) =>
                svc.ByMobileAsync(n, u));

            tenant.MapGet("/customers/{id:int}/history", (int id, string? kind, string? q, int? branchId, int? page, int? size,
                CustomerService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.HistoryAsync(id, kind, q, branchId, page, size, u, ct));

            tenant.MapGet("/customers/{id:int}", (int id, CustomerService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.GetDetailAsync(id, u, ct));

            tenant.MapPost("/customers", (CustomerSave body, CustomerService svc, ClaimsPrincipal u) =>
                svc.SaveCustomerAsync(body, u));

            tenant.MapPut("/customers/{id:int}", (int id, CustomerSave body, CustomerService svc, ClaimsPrincipal u) =>
                svc.UpdateAsync(id, body, u));

            tenant.MapPost("/customers/{id:int}/deactivate", (int id, CustomerService svc, ClaimsPrincipal u) =>
                svc.SetActiveAsync(id, false, u)).RequireAuthorization(Policies.ManagerOrAdmin);

            tenant.MapPost("/customers/{id:int}/reactivate", (int id, CustomerService svc, ClaimsPrincipal u) =>
                svc.SetActiveAsync(id, true, u)).RequireAuthorization(Policies.ManagerOrAdmin);
        }
    }
}
