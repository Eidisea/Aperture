using System.Security.Claims;
using Aperture.Api.Auth;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>UC-01: store user management rules; persistence and Identity live in IUserRepository.</summary>
    public sealed class UserService
    {
        private static readonly string[] UserSortKeys = { "fullName", "username", "role", "branchId", "lastSignInAt", "isActive" };

        private readonly IUserRepository _repo;

        public UserService(IUserRepository repo) => _repo = repo;

        public async Task<IResult> ListAsync(string? q, string? role, int? branchId, int? page, int? size,
            string? sortBy, string? sortDir, ClaimsPrincipal u, CancellationToken ct)
        {
            if (!TryParseSort(sortBy, sortDir, UserSortKeys, false, out var sort, out var sortErr)) return sortErr!;
            var res = await _repo.ListAsync(u.RequireCompanyId(), q, role, branchId, page, size, sort, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> CreateAsync(UserCreate body, ClaimsPrincipal u, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(body.FullName)) return FieldError("fullName", "Enter the full name.");
            if (body.FullName.Trim().Length > 100) return FieldError("fullName", "Keep the name under 100 characters.");
            if (string.IsNullOrWhiteSpace(body.Username)) return FieldError("username", "Enter a username.");
            if (!UsernameRules.IsAllowedUsername(body.Username))
                return FieldError("username", "Use plain letters (a-z), numbers, dots, dashes or underscores, 40 at most.");
            if (body.Role is not (AppRoles.Staff or AppRoles.Manager)) return FieldError("role", "Pick Staff or Manager.");

            var password = PasswordGenerator.TemporaryPassword();
            var res = await _repo.CreateAsync(u.RequireCompanyId(), body, password, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/tenant/users/{res.Value!.User.UserId}", res.Value);
        }

        public async Task<IResult> UpdateAsync(string id, UserUpdate body, ClaimsPrincipal u, CancellationToken ct)
        {
            var res = await _repo.UpdateAsync(u.RequireCompanyId(), u.GetUserId(), id, body, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public Task<string> SuggestUsernameAsync(string fullName) =>
            _repo.SuggestUsernameAsync(fullName);

        public async Task<IResult> SetActiveAsync(string id, bool active, ClaimsPrincipal u)
        {
            var err = await _repo.SetActiveAsync(u.RequireCompanyId(), u.GetUserId(), id, active);
            return err != null ? ToErrorResult(err) : Results.NoContent();
        }
    }
}
