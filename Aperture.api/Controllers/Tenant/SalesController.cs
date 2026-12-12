using Aperture.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-04 / UC-12: sales by receipt, next receipt number, detail, record, and void.</summary>
    [Route("tenant/sales")]
    public sealed class SalesController : TenantControllerBase
    {
        private readonly SalesService _sales;

        public SalesController(SalesService sales) => _sales = sales;

        [HttpPost]
        public Task<IResult> Create([FromBody] SaleSave body) =>
            _sales.SaveSaleAsync(body, User);

        [HttpGet]
        public Task<IResult> List(
            [FromQuery] string? q, [FromQuery] int? customerId,
            [FromQuery] DateTime? from, [FromQuery] DateTime? to,
            [FromQuery] string? payment, [FromQuery] string? status,
            [FromQuery] int? branchId, [FromQuery] int? page, [FromQuery] int? size,
            [FromQuery] string? sortBy, [FromQuery] string? sortDir, CancellationToken ct) =>
            _sales.ListAsync(q, customerId, from, to, payment, status, branchId, page, size, sortBy, sortDir, User, ct);

        [HttpGet("next-receipt")]
        public Task<IResult> NextReceipt([FromQuery] DateTime? date) =>
            _sales.GetNextReceiptAsync(date, User);

        [HttpGet("{receiptNo}")]
        public Task<IResult> Get(string receiptNo) =>
            _sales.GetDetailAsync(receiptNo, User);

        [HttpPost("{receiptNo}/void")]
        public Task<IResult> Void(string receiptNo, [FromBody] VoidRequest body) =>
            _sales.VoidAsync(receiptNo, body, User);
    }
}
