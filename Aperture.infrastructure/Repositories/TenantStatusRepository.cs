using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Aperture.Infrastructure.Repositories
{
    /// <summary>
    /// LF-R6 runtime guard store: checks in MasterCrm whether a company is active, not suspended, and not expired.
    /// Cached per companyId for 60 seconds and evicted on suspend/reactivate/subscription/database edit.
    /// </summary>
    public sealed class TenantStatusRepository : ITenantStatusRepository
    {
        public static readonly TimeSpan CacheFor = TimeSpan.FromSeconds(60);

        private readonly MasterCrmDbContext _master;
        private readonly IMemoryCache _cache;

        public TenantStatusRepository(MasterCrmDbContext master, IMemoryCache cache)
        {
            _master = master;
            _cache = cache;
        }

        public static string CacheKey(int companyId) => $"tenantstatus:{companyId}";

        public void MarkActive(int companyId) =>
            _cache.Set(CacheKey(companyId), true, CacheFor);

        public void Invalidate(int companyId)
        {
            _cache.Remove(CacheKey(companyId));
            _cache.Remove(TenantDatabaseResolver.CacheKey(companyId));
        }

        public async Task<bool> IsAllowedAsync(int companyId, CancellationToken ct = default)
        {
            if (_cache.TryGetValue(CacheKey(companyId), out bool allowed))
                return allowed;

            var today = StoreClock.Today;
            var company = await _master.Companies.AsNoTracking()
                .Where(c => c.CompanyId == companyId)
                .Select(c => new { c.IsActive, c.Status, c.SubscriptionEnd })
                .FirstOrDefaultAsync(ct);

            var ok = company != null
                && company.IsActive
                && company.Status == CompanyStatus.Active
                && company.SubscriptionEnd.Date >= today;

            _cache.Set(CacheKey(companyId), ok, CacheFor);
            return ok;
        }
    }
}
