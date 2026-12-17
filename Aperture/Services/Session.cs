using System;
using System.Collections.Generic;
using System.Linq;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Services
{
    /// <summary>The logged-in user, from POST /auth/login. Only the token reaches the API.</summary>
    public static class Session
    {
        public static string Token { get; private set; }
        public static string UserId { get; private set; } = "";
        public static string Username { get; private set; } = "";
        public static string FullName { get; private set; } = "";
        public static string Role { get; private set; } = "";
        public static int? CompanyId { get; private set; }
        public static string CompanyCode { get; private set; } = "";
        public static string CompanyName { get; private set; } = "";
        public static string PlanCode { get; private set; } = "";
        public static int BranchId { get; private set; } = 1;
        public static DateTime ExpiresAt { get; private set; }
        public static DateTime? SubscriptionStart { get; private set; }
        public static DateTime? SubscriptionEnd { get; private set; }

        public static bool IsActive => !string.IsNullOrEmpty(Token);

        // ---------------- branches (Final Lab LF-R1/LF-R2) ----------------
        /// <summary>The store's active branches (GET /tenant/branches after sign-in); one "Main Branch" until then.</summary>
        public static IReadOnlyList<BranchView> Branches { get; private set; } = new BranchView[0];

        /// <summary>The signed-in user's own branch name.</summary>
        public static string BranchName => NameOfBranch(BranchId);

        public static string NameOfBranch(int branchId) =>
            Branches.FirstOrDefault(b => b.BranchId == branchId)?.BranchName ?? (branchId == 1 ? "Main Branch" : $"Branch {branchId}");

        /// <summary>The Admin Client of a Premium store picks the branch in the top bar; everyone else is locked to their own.</summary>
        public static bool CanSwitchBranch => Role == "AdminClient" && PlanCode == "PREMIUM";

        /// <summary>The branch the lists, Home, BI and reports show: null = all branches (only when <see cref="CanSwitchBranch"/>).</summary>
        public static int? ActiveBranchId { get; private set; }

        /// <summary>Raised on the UI thread when the top bar's branch changes; the shell reloads the screens.</summary>
        public static event Action BranchChanged;

        public static void SetBranches(IEnumerable<BranchView> branches) =>
            Branches = (branches ?? Enumerable.Empty<BranchView>()).Where(b => b.IsActive).OrderBy(b => b.IsMain ? 0 : 1).ThenBy(b => b.BranchName).ToList();

        public static void SetActiveBranch(int? branchId)
        {
            if (!CanSwitchBranch || branchId == ActiveBranchId) return;
            ActiveBranchId = branchId;
            BranchChanged?.Invoke();
        }

        public static void Start(LoginResponse login)
        {
            Token = login.Token;
            UserId = login.UserId;
            Username = login.Username;
            FullName = login.FullName;
            Role = login.Role;
            CompanyId = login.CompanyId;
            CompanyCode = login.CompanyCode ?? "";
            CompanyName = login.CompanyName ?? "";
            PlanCode = login.PlanCode ?? "";
            BranchId = login.BranchId;
            ExpiresAt = login.ExpiresAt;
            SubscriptionStart = login.SubscriptionStart;
            SubscriptionEnd = login.SubscriptionEnd;
            ApiClient.SetToken(Token);
        }

        public static void End()
        {
            Token = null;
            UserId = Username = FullName = Role = CompanyCode = CompanyName = PlanCode = "";
            CompanyId = null;
            BranchId = 1;
            ActiveBranchId = null;
            Branches = new BranchView[0];
            SubscriptionStart = SubscriptionEnd = null;
            ApiClient.SetToken(null);
        }

        public static bool IsInRole(params string[] roles) => Array.IndexOf(roles, Role) >= 0;
    }
}
