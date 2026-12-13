using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Stock;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;
using static Aperture.Infrastructure.Repositories.SharedQueryHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class StockRepository : IStockRepository
    {
        public const string InStock = "In Stock", LowStock = "Low Stock", OutOfStock = "Out of Stock", Service = "Service";

        private readonly ITenantDbContextFactory _factory;

        public StockRepository(ITenantDbContextFactory factory) => _factory = factory;

        private static string AvailabilityOf(int qty, int lowStockThreshold) =>
            qty <= 0 ? OutOfStock : qty <= lowStockThreshold ? LowStock : InStock;

        public async Task<RepoResult<Paged<AvailabilityView>>> ListAvailabilityAsync(
            int companyId, Actor actor, string? q, string? search, string? availability, int? productId,
            bool? includeServices, int? branchId, int? page, int? size, SortRequest sort, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<Paged<AvailabilityView>>.Fail(scopeErr);
            var low = (await GetSettingsAsync(db)).LowStockThreshold;
            var query = db.Products.AsNoTracking().Where(p => p.IsActive);
            if (productId != null) query = query.Where(p => p.ProductId == productId);
            else if (includeServices != true) query = query.Where(p => p.Category == null || p.Category.Kind != CategoryKinds.Service);
            if ((Clean(q) ?? Clean(search)) is string term)
                query = query.Where(p => p.ProductName.Contains(term) || p.ProductCode.Contains(term)
                                 || (p.Category != null && p.Category.Name.Contains(term)));

            var rows = query.Select(p => new
            {
                p.ProductId, p.ProductCode, p.ProductName, p.CategoryId,
                CategoryName = p.Category != null ? p.Category.Name : null,
                Kind = p.Category != null ? p.Category.Kind : CategoryKinds.Product,
                Qty = db.Inventories.Where(i => i.ProductId == p.ProductId && (scopeBranch == null || i.BranchId == scopeBranch.Value))
                    .Sum(i => (int?)i.QuantityOnHand) ?? 0,
                Waiting = db.Inquiries.Count(x => x.ProductId == p.ProductId && (scopeBranch == null || x.BranchId == scopeBranch.Value)
                    && (x.WaitlistStatus == WaitlistStatus.Waiting || x.WaitlistStatus == WaitlistStatus.Contacted)),
                // the item's price; with none set, the price it last sold for (Amount is the line total)
                UnitPrice = p.UnitPrice > 0 ? p.UnitPrice
                    : db.Purchases.Where(x => x.ProductId == p.ProductId && !x.IsVoided && x.Quantity > 0)
                        .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.PurchaseId).Select(x => x.Amount / x.Quantity).FirstOrDefault(),
                OnOrder = db.RestockRequests.Any(x => x.ProductId == p.ProductId && x.Status == RestockStatus.OnOrder
                    && (scopeBranch == null || x.BranchId == scopeBranch.Value)),
                ExpectedOn = db.RestockRequests.Where(x => x.ProductId == p.ProductId && x.Status == RestockStatus.OnOrder
                    && (scopeBranch == null || x.BranchId == scopeBranch.Value)).Min(x => x.ExpectedOn)
            }).Select(r => new
            {
                r.ProductId, r.ProductCode, r.ProductName, r.CategoryId, r.CategoryName, r.Kind,
                Qty = r.Kind == CategoryKinds.Service ? 0 : r.Qty,
                r.Waiting, r.UnitPrice, r.OnOrder, r.ExpectedOn,
                Availability = r.Kind == CategoryKinds.Service ? Service
                    : r.Qty <= 0 ? OutOfStock : r.Qty <= low ? LowStock : InStock
            });

            if (Clean(availability) is string av) rows = rows.Where(r => r.Availability == av);
            var ordered = sort.Key switch
            {
                "productCode" => sort.Descending ? rows.OrderByDescending(r => r.ProductCode).ThenBy(r => r.ProductId) : rows.OrderBy(r => r.ProductCode).ThenBy(r => r.ProductId),
                "quantityOnHand" => sort.Descending ? rows.OrderByDescending(r => r.Qty).ThenBy(r => r.ProductName) : rows.OrderBy(r => r.Qty).ThenBy(r => r.ProductName),
                "availability" => sort.Descending ? rows.OrderByDescending(r => r.Availability).ThenBy(r => r.ProductName) : rows.OrderBy(r => r.Availability).ThenBy(r => r.ProductName),
                "unitPrice" => sort.Descending ? rows.OrderByDescending(r => r.UnitPrice).ThenBy(r => r.ProductName) : rows.OrderBy(r => r.UnitPrice).ThenBy(r => r.ProductName),
                "waitingCustomers" => sort.Descending ? rows.OrderByDescending(r => r.Waiting).ThenBy(r => r.ProductName) : rows.OrderBy(r => r.Waiting).ThenBy(r => r.ProductName),
                "productName" => sort.Descending ? rows.OrderByDescending(r => r.ProductName) : rows.OrderBy(r => r.ProductName),
                _ => sort.Descending ? rows.OrderByDescending(r => r.ProductName) : rows.OrderBy(r => r.ProductName)
            };
            return RepoResult<Paged<AvailabilityView>>.Ok(await ordered
                .Select(r => new AvailabilityView(r.ProductId, r.ProductCode, r.ProductName, r.CategoryId, r.CategoryName,
                    r.Kind, r.Qty, r.Availability, r.Waiting, r.UnitPrice, r.OnOrder ? RestockStatus.OnOrder : null, r.ExpectedOn))
                .ToPagedAsync(page, size, ct));
        }

        public async Task<RepoResult<Paged<WaitingCustomer>>> ListWaitlistAsync(
            int companyId, Actor actor, int productId, string? q, string? status, int? branchId, int? page, int? size, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<Paged<WaitingCustomer>>.Fail(scopeErr);
            var query = WaitlistQuery(db, productId, scopeBranch, Clean(status) == "All");
            if (Clean(q) is string term)
            {
                var phoneDigits = MobileNumber.SearchDigits(term);
                query = query.Where(x => x.Customer!.CustomerName.Contains(term)
                    || (x.Customer.ContactNumber != null && (x.Customer.ContactNumber.Contains(term)
                        || (phoneDigits != null && x.Customer.ContactNumber.Replace(" ", "").Replace("-", "").Replace("(", "")
                            .Replace(")", "").Replace("+", "").Replace(".", "").Contains(phoneDigits)))));
            }
            return RepoResult<Paged<WaitingCustomer>>.Ok(await query.OrderBy(x => x.CreatedAt).Select(x => new WaitingCustomer(x.InquiryId, x.CustomerId,
                x.Customer!.CustomerName, x.Customer.ContactNumber, x.Customer.EmailAddress, x.Subject, x.CreatedAt, x.WaitlistStatus))
                .ToPagedAsync(page, size, ct));
        }

        public async Task<RepoResult<WaitlistUpdatedResponse>> UpdateWaitlistStatusAsync(int companyId, Actor actor, int inquiryId, string newStatus)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.Inquiries.FirstOrDefaultAsync(x => x.InquiryId == inquiryId && x.WaitlistStatus != null);
            if (row == null) return RepoResult<WaitlistUpdatedResponse>.Fail(RepoErrors.NotFound("The waitlist entry"));
            if (row.WaitlistStatus is WaitlistStatus.Sold or WaitlistStatus.NotInterested)
                return RepoResult<WaitlistUpdatedResponse>.Fail(RepoErrors.Conflict($"This entry is already {row.WaitlistStatus}."));
            var from = row.WaitlistStatus;
            row.WaitlistStatus = newStatus;
            row.WaitlistUpdatedAt = StoreClock.Now;
            row.Status = newStatus == WaitlistStatus.NotInterested ? InquiryStatus.Closed : InquiryStatus.WaitingForStock;
            await db.SaveChangesAsync();
            await RecordStatusChangeAsync(db, StatusChangeKinds.Inquiry, row.InquiryId, from, newStatus, null, actor);
            return RepoResult<WaitlistUpdatedResponse>.Ok(new WaitlistUpdatedResponse(row.InquiryId, row.WaitlistStatus, row.WaitlistUpdatedAt, row.Status));
        }

        public async Task<RepoResult<StockCountResponse>> RecordStockCountAsync(int companyId, Actor actor, StockCount body)
        {
            await using var db = await _factory.CreateAsync(companyId);
            if (!await db.Products.AsNoTracking().AnyAsync(p => p.ProductId == body.ProductId && p.IsActive))
                return RepoResult<StockCountResponse>.Fail(RepoErrors.NotFound("The product"));
            if (await StockProcedures.IsServiceAsync(db, body.ProductId))
                return RepoResult<StockCountResponse>.Fail(RepoErrors.BadRequest("A service has no stock to count."));
            var branch = actor.BranchId;
            var previous = await OnHandAsync(db, body.ProductId, branch);

            List<StockProcedures.WaitlistRow> waiting;
            try { waiting = await StockProcedures.SetStockCountAsync(db, body.ProductId, branch, body.QuantityOnHand); }
            catch (Exception ex) when (StockProcedures.ProcedureError(ex) == StockProcedures.NegativeCount)
            {
                return RepoResult<StockCountResponse>.Fail(RepoErrors.BadRequest("A stock count cannot be negative."));
            }
            await LogCountAsync(db, body.ProductId, body.QuantityOnHand, previous, false, actor);
            if (body.QuantityOnHand > previous)   // the order arrived: the open request is Received
                await db.RestockRequests.Where(x => x.ProductId == body.ProductId && x.BranchId == branch && x.Status == RestockStatus.OnOrder)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, RestockStatus.Received).SetProperty(x => x.ClosedAt, StoreClock.Now));
            if (previous == 0 && body.QuantityOnHand > 0 && waiting.Count > 0)
                await MessagingRepository.NotifyBackInStockAsync(db, body.ProductId, branch, waiting.Count);
            var low = (await GetSettingsAsync(db)).LowStockThreshold;
            return RepoResult<StockCountResponse>.Ok(new StockCountResponse(
                body.ProductId,
                body.QuantityOnHand,
                AvailabilityOf(body.QuantityOnHand, low),
                waiting.Select(w => new WaitingCustomer(w.InquiryId, w.CustomerId, w.CustomerName,
                    w.ContactNumber, w.EmailAddress, w.Subject, w.CreatedAt, w.WaitlistStatus)).ToList()));
        }

        // ---------------- Request stock, Notify waiting ----------------
        public async Task<RepoResult<RestockView>> RequestRestockAsync(int companyId, Actor actor, int productId, RestockRequestBody body)
        {
            await using var db = await _factory.CreateAsync(companyId);
            if (!await db.Products.AsNoTracking().AnyAsync(p => p.ProductId == productId && p.IsActive))
                return RepoResult<RestockView>.Fail(RepoErrors.NotFound("The item"));
            if (await StockProcedures.IsServiceAsync(db, productId))
                return RepoResult<RestockView>.Fail(RepoErrors.BadRequest("A service has no stock to order."));
            var row = await db.RestockRequests.FirstOrDefaultAsync(x => x.ProductId == productId && x.BranchId == actor.BranchId && x.Status == RestockStatus.OnOrder);
            if (row == null)
            {
                row = new RestockRequest { ProductId = productId, BranchId = actor.BranchId, RequestedBy = actor.UserId, RequestedAt = StoreClock.Now };
                db.RestockRequests.Add(row);
            }
            row.Quantity = body.Quantity;   // asking again updates the open request (new quantity or date)
            row.ExpectedOn = body.ExpectedOn?.Date;
            await db.SaveChangesAsync();
            return RepoResult<RestockView>.Ok(new RestockView(row.ProductId, row.Status, row.Quantity, row.ExpectedOn, row.RequestedAt, actor.Name));
        }

        public async Task<RepoResult<RestockView>> CancelRestockAsync(int companyId, Actor actor, int productId)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.RestockRequests.FirstOrDefaultAsync(x => x.ProductId == productId && x.BranchId == actor.BranchId && x.Status == RestockStatus.OnOrder);
            if (row == null) return RepoResult<RestockView>.Fail(RepoErrors.NotFound("The open stock request"));
            row.Status = RestockStatus.Cancelled;
            row.ClosedAt = StoreClock.Now;
            await db.SaveChangesAsync();
            return RepoResult<RestockView>.Ok(new RestockView(row.ProductId, row.Status, row.Quantity, row.ExpectedOn, row.RequestedAt, null));
        }

        /// <summary>Marks every Waiting entry for the item at the actor's branch as Contacted (the staff member told them).</summary>
        public async Task<RepoResult<NotifyWaitingResponse>> NotifyWaitingAsync(int companyId, Actor actor, int productId)
        {
            await using var db = await _factory.CreateAsync(companyId);
            if (!await db.Products.AsNoTracking().AnyAsync(p => p.ProductId == productId))
                return RepoResult<NotifyWaitingResponse>.Fail(RepoErrors.NotFound("The item"));
            var rows = await db.Inquiries.Where(x => x.ProductId == productId && x.BranchId == actor.BranchId
                && x.WaitlistStatus == WaitlistStatus.Waiting).ToListAsync();
            var now = StoreClock.Now;
            foreach (var row in rows)
            {
                row.WaitlistStatus = WaitlistStatus.Contacted;
                row.WaitlistUpdatedAt = now;
                row.Status = InquiryStatus.WaitingForStock;
            }
            await db.SaveChangesAsync();
            foreach (var row in rows)
                await RecordStatusChangeAsync(db, StatusChangeKinds.Inquiry, row.InquiryId, WaitlistStatus.Waiting, WaitlistStatus.Contacted, null, actor);
            return RepoResult<NotifyWaitingResponse>.Ok(new NotifyWaitingResponse(productId, rows.Count));
        }

        public async Task<ItemDetail?> GetItemAsync(int companyId, Actor actor, int id, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var branch = actor.BranchId;
            var low = (await GetSettingsAsync(db)).LowStockThreshold;
            var row = await db.Products.AsNoTracking().Where(x => x.ProductId == id && x.IsActive)
                .Select(p => new
                {
                    p.ProductId, p.ProductCode, p.ProductName, p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : null,
                    Kind = p.Category != null ? p.Category.Kind : CategoryKinds.Product,
                    Qty = db.Inventories.Where(i => i.ProductId == id && i.BranchId == branch)
                        .Select(i => (int?)i.QuantityOnHand).FirstOrDefault() ?? 0,
                    Waiting = db.Inquiries.Count(x => x.ProductId == id && x.BranchId == branch
                        && (x.WaitlistStatus == WaitlistStatus.Waiting || x.WaitlistStatus == WaitlistStatus.Contacted)),
                    Last = db.StockCountLogs.Where(c => c.ProductId == id && c.BranchId == branch)
                        .OrderByDescending(c => c.CountedAt).ThenByDescending(c => c.StockCountLogId)
                        .Select(c => new LastCount(c.CountedAt, c.CountedByUser != null ? c.CountedByUser.FullName : "", c.CountedQty)).FirstOrDefault(),
                    UnitPrice = p.UnitPrice > 0 ? p.UnitPrice
                    : db.Purchases.Where(x => x.ProductId == p.ProductId && !x.IsVoided && x.Quantity > 0)
                        .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.PurchaseId).Select(x => x.Amount / x.Quantity).FirstOrDefault(),
                    Restock = db.RestockRequests.Where(x => x.ProductId == id && x.BranchId == branch && x.Status == RestockStatus.OnOrder)
                        .Select(x => new RestockView(x.ProductId, x.Status, x.Quantity, x.ExpectedOn, x.RequestedAt,
                            x.RequestedByUser != null ? x.RequestedByUser.FullName : null)).FirstOrDefault()
                })
                .FirstOrDefaultAsync(ct);
            if (row == null) return null;
            var qty = row.Kind == CategoryKinds.Service ? 0 : row.Qty;
            return new ItemDetail(row.ProductId, row.ProductCode, row.ProductName, row.CategoryId, row.CategoryName, row.Kind, qty,
                row.Kind == CategoryKinds.Service ? Service : AvailabilityOf(qty, low), row.Waiting, row.Last, row.UnitPrice, row.Restock);
        }

        public async Task<RepoResult<Paged<StockMove>>> GetItemHistoryAsync(int companyId, Actor actor, int id, int? page, int? size, CancellationToken ct = default)
        {
            var branch = actor.BranchId;
            await using var db1 = await _factory.CreateAsync(companyId);
            await using var db2 = await _factory.CreateAsync(companyId);
            var existsAndCounts = Task.Run(async () =>
            {
                var exists = await db1.Products.AsNoTracking().AnyAsync(p => p.ProductId == id, ct);
                var counts = exists
                    ? await db1.StockCountLogs.AsNoTracking().Where(c => c.ProductId == id && c.BranchId == branch)
                        .OrderByDescending(c => c.CountedAt).Take(500)
                        .Select(c => new StockMove(c.CountedAt, c.IsStartingCount ? "Start" : "Count", c.CountedQty, c.PreviousQty, null, null,
                            c.CountedByUser != null ? c.CountedByUser.FullName : ""))
                        .ToListAsync(ct)
                    : new List<StockMove>();
                return (exists, counts);
            }, ct);
            var linesTask = db2.Purchases.AsNoTracking().Where(x => x.ProductId == id && x.Receipt!.BranchId == branch)
                .OrderByDescending(x => x.CreatedAt).Take(500)
                .Select(x => new
                {
                    x.CreatedAt, x.Quantity, x.Receipt!.ReceiptNo, x.Receipt.Customer!.CustomerName,
                    CreatedByName = x.Receipt.CreatedByUser != null ? x.Receipt.CreatedByUser.FullName : "",
                    x.IsVoided, x.VoidedAt
                })
                .ToListAsync(ct);
            await Task.WhenAll(existsAndCounts, linesTask);
            var (exists, counts) = await existsAndCounts;
            if (!exists) return RepoResult<Paged<StockMove>>.Fail(RepoErrors.NotFound("The item"));
            var lines = await linesTask;
            var moves = counts
                .Concat(lines.Select(x => new StockMove(x.CreatedAt, "Sale", x.Quantity, null, x.ReceiptNo, x.CustomerName, x.CreatedByName)))
                .Concat(lines.Where(x => x.IsVoided && x.VoidedAt != null)
                    .Select(x => new StockMove(x.VoidedAt!.Value, "Void", x.Quantity, null, x.ReceiptNo, x.CustomerName, null)))
                .OrderByDescending(m => m.At).ToList();
            return RepoResult<Paged<StockMove>>.Ok(moves.ToPaged(page, size));
        }

        public async Task<RepoResult<ItemCreatedResponse>> CreateItemAsync(int companyId, Actor actor, string name, int categoryId, int? startingCount)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var category = await db.ProductCategories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryId == categoryId && c.IsActive);
            if (category == null) return RepoResult<ItemCreatedResponse>.Fail(RepoErrors.Field("categoryId", "Pick a category from the list."));
            if (await db.Products.AsNoTracking().AnyAsync(p => p.IsActive && p.ProductName == name))
                return RepoResult<ItemCreatedResponse>.Fail(RepoErrors.Field("name", $"There is already an item named {name}.", 409));

            var product = new Product { ProductName = name, CategoryId = category.CategoryId, ProductCode = "ITM-" + StoreClock.Now.ToString("yyMMddHHmmssfff"), CreatedAt = StoreClock.Now };
            db.Products.Add(product);
            await db.SaveChangesAsync();
            if (category.Kind != CategoryKinds.Service)
            {
                var start = startingCount ?? 0;
                await StockProcedures.SetStockCountAsync(db, product.ProductId, actor.BranchId, start);
                await LogCountAsync(db, product.ProductId, start, 0, true, actor);
            }
            return RepoResult<ItemCreatedResponse>.Ok(new ItemCreatedResponse(product.ProductId, product.ProductCode, product.ProductName, category.Kind));
        }

        private static async Task<int> OnHandAsync(TenantCrmDbContext db, int productId, int branch) =>
            await db.Inventories.AsNoTracking().Where(i => i.ProductId == productId && i.BranchId == branch)
                .Select(i => (int?)i.QuantityOnHand).FirstOrDefaultAsync() ?? 0;

        private static async Task LogCountAsync(TenantCrmDbContext db, int productId, int counted, int previous, bool starting, Actor actor)
        {
            db.StockCountLogs.Add(new StockCountLog
            {
                ProductId = productId, BranchId = actor.BranchId, CountedQty = counted, PreviousQty = previous,
                IsStartingCount = starting, CountedAt = StoreClock.Now, CountedBy = actor.UserId
            });
            await db.SaveChangesAsync();
        }

        private static IQueryable<Inquiry> WaitlistQuery(TenantCrmDbContext db, int productId, int? branch, bool all) =>
            db.Inquiries.AsNoTracking().Where(q => q.ProductId == productId && (branch == null || q.BranchId == branch.Value) && q.WaitlistStatus != null
                && (all || q.WaitlistStatus == WaitlistStatus.Waiting || q.WaitlistStatus == WaitlistStatus.Contacted));
    }
}
