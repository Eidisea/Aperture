using System;

namespace Aperture_CRM.Models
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
