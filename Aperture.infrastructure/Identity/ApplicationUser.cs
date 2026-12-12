using Microsoft.AspNetCore.Identity;

namespace Aperture.Infrastructure.Identity
{
    /// <summary>
    /// A person who signs in (master database, AspNetUsers). The username is unique across ALL
    /// Aperture stores (plan 5.1, 5.11), so sign-in needs only a username and a password and the
    /// person's store comes from CompanyId. Identity's unique NormalizedUserName index enforces it.
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        public int? CompanyId { get; set; }          // null = Super Admin

        public int BranchId { get; set; } = 1;       // home branch inside the company

        public string FullName { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>When the user last signed in (UTC); null until the first sign-in.</summary>
        public DateTime? LastSignInAt { get; set; }

        /// <summary>Set when an admin creates the user with a temporary password (plan 5.11); cleared by Change password.</summary>
        public bool MustChangePassword { get; set; }

        /// <summary>The stored form of a username: trimmed, lower case.</summary>
        public static string ToUserName(string username) => username.Trim().ToLowerInvariant();

        /// <summary>
        /// The name a user types. Accounts created before usernames became global were stored as
        /// "name@companycode"; the API renames them at startup (IdentitySeeder), so this is a fallback.
        /// </summary>
        public string ShortName => UserName is null ? "" :
            UserName.Contains('@') ? UserName[..UserName.IndexOf('@')] : UserName;
    }

    public static class AppRoles
    {
        public const string Staff = "Staff";
        public const string Manager = "Manager";
        public const string AdminClient = "AdminClient";
        public const string SuperAdmin = "SuperAdmin";

        public static readonly string[] All = { Staff, Manager, AdminClient, SuperAdmin };
        public static readonly string[] TenantRoles = { Staff, Manager, AdminClient };
    }
}
