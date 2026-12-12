using System.Security.Claims;
using Aperture.Api.Auth;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>Follow-ups (plan 5.3, PERF-05): scope validation here; queries live in IFollowUpRepository.</summary>
    public sealed class FollowUpService
    {
        public const string Mine = "mine", Everyone = "everyone";

        private readonly IFollowUpRepository _repo;

        public FollowUpService(IFollowUpRepository repo) => _repo = repo;

        public async Task<IResult> GetAsync(string? scope, string? q, int? branchId, int? page, int? size, bool? countsOnly,
            ClaimsPrincipal u, CancellationToken ct)
        {
            var defaultScope = u.IsInRole(AppRoles.Staff) ? Mine : Everyone;
            var sc = (Clean(scope) ?? defaultScope).ToLowerInvariant();
            if (sc is not (Mine or Everyone)) return BadRequest("scope must be mine or everyone.");
            var res = await _repo.GetPageAsync(u.RequireCompanyId(), u.Actor(), u.IsStandardOrUp(),
                sc, q, branchId, page, size, countsOnly == true, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }
    }
}
