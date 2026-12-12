using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.FollowUps;
using Aperture.Domain.Models.Home;
using Aperture.Domain.Models.Retention;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;
using static Aperture.Infrastructure.Repositories.SharedQueryHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class FollowUpRepository : IFollowUpRepository
    {
        public const string Mine = "mine", Everyone = "everyone";

        internal sealed record Ask(Actor Actor, bool Mine, string? Term, TenantSetting Settings, bool Retention, DateTime Now, int? BranchId = null)
        {
            public DateTime OverdueBefore => Now.AddDays(-Settings.ComplaintTimeLimitDays);
            public DateTime InquiryBefore => Now.AddDays(-Settings.InquiryFollowUpDays);
        }

        internal sealed record ComplaintRow(int ComplaintId, int CustomerId, string CustomerName, string? ContactNumber, string Type,
            string Priority, string Details, string Status, string? ReceiptNo, DateTime CreatedAt, string CreatedByName);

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

        private readonly ITenantDbContextFactory _factory;

        public FollowUpRepository(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<RepoResult<FollowUpPage>> GetPageAsync(
            int companyId, Actor actor, bool isStandardOrUp,
            string scope, string? q, int? branchId, int? page, int? size, bool countsOnly, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<FollowUpPage>.Fail(scopeErr);
            var settings = await GetSettingsAsync(db);
            var ask = new Ask(actor, scope == Mine, Clean(q), settings, isStandardOrUp, StoreClock.Now, scopeBranch);
            if (countsOnly) return RepoResult<FollowUpPage>.Ok(await PageAsync(db, null, scope, ask, page, size, ct));
            await using var db2 = await _factory.CreateAsync(companyId);
            return RepoResult<FollowUpPage>.Ok(await PageAsync(db, db2, scope, ask, page, size, ct));
        }

        private static IQueryable<Complaint> Complaints(TenantCrmDbContext db, Ask k)
        {
            var a = k.Actor;
            var branch = k.BranchId;
            var q = db.Complaints.AsNoTracking()
                .Where(c => (branch == null || c.BranchId == branch.Value) && c.Status != ComplaintStatus.Resolved && (!k.Mine || c.CreatedBy == a.UserId));
            if (k.Term is string term) q = q.Where(c => c.Customer!.CustomerName.Contains(term) || c.Details.Contains(term));
            return q;
        }

        private static IQueryable<ReadyRow> Ready(TenantCrmDbContext db, Ask k)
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
                    CreatedByName = x.CreatedByUser != null ? x.CreatedByUser.FullName : "",
                    Qty = db.Inventories.Where(i => i.ProductId == x.ProductId && i.BranchId == x.BranchId)
                        .Select(i => (int?)i.QuantityOnHand).FirstOrDefault() ?? 0
                })
                .Where(r => r.Qty > 0);
            if (k.Term is string term) q = q.Where(r => r.CustomerName.Contains(term) || r.ItemName.Contains(term));
            return q;
        }

        private static IQueryable<Inquiry> Inquiries(TenantCrmDbContext db, Ask k)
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

        private static IQueryable<RetentionAction> Due(TenantCrmDbContext db, Ask k)
        {
            var q = RetentionDueFor(db, k.Actor.UserId);
            if (k.BranchId is int bid) q = q.Where(a => a.BranchId == bid);
            if (k.Term is string term) q = q.Where(x => x.Customer!.CustomerName.Contains(term));
            return q;
        }

        internal static async Task<(FollowUpCounts Counts, HomeCounts? Home)> CountsAsync(TenantCrmDbContext db, Ask k, bool withHome,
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
            if (row == null)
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

        internal static Task<List<ComplaintRow>> ComplaintPageAsync(TenantCrmDbContext db, Ask k, int? page, int? size, CancellationToken ct)
        {
            var overdueBefore = k.OverdueBefore;
            return Complaints(db, k)
                .OrderBy(c => c.CreatedAt < overdueBefore ? 0 : 1)
                .ThenBy(c => c.Priority == ComplaintPriority.High ? 0 : c.Priority == ComplaintPriority.Medium ? 1 : 2)
                .ThenBy(c => c.CreatedAt)
                .Select(c => new ComplaintRow(c.ComplaintId, c.CustomerId, c.Customer!.CustomerName, c.Customer.ContactNumber, c.ComplaintType!.Name,
                    c.Priority, c.Details, c.Status, c.Receipt != null ? c.Receipt.ReceiptNo : null, c.CreatedAt,
                    c.CreatedByUser != null ? c.CreatedByUser.FullName : ""))
                .ToPageItemsAsync(page, size, ct);
        }

        internal static Task<List<ReadyRow>> ReadyPageAsync(TenantCrmDbContext db, Ask k, int? page, int? size, CancellationToken ct) =>
            Ready(db, k).OrderBy(r => r.WaitlistStatus == WaitlistStatus.Waiting ? 0 : 1).ThenBy(r => r.CreatedAt).ToPageItemsAsync(page, size, ct);

        internal static Task<List<InquiryRow>> InquiryPageAsync(TenantCrmDbContext db, Ask k, int? page, int? size, CancellationToken ct) =>
            Inquiries(db, k).OrderBy(x => x.CreatedAt)
                .Select(x => new InquiryRow(x.InquiryId, x.CustomerId, x.Customer!.CustomerName, x.Customer.ContactNumber, x.Subject,
                    x.Product != null ? x.Product.ProductName : null, x.CreatedAt,
                    x.CreatedByUser != null ? x.CreatedByUser.FullName : ""))
                .ToPageItemsAsync(page, size, ct);

        internal static Task<List<RetentionActionView>> DuePageAsync(TenantCrmDbContext db, Ask k, int? page, int? size, CancellationToken ct) =>
            k.Retention
                ? RetentionViews(Due(db, k).OrderBy(x => x.DueDate).ThenBy(x => x.ActionId), k.Now.Date).ToPageItemsAsync(page, size, ct)
                : Task.FromResult(new List<RetentionActionView>());

        internal static async Task<FollowUpPage> PageAsync(TenantCrmDbContext db, TenantCrmDbContext? db2, string scope, Ask k, int? page, int? size,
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

        internal static FollowUpPage Answer(string scope, Ask k, FollowUpCounts c, List<ComplaintRow> complaints, List<ReadyRow> ready,
            List<InquiryRow> inquiries, List<RetentionActionView> due)
        {
            var now = k.Now;
            var overdueBefore = k.OverdueBefore;
            int Days(DateTime from) => Math.Max(0, (int)(now.Date - from.Date).TotalDays);
            return new FollowUpPage(
                scope,
                new FollowUpSettingsView(k.Settings.InquiryFollowUpDays, k.Settings.ComplaintTimeLimitDays),
                c.Total,
                new ComplaintFollowUpGroup(
                    complaints.Select(x => new ComplaintFollowUp(x.ComplaintId, x.CustomerId, x.CustomerName,
                        x.ContactNumber, x.Type, x.Priority, x.Details, x.Status, x.ReceiptNo, x.CreatedAt, Days(x.CreatedAt),
                        x.CreatedAt < overdueBefore, x.CreatedByName)).ToList(),
                    c.Complaints,
                    c.Overdue),
                new ReadyToCallGroup(
                    ready.Select(r => new ReadyToCall(r.InquiryId, r.CustomerId, r.CustomerName, r.ContactNumber,
                        r.ProductId, r.ItemName, r.Qty, r.WaitlistStatus!, r.CreatedAt, Days(r.CreatedAt), r.CreatedByName)).ToList(),
                    c.ReadyToCall),
                new RetentionDueGroup(due, c.RetentionDue),
                new InquiryFollowUpGroup(
                    inquiries.Select(x => new InquiryFollowUp(x.InquiryId, x.CustomerId, x.CustomerName,
                        x.ContactNumber, x.Subject, x.ItemName, x.CreatedAt, Days(x.CreatedAt), x.CreatedByName)).ToList(),
                    c.Inquiries));
        }
    }
}
