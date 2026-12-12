using Aperture.Domain.Entities;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Time;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Api.Services
{
    /// <summary>
    /// The stock procedures (tenant migration SalesByReceiptWaitlistSettings). Every change to an item's
    /// quantity goes through one of them, so the quantity, the sale and the waitlist always change together.
    /// The procedures ROLLBACK before they THROW; the numbers below are their error codes. Sales and voids pass @Now,
    /// the API's clock (the store's time), so the procedures' times match everything the API writes itself.
    /// (Moves to Aperture.infrastructure\Repositories in R5.)
    /// </summary>
    public static class StockProcedures
    {
        public const int NotEnoughStock = 50010;      // usp_RecordPurchase
        public const int AlreadyVoided = 50011;       // usp_VoidPurchase
        public const int NegativeCount = 50012;       // usp_SetStockCount
        public const int NoCategory = 50013;          // usp_RecordPurchase

        public sealed class RecordResult
        {
            public int PurchaseId { get; set; }
            public int WaitlistClosed { get; set; }
        }

        public sealed class WaitlistRow
        {
            public int InquiryId { get; set; }
            public int CustomerId { get; set; }
            public string CustomerName { get; set; } = "";
            public string? ContactNumber { get; set; }
            public string? EmailAddress { get; set; }
            public string Subject { get; set; } = "";
            public DateTime CreatedAt { get; set; }
            public string? WaitlistStatus { get; set; }
        }

        /// <summary>usp_RecordPurchase: one sale line of a PRODUCT. Lowers stock, closes the waitlist entry as Sold.</summary>
        public static async Task<RecordResult> RecordPurchaseAsync(TenantCrmDbContext db, Actor a, int customerId, string receiptNo,
            int productId, short quantity, decimal amount, string paymentMethod, DateTime saleDate)
        {
            var rows = await db.Database.SqlQuery<RecordResult>($@"EXEC dbo.usp_RecordPurchase
                @BranchId = {a.BranchId}, @CustomerId = {customerId}, @ReceiptNo = {receiptNo}, @ProductId = {productId},
                @Quantity = {quantity}, @Amount = {amount}, @PaymentMethod = {paymentMethod}, @PurchaseDate = {saleDate.Date},
                @CreatedBy = {a.UserId}, @CreatedByName = {a.Name}, @Now = {StoreClock.Now}").ToListAsync();
            return rows.Single();
        }

        /// <summary>usp_VoidPurchase: voids one line and puts a product's quantity back on the shelf.</summary>
        public static Task VoidPurchaseAsync(TenantCrmDbContext db, int purchaseId, string reason, string userId) =>
            db.Database.ExecuteSqlAsync($"EXEC dbo.usp_VoidPurchase @PurchaseId = {purchaseId}, @VoidReason = {reason}, @VoidedBy = {userId}, @Now = {StoreClock.Now}");

        /// <summary>usp_SetStockCount: sets the counted quantity and returns who is waiting for the item now.</summary>
        public static Task<List<WaitlistRow>> SetStockCountAsync(TenantCrmDbContext db, int productId, int branchId, int quantityOnHand) =>
            db.Database.SqlQuery<WaitlistRow>(
                $"EXEC dbo.usp_SetStockCount @ProductId = {productId}, @BranchId = {branchId}, @QtyOnHand = {quantityOnHand}").ToListAsync();

        /// <summary>The error number a procedure threw, or null for any other failure.</summary>
        public static int? ProcedureError(Exception ex)
        {
            for (var e = ex; e != null; e = e.InnerException)
                if (e is SqlException sql && sql.Number >= 50000) return sql.Number;
            return null;
        }

        /// <summary>
        /// A procedure that fails rolls the whole transaction back itself (ROLLBACK before THROW), so the
        /// caller's transaction may already be gone; this ends it quietly either way.
        /// </summary>
        public static async Task EndQuietlyAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction tx)
        {
            try { await tx.RollbackAsync(); } catch (InvalidOperationException) { } catch (SqlException) { }
        }

        /// <summary>True when the item is a service: it never has or uses stock (plan 5.5, 5.12).</summary>
        public static Task<bool> IsServiceAsync(TenantCrmDbContext db, int productId) =>
            db.Products.AnyAsync(p => p.ProductId == productId && p.Category != null && p.Category.Kind == CategoryKinds.Service);
    }
}
