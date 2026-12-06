using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aperture_CRM.Models;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Services;

namespace Aperture_CRM.Controllers
{
    /// <summary>
    /// UC Manage users (Admin Client): the Users list, Add user (the username suggestion and the temporary password,
    /// shown once), and disabling or enabling a user (ManageUsersView, UserPanel).
    /// </summary>
    public sealed class ManageUsersController
    {
        public ManageUsersController() { }

        // ---------------- the list ----------------
        public static readonly string[] RoleFilters = { "All", "Staff", "Manager", "Admin Client" };

        /// <summary>The Role filter's value for the API; null for All.</summary>
        public string RoleValue(string label) => label == "All" ? null : label == "Admin Client" ? Roles.AdminClient : label;

        public async Task<(List<UserListRow> Rows, int Total)> PageAsync(string query, int page, int size, CancellationToken ct, object role)
        {
            var result = await Lookups.PageAsync<UserView>("tenant/users", query, page, size, ct, ("role", role));
            return (result.Items.Select(u => new UserListRow
            {
                FullName = u.FullName, Username = u.Username, Role = u.RoleName, LastSignIn = Formats.SignedIn(u.LastSignInAt),
                Status = u.Status, User = u
            }).ToList(), result.Total);
        }

        // ---------------- a user's panel ----------------
        public static readonly string[] RoleChips = { "Staff", "Manager" };

        /// <summary>The signed-in admin can't disable their own account.</summary>
        public bool IsMe(UserView user) => user.UserId == Session.UserId;

        public bool CanDisable(UserView user) => user.IsActive && !IsMe(user);

        /// <summary>A free username from the full name; null when there is no name or the server can't say (the save checks again).</summary>
        public async Task<string> SuggestUsernameAsync(string fullName)
        {
            var name = (fullName ?? "").Trim();
            if (name.Length == 0) return "";
            try { return (await ApiClient.GetAsync<UsernameSuggestion>("tenant/users/suggest-username?fullName=" + Uri.EscapeDataString(name))).Username; }
            catch (ApiException) { return null; }
        }

        /// <summary>POST /tenant/users after the client checks (full name, username). The answer holds the temporary password.</summary>
        public async Task<UserCreated> AddUserAsync(string fullName, string username, string role)
        {
            var name = (fullName ?? "").Trim();
            if (name.Length == 0) throw new InputException("fullName", "Enter the full name.");
            username = (username ?? "").Trim();
            if (username.Length == 0) throw new InputException("username", "Enter a username.");
            return await ApiClient.PostAsync<UserCreated>("tenant/users", new { fullName = name, username, role = role ?? "Staff" });
        }

        public Task SetActiveAsync(string userId, bool active) =>
            ApiClient.PostAsync($"tenant/users/{userId}/{(active ? "enable" : "disable")}", new { });
    }
}
