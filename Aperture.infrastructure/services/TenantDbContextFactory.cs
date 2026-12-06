using Aperture.infrastructure.data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Aperture.infrastructure.services
{
    public class TenantDbContextFactory : ITenantDbContextFactory
    {
        private readonly ITenantDatabaseResolver _resolver;
        private readonly IConfiguration _configuration;
        private readonly ILoggerFactory _loggerFactory;
        private readonly IInterceptor[] _interceptors;
        private readonly IMemoryCache _cache;

        /// <param name="interceptors">The app's singletons (the API's SQL statement counter, PERF-16); the same instances every time,
        /// so EF reuses one internal service provider for every tenant context.</param>
        public TenantDbContextFactory(
            ITenantDatabaseResolver resolver,
            IConfiguration configuration,
            ILoggerFactory loggerFactory,
            IEnumerable<IInterceptor> interceptors,
            IMemoryCache cache)
        {
            _cache = cache;
            _resolver = resolver;
            _configuration = configuration;
            _loggerFactory = loggerFactory;
            _interceptors = interceptors.ToArray();
        }

        public async Task<TenantCrmDbContext> CreateAsync(int companyId)
        {
            var databaseInfo = await _resolver.GetDatabaseInfoAsync(companyId);

            var userId = _configuration[
                $"TenantCredentials:{databaseInfo.CredentialKey}:UserId"];

            var password = _configuration[
                $"TenantCredentials:{databaseInfo.CredentialKey}:Password"];

            if (string.IsNullOrWhiteSpace(userId) ||
                string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    $"Credentials not found for key '{databaseInfo.CredentialKey}'.");
            }

            var connectionString =
                $"Server={databaseInfo.ServerName};" +
                $"Database={databaseInfo.DatabaseName};" +
                $"User Id={userId};" +
                $"Password={password};" +
                $"Encrypt=True;" +
                $"TrustServerCertificate=True;" +
                $"MultipleActiveResultSets=True;" +
                // PERF-06: the pool keeps three connections open (Home runs three contexts at once), so the first screen after a
                // start or a quiet spell does not wait for new ones
                $"Min Pool Size=3;";

            // the app's logger and interceptors, so tenant statements are logged and counted like the master's (PERF-16)
            var options = new DbContextOptionsBuilder<TenantCrmDbContext>()
                .UseSqlServer(connectionString)
                .UseLoggerFactory(_loggerFactory)
                .AddInterceptors(_interceptors)
                .Options;

            return new TenantCrmDbContext(options) { CompanyId = companyId, Cache = _cache };
        }
    }
}
