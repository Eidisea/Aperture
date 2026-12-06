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
            tenant.MapGet("/reports/operational/preview", async (DateTime? from, DateTime? to, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                var end = (to ?? StoreClock.Today).Date;
                var start = (from ?? end.AddDays(-30)).Date;
                if (start > end) return BadRequest("The start date must be on or before the end date.");
                var until = end.AddDays(1);
                await using var db = await f.OpenAsync(u);
                var interactions = await db.Inquiries.CountAsync(x => x.CreatedAt >= start && x.CreatedAt < until)
                    + await db.Complaints.CountAsync(x => x.CreatedAt >= start && x.CreatedAt < until)
                    + await db.Feedback.CountAsync(x => x.CreatedAt >= start && x.CreatedAt < until);
                // the same receipts the PDF's sales table lists (GET /sales for the period): recorded and voided rows,
                // and the total of what was not voided
                var receipts = SalesEndpoints.SaleRows(db, start, end);
                var sales = await receipts.CountAsync();
                var voided = await receipts.CountAsync(r => r.Voided);
                var total = await receipts.SumAsync(r => (decimal?)r.RecordedTotal) ?? 0m;
                var openComplaints = await db.Complaints.CountAsync(x => x.Status != Aperture.domain.entities.ComplaintStatus.Resolved);
                return Results.Ok(new { from = start, to = end, interactions, sales, voidedSales = voided, salesTotal = total, openComplaints });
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
            tenant.MapGet("/reports/bi/preview", async (DateTime? from, DateTime? to, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (!u.IsStandardOrUp()) return Forbidden("The BI report comes with the Standard and Premium plans.");
                var end = (to ?? StoreClock.Today).Date;
                var start = (from ?? end.AddMonths(-12).AddDays(1)).Date;
                if (start > end) return BadRequest("The start date must be on or before the end date.");
                await using var db = await f.OpenAsync(u);
                var atRisk = await db.CustomerRisk.CountAsync(r => r.Segment == Aperture.domain.entities.RiskSegments.AtRisk);
                var lost = await db.CustomerRisk.CountAsync(r => r.Segment == Aperture.domain.entities.RiskSegments.Lost);
                var actions = await BiReport.ActionsIn(db, start, end).CountAsync();
                return Results.Ok(new { from = start, to = end, kpis = 7, graphs = BiEndpoints.GraphTitles.Length, atRisk, lost, actions });
            }).RequireAuthorization(Policies.ManagerOrAdmin);
        }
    }
}
