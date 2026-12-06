using Aperture.api.Auth;
using System.Security.Claims;
using Aperture.domain.entities;
using Aperture.infrastructure.identity;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    public sealed record ComplaintFollowUp(int ComplaintId, int CustomerId, string CustomerName, string? ContactNumber,
        string ComplaintType, string Priority, string Details, string Status, string? ReceiptNo, DateTime CreatedAt,
        int AgeDays, bool Overdue, string CreatedByName);

    public sealed record ReadyToCall(int InquiryId, int CustomerId, string CustomerName, string? ContactNumber, int ProductId,
        string ItemName, int QuantityOnHand, string WaitlistStatus, DateTime WaitingSince, int WaitedDays, string CreatedByName);

    public sealed record InquiryFollowUp(int InquiryId, int CustomerId, string CustomerName, string? ContactNumber,
        string Subject, string? ItemName, DateTime CreatedAt, int AgeDays, string CreatedByName);

    /// <summary>
    /// Follow-ups (plan 5.3): work that needs someone to act now, computed and never stored. Three groups,
    /// each with its count: complaints to resolve, ready to call (back in stock with people waiting) and
    /// inquiries still Open past the store's follow-up days. scope: "mine" (what I logged) or "everyone";
    /// Staff default to mine, everyone else to everyone. Each group is paged the same way (page, size).
    /// </summary>
    public static class FollowUpEndpoints
    {
        public const string Mine = "mine", Everyone = "everyone";

        public static void MapFollowUpEndpoints(this RouteGroupBuilder tenant)
        {
            tenant.MapGet("/follow-ups", async (string? scope, string? q, int? page, int? size, ITenantDbContextFactory f, ClaimsPrincipal u,
                CancellationToken ct) =>
            {
                var sc = (Clean(scope) ?? (u.IsInRole(AppRoles.Staff) ? Mine : Everyone)).ToLowerInvariant();
                if (sc is not (Mine or Everyone)) return BadRequest("scope must be mine or everyone.");
                var a = u.Actor();
                var mine = sc == Mine;
                var term = Clean(q);
                await using var db = await f.OpenAsync(u);
                var settings = await SettingsEndpoints.GetAsync(db);
                var now = DateTime.Now;
                var overdueBefore = now.AddDays(-settings.ComplaintTimeLimitDays);
                var inquiryBefore = now.AddDays(-settings.InquiryFollowUpDays);

                // ----- Complaints to resolve: not Resolved; overdue first, then High, then oldest -----
                var complaints = db.Complaints.AsNoTracking()
                    .Where(c => c.BranchId == a.BranchId && c.Status != ComplaintStatus.Resolved && (!mine || c.CreatedBy == a.UserId));
                if (term != null) complaints = complaints.Where(c => c.Customer!.CustomerName.Contains(term) || c.Details.Contains(term));
                var complaintPage = await complaints
                    .OrderBy(c => c.CreatedAt < overdueBefore ? 0 : 1)
                    .ThenBy(c => c.Priority == ComplaintPriority.High ? 0 : c.Priority == ComplaintPriority.Medium ? 1 : 2)
                    .ThenBy(c => c.CreatedAt)
                    .Select(c => new
                    {
                        c.ComplaintId, c.CustomerId, c.Customer!.CustomerName, c.Customer.ContactNumber, Type = c.ComplaintType!.Name,
                        c.Priority, c.Details, c.Status, c.ReceiptNo, c.CreatedAt, c.CreatedByName
                    }).ToPagedAsync(page, size, ct);

                // ----- Ready to call: on a waitlist (Waiting or Contacted) and the item is on hand now -----
                var ready = db.Inquiries.AsNoTracking()
                    .Where(x => x.BranchId == a.BranchId && x.ProductId != null
                        && (x.WaitlistStatus == WaitlistStatus.Waiting || x.WaitlistStatus == WaitlistStatus.Contacted)
                        && (!mine || x.CreatedBy == a.UserId))
                    .Select(x => new
                    {
                        x.InquiryId, x.CustomerId, x.Customer!.CustomerName, x.Customer.ContactNumber, ProductId = x.ProductId!.Value,
                        ItemName = x.Product!.ProductName, x.WaitlistStatus, x.CreatedAt, x.CreatedByName,
                        Qty = (int)(db.Inventories.Where(i => i.ProductId == x.ProductId && i.BranchId == a.BranchId)
                            .Select(i => (decimal?)i.QuantityOnHand).FirstOrDefault() ?? 0)
                    })
                    .Where(r => r.Qty > 0);
                if (term != null) ready = ready.Where(r => r.CustomerName.Contains(term) || r.ItemName.Contains(term));
                var readyPage = await ready.OrderBy(r => r.WaitlistStatus == WaitlistStatus.Waiting ? 0 : 1).ThenBy(r => r.CreatedAt)
                    .ToPagedAsync(page, size, ct);

                // ----- Inquiries to follow up: Open (not on a waitlist) past the follow-up days -----
                var inquiries = db.Inquiries.AsNoTracking()
                    .Where(x => x.BranchId == a.BranchId && x.Status == InquiryStatus.Open && x.WaitlistStatus == null
                        && x.CreatedAt < inquiryBefore && (!mine || x.CreatedBy == a.UserId));
                if (term != null) inquiries = inquiries.Where(x => x.Customer!.CustomerName.Contains(term) || x.Subject.Contains(term));
                var inquiryPage = await inquiries.OrderBy(x => x.CreatedAt)
                    .Select(x => new
                    {
                        x.InquiryId, x.CustomerId, x.Customer!.CustomerName, x.Customer.ContactNumber, x.Subject,
                        ItemName = x.Product != null ? x.Product.ProductName : null, x.CreatedAt, x.CreatedByName
                    }).ToPagedAsync(page, size, ct);

                int Days(DateTime from) => Math.Max(0, (int)(now.Date - from.Date).TotalDays);

                // Lab 2: retention actions due (pending, assigned to me, due within 2 days or past), Standard and up
                var dueQuery = u.IsStandardOrUp() ? RetentionEndpoints.DueFor(db, a.UserId) : db.RetentionActions.Where(x => false);
                if (term != null) dueQuery = dueQuery.Where(x => x.Customer!.CustomerName.Contains(term));
                var duePage = await RetentionEndpoints.Views(dueQuery.OrderBy(x => x.DueDate).ThenBy(x => x.ActionId), now.Date).ToPagedAsync(page, size, ct);
                return Results.Ok(new
                {
                    scope = sc,
                    settings = new { settings.InquiryFollowUpDays, settings.ComplaintTimeLimitDays },
                    total = complaintPage.Total + readyPage.Total + inquiryPage.Total + duePage.Total,
                    complaints = new
                    {
                        items = complaintPage.Items.Select(c => new ComplaintFollowUp(c.ComplaintId, c.CustomerId, c.CustomerName,
                            c.ContactNumber, c.Type, c.Priority, c.Details, c.Status, c.ReceiptNo, c.CreatedAt, Days(c.CreatedAt),
                            c.CreatedAt < overdueBefore, c.CreatedByName)).ToList(),
                        total = complaintPage.Total,
                        overdue = await complaints.CountAsync(c => c.CreatedAt < overdueBefore, ct)
                    },
                    readyToCall = new
                    {
                        items = readyPage.Items.Select(r => new ReadyToCall(r.InquiryId, r.CustomerId, r.CustomerName, r.ContactNumber,
                            r.ProductId, r.ItemName, r.Qty, r.WaitlistStatus!, r.CreatedAt, Days(r.CreatedAt), r.CreatedByName)).ToList(),
                        total = readyPage.Total
                    },
                    retentionDue = new { items = duePage.Items, total = duePage.Total },
                    inquiries = new
                    {
                        items = inquiryPage.Items.Select(x => new InquiryFollowUp(x.InquiryId, x.CustomerId, x.CustomerName,
                            x.ContactNumber, x.Subject, x.ItemName, x.CreatedAt, Days(x.CreatedAt), x.CreatedByName)).ToList(),
                        total = inquiryPage.Total
                    }
                });
            });
        }
    }
}
