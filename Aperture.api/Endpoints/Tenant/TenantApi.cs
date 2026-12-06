using System.Security.Claims;
using Aperture.api.Auth;
using Aperture.infrastructure.data;
using Aperture.infrastructure.services;

namespace Aperture.api.Endpoints.Tenant
{
    /// <summary>One page of a list: the rows of this page and the total number of matching rows.</summary>
    public sealed record Paged<T>(IReadOnlyList<T> Items, int Total);

    /// <summary>Who is acting, taken from the token (never from the request body or URL).</summary>
    public sealed record Actor(string UserId, string Name, int BranchId, string Role);

    /// <summary>Shared helpers for every /tenant endpoint.</summary>
    public static class TenantApi
    {
        /// <summary>Opens the caller's OWN tenant database: the company comes from the JWT.</summary>
        public static Task<TenantCrmDbContext> OpenAsync(this ITenantDbContextFactory factory, ClaimsPrincipal user) =>
            factory.CreateAsync(user.RequireCompanyId());

        public static Actor Actor(this ClaimsPrincipal user) =>
            new(user.GetUserId(), user.GetFullName(), user.GetBranchId(), user.GetRole());

        public static IResult BadRequest(string message) => Results.Problem(message, statusCode: 400);
        public static IResult Conflict(string message) => Results.Problem(message, statusCode: 409);
        public static IResult Forbidden(string message) => Results.Problem(message, statusCode: 403);
        public static IResult NotFound(string what) => Results.Problem($"{what} was not found.", statusCode: 404);

        public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        public const int DefaultPageSize = 25;
        public const int MaxPageSize = 100;

        /// <summary>
        /// List contract (UI Guide): every list endpoint takes q, page and size and returns
        /// { items, total }. Page starts at 1; size defaults to 25 and never exceeds 100.
        /// </summary>
        public static async Task<Paged<T>> ToPagedAsync<T>(this IQueryable<T> query, int? page, int? size, CancellationToken ct = default)
        {
            var s = Math.Clamp(size ?? DefaultPageSize, 1, MaxPageSize);
            var p = Math.Max(page ?? 1, 1);
            var total = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(query, ct);
            var items = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
                query.Skip((p - 1) * s).Take(s), ct);
            return new Paged<T>(items, total);
        }

        /// <summary>
        /// The same page and total, with the COUNT and the page read at the same time on two contexts over the same filters
        /// (PERF-04 follow-up: one round trip instead of two on the customer list). Both queries must be built the same way.
        /// </summary>
        public static async Task<Paged<T>> ToPagedAsync<T>(IQueryable<T> countQuery, IQueryable<T> pageQuery, int? page, int? size,
            CancellationToken ct = default)
        {
            var s = Math.Clamp(size ?? DefaultPageSize, 1, MaxPageSize);
            var p = Math.Max(page ?? 1, 1);
            var total = Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(countQuery, ct);
            var items = Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(pageQuery.Skip((p - 1) * s).Take(s), ct);
            await Task.WhenAll(total, items);
            return new Paged<T>(items.Result, total.Result);
        }

        /// <summary>Only the rows of one page (no COUNT), for callers that get the total another way (PERF-05).</summary>
        public static Task<List<T>> ToPageItemsAsync<T>(this IQueryable<T> query, int? page, int? size, CancellationToken ct = default)
        {
            var s = Math.Clamp(size ?? DefaultPageSize, 1, MaxPageSize);
            var p = Math.Max(page ?? 1, 1);
            return Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(query.Skip((p - 1) * s).Take(s), ct);
        }

        /// <summary>Same contract for rows already in memory (small lists, e.g. users).</summary>
        public static Paged<T> ToPaged<T>(this IEnumerable<T> rows, int? page, int? size)
        {
            var s = Math.Clamp(size ?? DefaultPageSize, 1, MaxPageSize);
            var p = Math.Max(page ?? 1, 1);
            var list = rows as IList<T> ?? rows.ToList();
            return new Paged<T>(list.Skip((p - 1) * s).Take(s).ToList(), list.Count);
        }

        /// <summary>Registers every First Lab tenant endpoint under /tenant (company from the token).</summary>
        public static void MapTenantEndpoints(this IEndpointRouteBuilder app)
        {
            var tenant = app.MapGroup("/tenant").RequireAuthorization(Policies.TenantUser);

            tenant.MapStoreListEndpoints();
            tenant.MapCustomerEndpoints();
            tenant.MapInteractionEndpoints();
            tenant.MapSalesEndpoints();
            tenant.MapStockEndpoints();
            tenant.MapFollowUpEndpoints();
            Services.HomeService.MapHomeEndpoints(tenant);   // Home in one request (revision task 4.4)
            tenant.MapRiskEndpoints();
            tenant.MapRetentionEndpoints();
            tenant.MapEmailEndpoints();   // phase 8: retention offers by email
            tenant.MapBiEndpoints();
            tenant.MapSettingsEndpoints();
            tenant.MapUserEndpoints();
            tenant.MapReportEndpoints();
            tenant.MapSyncEndpoints();   // Revisions R1: uploads what the counter saved offline
        }
    }
}
