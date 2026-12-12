using System.Security.Claims;
using Aperture.Api.Auth;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>Home in one request (plan task 4.4, PERF-02): delegates 3-context read to IHomeRepository.</summary>
    public sealed class HomeService
    {
        private readonly IHomeRepository _repo;

        public HomeService(IHomeRepository repo) => _repo = repo;

        public async Task<IResult> BuildAsync(ClaimsPrincipal u, int? branchId, CancellationToken ct)
        {
            var res = await _repo.BuildHomeDataAsync(u.RequireCompanyId(), u.Actor(), u.IsStandardOrUp(), branchId, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }
    }
}
