using System.Globalization;
using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Bi;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Sales;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;
using static Aperture.Infrastructure.Repositories.SharedQueryHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class BiRepository : IBiRepository
    {
        private static readonly CultureInfo En = CultureInfo.InvariantCulture;
        private static string MonthKey(DateTime d) => d.ToString("yyyy-MM", En);
        private static string Day(DateTime d) => d.ToString("MMM d, yyyy", En);
        private static string MonthName(string yyyyMM) => DateTime.ParseExact(yyyyMM + "-01", "yyyy-MM-dd", En).ToString("MMMM yyyy", En);

        private readonly ITenantDbContextFactory _factory;

        public BiRepository(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<RepoResult<BiLoadedData>> LoadBiSummaryDataAsync(
            int companyId, DateTime start, DateTime end, int? branchId,
            (string Key, string Label, decimal Min, decimal Max)[] bands, decimal noCeiling,
            CancellationToken ct = default)
        {
            var days = (end - start).Days + 1;
            var prevEnd = start.AddDays(-1);
            var prevStart = prevEnd.AddDays(-(days - 1));
            var until = end.AddDays(1);

            await using var kpiDb = await _factory.CreateAsync(companyId);
            await using var graphDb = await _factory.CreateAsync(companyId);
            await using var riskDb = await _factory.CreateAsync(companyId);
            var settings = await GetSettingsAsync(kpiDb);

            var kpiTask = KpisAsync(kpiDb, start, until, prevStart, prevEnd, branchId, ct);
            var graphTask = GraphsAsync(graphDb, start, end, until, branchId, ct);
            var riskTask = RiskAsync(riskDb, start, until, settings, branchId, ct);
            await Task.WhenAll(kpiTask, graphTask, riskTask);
            var g = await graphTask;
            var risk = await riskTask;

            var g5 = Months(start, end).Select(m =>
            {
                var r = risk.Resolved.Where(x => MonthKey(x.CreatedAt) == MonthKey(m)).Select(x => (x.ResolvedAt - x.CreatedAt).TotalDays).ToList();
                return new MonthAverage(MonthKey(m), r.Count == 0 ? null : Math.Round((decimal)r.Average(), 1), r.Count);
            }).ToList();

            var flagged = risk.Rows.Where(r => r.Segment == RiskSegments.AtRisk || r.Segment == RiskSegments.Lost)
                .Select(r => new RiskPoint(r.CustomerId, r.Name, r.DaysSinceLast, r.LifetimeValue, r.Segment, r.CycleDays)).ToList();
            var g6 = bands.Select(b =>
            {
                var inBand = flagged.Where(x => x.LifetimeValue >= b.Min && x.LifetimeValue < b.Max).ToList();
                return new BandRow(b.Key, b.Label, inBand.Count, inBand.Sum(x => x.LifetimeValue),
                    inBand.Count(x => x.Segment == RiskSegments.AtRisk), inBand.Count(x => x.Segment == RiskSegments.Lost),
                    b.Min, b.Max >= noCeiling ? null : b.Max);
            }).ToList();

            var topCategory = g.InquiryTopics.FirstOrDefault();
            var topType = g.ComplaintTypes.FirstOrDefault();
            var askedTask = topCategory == null ? Task.FromResult<(string? Name, int N)>((null, 0)) : MostAskedAsync(kpiDb, start, until, topCategory.Id, branchId, ct);
            var openTask = topCategory == null ? Task.FromResult(0) : OpenInCategoryAsync(graphDb, topCategory.Id, settings, branchId, ct);
            var peopleTask = topType == null ? Task.FromResult(0) : PeopleAsync(riskDb, start, until, topType.Id, branchId, ct);
            await Task.WhenAll(askedTask, openTask, peopleTask);
            var asked = await askedTask;
            var exclusions = await ExclusionsAsync(kpiDb, start, end, until, branchId, ct);

            var segments = risk.Rows.GroupBy(r => r.Segment).ToDictionary(x => x.Key, x => x.Count());
            int seg(string s) => segments.TryGetValue(s, out var n) ? n : 0;
            var facts = new BiFacts(risk.AskedNeverBought, seg(RiskSegments.AtRisk), asked.Name, asked.N, await openTask, await peopleTask,
                risk.PastLimit, risk.DuePast, risk.Resolved, risk.Rows);

            return RepoResult<BiLoadedData>.Ok(new BiLoadedData(
                await kpiTask, g.ReturningVsNew, g.InquiryTopics, g.ComplaintTypes, g.RetentionOutcomes, g5, g6, flagged,
                seg(RiskSegments.New) + seg(RiskSegments.Active), seg(RiskSegments.AtRisk), settings, facts, exclusions));
        }

        /// <summary>Final round P7: the rows the dashboard leaves out on purpose, in one round trip (shown in each measure's evidence).</summary>
        private static async Task<BiExclusions> ExclusionsAsync(TenantCrmDbContext db, DateTime start, DateTime end, DateTime until, int? branchId, CancellationToken ct)
        {
            var startDate = start.Date;
            var endDate = end.Date;
            var x = await db.TenantSettings.AsNoTracking().Where(s => s.SettingsId == 1).Select(s => new
            {
                Voided = db.Purchases.Count(p => p.IsVoided && p.Receipt!.PurchaseDate >= startDate && p.Receipt.PurchaseDate <= endDate
                    && (branchId == null || p.Receipt.BranchId == branchId.Value)),
                Inactive = db.Customers.Count(c => !c.IsActive && (branchId == null || c.BranchId == branchId.Value)),
                NoPurchase = db.Customers.Count(c => c.IsActive && (branchId == null || c.BranchId == branchId.Value)
                    && !db.Receipts.Any(r => r.CustomerId == c.CustomerId && r.Lines.Any(p => !p.IsVoided))),
                Pending = db.RetentionActions.Count(a => a.Status == RetentionStatus.Pending && (branchId == null || a.BranchId == branchId.Value)),
                OpenInq = db.Inquiries.Count(i => i.CreatedAt >= start && i.CreatedAt < until && i.Status != InquiryStatus.Converted
                    && i.Status != InquiryStatus.Closed && (branchId == null || i.BranchId == branchId.Value)),
                Unresolved = db.Complaints.Count(c => c.CreatedAt >= start && c.CreatedAt < until && c.ResolvedAt == null
                    && (branchId == null || c.BranchId == branchId.Value)),
                PromoSent = db.EmailSends.Count(e => !e.TestMode && e.Status == EmailSendStatus.Sent && e.SentAt >= start && e.SentAt < until
                    && (branchId == null || e.Action!.BranchId == branchId.Value)),
                PromoConverted = db.EmailSends.Count(e => !e.TestMode && e.Status == EmailSendStatus.Sent && e.SentAt >= start && e.SentAt < until
                    && e.ConvertedReceiptId != null && (branchId == null || e.Action!.BranchId == branchId.Value)),
                s.PromoConversionWindowDays
            }).FirstOrDefaultAsync(ct);
            return x == null ? new BiExclusions(0, 0, 0, 0, 0, 0)
                : new BiExclusions(x.Voided, x.Inactive, x.NoPurchase, x.Pending, x.OpenInq, x.Unresolved, x.PromoSent, x.PromoConverted, x.PromoConversionWindowDays);
        }

        public async Task<RepoResult<BiRecordsPage?>> GetGraphRecordsAsync(
            int companyId, Actor actor, int n, string key, DateTime start, DateTime end,
            int? branchId, int? page, int? size,
            (string Key, string Label, decimal Min, decimal Max)[] bands, decimal noCeiling,
            Func<IReadOnlyList<LabelCount>, (List<int> Ids, bool IncludeNone, List<string> Names)?> resolveOtherSlice,
            CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<BiRecordsPage?>.Fail(scopeErr);

            var result = await ReadGraphRecordsAsync(db, n, key, start, end, page, size, scopeBranch, bands, noCeiling, resolveOtherSlice);
            return RepoResult<BiRecordsPage?>.Ok(result);
        }

        private static async Task<BiRecordsPage?> ReadGraphRecordsAsync(
            TenantCrmDbContext db, int n, string key, DateTime start, DateTime end, int? page, int? size, int? branchId,
            (string Key, string Label, decimal Min, decimal Max)[] bands, decimal noCeiling,
            Func<IReadOnlyList<LabelCount>, (List<int> Ids, bool IncludeNone, List<string> Names)?> resolveOtherSlice)
        {
            var until = end.AddDays(1);
            var p = Math.Max(1, page ?? 1);
            var s = Math.Clamp(size ?? 25, 1, 100);
            var period = $"between {Day(start)} and {Day(end)}";
            switch (n)
            {
                case 1:
                {
                    var parts = key.Split(':');
                    if (parts.Length != 2 || !DateTime.TryParseExact(parts[0] + "-01", "yyyy-MM-dd", En, DateTimeStyles.None, out var monthStart)
                        || (parts[1] != "new" && parts[1] != "returning" && parts[1] != "all")) return null;
                    var isNew = parts[1] == "new";
                    var all = parts[1] == "all";
                    var mFrom = monthStart < start ? start : monthStart;
                    var monthLast = monthStart.AddMonths(1).AddDays(-1);
                    var mTo = monthLast > end ? end : monthLast;
                    var chosen = (await ReceiptsAsync(db, mFrom, mTo, branchId)).Where(r => all || r.IsNew == isNew)
                        .Select(r => r.ReceiptNo).ToHashSet();
                    var rows = (await SaleRows(db, mFrom, mTo, status: SaleStatus.Recorded, branchId: branchId)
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
                    var topics = await InquiryTopicsAsync(db, start, until, branchId);
                    var other = resolveOtherSlice(topics);
                    if (other == null) return null;
                    var (ids, none, names) = other.Value;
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
                    if (!DateTime.TryParseExact(key + "-01", "yyyy-MM-dd", En, DateTimeStyles.None, out var month)) return null;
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
                    var band = bands.FirstOrDefault(b => b.Key == key);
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
                    var range = band.Max == noCeiling ? $"₱{band.Min:N0} or more" : band.Min == 0 ? $"under ₱{band.Max:N0}" : $"from ₱{band.Min:N0} to under ₱{band.Max:N0}";
                    var source = $"Customers whose segment is At risk or Lost today and whose lifetime value is {range}. Lifetime value = their recorded (not voided) "
                                 + "sales; the segment comes from the at-risk rules in Store settings. Source: vw_CustomerRisk (Purchases, Complaints, Feedback, RetentionActions).";
                    return Page(6, key, band.Label, "customer", source, total, items);
                }
                default:
                    return null;
            }
        }

        public async Task<RepoResult<BiRecordsPage?>> GetKpiRecordsAsync(
            int companyId, Actor actor, string key, DateTime start, DateTime end, int? branchId, int? page, int? size,
            CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<BiRecordsPage?>.Fail(scopeErr);
            return RepoResult<BiRecordsPage?>.Ok(await ReadKpiRecordsAsync(db, key, start, end, page, size, scopeBranch, ct));
        }

        /// <summary>
        /// Final round P7 (note 4): the rows each KPI counts, with the same filters as KpisAsync, so the tile's numerator and
        /// denominator can be checked row by row. Graph is 0 on these pages; Key is the catalog key.
        /// </summary>
        private static async Task<BiRecordsPage?> ReadKpiRecordsAsync(TenantCrmDbContext db, string key, DateTime start, DateTime end,
            int? page, int? size, int? branchId, CancellationToken ct)
        {
            var until = end.AddDays(1);
            var p = Math.Max(1, page ?? 1);
            var s = Math.Clamp(size ?? 25, 1, 100);
            var period = $"between {Day(start)} and {Day(end)}";
            var def = BiMetricCatalog.Find(key);
            if (def == null || def.Kind != BiMetricCatalog.KpiKind) return null;
            switch (key)
            {
                case BiMetricCatalog.ActiveCustomers:
                case BiMetricCatalog.AtRiskCustomers:
                {
                    var atRisk = key == BiMetricCatalog.AtRiskCustomers;
                    var q = from r in db.CustomerRisk.AsNoTracking()
                            join c in db.Customers.AsNoTracking() on r.CustomerId equals c.CustomerId
                            where (branchId == null || c.BranchId == branchId.Value)
                               && (atRisk ? r.Segment == RiskSegments.AtRisk : (r.Segment == RiskSegments.New || r.Segment == RiskSegments.Active))
                            select new { r, c.CustomerName };
                    var total = await q.CountAsync(ct);
                    var items = await q.OrderByDescending(x => x.r.LifetimeValue).ThenBy(x => x.CustomerName).Skip((p - 1) * s).Take(s)
                        .Select(x => new BiRecord(x.r.CustomerId, x.r.MatchedRuleId == null ? null : db.RetentionRules.Where(k => k.RuleId == x.r.MatchedRuleId).Select(k => k.Name).FirstOrDefault(),
                            x.r.LastSaleAt, x.r.CustomerId, x.CustomerName,
                            atRisk ? (x.r.Reasons ?? "") : $"Last purchase {x.r.DaysSinceLast} days ago (usually every {Math.Round(x.r.ExpectedCycleDays, 0)})",
                            x.r.LifetimeValue, x.r.Segment))
                        .ToListAsync(ct);
                    var source = atRisk
                        ? "Customers whose segment is At risk today. Ref = the retention rule that decided it; Detail = the reasons the rules gave. Source: vw_CustomerRisk with the store's active RetentionRules."
                        : "Customers whose segment is New or Active today: they bought recently enough for their own buying rhythm. Source: vw_CustomerRisk.";
                    return Page(0, key, def.Name, "customer", source, total, items);
                }
                case BiMetricCatalog.RepeatCustomerRate:
                {
                    var startDate = start.Date;
                    var endDate = end.Date;
                    var buyers = SaleRows(db, null, endDate, status: SaleStatus.Recorded).GroupBy(r => r.CustomerId)
                        .Where(g => g.Any(r => r.PurchaseDate >= startDate && r.PurchaseDate <= endDate && (branchId == null || r.BranchId == branchId.Value)))
                        .Select(g => new { CustomerId = g.Key, Receipts = g.Count(), Last = g.Max(r => r.PurchaseDate), Value = g.Sum(r => r.RecordedTotal) });
                    var total = await buyers.CountAsync(ct);
                    var rows = await (from b in buyers
                                      join c in db.Customers.AsNoTracking() on b.CustomerId equals c.CustomerId
                                      orderby b.Receipts descending, c.CustomerName
                                      select new { b.CustomerId, c.CustomerName, b.Receipts, b.Last, b.Value })
                        .Skip((p - 1) * s).Take(s).ToListAsync(ct);
                    var source = $"Customers who bought {period}. Status Repeat = 2 or more receipts up to {Day(end)} (counted in the rate); One-time = only one. "
                                 + "Voided receipts are left out. Source: Receipts and Purchases.";
                    return Page(0, key, def.Name, "customer", source, total, rows.Select(r => new BiRecord(r.CustomerId, $"{r.Receipts} receipts", r.Last,
                        r.CustomerId, r.CustomerName, r.Receipts >= 2 ? "Bought more than once" : "First and only receipt so far", r.Value, r.Receipts >= 2 ? "Repeat" : "One-time")));
                }
                case BiMetricCatalog.InquiryConversion:
                {
                    var q = db.Inquiries.AsNoTracking().Where(i => (branchId == null || i.BranchId == branchId.Value) && i.CreatedAt >= start && i.CreatedAt < until);
                    var total = await q.CountAsync(ct);
                    var items = await q.OrderByDescending(i => i.Status == InquiryStatus.Converted).ThenByDescending(i => i.CreatedAt).Skip((p - 1) * s).Take(s)
                        .Select(i => new BiRecord(i.InquiryId, i.ConvertedReceiptId == null ? null : i.ConvertedReceipt!.ReceiptNo, i.CreatedAt, i.CustomerId,
                            i.Customer!.CustomerName, i.Subject, null, i.Status)).ToListAsync(ct);
                    var source = $"Inquiries logged {period}, any status. Converted ones are the rate's numerator; Ref = the receipt they became. Source: Inquiries table.";
                    return Page(0, key, def.Name, "inquiry", source, total, items);
                }
                case BiMetricCatalog.ComplaintResolution:
                {
                    var q = db.Complaints.AsNoTracking().Where(c => (branchId == null || c.BranchId == branchId.Value) && c.CreatedAt >= start && c.CreatedAt < until);
                    var total = await q.CountAsync(ct);
                    var items = await q.OrderByDescending(c => c.CreatedAt).Skip((p - 1) * s).Take(s)
                        .Select(c => new BiRecord(c.ComplaintId, c.ComplaintType!.Name, c.CreatedAt, c.CustomerId, c.Customer!.CustomerName, c.Details,
                            c.ResolvedAt == null ? null : (decimal?)EF.Functions.DateDiffDay(c.CreatedAt, c.ResolvedAt.Value), c.Status)).ToListAsync(ct);
                    var source = $"Complaints logged {period}, any status. Resolved ones are the rate's numerator; Value = days to resolve. Source: Complaints table.";
                    return Page(0, key, def.Name, "complaint", source, total, items);
                }
                case BiMetricCatalog.AverageRating:
                {
                    var q = db.Feedback.AsNoTracking().Where(f => (branchId == null || f.BranchId == branchId.Value) && f.CreatedAt >= start && f.CreatedAt < until);
                    var total = await q.CountAsync(ct);
                    var items = await q.OrderByDescending(f => f.CreatedAt).Skip((p - 1) * s).Take(s)
                        .Select(f => new BiRecord(f.FeedbackId, null, f.CreatedAt, f.CustomerId, f.Customer!.CustomerName, f.Comment ?? "", (decimal)f.Rating, null))
                        .ToListAsync(ct);
                    var source = $"Feedback ratings given {period}; Value = the rating (1 to 5). The KPI is their average. Source: Feedback table.";
                    return Page(0, key, def.Name, "feedback", source, total, items);
                }
                case BiMetricCatalog.RetentionSuccess:
                {
                    var q = db.RetentionActions.AsNoTracking().Where(a => (branchId == null || a.BranchId == branchId.Value) && a.OutcomeAt >= start && a.OutcomeAt < until
                        && a.Status != RetentionStatus.Pending);
                    var total = await q.CountAsync(ct);
                    var items = await q.OrderByDescending(a => a.OutcomeAt).Skip((p - 1) * s).Take(s)
                        .Select(a => new BiRecord(a.ActionId, a.ActionType!.Name, a.OutcomeAt, a.CustomerId, a.Customer!.CustomerName, a.Justification, null, a.Status))
                        .ToListAsync(ct);
                    var source = $"Retention actions whose outcome was recorded {period}. Retained ones are the rate's numerator; pending actions are left out. Source: RetentionActions table.";
                    return Page(0, key, def.Name, "action", source, total, items);
                }
                default:
                    return null;
            }
        }

        private static BiRecordsPage Page(int graph, string key, string label, string kind, string source, int total, IEnumerable<BiRecord> items) =>
            new(graph, key, label, kind, source, total, items.ToList());

        private static async Task<BiKpiCounts> KpisAsync(TenantCrmDbContext db, DateTime start, DateTime until, DateTime prevStart, DateTime prevEnd,
            int? branchId, CancellationToken ct)
        {
            var startDate = start.Date;
            var endDate = until.AddDays(-1).Date;
            var prevStartDate = prevStart.Date;
            var prevLast = prevEnd.Date;
            var perCustomer = await SaleRows(db, null, endDate, status: SaleStatus.Recorded)
                .GroupBy(r => r.CustomerId)
                .Select(x => new
                {
                    TotalUpToEnd = x.Count(),
                    TotalUpToPrevEnd = x.Count(r => r.PurchaseDate <= prevLast),
                    InPeriod = x.Any(r => r.PurchaseDate >= startDate && r.PurchaseDate <= endDate && (branchId == null || r.BranchId == branchId.Value)),
                    InPrevPeriod = x.Any(r => r.PurchaseDate >= prevStartDate && r.PurchaseDate <= prevLast && (branchId == null || r.BranchId == branchId.Value))
                })
                .ToListAsync(ct);

            var inq = await db.Inquiries.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= prevStart && x.CreatedAt < until).GroupBy(x => 1)
                .Select(x => new
                {
                    Conv = x.Count(i => i.CreatedAt >= start && i.Status == InquiryStatus.Converted),
                    All = x.Count(i => i.CreatedAt >= start),
                    PrevConv = x.Count(i => i.CreatedAt < start && i.Status == InquiryStatus.Converted),
                    PrevAll = x.Count(i => i.CreatedAt < start)
                }).FirstOrDefaultAsync(ct);

            var cmp = await db.Complaints.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= prevStart && x.CreatedAt < until).GroupBy(x => 1)
                .Select(x => new
                {
                    Res = x.Count(c => c.CreatedAt >= start && c.Status == ComplaintStatus.Resolved),
                    All = x.Count(c => c.CreatedAt >= start),
                    PrevRes = x.Count(c => c.CreatedAt < start && c.Status == ComplaintStatus.Resolved),
                    PrevAll = x.Count(c => c.CreatedAt < start)
                }).FirstOrDefaultAsync(ct);

            var rating = await db.Feedback.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= prevStart && x.CreatedAt < until).GroupBy(x => 1)
                .Select(x => new
                {
                    Sum = x.Sum(f => f.CreatedAt >= start ? (int)f.Rating : 0),
                    N = x.Count(f => f.CreatedAt >= start),
                    PrevSum = x.Sum(f => f.CreatedAt < start ? (int)f.Rating : 0),
                    PrevN = x.Count(f => f.CreatedAt < start)
                }).FirstOrDefaultAsync(ct);

            var ret = await db.RetentionActions.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.OutcomeAt >= prevStart && x.OutcomeAt < until).GroupBy(x => 1)
                .Select(x => new
                {
                    Ret = x.Count(a => a.OutcomeAt >= start && a.Status == RetentionStatus.Retained),
                    Outc = x.Count(a => a.OutcomeAt >= start && a.Status != RetentionStatus.Pending),
                    PrevRet = x.Count(a => a.OutcomeAt < start && a.Status == RetentionStatus.Retained),
                    PrevOutc = x.Count(a => a.OutcomeAt < start && a.Status != RetentionStatus.Pending)
                }).FirstOrDefaultAsync(ct);

            return new BiKpiCounts(
                perCustomer.Count(c => c.InPeriod && c.TotalUpToEnd >= 2),
                perCustomer.Count(c => c.InPeriod),
                perCustomer.Count(c => c.InPrevPeriod && c.TotalUpToPrevEnd >= 2),
                perCustomer.Count(c => c.InPrevPeriod),
                inq?.Conv ?? 0, inq?.All ?? 0, inq?.PrevConv ?? 0, inq?.PrevAll ?? 0,
                cmp?.Res ?? 0, cmp?.All ?? 0, cmp?.PrevRes ?? 0, cmp?.PrevAll ?? 0,
                rating?.Sum ?? 0, rating?.N ?? 0, rating?.PrevSum ?? 0, rating?.PrevN ?? 0,
                ret?.Ret ?? 0, ret?.Outc ?? 0, ret?.PrevRet ?? 0, ret?.PrevOutc ?? 0);
        }

        private static List<DateTime> Months(DateTime start, DateTime end)
        {
            var months = new List<DateTime>();
            for (var m = new DateTime(start.Year, start.Month, 1); m <= end; m = m.AddMonths(1)) months.Add(m);
            return months;
        }

        private sealed record GraphParts(List<MonthSplit> ReturningVsNew, List<LabelCount> InquiryTopics, List<LabelCount> ComplaintTypes,
            List<OutcomeRow> RetentionOutcomes);

        private static async Task<GraphParts> GraphsAsync(TenantCrmDbContext db, DateTime start, DateTime end, DateTime until,
            int? branchId, CancellationToken ct)
        {
            var months = Months(start, end);

            var receipts = await ReceiptsAsync(db, start, end, branchId, ct);
            var g1 = months.Select(m => new MonthSplit(MonthKey(m),
                receipts.Count(r => MonthKey(r.Date) == MonthKey(m) && r.IsNew), receipts.Count(r => MonthKey(r.Date) == MonthKey(m) && !r.IsNew))).ToList();

            var g2 = await InquiryTopicsAsync(db, start, until, branchId, ct);

            var g3 = await db.Complaints.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= start && x.CreatedAt < until)
                .GroupBy(x => new { x.ComplaintTypeId, x.ComplaintType!.Name })
                .Select(x => new LabelCount(x.Key.Name, x.Count(), x.Key.ComplaintTypeId)).ToListAsync(ct);
            g3 = g3.OrderByDescending(x => x.Count).ThenBy(x => x.Label).ToList();

            var outcomes = await db.RetentionActions.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.OutcomeAt >= start && x.OutcomeAt < until && x.Status != RetentionStatus.Pending)
                .GroupBy(x => new { x.ActionTypeId, x.ActionType!.Name, x.Status })
                .Select(x => new { x.Key.ActionTypeId, x.Key.Name, x.Key.Status, N = x.Count() }).ToListAsync(ct);
            var g4 = outcomes.GroupBy(x => new { x.ActionTypeId, x.Name })
                .Select(x => new OutcomeRow(x.Key.ActionTypeId, x.Key.Name,
                    x.Where(o => o.Status == RetentionStatus.Retained).Sum(o => o.N),
                    x.Where(o => o.Status == RetentionStatus.NoResponse).Sum(o => o.N),
                    x.Where(o => o.Status == RetentionStatus.Lost).Sum(o => o.N)))
                .OrderByDescending(r => r.Total == 0 ? 0 : (double)r.Retained / r.Total).ThenByDescending(r => r.Total).ToList();

            return new GraphParts(g1, g2, g3, g4);
        }

        private static async Task<List<LabelCount>> InquiryTopicsAsync(TenantCrmDbContext db, DateTime start, DateTime until, int? branchId = null, CancellationToken ct = default)
        {
            var rows = await db.Inquiries.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= start && x.CreatedAt < until)
                .GroupBy(x => new { x.CategoryId, Name = x.Category != null ? x.Category.Name : "No category" })
                .Select(g => new LabelCount(g.Key.Name, g.Count(), g.Key.CategoryId)).ToListAsync(ct);
            return rows.OrderByDescending(x => x.Count).ThenBy(x => x.Label).ToList();
        }

        private static async Task<List<ReceiptRow>> ReceiptsAsync(TenantCrmDbContext db, DateTime start, DateTime end, int? branchId = null, CancellationToken ct = default)
        {
            var first = await SaleRows(db, null, end, status: SaleStatus.Recorded)
                .GroupBy(r => r.CustomerId).Select(g => new { CustomerId = g.Key, First = g.Min(r => r.PurchaseDate) })
                .ToDictionaryAsync(x => x.CustomerId, x => x.First, ct);
            var rows = await SaleRows(db, start, end, status: SaleStatus.Recorded, branchId: branchId)
                .Select(r => new { r.ReceiptNo, r.PurchaseDate, r.CustomerId }).ToListAsync(ct);
            return rows.Select(r => new ReceiptRow(r.ReceiptNo, r.PurchaseDate, r.CustomerId,
                first.TryGetValue(r.CustomerId, out var d) && d.Date == r.PurchaseDate.Date)).ToList();
        }

        private sealed record RiskParts(List<BiRiskEntry> Rows, List<ResolvedComplaint> Resolved, int AskedNeverBought, int PastLimit, int DuePast);

        private static async Task<RiskParts> RiskAsync(TenantCrmDbContext db, DateTime start, DateTime until, TenantSetting settings,
            int? branchId, CancellationToken ct)
        {
            var rows = await (from r in db.CustomerRisk.AsNoTracking()
                              join c in db.Customers.AsNoTracking() on r.CustomerId equals c.CustomerId
                              where branchId == null || c.BranchId == branchId.Value
                              orderby r.LifetimeValue descending, c.CustomerName
                              select new BiRiskEntry(r.CustomerId, c.CustomerName, r.DaysSinceLast, r.LifetimeValue, r.Segment, r.ExpectedCycleDays,
                                  db.RetentionActions.Any(a => a.CustomerId == r.CustomerId && a.Status == RetentionStatus.Pending)))
                .ToListAsync(ct);

            var resolved = await db.Complaints.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= start && x.CreatedAt < until && x.ResolvedAt != null)
                .Select(x => new ResolvedComplaint(x.ComplaintType!.Name, x.CreatedAt, x.ResolvedAt!.Value)).ToListAsync(ct);

            var askedNeverBought = await db.Customers.AsNoTracking().CountAsync(c => c.IsActive
                && db.Inquiries.Any(i => i.CustomerId == c.CustomerId && (branchId == null || i.BranchId == branchId.Value) && i.CreatedAt >= start && i.CreatedAt < until)
                && !db.Receipts.Any(r => r.CustomerId == c.CustomerId && r.Lines.Any(p => !p.IsVoided)), ct);

            var overdueBefore = StoreClock.Now.AddDays(-settings.ComplaintTimeLimitDays);
            var pastLimit = await db.Complaints.AsNoTracking()
                .CountAsync(c => (branchId == null || c.BranchId == branchId.Value) && c.Status != ComplaintStatus.Resolved && c.CreatedAt < overdueBefore, ct);

            var today = StoreClock.Today;
            var duePast = await db.RetentionActions.AsNoTracking()
                .CountAsync(a => (branchId == null || a.BranchId == branchId.Value) && a.Status == RetentionStatus.Pending && a.DueDate < today, ct);

            return new RiskParts(rows, resolved, askedNeverBought, pastLimit, duePast);
        }

        private static async Task<(string? Name, int N)> MostAskedAsync(TenantCrmDbContext db, DateTime start, DateTime until, int? categoryId,
            int? branchId, CancellationToken ct)
        {
            var asked = await db.Inquiries.AsNoTracking()
                .Where(i => (branchId == null || i.BranchId == branchId.Value) && i.CreatedAt >= start && i.CreatedAt < until && i.CategoryId == categoryId && i.ProductId != null)
                .GroupBy(i => i.Product!.ProductName).Select(x => new { Name = x.Key, N = x.Count() })
                .OrderByDescending(x => x.N).FirstOrDefaultAsync(ct);
            return asked == null ? (null, 0) : (asked.Name, asked.N);
        }

        private static Task<int> OpenInCategoryAsync(TenantCrmDbContext db, int? categoryId, TenantSetting settings, int? branchId, CancellationToken ct)
        {
            var stale = StoreClock.Now.AddDays(-settings.InquiryFollowUpDays);
            return db.Inquiries.AsNoTracking().CountAsync(i => (branchId == null || i.BranchId == branchId.Value) && i.CategoryId == categoryId && i.Status == InquiryStatus.Open && i.CreatedAt < stale, ct);
        }

        private static Task<int> PeopleAsync(TenantCrmDbContext db, DateTime start, DateTime until, int? typeId, int? branchId, CancellationToken ct) =>
            db.Complaints.AsNoTracking()
                .Where(c => (branchId == null || c.BranchId == branchId.Value) && c.CreatedAt >= start && c.CreatedAt < until && c.ComplaintTypeId == typeId)
                .Select(c => c.CustomerId).Distinct().CountAsync(ct);
    }
}
