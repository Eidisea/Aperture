using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Reports;
using Aperture.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;
using static Aperture.Infrastructure.Repositories.SharedQueryHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class ReportRepository : IReportRepository
    {
        private readonly ITenantDbContextFactory _factory;

        public ReportRepository(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<RepoResult<OperationalReportData>> LoadOperationalDataAsync(
            int companyId, Actor actor, DateTime start, DateTime end, int? branchId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<OperationalReportData>.Fail(scopeErr);
            var branchName = await ResolveBranchNameAsync(db, scopeBranch, ct);
            var endExclusive = end.AddDays(1);

            var inquiries = await db.Inquiries.AsNoTracking()
                .Where(x => (scopeBranch == null || x.BranchId == scopeBranch.Value) && x.CreatedAt >= start && x.CreatedAt < endExclusive)
                .GroupBy(x => x.Status).Select(g => new KeyCount(g.Key, g.Count())).ToListAsync(ct);
            var inquiriesByChannel = await db.Inquiries.AsNoTracking()
                .Where(x => (scopeBranch == null || x.BranchId == scopeBranch.Value) && x.CreatedAt >= start && x.CreatedAt < endExclusive)
                .GroupBy(x => x.Channel).Select(g => new KeyCount(g.Key, g.Count())).ToListAsync(ct);
            var complaints = await db.Complaints.AsNoTracking()
                .Where(x => (scopeBranch == null || x.BranchId == scopeBranch.Value) && x.CreatedAt >= start && x.CreatedAt < endExclusive)
                .GroupBy(x => x.Status).Select(g => new KeyCount(g.Key, g.Count())).ToListAsync(ct);
            var feedback = await db.Feedback.AsNoTracking()
                .Where(x => (scopeBranch == null || x.BranchId == scopeBranch.Value) && x.CreatedAt >= start && x.CreatedAt < endExclusive)
                .Select(x => (int)x.Rating).ToListAsync(ct);
            var openComplaints = await db.Complaints.AsNoTracking()
                .Where(x => (scopeBranch == null || x.BranchId == scopeBranch.Value) && x.Status != ComplaintStatus.Resolved)
                .OrderByDescending(x => x.Priority == ComplaintPriority.High).ThenBy(x => x.CreatedAt)
                .Select(x => new OpenComplaintRow(x.ComplaintId, x.Customer!.CustomerName, x.ComplaintType!.Name,
                    x.Priority, x.Status, x.CreatedAt, x.Details))
                .ToListAsync(ct);
            var rawSales = await SaleRows(db, start, end, branchId: scopeBranch)
                .OrderBy(r => r.PurchaseDate).ThenBy(r => r.PurchaseId).ToListAsync(ct);
            var sales = rawSales.Select(s => new OperationalSaleRow(
                s.PurchaseDate, s.ReceiptNo, s.CustomerName, s.Items, s.PaymentMethod, s.Total, s.RecordedTotal, s.Status, s.Voided)).ToList();

            return RepoResult<OperationalReportData>.Ok(new OperationalReportData(
                branchName, inquiries, inquiriesByChannel, complaints, feedback, openComplaints, sales));
        }

        public async Task<RepoResult<OperationalPreviewResponse>> GetOperationalPreviewAsync(
            int companyId, Actor actor, DateTime start, DateTime end, int? branchId, CancellationToken ct = default)
        {
            var until = end.AddDays(1);
            await using var db1 = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db1, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<OperationalPreviewResponse>.Fail(scopeErr);
            await using var db2 = await _factory.CreateAsync(companyId);
            var countsTask = db1.TenantSettings.AsNoTracking().Take(1)
                .Select(_ => new
                {
                    Interactions = db1.Inquiries.Count(x => (scopeBranch == null || x.BranchId == scopeBranch.Value) && x.CreatedAt >= start && x.CreatedAt < until)
                        + db1.Complaints.Count(x => (scopeBranch == null || x.BranchId == scopeBranch.Value) && x.CreatedAt >= start && x.CreatedAt < until)
                        + db1.Feedback.Count(x => (scopeBranch == null || x.BranchId == scopeBranch.Value) && x.CreatedAt >= start && x.CreatedAt < until),
                    OpenComplaints = db1.Complaints.Count(x => (scopeBranch == null || x.BranchId == scopeBranch.Value) && x.Status != ComplaintStatus.Resolved)
                }).FirstOrDefaultAsync(ct);
            var salesTask = SaleRows(db2, start, end, branchId: scopeBranch).GroupBy(r => 1)
                .Select(g => new
                {
                    Sales = g.Count(),
                    Voided = g.Count(r => r.Voided),
                    Total = g.Sum(r => (decimal?)r.RecordedTotal) ?? 0m
                }).FirstOrDefaultAsync(ct);
            await Task.WhenAll(countsTask, salesTask);
            var c = await countsTask;
            var s = await salesTask;
            return RepoResult<OperationalPreviewResponse>.Ok(new OperationalPreviewResponse(
                start, end, c?.Interactions ?? 0, s?.Sales ?? 0, s?.Voided ?? 0, s?.Total ?? 0m, c?.OpenComplaints ?? 0));
        }

        public async Task<RepoResult<BiReportData>> LoadBiReportDataAsync(
            int companyId, Actor actor, DateTime start, DateTime end, int? branchId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<BiReportData>.Fail(scopeErr);
            var branchName = await ResolveBranchNameAsync(db, scopeBranch, ct);
            var until = end.AddDays(1);

            var atRisk = await (from r in db.CustomerRisk.AsNoTracking()
                                join c in db.Customers.AsNoTracking() on r.CustomerId equals c.CustomerId
                                where (scopeBranch == null || c.BranchId == scopeBranch.Value)
                                   && (r.Segment == RiskSegments.AtRisk || r.Segment == RiskSegments.Lost)
                                orderby r.LifetimeValue descending, c.CustomerName
                                select new AtRiskRow(c.CustomerName, r.Segment, r.LifetimeValue, r.Reasons)).ToListAsync(ct);

            var actions = await db.RetentionActions.AsNoTracking()
                .Where(a => (scopeBranch == null || a.BranchId == scopeBranch.Value)
                    && ((a.CreatedAt >= start && a.CreatedAt < until) || (a.OutcomeAt >= start && a.OutcomeAt < until)))
                .OrderBy(a => a.CreatedAt)
                .Select(a => new ActionRow(a.CreatedAt, a.Customer!.CustomerName, a.ActionType!.Name, a.InsightSource, a.Justification,
                    a.AssignedToUser != null ? a.AssignedToUser.FullName : "", a.Status, a.OutcomeNotes, a.OutcomeAt))
                .ToListAsync(ct);

            return RepoResult<BiReportData>.Ok(new BiReportData(branchName, scopeBranch, atRisk, actions));
        }

        public async Task<RepoResult<BiPreviewResponse>> GetBiPreviewAsync(
            int companyId, Actor actor, DateTime start, DateTime end, int? branchId, int graphCount, CancellationToken ct = default)
        {
            var until = end.AddDays(1);
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<BiPreviewResponse>.Fail(scopeErr);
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
            return RepoResult<BiPreviewResponse>.Ok(new BiPreviewResponse(
                start, end, 7, graphCount, row?.AtRisk ?? 0, row?.Lost ?? 0, row?.Actions ?? 0));
        }
    }
}
