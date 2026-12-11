using System.Security.Claims;
using Aperture.infrastructure.identity;

namespace Aperture.api.Auth
{
    /// <summary>Claim names inside the JWT, and helpers to read them.</summary>
    public static class AppClaims
    {
        public const string UserId = "uid";
        public const string UserName = "uname";
        public const string FullName = "fullname";
        public const string CompanyId = "company_id";
        public const string CompanyCode = "company_code";
        public const string CompanyName = "company_name";
        public const string Plan = "plan";
        public const string BranchId = "branch_id";

        public static string GetUserId(this ClaimsPrincipal u) => u.FindFirstValue(UserId) ?? "";
        public static string GetFullName(this ClaimsPrincipal u) => u.FindFirstValue(FullName) ?? "";
        public static string GetRole(this ClaimsPrincipal u) => u.FindFirstValue(ClaimTypes.Role) ?? "";
        public static string GetPlan(this ClaimsPrincipal u) => u.FindFirstValue(Plan) ?? "";
        public static string GetCompanyName(this ClaimsPrincipal u) => u.FindFirstValue(CompanyName) ?? "";

        public static int GetBranchId(this ClaimsPrincipal u) =>
            int.TryParse(u.FindFirstValue(BranchId), out var b) ? b : 1;

        /// <summary>The company the user logged in to; null for the Super Admin.</summary>
        public static int? GetCompanyId(this ClaimsPrincipal u) =>
            int.TryParse(u.FindFirstValue(CompanyId), out var c) ? c : null;

        /// <summary>Company from the token; tenant endpoints only run for tenant users, so it is always set.</summary>
        public static int RequireCompanyId(this ClaimsPrincipal u) =>
            u.GetCompanyId() ?? throw new InvalidOperationException("The token has no company.");

        /// <summary>Standard and Premium: segments, Retention and the dashboard (Lab 2). Basic gets none of them.</summary>
        public static bool IsStandardOrUp(this ClaimsPrincipal u) => u.GetPlan() is "STANDARD" or "PREMIUM";

        /// <summary>Premium only: managing branches (Final Lab, LF-R2).</summary>
        public static bool IsPremium(this ClaimsPrincipal u) => u.GetPlan() == "PREMIUM";

        public static bool IsManagerOrAdmin(this ClaimsPrincipal u) =>
            u.IsInRole(AppRoles.Manager) || u.IsInRole(AppRoles.AdminClient);
    }

    /// <summary>Authorization policy names.</summary>
    public static class Policies
    {
        public const string SuperAdmin = "SuperAdmin";            // master endpoints
        public const string TenantUser = "TenantUser";            // any Staff / Manager / AdminClient of a company
        public const string ManagerOrAdmin = "ManagerOrAdmin";    // reports
        public const string AdminClient = "AdminClient";          // users and store settings
    }
}
