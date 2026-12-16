using System.Data;
using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Sales;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;
using static Aperture.Infrastructure.Repositories.SharedQueryHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class SalesRepository : ISalesRepository
    {
        public const int MaxLines = 50;

        private readonly ITenantDbContextFactory _factory;

        public SalesRepository(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<RepoResult<SalesListResponse>> ListAsync(
            int companyId, Actor actor, string? q, int? customerId, DateTime? from, DateTime? to,
            string? payment, string? status, int? branchId, int? page, int? size, SortRequest sort, CancellationToken ct = default)
        {
            await using var db1 = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db1, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<SalesListResponse>.Fail(scopeErr);
            await using var db2 = await _factory.CreateAsync(companyId);
            var totalsTask = SaleTotalsAsync(SaleRows(db1, from, to, customerId, payment, q, status, scopeBranch), ct);
            var itemsTask = SalePageAsync(SaleRows(db2, from, to, customerId, payment, q, status, scopeBranch), page, size, sort, ct);
            await Task.WhenAll(totalsTask, itemsTask);
            var totals = await totalsTask;
            return RepoResult<SalesListResponse>.Ok(new SalesListResponse(await itemsTask, totals.Count, totals.Amount));
        }

        public async Task<NextReceiptResponse> GetNextReceiptAsync(int companyId, int year)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return new NextReceiptResponse(await NextReceiptNoAsync(db, year));
        }

        public async Task<SaleDetail?> GetDetailAsync(int companyId, string receiptNo)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await DetailAsync(db, receiptNo);
        }

        public async Task<RepoResult<SaleDetail>> VoidAsync(int companyId, Actor a, string receiptNo, string reason, string? voidNote)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var lines = await db.Purchases.AsNoTracking().Where(p => p.Receipt!.ReceiptNo == receiptNo)
                .Select(p => new { p.PurchaseId, p.ProductId, p.IsVoided, Kind = p.Category!.Kind }).ToListAsync();
            if (lines.Count == 0) return RepoResult<SaleDetail>.Fail(RepoErrors.NotFound($"OR {receiptNo}"));
            if (lines.All(l => l.IsVoided)) return RepoResult<SaleDetail>.Fail(RepoErrors.Conflict($"OR {receiptNo} is already voided."));

            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
            try
            {
                foreach (var line in lines.Where(l => !l.IsVoided))
                {
                    if (line.ProductId != null && line.Kind != CategoryKinds.Service)
                        await StockProcedures.VoidPurchaseAsync(db, line.PurchaseId, reason, a.UserId);
                    else
                        await db.Purchases.Where(p => p.PurchaseId == line.PurchaseId && !p.IsVoided)
                            .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsVoided, true).SetProperty(p => p.VoidReason, reason)
                                .SetProperty(p => p.VoidedAt, StoreClock.Now).SetProperty(p => p.VoidedBy, a.UserId));
                }
                if (voidNote != null)
                    await db.Purchases.Where(p => p.Receipt!.ReceiptNo == receiptNo && p.IsVoided)
                        .ExecuteUpdateAsync(s => s.SetProperty(p => p.VoidNote, voidNote));
                await tx.CommitAsync();
            }
            catch (Exception ex) when (StockProcedures.ProcedureError(ex) == StockProcedures.AlreadyVoided)
            {
                await StockProcedures.EndQuietlyAsync(tx);
                return RepoResult<SaleDetail>.Fail(RepoErrors.Conflict($"OR {receiptNo} was voided by someone else just now."));
            }
            return RepoResult<SaleDetail>.Ok((await DetailAsync(db, receiptNo))!);
        }

        public async Task<RepoResult<SaleSaved>> RecordSaleAsync(int companyId, Actor actor, SaleSave body, SyncStamp? sync = null)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await SaveSaleCoreAsync(body, db, actor, sync);
        }

        public static async Task<string> NextReceiptNoAsync(TenantCrmDbContext db, int year)
        {
            var prefix = $"S-{year}-";
            var pattern = prefix + "%";
            var last = await db.Database.SqlQuery<int>($@"
                SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(ReceiptNo, {prefix.Length + 1}, 10) AS int)), 0) AS [Value]
                FROM dbo.Receipts WITH (UPDLOCK, HOLDLOCK) WHERE ReceiptNo LIKE {pattern}").SingleAsync();
            return $"{prefix}{last + 1:0000}";
        }

        public static async Task<SaleDetail?> DetailAsync(TenantCrmDbContext db, string receiptNo)
        {
            var lines = await db.Purchases.AsNoTracking().Where(p => p.Receipt!.ReceiptNo == receiptNo).OrderBy(p => p.PurchaseId)
                .Select(p => new
                {
                    p.PurchaseId, p.ProductId, p.ItemName, CategoryName = p.Category!.Name, p.Category.Kind, p.Quantity, p.Amount,
                    p.IsVoided, p.VoidReason, p.VoidNote, p.VoidedAt, p.SerialNo,
                    p.Receipt!.PurchaseDate, p.Receipt.CustomerId, p.Receipt.Customer!.CustomerName,
                    p.Receipt.Customer.ContactNumber, p.Receipt.PaymentMethod,
                    CreatedByName = p.Receipt.CreatedByUser != null ? p.Receipt.CreatedByUser.FullName : "",
                    p.CreatedAt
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

        public static async Task<RepoResult<SaleSaved>> SaveSaleCoreAsync(
            SaleSave body, TenantCrmDbContext db, Actor a, SyncStamp? sync, SemaphoreSlim? gate = null)
        {
            var date = (body.SaleDate ?? StoreClock.Today).Date;
            if (date > StoreClock.Today) return RepoResult<SaleSaved>.Fail(RepoErrors.Field("saleDate", "The date cannot be in the future."));
            if (date < StoreClock.Today.AddYears(-1)) return RepoResult<SaleSaved>.Fail(RepoErrors.Field("saleDate", "The date cannot be more than one year ago."));
            if (!PaymentMethods.All.Contains(body.PaymentMethod)) return RepoResult<SaleSaved>.Fail(RepoErrors.Field("paymentMethod", "Choose how the customer paid."));
            if (body.Lines == null || body.Lines.Count == 0) return RepoResult<SaleSaved>.Fail(RepoErrors.Field("lines", "Add at least one item."));
            if (body.Lines.Count > MaxLines) return RepoResult<SaleSaved>.Fail(RepoErrors.Field("lines", $"A sale can have up to {MaxLines} items."));
            for (var i = 0; i < body.Lines.Count; i++)
            {
                if (body.Lines[i].Quantity < 1 || body.Lines[i].Quantity > 999)
                    return RepoResult<SaleSaved>.Fail(LineError(i, 400, "Quantity must be between 1 and 999.", field: "qty"));
                if (body.Lines[i].Amount <= 0)
                    return RepoResult<SaleSaved>.Fail(LineError(i, 400, "Enter the amount for this item.", field: "amount"));
                if (body.Lines[i].Amount > 1_000_000m)
                    return RepoResult<SaleSaved>.Fail(LineError(i, 400, "Amount cannot exceed ₱1,000,000 per line.", field: "amount"));
                if (Clean(body.Lines[i].SerialNo) is { Length: > 40 })
                    return RepoResult<SaleSaved>.Fail(LineError(i, 400, "Serial number: 40 characters or fewer.", field: "serialNo"));
            }
            var wanted = Clean(body.ReceiptNo);
            if (wanted is { Length: > 30 }) return RepoResult<SaleSaved>.Fail(RepoErrors.Field("receiptNo", "Receipt number: 30 characters or fewer."));

            var ids = body.Lines.Select(l => l.ProductId).Distinct().ToList();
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
            if (head == null) return RepoResult<SaleSaved>.Fail(RepoErrors.NotFound("The customer"));
            var items = head.Items.ToDictionary(p => p.ProductId);
            for (var i = 0; i < body.Lines.Count; i++)
            {
                if (!items.TryGetValue(body.Lines[i].ProductId, out var item))
                    return RepoResult<SaleSaved>.Fail(LineError(i, 404, "That item is not in use."));
                if (item.CategoryId == null)
                    return RepoResult<SaleSaved>.Fail(LineError(i, 400, $"{item.ProductName} has no category. Set one in Stock first."));
            }

            var waitingIds = head.Waiting.Distinct().ToList();
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            using var held = await HoldAsync(gate);
            string receiptNo;
            if (wanted != null)
            {
                if (await db.Receipts.AnyAsync(r => r.ReceiptNo == wanted))
                {
                    await tx.RollbackAsync();
                    return RepoResult<SaleSaved>.Fail(RepoErrors.Field("receiptNo", $"Receipt {wanted} is already used by another sale. Check the number on the receipt.", 409));
                }
                receiptNo = wanted;
            }
            else receiptNo = await NextReceiptNoAsync(db, date.Year);

            var createdAt = sync?.CreatedAt ?? StoreClock.Now;
            var waitlistClosed = 0;
            var unsaved = false;
            var serviceLines = new List<Purchase>();
            var stockLines = false;
            Receipt? receiptEntity = null;
            int? receiptId = null;

            for (var i = 0; i < body.Lines.Count; i++)
            {
                var line = body.Lines[i];
                var item = items[line.ProductId];
                if (item.Kind == CategoryKinds.Service)
                {
                    if (receiptEntity == null && receiptId == null)
                    {
                        receiptEntity = new Receipt
                        {
                            BranchId = a.BranchId, CustomerId = body.CustomerId, ReceiptNo = receiptNo,
                            PurchaseDate = date, PaymentMethod = body.PaymentMethod, CreatedAt = createdAt,
                            CreatedBy = a.UserId, ClientRowId = sync?.ClientRowId, SyncedAt = sync?.SyncedAt
                        };
                        db.Receipts.Add(receiptEntity);
                    }
                    var row = new Purchase
                    {
                        Receipt = receiptEntity, ReceiptId = receiptId ?? 0,
                        ProductId = line.ProductId,
                        ItemName = item.ProductName.Length > 200 ? item.ProductName[..200] : item.ProductName,
                        CategoryId = item.CategoryId!.Value, Quantity = line.Quantity, Amount = line.Amount,
                        CreatedAt = createdAt
                    };
                    db.Purchases.Add(row);
                    serviceLines.Add(row);
                    unsaved = true;
                    continue;
                }
                if (unsaved)
                {
                    await db.SaveChangesAsync();
                    receiptId = receiptEntity?.ReceiptId;
                    unsaved = false;
                }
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
                    await StockProcedures.EndQuietlyAsync(tx);
                    var onHand = await db.Inventories.AsNoTracking()
                        .Where(x => x.ProductId == line.ProductId && x.BranchId == a.BranchId)
                        .Select(x => (int?)x.QuantityOnHand).FirstOrDefaultAsync() ?? 0;
                    return RepoResult<SaleSaved>.Fail(LineError(i, 409, $"Only {onHand:0} on hand. Lower the quantity or count the stock again.",
                        new Dictionary<string, object?> { ["onHand"] = onHand }));
                }
                if (receiptId == null && receiptEntity == null && i + 1 < body.Lines.Count)
                {
                    receiptId = await db.Receipts.AsNoTracking().Where(x => x.ReceiptNo == receiptNo).Select(x => (int?)x.ReceiptId).FirstOrDefaultAsync();
                }
            }
            var stamped = false;
            if (sync != null && !stockLines)
            {
                for (var i = 0; i < serviceLines.Count; i++)
                {
                    serviceLines[i].ClientRowId = SyncLineId(sync.ClientRowId, i);
                    serviceLines[i].SyncedAt = sync.SyncedAt;
                    serviceLines[i].CreatedAt = sync.CreatedAt;
                }
                stamped = true;
            }
            if (unsaved) await db.SaveChangesAsync();
            if (sync != null && !stamped)
            {
                var header = await db.Receipts.FirstOrDefaultAsync(r => r.ReceiptNo == receiptNo);
                if (header != null)
                {
                    header.ClientRowId = sync.ClientRowId;
                    header.SyncedAt = sync.SyncedAt;
                    header.CreatedAt = sync.CreatedAt;
                }
                var lines = await db.Purchases.Where(p => p.Receipt!.ReceiptNo == receiptNo).OrderBy(p => p.PurchaseId).ToListAsync();
                for (var i = 0; i < lines.Count; i++)
                {
                    lines[i].ClientRowId = SyncLineId(sync.ClientRowId, i);
                    lines[i].SyncedAt = sync.SyncedAt;
                    lines[i].CreatedAt = sync.CreatedAt;
                }
                await db.SaveChangesAsync();
            }
            await tx.CommitAsync();
            held?.Dispose();
            // final round P7: a purchase inside the window after a promotional email marks that email converted (last touch)
            try { await PromotionEvidence.StampConversionAsync(db, body.CustomerId, receiptNo, date); }
            catch (Exception ex) when (ex is not OperationCanceledException) { /* the sale is already saved; a missed stamp only leaves that email unconverted */ }

            if (waitlistClosed > 0)
            {
                var soldIds = await db.Inquiries.AsNoTracking()
                    .Where(q => waitingIds.Contains(q.InquiryId) && q.WaitlistStatus == WaitlistStatus.Sold)
                    .Select(q => q.InquiryId).ToListAsync();
                foreach (var inquiryId in soldIds)
                    AddStatusChange(db, StatusChangeKinds.Inquiry, inquiryId, null, WaitlistStatus.Sold, $"Sold on {receiptNo}", a);
                if (soldIds.Count > 0) await db.SaveChangesAsync();
            }

            var total = body.Lines.Sum(l => l.Amount);
            return RepoResult<SaleSaved>.Ok(new SaleSaved(receiptNo, total, body.Lines.Count, waitlistClosed, $"Sale saved. OR {receiptNo} · ₱{total:N2}"));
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

        public static Guid SyncLineId(Guid saleId, int line)
        {
            if (line == 0) return saleId;
            using var md5 = System.Security.Cryptography.MD5.Create();
            var hash = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes($"{saleId:N}:{line}"));
            return new Guid(hash);
        }

        private static RepoError LineError(int lineIndex, int status, string message, Dictionary<string, object?>? extra = null, string? field = null)
        {
            var ext = extra ?? new Dictionary<string, object?>();
            ext["line"] = lineIndex;
            return field != null
                ? RepoErrors.Field(field, message, status, ext)
                : RepoErrors.Problem(status, message, ext);
        }
    }
}
