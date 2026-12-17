using Aperture.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-12: item availability, waitlists, stock counts, and item detail/history/create.</summary>
    [Route("tenant")]
    public sealed class StockController : TenantControllerBase
    {
        private readonly StockService _stock;

        public StockController(StockService stock) => _stock = stock;

        [HttpGet("availability")]
        public Task<IResult> Availability(
            [FromQuery] string? q, [FromQuery] string? search, [FromQuery] string? availability,
            [FromQuery] int? productId, [FromQuery] bool? includeServices, [FromQuery] int? branchId,
            [FromQuery] int? page, [FromQuery] int? size, [FromQuery] string? sortBy, [FromQuery] string? sortDir,
            CancellationToken ct) =>
            _stock.AvailabilityAsync(q, search, availability, productId, includeServices, branchId, page, size, sortBy, sortDir, User, ct);

        [HttpGet("items/{id:int}/waitlist")]
        public Task<IResult> Waitlist(int id, [FromQuery] string? q, [FromQuery] string? status,
            [FromQuery] int? branchId, [FromQuery] int? page, [FromQuery] int? size, CancellationToken ct) =>
            _stock.WaitlistAsync(id, q, status, branchId, page, size, User, ct);

        [HttpPost("waitlist/{inquiryId:int}/status")]
        public Task<IResult> UpdateWaitlistStatus(int inquiryId, [FromBody] WaitlistChange body) =>
            _stock.UpdateWaitlistStatusAsync(inquiryId, body, User);

        [HttpPost("stock-count")]
        public Task<IResult> RecordStockCount([FromBody] StockCount body) =>
            _stock.RecordStockCountAsync(body, User);

        /// <summary>Request stock: opens (or updates) the item's On order request for the user's branch.</summary>
        [HttpPost("items/{id:int}/restock")]
        public Task<IResult> RequestRestock(int id, [FromBody] RestockRequestBody body) => _stock.RequestRestockAsync(id, body, User);

        [HttpPost("items/{id:int}/restock/cancel")]
        public Task<IResult> CancelRestock(int id) => _stock.CancelRestockAsync(id, User);

        /// <summary>Notify waiting: every Waiting entry for the item becomes Contacted.</summary>
        [HttpPost("items/{id:int}/waitlist/notify")]
        public Task<IResult> NotifyWaiting(int id) => _stock.NotifyWaitingAsync(id, User);

        [HttpGet("items/{id:int}")]
        public Task<IResult> GetItem(int id, CancellationToken ct) =>
            _stock.GetItemAsync(id, User, ct);

        [HttpGet("items/{id:int}/history")]
        public Task<IResult> ItemHistory(int id, [FromQuery] int? page, [FromQuery] int? size, CancellationToken ct) =>
            _stock.ItemHistoryAsync(id, page, size, User, ct);

        [HttpPost("items")]
        public Task<IResult> CreateItem([FromBody] ItemSave body) =>
            _stock.CreateItemAsync(body, User);
    }
}
