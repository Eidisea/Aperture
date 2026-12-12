using System.Security.Claims;
using Aperture.Api.Auth;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>UC-08 Branch management (Final Lab, LF-R1 / LF-R2): plan/validation rules here; persistence in IBranchRepository.</summary>
    public sealed class BranchService
    {
        private readonly IBranchRepository _repo;

        public BranchService(IBranchRepository repo) => _repo = repo;

        public Task<Paged<BranchView>> ListAsync(ClaimsPrincipal u, string? q, bool? includeInactive,
            int? page, int? size, CancellationToken ct = default)
        {
            var showInactive = includeInactive == true && u.IsInRole(AppRoles.AdminClient);
            return _repo.ListAsync(u.RequireCompanyId(), q, showInactive, page, size, ct);
        }

        public async Task<IResult> CreateAsync(ClaimsPrincipal u, BranchSave body, CancellationToken ct = default)
        {
            if (!u.IsPremium())
                return Forbidden("Branch management comes with the Premium plan.");

            var name = Clean(body.BranchName);
            var address = Clean(body.Address);
            if (name == null) return FieldError("branchName", "Enter a branch name.");
            if (name.Length > 80) return FieldError("branchName", "Keep the branch name under 80 characters.");
            if (address is { Length: > 200 }) return FieldError("address", "Keep the address under 200 characters.");

            var res = await _repo.CreateAsync(u.RequireCompanyId(), name, address, body.IsActive, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/tenant/branches/{res.Value!.BranchId}", res.Value);
        }

        public async Task<IResult> UpdateAsync(ClaimsPrincipal u, int id, BranchSave body, CancellationToken ct = default)
        {
            if (!u.IsPremium())
                return Forbidden("Branch management comes with the Premium plan.");

            var name = Clean(body.BranchName);
            var address = Clean(body.Address);
            if (name == null) return FieldError("branchName", "Enter a branch name.");
            if (name.Length > 80) return FieldError("branchName", "Keep the branch name under 80 characters.");
            if (address is { Length: > 200 }) return FieldError("address", "Keep the address under 200 characters.");

            var res = await _repo.UpdateAsync(u.RequireCompanyId(), id, name, address, body.IsActive, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }
    }
}
