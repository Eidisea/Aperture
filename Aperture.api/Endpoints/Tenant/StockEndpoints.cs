using System.Security.Claims;
using Aperture.Api.Services;

namespace Aperture.Api.Endpoints.Tenant
{
    /// <summary>UC-12 customer-facing availability and waitlist (thin route map delegating to StockService).</summary>
    public static class StockEndpoints
    {
        public static void MapStockEndpoints(this RouteGroupBuilder tenant)
        {
            tenant.MapGet("/availability", (string? q, string? search, string? availability, int? productId, bool? includeServices,
                int? branchId, int? page, int? size, string? sortBy, string? sortDir,
                StockService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.AvailabilityAsync(q, search, availability, productId, includeServices, branchId, page, size, sortBy, sortDir, u, ct));

            tenant.MapGet("/items/{id:int}/waitlist", (int id, string? q, string? status, int? branchId, int? page, int? size,
                StockService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.WaitlistAsync(id, q, status, branchId, page, size, u, ct));

            tenant.MapPost("/waitlist/{inquiryId:int}/status", (int inquiryId, WaitlistChange body, StockService svc, ClaimsPrincipal u) =>
                svc.UpdateWaitlistStatusAsync(inquiryId, body, u));

            tenant.MapPost("/stock-count", (StockCount body, StockService svc, ClaimsPrincipal u) =>
                svc.RecordStockCountAsync(body, u));

            tenant.MapGet("/items/{id:int}", (int id, StockService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.GetItemAsync(id, u, ct));

            tenant.MapGet("/items/{id:int}/history", (int id, int? page, int? size, StockService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.ItemHistoryAsync(id, page, size, u, ct));

            tenant.MapPost("/items", (ItemSave body, StockService svc, ClaimsPrincipal u) =>
                svc.CreateItemAsync(body, u));
        }
    }
}
