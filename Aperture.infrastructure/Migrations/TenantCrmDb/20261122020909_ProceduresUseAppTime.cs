using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class ProceduresUseAppTime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The stock procedures stamp the store's time, passed by the API (@Now), like everything the API writes itself.
            // The database server keeps UTC; without @Now they fall back to its clock as before. Inventory.LastUpdatedAt stays UTC.
            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.usp_RecordPurchase
    @BranchId int, @CustomerId int, @ReceiptNo nvarchar(30), @ProductId int,
    @Quantity smallint, @Amount decimal(12,2), @PaymentMethod nvarchar(15), @PurchaseDate date,
    @CreatedBy nvarchar(450), @CreatedByName nvarchar(100), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    -- the store's time, passed by the API (the database server's own clock is UTC)
    DECLARE @At datetime2 = ISNULL(@Now, SYSDATETIME());
    BEGIN TRANSACTION;
    DECLARE @ItemName nvarchar(100), @CategoryId int;
    SELECT @ItemName = LEFT(ProductName, 100), @CategoryId = CategoryId FROM dbo.Products WHERE ProductId = @ProductId;
    IF @CategoryId IS NULL
    BEGIN
        ROLLBACK;
        THROW 50013, N'This item has no category.', 1;
    END;
    UPDATE dbo.Inventories
    SET QuantityOnHand -= @Quantity, LastUpdatedAt = SYSUTCDATETIME()
    WHERE ProductId = @ProductId AND BranchId = @BranchId AND QuantityOnHand >= @Quantity;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50010, N'Not enough stock for this item at this branch.', 1;
    END;
    INSERT dbo.Purchases (BranchId, CustomerId, ReceiptNo, ProductId, ItemName, CategoryId, Quantity, Amount,
                          PaymentMethod, PurchaseDate, IsVoided, CreatedAt, CreatedBy, CreatedByName)
    VALUES (@BranchId, @CustomerId, @ReceiptNo, @ProductId, @ItemName, @CategoryId, @Quantity, @Amount,
            @PaymentMethod, @PurchaseDate, 0, @At, @CreatedBy, @CreatedByName);
    DECLARE @PurchaseId int = SCOPE_IDENTITY();
    -- the customer got what they waited for: the waitlist entry closes as Sold
    UPDATE dbo.Inquiries
    SET WaitlistStatus = N'Sold', WaitlistUpdatedAt = @At, Status = N'Converted'
    WHERE CustomerId = @CustomerId AND ProductId = @ProductId AND WaitlistStatus IN (N'Waiting', N'Contacted');
    DECLARE @WaitlistClosed int = @@ROWCOUNT;
    COMMIT;
    SELECT @PurchaseId AS PurchaseId, @WaitlistClosed AS WaitlistClosed;
END;");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.usp_VoidPurchase
    @PurchaseId int, @VoidReason nvarchar(200), @VoidedBy nvarchar(450), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, SYSDATETIME());
    BEGIN TRANSACTION;
    DECLARE @ProductId int, @BranchId int, @Quantity smallint;
    UPDATE dbo.Purchases
    SET IsVoided = 1, VoidReason = @VoidReason, VoidedAt = @At, VoidedBy = @VoidedBy,
        @ProductId = ProductId, @BranchId = BranchId, @Quantity = Quantity
    WHERE PurchaseId = @PurchaseId AND IsVoided = 0;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50011, N'This purchase does not exist or is already voided.', 1;
    END;
    -- the item is back on the shelf (a service never had stock)
    IF @ProductId IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM dbo.Products p JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
        WHERE p.ProductId = @ProductId AND c.Kind = N'Service')
        EXEC dbo.usp_AddToStock @ProductId, @BranchId, @Quantity;
    COMMIT;
END;");

            // Times the procedures already wrote on the server's clock, moved +8 h (taking it for UTC); it is UTC+1, so
            // ProceduresUseAppTimeCorrection moves the same rows back 1 h: +7 h in all.
            // Product lines recorded or voided since the stock procedures arrived (Nov 21, 2026), and waitlist entries they closed.
            migrationBuilder.Sql(@"
UPDATE p SET p.CreatedAt = DATEADD(hour, 8, p.CreatedAt),
             p.VoidedAt = CASE WHEN p.VoidedAt IS NULL THEN NULL ELSE DATEADD(hour, 8, p.VoidedAt) END
FROM dbo.Purchases p
JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
WHERE p.ProductId IS NOT NULL AND c.Kind <> N'Service' AND p.CreatedAt >= '2026-11-21T08:00:00';

UPDATE dbo.Inquiries SET WaitlistUpdatedAt = DATEADD(hour, 8, WaitlistUpdatedAt)
WHERE WaitlistStatus = N'Sold' AND WaitlistUpdatedAt < CreatedAt;");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.usp_RecordPurchase
    @BranchId int, @CustomerId int, @ReceiptNo nvarchar(30), @ProductId int,
    @Quantity smallint, @Amount decimal(12,2), @PaymentMethod nvarchar(15), @PurchaseDate date,
    @CreatedBy nvarchar(450), @CreatedByName nvarchar(100)
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    DECLARE @ItemName nvarchar(100), @CategoryId int;
    SELECT @ItemName = LEFT(ProductName, 100), @CategoryId = CategoryId FROM dbo.Products WHERE ProductId = @ProductId;
    IF @CategoryId IS NULL
    BEGIN
        ROLLBACK;
        THROW 50013, N'This item has no category.', 1;
    END;
    UPDATE dbo.Inventories
    SET QuantityOnHand -= @Quantity, LastUpdatedAt = SYSUTCDATETIME()
    WHERE ProductId = @ProductId AND BranchId = @BranchId AND QuantityOnHand >= @Quantity;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50010, N'Not enough stock for this item at this branch.', 1;
    END;
    INSERT dbo.Purchases (BranchId, CustomerId, ReceiptNo, ProductId, ItemName, CategoryId, Quantity, Amount,
                          PaymentMethod, PurchaseDate, IsVoided, CreatedAt, CreatedBy, CreatedByName)
    VALUES (@BranchId, @CustomerId, @ReceiptNo, @ProductId, @ItemName, @CategoryId, @Quantity, @Amount,
            @PaymentMethod, @PurchaseDate, 0, SYSDATETIME(), @CreatedBy, @CreatedByName);
    DECLARE @PurchaseId int = SCOPE_IDENTITY();
    -- the customer got what they waited for: the waitlist entry closes as Sold
    UPDATE dbo.Inquiries
    SET WaitlistStatus = N'Sold', WaitlistUpdatedAt = SYSDATETIME(), Status = N'Converted'
    WHERE CustomerId = @CustomerId AND ProductId = @ProductId AND WaitlistStatus IN (N'Waiting', N'Contacted');
    DECLARE @WaitlistClosed int = @@ROWCOUNT;
    COMMIT;
    SELECT @PurchaseId AS PurchaseId, @WaitlistClosed AS WaitlistClosed;
END;");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.usp_VoidPurchase
    @PurchaseId int, @VoidReason nvarchar(200), @VoidedBy nvarchar(450)
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    DECLARE @ProductId int, @BranchId int, @Quantity smallint;
    UPDATE dbo.Purchases
    SET IsVoided = 1, VoidReason = @VoidReason, VoidedAt = SYSDATETIME(), VoidedBy = @VoidedBy,
        @ProductId = ProductId, @BranchId = BranchId, @Quantity = Quantity
    WHERE PurchaseId = @PurchaseId AND IsVoided = 0;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50011, N'This purchase does not exist or is already voided.', 1;
    END;
    -- the item is back on the shelf (a service never had stock)
    IF @ProductId IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM dbo.Products p JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
        WHERE p.ProductId = @ProductId AND c.Kind = N'Service')
        EXEC dbo.usp_AddToStock @ProductId, @BranchId, @Quantity;
    COMMIT;
END;");

        }
    }
}
