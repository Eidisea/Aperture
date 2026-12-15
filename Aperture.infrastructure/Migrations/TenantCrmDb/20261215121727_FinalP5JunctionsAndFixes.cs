using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class FinalP5JunctionsAndFixes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmailTemplateCategories",
                columns: table => new
                {
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailTemplateCategories", x => new { x.TemplateId, x.CategoryId });
                    table.ForeignKey(
                        name: "FK_EmailTemplateCategories_EmailTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "EmailTemplates",
                        principalColumn: "TemplateId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmailTemplateCategories_ProductCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "ProductCategories",
                        principalColumn: "CategoryId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RestockStatuses",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestockStatuses", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "RiskReasons",
                columns: table => new
                {
                    ReasonId = table.Column<byte>(type: "tinyint", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Label = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RiskReasons", x => x.ReasonId);
                });

            migrationBuilder.CreateTable(
                name: "Suppliers",
                columns: table => new
                {
                    SupplierId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplierCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SupplierName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ContactPerson = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ContactNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    EmailAddress = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Suppliers", x => x.SupplierId);
                });

            migrationBuilder.CreateTable(
                name: "RetentionActionReasons",
                columns: table => new
                {
                    ActionId = table.Column<int>(type: "int", nullable: false),
                    ReasonId = table.Column<byte>(type: "tinyint", nullable: false),
                    ObservedSummary = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetentionActionReasons", x => new { x.ActionId, x.ReasonId });
                    table.ForeignKey(
                        name: "FK_RetentionActionReasons_RetentionActions_ActionId",
                        column: x => x.ActionId,
                        principalTable: "RetentionActions",
                        principalColumn: "ActionId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RetentionActionReasons_RiskReasons_ReasonId",
                        column: x => x.ReasonId,
                        principalTable: "RiskReasons",
                        principalColumn: "ReasonId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductSuppliers",
                columns: table => new
                {
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    SupplierId = table.Column<int>(type: "int", nullable: false),
                    IsPreferred = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SupplierProductCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    LastCost = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductSuppliers", x => new { x.ProductId, x.SupplierId });
                    table.CheckConstraint("CK_ProductSuppliers_LastCost", "[LastCost] IS NULL OR [LastCost] >= 0");
                    table.ForeignKey(
                        name: "FK_ProductSuppliers_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "ProductId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductSuppliers_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "Suppliers",
                        principalColumn: "SupplierId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "RestockStatuses",
                columns: new[] { "Code", "DisplayName", "SortOrder" },
                values: new object[,]
                {
                    { "Cancelled", "Cancelled", (short)3 },
                    { "On order", "On order", (short)1 },
                    { "Received", "Received", (short)2 }
                });

            migrationBuilder.InsertData(
                table: "RiskReasons",
                columns: new[] { "ReasonId", "Category", "Code", "IsActive", "Label", "SortOrder" },
                values: new object[,]
                {
                    { (byte)1, "Recency", "OVERDUE_CYCLE", true, "Overdue on purchase cycle", (short)1 },
                    { (byte)2, "Recency", "LOST_CYCLE", true, "Past lost recency threshold", (short)2 },
                    { (byte)3, "Service", "OPEN_COMPLAINT_PAST_LIMIT", true, "Open complaint past time limit", (short)3 },
                    { (byte)4, "Sentiment", "LOW_RECENT_RATING", true, "Low recent feedback rating", (short)4 },
                    { (byte)5, "Custom", "RULE_CUSTOM", true, "Custom store retention rule", (short)5 }
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Users_Role",
                table: "Users",
                sql: "[Role] IN (N'AdminClient', N'Manager', N'Staff')");

            migrationBuilder.CreateIndex(
                name: "IX_RestockRequests_Status",
                table: "RestockRequests",
                column: "Status");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Customers_EmailOptInSource",
                table: "Customers",
                sql: "[EmailOptInSource] IS NULL OR [EmailOptInSource] IN (N'Counter', N'Edit')");

            migrationBuilder.CreateIndex(
                name: "IX_EmailTemplateCategories_CategoryId",
                table: "EmailTemplateCategories",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductSuppliers_SupplierId",
                table: "ProductSuppliers",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActionReasons_ReasonId",
                table: "RetentionActionReasons",
                column: "ReasonId");

            migrationBuilder.CreateIndex(
                name: "UQ_RiskReasons_Code",
                table: "RiskReasons",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_SupplierName",
                table: "Suppliers",
                column: "SupplierName");

            migrationBuilder.CreateIndex(
                name: "UQ_Suppliers_SupplierCode",
                table: "Suppliers",
                column: "SupplierCode",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_RestockRequests_RestockStatuses_Status",
                table: "RestockRequests",
                column: "Status",
                principalTable: "RestockStatuses",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            // A) P3-01: Rename any system-generated default constraints (including RestockRequests.RequestedAt and new P5 tables) to deterministic DF_<Table>_<Column>
            migrationBuilder.Sql(@"
DECLARE @tbl nvarchar(128), @col nvarchar(128), @old nvarchar(128), @new nvarchar(256), @fullOld nvarchar(300);
DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
    SELECT OBJECT_NAME(dc.parent_object_id), c.name, dc.name
    FROM sys.default_constraints dc
    JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
    WHERE dc.is_system_named = 1 AND dc.is_ms_shipped = 0;
OPEN cur;
FETCH NEXT FROM cur INTO @tbl, @col, @old;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @new = N'DF_' + @tbl + N'_' + @col;
    SET @fullOld = N'dbo.' + QUOTENAME(@old);
    IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = @new)
        EXEC sp_rename @fullOld, @new, N'OBJECT';
    FETCH NEXT FROM cur INTO @tbl, @col, @old;
END;
CLOSE cur; DEALLOCATE cur;
");

            // B) N1 Backfill: parse existing RetentionActions.RiskReasons (' · '-delimited text) into RetentionActionReasons
            migrationBuilder.Sql(@"
;WITH parsed AS (
    SELECT
        a.ActionId,
        CAST(CASE
            WHEN LTRIM(RTRIM(s.value)) LIKE N'No purchase in %' THEN 1
            WHEN LTRIM(RTRIM(s.value)) LIKE N'Complaint open %' THEN 3
            WHEN LTRIM(RTRIM(s.value)) LIKE N'Last %rating%' THEN 4
            ELSE 5
        END AS tinyint) AS ReasonId,
        LEFT(LTRIM(RTRIM(s.value)), 200) AS ObservedSummary
    FROM dbo.RetentionActions a
    CROSS APPLY STRING_SPLIT(a.RiskReasons, N'·') s
    WHERE a.RiskReasons IS NOT NULL AND LEN(LTRIM(RTRIM(s.value))) > 0
),
dedup AS (
    SELECT ActionId, ReasonId, MAX(ObservedSummary) AS ObservedSummary
    FROM parsed
    GROUP BY ActionId, ReasonId
)
INSERT INTO dbo.RetentionActionReasons (ActionId, ReasonId, ObservedSummary)
SELECT d.ActionId, d.ReasonId, d.ObservedSummary
FROM dedup d
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.RetentionActionReasons x
    WHERE x.ActionId = d.ActionId AND x.ReasonId = d.ReasonId
);
");

            // C) N2 Backfill: link existing email templates to relevant product/service categories
            migrationBuilder.Sql(@"
INSERT INTO dbo.EmailTemplateCategories (TemplateId, CategoryId)
SELECT t.TemplateId, c.CategoryId
FROM dbo.EmailTemplates t
CROSS JOIN dbo.ProductCategories c
WHERE c.IsActive = 1
  AND (
      (t.Name LIKE N'%Checkup%' AND c.Name IN (N'Cameras', N'Lenses', N'Sensor cleaning', N'Camera repair'))
      OR (t.Name NOT LIKE N'%Checkup%' AND c.Kind = N'Product' AND c.Name IN (N'Cameras', N'Lenses', N'Accessories'))
  )
  AND NOT EXISTS (
      SELECT 1 FROM dbo.EmailTemplateCategories etc
      WHERE etc.TemplateId = t.TemplateId AND etc.CategoryId = c.CategoryId
  );
");

            // D) N3 (D1=B) Seed camera-store suppliers and M:N ProductSuppliers mappings
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM dbo.Suppliers WHERE SupplierCode = N'SUP-CANON')
    INSERT INTO dbo.Suppliers (SupplierCode, SupplierName, ContactPerson, ContactNumber, EmailAddress, IsActive)
    VALUES (N'SUP-CANON', N'Canon Imaging Distribution PH', N'Marco Reyes', N'09171001001', N'orders@canon-dist.example.com', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Suppliers WHERE SupplierCode = N'SUP-SONY')
    INSERT INTO dbo.Suppliers (SupplierCode, SupplierName, ContactPerson, ContactNumber, EmailAddress, IsActive)
    VALUES (N'SUP-SONY', N'Sony Alpha Supply Cebu', N'Clarisse Lim', N'09171001002', N'orders@sony-supply.example.com', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Suppliers WHERE SupplierCode = N'SUP-OPTICS')
    INSERT INTO dbo.Suppliers (SupplierCode, SupplierName, ContactPerson, ContactNumber, EmailAddress, IsActive)
    VALUES (N'SUP-OPTICS', N'Pacific Optics & Multi-Brand Wholesale', N'Paolo Santos', N'09171001003', N'trade@pacificoptics.example.com', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Suppliers WHERE SupplierCode = N'SUP-GEAR')
    INSERT INTO dbo.Suppliers (SupplierCode, SupplierName, ContactPerson, ContactNumber, EmailAddress, IsActive)
    VALUES (N'SUP-GEAR', N'ProGear Studio & Accessories Corp.', N'Hannah Uy', N'09171001004', N'sales@progear.example.com', 1);

DECLARE @SupCanon int = (SELECT SupplierId FROM dbo.Suppliers WHERE SupplierCode = N'SUP-CANON');
DECLARE @SupSony int = (SELECT SupplierId FROM dbo.Suppliers WHERE SupplierCode = N'SUP-SONY');
DECLARE @SupOptics int = (SELECT SupplierId FROM dbo.Suppliers WHERE SupplierCode = N'SUP-OPTICS');
DECLARE @SupGear int = (SELECT SupplierId FROM dbo.Suppliers WHERE SupplierCode = N'SUP-GEAR');

-- Primary (preferred) supplier per stocked product
INSERT INTO dbo.ProductSuppliers (ProductId, SupplierId, IsPreferred, SupplierProductCode, LastCost)
SELECT
    p.ProductId,
    CASE
        WHEN p.ProductName LIKE N'Canon%' THEN @SupCanon
        WHEN p.ProductName LIKE N'Sony%' THEN @SupSony
        WHEN c.Name IN (N'Cameras', N'Lenses') THEN @SupOptics
        ELSE @SupGear
    END AS SupplierId,
    1 AS IsPreferred,
    LEFT(N'SP-' + p.ProductCode, 40) AS SupplierProductCode,
    CASE WHEN p.UnitPrice IS NOT NULL THEN ROUND(p.UnitPrice * 0.72, 2) ELSE NULL END AS LastCost
FROM dbo.Products p
JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
WHERE c.Kind = N'Product'
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductSuppliers ps WHERE ps.ProductId = p.ProductId);

-- Secondary wholesale supplier for Canon/Sony cameras & lenses so Products <-> Suppliers is genuinely M:N
INSERT INTO dbo.ProductSuppliers (ProductId, SupplierId, IsPreferred, SupplierProductCode, LastCost)
SELECT
    p.ProductId,
    @SupOptics AS SupplierId,
    0 AS IsPreferred,
    LEFT(N'PO-' + p.ProductCode, 40) AS SupplierProductCode,
    CASE WHEN p.UnitPrice IS NOT NULL THEN ROUND(p.UnitPrice * 0.75, 2) ELSE NULL END AS LastCost
FROM dbo.Products p
JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
WHERE c.Kind = N'Product'
  AND c.Name IN (N'Cameras', N'Lenses')
  AND (p.ProductName LIKE N'Canon%' OR p.ProductName LIKE N'Sony%')
  AND NOT EXISTS (
      SELECT 1 FROM dbo.ProductSuppliers ps
      WHERE ps.ProductId = p.ProductId AND ps.SupplierId = @SupOptics
  );
");

            // E) N5 (P3-05): Harden all 4 stored procedures with SET NOCOUNT ON, SET XACT_ABORT ON, and explicit TRY/CATCH + ROLLBACK + THROW
            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.usp_AddToStock
    @ProductId int, @BranchId int, @Quantity int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @TranStarted bit = 0;
    BEGIN TRY
        IF @@TRANCOUNT = 0
        BEGIN
            BEGIN TRANSACTION;
            SET @TranStarted = 1;
        END;
        DECLARE @At datetime2 = DATEADD(HOUR, 8, SYSUTCDATETIME());
        UPDATE dbo.Inventories WITH (UPDLOCK, HOLDLOCK)
        SET QuantityOnHand += @Quantity, LastUpdatedAt = @At
        WHERE ProductId = @ProductId AND BranchId = @BranchId;
        IF @@ROWCOUNT = 0
            INSERT INTO dbo.Inventories (ProductId, BranchId, QuantityOnHand, LastUpdatedAt)
            VALUES (@ProductId, @BranchId, @Quantity, @At);
        IF @TranStarted = 1
            COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @TranStarted = 1 AND @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.usp_SetStockCount
    @ProductId int, @BranchId int, @QtyOnHand int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @QtyOnHand < 0
        THROW 50012, N'A stock count cannot be negative.', 1;
    DECLARE @At datetime2 = DATEADD(HOUR, 8, SYSUTCDATETIME());
    BEGIN TRY
        BEGIN TRANSACTION;
        UPDATE dbo.Inventories WITH (UPDLOCK, HOLDLOCK)
        SET QuantityOnHand = @QtyOnHand, LastUpdatedAt = @At
        WHERE ProductId = @ProductId AND BranchId = @BranchId;
        IF @@ROWCOUNT = 0
            INSERT INTO dbo.Inventories (ProductId, BranchId, QuantityOnHand, LastUpdatedAt)
            VALUES (@ProductId, @BranchId, @QtyOnHand, @At);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;

    SELECT q.InquiryId, q.CustomerId, c.CustomerName, c.ContactNumber, c.EmailAddress, q.Subject, q.CreatedAt, q.WaitlistStatus
    FROM dbo.Inquiries q
    JOIN dbo.Customers c ON c.CustomerId = q.CustomerId
    WHERE @QtyOnHand > 0 AND q.ProductId = @ProductId AND q.BranchId = @BranchId
      AND q.WaitlistStatus IN (N'Waiting', N'Contacted')
    ORDER BY q.CreatedAt;
END;
");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.usp_RecordPurchase
    @BranchId int, @CustomerId int, @ReceiptNo nvarchar(30), @ProductId int,
    @Quantity smallint, @Amount decimal(12,2), @PaymentMethod nvarchar(15), @PurchaseDate date,
    @CreatedBy nvarchar(450), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, DATEADD(HOUR, 8, SYSUTCDATETIME()));
    DECLARE @PurchaseId int, @WaitlistClosed int;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @ItemName nvarchar(100), @CategoryId int;
        SELECT @ItemName = LEFT(ProductName, 100), @CategoryId = CategoryId FROM dbo.Products WHERE ProductId = @ProductId;
        IF @CategoryId IS NULL
            THROW 50013, N'This item has no category.', 1;

        UPDATE dbo.Inventories
        SET QuantityOnHand -= @Quantity, LastUpdatedAt = @At
        WHERE ProductId = @ProductId AND BranchId = @BranchId AND QuantityOnHand >= @Quantity;
        IF @@ROWCOUNT = 0
            THROW 50010, N'Not enough stock for this item at this branch.', 1;

        DECLARE @ReceiptId int;
        SELECT @ReceiptId = ReceiptId FROM dbo.Receipts WHERE ReceiptNo = @ReceiptNo;
        IF @ReceiptId IS NULL
        BEGIN
            INSERT INTO dbo.Receipts (BranchId, CustomerId, ReceiptNo, PurchaseDate, PaymentMethod, CreatedAt, CreatedBy)
            VALUES (@BranchId, @CustomerId, @ReceiptNo, @PurchaseDate, @PaymentMethod, @At, @CreatedBy);
            SET @ReceiptId = SCOPE_IDENTITY();
        END;

        INSERT INTO dbo.Purchases (ReceiptId, ProductId, ItemName, CategoryId, Quantity, Amount, IsVoided, CreatedAt)
        VALUES (@ReceiptId, @ProductId, @ItemName, @CategoryId, @Quantity, @Amount, 0, @At);
        SET @PurchaseId = SCOPE_IDENTITY();

        UPDATE dbo.Inquiries
        SET WaitlistStatus = N'Sold', WaitlistUpdatedAt = @At, Status = N'Converted',
            ConvertedReceiptId = @ReceiptId
        WHERE CustomerId = @CustomerId AND ProductId = @ProductId AND WaitlistStatus IN (N'Waiting', N'Contacted');
        SET @WaitlistClosed = @@ROWCOUNT;

        COMMIT TRANSACTION;
        SELECT @PurchaseId AS PurchaseId, @WaitlistClosed AS WaitlistClosed;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.usp_VoidPurchase
    @PurchaseId int, @VoidReason nvarchar(200), @VoidedBy nvarchar(450), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, DATEADD(HOUR, 8, SYSUTCDATETIME()));
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @ProductId int, @BranchId int, @Quantity smallint, @ReceiptId int;
        UPDATE dbo.Purchases
        SET IsVoided = 1, VoidReason = @VoidReason, VoidedAt = @At, VoidedBy = @VoidedBy,
            @ProductId = ProductId, @Quantity = Quantity, @ReceiptId = ReceiptId
        WHERE PurchaseId = @PurchaseId AND IsVoided = 0;
        IF @@ROWCOUNT = 0
            THROW 50011, N'This purchase does not exist or is already voided.', 1;

        SELECT @BranchId = BranchId FROM dbo.Receipts WHERE ReceiptId = @ReceiptId;
        IF @ProductId IS NOT NULL AND NOT EXISTS (
            SELECT 1 FROM dbo.Products p JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
            WHERE p.ProductId = @ProductId AND c.Kind = N'Service')
            EXEC dbo.usp_AddToStock @ProductId, @BranchId, @Quantity;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
");

            // F) D5=A (P3-11): Add MS_Description extended properties so SSMS Table Designer & Database Diagrams document every table
            migrationBuilder.Sql(@"
DECLARE @desc TABLE (Tbl nvarchar(128) NOT NULL, Col nvarchar(128) NULL, Txt nvarchar(400) NOT NULL);
INSERT INTO @desc (Tbl, Col, Txt) VALUES
(N'Branches', NULL, N'Store branch locations (UC-08). BranchId=1 is always Main Branch.'),
(N'Users', NULL, N'Synchronized tenant staff directory (FK target for all staff audit columns; isolated from MasterCrm).'),
(N'Customers', NULL, N'Customer profiles, contact numbers, RA 10173 promo-email consent, and opt-out tokens (UC-02).'),
(N'CustomFields', NULL, N'Admin-configured custom customer profile fields (UC-11).'),
(N'CustomFieldOptions', NULL, N'Normalized 1NF options for Choice-type custom fields (UC-11).'),
(N'CustomerFieldValues', NULL, N'Many-to-many EAV junction storing each customer''s value per custom field (UC-02/UC-11).'),
(N'ProductCategories', NULL, N'Store-defined product and service categories (UC-11).'),
(N'Products', NULL, N'Camera gear, lenses, accessories, and counter services catalog (UC-12).'),
(N'Suppliers', NULL, N'Camera gear and accessory suppliers/distributors (Note 1, Decision D1=B).'),
(N'ProductSuppliers', NULL, N'Many-to-many junction linking catalog products to suppliers with preferred flag and last cost (Note 1).'),
(N'ProductSuppliers', N'IsPreferred', N'1 if this supplier is the preferred reorder source for the product.'),
(N'ProductSuppliers', N'LastCost', N'Most recent wholesale purchase cost in PHP (decimal 12,2).'),
(N'Inventories', NULL, N'Per-branch stocked quantity on hand (UC-12).'),
(N'StockCountLogs', NULL, N'Audit trail of physical stock count adjustments per product and branch (UC-12).'),
(N'RestockRequests', NULL, N'Pending, received, or cancelled supplier restock requests per item and branch (UC-12).'),
(N'Receipts', NULL, N'Counter sale transaction headers normalized in 2NF/3NF from Purchases (UC-04).'),
(N'Purchases', NULL, N'Associative receipt line items linking Receipts to Products/Categories with per-line voiding (UC-04).'),
(N'Inquiries', NULL, N'Customer product/service inquiries and out-of-stock waitlist entries (UC-03/UC-12).'),
(N'InquiryStatusChanges', NULL, N'Immutable status/waitlist transition audit log for Inquiries (UC-03).'),
(N'ComplaintTypes', NULL, N'Store-defined complaint categories (UC-11).'),
(N'Complaints', NULL, N'Customer complaints with priority, SLA tracking, and optional receipt link (UC-03).'),
(N'ComplaintStatusChanges', NULL, N'Immutable status transition audit log for Complaints (UC-03).'),
(N'Feedback', NULL, N'Customer 1-5 star ratings and comments (UC-03).'),
(N'RetentionActionTypes', NULL, N'Store-defined retention actions (e.g., Maintenance voucher, Email offer) (UC-07/UC-11).'),
(N'RetentionActions', NULL, N'Manager-logged retention actions justified by a BI insight source (UC-07).'),
(N'RiskReasons', NULL, N'Canonical lookup of risk reasons normalized out of RetentionActions.RiskReasons (Note 1).'),
(N'RetentionActionReasons', NULL, N'Many-to-many junction linking each retention action to the structured risk reasons that triggered it (Note 1).'),
(N'RetentionActionReasons', N'ObservedSummary', N'Point-in-time human-readable reading captured when the action was logged.'),
(N'EmailTemplates', NULL, N'Reusable promotional and retention email templates (UC-07/UC-11).'),
(N'EmailTemplateCategories', NULL, N'Many-to-many junction linking email templates to the product categories they promote (Note 1 & Note 6).'),
(N'EmailTemplateBlocks', NULL, N'Structured rich-email layout blocks (header image, heading, text, image, CTA button, divider).'),
(N'EmailImages', NULL, N'Uploaded PNG/JPEG images referenced by EmailTemplateBlocks.'),
(N'EmailSends', NULL, N'Immutable audit log of retention email sends linked 1:1 to Email Offer RetentionActions (UC-07).'),
(N'GmailConnections', NULL, N'Single-row encrypted Gmail OAuth refresh token state (AES-256-GCM v1:).'),
(N'TenantSettings', NULL, N'Single-row store operational, relative-recency risk, and email throttling thresholds (UC-11).'),
(N'Conversations', NULL, N'Internal staff messaging channels: branch team chats and direct messages.'),
(N'ConversationMembers', NULL, N'Many-to-many junction assigning staff users to conversations with read markers.'),
(N'StaffMessages', NULL, N'Internal staff chat messages with optional CRM record links.'),
(N'MessageMentions', NULL, N'Many-to-many junction tracking @mentioned staff users per message.'),
(N'Notifications', NULL, N'In-app alerts for mentions, assigned actions, overdue complaints, and stock events.'),
(N'CategoryKinds', NULL, N'Lookup: Product vs Service category kinds.'),
(N'ComplaintPriorities', NULL, N'Lookup: Low, Medium, High complaint priorities.'),
(N'ComplaintStatuses', NULL, N'Lookup: Open, In Progress, Resolved complaint statuses.'),
(N'ConversationKinds', NULL, N'Lookup: Branch team vs Direct staff conversation kinds.'),
(N'CustomFieldTypes', NULL, N'Lookup: Text, Number, Date, Choice custom field types.'),
(N'EmailBlockTypes', NULL, N'Lookup: Rich email template block types.'),
(N'EmailSendStatuses', NULL, N'Lookup: Sending, Sent, Failed email send states.'),
(N'GmailConnectionStatuses', NULL, N'Lookup: Connected vs Expired Gmail OAuth states.'),
(N'InquiryChannels', NULL, N'Lookup: Walk-in, Phone, Chat, Email inquiry channels.'),
(N'InquiryStatuses', NULL, N'Lookup: Open, Waiting for Stock, Converted, Closed inquiry statuses.'),
(N'InsightSources', NULL, N'Lookup: The 7 BI KPIs and 6 BI graphs that justify retention actions.'),
(N'NotificationKinds', NULL, N'Lookup: In-app staff notification kinds.'),
(N'PaymentMethods', NULL, N'Lookup: Cash, Card, E-Wallet, Bank Transfer payment methods.'),
(N'RestockStatuses', NULL, N'Lookup: On order, Received, Cancelled restock request statuses.'),
(N'RetentionStatuses', NULL, N'Lookup: Pending, Retained, No response, Lost retention action outcomes.'),
(N'WaitlistStatuses', NULL, N'Lookup: Waiting, Contacted, Sold, Not interested waitlist states.');

DECLARE @t nvarchar(128), @c nvarchar(128), @v nvarchar(400);
DECLARE dcur CURSOR LOCAL FAST_FORWARD FOR SELECT Tbl, Col, Txt FROM @desc;
OPEN dcur;
FETCH NEXT FROM dcur INTO @t, @c, @v;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF @c IS NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 1 AND major_id = OBJECT_ID(N'dbo.' + @t) AND minor_id = 0 AND name = N'MS_Description')
            EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
        ELSE
            EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
    END
    ELSE
    BEGIN
        IF EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 1 AND major_id = OBJECT_ID(N'dbo.' + @t) AND minor_id = COLUMNPROPERTY(OBJECT_ID(N'dbo.' + @t), @c, 'ColumnId') AND name = N'MS_Description')
            EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t, @level2type=N'COLUMN', @level2name=@c;
        ELSE
            EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t, @level2type=N'COLUMN', @level2name=@c;
    END;
    FETCH NEXT FROM dcur INTO @t, @c, @v;
END;
CLOSE dcur; DEALLOCATE dcur;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RestockRequests_RestockStatuses_Status",
                table: "RestockRequests");

            migrationBuilder.DropTable(
                name: "EmailTemplateCategories");

            migrationBuilder.DropTable(
                name: "ProductSuppliers");

            migrationBuilder.DropTable(
                name: "RestockStatuses");

            migrationBuilder.DropTable(
                name: "RetentionActionReasons");

            migrationBuilder.DropTable(
                name: "Suppliers");

            migrationBuilder.DropTable(
                name: "RiskReasons");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Users_Role",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_RestockRequests_Status",
                table: "RestockRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Customers_EmailOptInSource",
                table: "Customers");
        }
    }
}
