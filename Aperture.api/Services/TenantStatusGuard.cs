using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Aperture.Api.Services
{
    /// <summary>
    /// LF-R6 runtime guard on /tenant/*: checks in MasterCrm whether the caller's company is still active, not suspended,
    /// and not expired. Cached per companyId for 60 seconds and immediately evicted on suspend/reactivate/subscription edit.
    /// Primed on sign-in so normal requests pay zero extra SQL round trips.
    /// </summary>
    public static class TenantStatusGuard
    {
        public const string SubscriptionEndedMessage = "This store's subscription has ended. Ask your administrator.";
        public static readonly TimeSpan CacheFor = TimeSpan.FromSeconds(60);

        public static string CacheKey(int companyId) => $"tenantstatus:{companyId}";

        public static void MarkActive(IMemoryCache cache, int companyId) =>
            cache.Set(CacheKey(companyId), true, CacheFor);

        public static void Invalidate(IMemoryCache cache, int companyId)
        {
            cache.Remove(CacheKey(companyId));
            cache.Remove(TenantDatabaseResolver.CacheKey(companyId));
        }

        public static async Task<bool> IsAllowedAsync(int companyId, MasterCrmDbContext master, IMemoryCache cache, CancellationToken ct = default)
        {
            if (cache.TryGetValue(CacheKey(companyId), out bool allowed))
                return allowed;

            var today = StoreClock.Today;
            var company = await master.Companies.AsNoTracking()
                .Where(c => c.CompanyId == companyId)
                .Select(c => new { c.IsActive, c.Status, c.SubscriptionEnd })
                .FirstOrDefaultAsync(ct);

            var ok = company != null
                && company.IsActive
                && company.Status == CompanyStatus.Active
                && company.SubscriptionEnd.Date >= today;

            cache.Set(CacheKey(companyId), ok, CacheFor);
            return ok;
        }

        public static EndpointFilterDelegate Filter(EndpointFilterFactoryContext _, EndpointFilterDelegate next) =>
            async context =>
            {
                var companyId = context.HttpContext.User.GetCompanyId();
                if (companyId == null)
                    return await next(context);

                var cache = context.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();
                var master = context.HttpContext.RequestServices.GetRequiredService<MasterCrmDbContext>();
                if (!await IsAllowedAsync(companyId.Value, master, cache, context.HttpContext.RequestAborted))
                    return Results.Problem(SubscriptionEndedMessage, statusCode: 401);

                return await next(context);
            };
    }
}
