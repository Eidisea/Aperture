using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-03: customer profiles, picker list, mobile lookup, timeline history, create/edit/deactivate/reactivate.</summary>
    [Route("tenant/customers")]
    public sealed class CustomersController : TenantControllerBase
    {
        private readonly CustomerService _customers;

        public CustomersController(CustomerService customers) => _customers = customers;

        [HttpGet]
        public Task<IResult> List(
            [FromQuery] string? q, [FromQuery] string? search, [FromQuery] string? segment,
            [FromQuery] string? status, [FromQuery] bool? includeInactive,
            [FromQuery] DateTime? addedFrom, [FromQuery] DateTime? addedTo,
            [FromQuery] DateTime? repeatFrom, [FromQuery] DateTime? repeatTo,
            [FromQuery] bool? detailsMissing, [FromQuery] int? branchId,
            [FromQuery] int? page, [FromQuery] int? size,
            [FromQuery] string? sortBy, [FromQuery] string? sortDir, CancellationToken ct) =>
            _customers.ListAsync(q, search, segment, status, includeInactive, addedFrom, addedTo, repeatFrom, repeatTo,
                detailsMissing, branchId, page, size, sortBy, sortDir, User, ct);

        [HttpGet("picks")]
        public Task<IResult> Picks(CancellationToken ct) =>
            _customers.PicksAsync(User, ct);

        [HttpGet("by-mobile/{n}")]
        public Task<IResult> ByMobile(string n) =>
            _customers.ByMobileAsync(n, User);

        [HttpGet("{id:int}/history")]
        public Task<IResult> History(int id, [FromQuery] string? kind, [FromQuery] string? q,
            [FromQuery] int? branchId, [FromQuery] int? page, [FromQuery] int? size, CancellationToken ct) =>
            _customers.HistoryAsync(id, kind, q, branchId, page, size, User, ct);

        [HttpGet("{id:int}")]
        public Task<IResult> Get(int id, CancellationToken ct) =>
            _customers.GetDetailAsync(id, User, ct);

        [HttpPost]
        public Task<IResult> Create([FromBody] CustomerSave body) =>
            _customers.SaveCustomerAsync(body, User);

        [HttpPut("{id:int}")]
        public Task<IResult> Update(int id, [FromBody] CustomerSave body) =>
            _customers.UpdateAsync(id, body, User);

        [HttpPost("{id:int}/deactivate")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> Deactivate(int id) =>
            _customers.SetActiveAsync(id, false, User);

        [HttpPost("{id:int}/reactivate")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> Reactivate(int id) =>
            _customers.SetActiveAsync(id, true, User);
    }
}
