using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Api.Endpoints.Tenant
{
    /// <summary>One page of a list: the rows of this page and the total number of matching rows.</summary>
    public sealed record Paged<T>(IReadOnlyList<T> Items, int Total);

    /// <summary>Standard list query parameters shared across /tenant and /master list endpoints.</summary>
    public sealed record ListQuery(
        string? Q = null, int? Page = null, int? Size = null,
        string? SortBy = null, string? SortDir = null,
        int? BranchId = null, DateTime? From = null, DateTime? To = null);

    /// <summary>Validated sort selection: Key is null when the caller omitted sortBy (keep endpoint default order).</summary>
    public sealed record SortRequest(string? Key, bool Descending);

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

        /// <summary>
        /// Resolves the effective branch filter for a branch-scoped request (LF-R1):
        /// - AdminClient: null (all branches) when omitted, or requestedBranchId after verifying it exists (400 if unknown).
        /// - Manager / Staff: locked to their own BranchId; passing a different branchId returns 403 Forbidden.
        /// Adds zero SQL queries on the common default path (omitted branchId or own branch).
        /// </summary>
        public static async Task<(int? BranchId, IResult? Error)> ResolveBranchScopeAsync(
            TenantCrmDbContext db, ClaimsPrincipal u, int? requestedBranchId, CancellationToken ct = default)
        {
            if (!u.IsInRole(AppRoles.AdminClient))
            {
                var own = u.GetBranchId();
                if (requestedBranchId != null && requestedBranchId.Value != own)
                    return (null, Forbidden("You can only view records for your own branch."));
                return (own, null);
            }
            if (requestedBranchId == null) return (null, null);
            if (requestedBranchId.Value <= 0 || !await db.Branches.AsNoTracking().AnyAsync(b => b.BranchId == requestedBranchId.Value, ct))
                return (null, FieldError("branchId", "The selected branch was not found."));
            return (requestedBranchId.Value, null);
        }

        /// <summary>Human-readable branch label for Home and PDF headers ("All branches" when unscoped).</summary>
        public static async Task<string> ResolveBranchNameAsync(TenantCrmDbContext db, int? branchId, CancellationToken ct = default)
        {
            if (branchId == null) return "All branches";
            return await db.Branches.AsNoTracking()
                .Where(b => b.BranchId == branchId.Value)
                .Select(b => b.BranchName)
                .FirstOrDefaultAsync(ct) ?? $"Branch {branchId.Value}";
        }

        public static IResult BadRequest(string message) => Results.Problem(message, statusCode: 400);
        public static IResult Conflict(string message) => Results.Problem(message, statusCode: 409);
        public static IResult Forbidden(string message) => Results.Problem(message, statusCode: 403);
        public static IResult NotFound(string what) => Results.Problem($"{what} was not found.", statusCode: 404);

        /// <summary>ProblemDetails with both detail, errors[field], and legacy field extension.</summary>
        public static IResult FieldError(string field, string message, int status = 400, Dictionary<string, object?>? extra = null)
        {
            var ext = new Dictionary<string, object?>
            {
                ["field"] = field,
                ["errors"] = new Dictionary<string, string[]> { [field] = new[] { message } }
            };
            if (extra != null)
                foreach (var kv in extra) ext[kv.Key] = kv.Value;
            return Results.Problem(message, statusCode: status, extensions: ext);
        }

        /// <summary>ProblemDetails carrying multiple field errors beside detail.</summary>
        public static IResult ValidationErrors(Dictionary<string, string[]> errors, string? detail = null, int status = 400)
        {
            var first = errors.FirstOrDefault();
            var message = detail ?? (first.Value is { Length: > 0 } ? first.Value[0] : "One or more fields are invalid.");
            var ext = new Dictionary<string, object?> { ["errors"] = errors };
            if (!string.IsNullOrEmpty(first.Key)) ext["field"] = first.Key;
            return Results.Problem(message, statusCode: status, extensions: ext);
        }

        public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        public const int DefaultPageSize = 25;
        public const int MaxPageSize = 100;

        /// <summary>
        /// Validates sortBy and sortDir against a per-endpoint whitelist. When sortBy is omitted, Key is null so the
        /// endpoint keeps its exact default ordering; an unknown sortBy returns 400 with errors.sortBy.
        /// </summary>
        public static bool TryParseSort(string? sortBy, string? sortDir, IReadOnlyCollection<string> allowed,
            bool defaultDesc, out SortRequest sort, out IResult? error)
        {
            var key = Clean(sortBy);
            var dir = Clean(sortDir);
            if (dir != null && !dir.Equals("asc", StringComparison.OrdinalIgnoreCase) && !dir.Equals("desc", StringComparison.OrdinalIgnoreCase))
            {
                sort = new SortRequest(null, defaultDesc);
                error = FieldError("sortDir", "sortDir must be 'asc' or 'desc'.");
                return false;
            }
            if (key != null)
            {
                var matched = allowed.FirstOrDefault(a => a.Equals(key, StringComparison.OrdinalIgnoreCase));
                if (matched == null)
                {
                    sort = new SortRequest(null, defaultDesc);
                    error = FieldError("sortBy", $"Unknown sort field '{key}'. Allowed: {string.Join(", ", allowed)}.");
                    return false;
                }
                var desc = dir != null ? dir.Equals("desc", StringComparison.OrdinalIgnoreCase) : false;
                sort = new SortRequest(matched, desc);
                error = null;
                return true;
            }
            var defaultDirection = dir != null ? dir.Equals("desc", StringComparison.OrdinalIgnoreCase) : defaultDesc;
            sort = new SortRequest(null, defaultDirection);
            error = null;
            return true;
        }

        /// <summary>Shared date range parser (days default, e.g. operational report last 30 days).</summary>
        public static (DateTime Start, DateTime End, IResult? Error) DateRange(DateTime? from, DateTime? to, int defaultDays = 30)
        {
            var end = (to ?? StoreClock.Today).Date;
            var start = (from ?? end.AddDays(-defaultDays)).Date;
            return start > end ? (start, end, BadRequest("The start date must be on or before the end date.")) : (start, end, null);
        }

        /// <summary>Shared date range parser (months default, e.g. BI dashboard &amp; BI report last 12 months).</summary>
        public static (DateTime Start, DateTime End, IResult? Error) DateRangeMonths(DateTime? from, DateTime? to, int defaultMonths = 12)
        {
            var end = (to ?? StoreClock.Today).Date;
            var start = (from ?? end.AddMonths(-defaultMonths).AddDays(1)).Date;
            return start > end ? (start, end, BadRequest("The start date must be on or before the end date.")) : (start, end, null);
        }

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
            var tenant = app.MapGroup("/tenant")
                .RequireAuthorization(Policies.TenantUser)
                .AddEndpointFilterFactory(Services.TenantStatusGuard.Filter);

            tenant.MapStoreListEndpoints();
            tenant.MapBranchEndpoints();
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
