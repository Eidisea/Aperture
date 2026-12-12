using Aperture.Domain.Entities;

namespace Aperture.Domain.Models.Master
{
    public sealed record CompanyCreateRequest(
        string? CompanyCode,
        string? CompanyName,
        string? PlanCode = PlanCodes.Basic,
        DateTime? SubscriptionStart = null,
        DateTime? SubscriptionEnd = null);

    public sealed record CompanyView(
        int CompanyId, string CompanyCode, string CompanyName, string PlanCode, string Status,
        bool IsActive, DateTime SubscriptionStart, DateTime SubscriptionEnd, DateTime CreatedAt);

    public sealed record CompanyDatabaseCreateRequest(
        int CompanyId,
        string? ServerName,
        string? DatabaseName,
        string? CredentialKey,
        bool IsActive = true);

    public sealed record CompanyDatabaseView(
        int CompanyDatabaseId, int CompanyId, string ServerName, string DatabaseName,
        bool IsActive, string CredentialKey);

    public sealed record PlanBreakdown(string PlanCode, string PlanName, decimal MonthlyFee, int TenantCount, int ActiveCount, decimal MonthlyRevenue);

    public sealed record MonthlyRevenuePoint(string Month, decimal Revenue, int ActiveTenants);

    public sealed record MasterDashboard(
        DateTime AsOf,
        int TotalTenants,
        int ActiveTenants,
        int ExpiringWithin30Days,
        int ExpiredOrSuspended,
        decimal MonthlySubscriptionRevenue,
        IReadOnlyList<PlanBreakdown> ByPlan,
        IReadOnlyList<MonthlyRevenuePoint> RevenueLast12Months);

    public sealed record PlanView(string PlanCode, string PlanName, decimal MonthlyFee);

    public sealed record TenantSummary(
        int CompanyId, string CompanyCode, string CompanyName, string PlanCode, string PlanName, decimal MonthlyFee,
        string Status, bool IsActive, DateTime SubscriptionStart, DateTime SubscriptionEnd,
        int DaysRemaining, bool IsExpired, bool IsExpiringSoon, int UserCount, DateTime CreatedAt);

    public sealed record TenantDatabaseView(
        int CompanyDatabaseId, int CompanyId, string ServerName, string DatabaseName,
        bool IsActive, string CredentialKey, bool HasEncryptedCredentials, string? SqlUserId);

    public sealed record TenantDetail(
        TenantSummary Tenant, TenantDatabaseView? Database, int ActiveUsers, int DisabledUsers);

    public sealed record TenantPlanChange(string? PlanCode);

    public sealed record TenantSubscriptionChange(DateTime? SubscriptionStart, DateTime? SubscriptionEnd);

    public sealed record TenantOnboardRequest(
        string? CompanyCode,
        string? CompanyName,
        string? PlanCode,
        DateTime? SubscriptionStart,
        DateTime? SubscriptionEnd,
        string? AdminFullName,
        string? AdminUsername,
        string? ServerName,
        string? DatabaseName,
        string? SqlUserId,
        string? SqlPassword);

    public sealed record TenantOnboarded(
        TenantDetail Tenant,
        string AdminUserId,
        string AdminUsername,
        string AdminFullName,
        string TemporaryPassword);
}
