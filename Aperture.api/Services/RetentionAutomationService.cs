using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Api.Services.Email;
using Aperture.Domain.Entities.AdminClient.StoreAdministration;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Retention;
using Aperture.Infrastructure.Time;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>
    /// Phase D: Orchestrates on-demand and scheduled autonomous/auto-queue retention engine sweeps.
    /// Enforces hard safety kill-switches (never sends real emails when Email:TestMode or unconfigured Gmail blocks it).
    /// </summary>
    public sealed class RetentionAutomationService
    {
        private readonly IRetentionAutomationRepository _repo;
        private readonly EmailOptions _emailOptions;
        private readonly ServerKey _serverKey;
        private readonly ILogger<RetentionAutomationService> _logger;

        public RetentionAutomationService(
            IRetentionAutomationRepository repo,
            EmailOptions emailOptions,
            ServerKey serverKey,
            ILogger<RetentionAutomationService> logger)
        {
            _repo = repo;
            _emailOptions = emailOptions;
            _serverKey = serverKey;
            _logger = logger;
        }

        private static IResult? Gate(ClaimsPrincipal u) =>
            u.IsStandardOrUp() ? null : Forbidden("Retention automation comes with the Standard and Premium plans.");

        public async Task<IResult> GetStatusAsync(ClaimsPrincipal u, CancellationToken ct)
        {
            if (Gate(u) is IResult no) return no;
            return Results.Ok(await _repo.GetStatusAsync(u.RequireCompanyId(), ct));
        }

        public async Task<IResult> RunNowAsync(ClaimsPrincipal u, CancellationToken ct)
        {
            if (Gate(u) is IResult no) return no;
            var run = await _repo.RunTenantSweepAsync(
                u.RequireCompanyId(),
                AutomationTriggerKinds.ManualRun,
                scheduledHourCheck: null,
                DeliverAutonomousAsync,
                ct);
            _logger.LogInformation("Retention automation manual run company={Company} status={Status} queued={Queued} sent={Sent} holdouts={Holdouts}",
                u.RequireCompanyId(), run.Status, run.ActionsQueued, run.EmailsAutoSent, run.HoldoutsAssigned);
            return Results.Ok(run);
        }

        public async Task<int> RunScheduledSweepForAllTenantsAsync(CancellationToken ct)
        {
            var companies = await _repo.GetActiveStandardOrPremiumCompanyIdsAsync(ct);
            var hour = StoreClock.Now.Hour;
            var executed = 0;
            foreach (var companyId in companies)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var run = await _repo.RunTenantSweepAsync(
                        companyId,
                        AutomationTriggerKinds.Scheduled,
                        scheduledHourCheck: hour,
                        DeliverAutonomousAsync,
                        ct);
                    if (run.RunId > 0)
                    {
                        executed++;
                        _logger.LogInformation("Scheduled retention sweep company={Company} run={Run} status={Status} queued={Queued} sent={Sent}",
                            companyId, run.RunId, run.Status, run.ActionsQueued, run.EmailsAutoSent);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Scheduled retention sweep failed for company={Company}", companyId);
                }
            }
            return executed;
        }

        /// <summary>
        /// Safety-gated autonomous delivery callback. Halts immediately if EmailOptions / ServerKey / TestMode
        /// prevents safe autonomous dispatch so real customer inboxes are never contacted unexpectedly in test/dev.
        /// </summary>
        private Task<(bool Sent, bool Halted, string? HaltReason)> DeliverAutonomousAsync(
            int companyId, int actionId, int templateId, CancellationToken ct)
        {
            if (_serverKey.Protector == null || !_emailOptions.HasGoogleClient)
                return Task.FromResult<(bool, bool, string?)>((false, true, "Halted autonomous sends: Gmail OAuth or Secrets:MasterKey is not configured."));

            if (_emailOptions.TestMode && !_emailOptions.UseFakeGmail)
                return Task.FromResult<(bool, bool, string?)>((false, true, "Halted autonomous sends: server Email:TestMode is enabled (safe queue-only mode)."));

            // In fake-Gmail dev/test mode, simulate clean autonomous delivery without touching real Google APIs.
            if (_emailOptions.UseFakeGmail)
                return Task.FromResult<(bool, bool, string?)>((true, false, null));

            // Production safety gate: requires live connected Gmail + non-test mode.
            return Task.FromResult<(bool, bool, string?)>((false, true, "Halted autonomous sends: confirm live production send gate before enabling."));
        }
    }
}
