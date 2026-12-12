using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>Who asks and which follow-ups they mean (scope, search, optional branch filter), with the store's settings.</summary>
    internal sealed record FollowUpAsk(Actor Actor, bool Mine, string? Term, TenantSetting Settings, bool Retention, DateTime Now,
        int? BranchId = null)
    {
        public DateTime OverdueBefore => Now.AddDays(-Settings.ComplaintTimeLimitDays);
        public DateTime InquiryBefore => Now.AddDays(-Settings.InquiryFollowUpDays);

        public static string DefaultScope(ClaimsPrincipal u) => u.IsInRole(AppRoles.Staff) ? FollowUpService.Mine : FollowUpService.Everyone;
    }

    /// <summary>
    /// Follow-ups (plan 5.3, PERF-05): complaints to resolve, ready to call, inquiries to follow up and (Standard and up) retention
    /// actions due. The four counts and the overdue count come from one statement; a counts-only ask stops there; the pages
    /// (no COUNT of their own any more) run on two contexts at the same time. The same filters and order as before.
    /// </summary>
    public sealed class FollowUpService
    {
        public const string Mine = "mine", Everyone = "everyone";

        private readonly ITenantDbContextFactory _factory;

        public FollowUpService(ITenantDbContextFactory factory) => _factory = factory;

        public Task<IResult> GetAsync(string? scope, string? q, int? branchId, int? page, int? size, bool? countsOnly,
            ClaimsPrincipal u, CancellationToken ct) =>
            GetAsync(scope, q, branchId, page, size, countsOnly, _factory, u, ct);

        public static async Task<IResult> GetAsync(string? scope, string? q, int? branchId, int? page, int? size, bool? countsOnly,
            ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct)
        {
            var sc = (Clean(scope) ?? FollowUpAsk.DefaultScope(u)).ToLowerInvariant();
            if (sc is not (Mine or Everyone)) return BadRequest("scope must be mine or everyone.");
            await using var db = await f.OpenAsync(u);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
            if (scopeErr != null) return scopeErr;
            var settings = await Aperture.Infrastructure.Repositories.RepoHelpers.GetSettingsAsync(db);
            var ask = new FollowUpAsk(u.Actor(), sc == Mine, Clean(q), settings, u.IsStandardOrUp(), StoreClock.Now, scopeBranch);
            if (countsOnly == true) return Results.Ok(await PageAsync(db, null, sc, ask, page, size, ct));
            await using var db2 = await f.OpenAsync(u);
            return Results.Ok(await PageAsync(db, db2, sc, ask, page, size, ct));
        }

        // the rows each group's page reads (the same columns as before)
        internal sealed record ComplaintRow(int ComplaintId, int CustomerId, string CustomerName, string? ContactNumber, string Type,
            string Priority, string Details, string Status, string? ReceiptNo, DateTime CreatedAt, string CreatedByName);
        // a class with setters, not a positional record: the query filters and sorts on its members after the projection
        internal sealed class ReadyRow
        {
            public int InquiryId { get; init; }
            public int CustomerId { get; init; }
            public string CustomerName { get; init; } = "";
            public string? ContactNumber { get; init; }
            public int ProductId { get; init; }
            public string ItemName { get; init; } = "";
            public string? WaitlistStatus { get; init; }
            public DateTime CreatedAt { get; init; }
            public string CreatedByName { get; init; } = "";
            public int Qty { get; init; }
        }
        internal sealed record InquiryRow(int InquiryId, int CustomerId, string CustomerName, string? ContactNumber, string Subject,
            string? ItemName, DateTime CreatedAt, string CreatedByName);

        // ----- the four groups' queries on one context -----

        private static IQueryable<Complaint> Complaints(TenantCrmDbContext db, FollowUpAsk k)
        {
            var a = k.Actor;
            var branch = k.BranchId;
            var q = db.Complaints.AsNoTracking()
                .Where(c => (branch == null || c.BranchId == branch.Value) && c.Status != ComplaintStatus.Resolved && (!k.Mine || c.CreatedBy == a.UserId));
            if (k.Term is string term) q = q.Where(c => c.Customer!.CustomerName.Contains(term) || c.Details.Contains(term));
            return q;
        }

        private static IQueryable<ReadyRow> Ready(TenantCrmDbContext db, FollowUpAsk k)
        {
            var a = k.Actor;
            var branch = k.BranchId;
            var q = db.Inquiries.AsNoTracking()
                .Where(x => (branch == null || x.BranchId == branch.Value) && x.ProductId != null
                    && (x.WaitlistStatus == WaitlistStatus.Waiting || x.WaitlistStatus == WaitlistStatus.Contacted)
                    && (!k.Mine || x.CreatedBy == a.UserId))
                .Select(x => new ReadyRow
                {
                    InquiryId = x.InquiryId, CustomerId = x.CustomerId, CustomerName = x.Customer!.CustomerName, ContactNumber = x.Customer.ContactNumber,
                    ProductId = x.ProductId!.Value, ItemName = x.Product!.ProductName, WaitlistStatus = x.WaitlistStatus, CreatedAt = x.CreatedAt,
                    CreatedByName = x.CreatedByName,
                    Qty = (int)(db.Inventories.Where(i => i.ProductId == x.ProductId && i.BranchId == x.BranchId)
                        .Select(i => (decimal?)i.QuantityOnHand).FirstOrDefault() ?? 0)
                })
                .Where(r => r.Qty > 0);
            if (k.Term is string term) q = q.Where(r => r.CustomerName.Contains(term) || r.ItemName.Contains(term));
            return q;
        }

        private static IQueryable<Inquiry> Inquiries(TenantCrmDbContext db, FollowUpAsk k)
        {
            var a = k.Actor;
            var branch = k.BranchId;
            var before = k.InquiryBefore;
            var q = db.Inquiries.AsNoTracking()
                .Where(x => (branch == null || x.BranchId == branch.Value) && x.Status == InquiryStatus.Open && x.WaitlistStatus == null
                    && x.CreatedAt < before && (!k.Mine || x.CreatedBy == a.UserId));
            if (k.Term is string term) q = q.Where(x => x.Customer!.CustomerName.Contains(term) || x.Subject.Contains(term));
            return q;
        }

        // Lab 2: retention actions due (pending, assigned to me, due within 2 days or past), Standard and up only
        private static IQueryable<RetentionAction> Due(TenantCrmDbContext db, FollowUpAsk k)
        {
            var q = RetentionService.DueFor(db, k.Actor.UserId);
            if (k.BranchId is int bid) q = q.Where(a => a.BranchId == bid);
            if (k.Term is string term) q = q.Where(x => x.Customer!.CustomerName.Contains(term));
            return q;
        }

        // ----- counts: one statement -----

        /// <summary>
        /// The four counts and the overdue count in one statement: scalar subqueries over the anchor branch row.
        /// With <paramref name="withHome"/>, Home's counts (respecting <see cref="FollowUpAsk.BranchId"/>) ride along in the same statement.
        /// </summary>
        internal static async Task<(FollowUpCounts Counts, HomeCounts? Home)> CountsAsync(TenantCrmDbContext db, FollowUpAsk k, bool withHome,
            DateTime monthStart, CancellationToken ct)
        {
            var complaints = Complaints(db, k);
            var ready = Ready(db, k);
            var inquiries = Inquiries(db, k);
            var due = k.Retention ? Due(db, k) : db.RetentionActions.Where(x => false);
            var overdueBefore = k.OverdueBefore;
            var lastStart = monthStart.AddMonths(-1);
            var branch = k.BranchId;
            var anchorBranch = branch ?? Branch.MainBranchId;
            var row = await db.Branches.AsNoTracking().Where(b => b.BranchId == anchorBranch)
                .Select(b => new
                {
                    b.BranchName,
                    Complaints = complaints.Count(),
                    Overdue = complaints.Count(c => c.CreatedAt < overdueBefore),
                    Ready = ready.Count(),
                    Inquiries = inquiries.Count(),
                    Due = k.Retention ? due.Count() : 0,
                    Open = withHome ? db.Complaints.Count(c => (branch == null || c.BranchId == branch.Value) && c.Status != ComplaintStatus.Resolved) : 0,
                    Waiting = withHome ? db.Inquiries.Count(i => (branch == null || i.BranchId == branch.Value) && i.Status == InquiryStatus.WaitingForStock) : 0,
                    NewNow = withHome ? db.Customers.Count(c => (branch == null || c.BranchId == branch.Value) && c.CreatedAt >= monthStart) : 0,
                    NewBefore = withHome ? db.Customers.Count(c => (branch == null || c.BranchId == branch.Value) && c.CreatedAt >= lastStart && c.CreatedAt < monthStart) : 0
                }).FirstOrDefaultAsync(ct);
            if (row == null)   // no branch row: count each group on its own (never expected; keeps the numbers right if it happens)
            {
                var counts = new FollowUpCounts(await complaints.CountAsync(ct), await complaints.CountAsync(c => c.CreatedAt < overdueBefore, ct),
                    await ready.CountAsync(ct), await inquiries.CountAsync(ct), k.Retention ? await due.CountAsync(ct) : 0);
                HomeCounts? h = withHome
                    ? new HomeCounts(await db.Complaints.CountAsync(c => (branch == null || c.BranchId == branch.Value) && c.Status != ComplaintStatus.Resolved, ct),
                        await db.Inquiries.CountAsync(i => (branch == null || i.BranchId == branch.Value) && i.Status == InquiryStatus.WaitingForStock, ct),
                        await db.Customers.CountAsync(c => (branch == null || c.BranchId == branch.Value) && c.CreatedAt >= monthStart, ct),
                        await db.Customers.CountAsync(c => (branch == null || c.BranchId == branch.Value) && c.CreatedAt >= lastStart && c.CreatedAt < monthStart, ct),
                        branch == null ? "All branches" : $"Branch {branch.Value}")
                    : null;
                return (counts, h);
            }
            var bLabel = branch == null ? "All branches" : row.BranchName;
            return (new FollowUpCounts(row.Complaints, row.Overdue, row.Ready, row.Inquiries, row.Due),
                withHome ? new HomeCounts(row.Open, row.Waiting, row.NewNow, row.NewBefore, bLabel) : new HomeCounts(0, 0, 0, 0, bLabel));
        }

        // ----- pages -----

        internal static Task<List<ComplaintRow>> ComplaintPageAsync(TenantCrmDbContext db, FollowUpAsk k, int? page, int? size, CancellationToken ct)
        {
            var overdueBefore = k.OverdueBefore;
            return Complaints(db, k)
                .OrderBy(c => c.CreatedAt < overdueBefore ? 0 : 1)
                .ThenBy(c => c.Priority == ComplaintPriority.High ? 0 : c.Priority == ComplaintPriority.Medium ? 1 : 2)
                .ThenBy(c => c.CreatedAt)
                .Select(c => new ComplaintRow(c.ComplaintId, c.CustomerId, c.Customer!.CustomerName, c.Customer.ContactNumber, c.ComplaintType!.Name,
                    c.Priority, c.Details, c.Status, c.ReceiptNo, c.CreatedAt, c.CreatedByName))
                .ToPageItemsAsync(page, size, ct);
        }

        internal static Task<List<ReadyRow>> ReadyPageAsync(TenantCrmDbContext db, FollowUpAsk k, int? page, int? size, CancellationToken ct) =>
            Ready(db, k).OrderBy(r => r.WaitlistStatus == WaitlistStatus.Waiting ? 0 : 1).ThenBy(r => r.CreatedAt).ToPageItemsAsync(page, size, ct);

        internal static Task<List<InquiryRow>> InquiryPageAsync(TenantCrmDbContext db, FollowUpAsk k, int? page, int? size, CancellationToken ct) =>
            Inquiries(db, k).OrderBy(x => x.CreatedAt)
                .Select(x => new InquiryRow(x.InquiryId, x.CustomerId, x.Customer!.CustomerName, x.Customer.ContactNumber, x.Subject,
                    x.Product != null ? x.Product.ProductName : null, x.CreatedAt, x.CreatedByName))
                .ToPageItemsAsync(page, size, ct);

        internal static Task<List<RetentionActionView>> DuePageAsync(TenantCrmDbContext db, FollowUpAsk k, int? page, int? size, CancellationToken ct) =>
            k.Retention
                ? RetentionService.Views(Due(db, k).OrderBy(x => x.DueDate).ThenBy(x => x.ActionId), k.Now.Date).ToPageItemsAsync(page, size, ct)
                : Task.FromResult(new List<RetentionActionView>());

        /// <summary>
        /// GET /tenant/follow-ups's answer. <paramref name="db"/> runs the counts, then the complaints and ready pages;
        /// <paramref name="db2"/> (null for counts only) runs the inquiry and retention pages at the same time.
        /// </summary>
        internal static async Task<object> PageAsync(TenantCrmDbContext db, TenantCrmDbContext? db2, string scope, FollowUpAsk k, int? page, int? size,
            CancellationToken ct)
        {
            if (db2 == null)
            {
                var (only, _) = await CountsAsync(db, k, false, k.Now.Date, ct);
                return Answer(scope, k, only, new(), new(), new(), new());
            }
            async Task<(FollowUpCounts, List<ComplaintRow>, List<ReadyRow>)> First()
            {
                var (counts, _) = await CountsAsync(db, k, false, k.Now.Date, ct);
                var cmp = counts.Complaints > 0 ? await ComplaintPageAsync(db, k, page, size, ct) : new List<ComplaintRow>();
                var rdy = counts.ReadyToCall > 0 ? await ReadyPageAsync(db, k, page, size, ct) : new List<ReadyRow>();
                return (counts, cmp, rdy);
            }
            async Task<(List<InquiryRow>, List<RetentionActionView>)> Second() =>
                (await InquiryPageAsync(db2, k, page, size, ct), await DuePageAsync(db2, k, page, size, ct));
            var first = First();
            var second = Second();
            await Task.WhenAll(first, second);
            var (c, complaints, ready) = await first;
            var (inquiries, due) = await second;
            return Answer(scope, k, c, complaints, ready, inquiries, due);
        }

        /// <summary>The answer's shape, the same as before (FollowUpPage in the client); the counts answer has empty item lists.</summary>
        internal static object Answer(string scope, FollowUpAsk k, FollowUpCounts c, List<ComplaintRow> complaints, List<ReadyRow> ready,
            List<InquiryRow> inquiries, List<RetentionActionView> due)
        {
            var now = k.Now;
            var overdueBefore = k.OverdueBefore;
            int Days(DateTime from) => Math.Max(0, (int)(now.Date - from.Date).TotalDays);
            return new
            {
                scope,
                settings = new { k.Settings.InquiryFollowUpDays, k.Settings.ComplaintTimeLimitDays },
                total = c.Total,
                complaints = new
                {
                    items = complaints.Select(x => new ComplaintFollowUp(x.ComplaintId, x.CustomerId, x.CustomerName,
                        x.ContactNumber, x.Type, x.Priority, x.Details, x.Status, x.ReceiptNo, x.CreatedAt, Days(x.CreatedAt),
                        x.CreatedAt < overdueBefore, x.CreatedByName)).ToList(),
                    total = c.Complaints,
                    overdue = c.Overdue
                },
                readyToCall = new
                {
                    items = ready.Select(r => new ReadyToCall(r.InquiryId, r.CustomerId, r.CustomerName, r.ContactNumber,
                        r.ProductId, r.ItemName, r.Qty, r.WaitlistStatus!, r.CreatedAt, Days(r.CreatedAt), r.CreatedByName)).ToList(),
                    total = c.ReadyToCall
                },
                retentionDue = new { items = due, total = c.RetentionDue },
                inquiries = new
                {
                    items = inquiries.Select(x => new InquiryFollowUp(x.InquiryId, x.CustomerId, x.CustomerName,
                        x.ContactNumber, x.Subject, x.ItemName, x.CreatedAt, Days(x.CreatedAt), x.CreatedByName)).ToList(),
                    total = c.Inquiries
                }
            };
        }
    }
}
