using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.FollowUps;
using Aperture.Domain.Models.Home;
using Aperture.Domain.Models.Retention;
using Aperture.Domain.Models.Sales;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using static Aperture.Infrastructure.Repositories.RepoHelpers;
using static Aperture.Infrastructure.Repositories.SharedQueryHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class HomeRepository : IHomeRepository
    {
        public const int Rows = 8;

        private readonly ITenantDbContextFactory _factory;

        public HomeRepository(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<RepoResult<HomeResponse>> BuildHomeDataAsync(
            int companyId, Actor actor, bool isStandardOrUp, int? branchId, CancellationToken ct = default)
        {
            var admin = actor.Role == AppRoles.AdminClient;
            var numbers = actor.Role != AppRoles.Staff;
            var lists = !admin;
            var scope = actor.Role == AppRoles.Staff ? FollowUpRepository.Mine : FollowUpRepository.Everyone;
            var now = StoreClock.Now;
            var today = now.Date;
            var monthStart = new DateTime(today.Year, today.Month, 1);

            await using var db1 = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db1, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<HomeResponse>.Fail(scopeErr);

            // PERF-06: up to three parallel DbContexts for Home in one request
            await using var db2 = await _factory.CreateAsync(companyId);
            await using var db3 = lists ? await _factory.CreateAsync(companyId) : null;
            var settings = await GetSettingsAsync(db1);
            var ask = new FollowUpRepository.Ask(actor, scope == FollowUpRepository.Mine, null, settings, isStandardOrUp, now, scopeBranch);

            async Task<(FollowUpCounts, HomeCounts?, List<FollowUpRepository.ComplaintRow>, List<FollowUpRepository.ReadyRow>)> First()
            {
                var (counts, home) = await FollowUpRepository.CountsAsync(db1, ask, numbers, monthStart, ct);
                if (!lists) return (counts, home, new(), new());
                var cmp = counts.Complaints > 0 ? await FollowUpRepository.ComplaintPageAsync(db1, ask, 1, Rows, ct) : new List<FollowUpRepository.ComplaintRow>();
                var rdy = counts.ReadyToCall > 0 ? await FollowUpRepository.ReadyPageAsync(db1, ask, 1, Rows, ct) : new List<FollowUpRepository.ReadyRow>();
                return (counts, home, cmp, rdy);
            }
            async Task<(List<FollowUpRepository.InquiryRow>, List<RetentionActionView>, (decimal, decimal))> Second()
            {
                var inquiries = lists ? await FollowUpRepository.InquiryPageAsync(db2, ask, 1, Rows, ct) : new();
                var due = lists ? await FollowUpRepository.DuePageAsync(db2, ask, 1, Rows, ct) : new();
                var sales = numbers ? await MonthSalesAsync(db2, monthStart, scopeBranch, ct) : (0m, 0m);
                return (inquiries, due, sales);
            }
            async Task<(SaleTotals, List<SaleSummary>)> Third()
            {
                if (db3 == null) return (new SaleTotals(0, 0.00m), new());
                var rows = SaleRows(db3, today, today, status: SaleStatus.Recorded, branchId: scopeBranch);
                return (await SaleTotalsAsync(rows, ct), await SalePageAsync(rows, 1, Rows, ct));
            }

            var first = First();
            var second = Second();
            var third = Third();
            await Task.WhenAll(first, second, third);
            var (c, h, complaints, ready) = await first;
            var (inquiries, due, (salesNow, salesBefore)) = await second;
            var (todayTotals, todayRows) = await third;
            var empty = new List<FollowUpRepository.ComplaintRow>();
            var branchName = h?.BranchName ?? (scopeBranch == null ? "All branches" : $"Branch {scopeBranch.Value}");

            return RepoResult<HomeResponse>.Ok(new HomeResponse(
                numbers && h != null
                    ? new HomeNumbers(salesNow, salesBefore, h.NewThisMonth, h.NewLastMonth, h.OpenComplaints, h.WaitingForStock)
                    : null,
                lists ? FollowUpRepository.Answer(scope, ask, c, complaints, ready, inquiries, due) : null,
                lists ? new HomeTodaySales(todayRows, todayTotals.Count, todayTotals.Amount) : null,
                FollowUpRepository.Answer(scope, ask, c, empty, new(), new(), new()),
                scopeBranch,
                branchName));
        }
    }
}
