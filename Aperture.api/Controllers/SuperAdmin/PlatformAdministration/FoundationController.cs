using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Master
{
    /// <summary>UC-09: legacy Super Admin direct creation of company and tenant database records.</summary>
    [ApiController]
    [Authorize(Policy = Policies.SuperAdmin)]
    [Tags("Master")]
    public sealed class FoundationController : ControllerBase
    {
        private readonly MasterTenantService _tenants;

        public FoundationController(MasterTenantService tenants) => _tenants = tenants;

        [HttpPost("companies")]
        public Task<IResult> CreateCompany([FromBody] CompanyCreateRequest body, CancellationToken ct) =>
            _tenants.CreateCompanyAsync(body, ct);

        [HttpPost("company-databases")]
        public Task<IResult> CreateCompanyDatabase([FromBody] CompanyDatabaseCreateRequest body, CancellationToken ct) =>
            _tenants.CreateCompanyDatabaseAsync(body, ct);
    }
}
