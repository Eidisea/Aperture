using System;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Models.Shared.Auth
{
    // Shapes returned by Aperture.api. Property names match the API's JSON (case-insensitive).

    public sealed class LoginRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    public sealed class LoginResponse
    {
        public string Token { get; set; }
        public DateTime ExpiresAt { get; set; }
        public string UserId { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public int? CompanyId { get; set; }
        public string CompanyCode { get; set; }
        public string CompanyName { get; set; }
        public string PlanCode { get; set; }
        public int BranchId { get; set; }
        public DateTime? SubscriptionStart { get; set; }
        public DateTime? SubscriptionEnd { get; set; }
        public bool MustChangePassword { get; set; }   // signed in with a temporary password (plan 5.11)
        public bool MustAcceptTerms { get; set; }      // Phase B: clickwrap ToS & RA 10173 gate
        public string CurrentTermsVersion { get; set; }
    }

    /// <summary>GET /auth/terms/current: active platform Terms of Service and RA 10173 Data Privacy Policy.</summary>
    public sealed class TermsVersionView
    {
        public string VersionCode { get; set; }
        public string Title { get; set; }
        public string SummaryBullets { get; set; }
        public string ContentMarkdown { get; set; }
        public DateTime EffectiveAt { get; set; }
        public bool AlreadyAccepted { get; set; }
    }

    /// <summary>GET /tenant/branches (Final Lab UC-08): a store branch.</summary>
    public sealed class BranchView
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; }
        public string Address { get; set; }
        public bool IsActive { get; set; }
        public int UserCount { get; set; }
        public bool IsMain { get; set; }
        public override string ToString() => BranchName;
    }
}
