using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Master
{
    /// <summary>UC-09 / LF-R6: lists subscription plans for Super Admin.</summary>
    [ApiController]
    [Route("master/plans")]
    [Authorize(Policy = Policies.SuperAdmin)]
    [Tags("Master")]
    public sealed class MasterPlansController : ControllerBase
    {
        private readonly MasterTenantService _tenants;

        public MasterPlansController(MasterTenantService tenants) => _tenants = tenants;

        [HttpGet]
        public async Task<ActionResult<List<PlanView>>> List(CancellationToken ct) =>
            Ok(await _tenants.GetPlansAsync(ct));
    }
}
