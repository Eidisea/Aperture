using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.AdminClient.StoreAdministration
{
    /// <summary>Phase D: Autonomous & semi-autonomous retention engine status and on-demand sweep endpoints.</summary>
    [Route("tenant/retention/automation")]
    [Authorize(Policy = Policies.ManagerOrAdmin)]
    public sealed class RetentionAutomationController : Aperture.Api.Controllers.Tenant.TenantControllerBase
    {
        private readonly RetentionAutomationService _automation;

        public RetentionAutomationController(RetentionAutomationService automation) => _automation = automation;

        [HttpGet]
        public Task<IResult> Status(CancellationToken ct) => _automation.GetStatusAsync(User, ct);

        [HttpPost("run-now")]
        public Task<IResult> RunNow(CancellationToken ct) => _automation.RunNowAsync(User, ct);
    }
}
