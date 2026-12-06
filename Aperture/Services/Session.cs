using System;
using Aperture_CRM.Models;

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
            SubscriptionStart = SubscriptionEnd = null;
            ApiClient.SetToken(null);
        }

        public static bool IsInRole(params string[] roles) => Array.IndexOf(roles, Role) >= 0;
    }
}
