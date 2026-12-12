using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class TenantR7Contract : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // R7 Precondition guards: abort before dropping or narrowing anything if data is not ready
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM dbo.Purchases WHERE ReceiptId IS NULL)
    THROW 51102, N'R7 contract aborted: Purchases.ReceiptId contains NULL rows.', 1;
IF EXISTS (SELECT 1 FROM dbo.Inventories WHERE QuantityOnHand <> FLOOR(QuantityOnHand))
    THROW 51103, N'R7 contract aborted: Inventories.QuantityOnHand contains fractional quantities.', 1;");

            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_Branches_BranchId",
                table: "Purchases");

            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_Customers_CustomerId",
                table: "Purchases");

            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_PaymentMethods_PaymentMethod",
                table: "Purchases");

            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_Users_CreatedBy",
                table: "Purchases");

            migrationBuilder.DropTable(
                name: "StatusChanges");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RetentionActions_Status",
                table: "RetentionActions");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_BranchId",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_CreatedBy",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_CustomerId_IsVoided",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_PaymentMethod",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_PurchaseDate",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_ReceiptNo",
                table: "Purchases");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Purchases_Payment",
                table: "Purchases");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductCategories_Kind",
                table: "ProductCategories");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Inquiries_Channel",
                table: "Inquiries");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Inquiries_Status",
                table: "Inquiries");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Inquiries_WaitlistStatus",
                table: "Inquiries");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GmailConnections_Status",
                table: "GmailConnections");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EmailSends_Status",
                table: "EmailSends");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomFields_Choices",
                table: "CustomFields");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomFields_Type",
                table: "CustomFields");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Complaints_Priority",
                table: "Complaints");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Complaints_Status",
                table: "Complaints");

            migrationBuilder.DropColumn(
                name: "CountedByName",
                table: "StockCountLogs");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "StockCountLogs");

            migrationBuilder.DropColumn(
                name: "AssignedToName",
                table: "RetentionActions");

            migrationBuilder.DropColumn(
                name: "CreatedByName",
                table: "RetentionActions");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "RetentionActions");

            migrationBuilder.DropColumn(
                name: "OutcomeByName",
                table: "RetentionActions");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "CreatedByName",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "PaymentMethod",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "PurchaseDate",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "ReceiptNo",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "ReorderLevel",
                table: "Inventories");

            migrationBuilder.DropColumn(
                name: "ConvertedReceiptNo",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "CreatedByName",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "ConnectedByName",
                table: "GmailConnections");

            migrationBuilder.DropColumn(
                name: "CreatedByName",
                table: "Feedback");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "Feedback");

            migrationBuilder.DropColumn(
                name: "SentByName",
                table: "EmailSends");

            migrationBuilder.DropColumn(
                name: "Choices",
                table: "CustomFields");

            migrationBuilder.DropColumn(
                name: "EmailOptInBy",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "CustomerFieldValues");

            migrationBuilder.DropColumn(
                name: "CreatedByName",
                table: "Complaints");

            migrationBuilder.DropColumn(
                name: "IsSynced",
                table: "Complaints");

            migrationBuilder.DropColumn(
                name: "ReceiptNo",
                table: "Complaints");

            migrationBuilder.DropColumn(
                name: "ResolvedByName",
                table: "Complaints");

            // Drop dependent FK & index on Purchases.ReceiptId before tightening NULL -> NOT NULL
            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_Receipts_ReceiptId",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_ReceiptId_IsVoided",
                table: "Purchases");

            migrationBuilder.AlterColumn<int>(
                name: "ReceiptId",
                table: "Purchases",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_ReceiptId_IsVoided",
                table: "Purchases",
                columns: new[] { "ReceiptId", "IsVoided" })
                .Annotation("SqlServer:Include", new[] { "Amount" });

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_Receipts_ReceiptId",
                table: "Purchases",
                column: "ReceiptId",
                principalTable: "Receipts",
                principalColumn: "ReceiptId",
                onDelete: ReferentialAction.Restrict);

            // Drop dependent CHECK on Inventories.QuantityOnHand before altering decimal(18,2) -> int
            migrationBuilder.DropCheckConstraint(
                name: "CK_Inventories_Qty",
                table: "Inventories");

            migrationBuilder.AlterColumn<int>(
                name: "QuantityOnHand",
                table: "Inventories",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Inventories_Qty",
                table: "Inventories",
                sql: "[QuantityOnHand] >= 0");

            // D1 / D2 / D5 / D8: update stored procedures and vw_ItemAvailability for contracted R7 schema
            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_AddToStock
    @ProductId int, @BranchId int, @Quantity int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @At datetime2 = DATEADD(HOUR, 8, SYSUTCDATETIME());
    UPDATE dbo.Inventories
    SET QuantityOnHand += @Quantity, LastUpdatedAt = @At
    WHERE ProductId = @ProductId AND BranchId = @BranchId;
    IF @@ROWCOUNT = 0
        INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, LastUpdatedAt)
        VALUES (@ProductId, @BranchId, @Quantity, @At);
END;");

            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_RecordPurchase
    @BranchId int, @CustomerId int, @ReceiptNo nvarchar(30), @ProductId int,
    @Quantity smallint, @Amount decimal(12,2), @PaymentMethod nvarchar(15), @PurchaseDate date,
    @CreatedBy nvarchar(450), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, DATEADD(HOUR, 8, SYSUTCDATETIME()));
    BEGIN TRANSACTION;
    DECLARE @ItemName nvarchar(100), @CategoryId int;
    SELECT @ItemName = LEFT(ProductName, 100), @CategoryId = CategoryId FROM dbo.Products WHERE ProductId = @ProductId;
    IF @CategoryId IS NULL
    BEGIN
        ROLLBACK;
        THROW 50013, N'This item has no category.', 1;
    END;
    UPDATE dbo.Inventories
    SET QuantityOnHand -= @Quantity, LastUpdatedAt = @At
    WHERE ProductId = @ProductId AND BranchId = @BranchId AND QuantityOnHand >= @Quantity;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50010, N'Not enough stock for this item at this branch.', 1;
    END;
    DECLARE @ReceiptId int;
    SELECT @ReceiptId = ReceiptId FROM dbo.Receipts WHERE ReceiptNo = @ReceiptNo;
    IF @ReceiptId IS NULL
    BEGIN
        INSERT dbo.Receipts (BranchId, CustomerId, ReceiptNo, PurchaseDate, PaymentMethod, CreatedAt, CreatedBy)
        VALUES (@BranchId, @CustomerId, @ReceiptNo, @PurchaseDate, @PaymentMethod, @At, @CreatedBy);
        SET @ReceiptId = SCOPE_IDENTITY();
    END;
    INSERT dbo.Purchases (ReceiptId, ProductId, ItemName, CategoryId, Quantity, Amount, IsVoided, CreatedAt)
    VALUES (@ReceiptId, @ProductId, @ItemName, @CategoryId, @Quantity, @Amount, 0, @At);
    DECLARE @PurchaseId int = SCOPE_IDENTITY();
    UPDATE dbo.Inquiries
    SET WaitlistStatus = N'Sold', WaitlistUpdatedAt = @At, Status = N'Converted',
        ConvertedReceiptId = @ReceiptId
    WHERE CustomerId = @CustomerId AND ProductId = @ProductId AND WaitlistStatus IN (N'Waiting', N'Contacted');
    DECLARE @WaitlistClosed int = @@ROWCOUNT;
    COMMIT;
    SELECT @PurchaseId AS PurchaseId, @WaitlistClosed AS WaitlistClosed;
END;");

            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_VoidPurchase
    @PurchaseId int, @VoidReason nvarchar(200), @VoidedBy nvarchar(450), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, DATEADD(HOUR, 8, SYSUTCDATETIME()));
    BEGIN TRANSACTION;
    DECLARE @ProductId int, @BranchId int, @Quantity smallint, @ReceiptId int;
    UPDATE dbo.Purchases
    SET IsVoided = 1, VoidReason = @VoidReason, VoidedAt = @At, VoidedBy = @VoidedBy,
        @ProductId = ProductId, @Quantity = Quantity, @ReceiptId = ReceiptId
    WHERE PurchaseId = @PurchaseId AND IsVoided = 0;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50011, N'This purchase does not exist or is already voided.', 1;
    END;
    SELECT @BranchId = BranchId FROM dbo.Receipts WHERE ReceiptId = @ReceiptId;
    IF @ProductId IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM dbo.Products p JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
        WHERE p.ProductId = @ProductId AND c.Kind = N'Service')
        EXEC dbo.usp_AddToStock @ProductId, @BranchId, @Quantity;
    COMMIT;
END;");

            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_SetStockCount
    @ProductId int, @BranchId int, @QtyOnHand int
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    IF @QtyOnHand < 0
        THROW 50012, N'A stock count cannot be negative.', 1;
    DECLARE @At datetime2 = DATEADD(HOUR, 8, SYSUTCDATETIME());
    BEGIN TRANSACTION;
    UPDATE dbo.Inventories
    SET QuantityOnHand = @QtyOnHand, LastUpdatedAt = @At
    WHERE ProductId = @ProductId AND BranchId = @BranchId;
    IF @@ROWCOUNT = 0
        INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, LastUpdatedAt)
        VALUES (@ProductId, @BranchId, @QtyOnHand, @At);
    COMMIT;
    SELECT q.InquiryId, q.CustomerId, c.CustomerName, c.ContactNumber, c.EmailAddress, q.Subject, q.CreatedAt, q.WaitlistStatus
    FROM dbo.Inquiries q
    JOIN dbo.Customers c ON c.CustomerId = q.CustomerId
    WHERE @QtyOnHand > 0 AND q.ProductId = @ProductId AND q.BranchId = @BranchId
      AND q.WaitlistStatus IN (N'Waiting', N'Contacted')
    ORDER BY q.CreatedAt;
END;");

            ExecSql(migrationBuilder, ItemAvailabilityViewR7Sql);

            // D10a: ensure 0 auto-named DF__* defaults remain
            migrationBuilder.Sql(@"
DECLARE @renSql nvarchar(max) = N'';
SELECT @renSql += N'EXEC sp_rename N''dbo.' + QUOTENAME(dc.name) + N''', N''DF_' + t.name + N'_' + c.name + N''', N''OBJECT'';' + CHAR(10)
FROM sys.default_constraints dc
JOIN sys.tables t ON t.object_id = dc.parent_object_id
JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.name LIKE N'DF[_][_]%'
  AND t.name NOT LIKE N'[_][_]%';
IF LEN(@renSql) > 0 EXEC sp_executesql @renSql;");
        }

        private static void ExecSql(MigrationBuilder migrationBuilder, string sql) =>
            migrationBuilder.Sql($"EXEC(N'{sql.Replace("'", "''")}');");

        internal const string ItemAvailabilityViewR7Sql = @"
CREATE OR ALTER VIEW dbo.vw_ItemAvailability
AS
/*
  D17 / R7 (LAB-REQUIREMENTS.md §3.1): live stock status and waitlist count per active product and branch.
*/
WITH cfg AS (
    SELECT TOP (1) LowStockThreshold FROM dbo.TenantSettings WHERE SettingsId = 1
),
waitlists AS (
    SELECT ProductId, BranchId, COUNT(*) AS WaitingCount
    FROM dbo.Inquiries
    WHERE ProductId IS NOT NULL AND WaitlistStatus IN (N'Waiting', N'Contacted')
    GROUP BY ProductId, BranchId
)
SELECT p.ProductId,
       p.ProductCode,
       p.ProductName,
       p.CategoryId,
       c.Name AS CategoryName,
       c.Kind AS CategoryKind,
       b.BranchId,
       b.BranchName,
       ISNULL(i.QuantityOnHand, 0) AS QuantityOnHand,
       CASE WHEN c.Kind = N'Service' THEN N'Service'
            WHEN ISNULL(i.QuantityOnHand, 0) <= 0 THEN N'Out of stock'
            WHEN ISNULL(i.QuantityOnHand, 0) <= ISNULL(cfg.LowStockThreshold, 2) THEN N'Low stock'
            ELSE N'In stock' END AS StockStatus,
       ISNULL(w.WaitingCount, 0) AS WaitingCount,
       i.LastUpdatedAt
FROM dbo.Products p
CROSS JOIN dbo.Branches b
LEFT JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
LEFT JOIN dbo.Inventories i ON i.ProductId = p.ProductId AND i.BranchId = b.BranchId
LEFT JOIN waitlists w ON w.ProductId = p.ProductId AND w.BranchId = b.BranchId
LEFT JOIN cfg ON 1 = 1
WHERE p.IsActive = 1 AND b.IsActive = 1;
";

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CountedByName",
                table: "StockCountLogs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "StockCountLogs",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedToName",
                table: "RetentionActions",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CreatedByName",
                table: "RetentionActions",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "RetentionActions",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "OutcomeByName",
                table: "RetentionActions",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_Receipts_ReceiptId",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_ReceiptId_IsVoided",
                table: "Purchases");

            migrationBuilder.AlterColumn<int>(
                name: "ReceiptId",
                table: "Purchases",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_ReceiptId_IsVoided",
                table: "Purchases",
                columns: new[] { "ReceiptId", "IsVoided" })
                .Annotation("SqlServer:Include", new[] { "Amount" });

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_Receipts_ReceiptId",
                table: "Purchases",
                column: "ReceiptId",
                principalTable: "Receipts",
                principalColumn: "ReceiptId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "Purchases",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "Purchases",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CreatedByName",
                table: "Purchases",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "CustomerId",
                table: "Purchases",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "Purchases",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentMethod",
                table: "Purchases",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: false,
                defaultValue: "Cash");

            migrationBuilder.AddColumn<DateTime>(
                name: "PurchaseDate",
                table: "Purchases",
                type: "date",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "ReceiptNo",
                table: "Purchases",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.DropCheckConstraint(
                name: "CK_Inventories_Qty",
                table: "Inventories");

            migrationBuilder.AlterColumn<decimal>(
                name: "QuantityOnHand",
                table: "Inventories",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Inventories_Qty",
                table: "Inventories",
                sql: "[QuantityOnHand] >= 0");

            migrationBuilder.AddColumn<decimal>(
                name: "ReorderLevel",
                table: "Inventories",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ConvertedReceiptNo",
                table: "Inquiries",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreatedByName",
                table: "Inquiries",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "Inquiries",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "ConnectedByName",
                table: "GmailConnections",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CreatedByName",
                table: "Feedback",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "Feedback",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "SentByName",
                table: "EmailSends",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Choices",
                table: "CustomFields",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailOptInBy",
                table: "Customers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "Customers",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "CustomerFieldValues",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "CreatedByName",
                table: "Complaints",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsSynced",
                table: "Complaints",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptNo",
                table: "Complaints",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResolvedByName",
                table: "Complaints",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StatusChanges",
                columns: table => new
                {
                    StatusChangeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ChangedByName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ClientRowId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FromStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IsSynced = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordId = table.Column<int>(type: "int", nullable: false),
                    RecordKind = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ToStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StatusChanges", x => x.StatusChangeId);
                    table.CheckConstraint("CK_StatusChanges_RecordKind", "[RecordKind] IN ('Inquiry', 'Complaint')");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_RetentionActions_Status",
                table: "RetentionActions",
                sql: "[Status] IN (N'Pending', N'Retained', N'No response', N'Lost')");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_BranchId",
                table: "Purchases",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_CreatedBy",
                table: "Purchases",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_CustomerId_IsVoided",
                table: "Purchases",
                columns: new[] { "CustomerId", "IsVoided" })
                .Annotation("SqlServer:Include", new[] { "Amount", "PurchaseDate", "ReceiptNo" });

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_PaymentMethod",
                table: "Purchases",
                column: "PaymentMethod");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_PurchaseDate",
                table: "Purchases",
                column: "PurchaseDate");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_ReceiptNo",
                table: "Purchases",
                column: "ReceiptNo");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Purchases_Payment",
                table: "Purchases",
                sql: "[PaymentMethod] IN ('Cash', 'Card', 'E-Wallet', 'Bank Transfer')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductCategories_Kind",
                table: "ProductCategories",
                sql: "[Kind] IN ('Product', 'Service')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Inquiries_Channel",
                table: "Inquiries",
                sql: "[Channel] IN ('Walk-in', 'Phone', 'Chat', 'Email')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Inquiries_Status",
                table: "Inquiries",
                sql: "[Status] IN ('Open', 'Waiting for Stock', 'Converted', 'Closed')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Inquiries_WaitlistStatus",
                table: "Inquiries",
                sql: "[WaitlistStatus] IS NULL OR [WaitlistStatus] IN ('Waiting', 'Contacted', 'Sold', 'Not interested')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GmailConnections_Status",
                table: "GmailConnections",
                sql: "[Status] IN (N'Connected', N'Expired')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EmailSends_Status",
                table: "EmailSends",
                sql: "[Status] IN (N'Sending', N'Sent', N'Failed')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomFields_Choices",
                table: "CustomFields",
                sql: "([FieldType] = 'Choice' AND [Choices] IS NOT NULL) OR ([FieldType] <> 'Choice' AND [Choices] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomFields_Type",
                table: "CustomFields",
                sql: "[FieldType] IN ('Text', 'Number', 'Date', 'Choice')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Complaints_Priority",
                table: "Complaints",
                sql: "[Priority] IN ('Low', 'Medium', 'High')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Complaints_Status",
                table: "Complaints",
                sql: "[Status] IN ('Open', 'In Progress', 'Resolved')");

            migrationBuilder.CreateIndex(
                name: "IX_StatusChanges_RecordKind_RecordId_ChangedAt",
                table: "StatusChanges",
                columns: new[] { "RecordKind", "RecordId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_StatusChanges_ClientRowId",
                table: "StatusChanges",
                column: "ClientRowId",
                unique: true,
                filter: "[ClientRowId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_Branches_BranchId",
                table: "Purchases",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "BranchId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_Customers_CustomerId",
                table: "Purchases",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "CustomerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_PaymentMethods_PaymentMethod",
                table: "Purchases",
                column: "PaymentMethod",
                principalTable: "PaymentMethods",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_Users_CreatedBy",
                table: "Purchases",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            // Restore R6 stored procedures and vw_ItemAvailability
            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_AddToStock
    @ProductId int, @BranchId int, @Quantity int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @At datetime2 = DATEADD(HOUR, 8, SYSUTCDATETIME());
    UPDATE dbo.Inventories
    SET QuantityOnHand += @Quantity, LastUpdatedAt = @At
    WHERE ProductId = @ProductId AND BranchId = @BranchId;
    IF @@ROWCOUNT = 0
        INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, ReorderLevel, LastUpdatedAt)
        VALUES (@ProductId, @BranchId, @Quantity, 0, @At);
END;");

            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_RecordPurchase
    @BranchId int, @CustomerId int, @ReceiptNo nvarchar(30), @ProductId int,
    @Quantity smallint, @Amount decimal(12,2), @PaymentMethod nvarchar(15), @PurchaseDate date,
    @CreatedBy nvarchar(450), @CreatedByName nvarchar(100), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, DATEADD(HOUR, 8, SYSUTCDATETIME()));
    BEGIN TRANSACTION;
    DECLARE @ItemName nvarchar(100), @CategoryId int;
    SELECT @ItemName = LEFT(ProductName, 100), @CategoryId = CategoryId FROM dbo.Products WHERE ProductId = @ProductId;
    IF @CategoryId IS NULL
    BEGIN
        ROLLBACK;
        THROW 50013, N'This item has no category.', 1;
    END;
    UPDATE dbo.Inventories
    SET QuantityOnHand -= @Quantity, LastUpdatedAt = @At
    WHERE ProductId = @ProductId AND BranchId = @BranchId AND QuantityOnHand >= @Quantity;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50010, N'Not enough stock for this item at this branch.', 1;
    END;
    DECLARE @ReceiptId int;
    SELECT @ReceiptId = ReceiptId FROM dbo.Receipts WHERE ReceiptNo = @ReceiptNo;
    IF @ReceiptId IS NULL
    BEGIN
        INSERT dbo.Receipts (BranchId, CustomerId, ReceiptNo, PurchaseDate, PaymentMethod, CreatedAt, CreatedBy)
        VALUES (@BranchId, @CustomerId, @ReceiptNo, @PurchaseDate, @PaymentMethod, @At, @CreatedBy);
        SET @ReceiptId = SCOPE_IDENTITY();
    END;
    INSERT dbo.Purchases (ReceiptId, BranchId, CustomerId, ReceiptNo, ProductId, ItemName, CategoryId, Quantity, Amount,
                          PaymentMethod, PurchaseDate, IsVoided, CreatedAt, CreatedBy, CreatedByName)
    VALUES (@ReceiptId, @BranchId, @CustomerId, @ReceiptNo, @ProductId, @ItemName, @CategoryId, @Quantity, @Amount,
            @PaymentMethod, @PurchaseDate, 0, @At, @CreatedBy, @CreatedByName);
    DECLARE @PurchaseId int = SCOPE_IDENTITY();
    UPDATE dbo.Inquiries
    SET WaitlistStatus = N'Sold', WaitlistUpdatedAt = @At, Status = N'Converted',
        ConvertedReceiptId = @ReceiptId, ConvertedReceiptNo = @ReceiptNo
    WHERE CustomerId = @CustomerId AND ProductId = @ProductId AND WaitlistStatus IN (N'Waiting', N'Contacted');
    DECLARE @WaitlistClosed int = @@ROWCOUNT;
    COMMIT;
    SELECT @PurchaseId AS PurchaseId, @WaitlistClosed AS WaitlistClosed;
END;");

            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_VoidPurchase
    @PurchaseId int, @VoidReason nvarchar(200), @VoidedBy nvarchar(450), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, DATEADD(HOUR, 8, SYSUTCDATETIME()));
    BEGIN TRANSACTION;
    DECLARE @ProductId int, @BranchId int, @Quantity smallint, @ReceiptId int;
    UPDATE dbo.Purchases
    SET IsVoided = 1, VoidReason = @VoidReason, VoidedAt = @At, VoidedBy = @VoidedBy,
        @ProductId = ProductId, @BranchId = BranchId, @Quantity = Quantity, @ReceiptId = ReceiptId
    WHERE PurchaseId = @PurchaseId AND IsVoided = 0;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50011, N'This purchase does not exist or is already voided.', 1;
    END;
    IF @ReceiptId IS NOT NULL
        SELECT @BranchId = BranchId FROM dbo.Receipts WHERE ReceiptId = @ReceiptId;
    IF @ProductId IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM dbo.Products p JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
        WHERE p.ProductId = @ProductId AND c.Kind = N'Service')
        EXEC dbo.usp_AddToStock @ProductId, @BranchId, @Quantity;
    COMMIT;
END;");

            ExecSql(migrationBuilder, @"
CREATE OR ALTER PROCEDURE dbo.usp_SetStockCount
    @ProductId int, @BranchId int, @QtyOnHand int
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    IF @QtyOnHand < 0
        THROW 50012, N'A stock count cannot be negative.', 1;
    DECLARE @At datetime2 = DATEADD(HOUR, 8, SYSUTCDATETIME());
    BEGIN TRANSACTION;
    UPDATE dbo.Inventories
    SET QuantityOnHand = @QtyOnHand, LastUpdatedAt = @At
    WHERE ProductId = @ProductId AND BranchId = @BranchId;
    IF @@ROWCOUNT = 0
        INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, ReorderLevel, LastUpdatedAt)
        VALUES (@ProductId, @BranchId, @QtyOnHand, 0, @At);
    COMMIT;
    SELECT q.InquiryId, q.CustomerId, c.CustomerName, c.ContactNumber, c.EmailAddress, q.Subject, q.CreatedAt, q.WaitlistStatus
    FROM dbo.Inquiries q
    JOIN dbo.Customers c ON c.CustomerId = q.CustomerId
    WHERE @QtyOnHand > 0 AND q.ProductId = @ProductId AND q.BranchId = @BranchId
      AND q.WaitlistStatus IN (N'Waiting', N'Contacted')
    ORDER BY q.CreatedAt;
END;");

            ExecSql(migrationBuilder, TenantR6Expand.ItemAvailabilityViewSql);
        }
    }
}
