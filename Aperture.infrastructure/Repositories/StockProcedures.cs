using Aperture.Domain.Entities;
using Aperture.Domain.Models.Common;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Time;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Infrastructure.Repositories
{
    /// <summary>
    /// The stock procedures (tenant migration SalesByReceiptWaitlistSettings). Every change to an item's
    /// quantity goes through one of them, so the quantity, the sale and the waitlist always change together.
    /// The procedures ROLLBACK before they THROW; the numbers below are their error codes.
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

        public static async Task<RecordResult> RecordPurchaseAsync(TenantCrmDbContext db, Actor a, int customerId, string receiptNo,
            int productId, short quantity, decimal amount, string paymentMethod, DateTime saleDate)
        {
            var rows = await db.Database.SqlQuery<RecordResult>($@"EXEC dbo.usp_RecordPurchase
                @BranchId = {a.BranchId}, @CustomerId = {customerId}, @ReceiptNo = {receiptNo}, @ProductId = {productId},
                @Quantity = {quantity}, @Amount = {amount}, @PaymentMethod = {paymentMethod}, @PurchaseDate = {saleDate.Date},
                @CreatedBy = {a.UserId}, @CreatedByName = {a.Name}, @Now = {StoreClock.Now}").ToListAsync();
            return rows.Single();
        }

        public static Task VoidPurchaseAsync(TenantCrmDbContext db, int purchaseId, string reason, string userId) =>
            db.Database.ExecuteSqlAsync($"EXEC dbo.usp_VoidPurchase @PurchaseId = {purchaseId}, @VoidReason = {reason}, @VoidedBy = {userId}, @Now = {StoreClock.Now}");

        public static Task<List<WaitlistRow>> SetStockCountAsync(TenantCrmDbContext db, int productId, int branchId, int quantityOnHand) =>
            db.Database.SqlQuery<WaitlistRow>(
                $"EXEC dbo.usp_SetStockCount @ProductId = {productId}, @BranchId = {branchId}, @QtyOnHand = {quantityOnHand}").ToListAsync();

        public static int? ProcedureError(Exception ex)
        {
            for (var e = ex; e != null; e = e.InnerException)
                if (e is SqlException sql && sql.Number >= 50000) return sql.Number;
            return null;
        }

        public static async Task EndQuietlyAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction tx)
        {
            try { await tx.RollbackAsync(); } catch (InvalidOperationException) { } catch (SqlException) { }
        }

        public static Task<bool> IsServiceAsync(TenantCrmDbContext db, int productId) =>
            db.Products.AnyAsync(p => p.ProductId == productId && p.Category != null && p.Category.Kind == CategoryKinds.Service);
    }
}
