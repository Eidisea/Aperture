using System.Security.Claims;
using Aperture.Api.Auth;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>UC-07 at-risk and lost customer list: plan/sort validation here; queries live in IRiskRepository.</summary>
    public sealed class RiskService
    {
        private static readonly string[] RiskSortKeys = { "lifetimeValue", "daysSinceLast", "customerName", "lastSaleAt", "segment" };

        private readonly IRiskRepository _repo;

        public RiskService(IRiskRepository repo) => _repo = repo;

        public async Task<IResult> ListAsync(string? segment, string? q, int? branchId, int? page, int? size,
            string? sortBy, string? sortDir, ClaimsPrincipal u, CancellationToken ct)
        {
            if (!u.IsStandardOrUp()) return Forbidden("At-risk customers come with the Standard and Premium plans.");
            if (!TryParseSort(sortBy, sortDir, RiskSortKeys, true, out var sort, out var sortErr)) return sortErr!;
            var res = await _repo.ListAtRiskAsync(u.RequireCompanyId(), u.Actor(), segment, q, branchId, page, size, sort, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }
    }
}
