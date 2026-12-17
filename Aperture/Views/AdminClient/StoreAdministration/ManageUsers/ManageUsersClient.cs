using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.AdminClient.StoreAdministration.ManageBranches;

namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers
{
    /// <summary>
    /// UC Manage users (Admin Client): the Users list, Add user (the username suggestion and the temporary password,
    /// shown once), and disabling or enabling a user (ManageUsersView, UserPanel). On Premium also UC-08 Manage branches:
    /// the Branches tab, adding and editing a branch, and a user's branch (FRONTEND-HANDOFF §6.1).
    /// </summary>
    public sealed class ManageUsersClient
    {
        public ManageUsersClient() { }

        // ---------------- the list ----------------
        public static readonly string[] RoleFilters = { "All", "Staff", "Manager", "Admin Client" };

        /// <summary>The Role filter's value for the API; null for All.</summary>
        public string RoleValue(string label) => label == "All" ? null : label == "Admin Client" ? Roles.AdminClient : label;

        public async Task<(List<UserListRow> Rows, int Total)> PageAsync(string query, int page, int size, CancellationToken ct, object role,
            ListSort sort = null, object branchId = null)
        {
            var result = await Lookups.PageAsync<UserView>("tenant/users", query, page, size, ct, ("role", role), ("branchId", branchId),
                ("sortBy", sort?.By), ("sortDir", sort?.Dir));
            return (result.Items.Select(u => new UserListRow
            {
                FullName = u.FullName, Username = u.Username, Role = u.RoleName, Branch = BranchOf(u),
                LastSignIn = Formats.SignedIn(u.LastSignInAt), Status = u.Status, User = u
            }).ToList(), result.Total);
        }

        public static string BranchOf(UserView u) => string.IsNullOrEmpty(u.BranchName) ? Session.NameOfBranch(u.BranchId) : u.BranchName;

        // ---------------- branches (Premium) ----------------
        /// <summary>Branches show only for the Admin Client on Premium: the tab, the Branch column and pickers, the top-bar switcher.</summary>
        public static bool ShowsBranches => Session.CanSwitchBranch;

        /// <summary>Session.Branches again from the API (sign-in, and after a branch is added or edited).</summary>
        public static async Task ReloadBranchesAsync()
        {
            var page = await ApiClient.GetAsync<Paged<BranchView>>("tenant/branches?page=1&size=50");
            Session.SetBranches(page?.Items);
        }

        /// <summary>The Branches tab: every branch, inactive ones too, with its user count.</summary>
        public async Task<(List<BranchListRow> Rows, int Total)> BranchesAsync(string query, int page, int size, CancellationToken ct)
        {
            var result = await Lookups.PageAsync<BranchView>("tenant/branches", query, page, size, ct, ("includeInactive", true));
            return (result.Items.Select(b => new BranchListRow
            {
                BranchName = b.BranchName, Address = string.IsNullOrWhiteSpace(b.Address) ? "—" : b.Address, Users = b.UserCount,
                Status = b.IsActive ? "Active" : "Inactive", Branch = b
            }).ToList(), result.Total);
        }

        /// <summary>POST (new) or PUT /tenant/branches after the client check (a name). Main Branch can't be made inactive.</summary>
        public async Task<BranchView> SaveBranchAsync(BranchView existing, string name, string address, bool isActive)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) throw new InputException("branchName", "Enter the branch name.");
            if (existing?.IsMain == true && !isActive) throw new InputException("isActive", "Main Branch stays active.");
            var body = new { branchName = name, address = string.IsNullOrWhiteSpace(address) ? null : address.Trim(), isActive };
            return existing == null
                ? await ApiClient.PostAsync<BranchView>("tenant/branches", body)
                : await ApiClient.PutAsync<BranchView>($"tenant/branches/{existing.BranchId}", body);
        }

        /// <summary>PUT /tenant/users/{id}: the same name and role, another branch. Returns the user as saved.</summary>
        public Task<UserView> MoveUserAsync(UserView user, int branchId) =>
            ApiClient.PutAsync<UserView>($"tenant/users/{user.UserId}", new { fullName = user.FullName, role = user.Role, branchId });

        // ---------------- a user's panel ----------------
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
        public async Task<UserCreated> AddUserAsync(string fullName, string username, string role, int? branchId = null)
        {
            var name = (fullName ?? "").Trim();
            if (name.Length == 0) throw new InputException("fullName", "Enter the full name.");
            username = (username ?? "").Trim();
            if (username.Length == 0) throw new InputException("username", "Enter a username.");
            return await ApiClient.PostAsync<UserCreated>("tenant/users", new { fullName = name, username, role = role ?? "Staff", branchId });
        }

        public Task SetActiveAsync(string userId, bool active) =>
            ApiClient.PostAsync($"tenant/users/{userId}/{(active ? "enable" : "disable")}", new { });
    }
}
