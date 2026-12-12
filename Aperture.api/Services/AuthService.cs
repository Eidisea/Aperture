using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Aperture.Infrastructure.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Aperture.Api.Services
{
    /// <summary>UC-01 / LF-R6 / LF-R7 authentication: sign-in and password change.</summary>
    public sealed class AuthService
    {
        private const string BadLogin = "Wrong username or password.";
        private const string SubscriptionEnded = "This store's subscription has ended. Ask your administrator.";

        private readonly UserManager<ApplicationUser> _users;
        private readonly MasterCrmDbContext _master;
        private readonly TokenService _tokens;
        private readonly IMemoryCache _cache;
        private readonly IServiceScopeFactory _scopes;

        public AuthService(
            UserManager<ApplicationUser> users,
            MasterCrmDbContext master,
            TokenService tokens,
            IMemoryCache cache,
            IServiceScopeFactory scopes)
        {
            _users = users;
            _master = master;
            _tokens = tokens;
            _cache = cache;
            _scopes = scopes;
        }

        public async Task<IResult> LoginAsync(LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password))
                return Results.Problem("Enter your username and password.", statusCode: 401);

            // PERF-21: the user, the store and the role in one statement (was three). The user is tracked by the same context
            // UserManager's store uses, so the lockout and failed-attempt updates below work on it as before.
            var userName = _users.NormalizeName(ApplicationUser.ToUserName(request.Username));
            var found = await _master.Users
                .Where(u => u.NormalizedUserName == userName)
                .Select(u => new
                {
                    User = u,
                    Company = _master.Companies.FirstOrDefault(c => c.CompanyId == u.CompanyId),
                    Role = (from ur in _master.UserRoles
                            join r in _master.Roles on ur.RoleId equals r.Id
                            where ur.UserId == u.Id
                            select r.Name).FirstOrDefault()
                })
                .FirstOrDefaultAsync();
            var user = found?.User;
            if (user == null || !user.IsActive)
                return Results.Problem(BadLogin, statusCode: 401);

            Company? company = null;
            if (user.CompanyId != null)
            {
                company = found!.Company;
                if (company == null)
                    return Results.Problem(BadLogin, statusCode: 401);
            }

            if (await _users.IsLockedOutAsync(user))
                return Results.Problem("Too many failed attempts. Try again in 15 minutes.", statusCode: 401);

            if (!await _users.CheckPasswordAsync(user, request.Password))
            {
                await _users.AccessFailedAsync(user);
                return Results.Problem(BadLogin, statusCode: 401);
            }
            await _users.ResetAccessFailedCountAsync(user);

            // Subscription rules (LF-R6): inactive, suspended or expired companies cannot log in.
            if (company != null)
            {
                if (!company.IsActive || company.Status != CompanyStatus.Active
                    || company.SubscriptionEnd.Date < StoreClock.Today)
                    return Results.Problem(SubscriptionEnded, statusCode: 401);
                TenantStatusGuard.MarkActive(_cache, company.CompanyId);
            }

            var role = found!.Role ?? "";
            if (company == null && role != AppRoles.SuperAdmin)
                return Results.Problem(BadLogin, statusCode: 401);

            // one UPDATE of one column (UpdateAsync checked the user name again and rewrote the whole row first)
            var now = DateTime.UtcNow;
            await _master.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.LastSignInAt, now));
            user.LastSignInAt = now;

            // PERF-06: the store's first screen comes next; open its database pool in the background
            if (company != null) TenantWarmUp.Start(_scopes, company.CompanyId);

            var (token, expires) = _tokens.Create(user, role, company);
            return Results.Ok(new LoginResponse(token, expires, user.Id, user.ShortName, user.FullName, role,
                company?.CompanyId, company?.CompanyCode, company?.CompanyName, company?.PlanCode, user.BranchId,
                company?.SubscriptionStart, company?.SubscriptionEnd, user.MustChangePassword));
        }

        public async Task<IResult> ChangePasswordAsync(ChangePasswordRequest body, ClaimsPrincipal principal)
        {
            if (string.IsNullOrEmpty(body.CurrentPassword))
                return TenantApi.FieldError("currentPassword", "Enter your current password.");
            if (string.IsNullOrEmpty(body.NewPassword))
                return TenantApi.FieldError("newPassword", "Enter a new password.");
            if (body.NewPassword == body.CurrentPassword)
                return TenantApi.FieldError("newPassword", "Choose a new password that is different from your current password.");
            var user = await _users.FindByIdAsync(principal.GetUserId());
            if (user == null || !user.IsActive) return Results.Problem("Sign in again.", statusCode: 401);
            if (!await _users.CheckPasswordAsync(user, body.CurrentPassword))
                return TenantApi.FieldError("currentPassword", "Your current password is not right.");
            var result = await _users.ChangePasswordAsync(user, body.CurrentPassword, body.NewPassword);
            if (!result.Succeeded)
                return TenantApi.FieldError("newPassword", string.Join(" ", result.Errors.Select(e => e.Description)));
            if (user.MustChangePassword)
            {
                user.MustChangePassword = false;   // the temporary password is gone
                await _users.UpdateAsync(user);
            }
            return Results.NoContent();
        }
    }
}
