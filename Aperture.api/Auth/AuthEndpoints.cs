using System.Security.Claims;
using Aperture.api.Services;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.identity;
using Aperture.infrastructure.services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Aperture.api.Auth
{
    /// <summary>Username and password. CompanyCode is ignored (kept so older clients still sign in).</summary>
    public sealed record LoginRequest(string Username, string Password, string? CompanyCode = null);

    public sealed record LoginResponse(
        string Token, DateTime ExpiresAt, string UserId, string Username, string FullName, string Role,
        int? CompanyId, string? CompanyCode, string? CompanyName, string? PlanCode, int BranchId,
        DateTime? SubscriptionStart = null, DateTime? SubscriptionEnd = null, bool MustChangePassword = false);

    /// <summary>The signed-in user's own password change (the user card's Change password).</summary>
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

    public static class AuthEndpoints
    {
        // Messages exactly as in plan 5.1.
        private const string BadLogin = "Wrong username or password.";
        private const string SubscriptionEnded = "This store's subscription has ended. Ask your administrator.";

        public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
        {
            var auth = app.MapGroup("/auth").WithTags("Auth");

            // Username + password -> JWT. Usernames are unique across all stores, so the store is read from
            // the user's own record; platform administrators sign in the same way (they have no store).
            auth.MapPost("/login", async (
                LoginRequest request,
                UserManager<ApplicationUser> users,
                MasterCrmDbContext master,
                TokenService tokens,
                IMemoryCache cache,
                IServiceScopeFactory scopes) =>
            {
                if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password))
                    return Results.Problem("Enter your username and password.", statusCode: 401);

                // PERF-21: the user, the store and the role in one statement (was three). The user is tracked by the same context
                // UserManager's store uses, so the lockout and failed-attempt updates below work on it as before.
                var userName = users.NormalizeName(ApplicationUser.ToUserName(request.Username));
                var found = await master.Users
                    .Where(u => u.NormalizedUserName == userName)
                    .Select(u => new
                    {
                        User = u,
                        Company = master.Companies.FirstOrDefault(c => c.CompanyId == u.CompanyId),
                        Role = (from ur in master.UserRoles
                                join r in master.Roles on ur.RoleId equals r.Id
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

                if (await users.IsLockedOutAsync(user))
                    return Results.Problem("Too many failed attempts. Try again in 15 minutes.", statusCode: 401);

                if (!await users.CheckPasswordAsync(user, request.Password))
                {
                    await users.AccessFailedAsync(user);
                    return Results.Problem(BadLogin, statusCode: 401);
                }
                await users.ResetAccessFailedCountAsync(user);

                // Subscription rules (LF-R6): inactive, suspended or expired companies cannot log in.
                if (company != null)
                {
                    if (!company.IsActive || company.Status != CompanyStatus.Active
                        || company.SubscriptionEnd.Date < StoreClock.Today)
                        return Results.Problem(SubscriptionEnded, statusCode: 401);
                    TenantStatusGuard.MarkActive(cache, company.CompanyId);
                }

                var role = found!.Role ?? "";
                if (company == null && role != AppRoles.SuperAdmin)
                    return Results.Problem(BadLogin, statusCode: 401);

                // one UPDATE of one column (UpdateAsync checked the user name again and rewrote the whole row first)
                var now = DateTime.UtcNow;
                await master.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.LastSignInAt, now));
                user.LastSignInAt = now;

                // PERF-06: the store's first screen comes next; open its database pool in the background
                if (company != null) Aperture.api.Services.TenantWarmUp.Start(scopes, company.CompanyId);

                var (token, expires) = tokens.Create(user, role, company);
                return Results.Ok(new LoginResponse(token, expires, user.Id, user.ShortName, user.FullName, role,
                    company?.CompanyId, company?.CompanyCode, company?.CompanyName, company?.PlanCode, user.BranchId,
                    company?.SubscriptionStart, company?.SubscriptionEnd, user.MustChangePassword));
            })
            .AllowAnonymous();

            // Change my own password: the current one must be right; the new one follows the Identity rules.
            auth.MapPost("/change-password", async (ChangePasswordRequest body, UserManager<ApplicationUser> users, ClaimsPrincipal principal) =>
            {
                if (string.IsNullOrEmpty(body.CurrentPassword))
                    return Results.Problem("Enter your current password.", statusCode: 400, extensions: new Dictionary<string, object?> { ["field"] = "currentPassword" });
                if (string.IsNullOrEmpty(body.NewPassword))
                    return Results.Problem("Enter a new password.", statusCode: 400, extensions: new Dictionary<string, object?> { ["field"] = "newPassword" });
                var user = await users.FindByIdAsync(principal.GetUserId());
                if (user == null || !user.IsActive) return Results.Problem("Sign in again.", statusCode: 401);
                if (!await users.CheckPasswordAsync(user, body.CurrentPassword))
                    return Results.Problem("Your current password is not right.", statusCode: 400, extensions: new Dictionary<string, object?> { ["field"] = "currentPassword" });
                var result = await users.ChangePasswordAsync(user, body.CurrentPassword, body.NewPassword);
                if (!result.Succeeded)
                    return Results.Problem(string.Join(" ", result.Errors.Select(e => e.Description)), statusCode: 400,
                        extensions: new Dictionary<string, object?> { ["field"] = "newPassword" });
                if (user.MustChangePassword)
                {
                    user.MustChangePassword = false;   // the temporary password is gone
                    await users.UpdateAsync(user);
                }
                return Results.NoContent();
            }).RequireAuthorization();

            // UC-01 Manage Users: who a token belongs to (role, company, plan, branch). The client reads the same values
            // from the sign-in response; this route is for checking a token by hand (Aperture.api.http).
            auth.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new
            {
                userId = user.GetUserId(),
                fullName = user.GetFullName(),
                role = user.GetRole(),
                companyId = user.GetCompanyId(),
                companyName = user.GetCompanyName(),
                plan = user.GetPlan(),
                branchId = user.GetBranchId()
            }));
        }
    }
}
