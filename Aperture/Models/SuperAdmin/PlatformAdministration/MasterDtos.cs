using System;
using System.Collections.Generic;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;

namespace Aperture_CRM.Models.SuperAdmin.PlatformAdministration
{
    // The Super Admin's /master API (FRONTEND-HANDOFF §4, Phases 5 and 6): plans, tenants, the master dashboard, onboarding.

    public sealed class PlanView
    {
        public string PlanCode { get; set; }
        public string PlanName { get; set; }
        public decimal MonthlyFee { get; set; }
        public override string ToString() => PlanName;
    }

    public sealed class TenantSummary
    {
        public int CompanyId { get; set; }
        public string CompanyCode { get; set; }
        public string CompanyName { get; set; }
        public string PlanCode { get; set; }
        public string PlanName { get; set; }
        public decimal MonthlyFee { get; set; }
        public string Status { get; set; }
        public bool IsActive { get; set; }
        public DateTime SubscriptionStart { get; set; }
        public DateTime SubscriptionEnd { get; set; }
        public int DaysRemaining { get; set; }
        public bool IsExpired { get; set; }
        public bool IsExpiringSoon { get; set; }
        public int UserCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public sealed class TenantDatabaseView
    {
        public int CompanyDatabaseId { get; set; }
        public string ServerName { get; set; }
        public string DatabaseName { get; set; }
        public bool IsActive { get; set; }
        public bool HasEncryptedCredentials { get; set; }
        public string SqlUserId { get; set; }
    }

    public sealed class TenantDetail
    {
        public TenantSummary Tenant { get; set; }
        public TenantDatabaseView Database { get; set; }
        public int ActiveUsers { get; set; }
        public int DisabledUsers { get; set; }
    }

    public sealed class PlanBreakdown
    {
        public string PlanCode { get; set; }
        public string PlanName { get; set; }
        public decimal MonthlyFee { get; set; }
        public int TenantCount { get; set; }
        public int ActiveCount { get; set; }
        public decimal MonthlyRevenue { get; set; }
    }

    public sealed class MonthlyRevenuePoint
    {
        public string Month { get; set; }   // yyyy-MM
        public decimal Revenue { get; set; }
        public int ActiveTenants { get; set; }
    }

    public sealed class MasterDashboard
    {
        public DateTime AsOf { get; set; }
        public int TotalTenants { get; set; }
        public int ActiveTenants { get; set; }
        public int ExpiringWithin30Days { get; set; }
        public int ExpiredOrSuspended { get; set; }
        public decimal MonthlySubscriptionRevenue { get; set; }
        public List<PlanBreakdown> ByPlan { get; set; } = new List<PlanBreakdown>();
        public List<MonthlyRevenuePoint> RevenueLast12Months { get; set; } = new List<MonthlyRevenuePoint>();
    }

    /// <summary>POST /master/tenants (201): the new store and its first Admin Client's temporary password, shown once.</summary>
    public sealed class TenantOnboarded
    {
        public TenantDetail Tenant { get; set; }
        public string AdminUserId { get; set; }
        public string AdminUsername { get; set; }
        public string AdminFullName { get; set; }
        public string TemporaryPassword { get; set; }
    }
}
