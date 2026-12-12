using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Api.Reports;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>UC-05: locked operational &amp; BI PDF reports and preview counts.</summary>
    public sealed class ReportService
    {
        private readonly ITenantDbContextFactory _factory;
        private readonly BiService _bi;
        private readonly IConfiguration _config;

        public ReportService(ITenantDbContextFactory factory, BiService bi, IConfiguration config)
        {
            _factory = factory;
            _bi = bi;
            _config = config;
        }

        public async Task<IResult> OperationalPdfAsync(DateTime? from, DateTime? to, int? branchId, ClaimsPrincipal u, CancellationToken ct)
        {
            var (start, end, error) = DateRange(from, to, 30);
            if (error != null) return error;

            await using var db = await _factory.OpenAsync(u);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
            if (scopeErr != null) return scopeErr;
            var branchName = await ResolveBranchNameAsync(db, scopeBranch, ct);
            var pdf = await OperationalReport.BuildAsync(db, u.GetCompanyName(), start, end, u.GetFullName(),
                _config["Reports:OwnerPassword"], scopeBranch, branchName);
            var file = $"Operational report {start:yyyy-MM-dd} to {end:yyyy-MM-dd}.pdf";
            return Results.File(pdf, "application/pdf", file);
        }

        public async Task<IResult> OperationalPreviewAsync(DateTime? from, DateTime? to, int? branchId, ClaimsPrincipal u, CancellationToken ct)
        {
            var (start, end, error) = DateRange(from, to, 30);
            if (error != null) return error;
            var until = end.AddDays(1);
            await using var db1 = await _factory.OpenAsync(u);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db1, u, branchId, ct);
            if (scopeErr != null) return scopeErr;
            await using var db2 = await _factory.OpenAsync(u);
            var countsTask = db1.TenantSettings.AsNoTracking().Take(1)
                .Select(_ => new
                {
                    Interactions = db1.Inquiries.Count(x => (scopeBranch == null || x.BranchId == scopeBranch.Value) && x.CreatedAt >= start && x.CreatedAt < until)
                        + db1.Complaints.Count(x => (scopeBranch == null || x.BranchId == scopeBranch.Value) && x.CreatedAt >= start && x.CreatedAt < until)
                        + db1.Feedback.Count(x => (scopeBranch == null || x.BranchId == scopeBranch.Value) && x.CreatedAt >= start && x.CreatedAt < until),
                    OpenComplaints = db1.Complaints.Count(x => (scopeBranch == null || x.BranchId == scopeBranch.Value) && x.Status != ComplaintStatus.Resolved)
                }).FirstOrDefaultAsync(ct);
            var salesTask = Aperture.Infrastructure.Repositories.SharedQueryHelpers.SaleRows(db2, start, end, branchId: scopeBranch).GroupBy(r => 1)
                .Select(g => new
                {
                    Sales = g.Count(),
                    Voided = g.Count(r => r.Voided),
                    Total = g.Sum(r => (decimal?)r.RecordedTotal) ?? 0m
                }).FirstOrDefaultAsync(ct);
            await Task.WhenAll(countsTask, salesTask);
            var c = await countsTask;
            var s = await salesTask;
            return Results.Ok(new
            {
                from = start, to = end,
                interactions = c?.Interactions ?? 0,
                sales = s?.Sales ?? 0,
                voidedSales = s?.Voided ?? 0,
                salesTotal = s?.Total ?? 0m,
                openComplaints = c?.OpenComplaints ?? 0
            });
        }

        public async Task<IResult> BiPdfAsync(DateTime? from, DateTime? to, int? branchId, ClaimsPrincipal u, CancellationToken ct)
        {
            if (!u.IsStandardOrUp()) return Forbidden("The BI report comes with the Standard and Premium plans.");
            var (start, end, error) = DateRangeMonths(from, to, 12);
            if (error != null) return error;
            await using var db = await _factory.OpenAsync(u);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
            if (scopeErr != null) return scopeErr;
            var branchName = await ResolveBranchNameAsync(db, scopeBranch, ct);
            var summary = await _bi.BuildAsync(u, start, end, scopeBranch, ct);
            var pdf = await BiReport.BuildAsync(db, summary, u.GetCompanyName(), start, end, u.GetFullName(),
                _config["Reports:OwnerPassword"], scopeBranch, branchName);
            return Results.File(pdf, "application/pdf", $"BI report {start:yyyy-MM-dd} to {end:yyyy-MM-dd}.pdf");
        }

        public async Task<IResult> BiPreviewAsync(DateTime? from, DateTime? to, int? branchId, ClaimsPrincipal u, CancellationToken ct)
        {
            if (!u.IsStandardOrUp()) return Forbidden("The BI report comes with the Standard and Premium plans.");
            var (start, end, error) = DateRangeMonths(from, to, 12);
            if (error != null) return error;
            var until = end.AddDays(1);
            await using var db = await _factory.OpenAsync(u);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
            if (scopeErr != null) return scopeErr;
            var row = await db.TenantSettings.AsNoTracking().Take(1)
                .Select(_ => new
                {
                    AtRisk = (from r in db.CustomerRisk join c in db.Customers on r.CustomerId equals c.CustomerId
                              where (scopeBranch == null || c.BranchId == scopeBranch.Value) && r.Segment == RiskSegments.AtRisk
                              select r).Count(),
                    Lost = (from r in db.CustomerRisk join c in db.Customers on r.CustomerId equals c.CustomerId
                            where (scopeBranch == null || c.BranchId == scopeBranch.Value) && r.Segment == RiskSegments.Lost
                            select r).Count(),
                    Actions = db.RetentionActions.Count(a => (scopeBranch == null || a.BranchId == scopeBranch.Value)
                        && ((a.CreatedAt >= start && a.CreatedAt < until) || (a.OutcomeAt >= start && a.OutcomeAt < until)))
                }).FirstOrDefaultAsync(ct);
            return Results.Ok(new
            {
                from = start, to = end, kpis = 7, graphs = BiService.GraphTitles.Length,
                atRisk = row?.AtRisk ?? 0, lost = row?.Lost ?? 0, actions = row?.Actions ?? 0
            });
        }
    }
}
