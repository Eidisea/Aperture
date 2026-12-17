using Aperture.Api.Services;
using Aperture.Domain.Models.Interactions;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-02: customer ratings and feedback list, detail, and create.</summary>
    [Route("tenant/feedback")]
    public sealed class FeedbackController : TenantControllerBase
    {
        private readonly InteractionService _interactions;

        public FeedbackController(InteractionService interactions) => _interactions = interactions;

        [HttpGet]
        public Task<IResult> List(
            [FromQuery] string? q, [FromQuery] int? customerId,
            [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? sort,
            [FromQuery] int? branchId, [FromQuery] int? page, [FromQuery] int? size,
            [FromQuery] string? sortBy, [FromQuery] string? sortDir, CancellationToken ct) =>
            _interactions.ListFeedbackAsync(q, customerId, from, to, sort, branchId, page, size, sortBy, sortDir, User, ct);

        [HttpGet("{id:int}")]
        public Task<IResult> Get(int id) =>
            _interactions.GetFeedbackAsync(id, User);

        [HttpPost]
        public Task<IResult> Create([FromBody] FeedbackSave body) =>
            _interactions.SaveFeedbackAsync(body, User);
    }
}
