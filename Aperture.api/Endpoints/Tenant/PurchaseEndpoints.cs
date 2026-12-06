using System.Data;
using System.Linq.Expressions;
using System.Security.Claims;
using Aperture.domain.entities;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    public sealed record PurchaseSave(int CustomerId, string? ReceiptNo, int? ProductId, string? ItemName, int? CategoryId,
        short Quantity, decimal Amount, string PaymentMethod, DateTime PurchaseDate);

    public sealed record VoidRequest(string Reason);

    public sealed record PurchaseView(int PurchaseId, int CustomerId, string CustomerName, string? ReceiptNo, int? ProductId,
        string ItemName, int CategoryId, string CategoryName, short Quantity, decimal Amount, string PaymentMethod,
        DateTime PurchaseDate, bool IsVoided, string? VoidReason, DateTime? VoidedAt, string CreatedByName);

    /// <summary>
    /// UC-04 single-line purchases (kept for the current client; new screens use /tenant/sales).
    /// Stock changes only through the stock procedures: usp_RecordPurchase refuses overselling (409)
    /// and closes the waitlist entry; usp_VoidPurchase restores stock. Services never touch stock.
    /// </summary>
    public static class PurchaseEndpoints
    {
        public static readonly Expression<Func<Purchase, PurchaseView>> ToDto = p => new PurchaseView(
            p.PurchaseId, p.CustomerId, p.Customer!.CustomerName, p.ReceiptNo, p.ProductId, p.ItemName, p.CategoryId,
            p.Category!.Name, p.Quantity, p.Amount, p.PaymentMethod, p.PurchaseDate, p.IsVoided, p.VoidReason, p.VoidedAt,
            p.CreatedByName);

        public static void MapPurchaseEndpoints(this RouteGroupBuilder tenant)
        {
            // q: customer name, receipt number or item. Returns { items, total, totalAmount } where
            // totalAmount is the sum of the matching recorded (not voided) purchases.
            tenant.MapGet("/purchases", async (string? q, int? customerId, DateTime? from, DateTime? to, string? payment,
                bool? includeVoided, int? page, int? size, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                var query = db.Purchases.AsNoTracking()
                    .Where(p => customerId == null || p.CustomerId == customerId)
                    .Where(p => includeVoided != false || !p.IsVoided);
                if (from != null) query = query.Where(p => p.PurchaseDate >= from.Value.Date);
                if (to != null) query = query.Where(p => p.PurchaseDate <= to.Value.Date);
                if (Clean(payment) is string pay) query = query.Where(p => p.PaymentMethod == pay);
                if (Clean(q) is string term)
                    query = query.Where(p => p.ItemName.Contains(term) || (p.ReceiptNo != null && p.ReceiptNo.Contains(term))
                                             || p.Customer!.CustomerName.Contains(term));

                var totalAmount = await query.Where(p => !p.IsVoided).SumAsync(p => (decimal?)p.Amount) ?? 0m;
                var paged = await query.OrderByDescending(p => p.PurchaseDate).ThenByDescending(p => p.PurchaseId)
                    .Select(ToDto).ToPagedAsync(page, size);
                return Results.Ok(new { paged.Items, paged.Total, TotalAmount = totalAmount });
            });

            tenant.MapPost("/purchases", async (PurchaseSave body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (body.Quantity <= 0) return BadRequest("Quantity must be at least 1.");
                if (body.Amount <= 0) return BadRequest("Enter the amount paid.");
                if (!PaymentMethods.All.Contains(body.PaymentMethod)) return BadRequest("Choose a payment method.");
                if (body.PurchaseDate.Date > DateTime.Today) return BadRequest("The purchase date cannot be in the future.");
                if (body.ReceiptNo is { Length: > 30 }) return BadRequest("Receipt number: 30 characters or fewer.");

                await using var db = await f.OpenAsync(u);
                if (!await db.Customers.AnyAsync(c => c.CustomerId == body.CustomerId && c.IsActive)) return NotFound("The customer");

                var a = u.Actor();
                string itemName;
                int categoryId;
                if (body.ProductId is int productId)
                {
                    var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.ProductId == productId && p.IsActive);
                    if (product == null) return NotFound("The product");
                    if (product.CategoryId == null && body.CategoryId == null) return BadRequest("Choose a category.");
                    itemName = product.ProductName;
                    categoryId = product.CategoryId ?? body.CategoryId!.Value;
                }
                else
                {
                    // A service or an unlisted item: no stock to change.
                    if (string.IsNullOrWhiteSpace(body.ItemName)) return BadRequest("Enter what the customer bought.");
                    if (body.CategoryId == null) return BadRequest("Choose a category.");
                    itemName = body.ItemName.Trim();
                    categoryId = body.CategoryId.Value;
                }
                if (itemName.Length > 100) return BadRequest("Item name: 100 characters or fewer.");
                if (!await db.ProductCategories.AnyAsync(c => c.CategoryId == categoryId)) return BadRequest("That category does not exist.");

                // A product line goes through usp_RecordPurchase (stock and waitlist); a service or unlisted item
                // never touches stock. A blank receipt gets the store's next S-number (one line = one sale).
                var isService = body.ProductId is int sid && await StockProcedures.IsServiceAsync(db, sid);
                await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                string receiptNo;
                if (Clean(body.ReceiptNo) is string wanted)
                {
                    if (await db.Purchases.AnyAsync(p => p.ReceiptNo == wanted))
                    {
                        await tx.RollbackAsync();
                        return Conflict($"Receipt {wanted} is already used by another sale. Use POST /tenant/sales for several items on one receipt.");
                    }
                    receiptNo = wanted;
                }
                else receiptNo = await SalesEndpoints.NextReceiptNoAsync(db, body.PurchaseDate.Year);

                int purchaseId;
                var converted = 0;
                if (body.ProductId is int pid && !isService)
                {
                    try
                    {
                        var r = await StockProcedures.RecordPurchaseAsync(db, a, body.CustomerId, receiptNo, pid, body.Quantity,
                            body.Amount, body.PaymentMethod, body.PurchaseDate.Date);
                        purchaseId = r.PurchaseId;
                        converted = r.WaitlistClosed;
                    }
                    catch (Exception ex) when (StockProcedures.ProcedureError(ex) == StockProcedures.NotEnoughStock)
                    {
                        await StockProcedures.EndQuietlyAsync(tx);
                        var onHand = await db.Inventories.Where(i => i.ProductId == pid && i.BranchId == a.BranchId)
                            .Select(i => (decimal?)i.QuantityOnHand).FirstOrDefaultAsync() ?? 0;
                        return Conflict($"Only {onHand:0} on hand. Lower the quantity or count the stock again.");
                    }
                }
                else
                {
                    var purchase = new Purchase
                    {
                        BranchId = a.BranchId, CustomerId = body.CustomerId, ReceiptNo = receiptNo,
                        ProductId = body.ProductId, ItemName = itemName, CategoryId = categoryId, Quantity = body.Quantity,
                        Amount = body.Amount, PaymentMethod = body.PaymentMethod, PurchaseDate = body.PurchaseDate.Date,
                        CreatedAt = DateTime.Now, CreatedBy = a.UserId, CreatedByName = a.Name
                    };
                    db.Purchases.Add(purchase);
                    await db.SaveChangesAsync();
                    purchaseId = purchase.PurchaseId;
                }
                await tx.CommitAsync();

                var view = await db.Purchases.AsNoTracking().Where(p => p.PurchaseId == purchaseId).Select(ToDto).FirstAsync();
                return Results.Created($"/tenant/purchases/{purchaseId}", new { purchase = view, convertedInquiries = converted });
            });

            tenant.MapPost("/purchases/{id:int}/void", async (int id, VoidRequest body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (string.IsNullOrWhiteSpace(body.Reason) || body.Reason.Trim().Length > 200)
                    return BadRequest("Enter the reason for voiding (200 characters or fewer).");
                await using var db = await f.OpenAsync(u);
                var a = u.Actor();

                var target = await db.Purchases.AsNoTracking().Where(p => p.PurchaseId == id)
                    .Select(p => new { p.ProductId, p.IsVoided, p.Category!.Kind }).FirstOrDefaultAsync();
                if (target == null) return NotFound("The purchase");
                if (target.IsVoided) return Conflict("This purchase is already voided.");
                var reason = body.Reason.Trim();

                if (target.ProductId != null && target.Kind != CategoryKinds.Service)
                {
                    try { await StockProcedures.VoidPurchaseAsync(db, id, reason, a.UserId); }   // stock goes back
                    catch (Exception ex) when (StockProcedures.ProcedureError(ex) == StockProcedures.AlreadyVoided)
                    {
                        return Conflict("This purchase is already voided.");
                    }
                }
                else
                {
                    var rows = await db.Purchases.Where(p => p.PurchaseId == id && !p.IsVoided)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(p => p.IsVoided, true)
                            .SetProperty(p => p.VoidReason, reason)
                            .SetProperty(p => p.VoidedAt, DateTime.Now)
                            .SetProperty(p => p.VoidedBy, a.UserId));
                    if (rows == 0) return Conflict("This purchase is already voided.");
                }
                return Results.Ok(await db.Purchases.AsNoTracking().Where(p => p.PurchaseId == id).Select(ToDto).FirstAsync());
            });
        }
    }
}
