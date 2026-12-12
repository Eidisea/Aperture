using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>
    /// Lab 2, Phase 11 (UC-07 input): who we may be losing, from dbo.vw_CustomerRisk, sorted by lifetime value.
    /// Standard and up only (403 on Basic); Manager and Admin Client.
    /// </summary>
    public sealed class RiskService
    {
        private static readonly string[] RiskSortKeys = { "lifetimeValue", "daysSinceLast", "customerName", "lastSaleAt", "segment" };

        private readonly ITenantDbContextFactory _factory;

        public RiskService(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<IResult> ListAsync(string? segment, string? q, int? branchId, int? page, int? size,
            string? sortBy, string? sortDir, ClaimsPrincipal u, CancellationToken ct)
        {
            if (!u.IsStandardOrUp()) return Forbidden("At-risk customers come with the Standard and Premium plans.");
            if (!TryParseSort(sortBy, sortDir, RiskSortKeys, true, out var sort, out var sortErr)) return sortErr!;
            await using var db1 = await _factory.OpenAsync(u);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db1, u, branchId, ct);
            if (scopeErr != null) return scopeErr;
            await using var db2 = await _factory.OpenAsync(u);
            await using var db3 = await _factory.OpenAsync(u);
            var pageTask = TenantApi.ToPagedAsync(Build(db1), Build(db2), page, size, ct);
            var countsQuery = from r in db3.CustomerRisk.AsNoTracking()
                              join c in db3.Customers.AsNoTracking() on r.CustomerId equals c.CustomerId
                              where scopeBranch == null || c.BranchId == scopeBranch.Value
                              select r;
            var countsTask = countsQuery.GroupBy(r => r.Segment)
                .Select(g => new { Segment = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Segment, x => x.Count, ct);
            await Task.WhenAll(pageTask, countsTask);
            var page1 = await pageTask;
            var counts = await countsTask;
            int n(string s) => counts.TryGetValue(s, out var v) ? v : 0;
            return Results.Ok(new
            {
                items = page1.Items, total = page1.Total,
                counts = new { atRisk = n(RiskSegments.AtRisk), lost = n(RiskSegments.Lost), @new = n(RiskSegments.New), active = n(RiskSegments.Active) }
            });

            IQueryable<RiskRow> Build(TenantCrmDbContext db)
            {
                // Store-wide invariant: LifetimeValue, Segment, DaysSinceLast come from vw_CustomerRisk store-wide;
                // branch scoping filters customers by their home branch (Customers.BranchId).
                var rows = from r in db.CustomerRisk.AsNoTracking()
                           join c in db.Customers.AsNoTracking() on r.CustomerId equals c.CustomerId
                           where scopeBranch == null || c.BranchId == scopeBranch.Value
                           select new { r, c.CustomerName, c.ContactNumber };
                var seg = Clean(segment);
                if (seg == "Both") rows = rows.Where(x => x.r.Segment == RiskSegments.AtRisk || x.r.Segment == RiskSegments.Lost);
                else if (seg != null) rows = rows.Where(x => x.r.Segment == seg);
                if (Clean(q) is string term)
                {
                    var phoneDigits = MobileNumber.SearchDigits(term);
                    rows = rows.Where(x => x.CustomerName.Contains(term)
                        || (x.ContactNumber != null && (x.ContactNumber.Contains(term)
                            || (phoneDigits != null && x.ContactNumber.Replace(" ", "").Replace("-", "").Replace("(", "")
                                .Replace(")", "").Replace("+", "").Replace(".", "").Contains(phoneDigits)))));
                }

                var ordered = sort.Key switch
                {
                    "daysSinceLast" => sort.Descending ? rows.OrderByDescending(x => x.r.DaysSinceLast).ThenBy(x => x.CustomerName) : rows.OrderBy(x => x.r.DaysSinceLast).ThenBy(x => x.CustomerName),
                    "customerName" => sort.Descending ? rows.OrderByDescending(x => x.CustomerName) : rows.OrderBy(x => x.CustomerName),
                    "lastSaleAt" => sort.Descending ? rows.OrderByDescending(x => x.r.LastSaleAt).ThenBy(x => x.CustomerName) : rows.OrderBy(x => x.r.LastSaleAt).ThenBy(x => x.CustomerName),
                    "segment" => sort.Descending ? rows.OrderByDescending(x => x.r.Segment).ThenByDescending(x => x.r.LifetimeValue) : rows.OrderBy(x => x.r.Segment).ThenByDescending(x => x.r.LifetimeValue),
                    "lifetimeValue" => sort.Descending ? rows.OrderByDescending(x => x.r.LifetimeValue).ThenBy(x => x.CustomerName) : rows.OrderBy(x => x.r.LifetimeValue).ThenBy(x => x.CustomerName),
                    _ => sort.Descending ? rows.OrderByDescending(x => x.r.LifetimeValue).ThenBy(x => x.CustomerName) : rows.OrderBy(x => x.r.LifetimeValue).ThenBy(x => x.CustomerName)
                };
                return ordered.Select(x => new RiskRow(x.r.CustomerId, x.CustomerName, x.ContactNumber, x.r.Segment, x.r.LifetimeValue,
                    x.r.FirstSaleAt, x.r.LastSaleAt, x.r.Receipts, x.r.DaysSinceLast, x.r.ExpectedCycleDays, x.r.CycleSource,
                    x.r.Overdue, x.r.OpenComplaintPastLimit, x.r.RecentAvgRating, x.r.Reasons,
                    db.RetentionActions.Where(a => a.CustomerId == x.r.CustomerId && a.Status == RetentionStatus.Pending).Select(a => (int?)a.ActionId).FirstOrDefault(),
                    db.RetentionActions.Where(a => a.CustomerId == x.r.CustomerId && a.Status == RetentionStatus.Pending).Select(a => a.ActionType!.Name).FirstOrDefault()));
            }
        }
    }
}
