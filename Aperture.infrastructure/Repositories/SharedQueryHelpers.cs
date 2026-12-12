using System.Linq.Expressions;
using Aperture.Domain.Entities;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Interactions;
using Aperture.Domain.Models.Retention;
using Aperture.Domain.Models.Sales;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;

namespace Aperture.Infrastructure.Repositories
{
    /// <summary>
    /// Shared query projections and helpers reused across repositories (Customer, Interaction, FollowUp, Home, Sales, Retention, BI, Reports).
    /// </summary>
    public static class SharedQueryHelpers
    {
        public const int RetentionDueSoonDays = 2;

        // ---------- Interaction DTO projections ----------

        public static readonly Expression<Func<Inquiry, InquiryView>> InquiryDto = x => new InquiryView(
            x.InquiryId, x.CustomerId, x.Customer!.CustomerName, x.CategoryId, x.Category != null ? x.Category.Name : null,
            x.ProductId, x.Product != null ? x.Product.ProductName : null, x.Subject, x.Channel, x.Status, x.CreatedAt,
            x.CreatedByUser != null ? x.CreatedByUser.FullName : x.CreatedByName,
            x.WaitlistStatus,
            x.ConvertedReceipt != null ? x.ConvertedReceipt.ReceiptNo : x.ConvertedReceiptNo);

        public static readonly Expression<Func<Complaint, ComplaintView>> ComplaintDto = x => new ComplaintView(
            x.ComplaintId, x.CustomerId, x.Customer!.CustomerName, x.ComplaintTypeId, x.ComplaintType!.Name,
            x.Priority, x.Details, x.Status, x.ResolutionNotes, x.CreatedAt,
            x.CreatedByUser != null ? x.CreatedByUser.FullName : x.CreatedByName,
            x.ResolvedAt,
            x.ResolvedByUser != null ? x.ResolvedByUser.FullName : x.ResolvedByName,
            x.Receipt != null ? x.Receipt.ReceiptNo : x.ReceiptNo);

        public static readonly Expression<Func<Feedback, FeedbackView>> FeedbackDto = x => new FeedbackView(
            x.FeedbackId, x.CustomerId, x.Customer!.CustomerName, x.Rating, x.Comment, x.CreatedAt,
            x.CreatedByUser != null ? x.CreatedByUser.FullName : x.CreatedByName);

        public static void AddStatusChange(TenantCrmDbContext db, string kind, int id, string? from, string to, string? notes, Actor a,
            SyncStamp? sync = null)
        {
            var changedAt = sync?.CreatedAt ?? StoreClock.Now;
            if (kind == StatusChangeKinds.Inquiry)
            {
                db.InquiryStatusChanges.Add(new InquiryStatusChange
                {
                    InquiryId = id, FromStatus = from, ToStatus = to, Notes = notes,
                    ChangedAt = changedAt, ChangedBy = a.UserId, SyncedAt = sync?.SyncedAt
                });
            }
            else if (kind == StatusChangeKinds.Complaint)
            {
                db.ComplaintStatusChanges.Add(new ComplaintStatusChange
                {
                    ComplaintId = id, FromStatus = from, ToStatus = to, Notes = notes,
                    ChangedAt = changedAt, ChangedBy = a.UserId, SyncedAt = sync?.SyncedAt
                });
            }
            // R6 expand dual-write: keep StatusChanges populated until R7 contract
            db.StatusChanges.Add(new Aperture.Domain.Entities.StatusChange
            {
                RecordKind = kind, RecordId = id, FromStatus = from, ToStatus = to, Notes = notes,
                ChangedAt = changedAt, ChangedBy = a.UserId, ChangedByName = a.Name, SyncedAt = sync?.SyncedAt
            });
        }

        public static async Task RecordStatusChangeAsync(TenantCrmDbContext db, string kind, int id, string? from, string to, string? notes, Actor a,
            SyncStamp? sync = null)
        {
            AddStatusChange(db, kind, id, from, to, notes, a, sync);
            await db.SaveChangesAsync();
        }

        // ---------- Retention query helpers ----------

        public static IQueryable<RetentionActionView> RetentionViews(IQueryable<RetentionAction> q, DateTime today) =>
            q.Select(a => new RetentionActionView(a.ActionId, a.CustomerId, a.Customer!.CustomerName, a.ActionTypeId, a.ActionType!.Name,
                a.InsightSource, a.RiskReasons, a.Justification, a.AssignedToUserId, a.AssignedToName, a.DueDate, a.Status,
                a.Status == RetentionStatus.Pending && a.DueDate < today, a.OutcomeNotes, a.OutcomeAt, a.OutcomeByName,
                a.CreatedByName, a.CreatedAt));

        public static IQueryable<RetentionAction> RetentionDueFor(TenantCrmDbContext db, string userId) =>
            db.RetentionActions.AsNoTracking().Where(a => a.Status == RetentionStatus.Pending && a.AssignedToUserId == userId
                && a.DueDate <= StoreClock.Today.AddDays(RetentionDueSoonDays));

        // ---------- Sales query helpers ----------

        public sealed class SaleRow
        {
            public string ReceiptNo { get; set; } = "";
            public DateTime PurchaseDate { get; set; }
            public int CustomerId { get; set; }
            public int BranchId { get; set; }
            public string CustomerName { get; set; } = "";
            public string ItemName { get; set; } = "";
            public string PaymentMethod { get; set; } = "";
            public string CreatedByName { get; set; } = "";
            public int PurchaseId { get; set; }
            public int LineCount { get; set; }
            public decimal Total { get; set; }
            public decimal RecordedTotal { get; set; }
            public bool Voided { get; set; }

            public string Items => LineCount > 1 ? $"{ItemName} + {LineCount - 1} more" : ItemName;
            public string Status => Voided ? SaleStatus.Voided : SaleStatus.Recorded;
        }

        public static IQueryable<SaleRow> SaleRows(TenantCrmDbContext db, DateTime? from = null, DateTime? to = null, int? customerId = null,
            string? payment = null, string? q = null, string? status = null, int? branchId = null)
        {
            var receipts = db.Receipts.AsNoTracking().AsQueryable();
            if (branchId != null) receipts = receipts.Where(r => r.BranchId == branchId.Value);
            if (customerId != null) receipts = receipts.Where(r => r.CustomerId == customerId);
            if (from != null) receipts = receipts.Where(r => r.PurchaseDate >= from.Value.Date);
            if (to != null) receipts = receipts.Where(r => r.PurchaseDate <= to.Value.Date);
            if (Clean(payment) is string pay) receipts = receipts.Where(r => r.PaymentMethod == pay);
            if (Clean(q) is string term)
                receipts = receipts.Where(r => r.ReceiptNo.Contains(term) || r.Customer!.CustomerName.Contains(term)
                    || r.Lines.Any(o => o.ItemName.Contains(term) || (o.SerialNo != null && o.SerialNo.Contains(term))));

            var rows = receipts.Select(r => new SaleRow
            {
                ReceiptNo = r.ReceiptNo, PurchaseDate = r.PurchaseDate, CustomerId = r.CustomerId, BranchId = r.BranchId,
                CustomerName = r.Customer!.CustomerName,
                ItemName = r.Lines.OrderBy(o => o.PurchaseId).Select(o => o.ItemName).FirstOrDefault() ?? "",
                PaymentMethod = r.PaymentMethod,
                CreatedByName = r.CreatedByUser != null ? r.CreatedByUser.FullName : (r.Lines.OrderBy(o => o.PurchaseId).Select(o => o.CreatedByName).FirstOrDefault() ?? ""),
                PurchaseId = r.Lines.OrderBy(o => o.PurchaseId).Select(o => o.PurchaseId).FirstOrDefault(),
                LineCount = r.Lines.Count(),
                Total = r.Lines.Sum(o => o.Amount),
                RecordedTotal = r.Lines.Where(o => !o.IsVoided).Sum(o => (decimal?)o.Amount) ?? 0m,
                Voided = !r.Lines.Any(o => !o.IsVoided)
            });
            if (Clean(status) is string st)
                rows = st == SaleStatus.Voided ? rows.Where(r => r.Voided) : rows.Where(r => !r.Voided);
            return rows;
        }

        public static async Task<SaleTotals> SaleTotalsAsync(IQueryable<SaleRow> rows, CancellationToken ct = default) =>
            await rows.GroupBy(r => 1).Select(g => new SaleTotals(g.Count(), g.Sum(r => r.RecordedTotal))).FirstOrDefaultAsync(ct)
            ?? new SaleTotals(0, 0.00m);

        public static Task<List<SaleSummary>> SalePageAsync(IQueryable<SaleRow> rows, int? page, int? size, CancellationToken ct = default) =>
            SalePageAsync(rows, page, size, new SortRequest(null, true), ct);

        public static async Task<List<SaleSummary>> SalePageAsync(IQueryable<SaleRow> rows, int? page, int? size, SortRequest sort,
            CancellationToken ct = default)
        {
            var ordered = sort.Key switch
            {
                "receiptNo" => sort.Descending ? rows.OrderByDescending(r => r.ReceiptNo).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.ReceiptNo).ThenBy(r => r.PurchaseId),
                "customerName" => sort.Descending ? rows.OrderByDescending(r => r.CustomerName).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.CustomerName).ThenBy(r => r.PurchaseId),
                "total" => sort.Descending ? rows.OrderByDescending(r => r.Total).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.Total).ThenBy(r => r.PurchaseId),
                "paymentMethod" => sort.Descending ? rows.OrderByDescending(r => r.PaymentMethod).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.PaymentMethod).ThenBy(r => r.PurchaseId),
                "status" => sort.Descending ? rows.OrderByDescending(r => r.Voided).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.Voided).ThenBy(r => r.PurchaseId),
                "saleDate" => sort.Descending ? rows.OrderByDescending(r => r.PurchaseDate).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.PurchaseDate).ThenBy(r => r.PurchaseId),
                _ => sort.Descending ? rows.OrderByDescending(r => r.PurchaseDate).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.PurchaseDate).ThenBy(r => r.PurchaseId)
            };
            return (await ordered.ToPageItemsAsync(page, size, ct))
                .Select(r => new SaleSummary(r.ReceiptNo, r.PurchaseDate, r.CustomerId, r.CustomerName,
                    r.Items, r.LineCount, r.PaymentMethod, r.Total, r.Status, r.CreatedByName)).ToList();
        }

        public static async Task<(decimal ThisMonth, decimal LastMonth)> MonthSalesAsync(TenantCrmDbContext db, DateTime monthStart,
            int? branchId = null, CancellationToken ct = default)
        {
            var lastStart = monthStart.AddMonths(-1);
            var lastEnd = monthStart.AddDays(-1);
            var t = await SaleRows(db, lastStart, null, status: SaleStatus.Recorded, branchId: branchId).GroupBy(r => 1)
                .Select(g => new
                {
                    Now = g.Sum(r => r.PurchaseDate >= monthStart ? r.RecordedTotal : 0m),
                    Before = g.Sum(r => r.PurchaseDate <= lastEnd ? r.RecordedTotal : 0m)
                }).FirstOrDefaultAsync(ct);
            return t == null ? (0.00m, 0.00m) : (t.Now, t.Before);
        }
    }
}
