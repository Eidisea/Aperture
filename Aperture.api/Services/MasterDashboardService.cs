using System.Globalization;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;

namespace Aperture.api.Services
{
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

    /// <summary>
    /// UC-10 Master Business Intelligence (LF-R5): reads MasterCrmDbContext ONLY and never opens any tenant database.
    /// Computes tenant counts per plan, active / expiring-within-30-days / expired-or-suspended counts,
    /// current monthly subscription revenue, and a 12-month revenue series from subscription dates.
    /// </summary>
    public sealed class MasterDashboardService
    {
        private readonly MasterCrmDbContext _master;

        public MasterDashboardService(MasterCrmDbContext master) => _master = master;

        public async Task<MasterDashboard> BuildAsync(CancellationToken ct = default)
        {
            var today = StoreClock.Today;
            var plans = await _master.Plans.AsNoTracking()
                .OrderBy(p => p.MonthlyFee)
                .ToListAsync(ct);
            var companies = await _master.Companies.AsNoTracking()
                .Select(c => new
                {
                    c.CompanyId, c.PlanCode, c.Status, c.IsActive, c.SubscriptionStart, c.SubscriptionEnd
                })
                .ToListAsync(ct);

            var feeByPlan = plans.ToDictionary(p => p.PlanCode, p => p.MonthlyFee, StringComparer.OrdinalIgnoreCase);

            var totalTenants = companies.Count;
            var activeTenants = companies.Count(c => c.IsActive && c.Status == CompanyStatus.Active && c.SubscriptionEnd.Date >= today);
            var expiringSoon = companies.Count(c =>
                c.IsActive && c.Status == CompanyStatus.Active
                && c.SubscriptionEnd.Date >= today && c.SubscriptionEnd.Date <= today.AddDays(30));
            var expiredOrSuspended = totalTenants - activeTenants;

            var byPlan = plans.Select(p =>
            {
                var inPlan = companies.Where(c => c.PlanCode.Equals(p.PlanCode, StringComparison.OrdinalIgnoreCase)).ToList();
                var activeInPlan = inPlan.Count(c => c.IsActive && c.Status == CompanyStatus.Active && c.SubscriptionEnd.Date >= today);
                return new PlanBreakdown(p.PlanCode, p.PlanName, p.MonthlyFee, inPlan.Count, activeInPlan, activeInPlan * p.MonthlyFee);
            }).ToList();

            var monthlyRevenue = byPlan.Sum(x => x.MonthlyRevenue);

            // 12-month revenue line: last 12 calendar months ending with StoreClock.Today's month.
            var currentMonth = new DateTime(today.Year, today.Month, 1);
            var revenueSeries = new List<MonthlyRevenuePoint>(12);
            for (var i = 11; i >= 0; i--)
            {
                var monthStart = currentMonth.AddMonths(-i);
                var monthEnd = monthStart.AddMonths(1).AddDays(-1);
                var activeInMonth = companies.Where(c =>
                    c.IsActive && c.Status == CompanyStatus.Active
                    && c.SubscriptionStart.Date <= monthEnd
                    && c.SubscriptionEnd.Date >= monthStart).ToList();
                var rev = activeInMonth.Sum(c => feeByPlan.TryGetValue(c.PlanCode, out var f) ? f : 0m);
                revenueSeries.Add(new MonthlyRevenuePoint(
                    monthStart.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                    rev,
                    activeInMonth.Count));
            }

            return new MasterDashboard(
                today,
                totalTenants,
                activeTenants,
                expiringSoon,
                expiredOrSuspended,
                monthlyRevenue,
                byPlan,
                revenueSeries);
        }
    }
}
