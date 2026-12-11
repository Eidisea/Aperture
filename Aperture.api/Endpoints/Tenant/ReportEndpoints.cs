using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Aperture.api.Auth;
using Aperture.api.Services;
using Aperture.api.Reports;
using Aperture.infrastructure.services;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    /// <summary>L1-R6: the locked operational PDF, built in the API (PDFsharp / MigraDoc).</summary>
    public static class ReportEndpoints
    {
        public static void MapReportEndpoints(this RouteGroupBuilder tenant)
        {
            tenant.MapGet("/reports/operational", async (DateTime? from, DateTime? to, ITenantDbContextFactory f,
                ClaimsPrincipal u, IConfiguration config) =>
            {
                var end = (to ?? StoreClock.Today).Date;
                var start = (from ?? end.AddDays(-30)).Date;
                if (start > end) return BadRequest("The start date must be on or before the end date.");

                await using var db = await f.OpenAsync(u);
                var pdf = await OperationalReport.BuildAsync(db, u.GetCompanyName(), start, end, u.GetFullName(),
                    config["Reports:OwnerPassword"]);
                var file = $"Operational report {start:yyyy-MM-dd} to {end:yyyy-MM-dd}.pdf";
                return Results.File(pdf, "application/pdf", file);
            }).RequireAuthorization(Policies.ManagerOrAdmin);

            // The Reports preview line (plan 5.10): "42 interactions · 27 sales · ₱318,400.00" for the period.
            // Collapsed from 7 sequential queries into 2 parallel contexts (1 scalar-subquery SELECT + 1 grouped SaleRows aggregate).
            tenant.MapGet("/reports/operational/preview", async (DateTime? from, DateTime? to, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                var end = (to ?? StoreClock.Today).Date;
                var start = (from ?? end.AddDays(-30)).Date;
                if (start > end) return BadRequest("The start date must be on or before the end date.");
                var until = end.AddDays(1);
                await using var db1 = await f.OpenAsync(u);
                await using var db2 = await f.OpenAsync(u);
                var countsTask = db1.TenantSettings.AsNoTracking().Take(1)
                    .Select(_ => new
                    {
                        Interactions = db1.Inquiries.Count(x => x.CreatedAt >= start && x.CreatedAt < until)
                            + db1.Complaints.Count(x => x.CreatedAt >= start && x.CreatedAt < until)
                            + db1.Feedback.Count(x => x.CreatedAt >= start && x.CreatedAt < until),
                        OpenComplaints = db1.Complaints.Count(x => x.Status != Aperture.domain.entities.ComplaintStatus.Resolved)
                    }).FirstOrDefaultAsync(ct);
                var salesTask = SalesEndpoints.SaleRows(db2, start, end).GroupBy(r => 1)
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
            }).RequireAuthorization(Policies.ManagerOrAdmin);

            // ---------- BI report (UC-05, Lab 2 Phase 14): Standard and up, the same lock as the operational report ----------
            tenant.MapGet("/reports/bi", async (DateTime? from, DateTime? to, ITenantDbContextFactory f, BiService bi, ClaimsPrincipal u,
                IConfiguration config, CancellationToken ct) =>
            {
                if (!u.IsStandardOrUp()) return Forbidden("The BI report comes with the Standard and Premium plans.");
                var end = (to ?? StoreClock.Today).Date;
                var start = (from ?? end.AddMonths(-12).AddDays(1)).Date;
                if (start > end) return BadRequest("The start date must be on or before the end date.");
                var summary = await bi.BuildAsync(u, start, end, ct);
                await using var db = await f.OpenAsync(u);
                var pdf = await BiReport.BuildAsync(db, summary, u.GetCompanyName(), start, end, u.GetFullName(), config["Reports:OwnerPassword"]);
                return Results.File(pdf, "application/pdf", $"BI report {start:yyyy-MM-dd} to {end:yyyy-MM-dd}.pdf");
            }).RequireAuthorization(Policies.ManagerOrAdmin);

            // The Reports preview line for BI: "7 KPIs · 6 graphs · 11 at risk · 3 lost · 13 actions".
            // Collapsed from 3 sequential queries into 1 scalar-subquery SELECT.
            tenant.MapGet("/reports/bi/preview", async (DateTime? from, DateTime? to, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                if (!u.IsStandardOrUp()) return Forbidden("The BI report comes with the Standard and Premium plans.");
                var end = (to ?? StoreClock.Today).Date;
                var start = (from ?? end.AddMonths(-12).AddDays(1)).Date;
                if (start > end) return BadRequest("The start date must be on or before the end date.");
                var until = end.AddDays(1);
                await using var db = await f.OpenAsync(u);
                var row = await db.TenantSettings.AsNoTracking().Take(1)
                    .Select(_ => new
                    {
                        AtRisk = db.CustomerRisk.Count(r => r.Segment == Aperture.domain.entities.RiskSegments.AtRisk),
                        Lost = db.CustomerRisk.Count(r => r.Segment == Aperture.domain.entities.RiskSegments.Lost),
                        Actions = db.RetentionActions.Count(a => (a.CreatedAt >= start && a.CreatedAt < until) || (a.OutcomeAt >= start && a.OutcomeAt < until))
                    }).FirstOrDefaultAsync(ct);
                return Results.Ok(new
                {
                    from = start, to = end, kpis = 7, graphs = BiEndpoints.GraphTitles.Length,
                    atRisk = row?.AtRisk ?? 0, lost = row?.Lost ?? 0, actions = row?.Actions ?? 0
                });
            }).RequireAuthorization(Policies.ManagerOrAdmin);
        }
    }
}
