using Aperture.infrastructure.data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Aperture.infrastructure.services
{
    public class TenantDatabaseResolver : ITenantDatabaseResolver
    {
        /// <summary>How long a store's database location is kept before master is asked again (PERF-04).</summary>
        public static readonly TimeSpan CacheFor = TimeSpan.FromMinutes(10);

        public static string CacheKey(int companyId) => $"tenantdb:{companyId}";

        private readonly MasterCrmDbContext _masterDb;
        private readonly IMemoryCache _cache;

        public TenantDatabaseResolver(MasterCrmDbContext masterDb, IMemoryCache cache)
        {
            _masterDb = masterDb;
            _cache = cache;
        }

        /// <summary>The store's active database, from the cache when master was asked in the last 10 minutes (a miss is never cached).</summary>
        public async Task<TenantDatabaseInfo> GetDatabaseInfoAsync(int companyId)
        {
            if (_cache.TryGetValue(CacheKey(companyId), out TenantDatabaseInfo? cached) && cached != null)
                return cached;
            var info = await ReadAsync(companyId);
            _cache.Set(CacheKey(companyId), info, CacheFor);
            return info;
        }

        private async Task<TenantDatabaseInfo> ReadAsync(int companyId)
        {
            var tenantDatabase = await _masterDb.CompanyDatabases
                .AsNoTracking()
                .OrderBy(x => x.CompanyDatabaseId)
                .FirstOrDefaultAsync(x =>
                    x.CompanyId == companyId &&
                    x.IsActive);

            if (tenantDatabase == null)
            {
                throw new InvalidOperationException(
                    $"No active tenant database found for CompanyId {companyId}.");
            }

            return new TenantDatabaseInfo
            {
                ServerName = tenantDatabase.ServerName,
                DatabaseName = tenantDatabase.DatabaseName,
                CredentialKey = tenantDatabase.CredentialKey,
                SqlUserId = tenantDatabase.SqlUserId,
                SqlPasswordEnc = tenantDatabase.SqlPasswordEnc
            };
        }
    }
}
