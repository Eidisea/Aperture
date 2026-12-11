using System.Data;
using System.Security.Claims;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    public sealed record SaleLineSave(int ProductId, short Quantity, decimal Amount, string? SerialNo = null);

    /// <summary>One receipt: the customer, an optional receipt number, the date, the payment and its lines.</summary>
    public sealed record SaleSave(int CustomerId, string? ReceiptNo, DateTime? SaleDate, string PaymentMethod, List<SaleLineSave> Lines);

    /// <summary>Void a receipt: reason must come from VoidReasons.All; optional note (200 chars max).</summary>
    public sealed record VoidRequest(string Reason, string? VoidNote = null);

    public sealed record SaleSummary(string ReceiptNo, DateTime SaleDate, int CustomerId, string CustomerName, string Items,
        int LineCount, string PaymentMethod, decimal Total, string Status, string RecordedBy);

    /// <summary>One receipt as GET /sales, the Reports preview and the operational PDF all read it.</summary>
    /// <summary>An item on a sale being saved: its name, category and the category's kind (Service lines skip stock).</summary>
    public sealed record SaleItem(int ProductId, string ProductName, int? CategoryId, string? Kind);

    /// <summary>A list's sale count and recorded amount.</summary>
    public sealed record SaleTotals(int Count, decimal Amount);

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

        /// <summary>"Sensor cleaning + 2 more".</summary>
        public string Items => LineCount > 1 ? $"{ItemName} + {LineCount - 1} more" : ItemName;
        public string Status => Voided ? SaleStatus.Voided : SaleStatus.Recorded;
    }

    public sealed record SaleLineView(int PurchaseId, int? ProductId, string ItemName, string CategoryName, string Kind,
        short Quantity, decimal Amount, bool IsVoided, string? SerialNo = null);

    public sealed record SaleDetail(string ReceiptNo, DateTime SaleDate, int CustomerId, string CustomerName, string? ContactNumber,
        string PaymentMethod, decimal Total, string Status, string RecordedBy, DateTime RecordedAt,
        string? VoidReason, DateTime? VoidedAt, List<SaleLineView> Lines, string? VoidNote = null);

    public sealed record SaleSaved(string ReceiptNo, decimal Total, int Lines, int WaitlistClosed, string Message);

    public static class SaleStatus
    {
        public const string Recorded = "Recorded";
        public const string Voided = "Voided";
    }

    /// <summary>
    /// Sales (plan 5.5, 5.6): one receipt, many items. A sale is the Purchases rows that share one
    /// ReceiptNo. Product lines go through usp_RecordPurchase (stock and waitlist); service lines never
    /// touch stock. A blank receipt number gets the store's next S-number. Sales are never edited; a
    /// mistake is voided (every line, stock returned) and recorded again.
    /// </summary>
    public static class SalesEndpoints
    {
        public const int MaxLines = 50;
        private static readonly string[] SaleSortKeys = { "saleDate", "receiptNo", "customerName", "total", "paymentMethod", "status" };

        public static void MapSalesEndpoints(this RouteGroupBuilder tenant)
        {
            // ----- Record a sale -----
            tenant.MapPost("/sales", (SaleSave body, ITenantDbContextFactory f, ClaimsPrincipal u) => SaveSaleAsync(body, f, u, null));

            // ----- One row per receipt -----
            // q: customer, receipt number or any item on it. Filters: customerId, from/to, payment, status (Recorded, Voided).
            tenant.MapGet("/sales", async (string? q, int? customerId, DateTime? from, DateTime? to, string? payment, string? status,
                int? branchId, int? page, int? size, string? sortBy, string? sortDir, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                if (!TryParseSort(sortBy, sortDir, SaleSortKeys, true, out var sort, out var sortErr)) return sortErr!;
                await using var db1 = await f.OpenAsync(u);
                var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db1, u, branchId, ct);
                if (scopeErr != null) return scopeErr;
                await using var db2 = await f.OpenAsync(u);
                var totalsTask = TotalsAsync(SaleRows(db1, from, to, customerId, payment, q, status, scopeBranch), ct);
                var itemsTask = PageAsync(SaleRows(db2, from, to, customerId, payment, q, status, scopeBranch), page, size, sort, ct);
                await Task.WhenAll(totalsTask, itemsTask);
                var totals = await totalsTask;
                return Results.Ok(new { items = await itemsTask, total = totals.Count, totalAmount = totals.Amount });
            });

            // ----- The receipt number a blank one would get now (the Record sale placeholder: "S-2026-0043 if left blank") -----
            tenant.MapGet("/sales/next-receipt", async (DateTime? date, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                return Results.Ok(new { receiptNo = await NextReceiptNoAsync(db, (date ?? StoreClock.Today).Year) });
            });

            // ----- One sale with its lines -----
            tenant.MapGet("/sales/{receiptNo}", async (string receiptNo, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                var detail = await DetailAsync(db, receiptNo);
                return detail == null ? NotFound($"OR {receiptNo}") : Results.Ok(detail);
            });

            // ----- Void a sale: every line, with one reason from VoidReasons.All + optional note; stock for every product line goes back -----
            tenant.MapPost("/sales/{receiptNo}/void", async (string receiptNo, VoidRequest body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                var reason = Clean(body.Reason);
                if (reason == null || !VoidReasons.All.Contains(reason))
                    return FieldError("reason", $"Choose a void reason: {string.Join(", ", VoidReasons.All)}.");
                var voidNote = Clean(body.VoidNote);
                if (voidNote is { Length: > 200 })
                    return FieldError("voidNote", "Void note: 200 characters or fewer.");
                await using var db = await f.OpenAsync(u);
                var lines = await db.Purchases.AsNoTracking().Where(p => p.ReceiptNo == receiptNo)
                    .Select(p => new { p.PurchaseId, p.ProductId, p.IsVoided, Kind = p.Category!.Kind }).ToListAsync();
                if (lines.Count == 0) return NotFound($"OR {receiptNo}");
                if (lines.All(l => l.IsVoided)) return Conflict($"OR {receiptNo} is already voided.");

                var a = u.Actor();
                await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
                try
                {
                    foreach (var line in lines.Where(l => !l.IsVoided))
                    {
                        if (line.ProductId != null && line.Kind != CategoryKinds.Service)
                            await StockProcedures.VoidPurchaseAsync(db, line.PurchaseId, reason, a.UserId);   // stock goes back
                        else
                            await db.Purchases.Where(p => p.PurchaseId == line.PurchaseId && !p.IsVoided)
                                .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsVoided, true).SetProperty(p => p.VoidReason, reason)
                                    .SetProperty(p => p.VoidedAt, StoreClock.Now).SetProperty(p => p.VoidedBy, a.UserId));
                    }
                    if (voidNote != null)
                        await db.Purchases.Where(p => p.ReceiptNo == receiptNo && p.IsVoided)
                            .ExecuteUpdateAsync(s => s.SetProperty(p => p.VoidNote, voidNote));
                    await tx.CommitAsync();
                }
                catch (Exception ex) when (StockProcedures.ProcedureError(ex) == StockProcedures.AlreadyVoided)
                {
                    await StockProcedures.EndQuietlyAsync(tx);
                    return Conflict($"OR {receiptNo} was voided by someone else just now.");
                }
                return Results.Ok(await DetailAsync(db, receiptNo));
            });
        }

        /// <summary>The first Purchases row of each receipt (one row per sale).</summary>
        /// <summary>
        /// The sales list: one row per receipt (its first line carries the date, customer and payment), with the line count,
        /// the total and whether every line is voided. GET /sales pages it; the Reports preview counts it; the operational
        /// PDF prints it. Dates are inclusive; status is Recorded or Voided (null: both).
        /// </summary>
        public static IQueryable<SaleRow> SaleRows(TenantCrmDbContext db, DateTime? from = null, DateTime? to = null, int? customerId = null,
            string? payment = null, string? q = null, string? status = null, int? branchId = null)
        {
            var firstLines = FirstLines(db);
            if (branchId != null) firstLines = firstLines.Where(p => p.BranchId == branchId.Value);
            if (customerId != null) firstLines = firstLines.Where(p => p.CustomerId == customerId);
            if (from != null) firstLines = firstLines.Where(p => p.PurchaseDate >= from.Value.Date);
            if (to != null) firstLines = firstLines.Where(p => p.PurchaseDate <= to.Value.Date);
            if (Clean(payment) is string pay) firstLines = firstLines.Where(p => p.PaymentMethod == pay);
            if (Clean(q) is string term)
                firstLines = firstLines.Where(p => p.ReceiptNo!.Contains(term) || p.Customer!.CustomerName.Contains(term)
                    || db.Purchases.Any(o => o.ReceiptNo == p.ReceiptNo
                        && (o.ItemName.Contains(term) || (o.SerialNo != null && o.SerialNo.Contains(term)))));

            var rows = firstLines.Select(p => new SaleRow
            {
                ReceiptNo = p.ReceiptNo!, PurchaseDate = p.PurchaseDate, CustomerId = p.CustomerId, BranchId = p.BranchId, CustomerName = p.Customer!.CustomerName,
                ItemName = p.ItemName, PaymentMethod = p.PaymentMethod, CreatedByName = p.CreatedByName, PurchaseId = p.PurchaseId,
                LineCount = db.Purchases.Count(o => o.ReceiptNo == p.ReceiptNo),
                Total = db.Purchases.Where(o => o.ReceiptNo == p.ReceiptNo).Sum(o => o.Amount),
                RecordedTotal = db.Purchases.Where(o => o.ReceiptNo == p.ReceiptNo && !o.IsVoided).Sum(o => (decimal?)o.Amount) ?? 0m,
                Voided = !db.Purchases.Any(o => o.ReceiptNo == p.ReceiptNo && !o.IsVoided)
            });
            if (Clean(status) is string st)
                rows = st == SaleStatus.Voided ? rows.Where(r => r.Voided) : rows.Where(r => !r.Voided);
            return rows;
        }

        /// <summary>How many sales and their recorded amount (voided lines left out), in one statement.</summary>
        public static async Task<SaleTotals> TotalsAsync(IQueryable<SaleRow> rows, CancellationToken ct = default) =>
            await rows.GroupBy(r => 1).Select(g => new SaleTotals(g.Count(), g.Sum(r => r.RecordedTotal))).FirstOrDefaultAsync(ct)
            ?? new SaleTotals(0, 0.00m);   // 0.00 like SQL's SUM, so the answer reads as before

        /// <summary>One page of the sales list, newest first (no COUNT: <see cref="TotalsAsync"/> gives the total).</summary>
        public static Task<List<SaleSummary>> PageAsync(IQueryable<SaleRow> rows, int? page, int? size, CancellationToken ct = default) =>
            PageAsync(rows, page, size, new SortRequest(null, true), ct);

        public static async Task<List<SaleSummary>> PageAsync(IQueryable<SaleRow> rows, int? page, int? size, SortRequest sort,
            CancellationToken ct = default)
        {
            var ordered = sort.Key switch
            {
                "receiptNo" => sort.Descending ? rows.OrderByDescending(r => r.ReceiptNo).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.ReceiptNo).ThenBy(r => r.PurchaseId),
                "customerName" => sort.Descending ? rows.OrderByDescending(r => r.CustomerName).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.CustomerName).ThenBy(r => r.PurchaseId),
                "total" => sort.Descending ? rows.OrderByDescending(r => r.Total).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.Total).ThenBy(r => r.PurchaseId),
                "paymentMethod" => sort.Descending ? rows.OrderByDescending(r => r.PaymentMethod).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.PaymentMethod).ThenBy(r => r.PurchaseId),
                "status" => sort.Descending ? rows.OrderByDescending(r => r.Voided).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.Voided).ThenByDescending(r => r.PurchaseId),
                "saleDate" => sort.Descending ? rows.OrderByDescending(r => r.PurchaseDate).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.PurchaseDate).ThenBy(r => r.PurchaseId),
                _ => sort.Descending ? rows.OrderByDescending(r => r.PurchaseDate).ThenByDescending(r => r.PurchaseId) : rows.OrderBy(r => r.PurchaseDate).ThenBy(r => r.PurchaseId)
            };
            return (await ordered.ToPageItemsAsync(page, size, ct))
                .Select(r => new SaleSummary(r.ReceiptNo, r.PurchaseDate, r.CustomerId, r.CustomerName,
                    r.Items, r.LineCount, r.PaymentMethod, r.Total, r.Status, r.CreatedByName)).ToList();
        }

        /// <summary>
        /// Home's "Sales this month" and last month's amount (recorded sales only), in one statement: the sales from the first
        /// of last month on, split at the first of this month.
        /// </summary>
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

        public static IQueryable<Purchase> FirstLines(TenantCrmDbContext db) =>
            db.Purchases.AsNoTracking().Where(p => p.ReceiptNo != null
                && !db.Purchases.Any(o => o.ReceiptNo == p.ReceiptNo && o.PurchaseId < p.PurchaseId));

        /// <summary>The store's next automatic receipt number for a year: S-2026-0001, S-2026-0002, ...</summary>
        public static async Task<string> NextReceiptNoAsync(TenantCrmDbContext db, int year)
        {
            var prefix = $"S-{year}-";
            var pattern = prefix + "%";
            var last = await db.Database.SqlQuery<int>($@"
                SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(ReceiptNo, {prefix.Length + 1}, 10) AS int)), 0) AS [Value]
                FROM dbo.Purchases WITH (UPDLOCK, HOLDLOCK) WHERE ReceiptNo LIKE {pattern}").SingleAsync();
            return $"{prefix}{last + 1:0000}";
        }

        public static async Task<SaleDetail?> DetailAsync(TenantCrmDbContext db, string receiptNo)
        {
            var lines = await db.Purchases.AsNoTracking().Where(p => p.ReceiptNo == receiptNo).OrderBy(p => p.PurchaseId)
                .Select(p => new
                {
                    p.PurchaseId, p.ProductId, p.ItemName, CategoryName = p.Category!.Name, p.Category.Kind, p.Quantity, p.Amount,
                    p.IsVoided, p.VoidReason, p.VoidNote, p.VoidedAt, p.SerialNo, p.PurchaseDate, p.CustomerId, p.Customer!.CustomerName,
                    p.Customer.ContactNumber, p.PaymentMethod, p.CreatedByName, p.CreatedAt
                }).ToListAsync();
            if (lines.Count == 0) return null;
            var first = lines[0];
            var voided = lines.All(l => l.IsVoided);
            return new SaleDetail(receiptNo, first.PurchaseDate, first.CustomerId, first.CustomerName, first.ContactNumber,
                first.PaymentMethod, lines.Sum(l => l.Amount), voided ? SaleStatus.Voided : SaleStatus.Recorded, first.CreatedByName,
                first.CreatedAt, voided ? lines.First(l => l.IsVoided).VoidReason : null, voided ? lines.Max(l => l.VoidedAt) : null,
                lines.Select(l => new SaleLineView(l.PurchaseId, l.ProductId, l.ItemName, l.CategoryName, l.Kind, l.Quantity,
                    l.Amount, l.IsVoided, l.SerialNo)).ToList(),
                voided ? lines.FirstOrDefault(l => l.IsVoided && l.VoidNote != null)?.VoidNote : null);
        }

        /// <summary>The save behind POST /sales, also used by POST /tenant/sync with a SyncStamp (Revisions R1).</summary>
        public static async Task<IResult> SaveSaleAsync(SaleSave body, ITenantDbContextFactory f, ClaimsPrincipal u, SyncStamp? sync)
        {
            await using var db = await f.OpenAsync(u);
            return await SaveSaleAsync(body, db, u, sync);
        }

        /// <summary>The same save on a context the caller owns (POST /tenant/sync runs a whole batch on one, PERF-11).</summary>
        public static async Task<IResult> SaveSaleAsync(SaleSave body, TenantCrmDbContext db, ClaimsPrincipal u, SyncStamp? sync,
            SemaphoreSlim? gate = null)
        {
            var date = (body.SaleDate ?? StoreClock.Today).Date;
            if (date > StoreClock.Today) return FieldError("saleDate", "The date cannot be in the future.");
            if (date < StoreClock.Today.AddYears(-1)) return FieldError("saleDate", "The date cannot be more than one year ago.");
            if (!PaymentMethods.All.Contains(body.PaymentMethod)) return FieldError("paymentMethod", "Choose how the customer paid.");
            if (body.Lines == null || body.Lines.Count == 0) return FieldError("lines", "Add at least one item.");
            if (body.Lines.Count > MaxLines) return FieldError("lines", $"A sale can have up to {MaxLines} items.");
            for (var i = 0; i < body.Lines.Count; i++)
            {
                if (body.Lines[i].Quantity < 1 || body.Lines[i].Quantity > 999)
                    return LineProblem(i, 400, "Quantity must be between 1 and 999.", field: "qty");
                if (body.Lines[i].Amount <= 0)
                    return LineProblem(i, 400, "Enter the amount for this item.", field: "amount");
                if (body.Lines[i].Amount > 1_000_000m)
                    return LineProblem(i, 400, "Amount cannot exceed ₱1,000,000 per line.", field: "amount");
                if (Clean(body.Lines[i].SerialNo) is { Length: > 40 })
                    return LineProblem(i, 400, "Serial number: 40 characters or fewer.", field: "serialNo");
            }
            var wanted = Clean(body.ReceiptNo);
            if (wanted is { Length: > 30 }) return FieldError("receiptNo", "Receipt number: 30 characters or fewer.");

            var ids = body.Lines.Select(l => l.ProductId).Distinct().ToList();
            // one statement (PERF-12): the customer is active, the items in use, and the customer's open waitlist entries for
            // these items (the ones the sale closes get a "Sold" step)
            var head = await db.Customers.AsNoTracking().Where(c => c.CustomerId == body.CustomerId && c.IsActive)
                .Select(c => new
                {
                    Items = db.Products.Where(p => ids.Contains(p.ProductId) && p.IsActive)
                        .Select(p => new SaleItem(p.ProductId, p.ProductName, p.CategoryId, p.Category != null ? p.Category.Kind : null)).ToList(),
                    Waiting = db.Inquiries
                        .Where(q => q.CustomerId == c.CustomerId && q.ProductId != null && ids.Contains(q.ProductId.Value)
                                    && (q.WaitlistStatus == WaitlistStatus.Waiting || q.WaitlistStatus == WaitlistStatus.Contacted))
                        .Select(q => q.InquiryId).ToList()
                }).FirstOrDefaultAsync();
            if (head == null) return NotFound("The customer");
            var items = head.Items.ToDictionary(p => p.ProductId);
            for (var i = 0; i < body.Lines.Count; i++)
            {
                if (!items.TryGetValue(body.Lines[i].ProductId, out var item)) return LineProblem(i, 404, "That item is not in use.");
                if (item.CategoryId == null) return LineProblem(i, 400, $"{item.ProductName} has no category. Set one in Stock first.");
            }

            var a = u.Actor();
            var waitingIds = head.Waiting.Distinct().ToList();
            // Serializable: the receipt check and the next S-number hold their range until commit.
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            // POST /tenant/sync saves a batch in parallel lanes (PERF-11): its sales take turns from the receipt check to the commit,
            // because two serializable receipt checks over the same range deadlock each other when both then insert
            using var held = await HoldAsync(gate);
            string receiptNo;
            if (wanted != null)
            {
                if (await db.Purchases.AnyAsync(p => p.ReceiptNo == wanted))
                {
                    await tx.RollbackAsync();
                    return FieldError("receiptNo", $"Receipt {wanted} is already used by another sale. Check the number on the receipt.", 409);
                }
                receiptNo = wanted;
            }
            else receiptNo = await NextReceiptNoAsync(db, date.Year);

            var waitlistClosed = 0;
            var unsaved = false;   // service lines added since the last save (PERF-12: saved together)
            var serviceLines = new List<Purchase>();   // in the sale's order
            var stockLines = false;                    // a line went through usp_RecordPurchase
            for (var i = 0; i < body.Lines.Count; i++)
            {
                var line = body.Lines[i];
                var item = items[line.ProductId];
                if (item.Kind == CategoryKinds.Service)
                {
                    // A service never has or uses stock (and has no serial number): saved directly, no stock procedure.
                    var row = new Purchase
                    {
                        BranchId = a.BranchId, CustomerId = body.CustomerId, ReceiptNo = receiptNo, ProductId = line.ProductId,
                        ItemName = item.ProductName.Length > 200 ? item.ProductName[..200] : item.ProductName,
                        CategoryId = item.CategoryId!.Value, Quantity = line.Quantity, Amount = line.Amount,
                        PaymentMethod = body.PaymentMethod, PurchaseDate = date, CreatedAt = StoreClock.Now,
                        CreatedBy = a.UserId, CreatedByName = a.Name
                    };
                    db.Purchases.Add(row);
                    serviceLines.Add(row);
                    unsaved = true;
                    continue;
                }
                // the service lines before this product line are saved first, so the lines keep the sale's order (SyncLineId)
                if (unsaved) { await db.SaveChangesAsync(); unsaved = false; }
                stockLines = true;
                try
                {
                    var r = await StockProcedures.RecordPurchaseAsync(db, a, body.CustomerId, receiptNo, line.ProductId,
                        line.Quantity, line.Amount, body.PaymentMethod, date);
                    if (Clean(line.SerialNo) is string serial)
                        await db.Purchases.Where(p => p.PurchaseId == r.PurchaseId)
                            .ExecuteUpdateAsync(s => s.SetProperty(p => p.SerialNo, serial));
                    waitlistClosed += r.WaitlistClosed;
                }
                catch (Exception ex) when (StockProcedures.ProcedureError(ex) == StockProcedures.NotEnoughStock)
                {
                    await StockProcedures.EndQuietlyAsync(tx);   // usp_RecordPurchase already rolled everything back
                    var onHand = await db.Inventories.AsNoTracking()
                        .Where(x => x.ProductId == line.ProductId && x.BranchId == a.BranchId)
                        .Select(x => (decimal?)x.QuantityOnHand).FirstOrDefaultAsync() ?? 0;
                    return LineProblem(i, 409, $"Only {onHand:0} on hand. Lower the quantity or count the stock again.",
                        new() { ["onHand"] = (int)onHand });
                }
            }
            var stamped = false;
            if (sync != null && !stockLines)
            {
                // only service lines (PERF-11): stamped before their insert, in the sale's order (the order they are inserted and
                // numbered in), instead of reading them back and updating them
                for (var i = 0; i < serviceLines.Count; i++)
                {
                    serviceLines[i].ClientRowId = SyncLineId(sync.ClientRowId, i);
                    serviceLines[i].SyncedAt = sync.SyncedAt;
                    serviceLines[i].CreatedAt = sync.CreatedAt;
                }
                stamped = true;
            }
            if (unsaved) await db.SaveChangesAsync();
            if (sync != null && !stamped)   // arrived through sync (Revisions R1): stamp every line inside the same transaction
            {
                var lines = await db.Purchases.Where(p => p.ReceiptNo == receiptNo).OrderBy(p => p.PurchaseId).ToListAsync();
                for (var i = 0; i < lines.Count; i++)
                {
                    lines[i].ClientRowId = SyncLineId(sync.ClientRowId, i);
                    lines[i].SyncedAt = sync.SyncedAt;
                    lines[i].CreatedAt = sync.CreatedAt;   // when it was rung up on the computer, like the contact and the inquiry
                }
                await db.SaveChangesAsync();
            }
            await tx.CommitAsync();
            held?.Dispose();   // the next sale of the batch may go

            if (waitlistClosed > 0)   // the entries the sale closed get their "Sold" step in the history
            {
                var soldIds = await db.Inquiries.AsNoTracking()
                    .Where(q => waitingIds.Contains(q.InquiryId) && q.WaitlistStatus == WaitlistStatus.Sold)
                    .Select(q => q.InquiryId).ToListAsync();
                foreach (var inquiryId in soldIds)
                    InteractionEndpoints.AddChange(db, StatusChangeKinds.Inquiry, inquiryId, null, WaitlistStatus.Sold, $"Sold on {receiptNo}", a);
                if (soldIds.Count > 0) await db.SaveChangesAsync();   // every "Sold" step in one save
            }

            var total = body.Lines.Sum(l => l.Amount);
            return Results.Created($"/tenant/sales/{Uri.EscapeDataString(receiptNo)}",
                new SaleSaved(receiptNo, total, body.Lines.Count, waitlistClosed, $"Sale saved. OR {receiptNo} · ₱{total:N2}"));
        }

        private static async Task<IDisposable?> HoldAsync(SemaphoreSlim? gate)
        {
            if (gate == null) return null;
            await gate.WaitAsync();
            return new Held(gate);
        }

        private sealed class Held(SemaphoreSlim gate) : IDisposable
        {
            private SemaphoreSlim? _gate = gate;
            public void Dispose() => Interlocked.Exchange(ref _gate, null)?.Release();
        }

        /// <summary>
        /// The ClientRowId of line i of a sale saved offline: the first line keeps the sale's own ID, so the upload can be found
        /// again; the others get a stable ID made from it, because ClientRowId is unique per row.
        /// </summary>
        public static Guid SyncLineId(Guid saleId, int line)
        {
            if (line == 0) return saleId;
            using var md5 = System.Security.Cryptography.MD5.Create();
            var hash = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes($"{saleId:N}:{line}"));
            return new Guid(hash);
        }

        /// <summary>An error about one line of the sale, so the form can show it under that line.</summary>
        private static IResult LineProblem(int lineIndex, int status, string message, Dictionary<string, object?>? extra = null, string? field = null)
        {
            var ext = extra ?? new Dictionary<string, object?>();
            ext["line"] = lineIndex;
            if (field != null)
            {
                ext["field"] = field;
                ext["errors"] = new Dictionary<string, string[]> { [field] = new[] { message } };
            }
            return Results.Problem(message, statusCode: status, extensions: ext);
        }
    }
}
