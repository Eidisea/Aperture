using Aperture.infrastructure.identity;
using Aperture.api.Auth;
using Aperture.api.Services;
using System.Security.Claims;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    public sealed record StockCount(int ProductId, int QuantityOnHand);

    public sealed record AvailabilityView(int ProductId, string ProductCode, string ProductName, int? CategoryId,
        string? CategoryName, string Kind, int QuantityOnHand, string Availability, int WaitingCustomers);

    public sealed record WaitingCustomer(int InquiryId, int CustomerId, string CustomerName, string? ContactNumber,
        string? EmailAddress, string Subject, DateTime CreatedAt, string? WaitlistStatus);

    public sealed record WaitlistChange(string Status);

    /// <summary>Add item (Manager): name, category and, for a product, the starting count. No price, no reorder level.</summary>
    public sealed record ItemSave(string? Name, int? CategoryId, int? StartingCount);

    public sealed record LastCount(DateTime CountedAt, string CountedByName, int CountedQty);

    public sealed record ItemDetail(int ProductId, string ProductCode, string ProductName, int? CategoryId, string? CategoryName,
        string Kind, int QuantityOnHand, string Availability, int WaitingCustomers, LastCount? LastCount);

    /// <summary>One line of an item's stock history: Count (or Start), Sale, or Void (stock put back).</summary>
    public sealed record StockMove(DateTime At, string Kind, int Quantity, int? PreviousQty, string? ReceiptNo, string? CustomerName, string? ByName);

    /// <summary>
    /// UC-12 customer-facing availability: is it in stock, and who is waiting for it.
    /// No prices, suppliers or reorder planning (those are ERP). Quantities change only through
    /// the stock procedures; services (category Kind = Service) never have stock.
    /// </summary>
    public static class StockEndpoints
    {
        public const string InStock = "In Stock", LowStock = "Low Stock", OutOfStock = "Out of Stock", Service = "Service";
        private static readonly string[] AvailabilitySortKeys = { "productName", "productCode", "quantityOnHand", "availability", "waitingCustomers" };

        public static string AvailabilityOf(int qty, int lowStockThreshold) =>
            qty <= 0 ? OutOfStock : qty <= lowStockThreshold ? LowStock : InStock;

        public static void MapStockEndpoints(this RouteGroupBuilder tenant)
        {
            MapItemEndpoints(tenant);

            // q: item name, code or category. availability: In Stock, Low Stock or Out of Stock.
            // Services have no stock, so they are left out unless includeServices=true (then shown as "Service").
            tenant.MapGet("/availability", async (string? q, string? search, string? availability, int? productId, bool? includeServices,
                int? branchId, int? page, int? size, string? sortBy, string? sortDir, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                if (!TryParseSort(sortBy, sortDir, AvailabilitySortKeys, false, out var sort, out var sortErr)) return sortErr!;
                await using var db = await f.OpenAsync(u);
                var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
                if (scopeErr != null) return scopeErr;
                var low = (await SettingsEndpoints.GetAsync(db)).LowStockThreshold;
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
                    Qty = (int)(db.Inventories.Where(i => i.ProductId == p.ProductId && (scopeBranch == null || i.BranchId == scopeBranch.Value))
                        .Sum(i => (decimal?)i.QuantityOnHand) ?? 0),
                    Waiting = db.Inquiries.Count(x => x.ProductId == p.ProductId && (scopeBranch == null || x.BranchId == scopeBranch.Value)
                        && (x.WaitlistStatus == WaitlistStatus.Waiting || x.WaitlistStatus == WaitlistStatus.Contacted))
                }).Select(r => new
                {
                    r.ProductId, r.ProductCode, r.ProductName, r.CategoryId, r.CategoryName, r.Kind,
                    Qty = r.Kind == CategoryKinds.Service ? 0 : r.Qty,
                    r.Waiting,
                    Availability = r.Kind == CategoryKinds.Service ? Service
                        : r.Qty <= 0 ? OutOfStock : r.Qty <= low ? LowStock : InStock
                });

                if (Clean(availability) is string av) rows = rows.Where(r => r.Availability == av);
                var ordered = sort.Key switch
                {
                    "productCode" => sort.Descending ? rows.OrderByDescending(r => r.ProductCode).ThenBy(r => r.ProductId) : rows.OrderBy(r => r.ProductCode).ThenBy(r => r.ProductId),
                    "quantityOnHand" => sort.Descending ? rows.OrderByDescending(r => r.Qty).ThenBy(r => r.ProductName) : rows.OrderBy(r => r.Qty).ThenBy(r => r.ProductName),
                    "availability" => sort.Descending ? rows.OrderByDescending(r => r.Availability).ThenBy(r => r.ProductName) : rows.OrderBy(r => r.Availability).ThenBy(r => r.ProductName),
                    "waitingCustomers" => sort.Descending ? rows.OrderByDescending(r => r.Waiting).ThenBy(r => r.ProductName) : rows.OrderBy(r => r.Waiting).ThenBy(r => r.ProductName),
                    "productName" => sort.Descending ? rows.OrderByDescending(r => r.ProductName) : rows.OrderBy(r => r.ProductName),
                    _ => sort.Descending ? rows.OrderByDescending(r => r.ProductName) : rows.OrderBy(r => r.ProductName)
                };
                return Results.Ok(await ordered
                    .Select(r => new AvailabilityView(r.ProductId, r.ProductCode, r.ProductName, r.CategoryId, r.CategoryName,
                        r.Kind, r.Qty, r.Availability, r.Waiting))
                    .ToPagedAsync(page, size));
            });

            // Who is waiting for an item (Waiting or Contacted), oldest first. status=All also lists Sold and Not interested.
            Delegate waitlist = async (int id, string? q, string? status, int? branchId, int? page, int? size, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                await using var db = await f.OpenAsync(u);
                var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
                if (scopeErr != null) return scopeErr;
                var query = WaitlistQuery(db, id, scopeBranch, Clean(status) == "All");
                if (Clean(q) is string term)
                {
                    var phoneDigits = MobileNumber.SearchDigits(term);
                    query = query.Where(x => x.Customer!.CustomerName.Contains(term)
                        || (x.Customer.ContactNumber != null && (x.Customer.ContactNumber.Contains(term)
                            || (phoneDigits != null && x.Customer.ContactNumber.Replace(" ", "").Replace("-", "").Replace("(", "")
                                .Replace(")", "").Replace("+", "").Replace(".", "").Contains(phoneDigits)))));
                }
                return Results.Ok(await query.OrderBy(x => x.CreatedAt).Select(x => new WaitingCustomer(x.InquiryId, x.CustomerId,
                    x.Customer!.CustomerName, x.Customer.ContactNumber, x.Customer.EmailAddress, x.Subject, x.CreatedAt, x.WaitlistStatus))
                    .ToPagedAsync(page, size, ct));
            };
            tenant.MapGet("/items/{id:int}/waitlist", waitlist);

            // Move a waitlist entry: Waiting -> Contacted, Waiting/Contacted -> Not interested, Contacted -> Waiting.
            // Sold is set only by recording a sale of that item to that customer (usp_RecordPurchase).
            tenant.MapPost("/waitlist/{inquiryId:int}/status", async (int inquiryId, WaitlistChange body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                var to = Clean(body.Status);
                if (to == WaitlistStatus.Sold) return BadRequest("An entry becomes Sold when the sale is recorded.");
                if (to is not (WaitlistStatus.Waiting or WaitlistStatus.Contacted or WaitlistStatus.NotInterested))
                    return BadRequest("Status must be Waiting, Contacted or Not interested.");
                await using var db = await f.OpenAsync(u);
                var row = await db.Inquiries.FirstOrDefaultAsync(x => x.InquiryId == inquiryId && x.WaitlistStatus != null);
                if (row == null) return NotFound("The waitlist entry");
                if (row.WaitlistStatus is WaitlistStatus.Sold or WaitlistStatus.NotInterested)
                    return Conflict($"This entry is already {row.WaitlistStatus}.");
                var from = row.WaitlistStatus;
                row.WaitlistStatus = to;
                row.WaitlistUpdatedAt = StoreClock.Now;
                row.Status = to == WaitlistStatus.NotInterested ? InquiryStatus.Closed : InquiryStatus.WaitingForStock;
                await db.SaveChangesAsync();
                await InteractionEndpoints.RecordChangeAsync(db, StatusChangeKinds.Inquiry, row.InquiryId, from, to!, null, u.Actor());
                return Results.Ok(new { row.InquiryId, row.WaitlistStatus, row.WaitlistUpdatedAt, InquiryStatus = row.Status });
            });

            // After a delivery or a shelf count: set the quantity (usp_SetStockCount) and list who to contact now.
            tenant.MapPost("/stock-count", async (StockCount body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (body.QuantityOnHand < 0) return BadRequest("A stock count cannot be negative.");
                await using var db = await f.OpenAsync(u);
                if (!await db.Products.AsNoTracking().AnyAsync(p => p.ProductId == body.ProductId && p.IsActive)) return NotFound("The product");
                if (await StockProcedures.IsServiceAsync(db, body.ProductId)) return BadRequest("A service has no stock to count.");
                var actor = u.Actor();
                var branch = actor.BranchId;
                var previous = await OnHandAsync(db, body.ProductId, branch);

                List<StockProcedures.WaitlistRow> waiting;
                try { waiting = await StockProcedures.SetStockCountAsync(db, body.ProductId, branch, body.QuantityOnHand); }
                catch (Exception ex) when (StockProcedures.ProcedureError(ex) == StockProcedures.NegativeCount)
                {
                    return BadRequest("A stock count cannot be negative.");
                }
                await LogCountAsync(db, body.ProductId, body.QuantityOnHand, previous, false, actor);
                var low = (await SettingsEndpoints.GetAsync(db)).LowStockThreshold;
                return Results.Ok(new
                {
                    productId = body.ProductId,
                    quantityOnHand = body.QuantityOnHand,
                    availability = AvailabilityOf(body.QuantityOnHand, low),
                    waitingCustomers = waiting.Select(w => new WaitingCustomer(w.InquiryId, w.CustomerId, w.CustomerName,
                        w.ContactNumber, w.EmailAddress, w.Subject, w.CreatedAt, w.WaitlistStatus)).ToList()
                });
            });
        }

        private static async Task<int> OnHandAsync(TenantCrmDbContext db, int productId, int branch) =>
            (int)(await db.Inventories.AsNoTracking().Where(i => i.ProductId == productId && i.BranchId == branch)
                .Select(i => (decimal?)i.QuantityOnHand).FirstOrDefaultAsync() ?? 0);

        private static async Task LogCountAsync(TenantCrmDbContext db, int productId, int counted, int previous, bool starting, Actor actor)
        {
            db.StockCountLogs.Add(new StockCountLog
            {
                ProductId = productId, BranchId = actor.BranchId, CountedQty = counted, PreviousQty = previous,
                IsStartingCount = starting, CountedAt = StoreClock.Now, CountedBy = actor.UserId, CountedByName = actor.Name
            });
            await db.SaveChangesAsync();
        }

        /// <summary>Plan 5.9 item panel and Add item: one item with its stock, its history, and creating a new one.</summary>
        private static void MapItemEndpoints(RouteGroupBuilder tenant)
        {
            tenant.MapGet("/items/{id:int}", async (int id, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                await using var db = await f.OpenAsync(u);
                var branch = u.Actor().BranchId;
                var low = (await SettingsEndpoints.GetAsync(db)).LowStockThreshold;
                // Single projected query replaces 4 sequential round trips (product+category, inventory, waitlist count, last count)
                var row = await db.Products.AsNoTracking().Where(x => x.ProductId == id && x.IsActive)
                    .Select(p => new
                    {
                        p.ProductId, p.ProductCode, p.ProductName, p.CategoryId,
                        CategoryName = p.Category != null ? p.Category.Name : null,
                        Kind = p.Category != null ? p.Category.Kind : CategoryKinds.Product,
                        Qty = (int)(db.Inventories.Where(i => i.ProductId == id && i.BranchId == branch)
                            .Select(i => (decimal?)i.QuantityOnHand).FirstOrDefault() ?? 0),
                        Waiting = db.Inquiries.Count(x => x.ProductId == id && x.BranchId == branch
                            && (x.WaitlistStatus == WaitlistStatus.Waiting || x.WaitlistStatus == WaitlistStatus.Contacted)),
                        Last = db.StockCountLogs.Where(c => c.ProductId == id && c.BranchId == branch)
                            .OrderByDescending(c => c.CountedAt).ThenByDescending(c => c.StockCountLogId)
                            .Select(c => new LastCount(c.CountedAt, c.CountedByName, c.CountedQty)).FirstOrDefault()
                    })
                    .FirstOrDefaultAsync(ct);
                if (row == null) return NotFound("The item");
                var qty = row.Kind == CategoryKinds.Service ? 0 : row.Qty;
                return Results.Ok(new ItemDetail(row.ProductId, row.ProductCode, row.ProductName, row.CategoryId, row.CategoryName, row.Kind, qty,
                    row.Kind == CategoryKinds.Service ? Service : AvailabilityOf(qty, low), row.Waiting, row.Last));
            });

            // Counts (with what the system had before), sales of the item and voids that put stock back; newest first.
            tenant.MapGet("/items/{id:int}/history", async (int id, int? page, int? size, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                var branch = u.Actor().BranchId;
                await using var db1 = await f.OpenAsync(u);
                await using var db2 = await f.OpenAsync(u);
                var existsAndCounts = Task.Run(async () =>
                {
                    var exists = await db1.Products.AsNoTracking().AnyAsync(p => p.ProductId == id, ct);
                    var counts = exists
                        ? await db1.StockCountLogs.AsNoTracking().Where(c => c.ProductId == id && c.BranchId == branch)
                            .OrderByDescending(c => c.CountedAt).Take(500)
                            .Select(c => new StockMove(c.CountedAt, c.IsStartingCount ? "Start" : "Count", c.CountedQty, c.PreviousQty, null, null, c.CountedByName))
                            .ToListAsync(ct)
                        : new List<StockMove>();
                    return (exists, counts);
                }, ct);
                var linesTask = db2.Purchases.AsNoTracking().Where(x => x.ProductId == id && x.BranchId == branch)
                    .OrderByDescending(x => x.CreatedAt).Take(500)
                    .Select(x => new { x.CreatedAt, x.Quantity, x.ReceiptNo, x.Customer!.CustomerName, x.CreatedByName, x.IsVoided, x.VoidedAt })
                    .ToListAsync(ct);
                await Task.WhenAll(existsAndCounts, linesTask);
                var (exists, counts) = await existsAndCounts;
                if (!exists) return NotFound("The item");
                var lines = await linesTask;
                var moves = counts
                    .Concat(lines.Select(x => new StockMove(x.CreatedAt, "Sale", x.Quantity, null, x.ReceiptNo, x.CustomerName, x.CreatedByName)))
                    .Concat(lines.Where(x => x.IsVoided && x.VoidedAt != null)
                        .Select(x => new StockMove(x.VoidedAt!.Value, "Void", x.Quantity, null, x.ReceiptNo, x.CustomerName, null)))
                    .OrderByDescending(m => m.At).ToList();
                return Results.Ok(moves.ToPaged(page, size));
            });

            tenant.MapPost("/items", async (ItemSave body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                var actor = u.Actor();
                if (!u.IsInRole(AppRoles.Manager)) return Forbidden("Only a manager can add items.");
                var name = Clean(body.Name);
                if (name == null) return Field("Enter the item name.", "name");
                if (name.Length > 200) return Field("Keep the name under 200 characters.", "name");
                if (body.CategoryId == null) return Field("Pick a category.", "categoryId");
                if (body.StartingCount is < 0) return Field("The starting count cannot be negative.", "startingCount");
                await using var db = await f.OpenAsync(u);
                var category = await db.ProductCategories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryId == body.CategoryId && c.IsActive);
                if (category == null) return Field("Pick a category from the list.", "categoryId");
                if (await db.Products.AsNoTracking().AnyAsync(p => p.IsActive && p.ProductName == name))
                    return Field($"There is already an item named {name}.", "name", 409);

                var product = new Product { ProductName = name, CategoryId = category.CategoryId, ProductCode = "ITM-" + StoreClock.Now.ToString("yyMMddHHmmssfff") };
                db.Products.Add(product);
                await db.SaveChangesAsync();
                if (category.Kind != CategoryKinds.Service)
                {
                    var start = body.StartingCount ?? 0;
                    await StockProcedures.SetStockCountAsync(db, product.ProductId, actor.BranchId, start);
                    await LogCountAsync(db, product.ProductId, start, 0, true, actor);
                }
                return Results.Created($"/tenant/items/{product.ProductId}", new { product.ProductId, product.ProductCode, product.ProductName, category.Kind });
            });
        }

        private static IResult Field(string message, string field, int status = 400) =>
            FieldError(field, message, status);

        private static IQueryable<Inquiry> WaitlistQuery(TenantCrmDbContext db, int productId, int? branch, bool all) =>
            db.Inquiries.AsNoTracking().Where(q => q.ProductId == productId && (branch == null || q.BranchId == branch.Value) && q.WaitlistStatus != null
                && (all || q.WaitlistStatus == WaitlistStatus.Waiting || q.WaitlistStatus == WaitlistStatus.Contacted));
    }
}
