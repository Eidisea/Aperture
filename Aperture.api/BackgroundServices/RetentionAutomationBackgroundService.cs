using Aperture.Api.Services;

namespace Aperture.Api.BackgroundServices
{
    /// <summary>
    /// Phase D hosted worker: checks once per hour across active Standard/Premium tenants with
    /// AutoRetentionEnabled = true, executing each tenant's daily sweep at its configured AutoRetentionRunHour (UTC+08:00).
    /// Waits 3 minutes after API startup so cold-start and parity checks remain quiet.
    /// </summary>
    public sealed class RetentionAutomationBackgroundService : BackgroundService
    {
        private static readonly TimeSpan InitialDelay = TimeSpan.FromMinutes(3);
        private static readonly TimeSpan Period = TimeSpan.FromMinutes(30);

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<RetentionAutomationBackgroundService> _logger;

        public RetentionAutomationBackgroundService(
            IServiceScopeFactory scopes,
            ILogger<RetentionAutomationBackgroundService> logger)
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
                    var service = scope.ServiceProvider.GetRequiredService<RetentionAutomationService>();
                    var runs = await service.RunScheduledSweepForAllTenantsAsync(stoppingToken);
                    if (runs > 0)
                        _logger.LogInformation("RetentionAutomationBackgroundService completed {Runs} tenant sweep(s).", runs);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "RetentionAutomationBackgroundService sweep failed; will retry on next tick.");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
