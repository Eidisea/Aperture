using Aperture.Domain.Interfaces;

namespace Aperture.Api.Services
{
    /// <summary>
    /// B1 hosted job: runs every 15 minutes across active tenants to create daily notifications for
    /// complaints near/past their SLA limit and pending retention actions due today or overdue.
    /// Waits 2 minutes on startup so initial requests and parity benchmarks stay quiet.
    /// </summary>
    public sealed class NotificationBackgroundService : BackgroundService
    {
        private static readonly TimeSpan InitialDelay = TimeSpan.FromMinutes(2);
        private static readonly TimeSpan Period = TimeSpan.FromMinutes(15);

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<NotificationBackgroundService> _logger;

        public NotificationBackgroundService(IServiceScopeFactory scopes, ILogger<NotificationBackgroundService> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(InitialDelay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            using var timer = new PeriodicTimer(Period);
            do
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    var repo = scope.ServiceProvider.GetRequiredService<IMessagingRepository>();
                    var added = await repo.GenerateDueNoticesForAllActiveTenantsAsync(stoppingToken);
                    if (added > 0)
                        _logger.LogInformation("NotificationBackgroundService created {Count} due notification(s).", added);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "NotificationBackgroundService sweep failed; will retry on next interval.");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
