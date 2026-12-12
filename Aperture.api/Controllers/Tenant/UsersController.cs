using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-01 / UC-08: store user directory, create, edit, username suggestion, disable/enable.</summary>
    [Route("tenant/users")]
    [Authorize(Policy = Policies.AdminClient)]
    public sealed class UsersController : TenantControllerBase
    {
        private readonly UserService _users;

        public UsersController(UserService users) => _users = users;

        [HttpGet]
        public Task<IResult> List(
            [FromQuery] string? q, [FromQuery] string? role, [FromQuery] int? branchId,
            [FromQuery] int? page, [FromQuery] int? size,
            [FromQuery] string? sortBy, [FromQuery] string? sortDir, CancellationToken ct) =>
            _users.ListAsync(q, role, branchId, page, size, sortBy, sortDir, User, ct);

        [HttpPost]
        public Task<IResult> Create([FromBody] UserCreate body, CancellationToken ct) =>
            _users.CreateAsync(body, User, ct);

        [HttpPut("{id}")]
        public Task<IResult> Update(string id, [FromBody] UserUpdate body, CancellationToken ct) =>
            _users.UpdateAsync(id, body, User, ct);

        [HttpGet("suggest-username")]
        public async Task<IActionResult> SuggestUsername([FromQuery] string fullName) =>
            Ok(new { username = await _users.SuggestUsernameAsync(fullName) });

        [HttpPost("{id}/disable")]
        public Task<IResult> Disable(string id) =>
            _users.SetActiveAsync(id, false, User);

        [HttpPost("{id}/enable")]
        public Task<IResult> Enable(string id) =>
            _users.SetActiveAsync(id, true, User);
    }
}
