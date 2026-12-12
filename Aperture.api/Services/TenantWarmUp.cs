using System.Collections.Concurrent;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Api.Services
{
    /// <summary>
    /// PERF-06: the first screen after an API start waited for new SQL connections. A new connection to the hosted database costs
    /// about 1.3 s (TCP, TLS and the login, four or five round trips), SqlClient opens a pool's connections one at a time, and Home
    /// uses three contexts at once, so its third context waited for the third new connection (5.1 s cold against 0.9 s warm).
    /// This opens a store's pool ahead of its first screen: one context reads the store settings (which also fills the settings
    /// cache, builds the tenant model and the resolver's cache entry), and the pool then fills itself to its Min Pool Size in the
    /// background. It runs at start-up for the stores used in the last 14 days (at most five), because the sign-in screen gives it
    /// time there (from an API start the pools are open in roughly 10 to 15 s on the hosted database), and after each sign-in for a
    /// store not warmed in the last 10 minutes.
    /// Its own scope and context; the request's execution context does not flow in, so its statements are not counted against
    /// the sign-in request. A failure is logged and ignored: the first screen then connects as before.
    /// </summary>
    public static class TenantWarmUp
    {
        private static readonly TimeSpan Every = TimeSpan.FromMinutes(10);
        private static readonly ConcurrentDictionary<int, DateTime> Last = new();

        /// <summary>After a sign-in: warms the store in the background unless it was warmed in the last 10 minutes.</summary>
        public static void Start(IServiceScopeFactory scopes, int companyId)
        {
            using (ExecutionContext.SuppressFlow())
                _ = WarmAsync(scopes, companyId);
        }

        /// <summary>At start-up, after the API listens: warms the stores whose users signed in during the last 14 days, at most five.</summary>
        public static async Task AtStartAsync(IServiceProvider services)
        {
            var scopes = services.GetRequiredService<IServiceScopeFactory>();
            try
            {
                List<int> stores;
                await using (var scope = scopes.CreateAsyncScope())
                {
                    var master = scope.ServiceProvider.GetRequiredService<MasterCrmDbContext>();
                    var since = DateTime.UtcNow.AddDays(-14);
                    stores = await master.Users
                        .Where(u => u.CompanyId != null && u.IsActive && u.LastSignInAt >= since)
                        .GroupBy(u => u.CompanyId!.Value)
                        .Select(g => new { CompanyId = g.Key, Last = g.Max(u => u.LastSignInAt) })
                        .OrderByDescending(x => x.Last)
                        .Take(5)
                        .Select(x => x.CompanyId)
                        .ToListAsync();
                    // the stores' database locations one after another on this scope's master connection (in parallel, each
                    // lookup would wait for a new master connection); they stay in the resolver's cache for the warm-ups below
                    var resolver = scope.ServiceProvider.GetRequiredService<ITenantDatabaseResolver>();
                    foreach (var id in stores) await resolver.GetDatabaseInfoAsync(id);
                }
                await Task.WhenAll(stores.Select(id => WarmAsync(scopes, id)));
            }
            catch (Exception e)
            {
                services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(TenantWarmUp).FullName!)
                    .LogWarning(e, "Warming the store databases at start-up failed");
            }
        }

        private static async Task WarmAsync(IServiceScopeFactory scopes, int companyId)
        {
            var now = DateTime.UtcNow;
            if (Last.TryGetValue(companyId, out var at) && now - at < Every) return;
            Last[companyId] = now;
            await Task.Yield();
            await using var scope = scopes.CreateAsyncScope();
            try
            {
                var factory = scope.ServiceProvider.GetRequiredService<ITenantDbContextFactory>();
                await using var db = await factory.CreateAsync(companyId);
                await Aperture.Infrastructure.Repositories.RepoHelpers.GetSettingsAsync(db);
                await db.Database.OpenConnectionAsync();   // a no-op when the settings came from the cache and the read opened nothing
            }
            catch (Exception e)
            {
                Last.TryRemove(companyId, out _);
                scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(TenantWarmUp).FullName!)
                    .LogWarning(e, "Warming the database of company {CompanyId} failed", companyId);
            }
        }
    }
}
