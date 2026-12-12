using Aperture.Infrastructure.Security;
using Aperture.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Aperture.Infrastructure.Tenancy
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

            string? userId = null;
            string? password = null;

            // LF-R7 / SEC-06: prefer encrypted credentials stored in MasterCrm.dbo.CompanyDatabases.
            if (!string.IsNullOrWhiteSpace(databaseInfo.SqlUserId) &&
                !string.IsNullOrWhiteSpace(databaseInfo.SqlPasswordEnc))
            {
                var protector = SecretProtector.FromBase64(_configuration[SecretProtector.ConfigKey])
                    ?? throw new InvalidOperationException(
                        $"Cannot decrypt tenant credentials for CompanyId {companyId}: {SecretProtector.ConfigKey} is missing or invalid.");
                userId = databaseInfo.SqlUserId;
                password = protector.Unprotect(databaseInfo.SqlPasswordEnc);
            }
            else if (!string.IsNullOrWhiteSpace(databaseInfo.CredentialKey))
            {
                // Fallback to configuration TenantCredentials:{key} so existing runs work before Move-SecretsToUserSecrets.
                userId = _configuration[$"TenantCredentials:{databaseInfo.CredentialKey}:UserId"];
                password = _configuration[$"TenantCredentials:{databaseInfo.CredentialKey}:Password"];
            }

            if (string.IsNullOrWhiteSpace(userId) ||
                string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    $"Credentials not found for CompanyId {companyId} (key '{databaseInfo.CredentialKey}').");
            }

            var connectionString =
                $"Server={databaseInfo.ServerName};" +
                $"Database={databaseInfo.DatabaseName};" +
                $"User Id={userId};" +
                $"Password={password};" +
                $"Encrypt=True;" +
                $"TrustServerCertificate=False;" +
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
