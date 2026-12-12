using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>
    /// Home in one request (plan task 4.4, PERF-02): the numbers (Manager, Admin Client), Needs you today (8 rows, Staff and
    /// Manager), today's sales (8 rows, Staff and Manager) and the follow-up counts for the shell's badge. The same definitions
    /// as the ten calls it replaces: sales are recorded sales only; new customers count inactive ones too; open complaints and
    /// waiting-for-stock are store-wide; the follow-ups are the caller's default scope (Staff: mine, everyone else: everyone).
    /// Up to three contexts run at the same time; Admin Client's setup reminders stay their own call.
    /// </summary>
    public sealed class HomeService
    {
        public const int Rows = 8;

        private readonly ITenantDbContextFactory _factory;

        public HomeService(ITenantDbContextFactory factory) => _factory = factory;

        public Task<IResult> BuildAsync(ClaimsPrincipal u, int? branchId, CancellationToken ct) =>
            BuildAsync(_factory, u, branchId, ct);

        public static async Task<IResult> BuildAsync(ITenantDbContextFactory f, ClaimsPrincipal u, int? branchId, CancellationToken ct)
        {
            var admin = u.IsInRole(AppRoles.AdminClient);
            var numbers = !u.IsInRole(AppRoles.Staff);   // Manager and Admin Client
            var lists = !admin;                          // Needs you today and today's sales
            var scope = FollowUpAsk.DefaultScope(u);
            var now = StoreClock.Now;
            var today = now.Date;
            var monthStart = new DateTime(today.Year, today.Month, 1);

            await using var db1 = await f.OpenAsync(u);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db1, u, branchId, ct);
            if (scopeErr != null) return scopeErr;

            await using var db2 = await f.OpenAsync(u);
            await using var db3 = lists ? await f.OpenAsync(u) : null;
            var settings = await Aperture.Infrastructure.Repositories.RepoHelpers.GetSettingsAsync(db1);
            var ask = new FollowUpAsk(u.Actor(), scope == FollowUpService.Mine, null, settings, u.IsStandardOrUp(), now, scopeBranch);

            // db1: the counts (with Home's plain counts) in one statement, then the complaint and ready rows
            async Task<(FollowUpCounts, HomeCounts?, List<FollowUpService.ComplaintRow>, List<FollowUpService.ReadyRow>)> First()
            {
                var (counts, home) = await FollowUpService.CountsAsync(db1, ask, numbers, monthStart, ct);
                if (!lists) return (counts, home, new(), new());
                var cmp = counts.Complaints > 0 ? await FollowUpService.ComplaintPageAsync(db1, ask, 1, Rows, ct) : new List<FollowUpService.ComplaintRow>();
                var rdy = counts.ReadyToCall > 0 ? await FollowUpService.ReadyPageAsync(db1, ask, 1, Rows, ct) : new List<FollowUpService.ReadyRow>();
                return (counts, home, cmp, rdy);
            }
            // db2: the inquiry and retention rows, then this month's and last month's sales
            async Task<(List<FollowUpService.InquiryRow>, List<RetentionActionView>, (decimal, decimal))> Second()
            {
                var inquiries = lists ? await FollowUpService.InquiryPageAsync(db2, ask, 1, Rows, ct) : new();
                var due = lists ? await FollowUpService.DuePageAsync(db2, ask, 1, Rows, ct) : new();
                var sales = numbers ? await SalesService.MonthSalesAsync(db2, monthStart, scopeBranch, ct) : (0m, 0m);
                return (inquiries, due, sales);
            }
            // db3: today's recorded sales, the count and amount in one statement, then the first rows
            async Task<(SaleTotals, List<SaleSummary>)> Third()
            {
                if (db3 == null) return (new SaleTotals(0, 0.00m), new());
                var rows = SalesService.SaleRows(db3, today, today, status: SaleStatus.Recorded, branchId: scopeBranch);
                return (await SalesService.TotalsAsync(rows, ct), await SalesService.PageAsync(rows, 1, Rows, ct));
            }

            var first = First();
            var second = Second();
            var third = Third();
            await Task.WhenAll(first, second, third);
            var (c, h, complaints, ready) = await first;
            var (inquiries, due, (salesNow, salesBefore)) = await second;
            var (todayTotals, todayRows) = await third;
            var empty = new List<FollowUpService.ComplaintRow>();
            var branchName = h?.BranchName ?? (scopeBranch == null ? "All branches" : $"Branch {scopeBranch.Value}");

            return Results.Ok(new
            {
                numbers = numbers && h != null
                    ? new
                    {
                        salesThisMonth = salesNow, salesLastMonth = salesBefore,
                        newThisMonth = h.NewThisMonth, newLastMonth = h.NewLastMonth,
                        openComplaints = h.OpenComplaints, waitingForStock = h.WaitingForStock
                    }
                    : null,
                needs = lists ? FollowUpService.Answer(scope, ask, c, complaints, ready, inquiries, due) : null,
                todaySales = lists ? new { items = todayRows, total = todayTotals.Count, totalAmount = todayTotals.Amount } : null,
                counts = FollowUpService.Answer(scope, ask, c, empty, new(), new(), new()),
                branchId = scopeBranch,
                branchName
            });
        }
    }
}
