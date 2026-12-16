using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Retention;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class RiskRepository : IRiskRepository
    {
        private readonly ITenantDbContextFactory _factory;

        public RiskRepository(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<RepoResult<RiskListResponse>> ListAtRiskAsync(
            int companyId, Actor actor, string? segment, string? q, int? branchId,
            int? page, int? size, SortRequest sort, CancellationToken ct = default)
        {
            await using var db1 = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db1, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<RiskListResponse>.Fail(scopeErr);
            await using var db2 = await _factory.CreateAsync(companyId);
            await using var db3 = await _factory.CreateAsync(companyId);

            var pageTask = PagingExtensions.ToPagedAsync(Build(db1), Build(db2), page, size, ct);
            var countsQuery = from r in db3.CustomerRisk.AsNoTracking()
                              join c in db3.Customers.AsNoTracking() on r.CustomerId equals c.CustomerId
                              where scopeBranch == null || c.BranchId == scopeBranch.Value
                              select r;
            var countsTask = countsQuery.GroupBy(r => r.Segment)
                .Select(g => new { Segment = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Segment, x => x.Count, ct);
            try { await Task.WhenAll(pageTask, countsTask); }
            catch (Exception) when (ct.IsCancellationRequested)
            {
                // the screen changed while both reads ran: nobody is waiting, so end quietly with an empty list
                return RepoResult<RiskListResponse>.Ok(new RiskListResponse(new List<RiskRow>(), 0, new RiskSegmentCounts(0, 0, 0, 0)));
            }
            var page1 = await pageTask;
            var counts = await countsTask;
            int n(string s) => counts.TryGetValue(s, out var v) ? v : 0;
            return RepoResult<RiskListResponse>.Ok(new RiskListResponse(
                page1.Items, page1.Total,
                new RiskSegmentCounts(n(RiskSegments.AtRisk), n(RiskSegments.Lost), n(RiskSegments.New), n(RiskSegments.Active))));

            IQueryable<RiskRow> Build(TenantCrmDbContext db)
            {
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
                    db.RetentionActions.Where(a => a.CustomerId == x.r.CustomerId && a.Status == RetentionStatus.Pending).Select(a => a.ActionType!.Name).FirstOrDefault(),
                    x.r.MatchedRuleId,
                    db.RetentionRules.Where(k => k.RuleId == x.r.MatchedRuleId).Select(k => k.Name).FirstOrDefault(),
                    db.RetentionRules.Where(k => k.RuleId == x.r.MatchedRuleId).Select(k => k.RecommendedActionTypeId).FirstOrDefault(),
                    db.RetentionRules.Where(k => k.RuleId == x.r.MatchedRuleId).Select(k => k.DefaultTemplateId).FirstOrDefault()));
            }
        }
    }
}
