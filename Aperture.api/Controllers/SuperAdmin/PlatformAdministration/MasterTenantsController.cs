using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Master
{
    /// <summary>UC-09 / LF-R4 / LF-R6 / LF-R7: Super Admin tenant list, detail, onboarding, plan/subscription updates, suspend and reactivate.</summary>
    [ApiController]
    [Route("master/tenants")]
    [Authorize(Policy = Policies.SuperAdmin)]
    [Tags("Master")]
    public sealed class MasterTenantsController : ControllerBase
    {
        private readonly MasterTenantService _tenants;
        private readonly OnboardingService _onboarding;

        public MasterTenantsController(MasterTenantService tenants, OnboardingService onboarding)
        {
            _tenants = tenants;
            _onboarding = onboarding;
        }

        [HttpGet]
        public Task<IResult> List(
            [FromQuery] string? q, [FromQuery] string? plan, [FromQuery] string? status,
            [FromQuery] int? expiringWithinDays, [FromQuery] int? page, [FromQuery] int? size,
            [FromQuery] string? sortBy, [FromQuery] string? sortDir, CancellationToken ct) =>
            _tenants.ListTenantsAsync(q, plan, status, expiringWithinDays, page, size, sortBy, sortDir, ct);

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id, CancellationToken ct)
        {
            var detail = await _tenants.GetDetailAsync(id, ct);
            return detail == null
                ? Problem(detail: "The tenant was not found.", statusCode: StatusCodes.Status404NotFound)
                : Ok(detail);
        }

        [HttpPost]
        public Task<IResult> Onboard([FromBody] TenantOnboardRequest body, CancellationToken ct) =>
            _onboarding.OnboardModeBAsync(body, ct);

        [HttpPut("{id:int}/plan")]
        public Task<IResult> ChangePlan(int id, [FromBody] TenantPlanChange body, CancellationToken ct) =>
            _tenants.ChangePlanAsync(id, body, ct);

        [HttpPut("{id:int}/subscription")]
        public Task<IResult> ChangeSubscription(int id, [FromBody] TenantSubscriptionChange body, CancellationToken ct) =>
            _tenants.ChangeSubscriptionAsync(id, body, ct);

        [HttpPost("{id:int}/suspend")]
        public Task<IResult> Suspend(int id, CancellationToken ct) =>
            _tenants.SetSuspendedAsync(id, true, ct);

        [HttpPost("{id:int}/reactivate")]
        public Task<IResult> Reactivate(int id, CancellationToken ct) =>
            _tenants.SetSuspendedAsync(id, false, ct);
    }
}
