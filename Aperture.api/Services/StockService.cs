using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>UC-12 item availability, stock counts, waitlist management and item history; DB/SPs live in IStockRepository.</summary>
    public sealed class StockService
    {
        private static readonly string[] AvailabilitySortKeys = { "productName", "productCode", "quantityOnHand", "availability", "waitingCustomers", "unitPrice" };

        private readonly IStockRepository _repo;

        public StockService(IStockRepository repo) => _repo = repo;

        public async Task<IResult> AvailabilityAsync(string? q, string? search, string? availability, int? productId,
            bool? includeServices, int? branchId, int? page, int? size, string? sortBy, string? sortDir,
            ClaimsPrincipal u, CancellationToken ct)
        {
            if (!TryParseSort(sortBy, sortDir, AvailabilitySortKeys, false, out var sort, out var sortErr)) return sortErr!;
            var res = await _repo.ListAvailabilityAsync(u.RequireCompanyId(), u.Actor(), q, search, availability, productId,
                includeServices, branchId, page, size, sort, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> WaitlistAsync(int id, string? q, string? status, int? branchId, int? page, int? size,
            ClaimsPrincipal u, CancellationToken ct)
        {
            var res = await _repo.ListWaitlistAsync(u.RequireCompanyId(), u.Actor(), id, q, status, branchId, page, size, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> UpdateWaitlistStatusAsync(int inquiryId, WaitlistChange body, ClaimsPrincipal u)
        {
            var to = Clean(body.Status);
            if (to == WaitlistStatus.Sold) return BadRequest("An entry becomes Sold when the sale is recorded.");
            if (to is not (WaitlistStatus.Waiting or WaitlistStatus.Contacted or WaitlistStatus.NotInterested))
                return BadRequest("Status must be Waiting, Contacted or Not interested.");
            var res = await _repo.UpdateWaitlistStatusAsync(u.RequireCompanyId(), u.Actor(), inquiryId, to);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> RecordStockCountAsync(StockCount body, ClaimsPrincipal u)
        {
            if (body.QuantityOnHand < 0) return BadRequest("A stock count cannot be negative.");
            var res = await _repo.RecordStockCountAsync(u.RequireCompanyId(), u.Actor(), body);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> RequestRestockAsync(int id, RestockRequestBody body, ClaimsPrincipal u)
        {
            if (body.Quantity is <= 0) return FieldError("quantity", "Enter a quantity of 1 or more, or leave it empty.");
            if (body.ExpectedOn is DateTime eta && eta.Date < DateTime.UtcNow.AddHours(8).Date)
                return FieldError("expectedOn", "The expected date can't be in the past.");
            var res = await _repo.RequestRestockAsync(u.RequireCompanyId(), u.Actor(), id, body);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> CancelRestockAsync(int id, ClaimsPrincipal u)
        {
            var res = await _repo.CancelRestockAsync(u.RequireCompanyId(), u.Actor(), id);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> NotifyWaitingAsync(int id, ClaimsPrincipal u)
        {
            var res = await _repo.NotifyWaitingAsync(u.RequireCompanyId(), u.Actor(), id);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> GetItemAsync(int id, ClaimsPrincipal u, CancellationToken ct)
        {
            var detail = await _repo.GetItemAsync(u.RequireCompanyId(), u.Actor(), id, ct);
            return detail == null ? NotFound("The item") : Results.Ok(detail);
        }

        public async Task<IResult> ItemHistoryAsync(int id, int? page, int? size, ClaimsPrincipal u, CancellationToken ct)
        {
            var res = await _repo.GetItemHistoryAsync(u.RequireCompanyId(), u.Actor(), id, page, size, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> CreateItemAsync(ItemSave body, ClaimsPrincipal u)
        {
            if (!u.IsInRole(AppRoles.Manager)) return Forbidden("Only a manager can add items.");
            var name = Clean(body.Name);
            if (name == null) return FieldError("name", "Enter the item name.");
            if (name.Length > 200) return FieldError("name", "Keep the name under 200 characters.");
            if (body.CategoryId == null) return FieldError("categoryId", "Pick a category.");
            if (body.StartingCount is < 0) return FieldError("startingCount", "The starting count cannot be negative.");
            var res = await _repo.CreateItemAsync(u.RequireCompanyId(), u.Actor(), name, body.CategoryId.Value, body.StartingCount);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/tenant/items/{res.Value!.ProductId}", res.Value);
        }
    }
}
