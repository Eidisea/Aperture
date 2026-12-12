using System.Globalization;
using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Master;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class MasterDashboardRepository : IMasterDashboardRepository
    {
        private readonly MasterCrmDbContext _master;

        public MasterDashboardRepository(MasterCrmDbContext master) => _master = master;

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
