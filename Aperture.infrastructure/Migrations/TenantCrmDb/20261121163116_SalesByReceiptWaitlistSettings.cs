using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class SalesByReceiptWaitlistSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WaitlistStatus",
                table: "Inquiries",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "WaitlistUpdatedAt",
                table: "Inquiries",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptNo",
                table: "Complaints",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TenantSettings",
                columns: table => new
                {
                    SettingsId = table.Column<int>(type: "int", nullable: false),
                    InquiryFollowUpDays = table.Column<int>(type: "int", nullable: false, defaultValue: 3),
                    LowStockThreshold = table.Column<int>(type: "int", nullable: false, defaultValue: 2),
                    ComplaintTimeLimitDays = table.Column<int>(type: "int", nullable: false, defaultValue: 7)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantSettings", x => x.SettingsId);
                    table.CheckConstraint("CK_TenantSettings_ComplaintLimit", "[ComplaintTimeLimitDays] BETWEEN 1 AND 90");
                    table.CheckConstraint("CK_TenantSettings_FollowUp", "[InquiryFollowUpDays] BETWEEN 1 AND 60");
                    table.CheckConstraint("CK_TenantSettings_LowStock", "[LowStockThreshold] BETWEEN 0 AND 1000");
                    table.CheckConstraint("CK_TenantSettings_SingleRow", "[SettingsId] = 1");
                });

            migrationBuilder.InsertData(
                table: "TenantSettings",
                columns: new[] { "SettingsId", "ComplaintTimeLimitDays", "InquiryFollowUpDays", "LowStockThreshold" },
                values: new object[] { 1, 7, 3, 2 });

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_ReceiptNo",
                table: "Purchases",
                column: "ReceiptNo");

            migrationBuilder.CreateIndex(
                name: "IX_Inquiries_ProductId_WaitlistStatus",
                table: "Inquiries",
                columns: new[] { "ProductId", "WaitlistStatus" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Inquiries_WaitlistStatus",
                table: "Inquiries",
                sql: "[WaitlistStatus] IS NULL OR [WaitlistStatus] IN ('Waiting', 'Contacted', 'Sold', 'Not interested')");

            // ---------------- Data: existing rows fit the new rules ----------------
            // Inquiries already waiting for stock become waitlist entries in the Waiting status.
            migrationBuilder.Sql(@"
UPDATE dbo.Inquiries SET WaitlistStatus = N'Waiting', WaitlistUpdatedAt = CreatedAt
WHERE Status = N'Waiting for Stock' AND WaitlistStatus IS NULL;");

            // A sale is the Purchases rows sharing one receipt number. Rows saved without one get their own
            // S-number (S-2026-0001 and up, per year); a number reused by a different customer or date is
            // made unique so two sales never merge.
            migrationBuilder.Sql(@"
;WITH firstRow AS (
    SELECT ReceiptNo, MIN(PurchaseId) AS FirstId FROM dbo.Purchases
    WHERE ReceiptNo IS NOT NULL AND LTRIM(RTRIM(ReceiptNo)) <> N'' GROUP BY ReceiptNo)
UPDATE p SET ReceiptNo = LEFT(p.ReceiptNo, 22) + N'-' + CAST(p.PurchaseId AS nvarchar(10))
FROM dbo.Purchases p
JOIN firstRow f ON f.ReceiptNo = p.ReceiptNo
JOIN dbo.Purchases f0 ON f0.PurchaseId = f.FirstId
WHERE p.PurchaseId <> f.FirstId AND (p.CustomerId <> f0.CustomerId OR p.PurchaseDate <> f0.PurchaseDate);

;WITH blank AS (
    SELECT PurchaseId, YEAR(PurchaseDate) AS Y,
           ROW_NUMBER() OVER (PARTITION BY YEAR(PurchaseDate) ORDER BY PurchaseDate, PurchaseId) AS N
    FROM dbo.Purchases WHERE ReceiptNo IS NULL OR LTRIM(RTRIM(ReceiptNo)) = N'')
UPDATE p SET ReceiptNo = CONCAT(N'S-', b.Y, N'-', RIGHT(CONCAT(N'0000', b.N), 4))
FROM dbo.Purchases p JOIN blank b ON b.PurchaseId = p.PurchaseId;");

            // ---------------- Stock procedures (DEVELOPMENT.md, adapted to this schema) ----------------
            // Every stock change goes through these. On an error they ROLLBACK before THROW.
            // 50010 not enough stock · 50011 already voided / not found · 50012 negative count · 50013 item without a category.
            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.usp_AddToStock
    @ProductId int, @BranchId int, @Quantity int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Inventories
    SET QuantityOnHand += @Quantity, LastUpdatedAt = SYSUTCDATETIME()
    WHERE ProductId = @ProductId AND BranchId = @BranchId;
    IF @@ROWCOUNT = 0
        INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, ReorderLevel, LastUpdatedAt)
        VALUES (@ProductId, @BranchId, @Quantity, 0, SYSUTCDATETIME());
END;");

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

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.usp_SetStockCount
    @ProductId int, @BranchId int, @QtyOnHand int
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    IF @QtyOnHand < 0
        THROW 50012, N'A stock count cannot be negative.', 1;
    BEGIN TRANSACTION;
    UPDATE dbo.Inventories
    SET QuantityOnHand = @QtyOnHand, LastUpdatedAt = SYSUTCDATETIME()
    WHERE ProductId = @ProductId AND BranchId = @BranchId;
    IF @@ROWCOUNT = 0
        INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, ReorderLevel, LastUpdatedAt)
        VALUES (@ProductId, @BranchId, @QtyOnHand, 0, SYSUTCDATETIME());
    COMMIT;
    -- who to contact now, oldest first
    SELECT q.InquiryId, q.CustomerId, c.CustomerName, c.ContactNumber, c.EmailAddress, q.Subject, q.CreatedAt, q.WaitlistStatus
    FROM dbo.Inquiries q
    JOIN dbo.Customers c ON c.CustomerId = q.CustomerId
    WHERE @QtyOnHand > 0 AND q.ProductId = @ProductId AND q.BranchId = @BranchId
      AND q.WaitlistStatus IN (N'Waiting', N'Contacted')
    ORDER BY q.CreatedAt;
END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.usp_SetStockCount;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.usp_VoidPurchase;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.usp_RecordPurchase;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.usp_AddToStock;");

            migrationBuilder.DropTable(
                name: "TenantSettings");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_ReceiptNo",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Inquiries_ProductId_WaitlistStatus",
                table: "Inquiries");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Inquiries_WaitlistStatus",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "WaitlistStatus",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "WaitlistUpdatedAt",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "ReceiptNo",
                table: "Complaints");
        }
    }
}
