BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM dbo.Purchases WHERE ReceiptId IS NULL)
    THROW 51102, N'R7 contract aborted: Purchases.ReceiptId contains NULL rows.', 1;
IF EXISTS (SELECT 1 FROM dbo.Inventories WHERE QuantityOnHand <> FLOOR(QuantityOnHand))
    THROW 51103, N'R7 contract aborted: Inventories.QuantityOnHand contains fractional quantities.', 1;

ALTER TABLE [Purchases] DROP CONSTRAINT [FK_Purchases_Branches_BranchId];

ALTER TABLE [Purchases] DROP CONSTRAINT [FK_Purchases_Customers_CustomerId];

ALTER TABLE [Purchases] DROP CONSTRAINT [FK_Purchases_PaymentMethods_PaymentMethod];

ALTER TABLE [Purchases] DROP CONSTRAINT [FK_Purchases_Users_CreatedBy];

DROP TABLE [StatusChanges];

ALTER TABLE [RetentionActions] DROP CONSTRAINT [CK_RetentionActions_Status];

DROP INDEX [IX_Purchases_BranchId] ON [Purchases];

DROP INDEX [IX_Purchases_CreatedBy] ON [Purchases];

DROP INDEX [IX_Purchases_CustomerId_IsVoided] ON [Purchases];

DROP INDEX [IX_Purchases_PaymentMethod] ON [Purchases];

DROP INDEX [IX_Purchases_PurchaseDate] ON [Purchases];

DROP INDEX [IX_Purchases_ReceiptNo] ON [Purchases];

ALTER TABLE [Purchases] DROP CONSTRAINT [CK_Purchases_Payment];

ALTER TABLE [ProductCategories] DROP CONSTRAINT [CK_ProductCategories_Kind];

ALTER TABLE [Inquiries] DROP CONSTRAINT [CK_Inquiries_Channel];

ALTER TABLE [Inquiries] DROP CONSTRAINT [CK_Inquiries_Status];

ALTER TABLE [Inquiries] DROP CONSTRAINT [CK_Inquiries_WaitlistStatus];

ALTER TABLE [GmailConnections] DROP CONSTRAINT [CK_GmailConnections_Status];

ALTER TABLE [EmailSends] DROP CONSTRAINT [CK_EmailSends_Status];

ALTER TABLE [CustomFields] DROP CONSTRAINT [CK_CustomFields_Choices];

ALTER TABLE [CustomFields] DROP CONSTRAINT [CK_CustomFields_Type];

ALTER TABLE [Complaints] DROP CONSTRAINT [CK_Complaints_Priority];

ALTER TABLE [Complaints] DROP CONSTRAINT [CK_Complaints_Status];

DECLARE @var nvarchar(max);
SELECT @var = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[StockCountLogs]') AND [c].[name] = N'CountedByName');
IF @var IS NOT NULL EXEC(N'ALTER TABLE [StockCountLogs] DROP CONSTRAINT ' + @var + ';');
ALTER TABLE [StockCountLogs] DROP COLUMN [CountedByName];

DECLARE @var1 nvarchar(max);
SELECT @var1 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[StockCountLogs]') AND [c].[name] = N'IsSynced');
IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [StockCountLogs] DROP CONSTRAINT ' + @var1 + ';');
ALTER TABLE [StockCountLogs] DROP COLUMN [IsSynced];

DECLARE @var2 nvarchar(max);
SELECT @var2 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RetentionActions]') AND [c].[name] = N'AssignedToName');
IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [RetentionActions] DROP CONSTRAINT ' + @var2 + ';');
ALTER TABLE [RetentionActions] DROP COLUMN [AssignedToName];

DECLARE @var3 nvarchar(max);
SELECT @var3 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RetentionActions]') AND [c].[name] = N'CreatedByName');
IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [RetentionActions] DROP CONSTRAINT ' + @var3 + ';');
ALTER TABLE [RetentionActions] DROP COLUMN [CreatedByName];

DECLARE @var4 nvarchar(max);
SELECT @var4 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RetentionActions]') AND [c].[name] = N'IsSynced');
IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [RetentionActions] DROP CONSTRAINT ' + @var4 + ';');
ALTER TABLE [RetentionActions] DROP COLUMN [IsSynced];

DECLARE @var5 nvarchar(max);
SELECT @var5 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RetentionActions]') AND [c].[name] = N'OutcomeByName');
IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [RetentionActions] DROP CONSTRAINT ' + @var5 + ';');
ALTER TABLE [RetentionActions] DROP COLUMN [OutcomeByName];

DECLARE @var6 nvarchar(max);
SELECT @var6 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'BranchId');
IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var6 + ';');
ALTER TABLE [Purchases] DROP COLUMN [BranchId];

DECLARE @var7 nvarchar(max);
SELECT @var7 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'CreatedBy');
IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var7 + ';');
ALTER TABLE [Purchases] DROP COLUMN [CreatedBy];

DECLARE @var8 nvarchar(max);
SELECT @var8 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'CreatedByName');
IF @var8 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var8 + ';');
ALTER TABLE [Purchases] DROP COLUMN [CreatedByName];

DECLARE @var9 nvarchar(max);
SELECT @var9 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'CustomerId');
IF @var9 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var9 + ';');
ALTER TABLE [Purchases] DROP COLUMN [CustomerId];

DECLARE @var10 nvarchar(max);
SELECT @var10 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'IsSynced');
IF @var10 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var10 + ';');
ALTER TABLE [Purchases] DROP COLUMN [IsSynced];

DECLARE @var11 nvarchar(max);
SELECT @var11 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'PaymentMethod');
IF @var11 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var11 + ';');
ALTER TABLE [Purchases] DROP COLUMN [PaymentMethod];

DECLARE @var12 nvarchar(max);
SELECT @var12 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'PurchaseDate');
IF @var12 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var12 + ';');
ALTER TABLE [Purchases] DROP COLUMN [PurchaseDate];

DECLARE @var13 nvarchar(max);
SELECT @var13 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'ReceiptNo');
IF @var13 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var13 + ';');
ALTER TABLE [Purchases] DROP COLUMN [ReceiptNo];

DECLARE @var14 nvarchar(max);
SELECT @var14 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventories]') AND [c].[name] = N'ReorderLevel');
IF @var14 IS NOT NULL EXEC(N'ALTER TABLE [Inventories] DROP CONSTRAINT ' + @var14 + ';');
ALTER TABLE [Inventories] DROP COLUMN [ReorderLevel];

DECLARE @var15 nvarchar(max);
SELECT @var15 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inquiries]') AND [c].[name] = N'ConvertedReceiptNo');
IF @var15 IS NOT NULL EXEC(N'ALTER TABLE [Inquiries] DROP CONSTRAINT ' + @var15 + ';');
ALTER TABLE [Inquiries] DROP COLUMN [ConvertedReceiptNo];

DECLARE @var16 nvarchar(max);
SELECT @var16 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inquiries]') AND [c].[name] = N'CreatedByName');
IF @var16 IS NOT NULL EXEC(N'ALTER TABLE [Inquiries] DROP CONSTRAINT ' + @var16 + ';');
ALTER TABLE [Inquiries] DROP COLUMN [CreatedByName];

DECLARE @var17 nvarchar(max);
SELECT @var17 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inquiries]') AND [c].[name] = N'IsSynced');
IF @var17 IS NOT NULL EXEC(N'ALTER TABLE [Inquiries] DROP CONSTRAINT ' + @var17 + ';');
ALTER TABLE [Inquiries] DROP COLUMN [IsSynced];

DECLARE @var18 nvarchar(max);
SELECT @var18 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[GmailConnections]') AND [c].[name] = N'ConnectedByName');
IF @var18 IS NOT NULL EXEC(N'ALTER TABLE [GmailConnections] DROP CONSTRAINT ' + @var18 + ';');
ALTER TABLE [GmailConnections] DROP COLUMN [ConnectedByName];

DECLARE @var19 nvarchar(max);
SELECT @var19 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Feedback]') AND [c].[name] = N'CreatedByName');
IF @var19 IS NOT NULL EXEC(N'ALTER TABLE [Feedback] DROP CONSTRAINT ' + @var19 + ';');
ALTER TABLE [Feedback] DROP COLUMN [CreatedByName];

DECLARE @var20 nvarchar(max);
SELECT @var20 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Feedback]') AND [c].[name] = N'IsSynced');
IF @var20 IS NOT NULL EXEC(N'ALTER TABLE [Feedback] DROP CONSTRAINT ' + @var20 + ';');
ALTER TABLE [Feedback] DROP COLUMN [IsSynced];

DECLARE @var21 nvarchar(max);
SELECT @var21 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[EmailSends]') AND [c].[name] = N'SentByName');
IF @var21 IS NOT NULL EXEC(N'ALTER TABLE [EmailSends] DROP CONSTRAINT ' + @var21 + ';');
ALTER TABLE [EmailSends] DROP COLUMN [SentByName];

DECLARE @var22 nvarchar(max);
SELECT @var22 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CustomFields]') AND [c].[name] = N'Choices');
IF @var22 IS NOT NULL EXEC(N'ALTER TABLE [CustomFields] DROP CONSTRAINT ' + @var22 + ';');
ALTER TABLE [CustomFields] DROP COLUMN [Choices];

DECLARE @var23 nvarchar(max);
SELECT @var23 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Customers]') AND [c].[name] = N'EmailOptInBy');
IF @var23 IS NOT NULL EXEC(N'ALTER TABLE [Customers] DROP CONSTRAINT ' + @var23 + ';');
ALTER TABLE [Customers] DROP COLUMN [EmailOptInBy];

DECLARE @var24 nvarchar(max);
SELECT @var24 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Customers]') AND [c].[name] = N'IsSynced');
IF @var24 IS NOT NULL EXEC(N'ALTER TABLE [Customers] DROP CONSTRAINT ' + @var24 + ';');
ALTER TABLE [Customers] DROP COLUMN [IsSynced];

DECLARE @var25 nvarchar(max);
SELECT @var25 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CustomerFieldValues]') AND [c].[name] = N'IsSynced');
IF @var25 IS NOT NULL EXEC(N'ALTER TABLE [CustomerFieldValues] DROP CONSTRAINT ' + @var25 + ';');
ALTER TABLE [CustomerFieldValues] DROP COLUMN [IsSynced];

DECLARE @var26 nvarchar(max);
SELECT @var26 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Complaints]') AND [c].[name] = N'CreatedByName');
IF @var26 IS NOT NULL EXEC(N'ALTER TABLE [Complaints] DROP CONSTRAINT ' + @var26 + ';');
ALTER TABLE [Complaints] DROP COLUMN [CreatedByName];

DECLARE @var27 nvarchar(max);
SELECT @var27 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Complaints]') AND [c].[name] = N'IsSynced');
IF @var27 IS NOT NULL EXEC(N'ALTER TABLE [Complaints] DROP CONSTRAINT ' + @var27 + ';');
ALTER TABLE [Complaints] DROP COLUMN [IsSynced];

DECLARE @var28 nvarchar(max);
SELECT @var28 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Complaints]') AND [c].[name] = N'ReceiptNo');
IF @var28 IS NOT NULL EXEC(N'ALTER TABLE [Complaints] DROP CONSTRAINT ' + @var28 + ';');
ALTER TABLE [Complaints] DROP COLUMN [ReceiptNo];

DECLARE @var29 nvarchar(max);
SELECT @var29 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Complaints]') AND [c].[name] = N'ResolvedByName');
IF @var29 IS NOT NULL EXEC(N'ALTER TABLE [Complaints] DROP CONSTRAINT ' + @var29 + ';');
ALTER TABLE [Complaints] DROP COLUMN [ResolvedByName];

ALTER TABLE [Purchases] DROP CONSTRAINT [FK_Purchases_Receipts_ReceiptId];

DROP INDEX [IX_Purchases_ReceiptId_IsVoided] ON [Purchases];

DECLARE @var30 nvarchar(max);
SELECT @var30 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'ReceiptId');
IF @var30 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var30 + ';');
ALTER TABLE [Purchases] ALTER COLUMN [ReceiptId] int NOT NULL;

CREATE INDEX [IX_Purchases_ReceiptId_IsVoided] ON [Purchases] ([ReceiptId], [IsVoided]) INCLUDE ([Amount]);

ALTER TABLE [Purchases] ADD CONSTRAINT [FK_Purchases_Receipts_ReceiptId] FOREIGN KEY ([ReceiptId]) REFERENCES [Receipts] ([ReceiptId]) ON DELETE NO ACTION;

ALTER TABLE [Inventories] DROP CONSTRAINT [CK_Inventories_Qty];

DECLARE @var31 nvarchar(max);
SELECT @var31 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventories]') AND [c].[name] = N'QuantityOnHand');
IF @var31 IS NOT NULL EXEC(N'ALTER TABLE [Inventories] DROP CONSTRAINT ' + @var31 + ';');
ALTER TABLE [Inventories] ALTER COLUMN [QuantityOnHand] int NOT NULL;

ALTER TABLE [Inventories] ADD CONSTRAINT [CK_Inventories_Qty] CHECK ([QuantityOnHand] >= 0);

EXEC(N'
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
END;');

EXEC(N'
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
        THROW 50013, N''This item has no category.'', 1;
    END;
    UPDATE dbo.Inventories
    SET QuantityOnHand -= @Quantity, LastUpdatedAt = @At
    WHERE ProductId = @ProductId AND BranchId = @BranchId AND QuantityOnHand >= @Quantity;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50010, N''Not enough stock for this item at this branch.'', 1;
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
    SET WaitlistStatus = N''Sold'', WaitlistUpdatedAt = @At, Status = N''Converted'',
        ConvertedReceiptId = @ReceiptId
    WHERE CustomerId = @CustomerId AND ProductId = @ProductId AND WaitlistStatus IN (N''Waiting'', N''Contacted'');
    DECLARE @WaitlistClosed int = @@ROWCOUNT;
    COMMIT;
    SELECT @PurchaseId AS PurchaseId, @WaitlistClosed AS WaitlistClosed;
END;');

EXEC(N'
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
        THROW 50011, N''This purchase does not exist or is already voided.'', 1;
    END;
    SELECT @BranchId = BranchId FROM dbo.Receipts WHERE ReceiptId = @ReceiptId;
    IF @ProductId IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM dbo.Products p JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
        WHERE p.ProductId = @ProductId AND c.Kind = N''Service'')
        EXEC dbo.usp_AddToStock @ProductId, @BranchId, @Quantity;
    COMMIT;
END;');

EXEC(N'
CREATE OR ALTER PROCEDURE dbo.usp_SetStockCount
    @ProductId int, @BranchId int, @QtyOnHand int
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    IF @QtyOnHand < 0
        THROW 50012, N''A stock count cannot be negative.'', 1;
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
      AND q.WaitlistStatus IN (N''Waiting'', N''Contacted'')
    ORDER BY q.CreatedAt;
END;');

EXEC(N'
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
    WHERE ProductId IS NOT NULL AND WaitlistStatus IN (N''Waiting'', N''Contacted'')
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
       CASE WHEN c.Kind = N''Service'' THEN N''Service''
            WHEN ISNULL(i.QuantityOnHand, 0) <= 0 THEN N''Out of stock''
            WHEN ISNULL(i.QuantityOnHand, 0) <= ISNULL(cfg.LowStockThreshold, 2) THEN N''Low stock''
            ELSE N''In stock'' END AS StockStatus,
       ISNULL(w.WaitingCount, 0) AS WaitingCount,
       i.LastUpdatedAt
FROM dbo.Products p
CROSS JOIN dbo.Branches b
LEFT JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
LEFT JOIN dbo.Inventories i ON i.ProductId = p.ProductId AND i.BranchId = b.BranchId
LEFT JOIN waitlists w ON w.ProductId = p.ProductId AND w.BranchId = b.BranchId
LEFT JOIN cfg ON 1 = 1
WHERE p.IsActive = 1 AND b.IsActive = 1;
');


DECLARE @renSql nvarchar(max) = N'';
SELECT @renSql += N'EXEC sp_rename N''dbo.' + QUOTENAME(dc.name) + N''', N''DF_' + t.name + N'_' + c.name + N''', N''OBJECT'';' + CHAR(10)
FROM sys.default_constraints dc
JOIN sys.tables t ON t.object_id = dc.parent_object_id
JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.name LIKE N'DF[_][_]%'
  AND t.name NOT LIKE N'[_][_]%';
IF LEN(@renSql) > 0 EXEC sp_executesql @renSql;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261212125810_TenantR7Contract', N'10.0.14');

COMMIT;
GO

