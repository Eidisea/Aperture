using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Infrastructure.Tenancy;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>UC-01 / LF-R6 / LF-R7 authentication: sign-in and password change.</summary>
    public sealed class AuthService
    {
        private readonly IAuthRepository _repo;
        private readonly TokenService _tokens;
        private readonly ITenantStatusRepository _tenantStatus;
        private readonly IServiceScopeFactory _scopes;

        public AuthService(
            IAuthRepository repo,
            TokenService tokens,
            ITenantStatusRepository tenantStatus,
            IServiceScopeFactory scopes)
        {
            _repo = repo;
            _tokens = tokens;
            _tenantStatus = tenantStatus;
            _scopes = scopes;
        }

        public async Task<IResult> LoginAsync(LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password))
                return Results.Problem("Enter your username and password.", statusCode: 401);

            var res = await _repo.AuthenticateAsync(request.Username, request.Password);
            if (res.IsError) return ToErrorResult(res.Error!);

            var auth = res.Value!;
            if (auth.CompanyId != null)
            {
                _tenantStatus.MarkActive(auth.CompanyId.Value);
                TenantWarmUp.Start(_scopes, auth.CompanyId.Value);
            }

            var (token, expires) = _tokens.Create(auth);
            return Results.Ok(new LoginResponse(token, expires, auth.UserId, auth.ShortName, auth.FullName, auth.Role,
                auth.CompanyId, auth.CompanyCode, auth.CompanyName, auth.PlanCode, auth.BranchId,
                auth.SubscriptionStart, auth.SubscriptionEnd, auth.MustChangePassword,
                auth.MustAcceptTerms, auth.CurrentTermsVersion));
        }

        public async Task<IResult> GetCurrentTermsAsync(ClaimsPrincipal principal, CancellationToken ct)
        {
            var terms = await _repo.GetCurrentTermsAsync(principal.GetUserId(), ct);
            return terms == null ? Results.NotFound() : Results.Ok(terms);
        }

        public async Task<IResult> AcceptTermsAsync(AcceptTermsRequest? body, ClaimsPrincipal principal, HttpContext http, CancellationToken ct)
        {
            var version = Clean(body?.VersionCode);
            if (version == null)
                return FieldError("versionCode", "Specify the Terms of Service version you are accepting.");

            var ua = http.Request.Headers.UserAgent.ToString();
            var res = await _repo.AcceptTermsAsync(principal.GetUserId(), version, body?.AppVersion, ua, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> ChangePasswordAsync(ChangePasswordRequest body, ClaimsPrincipal principal)
        {
            if (string.IsNullOrEmpty(body.CurrentPassword))
                return FieldError("currentPassword", "Enter your current password.");
            if (string.IsNullOrEmpty(body.NewPassword))
                return FieldError("newPassword", "Enter a new password.");
            if (body.NewPassword == body.CurrentPassword)
                return FieldError("newPassword", "Choose a new password that is different from your current password.");

            var err = await _repo.ChangePasswordAsync(principal.GetUserId(), body.CurrentPassword, body.NewPassword);
            return err != null ? ToErrorResult(err) : Results.NoContent();
        }
    }
}
