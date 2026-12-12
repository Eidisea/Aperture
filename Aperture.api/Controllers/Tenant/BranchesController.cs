using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-08 / LF-R1 / LF-R2: multi-branch CRUD for Premium stores.</summary>
    [Route("tenant/branches")]
    public sealed class BranchesController : TenantControllerBase
    {
        private readonly BranchService _branches;

        public BranchesController(BranchService branches) => _branches = branches;

        [HttpGet]
        public async Task<ActionResult<Paged<BranchView>>> List(
            [FromQuery] string? q, [FromQuery] bool? includeInactive, [FromQuery] int? page, [FromQuery] int? size,
            CancellationToken ct) =>
            Ok(await _branches.ListAsync(User, q, includeInactive, page, size, ct));

        [HttpPost]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> Create([FromBody] BranchSave body, CancellationToken ct) =>
            _branches.CreateAsync(User, body, ct);

        [HttpPut("{id:int}")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> Update(int id, [FromBody] BranchSave body, CancellationToken ct) =>
            _branches.UpdateAsync(User, id, body, ct);
    }
}
