using Aperture.Api.Services;
using Aperture.Domain.Models.Interactions;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-02 / UC-12: customer inquiries list, Kanban board, detail, create, and status transitions.</summary>
    [Route("tenant/inquiries")]
    public sealed class InquiriesController : TenantControllerBase
    {
        private readonly InteractionService _interactions;

        public InquiriesController(InteractionService interactions) => _interactions = interactions;

        [HttpGet]
        public Task<IResult> List(
            [FromQuery] string? q, [FromQuery] int? customerId, [FromQuery] string? status,
            [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? branchId,
            [FromQuery] int? page, [FromQuery] int? size, [FromQuery] string? sortBy, [FromQuery] string? sortDir,
            CancellationToken ct) =>
            _interactions.ListInquiriesAsync(q, customerId, status, from, to, branchId, page, size, sortBy, sortDir, User, ct);

        [HttpGet("board")]
        public Task<IResult> Board(
            [FromQuery] int? branchId, [FromQuery] DateTime? from, [FromQuery] DateTime? to,
            [FromQuery] string? q, [FromQuery] int? limit, CancellationToken ct) =>
            _interactions.BoardAsync(branchId, from, to, q, limit, User, ct);

        [HttpGet("{id:int}")]
        public Task<IResult> Get(int id) =>
            _interactions.GetInquiryAsync(id, User);

        [HttpPost]
        public Task<IResult> Create([FromBody] InquirySave body) =>
            _interactions.SaveInquiryAsync(body, User);

        [HttpPut("{id:int}/status")]
        public Task<IResult> UpdateStatus(int id, [FromBody] StatusChange body) =>
            _interactions.UpdateInquiryStatusAsync(id, body, User);
    }
}
