using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Time;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>UC-04 / Sales by receipt: validation &amp; sort rules here; transactions &amp; SPs live in ISalesRepository.</summary>
    public sealed class SalesService
    {
        private static readonly string[] SaleSortKeys = { "saleDate", "receiptNo", "customerName", "total", "paymentMethod", "status" };

        private readonly ISalesRepository _repo;

        public SalesService(ISalesRepository repo) => _repo = repo;

        public async Task<IResult> ListAsync(string? q, int? customerId, DateTime? from, DateTime? to, string? payment,
            string? status, int? branchId, int? page, int? size, string? sortBy, string? sortDir,
            ClaimsPrincipal u, CancellationToken ct)
        {
            if (!TryParseSort(sortBy, sortDir, SaleSortKeys, true, out var sort, out var sortErr)) return sortErr!;
            var res = await _repo.ListAsync(u.RequireCompanyId(), u.Actor(), q, customerId, from, to, payment, status, branchId, page, size, sort, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> GetNextReceiptAsync(DateTime? date, ClaimsPrincipal u) =>
            Results.Ok(await _repo.GetNextReceiptAsync(u.RequireCompanyId(), (date ?? StoreClock.Today).Year));

        public async Task<IResult> GetDetailAsync(string receiptNo, ClaimsPrincipal u)
        {
            var detail = await _repo.GetDetailAsync(u.RequireCompanyId(), receiptNo);
            return detail == null ? NotFound($"OR {receiptNo}") : Results.Ok(detail);
        }

        public async Task<IResult> VoidAsync(string receiptNo, VoidRequest body, ClaimsPrincipal u)
        {
            var reason = Clean(body.Reason);
            if (reason == null || !VoidReasons.All.Contains(reason))
                return FieldError("reason", $"Choose a void reason: {string.Join(", ", VoidReasons.All)}.");
            var voidNote = Clean(body.VoidNote);
            if (voidNote is { Length: > 200 })
                return FieldError("voidNote", "Void note: 200 characters or fewer.");
            var res = await _repo.VoidAsync(u.RequireCompanyId(), u.Actor(), receiptNo, reason, voidNote);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> SaveSaleAsync(SaleSave body, ClaimsPrincipal u, SyncStamp? sync = null)
        {
            var res = await _repo.RecordSaleAsync(u.RequireCompanyId(), u.Actor(), body, sync);
            return res.IsError
                ? ToErrorResult(res.Error!)
                : Results.Created($"/tenant/sales/{Uri.EscapeDataString(res.Value!.ReceiptNo)}", res.Value);
        }
    }
}
