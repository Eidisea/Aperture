using Aperture.api.Services;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.BiEndpoints;

namespace Aperture.api.Endpoints.Tenant
{
    /// <summary>One row behind a graph's number: a receipt, an inquiry, a complaint, a retention action or a customer.</summary>
    public sealed record BiRecord(int Id, string? Ref, DateTime? Date, int? CustomerId, string? CustomerName, string Detail, decimal? Value, string? Status);

    /// <summary>
    /// GET /bi/graphs/{n}/records (Revisions R3): the rows behind one point, bar or slice. Kind says what the rows are (sale, inquiry,
    /// complaint, action, customer); SourceText is the rule in plain words and matches the query below; Total equals the number on the graph.
    /// </summary>
    public sealed record BiRecordsPage(int Graph, string Key, string Label, string Kind, string SourceText, int Total, IReadOnlyList<BiRecord> Items);

    public static class BiRecords
    {
        private static string Day(DateTime d) => d.ToString("MMM d, yyyy", En);
        private static string MonthName(string yyyyMM) => DateTime.ParseExact(yyyyMM + "-01", "yyyy-MM-dd", En).ToString("MMMM yyyy", En);

        /// <summary>Null when the key isn't a part of that graph.</summary>
        public static async Task<BiRecordsPage?> GetAsync(TenantCrmDbContext db, int n, string key, DateTime start, DateTime end, int? page, int? size, int? branchId = null)
        {
            var until = end.AddDays(1);
            var p = Math.Max(1, page ?? 1);
            var s = Math.Clamp(size ?? 25, 1, 100);
            var period = $"between {Day(start)} and {Day(end)}";
            switch (n)
            {
                case 1:
                {
                    // "2026-05:new", "2026-05:returning", or "2026-05:all" (Revisions R5: a click above both bands of the area)
                    var parts = key.Split(':');
                    if (parts.Length != 2 || !DateTime.TryParseExact(parts[0] + "-01", "yyyy-MM-dd", En, System.Globalization.DateTimeStyles.None, out var monthStart)
                        || (parts[1] != "new" && parts[1] != "returning" && parts[1] != "all")) return null;
                    var isNew = parts[1] == "new";
                    var all = parts[1] == "all";
                    // Restrict SQL reads to the clicked month (clamped to [start, end]) instead of fetching all 12 months
                    var mFrom = monthStart < start ? start : monthStart;
                    var monthLast = monthStart.AddMonths(1).AddDays(-1);
                    var mTo = monthLast > end ? end : monthLast;
                    var chosen = (await ReceiptsAsync(db, mFrom, mTo, branchId)).Where(r => all || r.IsNew == isNew)
                        .Select(r => r.ReceiptNo).ToHashSet();
                    var rows = (await SalesService.SaleRows(db, mFrom, mTo, status: SaleStatus.Recorded, branchId: branchId)
                            .Select(r => new { r.PurchaseId, r.ReceiptNo, r.PurchaseDate, r.CustomerId, r.CustomerName, r.ItemName, r.LineCount, r.RecordedTotal })
                            .ToListAsync())
                        .Where(r => chosen.Contains(r.ReceiptNo)).OrderByDescending(r => r.PurchaseDate).ThenByDescending(r => r.PurchaseId).ToList();
                    var label = $"{MonthName(parts[0])} · {(all ? "all receipts" : isNew ? "new customers" : "returning customers")}";
                    var source = all
                        ? $"Receipts dated in {MonthName(parts[0])} ({period}), from new and returning customers; voided receipts are left out. Source: Purchases table, one row per receipt."
                        : $"Receipts dated in {MonthName(parts[0])} ({period}) that {(isNew ? "were" : "were not")} the customer's first-ever receipt"
                          + $"{(isNew ? " (a new customer)" : " (a returning customer)")}; voided receipts are left out. Source: Purchases table, one row per receipt.";
                    return Page(1, key, label, "sale", source, rows.Count, rows.Skip((p - 1) * s).Take(s).Select(r => new BiRecord(r.PurchaseId, r.ReceiptNo, r.PurchaseDate,
                        r.CustomerId, r.CustomerName, r.LineCount > 1 ? $"{r.ItemName} + {r.LineCount - 1} more" : r.ItemName, r.RecordedTotal, SaleStatus.Recorded)));
                }
                case 2 when key == "other":
                {
                    // Revisions R5: the doughnut's "Other" slice, the smallest categories grouped from the same order as the graph
                    var topics = await InquiryTopicsAsync(db, start, until, branchId);
                    var other = TopicSlices(topics).FirstOrDefault(s => s.IsOther);
                    if (other == null) return null;
                    var ids = other.Members.Where(m => m != "none").Select(int.Parse).ToList();
                    var none = other.Members.Contains("none");
                    var names = topics.Where(t => other.Members.Contains(t.Id == null ? "none" : t.Id.Value.ToString(En))).Select(t => t.Label).ToList();
                    var q = db.Inquiries.AsNoTracking().Where(i => (branchId == null || i.BranchId == branchId.Value) && i.CreatedAt >= start && i.CreatedAt < until
                        && ((i.CategoryId != null && ids.Contains(i.CategoryId.Value)) || (none && i.CategoryId == null)));
                    var total = await q.CountAsync();
                    var items = await q.OrderByDescending(i => i.CreatedAt).Skip((p - 1) * s).Take(s)
                        .Select(i => new BiRecord(i.InquiryId, i.Product != null ? i.Product.ProductName : null, i.CreatedAt, i.CustomerId, i.Customer!.CustomerName,
                            i.Subject, null, i.Status)).ToListAsync();
                    var source = $"Inquiries logged {period} whose category is one of the smaller ones grouped as Other ({string.Join(", ", names)}), any status. Source: Inquiries table.";
                    return Page(2, key, $"Other ({string.Join(", ", names)})", "inquiry", source, total, items);
                }
                case 2:
                {
                    int? categoryId = null;
                    if (key != "none") { if (!int.TryParse(key, out var c)) return null; categoryId = c; }
                    var name = categoryId == null ? "No category" : await db.ProductCategories.AsNoTracking().Where(c => c.CategoryId == categoryId).Select(c => c.Name).FirstOrDefaultAsync();
                    if (name == null) return null;
                    var q = db.Inquiries.AsNoTracking().Where(i => (branchId == null || i.BranchId == branchId.Value) && i.CreatedAt >= start && i.CreatedAt < until && i.CategoryId == categoryId);
                    var total = await q.CountAsync();
                    var items = await q.OrderByDescending(i => i.CreatedAt).Skip((p - 1) * s).Take(s)
                        .Select(i => new BiRecord(i.InquiryId, i.Product != null ? i.Product.ProductName : null, i.CreatedAt, i.CustomerId, i.Customer!.CustomerName,
                            i.Subject, null, i.Status)).ToListAsync();
                    var source = $"Inquiries logged {period} whose category is {name}, any status. Source: Inquiries table.";
                    return Page(2, key, name, "inquiry", source, total, items);
                }
                case 3:
                {
                    if (!int.TryParse(key, out var typeId)) return null;
                    var name = await db.ComplaintTypes.AsNoTracking().Where(c => c.ComplaintTypeId == typeId).Select(c => c.Name).FirstOrDefaultAsync();
                    if (name == null) return null;
                    var q = db.Complaints.AsNoTracking().Where(c => (branchId == null || c.BranchId == branchId.Value) && c.CreatedAt >= start && c.CreatedAt < until && c.ComplaintTypeId == typeId);
                    var total = await q.CountAsync();
                    var items = await q.OrderByDescending(c => c.CreatedAt).Skip((p - 1) * s).Take(s)
                        .Select(c => new BiRecord(c.ComplaintId, c.Priority, c.CreatedAt, c.CustomerId, c.Customer!.CustomerName, c.Details, null, c.Status)).ToListAsync();
                    var source = $"Complaints logged {period} whose type is {name}, any status. Source: Complaints table.";
                    return Page(3, key, name, "complaint", source, total, items);
                }
                case 4:
                {
                    // "3:retained", "3:noresponse", "3:lost"
                    var parts = key.Split(':');
                    var status = parts.Length != 2 ? null : parts[1] == "retained" ? RetentionStatus.Retained : parts[1] == "noresponse" ? RetentionStatus.NoResponse
                        : parts[1] == "lost" ? RetentionStatus.Lost : null;
                    if (status == null || !int.TryParse(parts[0], out var typeId)) return null;
                    var name = await db.RetentionActionTypes.AsNoTracking().Where(t => t.ActionTypeId == typeId).Select(t => t.Name).FirstOrDefaultAsync();
                    if (name == null) return null;
                    var q = db.RetentionActions.AsNoTracking().Where(a => (branchId == null || a.BranchId == branchId.Value) && a.OutcomeAt >= start && a.OutcomeAt < until && a.ActionTypeId == typeId && a.Status == status);
                    var total = await q.CountAsync();
                    var items = await q.OrderByDescending(a => a.OutcomeAt).Skip((p - 1) * s).Take(s)
                        .Select(a => new BiRecord(a.ActionId, name, a.OutcomeAt, a.CustomerId, a.Customer!.CustomerName, a.Justification, null, a.Status)).ToListAsync();
                    var source = $"Retention actions of type {name} whose outcome, {status}, was recorded {period}. Source: RetentionActions table.";
                    return Page(4, key, $"{name} · {status}", "action", source, total, items);
                }
                case 5:
                {
                    if (!DateTime.TryParseExact(key + "-01", "yyyy-MM-dd", En, System.Globalization.DateTimeStyles.None, out var month)) return null;
                    var next = month.AddMonths(1);
                    var from = month < start ? start : month;
                    var to = next > until ? until : next;
                    var rows = await db.Complaints.AsNoTracking().Where(c => (branchId == null || c.BranchId == branchId.Value) && c.CreatedAt >= from && c.CreatedAt < to && c.ResolvedAt != null)
                        .Select(c => new { c.ComplaintId, c.CreatedAt, ResolvedAt = c.ResolvedAt!.Value, c.CustomerId, c.Customer!.CustomerName, Type = c.ComplaintType!.Name, c.Details, c.Status })
                        .ToListAsync();
                    var avg = rows.Count == 0 ? 0 : Math.Round(rows.Average(r => (r.ResolvedAt - r.CreatedAt).TotalDays), 1);
                    var ordered = rows.OrderByDescending(r => (r.ResolvedAt - r.CreatedAt).TotalDays).ToList();
                    var source = $"Complaints logged in {MonthName(key)} ({period}) that have been resolved; days to resolve = resolved minus logged. "
                                 + $"The graph shows their average: {avg:0.0} days. Source: Complaints table.";
                    return Page(5, key, $"{MonthName(key)} · {avg:0.0} days on average", "complaint", source, rows.Count,
                        ordered.Skip((p - 1) * s).Take(s).Select(r => new BiRecord(r.ComplaintId, r.Type, r.CreatedAt, r.CustomerId, r.CustomerName,
                            r.Details, (decimal)Math.Round((r.ResolvedAt - r.CreatedAt).TotalDays, 1), r.Status)));
                }
                case 6:
                {
                    var band = Bands.FirstOrDefault(b => b.Key == key);
                    if (band.Key == null) return null;
                    var q = from r in db.CustomerRisk.AsNoTracking()
                            join c in db.Customers.AsNoTracking() on r.CustomerId equals c.CustomerId
                            where (branchId == null || c.BranchId == branchId.Value)
                               && (r.Segment == RiskSegments.AtRisk || r.Segment == RiskSegments.Lost) && r.LifetimeValue >= band.Min && r.LifetimeValue < band.Max
                            select new { r, c.CustomerName };
                    var total = await q.CountAsync();
                    var items = await q.OrderByDescending(x => x.r.LifetimeValue).ThenBy(x => x.CustomerName).Skip((p - 1) * s).Take(s)
                        .Select(x => new BiRecord(x.r.CustomerId, null, x.r.LastSaleAt, x.r.CustomerId, x.CustomerName, x.r.Reasons ?? "", x.r.LifetimeValue, x.r.Segment))
                        .ToListAsync();
                    var range = band.Max == NoCeiling ? $"₱{band.Min:N0} or more" : band.Min == 0 ? $"under ₱{band.Max:N0}" : $"from ₱{band.Min:N0} to under ₱{band.Max:N0}";
                    var source = $"Customers whose segment is At risk or Lost today and whose lifetime value is {range}. Lifetime value = their recorded (not voided) "
                                 + "sales; the segment comes from the at-risk rules in Store settings. Source: vw_CustomerRisk (Purchases, Complaints, Feedback, RetentionActions).";
                    return Page(6, key, band.Label, "customer", source, total, items);
                }
                default:
                    return null;
            }
        }

        private static BiRecordsPage Page(int graph, string key, string label, string kind, string source, int total, IEnumerable<BiRecord> items) =>
            new(graph, key, label, kind, source, total, items.ToList());
    }
}
