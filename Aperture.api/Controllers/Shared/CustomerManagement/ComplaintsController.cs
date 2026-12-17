using Aperture.Api.Services;
using Aperture.Domain.Models.Interactions;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-02: customer complaints list, detail, create, and role-gated status/resolution updates.</summary>
    [Route("tenant/complaints")]
    public sealed class ComplaintsController : TenantControllerBase
    {
        private readonly InteractionService _interactions;

        public ComplaintsController(InteractionService interactions) => _interactions = interactions;

        [HttpGet]
        public Task<IResult> List(
            [FromQuery] string? q, [FromQuery] int? customerId, [FromQuery] bool? openOnly,
            [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? sort,
            [FromQuery] int? branchId, [FromQuery] int? page, [FromQuery] int? size,
            [FromQuery] string? sortBy, [FromQuery] string? sortDir, CancellationToken ct) =>
            _interactions.ListComplaintsAsync(q, customerId, openOnly, from, to, sort, branchId, page, size, sortBy, sortDir, User, ct);

        [HttpGet("{id:int}")]
        public Task<IResult> Get(int id) =>
            _interactions.GetComplaintAsync(id, User);

        [HttpPost]
        public Task<IResult> Create([FromBody] ComplaintSave body) =>
            _interactions.SaveComplaintAsync(body, User);

        [HttpPut("{id:int}/status")]
        public Task<IResult> UpdateStatus(int id, [FromBody] StatusChange body) =>
            _interactions.UpdateComplaintStatusAsync(id, body, User);
    }
}
