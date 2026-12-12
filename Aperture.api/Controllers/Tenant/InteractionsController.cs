using Aperture.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-02: unified interaction log and status-change audit trail.</summary>
    [Route("tenant/interactions")]
    public sealed class InteractionsController : TenantControllerBase
    {
        private readonly InteractionService _interactions;

        public InteractionsController(InteractionService interactions) => _interactions = interactions;

        [HttpGet]
        public Task<IResult> List(
            [FromQuery] string? q, [FromQuery] string? type, [FromQuery] string? status,
            [FromQuery] int? customerId, [FromQuery] int? branchId,
            [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] bool? overdueOnly,
            [FromQuery] int? categoryId, [FromQuery] string? complaintType,
            [FromQuery] int? page, [FromQuery] int? size,
            [FromQuery] string? sortBy, [FromQuery] string? sortDir, CancellationToken ct) =>
            _interactions.ListInteractionsAsync(q, type, status, customerId, branchId, from, to, overdueOnly, categoryId, complaintType, page, size, sortBy, sortDir, User, ct);

        [HttpGet("{kind}/{id:int}/changes")]
        public Task<IResult> StatusChanges(string kind, int id) =>
            _interactions.StatusChangesAsync(kind, id, User);
    }
}
