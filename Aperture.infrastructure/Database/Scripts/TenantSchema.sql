IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118211701_InitialTenantCrm'
)
BEGIN
    CREATE TABLE [Products] (
        [ProductId] int NOT NULL IDENTITY,
        [ProductCode] nvarchar(50) NOT NULL,
        [ProductName] nvarchar(200) NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Products] PRIMARY KEY ([ProductId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118211701_InitialTenantCrm'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Products_ProductCode] ON [Products] ([ProductCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118211701_InitialTenantCrm'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118211701_InitialTenantCrm', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118222428_AddCustomersToTenantCrm'
)
BEGIN
    CREATE TABLE [Customers] (
        [CustomerId] int NOT NULL IDENTITY,
        [CustomerCode] nvarchar(max) NOT NULL,
        [CustomerName] nvarchar(max) NOT NULL,
        [ContactNumber] nvarchar(max) NULL,
        [EmailAddress] nvarchar(max) NULL,
        [Address] nvarchar(max) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Customers] PRIMARY KEY ([CustomerId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118222428_AddCustomersToTenantCrm'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118222428_AddCustomersToTenantCrm', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118224452_AddSuppliersToTenantCrm'
)
BEGIN
    CREATE TABLE [Suppliers] (
        [SupplierId] int NOT NULL IDENTITY,
        [SupplierCode] nvarchar(max) NOT NULL,
        [SupplierName] nvarchar(max) NOT NULL,
        [ContactPerson] nvarchar(max) NULL,
        [ContactNumber] nvarchar(max) NULL,
        [EmailAddress] nvarchar(max) NULL,
        [Address] nvarchar(max) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Suppliers] PRIMARY KEY ([SupplierId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118224452_AddSuppliersToTenantCrm'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118224452_AddSuppliersToTenantCrm', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118225535_AddInventoriesToTenantCrm'
)
BEGIN
    CREATE TABLE [Inventories] (
        [InventoryId] int NOT NULL IDENTITY,
        [ProductId] int NOT NULL,
        [QuantityOnHand] decimal(18,2) NOT NULL,
        [ReorderLevel] decimal(18,2) NOT NULL,
        [LastUpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Inventories] PRIMARY KEY ([InventoryId]),
        CONSTRAINT [FK_Inventories_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([ProductId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118225535_AddInventoriesToTenantCrm'
)
BEGIN
    CREATE INDEX [IX_Inventories_ProductId] ON [Inventories] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118225535_AddInventoriesToTenantCrm'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118225535_AddInventoriesToTenantCrm', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001100_AddBranches'
)
BEGIN
    DROP INDEX [IX_Inventories_ProductId] ON [Inventories];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001100_AddBranches'
)
BEGIN
    ALTER TABLE [Inventories] ADD [BranchId] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001100_AddBranches'
)
BEGIN
    ALTER TABLE [Customers] ADD [BranchId] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001100_AddBranches'
)
BEGIN
    CREATE TABLE [Branches] (
        [BranchId] int NOT NULL IDENTITY,
        [BranchName] nvarchar(80) NOT NULL,
        [Address] nvarchar(200) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Branches] PRIMARY KEY ([BranchId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001100_AddBranches'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'BranchId', N'Address', N'BranchName', N'IsActive') AND [object_id] = OBJECT_ID(N'[Branches]'))
        SET IDENTITY_INSERT [Branches] ON;
    EXEC(N'INSERT INTO [Branches] ([BranchId], [Address], [BranchName], [IsActive])
    VALUES (1, NULL, N''Main Branch'', CAST(1 AS bit))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'BranchId', N'Address', N'BranchName', N'IsActive') AND [object_id] = OBJECT_ID(N'[Branches]'))
        SET IDENTITY_INSERT [Branches] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001100_AddBranches'
)
BEGIN
    CREATE INDEX [IX_Inventories_BranchId] ON [Inventories] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001100_AddBranches'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Inventories_ProductId_BranchId] ON [Inventories] ([ProductId], [BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001100_AddBranches'
)
BEGIN
    CREATE INDEX [IX_Customers_BranchId] ON [Customers] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001100_AddBranches'
)
BEGIN
    ALTER TABLE [Customers] ADD CONSTRAINT [FK_Customers_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001100_AddBranches'
)
BEGIN
    ALTER TABLE [Inventories] ADD CONSTRAINT [FK_Inventories_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001100_AddBranches'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119001100_AddBranches', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    ALTER TABLE [Products] ADD [CategoryId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE TABLE [ComplaintTypes] (
        [ComplaintTypeId] int NOT NULL IDENTITY,
        [Name] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_ComplaintTypes] PRIMARY KEY ([ComplaintTypeId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE TABLE [CustomFields] (
        [FieldId] int NOT NULL IDENTITY,
        [Label] nvarchar(60) NOT NULL,
        [FieldType] nvarchar(8) NOT NULL DEFAULT N'Text',
        [Choices] nvarchar(400) NULL,
        [SortOrder] smallint NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_CustomFields] PRIMARY KEY ([FieldId]),
        CONSTRAINT [CK_CustomFields_Choices] CHECK (([FieldType] = 'Choice' AND [Choices] IS NOT NULL) OR ([FieldType] <> 'Choice' AND [Choices] IS NULL)),
        CONSTRAINT [CK_CustomFields_Type] CHECK ([FieldType] IN ('Text', 'Number', 'Date', 'Choice'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE TABLE [Feedback] (
        [FeedbackId] int NOT NULL IDENTITY,
        [BranchId] int NOT NULL DEFAULT 1,
        [CustomerId] int NOT NULL,
        [Rating] tinyint NOT NULL,
        [Comment] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
        [CreatedBy] nvarchar(450) NOT NULL,
        [CreatedByName] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Feedback] PRIMARY KEY ([FeedbackId]),
        CONSTRAINT [CK_Feedback_Rating] CHECK ([Rating] BETWEEN 1 AND 5),
        CONSTRAINT [FK_Feedback_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Feedback_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE TABLE [ProductCategories] (
        [CategoryId] int NOT NULL IDENTITY,
        [Name] nvarchar(60) NOT NULL,
        [Kind] nvarchar(8) NOT NULL DEFAULT N'Product',
        [SortOrder] smallint NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_ProductCategories] PRIMARY KEY ([CategoryId]),
        CONSTRAINT [CK_ProductCategories_Kind] CHECK ([Kind] IN ('Product', 'Service'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE TABLE [Complaints] (
        [ComplaintId] int NOT NULL IDENTITY,
        [BranchId] int NOT NULL DEFAULT 1,
        [CustomerId] int NOT NULL,
        [ComplaintTypeId] int NOT NULL,
        [Priority] nvarchar(6) NOT NULL,
        [Details] nvarchar(500) NOT NULL,
        [Status] nvarchar(12) NOT NULL DEFAULT N'Open',
        [ResolutionNotes] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
        [ResolvedAt] datetime2 NULL,
        [CreatedBy] nvarchar(450) NOT NULL,
        [CreatedByName] nvarchar(100) NOT NULL,
        [ResolvedBy] nvarchar(450) NULL,
        [ResolvedByName] nvarchar(100) NULL,
        CONSTRAINT [PK_Complaints] PRIMARY KEY ([ComplaintId]),
        CONSTRAINT [CK_Complaints_Priority] CHECK ([Priority] IN ('Low', 'Medium', 'High')),
        CONSTRAINT [CK_Complaints_Status] CHECK ([Status] IN ('Open', 'In Progress', 'Resolved')),
        CONSTRAINT [FK_Complaints_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Complaints_ComplaintTypes_ComplaintTypeId] FOREIGN KEY ([ComplaintTypeId]) REFERENCES [ComplaintTypes] ([ComplaintTypeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Complaints_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE TABLE [CustomerFieldValues] (
        [CustomerId] int NOT NULL,
        [FieldId] int NOT NULL,
        [Value] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_CustomerFieldValues] PRIMARY KEY ([CustomerId], [FieldId]),
        CONSTRAINT [FK_CustomerFieldValues_CustomFields_FieldId] FOREIGN KEY ([FieldId]) REFERENCES [CustomFields] ([FieldId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CustomerFieldValues_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE TABLE [Inquiries] (
        [InquiryId] int NOT NULL IDENTITY,
        [BranchId] int NOT NULL DEFAULT 1,
        [CustomerId] int NOT NULL,
        [CategoryId] int NULL,
        [ProductId] int NULL,
        [Subject] nvarchar(150) NOT NULL,
        [Channel] nvarchar(10) NOT NULL,
        [Status] nvarchar(17) NOT NULL DEFAULT N'Open',
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
        [CreatedBy] nvarchar(450) NOT NULL,
        [CreatedByName] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Inquiries] PRIMARY KEY ([InquiryId]),
        CONSTRAINT [CK_Inquiries_Channel] CHECK ([Channel] IN ('Walk-in', 'Phone', 'Chat', 'Email')),
        CONSTRAINT [CK_Inquiries_Status] CHECK ([Status] IN ('Open', 'Waiting for Stock', 'Converted', 'Closed')),
        CONSTRAINT [CK_Inquiries_Waiting] CHECK ([Status] <> 'Waiting for Stock' OR [ProductId] IS NOT NULL),
        CONSTRAINT [FK_Inquiries_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Inquiries_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Inquiries_ProductCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [ProductCategories] ([CategoryId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Inquiries_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([ProductId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE TABLE [Purchases] (
        [PurchaseId] int NOT NULL IDENTITY,
        [BranchId] int NOT NULL DEFAULT 1,
        [CustomerId] int NOT NULL,
        [ReceiptNo] nvarchar(30) NULL,
        [ProductId] int NULL,
        [ItemName] nvarchar(100) NOT NULL,
        [CategoryId] int NOT NULL,
        [Quantity] smallint NOT NULL,
        [Amount] decimal(12,2) NOT NULL,
        [PaymentMethod] nvarchar(15) NOT NULL DEFAULT N'Cash',
        [PurchaseDate] date NOT NULL,
        [IsVoided] bit NOT NULL,
        [VoidReason] nvarchar(200) NULL,
        [VoidedAt] datetime2 NULL,
        [VoidedBy] nvarchar(450) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
        [CreatedBy] nvarchar(450) NOT NULL,
        [CreatedByName] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Purchases] PRIMARY KEY ([PurchaseId]),
        CONSTRAINT [CK_Purchases_Amount] CHECK ([Amount] > 0),
        CONSTRAINT [CK_Purchases_Payment] CHECK ([PaymentMethod] IN ('Cash', 'Card', 'E-Wallet', 'Bank Transfer')),
        CONSTRAINT [CK_Purchases_Quantity] CHECK ([Quantity] > 0),
        CONSTRAINT [FK_Purchases_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Purchases_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Purchases_ProductCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [ProductCategories] ([CategoryId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Purchases_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([ProductId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Products_CategoryId] ON [Products] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    EXEC(N'ALTER TABLE [Inventories] ADD CONSTRAINT [CK_Inventories_Qty] CHECK ([QuantityOnHand] >= 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Complaints_BranchId] ON [Complaints] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Complaints_ComplaintTypeId] ON [Complaints] ([ComplaintTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Complaints_CustomerId] ON [Complaints] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ComplaintTypes_Name] ON [ComplaintTypes] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_CustomerFieldValues_FieldId] ON [CustomerFieldValues] ([FieldId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CustomFields_Label] ON [CustomFields] ([Label]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Feedback_BranchId] ON [Feedback] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Feedback_CustomerId] ON [Feedback] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Inquiries_BranchId] ON [Inquiries] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Inquiries_CategoryId] ON [Inquiries] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Inquiries_CustomerId] ON [Inquiries] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Inquiries_ProductId_Status] ON [Inquiries] ([ProductId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductCategories_Name] ON [ProductCategories] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Purchases_BranchId] ON [Purchases] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Purchases_CategoryId] ON [Purchases] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Purchases_CustomerId_IsVoided] ON [Purchases] ([CustomerId], [IsVoided]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Purchases_ProductId] ON [Purchases] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    CREATE INDEX [IX_Purchases_PurchaseDate] ON [Purchases] ([PurchaseDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    ALTER TABLE [Products] ADD CONSTRAINT [FK_Products_ProductCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [ProductCategories] ([CategoryId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119002705_AddCrmInteractionsAndPurchases'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119002705_AddCrmInteractionsAndPurchases', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN
    ALTER TABLE [Inquiries] ADD [WaitlistStatus] nvarchar(14) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN
    ALTER TABLE [Inquiries] ADD [WaitlistUpdatedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN
    ALTER TABLE [Complaints] ADD [ReceiptNo] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN
    CREATE TABLE [TenantSettings] (
        [SettingsId] int NOT NULL,
        [InquiryFollowUpDays] int NOT NULL DEFAULT 3,
        [LowStockThreshold] int NOT NULL DEFAULT 2,
        [ComplaintTimeLimitDays] int NOT NULL DEFAULT 7,
        CONSTRAINT [PK_TenantSettings] PRIMARY KEY ([SettingsId]),
        CONSTRAINT [CK_TenantSettings_ComplaintLimit] CHECK ([ComplaintTimeLimitDays] BETWEEN 1 AND 90),
        CONSTRAINT [CK_TenantSettings_FollowUp] CHECK ([InquiryFollowUpDays] BETWEEN 1 AND 60),
        CONSTRAINT [CK_TenantSettings_LowStock] CHECK ([LowStockThreshold] BETWEEN 0 AND 1000),
        CONSTRAINT [CK_TenantSettings_SingleRow] CHECK ([SettingsId] = 1)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'SettingsId', N'ComplaintTimeLimitDays', N'InquiryFollowUpDays', N'LowStockThreshold') AND [object_id] = OBJECT_ID(N'[TenantSettings]'))
        SET IDENTITY_INSERT [TenantSettings] ON;
    EXEC(N'INSERT INTO [TenantSettings] ([SettingsId], [ComplaintTimeLimitDays], [InquiryFollowUpDays], [LowStockThreshold])
    VALUES (1, 7, 3, 2)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'SettingsId', N'ComplaintTimeLimitDays', N'InquiryFollowUpDays', N'LowStockThreshold') AND [object_id] = OBJECT_ID(N'[TenantSettings]'))
        SET IDENTITY_INSERT [TenantSettings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN
    CREATE INDEX [IX_Purchases_ReceiptNo] ON [Purchases] ([ReceiptNo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN
    CREATE INDEX [IX_Inquiries_ProductId_WaitlistStatus] ON [Inquiries] ([ProductId], [WaitlistStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN
    EXEC(N'ALTER TABLE [Inquiries] ADD CONSTRAINT [CK_Inquiries_WaitlistStatus] CHECK ([WaitlistStatus] IS NULL OR [WaitlistStatus] IN (''Waiting'', ''Contacted'', ''Sold'', ''Not interested''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN

    UPDATE dbo.Inquiries SET WaitlistStatus = N'Waiting', WaitlistUpdatedAt = CreatedAt
    WHERE Status = N'Waiting for Stock' AND WaitlistStatus IS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN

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
    FROM dbo.Purchases p JOIN blank b ON b.PurchaseId = p.PurchaseId;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN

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
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN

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
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN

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
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN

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
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121163116_SalesByReceiptWaitlistSettings'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261121163116_SalesByReceiptWaitlistSettings', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122012639_InteractionStatusHistory'
)
BEGIN
    CREATE TABLE [StatusChanges] (
        [StatusChangeId] int NOT NULL IDENTITY,
        [RecordKind] nvarchar(12) NOT NULL,
        [RecordId] int NOT NULL,
        [FromStatus] nvarchar(20) NULL,
        [ToStatus] nvarchar(20) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [ChangedAt] datetime2 NOT NULL,
        [ChangedBy] nvarchar(450) NOT NULL,
        [ChangedByName] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_StatusChanges] PRIMARY KEY ([StatusChangeId]),
        CONSTRAINT [CK_StatusChanges_RecordKind] CHECK ([RecordKind] IN ('Inquiry', 'Complaint'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122012639_InteractionStatusHistory'
)
BEGIN
    CREATE INDEX [IX_StatusChanges_RecordKind_RecordId_ChangedAt] ON [StatusChanges] ([RecordKind], [RecordId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122012639_InteractionStatusHistory'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261122012639_InteractionStatusHistory', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122020909_ProceduresUseAppTime'
)
BEGIN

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
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122020909_ProceduresUseAppTime'
)
BEGIN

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
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122020909_ProceduresUseAppTime'
)
BEGIN

    UPDATE p SET p.CreatedAt = DATEADD(hour, 8, p.CreatedAt),
                 p.VoidedAt = CASE WHEN p.VoidedAt IS NULL THEN NULL ELSE DATEADD(hour, 8, p.VoidedAt) END
    FROM dbo.Purchases p
    JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
    WHERE p.ProductId IS NOT NULL AND c.Kind <> N'Service' AND p.CreatedAt >= '2026-11-21T08:00:00';

    UPDATE dbo.Inquiries SET WaitlistUpdatedAt = DATEADD(hour, 8, WaitlistUpdatedAt)
    WHERE WaitlistStatus = N'Sold' AND WaitlistUpdatedAt < CreatedAt;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122020909_ProceduresUseAppTime'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261122020909_ProceduresUseAppTime', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122021235_ProceduresUseAppTimeCorrection'
)
BEGIN

    UPDATE p SET p.CreatedAt = DATEADD(hour, -1, p.CreatedAt),
                 p.VoidedAt = CASE WHEN p.VoidedAt IS NULL THEN NULL ELSE DATEADD(hour, -1, p.VoidedAt) END
    FROM dbo.Purchases p
    JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
    WHERE p.ProductId IS NOT NULL AND c.Kind <> N'Service' AND p.CreatedAt >= '2026-11-21T16:00:00'
      AND p.ReceiptNo LIKE N'S-2026-%' AND p.ReceiptNo <= N'S-2026-0010';

    UPDATE dbo.Inquiries SET WaitlistUpdatedAt = DATEADD(hour, -1, WaitlistUpdatedAt)
    WHERE WaitlistStatus = N'Sold' AND CreatedAt >= '2026-11-21T08:00:00'
      AND WaitlistUpdatedAt >= DATEADD(hour, 6, CreatedAt) AND WaitlistUpdatedAt <= DATEADD(hour, 9, CreatedAt);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122021235_ProceduresUseAppTimeCorrection'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261122021235_ProceduresUseAppTimeCorrection', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122084927_StockCountLog'
)
BEGIN
    CREATE TABLE [StockCountLogs] (
        [StockCountLogId] int NOT NULL IDENTITY,
        [ProductId] int NOT NULL,
        [BranchId] int NOT NULL,
        [CountedQty] int NOT NULL,
        [PreviousQty] int NOT NULL,
        [IsStartingCount] bit NOT NULL,
        [CountedAt] datetime2 NOT NULL,
        [CountedBy] nvarchar(450) NOT NULL,
        [CountedByName] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_StockCountLogs] PRIMARY KEY ([StockCountLogId]),
        CONSTRAINT [CK_StockCountLogs_Counted] CHECK ([CountedQty] >= 0),
        CONSTRAINT [FK_StockCountLogs_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockCountLogs_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([ProductId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122084927_StockCountLog'
)
BEGIN
    CREATE INDEX [IX_StockCountLogs_BranchId] ON [StockCountLogs] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122084927_StockCountLog'
)
BEGIN
    CREATE INDEX [IX_StockCountLogs_ProductId_BranchId_CountedAt] ON [StockCountLogs] ([ProductId], [BranchId], [CountedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122084927_StockCountLog'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261122084927_StockCountLog', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122091954_CustomFieldRequired'
)
BEGIN
    ALTER TABLE [CustomFields] ADD [IsRequired] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122091954_CustomFieldRequired'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261122091954_CustomFieldRequired', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [DefaultCycleDays] int NOT NULL DEFAULT 365;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [EngagementWindowDays] int NOT NULL DEFAULT 60;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [LostMultiplier] decimal(4,2) NOT NULL DEFAULT 3.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [LowRatingThreshold] decimal(3,1) NOT NULL DEFAULT 2.5;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [MinCycleDays] int NOT NULL DEFAULT 30;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [MinPurchasesForPersonalCycle] int NOT NULL DEFAULT 3;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [NewCustomerDays] int NOT NULL DEFAULT 30;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [RatingWindow] int NOT NULL DEFAULT 3;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [RecencyMultiplier] decimal(4,2) NOT NULL DEFAULT 1.5;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    EXEC(N'UPDATE [TenantSettings] SET [DefaultCycleDays] = 365, [EngagementWindowDays] = 60, [LostMultiplier] = 3.0, [LowRatingThreshold] = 2.5, [MinCycleDays] = 30, [MinPurchasesForPersonalCycle] = 3, [NewCustomerDays] = 30, [RatingWindow] = 3, [RecencyMultiplier] = 1.5
    WHERE [SettingsId] = 1;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    EXEC(N'ALTER TABLE [TenantSettings] ADD CONSTRAINT [CK_TenantSettings_RiskCounts] CHECK ([MinPurchasesForPersonalCycle] BETWEEN 2 AND 50 AND [RatingWindow] BETWEEN 1 AND 50 AND [LowRatingThreshold] BETWEEN 1.0 AND 5.0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    EXEC(N'ALTER TABLE [TenantSettings] ADD CONSTRAINT [CK_TenantSettings_RiskDays] CHECK ([DefaultCycleDays] BETWEEN 1 AND 3650 AND [MinCycleDays] BETWEEN 1 AND 3650 AND [EngagementWindowDays] BETWEEN 1 AND 3650 AND [NewCustomerDays] BETWEEN 1 AND 3650)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    EXEC(N'ALTER TABLE [TenantSettings] ADD CONSTRAINT [CK_TenantSettings_RiskMultipliers] CHECK ([RecencyMultiplier] BETWEEN 1.0 AND 10 AND [LostMultiplier] BETWEEN 1.0 AND 10 AND [LostMultiplier] > [RecencyMultiplier])');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN

    CREATE OR ALTER VIEW dbo.vw_CustomerRisk
    AS
    /*
      Lab 2, Phase 11: one row per active customer with at least one non-voided sale, and the segment the store's
      At-risk rules (dbo.TenantSettings) give them today. No day limit is written here: every limit is a setting.
        Expected cycle: the customer's own average gap between receipts (with MinPurchasesForPersonalCycle receipts or more),
                        else the average repeat gap of the category of their last purchase, else DefaultCycleDays;
                        never below MinCycleDays.
        Segment, in order: Lost (DaysSinceLast > LostMultiplier x cycle);
                           At risk (Overdue: DaysSinceLast > RecencyMultiplier x cycle with no inquiry, complaint or
                                    feedback within EngagementWindowDays; or a complaint open past ComplaintTimeLimitDays;
                                    or the average of the last RatingWindow ratings below LowRatingThreshold);
                           New (first sale within NewCustomerDays); otherwise Active.
    */
    WITH cfg AS (
        SELECT TOP (1) * FROM dbo.TenantSettings WHERE SettingsId = 1
    ),
    today AS (
        SELECT CAST(GETDATE() AS date) AS T
    ),
    receipts AS (   -- one row per non-voided receipt
        SELECT p.CustomerId, COALESCE(p.ReceiptNo, N'#' + CAST(p.PurchaseId AS nvarchar(20))) AS Receipt,
               MIN(p.PurchaseDate) AS SaleDate, SUM(p.Amount) AS Amount
        FROM dbo.Purchases p
        WHERE p.IsVoided = 0
        GROUP BY p.CustomerId, COALESCE(p.ReceiptNo, N'#' + CAST(p.PurchaseId AS nvarchar(20)))
    ),
    receiptGaps AS (   -- days since the customer's previous receipt
        SELECT r.CustomerId, r.SaleDate, r.Amount,
               DATEDIFF(day, LAG(r.SaleDate) OVER (PARTITION BY r.CustomerId ORDER BY r.SaleDate, r.Receipt), r.SaleDate) AS Gap
        FROM receipts r
    ),
    buyers AS (
        SELECT g.CustomerId, MIN(g.SaleDate) AS FirstSaleAt, MAX(g.SaleDate) AS LastSaleAt, COUNT(*) AS Receipts,
               SUM(g.Amount) AS LifetimeValue, AVG(CAST(g.Gap AS decimal(9, 1))) AS PersonalGap
        FROM receiptGaps g
        JOIN dbo.Customers c ON c.CustomerId = g.CustomerId AND c.IsActive = 1
        GROUP BY g.CustomerId
    ),
    categoryDays AS (   -- the days a customer bought in a category
        SELECT DISTINCT p.CustomerId, p.CategoryId, p.PurchaseDate
        FROM dbo.Purchases p
        WHERE p.IsVoided = 0
    ),
    categoryGaps AS (
        SELECT d.CategoryId,
               DATEDIFF(day, LAG(d.PurchaseDate) OVER (PARTITION BY d.CustomerId, d.CategoryId ORDER BY d.PurchaseDate), d.PurchaseDate) AS Gap
        FROM categoryDays d
    ),
    categoryCycle AS (   -- the average repeat gap per category, across customers
        SELECT g.CategoryId, AVG(CAST(g.Gap AS decimal(9, 1))) AS Gap
        FROM categoryGaps g
        WHERE g.Gap IS NOT NULL
        GROUP BY g.CategoryId
    ),
    lastCategory AS (   -- the category of each customer's latest purchase line
        SELECT x.CustomerId, x.CategoryId
        FROM (SELECT p.CustomerId, p.CategoryId,
                     ROW_NUMBER() OVER (PARTITION BY p.CustomerId ORDER BY p.PurchaseDate DESC, p.PurchaseId DESC) AS n
              FROM dbo.Purchases p WHERE p.IsVoided = 0) x
        WHERE x.n = 1
    ),
    ratings AS (   -- the latest RatingWindow ratings per customer
        SELECT f.CustomerId, CAST(f.Rating AS decimal(4, 2)) AS Rating,
               ROW_NUMBER() OVER (PARTITION BY f.CustomerId ORDER BY f.CreatedAt DESC, f.FeedbackId DESC) AS n
        FROM dbo.Feedback f
    ),
    recentRating AS (
        SELECT r.CustomerId, AVG(r.Rating) AS AvgRating, COUNT(*) AS Ratings
        FROM ratings r CROSS JOIN cfg
        WHERE r.n <= cfg.RatingWindow
        GROUP BY r.CustomerId
    ),
    engagement AS (   -- the latest interaction of any kind
        SELECT x.CustomerId, MAX(x.At) AS LastAt
        FROM (SELECT CustomerId, CreatedAt AS At FROM dbo.Inquiries
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Complaints
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Feedback) x
        GROUP BY x.CustomerId
    ),
    openComplaints AS (   -- the oldest complaint still open, in days
        SELECT c.CustomerId, MAX(DATEDIFF(day, c.CreatedAt, t.T)) AS OpenDays
        FROM dbo.Complaints c CROSS JOIN today t
        WHERE c.Status <> N'Resolved'
        GROUP BY c.CustomerId
    ),
    measured AS (
        SELECT b.CustomerId, b.FirstSaleAt, b.LastSaleAt, b.Receipts, b.LifetimeValue,
               CAST(CASE
                        WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN
                            CASE WHEN b.PersonalGap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE b.PersonalGap END
                        WHEN cc.Gap IS NOT NULL THEN
                            CASE WHEN cc.Gap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cc.Gap END
                        ELSE CASE WHEN cfg.DefaultCycleDays < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cfg.DefaultCycleDays END
                    END AS decimal(9, 1)) AS ExpectedCycleDays,
               CASE WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN N'Personal'
                    WHEN cc.Gap IS NOT NULL THEN N'Category'
                    ELSE N'Default' END AS CycleSource,
               DATEDIFF(day, b.LastSaleAt, t.T) AS DaysSinceLast,
               CASE WHEN e.LastAt >= DATEADD(day, -cfg.EngagementWindowDays, CAST(t.T AS datetime2)) THEN 1 ELSE 0 END AS Engaged,
               oc.OpenDays,
               rr.AvgRating AS RecentAvgRating, rr.Ratings,
               cfg.RecencyMultiplier, cfg.LostMultiplier, cfg.ComplaintTimeLimitDays, cfg.LowRatingThreshold, cfg.NewCustomerDays,
               t.T
        FROM buyers b
        CROSS JOIN cfg
        CROSS JOIN today t
        LEFT JOIN lastCategory lc ON lc.CustomerId = b.CustomerId
        LEFT JOIN categoryCycle cc ON cc.CategoryId = lc.CategoryId
        LEFT JOIN engagement e ON e.CustomerId = b.CustomerId
        LEFT JOIN openComplaints oc ON oc.CustomerId = b.CustomerId
        LEFT JOIN recentRating rr ON rr.CustomerId = b.CustomerId
    ),
    flagged AS (
        SELECT m.*,
               CAST(CASE WHEN m.DaysSinceLast > m.LostMultiplier * m.ExpectedCycleDays THEN 1 ELSE 0 END AS bit) AS IsLost,
               CAST(CASE WHEN m.DaysSinceLast > m.RecencyMultiplier * m.ExpectedCycleDays AND m.Engaged = 0 THEN 1 ELSE 0 END AS bit) AS Overdue,
               CAST(CASE WHEN m.OpenDays > m.ComplaintTimeLimitDays THEN 1 ELSE 0 END AS bit) AS OpenComplaintPastLimit,
               CAST(CASE WHEN m.RecentAvgRating < m.LowRatingThreshold THEN 1 ELSE 0 END AS bit) AS LowRating
        FROM measured m
    )
    SELECT f.CustomerId,
           CAST(f.FirstSaleAt AS datetime2) AS FirstSaleAt,
           CAST(f.LastSaleAt AS datetime2) AS LastSaleAt,
           f.Receipts,
           CAST(f.LifetimeValue AS decimal(18, 2)) AS LifetimeValue,
           f.ExpectedCycleDays,
           f.CycleSource,
           f.DaysSinceLast,
           f.Overdue,
           f.OpenComplaintPastLimit,
           f.RecentAvgRating,
           CASE WHEN f.IsLost = 1 THEN N'Lost'
                WHEN f.Overdue = 1 OR f.OpenComplaintPastLimit = 1 OR f.LowRating = 1 THEN N'At risk'
                WHEN f.FirstSaleAt >= DATEADD(day, -f.NewCustomerDays, f.T) THEN N'New'
                ELSE N'Active' END AS Segment,
           NULLIF(CONCAT_WS(N' · ',
               CASE WHEN f.IsLost = 1 OR f.Overdue = 1 THEN
                   CONCAT(N'No purchase in ', f.DaysSinceLast, N' days (usually every ', CAST(ROUND(f.ExpectedCycleDays, 0) AS int), N')') END,
               CASE WHEN f.OpenComplaintPastLimit = 1 THEN
                   CONCAT(N'Complaint open ', f.OpenDays, N' days (limit ', f.ComplaintTimeLimitDays, N')') END,
               CASE WHEN f.LowRating = 1 THEN
                   CASE WHEN f.Ratings = 1 THEN CONCAT(N'Last rating ', FORMAT(f.RecentAvgRating, N'0.0', N'en-US'))
                        ELSE CONCAT(N'Last ', f.Ratings, N' ratings average ', FORMAT(f.RecentAvgRating, N'0.0', N'en-US')) END END), N'') AS Reasons
    FROM flagged f;

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123064525_RiskSettings'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123064525_RiskSettings', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123152940_Retention'
)
BEGIN
    CREATE TABLE [RetentionActionTypes] (
        [ActionTypeId] int NOT NULL IDENTITY,
        [Name] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_RetentionActionTypes] PRIMARY KEY ([ActionTypeId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123152940_Retention'
)
BEGIN
    CREATE TABLE [RetentionActions] (
        [ActionId] int NOT NULL IDENTITY,
        [CustomerId] int NOT NULL,
        [ActionTypeId] int NOT NULL,
        [InsightSource] nvarchar(40) NOT NULL,
        [RiskReasons] nvarchar(500) NULL,
        [Justification] nvarchar(500) NOT NULL,
        [AssignedToUserId] nvarchar(450) NOT NULL,
        [AssignedToName] nvarchar(100) NOT NULL,
        [DueDate] date NOT NULL,
        [Status] nvarchar(20) NOT NULL DEFAULT N'Pending',
        [OutcomeNotes] nvarchar(500) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedByName] nvarchar(100) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
        [OutcomeAt] datetime2 NULL,
        [OutcomeByName] nvarchar(100) NULL,
        [BranchId] int NOT NULL DEFAULT 1,
        CONSTRAINT [PK_RetentionActions] PRIMARY KEY ([ActionId]),
        CONSTRAINT [CK_RetentionActions_Justification] CHECK (LEN([Justification]) >= 15),
        CONSTRAINT [CK_RetentionActions_LostNotes] CHECK ([Status] <> N'Lost' OR LEN(ISNULL([OutcomeNotes], N'')) > 0),
        CONSTRAINT [CK_RetentionActions_Status] CHECK ([Status] IN (N'Pending', N'Retained', N'No response', N'Lost')),
        CONSTRAINT [FK_RetentionActions_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RetentionActions_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RetentionActions_RetentionActionTypes_ActionTypeId] FOREIGN KEY ([ActionTypeId]) REFERENCES [RetentionActionTypes] ([ActionTypeId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123152940_Retention'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'ActionTypeId', N'IsActive', N'Name', N'SortOrder') AND [object_id] = OBJECT_ID(N'[RetentionActionTypes]'))
        SET IDENTITY_INSERT [RetentionActionTypes] ON;
    EXEC(N'INSERT INTO [RetentionActionTypes] ([ActionTypeId], [IsActive], [Name], [SortOrder])
    VALUES (1, CAST(1 AS bit), N''Maintenance voucher'', CAST(1 AS smallint)),
    (2, CAST(1 AS bit), N''Sensor cleaning reminder'', CAST(2 AS smallint)),
    (3, CAST(1 AS bit), N''Personal offer'', CAST(3 AS smallint)),
    (4, CAST(1 AS bit), N''Follow-up call'', CAST(4 AS smallint)),
    (5, CAST(1 AS bit), N''Priority service'', CAST(5 AS smallint)),
    (6, CAST(1 AS bit), N''Loyalty discount'', CAST(6 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'ActionTypeId', N'IsActive', N'Name', N'SortOrder') AND [object_id] = OBJECT_ID(N'[RetentionActionTypes]'))
        SET IDENTITY_INSERT [RetentionActionTypes] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123152940_Retention'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_ActionTypeId] ON [RetentionActions] ([ActionTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123152940_Retention'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_BranchId] ON [RetentionActions] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123152940_Retention'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_Status_AssignedToUserId_DueDate] ON [RetentionActions] ([Status], [AssignedToUserId], [DueDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123152940_Retention'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_RetentionActions_OnePending] ON [RetentionActions] ([CustomerId]) WHERE [Status] = N''Pending''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123152940_Retention'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RetentionActionTypes_Name] ON [RetentionActionTypes] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123152940_Retention'
)
BEGIN

    CREATE OR ALTER VIEW dbo.vw_CustomerRisk
    AS
    /*
      Lab 2, Phase 11: one row per active customer with at least one non-voided sale, and the segment the store's
      At-risk rules (dbo.TenantSettings) give them today. No day limit is written here: every limit is a setting.
        Expected cycle: the customer's own average gap between receipts (with MinPurchasesForPersonalCycle receipts or more),
                        else the average repeat gap of the category of their last purchase, else DefaultCycleDays;
                        never below MinCycleDays.
        Segment, in order: Lost (DaysSinceLast > LostMultiplier x cycle);
                           At risk (Overdue: DaysSinceLast > RecencyMultiplier x cycle with no inquiry, complaint or
                                    feedback or retention action within EngagementWindowDays; or a complaint open past ComplaintTimeLimitDays;
                                    or the average of the last RatingWindow ratings below LowRatingThreshold);
                           New (first sale within NewCustomerDays); otherwise Active.
    */
    WITH cfg AS (
        SELECT TOP (1) * FROM dbo.TenantSettings WHERE SettingsId = 1
    ),
    today AS (
        SELECT CAST(GETDATE() AS date) AS T
    ),
    receipts AS (   -- one row per non-voided receipt
        SELECT p.CustomerId, COALESCE(p.ReceiptNo, N'#' + CAST(p.PurchaseId AS nvarchar(20))) AS Receipt,
               MIN(p.PurchaseDate) AS SaleDate, SUM(p.Amount) AS Amount
        FROM dbo.Purchases p
        WHERE p.IsVoided = 0
        GROUP BY p.CustomerId, COALESCE(p.ReceiptNo, N'#' + CAST(p.PurchaseId AS nvarchar(20)))
    ),
    receiptGaps AS (   -- days since the customer's previous receipt
        SELECT r.CustomerId, r.SaleDate, r.Amount,
               DATEDIFF(day, LAG(r.SaleDate) OVER (PARTITION BY r.CustomerId ORDER BY r.SaleDate, r.Receipt), r.SaleDate) AS Gap
        FROM receipts r
    ),
    buyers AS (
        SELECT g.CustomerId, MIN(g.SaleDate) AS FirstSaleAt, MAX(g.SaleDate) AS LastSaleAt, COUNT(*) AS Receipts,
               SUM(g.Amount) AS LifetimeValue, AVG(CAST(g.Gap AS decimal(9, 1))) AS PersonalGap
        FROM receiptGaps g
        JOIN dbo.Customers c ON c.CustomerId = g.CustomerId AND c.IsActive = 1
        GROUP BY g.CustomerId
    ),
    categoryDays AS (   -- the days a customer bought in a category
        SELECT DISTINCT p.CustomerId, p.CategoryId, p.PurchaseDate
        FROM dbo.Purchases p
        WHERE p.IsVoided = 0
    ),
    categoryGaps AS (
        SELECT d.CategoryId,
               DATEDIFF(day, LAG(d.PurchaseDate) OVER (PARTITION BY d.CustomerId, d.CategoryId ORDER BY d.PurchaseDate), d.PurchaseDate) AS Gap
        FROM categoryDays d
    ),
    categoryCycle AS (   -- the average repeat gap per category, across customers
        SELECT g.CategoryId, AVG(CAST(g.Gap AS decimal(9, 1))) AS Gap
        FROM categoryGaps g
        WHERE g.Gap IS NOT NULL
        GROUP BY g.CategoryId
    ),
    lastCategory AS (   -- the category of each customer's latest purchase line
        SELECT x.CustomerId, x.CategoryId
        FROM (SELECT p.CustomerId, p.CategoryId,
                     ROW_NUMBER() OVER (PARTITION BY p.CustomerId ORDER BY p.PurchaseDate DESC, p.PurchaseId DESC) AS n
              FROM dbo.Purchases p WHERE p.IsVoided = 0) x
        WHERE x.n = 1
    ),
    ratings AS (   -- the latest RatingWindow ratings per customer
        SELECT f.CustomerId, CAST(f.Rating AS decimal(4, 2)) AS Rating,
               ROW_NUMBER() OVER (PARTITION BY f.CustomerId ORDER BY f.CreatedAt DESC, f.FeedbackId DESC) AS n
        FROM dbo.Feedback f
    ),
    recentRating AS (
        SELECT r.CustomerId, AVG(r.Rating) AS AvgRating, COUNT(*) AS Ratings
        FROM ratings r CROSS JOIN cfg
        WHERE r.n <= cfg.RatingWindow
        GROUP BY r.CustomerId
    ),
    engagement AS (   -- the latest interaction of any kind, or retention action (Phase 12)
        SELECT x.CustomerId, MAX(x.At) AS LastAt
        FROM (SELECT CustomerId, CreatedAt AS At FROM dbo.Inquiries
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Complaints
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Feedback
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.RetentionActions) x
        GROUP BY x.CustomerId
    ),
    openComplaints AS (   -- the oldest complaint still open, in days
        SELECT c.CustomerId, MAX(DATEDIFF(day, c.CreatedAt, t.T)) AS OpenDays
        FROM dbo.Complaints c CROSS JOIN today t
        WHERE c.Status <> N'Resolved'
        GROUP BY c.CustomerId
    ),
    measured AS (
        SELECT b.CustomerId, b.FirstSaleAt, b.LastSaleAt, b.Receipts, b.LifetimeValue,
               CAST(CASE
                        WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN
                            CASE WHEN b.PersonalGap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE b.PersonalGap END
                        WHEN cc.Gap IS NOT NULL THEN
                            CASE WHEN cc.Gap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cc.Gap END
                        ELSE CASE WHEN cfg.DefaultCycleDays < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cfg.DefaultCycleDays END
                    END AS decimal(9, 1)) AS ExpectedCycleDays,
               CASE WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN N'Personal'
                    WHEN cc.Gap IS NOT NULL THEN N'Category'
                    ELSE N'Default' END AS CycleSource,
               DATEDIFF(day, b.LastSaleAt, t.T) AS DaysSinceLast,
               CASE WHEN e.LastAt >= DATEADD(day, -cfg.EngagementWindowDays, CAST(t.T AS datetime2)) THEN 1 ELSE 0 END AS Engaged,
               oc.OpenDays,
               rr.AvgRating AS RecentAvgRating, rr.Ratings,
               cfg.RecencyMultiplier, cfg.LostMultiplier, cfg.ComplaintTimeLimitDays, cfg.LowRatingThreshold, cfg.NewCustomerDays,
               t.T
        FROM buyers b
        CROSS JOIN cfg
        CROSS JOIN today t
        LEFT JOIN lastCategory lc ON lc.CustomerId = b.CustomerId
        LEFT JOIN categoryCycle cc ON cc.CategoryId = lc.CategoryId
        LEFT JOIN engagement e ON e.CustomerId = b.CustomerId
        LEFT JOIN openComplaints oc ON oc.CustomerId = b.CustomerId
        LEFT JOIN recentRating rr ON rr.CustomerId = b.CustomerId
    ),
    flagged AS (
        SELECT m.*,
               CAST(CASE WHEN m.DaysSinceLast > m.LostMultiplier * m.ExpectedCycleDays THEN 1 ELSE 0 END AS bit) AS IsLost,
               CAST(CASE WHEN m.DaysSinceLast > m.RecencyMultiplier * m.ExpectedCycleDays AND m.Engaged = 0 THEN 1 ELSE 0 END AS bit) AS Overdue,
               CAST(CASE WHEN m.OpenDays > m.ComplaintTimeLimitDays THEN 1 ELSE 0 END AS bit) AS OpenComplaintPastLimit,
               CAST(CASE WHEN m.RecentAvgRating < m.LowRatingThreshold THEN 1 ELSE 0 END AS bit) AS LowRating
        FROM measured m
    )
    SELECT f.CustomerId,
           CAST(f.FirstSaleAt AS datetime2) AS FirstSaleAt,
           CAST(f.LastSaleAt AS datetime2) AS LastSaleAt,
           f.Receipts,
           CAST(f.LifetimeValue AS decimal(18, 2)) AS LifetimeValue,
           f.ExpectedCycleDays,
           f.CycleSource,
           f.DaysSinceLast,
           f.Overdue,
           f.OpenComplaintPastLimit,
           f.RecentAvgRating,
           CASE WHEN f.IsLost = 1 THEN N'Lost'
                WHEN f.Overdue = 1 OR f.OpenComplaintPastLimit = 1 OR f.LowRating = 1 THEN N'At risk'
                WHEN f.FirstSaleAt >= DATEADD(day, -f.NewCustomerDays, f.T) THEN N'New'
                ELSE N'Active' END AS Segment,
           NULLIF(CONCAT_WS(N' · ',
               CASE WHEN f.IsLost = 1 OR f.Overdue = 1 THEN
                   CONCAT(N'No purchase in ', f.DaysSinceLast, N' days (usually every ', CAST(ROUND(f.ExpectedCycleDays, 0) AS int), N')') END,
               CASE WHEN f.OpenComplaintPastLimit = 1 THEN
                   CONCAT(N'Complaint open ', f.OpenDays, N' days (limit ', f.ComplaintTimeLimitDays, N')') END,
               CASE WHEN f.LowRating = 1 THEN
                   CASE WHEN f.Ratings = 1 THEN CONCAT(N'Last rating ', FORMAT(f.RecentAvgRating, N'0.0', N'en-US'))
                        ELSE CONCAT(N'Last ', f.Ratings, N' ratings average ', FORMAT(f.RecentAvgRating, N'0.0', N'en-US')) END END), N'') AS Reasons
    FROM flagged f;

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123152940_Retention'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123152940_Retention', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [StockCountLogs] ADD [ClientRowId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [StockCountLogs] ADD [IsSynced] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [StockCountLogs] ADD [SyncedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [StatusChanges] ADD [ClientRowId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [StatusChanges] ADD [IsSynced] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [StatusChanges] ADD [SyncedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [ClientRowId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [IsSynced] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [SyncedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Purchases] ADD [ClientRowId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Purchases] ADD [IsSynced] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Purchases] ADD [SyncedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Inquiries] ADD [ClientRowId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Inquiries] ADD [IsSynced] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Inquiries] ADD [SyncedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Feedback] ADD [ClientRowId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Feedback] ADD [IsSynced] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Feedback] ADD [SyncedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Customers] ADD [ClientRowId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Customers] ADD [IsSynced] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Customers] ADD [SyncedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [CustomerFieldValues] ADD [ClientRowId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [CustomerFieldValues] ADD [IsSynced] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [CustomerFieldValues] ADD [SyncedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Complaints] ADD [ClientRowId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Complaints] ADD [IsSynced] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    ALTER TABLE [Complaints] ADD [SyncedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_StockCountLogs_ClientRowId] ON [StockCountLogs] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_StatusChanges_ClientRowId] ON [StatusChanges] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_RetentionActions_ClientRowId] ON [RetentionActions] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Purchases_ClientRowId] ON [Purchases] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Inquiries_ClientRowId] ON [Inquiries] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Feedback_ClientRowId] ON [Feedback] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Customers_ClientRowId] ON [Customers] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CustomerFieldValues_ClientRowId] ON [CustomerFieldValues] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Complaints_ClientRowId] ON [Complaints] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135500_IsSyncedColumns'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201135500_IsSyncedColumns', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206052349_DropSuppliers'
)
BEGIN
    DROP TABLE [Suppliers];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206052349_DropSuppliers'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206052349_DropSuppliers', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206215225_PerfIndexes'
)
BEGIN
    DROP INDEX [IX_Purchases_CustomerId_IsVoided] ON [Purchases];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206215225_PerfIndexes'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_OutcomeAt] ON [RetentionActions] ([OutcomeAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206215225_PerfIndexes'
)
BEGIN
    CREATE INDEX [IX_Purchases_CustomerId_IsVoided] ON [Purchases] ([CustomerId], [IsVoided]) INCLUDE ([Amount], [PurchaseDate], [ReceiptNo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206215225_PerfIndexes'
)
BEGIN
    CREATE INDEX [IX_Inquiries_CreatedAt] ON [Inquiries] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206215225_PerfIndexes'
)
BEGIN
    CREATE INDEX [IX_Feedback_CreatedAt] ON [Feedback] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206215225_PerfIndexes'
)
BEGIN
    CREATE INDEX [IX_Customers_CreatedAt] ON [Customers] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206215225_PerfIndexes'
)
BEGIN
    CREATE INDEX [IX_Complaints_CreatedAt] ON [Complaints] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206215225_PerfIndexes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206215225_PerfIndexes', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206220330_StoreDateInRiskView'
)
BEGIN

    CREATE OR ALTER VIEW dbo.vw_CustomerRisk
    AS
    /*
      Lab 2, Phase 11: one row per active customer with at least one non-voided sale, and the segment the store's
      At-risk rules (dbo.TenantSettings) give them today. No day limit is written here: every limit is a setting.
        Expected cycle: the customer's own average gap between receipts (with MinPurchasesForPersonalCycle receipts or more),
                        else the average repeat gap of the category of their last purchase, else DefaultCycleDays;
                        never below MinCycleDays.
        Segment, in order: Lost (DaysSinceLast > LostMultiplier x cycle);
                           At risk (Overdue: DaysSinceLast > RecencyMultiplier x cycle with no inquiry, complaint or
                                    feedback or retention action within EngagementWindowDays; or a complaint open past ComplaintTimeLimitDays;
                                    or the average of the last RatingWindow ratings below LowRatingThreshold);
                           New (first sale within NewCustomerDays); otherwise Active.
    */
    WITH cfg AS (
        SELECT TOP (1) * FROM dbo.TenantSettings WHERE SettingsId = 1
    ),
    today AS (
        SELECT CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'Singapore Standard Time' AS date) AS T
    ),
    receipts AS (   -- one row per non-voided receipt
        SELECT p.CustomerId, COALESCE(p.ReceiptNo, N'#' + CAST(p.PurchaseId AS nvarchar(20))) AS Receipt,
               MIN(p.PurchaseDate) AS SaleDate, SUM(p.Amount) AS Amount
        FROM dbo.Purchases p
        WHERE p.IsVoided = 0
        GROUP BY p.CustomerId, COALESCE(p.ReceiptNo, N'#' + CAST(p.PurchaseId AS nvarchar(20)))
    ),
    receiptGaps AS (   -- days since the customer's previous receipt
        SELECT r.CustomerId, r.SaleDate, r.Amount,
               DATEDIFF(day, LAG(r.SaleDate) OVER (PARTITION BY r.CustomerId ORDER BY r.SaleDate, r.Receipt), r.SaleDate) AS Gap
        FROM receipts r
    ),
    buyers AS (
        SELECT g.CustomerId, MIN(g.SaleDate) AS FirstSaleAt, MAX(g.SaleDate) AS LastSaleAt, COUNT(*) AS Receipts,
               SUM(g.Amount) AS LifetimeValue, AVG(CAST(g.Gap AS decimal(9, 1))) AS PersonalGap
        FROM receiptGaps g
        JOIN dbo.Customers c ON c.CustomerId = g.CustomerId AND c.IsActive = 1
        GROUP BY g.CustomerId
    ),
    categoryDays AS (   -- the days a customer bought in a category
        SELECT DISTINCT p.CustomerId, p.CategoryId, p.PurchaseDate
        FROM dbo.Purchases p
        WHERE p.IsVoided = 0
    ),
    categoryGaps AS (
        SELECT d.CategoryId,
               DATEDIFF(day, LAG(d.PurchaseDate) OVER (PARTITION BY d.CustomerId, d.CategoryId ORDER BY d.PurchaseDate), d.PurchaseDate) AS Gap
        FROM categoryDays d
    ),
    categoryCycle AS (   -- the average repeat gap per category, across customers
        SELECT g.CategoryId, AVG(CAST(g.Gap AS decimal(9, 1))) AS Gap
        FROM categoryGaps g
        WHERE g.Gap IS NOT NULL
        GROUP BY g.CategoryId
    ),
    lastCategory AS (   -- the category of each customer's latest purchase line
        SELECT x.CustomerId, x.CategoryId
        FROM (SELECT p.CustomerId, p.CategoryId,
                     ROW_NUMBER() OVER (PARTITION BY p.CustomerId ORDER BY p.PurchaseDate DESC, p.PurchaseId DESC) AS n
              FROM dbo.Purchases p WHERE p.IsVoided = 0) x
        WHERE x.n = 1
    ),
    ratings AS (   -- the latest RatingWindow ratings per customer
        SELECT f.CustomerId, CAST(f.Rating AS decimal(4, 2)) AS Rating,
               ROW_NUMBER() OVER (PARTITION BY f.CustomerId ORDER BY f.CreatedAt DESC, f.FeedbackId DESC) AS n
        FROM dbo.Feedback f
    ),
    recentRating AS (
        SELECT r.CustomerId, AVG(r.Rating) AS AvgRating, COUNT(*) AS Ratings
        FROM ratings r CROSS JOIN cfg
        WHERE r.n <= cfg.RatingWindow
        GROUP BY r.CustomerId
    ),
    engagement AS (   -- the latest interaction of any kind, or retention action (Phase 12)
        SELECT x.CustomerId, MAX(x.At) AS LastAt
        FROM (SELECT CustomerId, CreatedAt AS At FROM dbo.Inquiries
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Complaints
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Feedback
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.RetentionActions) x
        GROUP BY x.CustomerId
    ),
    openComplaints AS (   -- the oldest complaint still open, in days
        SELECT c.CustomerId, MAX(DATEDIFF(day, c.CreatedAt, t.T)) AS OpenDays
        FROM dbo.Complaints c CROSS JOIN today t
        WHERE c.Status <> N'Resolved'
        GROUP BY c.CustomerId
    ),
    measured AS (
        SELECT b.CustomerId, b.FirstSaleAt, b.LastSaleAt, b.Receipts, b.LifetimeValue,
               CAST(CASE
                        WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN
                            CASE WHEN b.PersonalGap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE b.PersonalGap END
                        WHEN cc.Gap IS NOT NULL THEN
                            CASE WHEN cc.Gap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cc.Gap END
                        ELSE CASE WHEN cfg.DefaultCycleDays < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cfg.DefaultCycleDays END
                    END AS decimal(9, 1)) AS ExpectedCycleDays,
               CASE WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN N'Personal'
                    WHEN cc.Gap IS NOT NULL THEN N'Category'
                    ELSE N'Default' END AS CycleSource,
               DATEDIFF(day, b.LastSaleAt, t.T) AS DaysSinceLast,
               CASE WHEN e.LastAt >= DATEADD(day, -cfg.EngagementWindowDays, CAST(t.T AS datetime2)) THEN 1 ELSE 0 END AS Engaged,
               oc.OpenDays,
               rr.AvgRating AS RecentAvgRating, rr.Ratings,
               cfg.RecencyMultiplier, cfg.LostMultiplier, cfg.ComplaintTimeLimitDays, cfg.LowRatingThreshold, cfg.NewCustomerDays,
               t.T
        FROM buyers b
        CROSS JOIN cfg
        CROSS JOIN today t
        LEFT JOIN lastCategory lc ON lc.CustomerId = b.CustomerId
        LEFT JOIN categoryCycle cc ON cc.CategoryId = lc.CategoryId
        LEFT JOIN engagement e ON e.CustomerId = b.CustomerId
        LEFT JOIN openComplaints oc ON oc.CustomerId = b.CustomerId
        LEFT JOIN recentRating rr ON rr.CustomerId = b.CustomerId
    ),
    flagged AS (
        SELECT m.*,
               CAST(CASE WHEN m.DaysSinceLast > m.LostMultiplier * m.ExpectedCycleDays THEN 1 ELSE 0 END AS bit) AS IsLost,
               CAST(CASE WHEN m.DaysSinceLast > m.RecencyMultiplier * m.ExpectedCycleDays AND m.Engaged = 0 THEN 1 ELSE 0 END AS bit) AS Overdue,
               CAST(CASE WHEN m.OpenDays > m.ComplaintTimeLimitDays THEN 1 ELSE 0 END AS bit) AS OpenComplaintPastLimit,
               CAST(CASE WHEN m.RecentAvgRating < m.LowRatingThreshold THEN 1 ELSE 0 END AS bit) AS LowRating
        FROM measured m
    )
    SELECT f.CustomerId,
           CAST(f.FirstSaleAt AS datetime2) AS FirstSaleAt,
           CAST(f.LastSaleAt AS datetime2) AS LastSaleAt,
           f.Receipts,
           CAST(f.LifetimeValue AS decimal(18, 2)) AS LifetimeValue,
           f.ExpectedCycleDays,
           f.CycleSource,
           f.DaysSinceLast,
           f.Overdue,
           f.OpenComplaintPastLimit,
           f.RecentAvgRating,
           CASE WHEN f.IsLost = 1 THEN N'Lost'
                WHEN f.Overdue = 1 OR f.OpenComplaintPastLimit = 1 OR f.LowRating = 1 THEN N'At risk'
                WHEN f.FirstSaleAt >= DATEADD(day, -f.NewCustomerDays, f.T) THEN N'New'
                ELSE N'Active' END AS Segment,
           NULLIF(CONCAT_WS(N' · ',
               CASE WHEN f.IsLost = 1 OR f.Overdue = 1 THEN
                   CONCAT(N'No purchase in ', f.DaysSinceLast, N' days (usually every ', CAST(ROUND(f.ExpectedCycleDays, 0) AS int), N')') END,
               CASE WHEN f.OpenComplaintPastLimit = 1 THEN
                   CONCAT(N'Complaint open ', f.OpenDays, N' days (limit ', f.ComplaintTimeLimitDays, N')') END,
               CASE WHEN f.LowRating = 1 THEN
                   CASE WHEN f.Ratings = 1 THEN CONCAT(N'Last rating ', FORMAT(f.RecentAvgRating, N'0.0', N'en-US'))
                        ELSE CONCAT(N'Last ', f.Ratings, N' ratings average ', FORMAT(f.RecentAvgRating, N'0.0', N'en-US')) END END), N'') AS Reasons
    FROM flagged f;

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206220330_StoreDateInRiskView'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206220330_StoreDateInRiskView', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206231713_EmailConsent'
)
BEGIN
    ALTER TABLE [Customers] ADD [EmailOptIn] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206231713_EmailConsent'
)
BEGIN
    ALTER TABLE [Customers] ADD [EmailOptInAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206231713_EmailConsent'
)
BEGIN
    ALTER TABLE [Customers] ADD [EmailOptInBy] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206231713_EmailConsent'
)
BEGIN
    ALTER TABLE [Customers] ADD [EmailOptInSource] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206231713_EmailConsent'
)
BEGIN
    ALTER TABLE [Customers] ADD [EmailOptOutAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206231713_EmailConsent'
)
BEGIN
    ALTER TABLE [Customers] ADD [UnsubscribeToken] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206231713_EmailConsent'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Customers_UnsubscribeToken] ON [Customers] ([UnsubscribeToken]) WHERE [UnsubscribeToken] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206231713_EmailConsent'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206231713_EmailConsent', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [PromoCooldownDays] int NOT NULL DEFAULT 30;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [PromoDailyCap] int NOT NULL DEFAULT 100;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    ALTER TABLE [RetentionActionTypes] ADD [Code] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    CREATE TABLE [EmailSends] (
        [SendId] int NOT NULL IDENTITY,
        [ActionId] int NOT NULL,
        [CustomerId] int NOT NULL,
        [ToAddress] nvarchar(256) NOT NULL,
        [IntendedAddress] nvarchar(256) NOT NULL,
        [Subject] nvarchar(200) NOT NULL,
        [Body] nvarchar(max) NOT NULL,
        [GmailMessageId] nvarchar(64) NULL,
        [Status] nvarchar(12) NOT NULL,
        [Error] nvarchar(300) NULL,
        [TestMode] bit NOT NULL,
        [SentAt] datetime2 NOT NULL,
        [SentByUserId] nvarchar(450) NOT NULL,
        [SentByName] nvarchar(100) NOT NULL,
        [Attempts] smallint NOT NULL,
        CONSTRAINT [PK_EmailSends] PRIMARY KEY ([SendId]),
        CONSTRAINT [CK_EmailSends_Status] CHECK ([Status] IN (N'Sending', N'Sent', N'Failed')),
        CONSTRAINT [FK_EmailSends_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EmailSends_RetentionActions_ActionId] FOREIGN KEY ([ActionId]) REFERENCES [RetentionActions] ([ActionId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    CREATE TABLE [EmailTemplates] (
        [TemplateId] int NOT NULL IDENTITY,
        [Name] nvarchar(60) NOT NULL,
        [Subject] nvarchar(150) NOT NULL,
        [Body] nvarchar(4000) NOT NULL,
        [SortOrder] smallint NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_EmailTemplates] PRIMARY KEY ([TemplateId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    CREATE TABLE [GmailConnections] (
        [ConnectionId] int NOT NULL,
        [RefreshTokenEnc] nvarchar(1024) NOT NULL,
        [ConnectedAt] datetime2 NOT NULL,
        [ConnectedByName] nvarchar(100) NOT NULL,
        [Status] nvarchar(12) NOT NULL,
        [LastError] nvarchar(300) NULL,
        [LastErrorAt] datetime2 NULL,
        CONSTRAINT [PK_GmailConnections] PRIMARY KEY ([ConnectionId]),
        CONSTRAINT [CK_GmailConnections_Encrypted] CHECK ([RefreshTokenEnc] LIKE N'v1:%'),
        CONSTRAINT [CK_GmailConnections_SingleRow] CHECK ([ConnectionId] = 1),
        CONSTRAINT [CK_GmailConnections_Status] CHECK ([Status] IN (N'Connected', N'Expired'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    EXEC(N'UPDATE [RetentionActionTypes] SET [Code] = NULL
    WHERE [ActionTypeId] = 1;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    EXEC(N'UPDATE [RetentionActionTypes] SET [Code] = NULL
    WHERE [ActionTypeId] = 2;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    EXEC(N'UPDATE [RetentionActionTypes] SET [Code] = NULL
    WHERE [ActionTypeId] = 3;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    EXEC(N'UPDATE [RetentionActionTypes] SET [Code] = NULL
    WHERE [ActionTypeId] = 4;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    EXEC(N'UPDATE [RetentionActionTypes] SET [Code] = NULL
    WHERE [ActionTypeId] = 5;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    EXEC(N'UPDATE [RetentionActionTypes] SET [Code] = NULL
    WHERE [ActionTypeId] = 6;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    EXEC(N'UPDATE [TenantSettings] SET [PromoCooldownDays] = 30, [PromoDailyCap] = 100
    WHERE [SettingsId] = 1;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    EXEC(N'ALTER TABLE [TenantSettings] ADD CONSTRAINT [CK_TenantSettings_Promo] CHECK ([PromoCooldownDays] BETWEEN 7 AND 365 AND [PromoDailyCap] BETWEEN 1 AND 400)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_RetentionActionTypes_Code] ON [RetentionActionTypes] ([Code]) WHERE [Code] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EmailSends_ActionId] ON [EmailSends] ([ActionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    CREATE INDEX [IX_EmailSends_CustomerId_SentAt] ON [EmailSends] ([CustomerId], [SentAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    CREATE INDEX [IX_EmailSends_Status_SentAt] ON [EmailSends] ([Status], [SentAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EmailTemplates_Name] ON [EmailTemplates] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN

    IF EXISTS (SELECT 1 FROM dbo.RetentionActionTypes WHERE Name = N'Email offer')
        UPDATE dbo.RetentionActionTypes SET Code = N'EMAIL_OFFER', IsActive = 1 WHERE Name = N'Email offer';
    ELSE
        INSERT dbo.RetentionActionTypes (Name, SortOrder, IsActive, Code)
        SELECT N'Email offer', ISNULL(MAX(SortOrder), 0) + 1, 1, N'EMAIL_OFFER' FROM dbo.RetentionActionTypes;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN

    IF NOT EXISTS (SELECT 1 FROM dbo.EmailTemplates)
        INSERT dbo.EmailTemplates (Name, Subject, Body, SortOrder, IsActive) VALUES (N'We miss you',
            N'{FirstName}, a little something from {StoreName}',
            N'Hi {FirstName},' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
            N'It has been a while since your last visit. As thanks for choosing us for your {LastCategory}, here is an offer for your next one: show voucher {VoucherCode} at the counter until {ValidUntil}.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
            N'See you soon,' + CHAR(13) + CHAR(10) + N'{StoreName}', 1, 1);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206232119_RetentionEmail'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206232119_RetentionEmail', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050020_SaleFields'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'ItemName');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Purchases] ALTER COLUMN [ItemName] nvarchar(200) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050020_SaleFields'
)
BEGIN
    ALTER TABLE [Purchases] ADD [SerialNo] nvarchar(40) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050020_SaleFields'
)
BEGIN
    ALTER TABLE [Purchases] ADD [VoidNote] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050020_SaleFields'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211050020_SaleFields', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211061247_ConvertedReceipt'
)
BEGIN
    ALTER TABLE [Inquiries] ADD [ConvertedReceiptNo] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211061247_ConvertedReceipt'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211061247_ConvertedReceipt', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212020059_CustomerFieldsContract'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Customers]') AND [c].[name] = N'Address');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Customers] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Customers] DROP COLUMN [Address];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212020059_CustomerFieldsContract'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Customers]') AND [c].[name] = N'EmailAddress');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [Customers] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [Customers] ALTER COLUMN [EmailAddress] nvarchar(256) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212020059_CustomerFieldsContract'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Customers]') AND [c].[name] = N'CustomerName');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [Customers] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [Customers] ALTER COLUMN [CustomerName] nvarchar(200) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212020059_CustomerFieldsContract'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Customers]') AND [c].[name] = N'CustomerCode');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [Customers] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [Customers] ALTER COLUMN [CustomerCode] nvarchar(20) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212020059_CustomerFieldsContract'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Customers]') AND [c].[name] = N'ContactNumber');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [Customers] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [Customers] ALTER COLUMN [ContactNumber] nvarchar(11) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212020059_CustomerFieldsContract'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Customers_ContactNumber] ON [Customers] ([ContactNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212020059_CustomerFieldsContract'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Customers_CustomerCode] ON [Customers] ([CustomerCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212020059_CustomerFieldsContract'
)
BEGIN
    CREATE INDEX [IX_Customers_CustomerName] ON [Customers] ([CustomerName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212020059_CustomerFieldsContract'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212020059_CustomerFieldsContract', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    DECLARE @var6 nvarchar(max);
    SELECT @var6 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[StockCountLogs]') AND [c].[name] = N'CountedAt');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [StockCountLogs] DROP CONSTRAINT ' + @var6 + ';');
    ALTER TABLE [StockCountLogs] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CountedAt];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    DECLARE @var7 nvarchar(max);
    SELECT @var7 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RetentionActions]') AND [c].[name] = N'CreatedAt');
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [RetentionActions] DROP CONSTRAINT ' + @var7 + ';');
    ALTER TABLE [RetentionActions] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [OutcomeByUserId] nvarchar(450) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    DECLARE @var8 nvarchar(max);
    SELECT @var8 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'CreatedAt');
    IF @var8 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var8 + ';');
    ALTER TABLE [Purchases] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Purchases] ADD [ReceiptId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    DECLARE @var9 nvarchar(max);
    SELECT @var9 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Products]') AND [c].[name] = N'CreatedAt');
    IF @var9 IS NOT NULL EXEC(N'ALTER TABLE [Products] DROP CONSTRAINT ' + @var9 + ';');
    ALTER TABLE [Products] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    DECLARE @var10 nvarchar(max);
    SELECT @var10 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventories]') AND [c].[name] = N'LastUpdatedAt');
    IF @var10 IS NOT NULL EXEC(N'ALTER TABLE [Inventories] DROP CONSTRAINT ' + @var10 + ';');
    ALTER TABLE [Inventories] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [LastUpdatedAt];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    DECLARE @var11 nvarchar(max);
    SELECT @var11 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inquiries]') AND [c].[name] = N'CreatedAt');
    IF @var11 IS NOT NULL EXEC(N'ALTER TABLE [Inquiries] DROP CONSTRAINT ' + @var11 + ';');
    ALTER TABLE [Inquiries] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Inquiries] ADD [ConvertedReceiptId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [GmailConnections] ADD [ConnectedByUserId] nvarchar(450) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    DECLARE @var12 nvarchar(max);
    SELECT @var12 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Feedback]') AND [c].[name] = N'CreatedAt');
    IF @var12 IS NOT NULL EXEC(N'ALTER TABLE [Feedback] DROP CONSTRAINT ' + @var12 + ';');
    ALTER TABLE [Feedback] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    DECLARE @var13 nvarchar(max);
    SELECT @var13 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Customers]') AND [c].[name] = N'CreatedAt');
    IF @var13 IS NOT NULL EXEC(N'ALTER TABLE [Customers] DROP CONSTRAINT ' + @var13 + ';');
    ALTER TABLE [Customers] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Customers] ADD [EmailOptInByUserId] nvarchar(450) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    DECLARE @var14 nvarchar(max);
    SELECT @var14 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Complaints]') AND [c].[name] = N'CreatedAt');
    IF @var14 IS NOT NULL EXEC(N'ALTER TABLE [Complaints] DROP CONSTRAINT ' + @var14 + ';');
    ALTER TABLE [Complaints] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Complaints] ADD [ReceiptId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [CategoryKinds] (
        [Code] nvarchar(8) NOT NULL,
        [DisplayName] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_CategoryKinds] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [ComplaintPriorities] (
        [Code] nvarchar(6) NOT NULL,
        [DisplayName] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_ComplaintPriorities] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [ComplaintStatuses] (
        [Code] nvarchar(12) NOT NULL,
        [DisplayName] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_ComplaintStatuses] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [CustomFieldOptions] (
        [CustomFieldOptionId] int NOT NULL IDENTITY,
        [FieldId] int NOT NULL,
        [OptionValue] nvarchar(80) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_CustomFieldOptions] PRIMARY KEY ([CustomFieldOptionId]),
        CONSTRAINT [FK_CustomFieldOptions_CustomFields_FieldId] FOREIGN KEY ([FieldId]) REFERENCES [CustomFields] ([FieldId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [CustomFieldTypes] (
        [Code] nvarchar(8) NOT NULL,
        [DisplayName] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_CustomFieldTypes] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [EmailSendStatuses] (
        [Code] nvarchar(12) NOT NULL,
        [DisplayName] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_EmailSendStatuses] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [GmailConnectionStatuses] (
        [Code] nvarchar(12) NOT NULL,
        [DisplayName] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_GmailConnectionStatuses] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [InquiryChannels] (
        [Code] nvarchar(10) NOT NULL,
        [DisplayName] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_InquiryChannels] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [InquiryStatuses] (
        [Code] nvarchar(17) NOT NULL,
        [DisplayName] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_InquiryStatuses] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [InsightSources] (
        [Code] nvarchar(40) NOT NULL,
        [DisplayName] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_InsightSources] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [PaymentMethods] (
        [Code] nvarchar(15) NOT NULL,
        [DisplayName] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_PaymentMethods] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [RetentionStatuses] (
        [Code] nvarchar(20) NOT NULL,
        [DisplayName] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_RetentionStatuses] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [Users] (
        [UserId] nvarchar(450) NOT NULL,
        [Username] nvarchar(256) NOT NULL,
        [FullName] nvarchar(100) NOT NULL,
        [Role] nvarchar(30) NOT NULL,
        [BranchId] int NOT NULL DEFAULT 1,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        CONSTRAINT [PK_Users] PRIMARY KEY ([UserId]),
        CONSTRAINT [FK_Users_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [WaitlistStatuses] (
        [Code] nvarchar(14) NOT NULL,
        [DisplayName] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_WaitlistStatuses] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [ComplaintStatusChanges] (
        [ComplaintStatusChangeId] int NOT NULL IDENTITY,
        [ComplaintId] int NOT NULL,
        [FromStatus] nvarchar(12) NULL,
        [ToStatus] nvarchar(12) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [ChangedAt] datetime2 NOT NULL DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        [ChangedBy] nvarchar(450) NOT NULL,
        [ClientRowId] uniqueidentifier NULL,
        [SyncedAt] datetime2 NULL,
        CONSTRAINT [PK_ComplaintStatusChanges] PRIMARY KEY ([ComplaintStatusChangeId]),
        CONSTRAINT [FK_ComplaintStatusChanges_ComplaintStatuses_FromStatus] FOREIGN KEY ([FromStatus]) REFERENCES [ComplaintStatuses] ([Code]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ComplaintStatusChanges_ComplaintStatuses_ToStatus] FOREIGN KEY ([ToStatus]) REFERENCES [ComplaintStatuses] ([Code]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ComplaintStatusChanges_Complaints_ComplaintId] FOREIGN KEY ([ComplaintId]) REFERENCES [Complaints] ([ComplaintId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ComplaintStatusChanges_Users_ChangedBy] FOREIGN KEY ([ChangedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [InquiryStatusChanges] (
        [InquiryStatusChangeId] int NOT NULL IDENTITY,
        [InquiryId] int NOT NULL,
        [FromStatus] nvarchar(17) NULL,
        [ToStatus] nvarchar(17) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [ChangedAt] datetime2 NOT NULL DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        [ChangedBy] nvarchar(450) NOT NULL,
        [ClientRowId] uniqueidentifier NULL,
        [SyncedAt] datetime2 NULL,
        CONSTRAINT [PK_InquiryStatusChanges] PRIMARY KEY ([InquiryStatusChangeId]),
        CONSTRAINT [CK_InquiryStatusChanges_FromStatus] CHECK ([FromStatus] IS NULL OR [FromStatus] IN (N'Open', N'Waiting for Stock', N'Converted', N'Closed', N'Waiting', N'Contacted', N'Sold', N'Not interested')),
        CONSTRAINT [CK_InquiryStatusChanges_ToStatus] CHECK ([ToStatus] IN (N'Open', N'Waiting for Stock', N'Converted', N'Closed', N'Waiting', N'Contacted', N'Sold', N'Not interested')),
        CONSTRAINT [FK_InquiryStatusChanges_Inquiries_InquiryId] FOREIGN KEY ([InquiryId]) REFERENCES [Inquiries] ([InquiryId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InquiryStatusChanges_Users_ChangedBy] FOREIGN KEY ([ChangedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE TABLE [Receipts] (
        [ReceiptId] int NOT NULL IDENTITY,
        [BranchId] int NOT NULL DEFAULT 1,
        [CustomerId] int NOT NULL,
        [ReceiptNo] nvarchar(30) NOT NULL,
        [PurchaseDate] date NOT NULL,
        [PaymentMethod] nvarchar(15) NOT NULL DEFAULT N'Cash',
        [CreatedAt] datetime2 NOT NULL DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        [CreatedBy] nvarchar(450) NOT NULL,
        [ClientRowId] uniqueidentifier NULL,
        [SyncedAt] datetime2 NULL,
        CONSTRAINT [PK_Receipts] PRIMARY KEY ([ReceiptId]),
        CONSTRAINT [FK_Receipts_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Receipts_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Receipts_PaymentMethods_PaymentMethod] FOREIGN KEY ([PaymentMethod]) REFERENCES [PaymentMethods] ([Code]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Receipts_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[CategoryKinds]'))
        SET IDENTITY_INSERT [CategoryKinds] ON;
    EXEC(N'INSERT INTO [CategoryKinds] ([Code], [DisplayName], [SortOrder])
    VALUES (N''Product'', N''Product'', CAST(1 AS smallint)),
    (N''Service'', N''Service'', CAST(2 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[CategoryKinds]'))
        SET IDENTITY_INSERT [CategoryKinds] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[ComplaintPriorities]'))
        SET IDENTITY_INSERT [ComplaintPriorities] ON;
    EXEC(N'INSERT INTO [ComplaintPriorities] ([Code], [DisplayName], [SortOrder])
    VALUES (N''High'', N''High'', CAST(3 AS smallint)),
    (N''Low'', N''Low'', CAST(1 AS smallint)),
    (N''Medium'', N''Medium'', CAST(2 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[ComplaintPriorities]'))
        SET IDENTITY_INSERT [ComplaintPriorities] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[ComplaintStatuses]'))
        SET IDENTITY_INSERT [ComplaintStatuses] ON;
    EXEC(N'INSERT INTO [ComplaintStatuses] ([Code], [DisplayName], [SortOrder])
    VALUES (N''In Progress'', N''In Progress'', CAST(2 AS smallint)),
    (N''Open'', N''Open'', CAST(1 AS smallint)),
    (N''Resolved'', N''Resolved'', CAST(3 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[ComplaintStatuses]'))
        SET IDENTITY_INSERT [ComplaintStatuses] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[CustomFieldTypes]'))
        SET IDENTITY_INSERT [CustomFieldTypes] ON;
    EXEC(N'INSERT INTO [CustomFieldTypes] ([Code], [DisplayName], [SortOrder])
    VALUES (N''Choice'', N''Choice'', CAST(4 AS smallint)),
    (N''Date'', N''Date'', CAST(3 AS smallint)),
    (N''Number'', N''Number'', CAST(2 AS smallint)),
    (N''Text'', N''Text'', CAST(1 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[CustomFieldTypes]'))
        SET IDENTITY_INSERT [CustomFieldTypes] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[EmailSendStatuses]'))
        SET IDENTITY_INSERT [EmailSendStatuses] ON;
    EXEC(N'INSERT INTO [EmailSendStatuses] ([Code], [DisplayName], [SortOrder])
    VALUES (N''Failed'', N''Failed'', CAST(3 AS smallint)),
    (N''Sending'', N''Sending'', CAST(1 AS smallint)),
    (N''Sent'', N''Sent'', CAST(2 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[EmailSendStatuses]'))
        SET IDENTITY_INSERT [EmailSendStatuses] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[GmailConnectionStatuses]'))
        SET IDENTITY_INSERT [GmailConnectionStatuses] ON;
    EXEC(N'INSERT INTO [GmailConnectionStatuses] ([Code], [DisplayName], [SortOrder])
    VALUES (N''Connected'', N''Connected'', CAST(1 AS smallint)),
    (N''Expired'', N''Expired'', CAST(2 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[GmailConnectionStatuses]'))
        SET IDENTITY_INSERT [GmailConnectionStatuses] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[InquiryChannels]'))
        SET IDENTITY_INSERT [InquiryChannels] ON;
    EXEC(N'INSERT INTO [InquiryChannels] ([Code], [DisplayName], [SortOrder])
    VALUES (N''Chat'', N''Chat'', CAST(3 AS smallint)),
    (N''Email'', N''Email'', CAST(4 AS smallint)),
    (N''Phone'', N''Phone'', CAST(2 AS smallint)),
    (N''Walk-in'', N''Walk-in'', CAST(1 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[InquiryChannels]'))
        SET IDENTITY_INSERT [InquiryChannels] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[InquiryStatuses]'))
        SET IDENTITY_INSERT [InquiryStatuses] ON;
    EXEC(N'INSERT INTO [InquiryStatuses] ([Code], [DisplayName], [SortOrder])
    VALUES (N''Closed'', N''Closed'', CAST(4 AS smallint)),
    (N''Converted'', N''Converted'', CAST(3 AS smallint)),
    (N''Open'', N''Open'', CAST(1 AS smallint)),
    (N''Waiting for Stock'', N''Waiting for Stock'', CAST(2 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[InquiryStatuses]'))
        SET IDENTITY_INSERT [InquiryStatuses] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[InsightSources]'))
        SET IDENTITY_INSERT [InsightSources] ON;
    EXEC(N'INSERT INTO [InsightSources] ([Code], [DisplayName], [SortOrder])
    VALUES (N''Active customers'', N''Active customers'', CAST(1 AS smallint)),
    (N''At-risk customers'', N''At-risk customers'', CAST(6 AS smallint)),
    (N''Average rating'', N''Average rating'', CAST(5 AS smallint)),
    (N''Complaint resolution'', N''Complaint resolution'', CAST(4 AS smallint)),
    (N''Graph 1'', N''Graph 1'', CAST(8 AS smallint)),
    (N''Graph 2'', N''Graph 2'', CAST(9 AS smallint)),
    (N''Graph 3'', N''Graph 3'', CAST(10 AS smallint)),
    (N''Graph 4'', N''Graph 4'', CAST(11 AS smallint)),
    (N''Graph 5'', N''Graph 5'', CAST(12 AS smallint)),
    (N''Graph 6'', N''Graph 6'', CAST(13 AS smallint)),
    (N''Inquiry conversion'', N''Inquiry conversion'', CAST(3 AS smallint)),
    (N''Repeat customer rate'', N''Repeat customer rate'', CAST(2 AS smallint)),
    (N''Retention success'', N''Retention success'', CAST(7 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[InsightSources]'))
        SET IDENTITY_INSERT [InsightSources] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[PaymentMethods]'))
        SET IDENTITY_INSERT [PaymentMethods] ON;
    EXEC(N'INSERT INTO [PaymentMethods] ([Code], [DisplayName], [SortOrder])
    VALUES (N''Bank Transfer'', N''Bank Transfer'', CAST(4 AS smallint)),
    (N''Card'', N''Card'', CAST(2 AS smallint)),
    (N''Cash'', N''Cash'', CAST(1 AS smallint)),
    (N''E-Wallet'', N''E-Wallet'', CAST(3 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[PaymentMethods]'))
        SET IDENTITY_INSERT [PaymentMethods] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[RetentionStatuses]'))
        SET IDENTITY_INSERT [RetentionStatuses] ON;
    EXEC(N'INSERT INTO [RetentionStatuses] ([Code], [DisplayName], [SortOrder])
    VALUES (N''Lost'', N''Lost'', CAST(4 AS smallint)),
    (N''No response'', N''No response'', CAST(3 AS smallint)),
    (N''Pending'', N''Pending'', CAST(1 AS smallint)),
    (N''Retained'', N''Retained'', CAST(2 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[RetentionStatuses]'))
        SET IDENTITY_INSERT [RetentionStatuses] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[WaitlistStatuses]'))
        SET IDENTITY_INSERT [WaitlistStatuses] ON;
    EXEC(N'INSERT INTO [WaitlistStatuses] ([Code], [DisplayName], [SortOrder])
    VALUES (N''Contacted'', N''Contacted'', CAST(2 AS smallint)),
    (N''Not interested'', N''Not interested'', CAST(4 AS smallint)),
    (N''Sold'', N''Sold'', CAST(3 AS smallint)),
    (N''Waiting'', N''Waiting'', CAST(1 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[WaitlistStatuses]'))
        SET IDENTITY_INSERT [WaitlistStatuses] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_StockCountLogs_CountedBy] ON [StockCountLogs] ([CountedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_AssignedToUserId] ON [RetentionActions] ([AssignedToUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_CreatedByUserId] ON [RetentionActions] ([CreatedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_InsightSource] ON [RetentionActions] ([InsightSource]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_OutcomeByUserId] ON [RetentionActions] ([OutcomeByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Purchases_CreatedBy] ON [Purchases] ([CreatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Purchases_PaymentMethod] ON [Purchases] ([PaymentMethod]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Purchases_ReceiptId_IsVoided] ON [Purchases] ([ReceiptId], [IsVoided]) INCLUDE ([Amount]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Purchases_VoidedBy] ON [Purchases] ([VoidedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_ProductCategories_Kind] ON [ProductCategories] ([Kind]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Inquiries_Channel] ON [Inquiries] ([Channel]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Inquiries_ConvertedReceiptId] ON [Inquiries] ([ConvertedReceiptId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Inquiries_CreatedBy] ON [Inquiries] ([CreatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Inquiries_Status] ON [Inquiries] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Inquiries_WaitlistStatus] ON [Inquiries] ([WaitlistStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_GmailConnections_ConnectedByUserId] ON [GmailConnections] ([ConnectedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_GmailConnections_Status] ON [GmailConnections] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Feedback_CreatedBy] ON [Feedback] ([CreatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_EmailSends_SentByUserId] ON [EmailSends] ([SentByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_CustomFields_FieldType] ON [CustomFields] ([FieldType]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Customers_EmailOptInByUserId] ON [Customers] ([EmailOptInByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Complaints_CreatedBy] ON [Complaints] ([CreatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Complaints_Priority] ON [Complaints] ([Priority]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Complaints_ReceiptId] ON [Complaints] ([ReceiptId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Complaints_ResolvedBy] ON [Complaints] ([ResolvedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Complaints_Status] ON [Complaints] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Branches_BranchName] ON [Branches] ([BranchName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_ComplaintStatusChanges_ChangedBy] ON [ComplaintStatusChanges] ([ChangedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_ComplaintStatusChanges_ComplaintId_ChangedAt] ON [ComplaintStatusChanges] ([ComplaintId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_ComplaintStatusChanges_FromStatus] ON [ComplaintStatusChanges] ([FromStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_ComplaintStatusChanges_ToStatus] ON [ComplaintStatusChanges] ([ToStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_ComplaintStatusChanges_ClientRowId] ON [ComplaintStatusChanges] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_CustomFieldOptions_FieldId_OptionValue] ON [CustomFieldOptions] ([FieldId], [OptionValue]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_InquiryStatusChanges_ChangedBy] ON [InquiryStatusChanges] ([ChangedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_InquiryStatusChanges_InquiryId_ChangedAt] ON [InquiryStatusChanges] ([InquiryId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_InquiryStatusChanges_ClientRowId] ON [InquiryStatusChanges] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Receipts_BranchId_PurchaseDate] ON [Receipts] ([BranchId], [PurchaseDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Receipts_CreatedBy] ON [Receipts] ([CreatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Receipts_CustomerId_PurchaseDate] ON [Receipts] ([CustomerId], [PurchaseDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Receipts_PaymentMethod] ON [Receipts] ([PaymentMethod]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_Receipts_ClientRowId] ON [Receipts] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Receipts_ReceiptNo] ON [Receipts] ([ReceiptNo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE INDEX [IX_Users_BranchId] ON [Users] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Users_Username] ON [Users] ([Username]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    EXEC(N'
    WITH raw_users AS (
        SELECT CreatedBy AS UserId, CreatedByName AS FullName FROM dbo.Purchases WHERE CreatedBy IS NOT NULL AND CreatedBy <> N'''' AND CreatedBy <> N''demo-seed''
        UNION ALL SELECT VoidedBy, NULL FROM dbo.Purchases WHERE VoidedBy IS NOT NULL AND VoidedBy <> N'''' AND VoidedBy <> N''demo-seed''
        UNION ALL SELECT CreatedBy, CreatedByName FROM dbo.Inquiries WHERE CreatedBy IS NOT NULL AND CreatedBy <> N'''' AND CreatedBy <> N''demo-seed''
        UNION ALL SELECT CreatedBy, CreatedByName FROM dbo.Complaints WHERE CreatedBy IS NOT NULL AND CreatedBy <> N'''' AND CreatedBy <> N''demo-seed''
        UNION ALL SELECT ResolvedBy, ResolvedByName FROM dbo.Complaints WHERE ResolvedBy IS NOT NULL AND ResolvedBy <> N'''' AND ResolvedBy <> N''demo-seed''
        UNION ALL SELECT CreatedBy, CreatedByName FROM dbo.Feedback WHERE CreatedBy IS NOT NULL AND CreatedBy <> N'''' AND CreatedBy <> N''demo-seed''
        UNION ALL SELECT ChangedBy, ChangedByName FROM dbo.StatusChanges WHERE ChangedBy IS NOT NULL AND ChangedBy <> N'''' AND ChangedBy <> N''demo-seed''
        UNION ALL SELECT CountedBy, CountedByName FROM dbo.StockCountLogs WHERE CountedBy IS NOT NULL AND CountedBy <> N'''' AND CountedBy <> N''demo-seed''
        UNION ALL SELECT AssignedToUserId, AssignedToName FROM dbo.RetentionActions WHERE AssignedToUserId IS NOT NULL AND AssignedToUserId <> N'''' AND AssignedToUserId <> N''demo-seed''
        UNION ALL SELECT CreatedByUserId, CreatedByName FROM dbo.RetentionActions WHERE CreatedByUserId IS NOT NULL AND CreatedByUserId <> N'''' AND CreatedByUserId <> N''demo-seed''
        UNION ALL SELECT SentByUserId, SentByName FROM dbo.EmailSends WHERE SentByUserId IS NOT NULL AND SentByUserId <> N'''' AND SentByUserId <> N''demo-seed''
    ),
    grouped AS (
        SELECT UserId,
               COALESCE(
                   NULLIF(MAX(CASE WHEN FullName IS NOT NULL AND LTRIM(RTRIM(FullName)) <> N'''' THEN LTRIM(RTRIM(FullName)) END), N''''),
                   UserId
               ) AS FullName
        FROM raw_users
        GROUP BY UserId
    )
    INSERT INTO dbo.Users (UserId, Username, FullName, Role, BranchId, IsActive, CreatedAt)
    SELECT g.UserId,
           g.UserId,
           LEFT(g.FullName, 100),
           N''Staff'',
           1,
           CAST(1 AS bit),
           DATEADD(HOUR, 8, SYSUTCDATETIME())
    FROM grouped g
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Users u WHERE u.UserId = g.UserId);

    -- Remap legacy ''demo-seed'' rows to their real staff UserId using the stored display name
    UPDATE p SET p.CreatedBy = u.UserId
    FROM dbo.Purchases p
    JOIN dbo.Users u ON u.FullName = p.CreatedByName
    WHERE p.CreatedBy = N''demo-seed'';

    UPDATE q SET q.CreatedBy = u.UserId
    FROM dbo.Inquiries q
    JOIN dbo.Users u ON u.FullName = q.CreatedByName
    WHERE q.CreatedBy = N''demo-seed'';

    UPDATE c SET c.CreatedBy = u.UserId
    FROM dbo.Complaints c
    JOIN dbo.Users u ON u.FullName = c.CreatedByName
    WHERE c.CreatedBy = N''demo-seed'';

    UPDATE c SET c.ResolvedBy = u.UserId
    FROM dbo.Complaints c
    JOIN dbo.Users u ON u.FullName = c.ResolvedByName
    WHERE c.ResolvedBy = N''demo-seed'';

    UPDATE f SET f.CreatedBy = u.UserId
    FROM dbo.Feedback f
    JOIN dbo.Users u ON u.FullName = f.CreatedByName
    WHERE f.CreatedBy = N''demo-seed'';

    -- Fallback only if any unmapped ''demo-seed'' reference remains
    IF EXISTS (
        SELECT 1 FROM dbo.Purchases WHERE CreatedBy = N''demo-seed'' OR VoidedBy = N''demo-seed''
        UNION ALL SELECT 1 FROM dbo.Inquiries WHERE CreatedBy = N''demo-seed''
        UNION ALL SELECT 1 FROM dbo.Complaints WHERE CreatedBy = N''demo-seed'' OR ResolvedBy = N''demo-seed''
        UNION ALL SELECT 1 FROM dbo.Feedback WHERE CreatedBy = N''demo-seed''
    ) AND NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = N''demo-seed'')
    BEGIN
        INSERT INTO dbo.Users (UserId, Username, FullName, Role, BranchId, IsActive, CreatedAt)
        VALUES (N''demo-seed'', N''demo-seed'', N''Demo Seed'', N''Staff'', 1, 0, DATEADD(HOUR, 8, SYSUTCDATETIME()));
    END;

    -- Backfill new nullable UserId FK columns by matching existing display names (or IDs)
    UPDATE c
    SET c.EmailOptInByUserId = u.UserId
    FROM dbo.Customers c
    CROSS APPLY (
        SELECT TOP (1) u.UserId FROM dbo.Users u
        WHERE u.UserId = c.EmailOptInBy OR u.FullName = c.EmailOptInBy
        ORDER BY u.IsActive DESC, u.UserId
    ) u
    WHERE c.EmailOptInBy IS NOT NULL AND c.EmailOptInByUserId IS NULL;

    UPDATE r
    SET r.OutcomeByUserId = u.UserId
    FROM dbo.RetentionActions r
    CROSS APPLY (
        SELECT TOP (1) u.UserId FROM dbo.Users u
        WHERE u.UserId = r.OutcomeByName OR u.FullName = r.OutcomeByName
        ORDER BY u.IsActive DESC, u.UserId
    ) u
    WHERE r.OutcomeByName IS NOT NULL AND r.OutcomeByUserId IS NULL;

    UPDATE g
    SET g.ConnectedByUserId = u.UserId
    FROM dbo.GmailConnections g
    CROSS APPLY (
        SELECT TOP (1) u.UserId FROM dbo.Users u
        WHERE u.UserId = g.ConnectedByName OR u.FullName = g.ConnectedByName
        ORDER BY u.IsActive DESC, u.UserId
    ) u
    WHERE g.ConnectedByName IS NOT NULL AND g.ConnectedByUserId IS NULL;

    -- D1: Guard against NULL ReceiptNo or header conflicts before backfilling dbo.Receipts
    IF EXISTS (SELECT 1 FROM dbo.Purchases WHERE ReceiptNo IS NULL OR LTRIM(RTRIM(ReceiptNo)) = N'''')
        THROW 51001, N''R6 backfill aborted: Purchases contains NULL or blank ReceiptNo.'', 1;

    IF EXISTS (
        SELECT ReceiptNo
        FROM dbo.Purchases
        GROUP BY ReceiptNo
        HAVING COUNT(DISTINCT CustomerId) > 1
            OR COUNT(DISTINCT BranchId) > 1
            OR COUNT(DISTINCT PurchaseDate) > 1
            OR COUNT(DISTINCT PaymentMethod) > 1
            OR COUNT(DISTINCT CreatedBy) > 1
    )
        THROW 51002, N''R6 backfill aborted: Purchases contains receipt lines with conflicting header attributes.'', 1;

    INSERT INTO dbo.Receipts (BranchId, CustomerId, ReceiptNo, PurchaseDate, PaymentMethod, CreatedAt, CreatedBy, ClientRowId, SyncedAt)
    SELECT MIN(p.BranchId),
           MIN(p.CustomerId),
           p.ReceiptNo,
           MIN(p.PurchaseDate),
           MIN(p.PaymentMethod),
           MIN(p.CreatedAt),
           MIN(p.CreatedBy),
           NULL,
           MIN(p.SyncedAt)
    FROM dbo.Purchases p
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Receipts r WHERE r.ReceiptNo = p.ReceiptNo)
    GROUP BY p.ReceiptNo;

    UPDATE p
    SET p.ReceiptId = r.ReceiptId
    FROM dbo.Purchases p
    JOIN dbo.Receipts r ON r.ReceiptNo = p.ReceiptNo
    WHERE p.ReceiptId IS NULL;

    IF EXISTS (SELECT 1 FROM dbo.Purchases WHERE ReceiptId IS NULL)
        THROW 51003, N''R6 backfill aborted: Purchases.ReceiptId still contains NULL rows.'', 1;

    DECLARE @sumBefore decimal(18,2) = ISNULL((SELECT SUM(Amount) FROM dbo.Purchases), 0);
    DECLARE @sumAfter  decimal(18,2) = ISNULL((SELECT SUM(p.Amount) FROM dbo.Purchases p JOIN dbo.Receipts r ON r.ReceiptId = p.ReceiptId), 0);
    IF @sumBefore <> @sumAfter
        THROW 51004, N''R6 backfill aborted: Receipt/Purchase total Amount reconciliation mismatch.'', 1;

    -- D5: Backfill Inquiries.ConvertedReceiptId and Complaints.ReceiptId
    UPDATE q
    SET q.ConvertedReceiptId = r.ReceiptId
    FROM dbo.Inquiries q
    JOIN dbo.Receipts r ON r.ReceiptNo = q.ConvertedReceiptNo
    WHERE q.ConvertedReceiptNo IS NOT NULL AND q.ConvertedReceiptId IS NULL;

    IF EXISTS (SELECT 1 FROM dbo.Inquiries WHERE ConvertedReceiptNo IS NOT NULL AND ConvertedReceiptId IS NULL)
        THROW 51005, N''R6 backfill aborted: Inquiries.ConvertedReceiptNo has an unmatched receipt.'', 1;

    UPDATE c
    SET c.ReceiptId = r.ReceiptId
    FROM dbo.Complaints c
    JOIN dbo.Receipts r ON r.ReceiptNo = c.ReceiptNo
    WHERE c.ReceiptNo IS NOT NULL AND c.ReceiptId IS NULL;

    IF EXISTS (SELECT 1 FROM dbo.Complaints WHERE ReceiptNo IS NOT NULL AND ReceiptId IS NULL)
        THROW 51006, N''R6 backfill aborted: Complaints.ReceiptNo has an unmatched receipt.'', 1;

    -- D4: Backfill InquiryStatusChanges and ComplaintStatusChanges from StatusChanges
    INSERT INTO dbo.InquiryStatusChanges (InquiryId, FromStatus, ToStatus, Notes, ChangedAt, ChangedBy, ClientRowId, SyncedAt)
    SELECT s.RecordId, s.FromStatus, s.ToStatus, s.Notes, s.ChangedAt, s.ChangedBy, s.ClientRowId, s.SyncedAt
    FROM dbo.StatusChanges s
    JOIN dbo.Inquiries q ON q.InquiryId = s.RecordId
    WHERE s.RecordKind = N''Inquiry'';

    INSERT INTO dbo.ComplaintStatusChanges (ComplaintId, FromStatus, ToStatus, Notes, ChangedAt, ChangedBy, ClientRowId, SyncedAt)
    SELECT s.RecordId, s.FromStatus, s.ToStatus, s.Notes, s.ChangedAt, s.ChangedBy, s.ClientRowId, s.SyncedAt
    FROM dbo.StatusChanges s
    JOIN dbo.Complaints c ON c.ComplaintId = s.RecordId
    WHERE s.RecordKind = N''Complaint'';

    -- D6: Backfill CustomFieldOptions from pipe-delimited CustomFields.Choices (version-safe recursive splitter)
    WITH split_choices AS (
        SELECT f.FieldId,
               CAST(1 AS smallint) AS SortOrder,
               CASE WHEN CHARINDEX(N''|'', f.Choices) > 0
                    THEN LTRIM(RTRIM(LEFT(f.Choices, CHARINDEX(N''|'', f.Choices) - 1)))
                    ELSE LTRIM(RTRIM(f.Choices)) END AS OptionValue,
               CASE WHEN CHARINDEX(N''|'', f.Choices) > 0
                    THEN SUBSTRING(f.Choices, CHARINDEX(N''|'', f.Choices) + 1, LEN(f.Choices))
                    ELSE NULL END AS Rest
        FROM dbo.CustomFields f
        WHERE f.FieldType = N''Choice'' AND f.Choices IS NOT NULL AND LTRIM(RTRIM(f.Choices)) <> N''''
        UNION ALL
        SELECT s.FieldId,
               CAST(s.SortOrder + 1 AS smallint),
               CASE WHEN CHARINDEX(N''|'', s.Rest) > 0
                    THEN LTRIM(RTRIM(LEFT(s.Rest, CHARINDEX(N''|'', s.Rest) - 1)))
                    ELSE LTRIM(RTRIM(s.Rest)) END,
               CASE WHEN CHARINDEX(N''|'', s.Rest) > 0
                    THEN SUBSTRING(s.Rest, CHARINDEX(N''|'', s.Rest) + 1, LEN(s.Rest))
                    ELSE NULL END
        FROM split_choices s
        WHERE s.Rest IS NOT NULL AND LTRIM(RTRIM(s.Rest)) <> N''''
    )
    INSERT INTO dbo.CustomFieldOptions (FieldId, OptionValue, SortOrder)
    SELECT s.FieldId, LEFT(s.OptionValue, 80), s.SortOrder
    FROM split_choices s
    WHERE s.OptionValue <> N''''
      AND NOT EXISTS (
          SELECT 1 FROM dbo.CustomFieldOptions o
          WHERE o.FieldId = s.FieldId AND o.OptionValue = LEFT(s.OptionValue, 80)
      )
    OPTION (MAXRECURSION 100);');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Complaints] ADD CONSTRAINT [FK_Complaints_ComplaintPriorities_Priority] FOREIGN KEY ([Priority]) REFERENCES [ComplaintPriorities] ([Code]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Complaints] ADD CONSTRAINT [FK_Complaints_ComplaintStatuses_Status] FOREIGN KEY ([Status]) REFERENCES [ComplaintStatuses] ([Code]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Complaints] ADD CONSTRAINT [FK_Complaints_Receipts_ReceiptId] FOREIGN KEY ([ReceiptId]) REFERENCES [Receipts] ([ReceiptId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Complaints] ADD CONSTRAINT [FK_Complaints_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Complaints] ADD CONSTRAINT [FK_Complaints_Users_ResolvedBy] FOREIGN KEY ([ResolvedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Customers] ADD CONSTRAINT [FK_Customers_Users_EmailOptInByUserId] FOREIGN KEY ([EmailOptInByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [CustomFields] ADD CONSTRAINT [FK_CustomFields_CustomFieldTypes_FieldType] FOREIGN KEY ([FieldType]) REFERENCES [CustomFieldTypes] ([Code]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [EmailSends] ADD CONSTRAINT [FK_EmailSends_EmailSendStatuses_Status] FOREIGN KEY ([Status]) REFERENCES [EmailSendStatuses] ([Code]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [EmailSends] ADD CONSTRAINT [FK_EmailSends_Users_SentByUserId] FOREIGN KEY ([SentByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Feedback] ADD CONSTRAINT [FK_Feedback_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [GmailConnections] ADD CONSTRAINT [FK_GmailConnections_GmailConnectionStatuses_Status] FOREIGN KEY ([Status]) REFERENCES [GmailConnectionStatuses] ([Code]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [GmailConnections] ADD CONSTRAINT [FK_GmailConnections_Users_ConnectedByUserId] FOREIGN KEY ([ConnectedByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Inquiries] ADD CONSTRAINT [FK_Inquiries_InquiryChannels_Channel] FOREIGN KEY ([Channel]) REFERENCES [InquiryChannels] ([Code]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Inquiries] ADD CONSTRAINT [FK_Inquiries_InquiryStatuses_Status] FOREIGN KEY ([Status]) REFERENCES [InquiryStatuses] ([Code]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Inquiries] ADD CONSTRAINT [FK_Inquiries_Receipts_ConvertedReceiptId] FOREIGN KEY ([ConvertedReceiptId]) REFERENCES [Receipts] ([ReceiptId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Inquiries] ADD CONSTRAINT [FK_Inquiries_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Inquiries] ADD CONSTRAINT [FK_Inquiries_WaitlistStatuses_WaitlistStatus] FOREIGN KEY ([WaitlistStatus]) REFERENCES [WaitlistStatuses] ([Code]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [ProductCategories] ADD CONSTRAINT [FK_ProductCategories_CategoryKinds_Kind] FOREIGN KEY ([Kind]) REFERENCES [CategoryKinds] ([Code]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Purchases] ADD CONSTRAINT [FK_Purchases_PaymentMethods_PaymentMethod] FOREIGN KEY ([PaymentMethod]) REFERENCES [PaymentMethods] ([Code]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Purchases] ADD CONSTRAINT [FK_Purchases_Receipts_ReceiptId] FOREIGN KEY ([ReceiptId]) REFERENCES [Receipts] ([ReceiptId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Purchases] ADD CONSTRAINT [FK_Purchases_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [Purchases] ADD CONSTRAINT [FK_Purchases_Users_VoidedBy] FOREIGN KEY ([VoidedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD CONSTRAINT [FK_RetentionActions_InsightSources_InsightSource] FOREIGN KEY ([InsightSource]) REFERENCES [InsightSources] ([Code]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD CONSTRAINT [FK_RetentionActions_RetentionStatuses_Status] FOREIGN KEY ([Status]) REFERENCES [RetentionStatuses] ([Code]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD CONSTRAINT [FK_RetentionActions_Users_AssignedToUserId] FOREIGN KEY ([AssignedToUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD CONSTRAINT [FK_RetentionActions_Users_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD CONSTRAINT [FK_RetentionActions_Users_OutcomeByUserId] FOREIGN KEY ([OutcomeByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    ALTER TABLE [StockCountLogs] ADD CONSTRAINT [FK_StockCountLogs_Users_CountedBy] FOREIGN KEY ([CountedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN

    DECLARE @renSql nvarchar(max) = N'';
    SELECT @renSql += N'EXEC sp_rename N''dbo.' + QUOTENAME(dc.name) + N''', N''DF_' + t.name + N'_' + c.name + N''', N''OBJECT'';' + CHAR(10)
    FROM sys.default_constraints dc
    JOIN sys.tables t ON t.object_id = dc.parent_object_id
    JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
    WHERE dc.name LIKE N'DF[_][_]%'
      AND t.name NOT LIKE N'[_][_]%';
    IF LEN(@renSql) > 0 EXEC sp_executesql @renSql;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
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
            INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, ReorderLevel, LastUpdatedAt)
            VALUES (@ProductId, @BranchId, @Quantity, 0, @At);
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    EXEC(N'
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
        INSERT dbo.Purchases (ReceiptId, BranchId, CustomerId, ReceiptNo, ProductId, ItemName, CategoryId, Quantity, Amount,
                              PaymentMethod, PurchaseDate, IsVoided, CreatedAt, CreatedBy, CreatedByName)
        VALUES (@ReceiptId, @BranchId, @CustomerId, @ReceiptNo, @ProductId, @ItemName, @CategoryId, @Quantity, @Amount,
                @PaymentMethod, @PurchaseDate, 0, @At, @CreatedBy, @CreatedByName);
        DECLARE @PurchaseId int = SCOPE_IDENTITY();
        UPDATE dbo.Inquiries
        SET WaitlistStatus = N''Sold'', WaitlistUpdatedAt = @At, Status = N''Converted'',
            ConvertedReceiptId = @ReceiptId, ConvertedReceiptNo = @ReceiptNo
        WHERE CustomerId = @CustomerId AND ProductId = @ProductId AND WaitlistStatus IN (N''Waiting'', N''Contacted'');
        DECLARE @WaitlistClosed int = @@ROWCOUNT;
        COMMIT;
        SELECT @PurchaseId AS PurchaseId, @WaitlistClosed AS WaitlistClosed;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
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
            @ProductId = ProductId, @BranchId = BranchId, @Quantity = Quantity, @ReceiptId = ReceiptId
        WHERE PurchaseId = @PurchaseId AND IsVoided = 0;
        IF @@ROWCOUNT = 0
        BEGIN
            ROLLBACK;
            THROW 50011, N''This purchase does not exist or is already voided.'', 1;
        END;
        IF @ReceiptId IS NOT NULL
            SELECT @BranchId = BranchId FROM dbo.Receipts WHERE ReceiptId = @ReceiptId;
        IF @ProductId IS NOT NULL AND NOT EXISTS (
            SELECT 1 FROM dbo.Products p JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
            WHERE p.ProductId = @ProductId AND c.Kind = N''Service'')
            EXEC dbo.usp_AddToStock @ProductId, @BranchId, @Quantity;
        COMMIT;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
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
            INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, ReorderLevel, LastUpdatedAt)
            VALUES (@ProductId, @BranchId, @QtyOnHand, 0, @At);
        COMMIT;
        SELECT q.InquiryId, q.CustomerId, c.CustomerName, c.ContactNumber, c.EmailAddress, q.Subject, q.CreatedAt, q.WaitlistStatus
        FROM dbo.Inquiries q
        JOIN dbo.Customers c ON c.CustomerId = q.CustomerId
        WHERE @QtyOnHand > 0 AND q.ProductId = @ProductId AND q.BranchId = @BranchId
          AND q.WaitlistStatus IN (N''Waiting'', N''Contacted'')
        ORDER BY q.CreatedAt;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    EXEC(N'
    CREATE OR ALTER VIEW dbo.vw_CustomerRisk
    AS
    /*
      R6 (D1 + D11): reads normalized Receipts + Purchases lines and uses store time (UTC+08:00).
    */
    WITH cfg AS (
        SELECT TOP (1) * FROM dbo.TenantSettings WHERE SettingsId = 1
    ),
    today AS (
        SELECT CAST(DATEADD(HOUR, 8, SYSUTCDATETIME()) AS date) AS T
    ),
    receipts AS (
        SELECT r.CustomerId, r.ReceiptNo AS Receipt,
               r.PurchaseDate AS SaleDate, SUM(p.Amount) AS Amount
        FROM dbo.Receipts r
        JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
        WHERE p.IsVoided = 0
        GROUP BY r.CustomerId, r.ReceiptNo, r.PurchaseDate
    ),
    receiptGaps AS (
        SELECT r.CustomerId, r.SaleDate, r.Amount,
               DATEDIFF(day, LAG(r.SaleDate) OVER (PARTITION BY r.CustomerId ORDER BY r.SaleDate, r.Receipt), r.SaleDate) AS Gap
        FROM receipts r
    ),
    buyers AS (
        SELECT g.CustomerId, MIN(g.SaleDate) AS FirstSaleAt, MAX(g.SaleDate) AS LastSaleAt, COUNT(*) AS Receipts,
               SUM(g.Amount) AS LifetimeValue, AVG(CAST(g.Gap AS decimal(9, 1))) AS PersonalGap
        FROM receiptGaps g
        JOIN dbo.Customers c ON c.CustomerId = g.CustomerId AND c.IsActive = 1
        GROUP BY g.CustomerId
    ),
    categoryDays AS (
        SELECT DISTINCT r.CustomerId, p.CategoryId, r.PurchaseDate
        FROM dbo.Receipts r
        JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
        WHERE p.IsVoided = 0
    ),
    categoryGaps AS (
        SELECT d.CategoryId,
               DATEDIFF(day, LAG(d.PurchaseDate) OVER (PARTITION BY d.CustomerId, d.CategoryId ORDER BY d.PurchaseDate), d.PurchaseDate) AS Gap
        FROM categoryDays d
    ),
    categoryCycle AS (
        SELECT g.CategoryId, AVG(CAST(g.Gap AS decimal(9, 1))) AS Gap
        FROM categoryGaps g
        WHERE g.Gap IS NOT NULL
        GROUP BY g.CategoryId
    ),
    lastCategory AS (
        SELECT x.CustomerId, x.CategoryId
        FROM (SELECT r.CustomerId, p.CategoryId,
                     ROW_NUMBER() OVER (PARTITION BY r.CustomerId ORDER BY r.PurchaseDate DESC, p.PurchaseId DESC) AS n
              FROM dbo.Receipts r
              JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
              WHERE p.IsVoided = 0) x
        WHERE x.n = 1
    ),
    ratings AS (
        SELECT f.CustomerId, CAST(f.Rating AS decimal(4, 2)) AS Rating,
               ROW_NUMBER() OVER (PARTITION BY f.CustomerId ORDER BY f.CreatedAt DESC, f.FeedbackId DESC) AS n
        FROM dbo.Feedback f
    ),
    recentRating AS (
        SELECT r.CustomerId, AVG(r.Rating) AS AvgRating, COUNT(*) AS Ratings
        FROM ratings r CROSS JOIN cfg
        WHERE r.n <= cfg.RatingWindow
        GROUP BY r.CustomerId
    ),
    engagement AS (
        SELECT x.CustomerId, MAX(x.At) AS LastAt
        FROM (SELECT CustomerId, CreatedAt AS At FROM dbo.Inquiries
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Complaints
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Feedback
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.RetentionActions) x
        GROUP BY x.CustomerId
    ),
    openComplaints AS (
        SELECT c.CustomerId, MAX(DATEDIFF(day, c.CreatedAt, t.T)) AS OpenDays
        FROM dbo.Complaints c CROSS JOIN today t
        WHERE c.Status <> N''Resolved''
        GROUP BY c.CustomerId
    ),
    measured AS (
        SELECT b.CustomerId, b.FirstSaleAt, b.LastSaleAt, b.Receipts, b.LifetimeValue,
               CAST(CASE
                        WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN
                            CASE WHEN b.PersonalGap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE b.PersonalGap END
                        WHEN cc.Gap IS NOT NULL THEN
                            CASE WHEN cc.Gap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cc.Gap END
                        ELSE CASE WHEN cfg.DefaultCycleDays < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cfg.DefaultCycleDays END
                    END AS decimal(9, 1)) AS ExpectedCycleDays,
               CASE WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN N''Personal''
                    WHEN cc.Gap IS NOT NULL THEN N''Category''
                    ELSE N''Default'' END AS CycleSource,
               DATEDIFF(day, b.LastSaleAt, t.T) AS DaysSinceLast,
               CASE WHEN e.LastAt >= DATEADD(day, -cfg.EngagementWindowDays, CAST(t.T AS datetime2)) THEN 1 ELSE 0 END AS Engaged,
               oc.OpenDays,
               rr.AvgRating AS RecentAvgRating, rr.Ratings,
               cfg.RecencyMultiplier, cfg.LostMultiplier, cfg.ComplaintTimeLimitDays, cfg.LowRatingThreshold, cfg.NewCustomerDays,
               t.T
        FROM buyers b
        CROSS JOIN cfg
        CROSS JOIN today t
        LEFT JOIN lastCategory lc ON lc.CustomerId = b.CustomerId
        LEFT JOIN categoryCycle cc ON cc.CategoryId = lc.CategoryId
        LEFT JOIN engagement e ON e.CustomerId = b.CustomerId
        LEFT JOIN openComplaints oc ON oc.CustomerId = b.CustomerId
        LEFT JOIN recentRating rr ON rr.CustomerId = b.CustomerId
    ),
    flagged AS (
        SELECT m.*,
               CAST(CASE WHEN m.DaysSinceLast > m.LostMultiplier * m.ExpectedCycleDays THEN 1 ELSE 0 END AS bit) AS IsLost,
               CAST(CASE WHEN m.DaysSinceLast > m.RecencyMultiplier * m.ExpectedCycleDays AND m.Engaged = 0 THEN 1 ELSE 0 END AS bit) AS Overdue,
               CAST(CASE WHEN m.OpenDays > m.ComplaintTimeLimitDays THEN 1 ELSE 0 END AS bit) AS OpenComplaintPastLimit,
               CAST(CASE WHEN m.RecentAvgRating < m.LowRatingThreshold THEN 1 ELSE 0 END AS bit) AS LowRating
        FROM measured m
    )
    SELECT f.CustomerId,
           CAST(f.FirstSaleAt AS datetime2) AS FirstSaleAt,
           CAST(f.LastSaleAt AS datetime2) AS LastSaleAt,
           f.Receipts,
           CAST(f.LifetimeValue AS decimal(18, 2)) AS LifetimeValue,
           f.ExpectedCycleDays,
           f.CycleSource,
           f.DaysSinceLast,
           f.Overdue,
           f.OpenComplaintPastLimit,
           f.RecentAvgRating,
           CASE WHEN f.IsLost = 1 THEN N''Lost''
                WHEN f.Overdue = 1 OR f.OpenComplaintPastLimit = 1 OR f.LowRating = 1 THEN N''At risk''
                WHEN f.FirstSaleAt >= DATEADD(day, -f.NewCustomerDays, f.T) THEN N''New''
                ELSE N''Active'' END AS Segment,
           NULLIF(CONCAT_WS(N'' · '',
               CASE WHEN f.IsLost = 1 OR f.Overdue = 1 THEN
                   CONCAT(N''No purchase in '', f.DaysSinceLast, N'' days (usually every '', CAST(ROUND(f.ExpectedCycleDays, 0) AS int), N'')'') END,
               CASE WHEN f.OpenComplaintPastLimit = 1 THEN
                   CONCAT(N''Complaint open '', f.OpenDays, N'' days (limit '', f.ComplaintTimeLimitDays, N'')'') END,
               CASE WHEN f.LowRating = 1 THEN
                   CASE WHEN f.Ratings = 1 THEN CONCAT(N''Last rating '', FORMAT(f.RecentAvgRating, N''0.0'', N''en-US''))
                        ELSE CONCAT(N''Last '', f.Ratings, N'' ratings average '', FORMAT(f.RecentAvgRating, N''0.0'', N''en-US'')) END END), N'''') AS Reasons
    FROM flagged f;
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    EXEC(N'
    CREATE OR ALTER VIEW dbo.vw_ItemAvailability
    AS
    /*
      D17 (LAB-REQUIREMENTS.md §3.1): live stock status and waitlist count per active product and branch.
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
           ISNULL(i.QuantityOnHand, CAST(0 AS decimal(18,2))) AS QuantityOnHand,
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103750_TenantR6Expand'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212103750_TenantR6Expand', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN

    IF EXISTS (SELECT 1 FROM dbo.Purchases WHERE ReceiptId IS NULL)
        THROW 51102, N'R7 contract aborted: Purchases.ReceiptId contains NULL rows.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Inventories WHERE QuantityOnHand <> FLOOR(QuantityOnHand))
        THROW 51103, N'R7 contract aborted: Inventories.QuantityOnHand contains fractional quantities.', 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [Purchases] DROP CONSTRAINT [FK_Purchases_Branches_BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [Purchases] DROP CONSTRAINT [FK_Purchases_Customers_CustomerId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [Purchases] DROP CONSTRAINT [FK_Purchases_PaymentMethods_PaymentMethod];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [Purchases] DROP CONSTRAINT [FK_Purchases_Users_CreatedBy];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DROP TABLE [StatusChanges];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [RetentionActions] DROP CONSTRAINT [CK_RetentionActions_Status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DROP INDEX [IX_Purchases_BranchId] ON [Purchases];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DROP INDEX [IX_Purchases_CreatedBy] ON [Purchases];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DROP INDEX [IX_Purchases_CustomerId_IsVoided] ON [Purchases];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DROP INDEX [IX_Purchases_PaymentMethod] ON [Purchases];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DROP INDEX [IX_Purchases_PurchaseDate] ON [Purchases];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DROP INDEX [IX_Purchases_ReceiptNo] ON [Purchases];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [Purchases] DROP CONSTRAINT [CK_Purchases_Payment];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [ProductCategories] DROP CONSTRAINT [CK_ProductCategories_Kind];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [Inquiries] DROP CONSTRAINT [CK_Inquiries_Channel];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [Inquiries] DROP CONSTRAINT [CK_Inquiries_Status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [Inquiries] DROP CONSTRAINT [CK_Inquiries_WaitlistStatus];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [GmailConnections] DROP CONSTRAINT [CK_GmailConnections_Status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [EmailSends] DROP CONSTRAINT [CK_EmailSends_Status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [CustomFields] DROP CONSTRAINT [CK_CustomFields_Choices];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [CustomFields] DROP CONSTRAINT [CK_CustomFields_Type];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [Complaints] DROP CONSTRAINT [CK_Complaints_Priority];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [Complaints] DROP CONSTRAINT [CK_Complaints_Status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var15 nvarchar(max);
    SELECT @var15 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[StockCountLogs]') AND [c].[name] = N'CountedByName');
    IF @var15 IS NOT NULL EXEC(N'ALTER TABLE [StockCountLogs] DROP CONSTRAINT ' + @var15 + ';');
    ALTER TABLE [StockCountLogs] DROP COLUMN [CountedByName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var16 nvarchar(max);
    SELECT @var16 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[StockCountLogs]') AND [c].[name] = N'IsSynced');
    IF @var16 IS NOT NULL EXEC(N'ALTER TABLE [StockCountLogs] DROP CONSTRAINT ' + @var16 + ';');
    ALTER TABLE [StockCountLogs] DROP COLUMN [IsSynced];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var17 nvarchar(max);
    SELECT @var17 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RetentionActions]') AND [c].[name] = N'AssignedToName');
    IF @var17 IS NOT NULL EXEC(N'ALTER TABLE [RetentionActions] DROP CONSTRAINT ' + @var17 + ';');
    ALTER TABLE [RetentionActions] DROP COLUMN [AssignedToName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var18 nvarchar(max);
    SELECT @var18 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RetentionActions]') AND [c].[name] = N'CreatedByName');
    IF @var18 IS NOT NULL EXEC(N'ALTER TABLE [RetentionActions] DROP CONSTRAINT ' + @var18 + ';');
    ALTER TABLE [RetentionActions] DROP COLUMN [CreatedByName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var19 nvarchar(max);
    SELECT @var19 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RetentionActions]') AND [c].[name] = N'IsSynced');
    IF @var19 IS NOT NULL EXEC(N'ALTER TABLE [RetentionActions] DROP CONSTRAINT ' + @var19 + ';');
    ALTER TABLE [RetentionActions] DROP COLUMN [IsSynced];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var20 nvarchar(max);
    SELECT @var20 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RetentionActions]') AND [c].[name] = N'OutcomeByName');
    IF @var20 IS NOT NULL EXEC(N'ALTER TABLE [RetentionActions] DROP CONSTRAINT ' + @var20 + ';');
    ALTER TABLE [RetentionActions] DROP COLUMN [OutcomeByName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var21 nvarchar(max);
    SELECT @var21 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'BranchId');
    IF @var21 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var21 + ';');
    ALTER TABLE [Purchases] DROP COLUMN [BranchId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var22 nvarchar(max);
    SELECT @var22 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'CreatedBy');
    IF @var22 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var22 + ';');
    ALTER TABLE [Purchases] DROP COLUMN [CreatedBy];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var23 nvarchar(max);
    SELECT @var23 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'CreatedByName');
    IF @var23 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var23 + ';');
    ALTER TABLE [Purchases] DROP COLUMN [CreatedByName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var24 nvarchar(max);
    SELECT @var24 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'CustomerId');
    IF @var24 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var24 + ';');
    ALTER TABLE [Purchases] DROP COLUMN [CustomerId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var25 nvarchar(max);
    SELECT @var25 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'IsSynced');
    IF @var25 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var25 + ';');
    ALTER TABLE [Purchases] DROP COLUMN [IsSynced];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var26 nvarchar(max);
    SELECT @var26 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'PaymentMethod');
    IF @var26 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var26 + ';');
    ALTER TABLE [Purchases] DROP COLUMN [PaymentMethod];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var27 nvarchar(max);
    SELECT @var27 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'PurchaseDate');
    IF @var27 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var27 + ';');
    ALTER TABLE [Purchases] DROP COLUMN [PurchaseDate];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var28 nvarchar(max);
    SELECT @var28 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'ReceiptNo');
    IF @var28 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var28 + ';');
    ALTER TABLE [Purchases] DROP COLUMN [ReceiptNo];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var29 nvarchar(max);
    SELECT @var29 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventories]') AND [c].[name] = N'ReorderLevel');
    IF @var29 IS NOT NULL EXEC(N'ALTER TABLE [Inventories] DROP CONSTRAINT ' + @var29 + ';');
    ALTER TABLE [Inventories] DROP COLUMN [ReorderLevel];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var30 nvarchar(max);
    SELECT @var30 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inquiries]') AND [c].[name] = N'ConvertedReceiptNo');
    IF @var30 IS NOT NULL EXEC(N'ALTER TABLE [Inquiries] DROP CONSTRAINT ' + @var30 + ';');
    ALTER TABLE [Inquiries] DROP COLUMN [ConvertedReceiptNo];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var31 nvarchar(max);
    SELECT @var31 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inquiries]') AND [c].[name] = N'CreatedByName');
    IF @var31 IS NOT NULL EXEC(N'ALTER TABLE [Inquiries] DROP CONSTRAINT ' + @var31 + ';');
    ALTER TABLE [Inquiries] DROP COLUMN [CreatedByName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var32 nvarchar(max);
    SELECT @var32 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inquiries]') AND [c].[name] = N'IsSynced');
    IF @var32 IS NOT NULL EXEC(N'ALTER TABLE [Inquiries] DROP CONSTRAINT ' + @var32 + ';');
    ALTER TABLE [Inquiries] DROP COLUMN [IsSynced];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var33 nvarchar(max);
    SELECT @var33 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[GmailConnections]') AND [c].[name] = N'ConnectedByName');
    IF @var33 IS NOT NULL EXEC(N'ALTER TABLE [GmailConnections] DROP CONSTRAINT ' + @var33 + ';');
    ALTER TABLE [GmailConnections] DROP COLUMN [ConnectedByName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var34 nvarchar(max);
    SELECT @var34 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Feedback]') AND [c].[name] = N'CreatedByName');
    IF @var34 IS NOT NULL EXEC(N'ALTER TABLE [Feedback] DROP CONSTRAINT ' + @var34 + ';');
    ALTER TABLE [Feedback] DROP COLUMN [CreatedByName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var35 nvarchar(max);
    SELECT @var35 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Feedback]') AND [c].[name] = N'IsSynced');
    IF @var35 IS NOT NULL EXEC(N'ALTER TABLE [Feedback] DROP CONSTRAINT ' + @var35 + ';');
    ALTER TABLE [Feedback] DROP COLUMN [IsSynced];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var36 nvarchar(max);
    SELECT @var36 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[EmailSends]') AND [c].[name] = N'SentByName');
    IF @var36 IS NOT NULL EXEC(N'ALTER TABLE [EmailSends] DROP CONSTRAINT ' + @var36 + ';');
    ALTER TABLE [EmailSends] DROP COLUMN [SentByName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var37 nvarchar(max);
    SELECT @var37 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CustomFields]') AND [c].[name] = N'Choices');
    IF @var37 IS NOT NULL EXEC(N'ALTER TABLE [CustomFields] DROP CONSTRAINT ' + @var37 + ';');
    ALTER TABLE [CustomFields] DROP COLUMN [Choices];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var38 nvarchar(max);
    SELECT @var38 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Customers]') AND [c].[name] = N'EmailOptInBy');
    IF @var38 IS NOT NULL EXEC(N'ALTER TABLE [Customers] DROP CONSTRAINT ' + @var38 + ';');
    ALTER TABLE [Customers] DROP COLUMN [EmailOptInBy];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var39 nvarchar(max);
    SELECT @var39 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Customers]') AND [c].[name] = N'IsSynced');
    IF @var39 IS NOT NULL EXEC(N'ALTER TABLE [Customers] DROP CONSTRAINT ' + @var39 + ';');
    ALTER TABLE [Customers] DROP COLUMN [IsSynced];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var40 nvarchar(max);
    SELECT @var40 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CustomerFieldValues]') AND [c].[name] = N'IsSynced');
    IF @var40 IS NOT NULL EXEC(N'ALTER TABLE [CustomerFieldValues] DROP CONSTRAINT ' + @var40 + ';');
    ALTER TABLE [CustomerFieldValues] DROP COLUMN [IsSynced];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var41 nvarchar(max);
    SELECT @var41 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Complaints]') AND [c].[name] = N'CreatedByName');
    IF @var41 IS NOT NULL EXEC(N'ALTER TABLE [Complaints] DROP CONSTRAINT ' + @var41 + ';');
    ALTER TABLE [Complaints] DROP COLUMN [CreatedByName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var42 nvarchar(max);
    SELECT @var42 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Complaints]') AND [c].[name] = N'IsSynced');
    IF @var42 IS NOT NULL EXEC(N'ALTER TABLE [Complaints] DROP CONSTRAINT ' + @var42 + ';');
    ALTER TABLE [Complaints] DROP COLUMN [IsSynced];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var43 nvarchar(max);
    SELECT @var43 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Complaints]') AND [c].[name] = N'ReceiptNo');
    IF @var43 IS NOT NULL EXEC(N'ALTER TABLE [Complaints] DROP CONSTRAINT ' + @var43 + ';');
    ALTER TABLE [Complaints] DROP COLUMN [ReceiptNo];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var44 nvarchar(max);
    SELECT @var44 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Complaints]') AND [c].[name] = N'ResolvedByName');
    IF @var44 IS NOT NULL EXEC(N'ALTER TABLE [Complaints] DROP CONSTRAINT ' + @var44 + ';');
    ALTER TABLE [Complaints] DROP COLUMN [ResolvedByName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [Purchases] DROP CONSTRAINT [FK_Purchases_Receipts_ReceiptId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DROP INDEX [IX_Purchases_ReceiptId_IsVoided] ON [Purchases];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var45 nvarchar(max);
    SELECT @var45 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'ReceiptId');
    IF @var45 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var45 + ';');
    ALTER TABLE [Purchases] ALTER COLUMN [ReceiptId] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    CREATE INDEX [IX_Purchases_ReceiptId_IsVoided] ON [Purchases] ([ReceiptId], [IsVoided]) INCLUDE ([Amount]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [Purchases] ADD CONSTRAINT [FK_Purchases_Receipts_ReceiptId] FOREIGN KEY ([ReceiptId]) REFERENCES [Receipts] ([ReceiptId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    ALTER TABLE [Inventories] DROP CONSTRAINT [CK_Inventories_Qty];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    DECLARE @var46 nvarchar(max);
    SELECT @var46 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventories]') AND [c].[name] = N'QuantityOnHand');
    IF @var46 IS NOT NULL EXEC(N'ALTER TABLE [Inventories] DROP CONSTRAINT ' + @var46 + ';');
    ALTER TABLE [Inventories] ALTER COLUMN [QuantityOnHand] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    EXEC(N'ALTER TABLE [Inventories] ADD CONSTRAINT [CK_Inventories_Qty] CHECK ([QuantityOnHand] >= 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN

    DECLARE @renSql nvarchar(max) = N'';
    SELECT @renSql += N'EXEC sp_rename N''dbo.' + QUOTENAME(dc.name) + N''', N''DF_' + t.name + N'_' + c.name + N''', N''OBJECT'';' + CHAR(10)
    FROM sys.default_constraints dc
    JOIN sys.tables t ON t.object_id = dc.parent_object_id
    JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
    WHERE dc.name LIKE N'DF[_][_]%'
      AND t.name NOT LIKE N'[_][_]%';
    IF LEN(@renSql) > 0 EXEC sp_executesql @renSql;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125810_TenantR7Contract'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212125810_TenantR7Contract', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE TABLE [ConversationKinds] (
        [KindId] tinyint NOT NULL,
        [Name] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_ConversationKinds] PRIMARY KEY ([KindId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE TABLE [NotificationKinds] (
        [KindId] tinyint NOT NULL,
        [Name] nvarchar(40) NOT NULL,
        CONSTRAINT [PK_NotificationKinds] PRIMARY KEY ([KindId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE TABLE [Conversations] (
        [ConversationId] int NOT NULL IDENTITY,
        [KindId] tinyint NOT NULL,
        [BranchId] int NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        CONSTRAINT [PK_Conversations] PRIMARY KEY ([ConversationId]),
        CONSTRAINT [CK_Conversations_KindBranch] CHECK (([KindId]=(1) AND [BranchId] IS NOT NULL OR [KindId]=(2) AND [BranchId] IS NULL)),
        CONSTRAINT [FK_Conversations_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Conversations_ConversationKinds_KindId] FOREIGN KEY ([KindId]) REFERENCES [ConversationKinds] ([KindId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE TABLE [ConversationMembers] (
        [ConversationId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [LastReadMessageId] int NULL,
        [JoinedAt] datetime2 NOT NULL DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        CONSTRAINT [PK_ConversationMembers] PRIMARY KEY ([ConversationId], [UserId]),
        CONSTRAINT [FK_ConversationMembers_Conversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [Conversations] ([ConversationId]) ON DELETE CASCADE,
        CONSTRAINT [FK_ConversationMembers_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE TABLE [StaffMessages] (
        [MessageId] int NOT NULL IDENTITY,
        [ConversationId] int NOT NULL,
        [SenderUserId] nvarchar(450) NOT NULL,
        [Body] nvarchar(2000) NOT NULL,
        [CustomerId] int NULL,
        [ComplaintId] int NULL,
        [InquiryId] int NULL,
        [ItemId] int NULL,
        [SentAt] datetime2 NOT NULL DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        CONSTRAINT [PK_StaffMessages] PRIMARY KEY ([MessageId]),
        CONSTRAINT [CK_StaffMessages_AtMostOneLink] CHECK ((CASE WHEN [CustomerId] IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN [ComplaintId] IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN [InquiryId] IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN [ItemId] IS NOT NULL THEN 1 ELSE 0 END) <= 1),
        CONSTRAINT [CK_StaffMessages_BodyNotBlank] CHECK (LEN(LTRIM(RTRIM([Body]))) > 0),
        CONSTRAINT [FK_StaffMessages_Complaints_ComplaintId] FOREIGN KEY ([ComplaintId]) REFERENCES [Complaints] ([ComplaintId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StaffMessages_Conversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [Conversations] ([ConversationId]) ON DELETE CASCADE,
        CONSTRAINT [FK_StaffMessages_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StaffMessages_Inquiries_InquiryId] FOREIGN KEY ([InquiryId]) REFERENCES [Inquiries] ([InquiryId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StaffMessages_Products_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [Products] ([ProductId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StaffMessages_Users_SenderUserId] FOREIGN KEY ([SenderUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE TABLE [MessageMentions] (
        [MessageId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_MessageMentions] PRIMARY KEY ([MessageId], [UserId]),
        CONSTRAINT [FK_MessageMentions_StaffMessages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [StaffMessages] ([MessageId]) ON DELETE CASCADE,
        CONSTRAINT [FK_MessageMentions_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE TABLE [Notifications] (
        [NotificationId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [KindId] tinyint NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [MessageId] int NULL,
        [CustomerId] int NULL,
        [ComplaintId] int NULL,
        [InquiryId] int NULL,
        [ItemId] int NULL,
        [ActionId] int NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        [ReadAt] datetime2 NULL,
        [NoticeDay] date NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([NotificationId]),
        CONSTRAINT [CK_Notifications_TitleNotBlank] CHECK (LEN(LTRIM(RTRIM([Title]))) > 0),
        CONSTRAINT [FK_Notifications_Complaints_ComplaintId] FOREIGN KEY ([ComplaintId]) REFERENCES [Complaints] ([ComplaintId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Notifications_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Notifications_Inquiries_InquiryId] FOREIGN KEY ([InquiryId]) REFERENCES [Inquiries] ([InquiryId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Notifications_NotificationKinds_KindId] FOREIGN KEY ([KindId]) REFERENCES [NotificationKinds] ([KindId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Notifications_Products_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [Products] ([ProductId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Notifications_RetentionActions_ActionId] FOREIGN KEY ([ActionId]) REFERENCES [RetentionActions] ([ActionId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Notifications_StaffMessages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [StaffMessages] ([MessageId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Notifications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'KindId', N'Name') AND [object_id] = OBJECT_ID(N'[ConversationKinds]'))
        SET IDENTITY_INSERT [ConversationKinds] ON;
    EXEC(N'INSERT INTO [ConversationKinds] ([KindId], [Name])
    VALUES (CAST(1 AS tinyint), N''Branch team''),
    (CAST(2 AS tinyint), N''Direct'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'KindId', N'Name') AND [object_id] = OBJECT_ID(N'[ConversationKinds]'))
        SET IDENTITY_INSERT [ConversationKinds] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'KindId', N'Name') AND [object_id] = OBJECT_ID(N'[NotificationKinds]'))
        SET IDENTITY_INSERT [NotificationKinds] ON;
    EXEC(N'INSERT INTO [NotificationKinds] ([KindId], [Name])
    VALUES (CAST(1 AS tinyint), N''Mention''),
    (CAST(2 AS tinyint), N''Direct message''),
    (CAST(3 AS tinyint), N''Back in stock''),
    (CAST(4 AS tinyint), N''Complaint near limit''),
    (CAST(5 AS tinyint), N''Complaint past limit''),
    (CAST(6 AS tinyint), N''Retention action due''),
    (CAST(7 AS tinyint), N''Assigned to you'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'KindId', N'Name') AND [object_id] = OBJECT_ID(N'[NotificationKinds]'))
        SET IDENTITY_INSERT [NotificationKinds] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_ConversationKinds_Name] ON [ConversationKinds] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_ConversationMembers_UserId] ON [ConversationMembers] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_Conversations_KindId] ON [Conversations] ([KindId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Conversations_BranchTeam] ON [Conversations] ([BranchId]) WHERE [KindId] = 1 AND [BranchId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_MessageMentions_UserId] ON [MessageMentions] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_NotificationKinds_Name] ON [NotificationKinds] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_Notifications_ActionId] ON [Notifications] ([ActionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_Notifications_ComplaintId] ON [Notifications] ([ComplaintId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_Notifications_CustomerId] ON [Notifications] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_Notifications_InquiryId] ON [Notifications] ([InquiryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_Notifications_ItemId] ON [Notifications] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_Notifications_KindId] ON [Notifications] ([KindId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_Notifications_MessageId] ON [Notifications] ([MessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_Notifications_UserId_NotificationId] ON [Notifications] ([UserId], [NotificationId] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Notifications_UserId_Unread] ON [Notifications] ([UserId]) WHERE [ReadAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Notifications_Daily_Action] ON [Notifications] ([UserId], [KindId], [ActionId], [NoticeDay]) WHERE [ActionId] IS NOT NULL AND [NoticeDay] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Notifications_Daily_Complaint] ON [Notifications] ([UserId], [KindId], [ComplaintId], [NoticeDay]) WHERE [ComplaintId] IS NOT NULL AND [NoticeDay] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Notifications_Daily_Item] ON [Notifications] ([UserId], [KindId], [ItemId], [NoticeDay]) WHERE [ItemId] IS NOT NULL AND [NoticeDay] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_StaffMessages_ComplaintId] ON [StaffMessages] ([ComplaintId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_StaffMessages_ConversationId_MessageId] ON [StaffMessages] ([ConversationId], [MessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_StaffMessages_CustomerId] ON [StaffMessages] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_StaffMessages_InquiryId] ON [StaffMessages] ([InquiryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_StaffMessages_ItemId] ON [StaffMessages] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    CREATE INDEX [IX_StaffMessages_SenderUserId] ON [StaffMessages] ([SenderUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN

    INSERT INTO dbo.Conversations (KindId, BranchId, CreatedAt)
    SELECT 1, b.BranchId, DATEADD(HOUR, 8, SYSUTCDATETIME())
    FROM dbo.Branches b
    WHERE b.IsActive = 1
      AND NOT EXISTS (SELECT 1 FROM dbo.Conversations c WHERE c.KindId = 1 AND c.BranchId = b.BranchId);

    INSERT INTO dbo.ConversationMembers (ConversationId, UserId, JoinedAt)
    SELECT c.ConversationId, u.UserId, DATEADD(HOUR, 8, SYSUTCDATETIME())
    FROM dbo.Users u
    JOIN dbo.Conversations c ON c.KindId = 1 AND c.BranchId = u.BranchId
    WHERE u.IsActive = 1 AND u.Role IN (N'Staff', N'Manager', N'AdminClient')
      AND NOT EXISTS (SELECT 1 FROM dbo.ConversationMembers cm WHERE cm.ConversationId = c.ConversationId AND cm.UserId = u.UserId);

    -- D10a: Rename any system-generated DF__* default constraints to deterministic DF_<Table>_<Column>.
    DECLARE @sql nvarchar(max) = N'';
    SELECT @sql += N'EXEC sp_rename N''dbo.' + QUOTENAME(dc.name) + N''', N''DF_' + t.name + N'_' + col.name + N''', N''OBJECT'';' + CHAR(10)
    FROM sys.default_constraints dc
    JOIN sys.tables t ON t.object_id = dc.parent_object_id
    JOIN sys.columns col ON col.object_id = dc.parent_object_id AND col.column_id = dc.parent_column_id
    WHERE dc.name LIKE N'DF[_][_]%' AND t.name NOT LIKE N'[_][_]%';
    IF LEN(@sql) > 0 EXEC sp_executesql @sql;

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212160307_TenantB1Messaging'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212160307_TenantB1Messaging', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170822_TenantB2EmailBlocks'
)
BEGIN
    ALTER TABLE [EmailTemplates] ADD [PreviewText] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170822_TenantB2EmailBlocks'
)
BEGIN
    CREATE TABLE [EmailBlockTypes] (
        [BlockTypeId] tinyint NOT NULL,
        [Name] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_EmailBlockTypes] PRIMARY KEY ([BlockTypeId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170822_TenantB2EmailBlocks'
)
BEGIN
    CREATE TABLE [EmailImages] (
        [ImageId] int NOT NULL IDENTITY,
        [FileName] nvarchar(120) NOT NULL,
        [ContentType] nvarchar(20) NOT NULL,
        [Width] int NOT NULL,
        [Height] int NOT NULL,
        [SizeBytes] int NOT NULL,
        [Bytes] varbinary(max) NOT NULL,
        [UploadedAt] datetime2 NOT NULL DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        [UploadedByUserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_EmailImages] PRIMARY KEY ([ImageId]),
        CONSTRAINT [CK_EmailImages_ContentType] CHECK ([ContentType] IN (N'image/jpeg', N'image/png')),
        CONSTRAINT [CK_EmailImages_Dimensions] CHECK ([Width] > 0 AND [Height] > 0),
        CONSTRAINT [CK_EmailImages_SizeBytes] CHECK ([SizeBytes] > 0 AND [SizeBytes] <= 409600),
        CONSTRAINT [FK_EmailImages_Users_UploadedByUserId] FOREIGN KEY ([UploadedByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170822_TenantB2EmailBlocks'
)
BEGIN
    CREATE TABLE [EmailTemplateBlocks] (
        [BlockId] int NOT NULL IDENTITY,
        [TemplateId] int NOT NULL,
        [BlockTypeId] tinyint NOT NULL,
        [SortOrder] smallint NOT NULL,
        [Text] nvarchar(2000) NULL,
        [ImageId] int NULL,
        [AltText] nvarchar(200) NULL,
        [LinkUrl] nvarchar(500) NULL,
        CONSTRAINT [PK_EmailTemplateBlocks] PRIMARY KEY ([BlockId]),
        CONSTRAINT [CK_EmailTemplateBlocks_ButtonFields] CHECK ([BlockTypeId] <> 5 OR ([Text] IS NOT NULL AND LEN(LTRIM(RTRIM([Text]))) > 0 AND [LinkUrl] LIKE N'https://%')),
        CONSTRAINT [CK_EmailTemplateBlocks_ImageFields] CHECK ([BlockTypeId] NOT IN (1, 4) OR ([ImageId] IS NOT NULL AND [AltText] IS NOT NULL AND LEN(LTRIM(RTRIM([AltText]))) > 0)),
        CONSTRAINT [FK_EmailTemplateBlocks_EmailBlockTypes_BlockTypeId] FOREIGN KEY ([BlockTypeId]) REFERENCES [EmailBlockTypes] ([BlockTypeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EmailTemplateBlocks_EmailImages_ImageId] FOREIGN KEY ([ImageId]) REFERENCES [EmailImages] ([ImageId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EmailTemplateBlocks_EmailTemplates_TemplateId] FOREIGN KEY ([TemplateId]) REFERENCES [EmailTemplates] ([TemplateId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170822_TenantB2EmailBlocks'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'BlockTypeId', N'Name') AND [object_id] = OBJECT_ID(N'[EmailBlockTypes]'))
        SET IDENTITY_INSERT [EmailBlockTypes] ON;
    EXEC(N'INSERT INTO [EmailBlockTypes] ([BlockTypeId], [Name])
    VALUES (CAST(1 AS tinyint), N''Header image''),
    (CAST(2 AS tinyint), N''Heading''),
    (CAST(3 AS tinyint), N''Text''),
    (CAST(4 AS tinyint), N''Image''),
    (CAST(5 AS tinyint), N''Button''),
    (CAST(6 AS tinyint), N''Divider'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'BlockTypeId', N'Name') AND [object_id] = OBJECT_ID(N'[EmailBlockTypes]'))
        SET IDENTITY_INSERT [EmailBlockTypes] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170822_TenantB2EmailBlocks'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_EmailBlockTypes_Name] ON [EmailBlockTypes] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170822_TenantB2EmailBlocks'
)
BEGIN
    CREATE INDEX [IX_EmailImages_UploadedByUserId] ON [EmailImages] ([UploadedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170822_TenantB2EmailBlocks'
)
BEGIN
    CREATE INDEX [IX_EmailTemplateBlocks_BlockTypeId] ON [EmailTemplateBlocks] ([BlockTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170822_TenantB2EmailBlocks'
)
BEGIN
    CREATE INDEX [IX_EmailTemplateBlocks_ImageId] ON [EmailTemplateBlocks] ([ImageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170822_TenantB2EmailBlocks'
)
BEGIN
    CREATE UNIQUE INDEX [UX_EmailTemplateBlocks_TemplateId_SortOrder] ON [EmailTemplateBlocks] ([TemplateId], [SortOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170822_TenantB2EmailBlocks'
)
BEGIN

    DECLARE @sql nvarchar(max) = N'';
    SELECT @sql += N'EXEC sp_rename N''dbo.' + QUOTENAME(dc.name) + N''', N''DF_' + t.name + N'_' + col.name + N''', N''OBJECT'';' + CHAR(10)
    FROM sys.default_constraints dc
    JOIN sys.tables t ON t.object_id = dc.parent_object_id
    JOIN sys.columns col ON col.object_id = dc.parent_object_id AND col.column_id = dc.parent_column_id
    WHERE dc.name LIKE N'DF[_][_]%' AND t.name NOT LIKE N'[_][_]%';
    IF LEN(@sql) > 0 EXEC sp_executesql @sql;

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170822_TenantB2EmailBlocks'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212170822_TenantB2EmailBlocks', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213035926_TenantRestockRequests'
)
BEGIN
    CREATE TABLE [RestockRequests] (
        [RestockRequestId] int NOT NULL IDENTITY,
        [ProductId] int NOT NULL,
        [BranchId] int NOT NULL,
        [Quantity] int NULL,
        [ExpectedOn] date NULL,
        [Status] nvarchar(20) NOT NULL,
        [RequestedAt] datetime2 NOT NULL DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        [RequestedBy] nvarchar(450) NOT NULL,
        [ClosedAt] datetime2 NULL,
        CONSTRAINT [PK_RestockRequests] PRIMARY KEY ([RestockRequestId]),
        CONSTRAINT [CK_RestockRequests_Quantity] CHECK ([Quantity] IS NULL OR [Quantity] > 0),
        CONSTRAINT [CK_RestockRequests_Status] CHECK ([Status] IN (N'On order', N'Received', N'Cancelled')),
        CONSTRAINT [FK_RestockRequests_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RestockRequests_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([ProductId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RestockRequests_Users_RequestedBy] FOREIGN KEY ([RequestedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213035926_TenantRestockRequests'
)
BEGIN
    CREATE INDEX [IX_RestockRequests_BranchId] ON [RestockRequests] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213035926_TenantRestockRequests'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_RestockRequests_ProductId_BranchId] ON [RestockRequests] ([ProductId], [BranchId]) WHERE [Status] = N''On order''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213035926_TenantRestockRequests'
)
BEGIN
    CREATE INDEX [IX_RestockRequests_RequestedBy] ON [RestockRequests] ([RequestedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213035926_TenantRestockRequests'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213035926_TenantRestockRequests', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    CREATE TABLE [EmailTemplateCategories] (
        [TemplateId] int NOT NULL,
        [CategoryId] int NOT NULL,
        CONSTRAINT [PK_EmailTemplateCategories] PRIMARY KEY ([TemplateId], [CategoryId]),
        CONSTRAINT [FK_EmailTemplateCategories_EmailTemplates_TemplateId] FOREIGN KEY ([TemplateId]) REFERENCES [EmailTemplates] ([TemplateId]) ON DELETE CASCADE,
        CONSTRAINT [FK_EmailTemplateCategories_ProductCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [ProductCategories] ([CategoryId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    CREATE TABLE [RestockStatuses] (
        [Code] nvarchar(20) NOT NULL,
        [DisplayName] nvarchar(60) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_RestockStatuses] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    CREATE TABLE [RiskReasons] (
        [ReasonId] tinyint NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Label] nvarchar(120) NOT NULL,
        [Category] nvarchar(30) NOT NULL,
        [SortOrder] smallint NOT NULL DEFAULT CAST(0 AS smallint),
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        CONSTRAINT [PK_RiskReasons] PRIMARY KEY ([ReasonId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    CREATE TABLE [Suppliers] (
        [SupplierId] int NOT NULL IDENTITY,
        [SupplierCode] nvarchar(20) NOT NULL,
        [SupplierName] nvarchar(150) NOT NULL,
        [ContactPerson] nvarchar(100) NULL,
        [ContactNumber] nvarchar(20) NULL,
        [EmailAddress] nvarchar(256) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        CONSTRAINT [PK_Suppliers] PRIMARY KEY ([SupplierId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    CREATE TABLE [RetentionActionReasons] (
        [ActionId] int NOT NULL,
        [ReasonId] tinyint NOT NULL,
        [ObservedSummary] nvarchar(200) NULL,
        CONSTRAINT [PK_RetentionActionReasons] PRIMARY KEY ([ActionId], [ReasonId]),
        CONSTRAINT [FK_RetentionActionReasons_RetentionActions_ActionId] FOREIGN KEY ([ActionId]) REFERENCES [RetentionActions] ([ActionId]) ON DELETE CASCADE,
        CONSTRAINT [FK_RetentionActionReasons_RiskReasons_ReasonId] FOREIGN KEY ([ReasonId]) REFERENCES [RiskReasons] ([ReasonId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    CREATE TABLE [ProductSuppliers] (
        [ProductId] int NOT NULL,
        [SupplierId] int NOT NULL,
        [IsPreferred] bit NOT NULL DEFAULT CAST(0 AS bit),
        [SupplierProductCode] nvarchar(40) NULL,
        [LastCost] decimal(12,2) NULL,
        CONSTRAINT [PK_ProductSuppliers] PRIMARY KEY ([ProductId], [SupplierId]),
        CONSTRAINT [CK_ProductSuppliers_LastCost] CHECK ([LastCost] IS NULL OR [LastCost] >= 0),
        CONSTRAINT [FK_ProductSuppliers_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([ProductId]) ON DELETE CASCADE,
        CONSTRAINT [FK_ProductSuppliers_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [Suppliers] ([SupplierId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[RestockStatuses]'))
        SET IDENTITY_INSERT [RestockStatuses] ON;
    EXEC(N'INSERT INTO [RestockStatuses] ([Code], [DisplayName], [SortOrder])
    VALUES (N''Cancelled'', N''Cancelled'', CAST(3 AS smallint)),
    (N''On order'', N''On order'', CAST(1 AS smallint)),
    (N''Received'', N''Received'', CAST(2 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[RestockStatuses]'))
        SET IDENTITY_INSERT [RestockStatuses] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'ReasonId', N'Category', N'Code', N'IsActive', N'Label', N'SortOrder') AND [object_id] = OBJECT_ID(N'[RiskReasons]'))
        SET IDENTITY_INSERT [RiskReasons] ON;
    EXEC(N'INSERT INTO [RiskReasons] ([ReasonId], [Category], [Code], [IsActive], [Label], [SortOrder])
    VALUES (CAST(1 AS tinyint), N''Recency'', N''OVERDUE_CYCLE'', CAST(1 AS bit), N''Overdue on purchase cycle'', CAST(1 AS smallint)),
    (CAST(2 AS tinyint), N''Recency'', N''LOST_CYCLE'', CAST(1 AS bit), N''Past lost recency threshold'', CAST(2 AS smallint)),
    (CAST(3 AS tinyint), N''Service'', N''OPEN_COMPLAINT_PAST_LIMIT'', CAST(1 AS bit), N''Open complaint past time limit'', CAST(3 AS smallint)),
    (CAST(4 AS tinyint), N''Sentiment'', N''LOW_RECENT_RATING'', CAST(1 AS bit), N''Low recent feedback rating'', CAST(4 AS smallint)),
    (CAST(5 AS tinyint), N''Custom'', N''RULE_CUSTOM'', CAST(1 AS bit), N''Custom store retention rule'', CAST(5 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'ReasonId', N'Category', N'Code', N'IsActive', N'Label', N'SortOrder') AND [object_id] = OBJECT_ID(N'[RiskReasons]'))
        SET IDENTITY_INSERT [RiskReasons] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    EXEC(N'ALTER TABLE [Users] ADD CONSTRAINT [CK_Users_Role] CHECK ([Role] IN (N''AdminClient'', N''Manager'', N''Staff''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    CREATE INDEX [IX_RestockRequests_Status] ON [RestockRequests] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    EXEC(N'ALTER TABLE [Customers] ADD CONSTRAINT [CK_Customers_EmailOptInSource] CHECK ([EmailOptInSource] IS NULL OR [EmailOptInSource] IN (N''Counter'', N''Edit''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    CREATE INDEX [IX_EmailTemplateCategories_CategoryId] ON [EmailTemplateCategories] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    CREATE INDEX [IX_ProductSuppliers_SupplierId] ON [ProductSuppliers] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    CREATE INDEX [IX_RetentionActionReasons_ReasonId] ON [RetentionActionReasons] ([ReasonId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_RiskReasons_Code] ON [RiskReasons] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    CREATE INDEX [IX_Suppliers_SupplierName] ON [Suppliers] ([SupplierName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Suppliers_SupplierCode] ON [Suppliers] ([SupplierCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    ALTER TABLE [RestockRequests] ADD CONSTRAINT [FK_RestockRequests_RestockStatuses_Status] FOREIGN KEY ([Status]) REFERENCES [RestockStatuses] ([Code]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN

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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN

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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN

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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN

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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN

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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN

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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN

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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN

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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN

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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121727_FinalP5JunctionsAndFixes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261215121727_FinalP5JunctionsAndFixes', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [TriggeredRuleId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    CREATE TABLE [RetentionRules] (
        [RuleId] int NOT NULL IDENTITY,
        [Name] nvarchar(80) NOT NULL,
        [Description] nvarchar(300) NULL,
        [BusinessReason] nvarchar(500) NOT NULL,
        [Priority] smallint NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [TargetSegment] nvarchar(20) NOT NULL,
        [ReasonKind] nvarchar(20) NULL,
        [RecommendedActionTypeId] int NULL,
        [DefaultTemplateId] int NULL,
        [CooldownDays] int NULL,
        [IsSystemDefault] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CreatedAt] datetime2 NOT NULL CONSTRAINT [DF_RetentionRules_CreatedAt] DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        [UpdatedAt] datetime2 NULL,
        [UpdatedByUserId] nvarchar(450) NULL,
        CONSTRAINT [PK_RetentionRules] PRIMARY KEY ([RuleId]),
        CONSTRAINT [CK_RetentionRules_CooldownDays] CHECK ([CooldownDays] IS NULL OR [CooldownDays] BETWEEN 0 AND 365),
        CONSTRAINT [CK_RetentionRules_Priority] CHECK ([Priority] BETWEEN 1 AND 9999),
        CONSTRAINT [CK_RetentionRules_ReasonKind] CHECK ([ReasonKind] IS NULL OR [ReasonKind] IN (N'Recency', N'Complaint', N'Rating')),
        CONSTRAINT [CK_RetentionRules_TargetSegment] CHECK ([TargetSegment] IN (N'At risk', N'Lost')),
        CONSTRAINT [FK_RetentionRules_EmailTemplates_DefaultTemplateId] FOREIGN KEY ([DefaultTemplateId]) REFERENCES [EmailTemplates] ([TemplateId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RetentionRules_RetentionActionTypes_RecommendedActionTypeId] FOREIGN KEY ([RecommendedActionTypeId]) REFERENCES [RetentionActionTypes] ([ActionTypeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RetentionRules_Users_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    CREATE TABLE [RetentionRuleAudits] (
        [AuditId] int NOT NULL IDENTITY,
        [RuleId] int NULL,
        [Action] nvarchar(20) NOT NULL,
        [ChangedByUserId] nvarchar(450) NOT NULL,
        [ChangedAt] datetime2 NOT NULL CONSTRAINT [DF_RetentionRuleAudits_ChangedAt] DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        [BeforeJson] nvarchar(max) NULL,
        [AfterJson] nvarchar(max) NULL,
        CONSTRAINT [PK_RetentionRuleAudits] PRIMARY KEY ([AuditId]),
        CONSTRAINT [CK_RetentionRuleAudits_Action] CHECK ([Action] IN (N'Created', N'Updated', N'Reordered', N'Toggled')),
        CONSTRAINT [FK_RetentionRuleAudits_RetentionRules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [RetentionRules] ([RuleId]) ON DELETE SET NULL,
        CONSTRAINT [FK_RetentionRuleAudits_Users_ChangedByUserId] FOREIGN KEY ([ChangedByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    CREATE TABLE [RetentionRuleConditions] (
        [ConditionId] int NOT NULL IDENTITY,
        [RuleId] int NOT NULL,
        [LogicalGroup] tinyint NOT NULL DEFAULT CAST(1 AS tinyint),
        [Metric] nvarchar(40) NOT NULL,
        [Operator] nvarchar(12) NOT NULL,
        [ThresholdValue] decimal(18,4) NULL,
        [CompareToSetting] nvarchar(40) NULL,
        CONSTRAINT [PK_RetentionRuleConditions] PRIMARY KEY ([ConditionId]),
        CONSTRAINT [CK_RetentionRuleConditions_LogicalGroup] CHECK ([LogicalGroup] BETWEEN 1 AND 9),
        CONSTRAINT [CK_RetentionRuleConditions_Metric] CHECK ([Metric] IN (N'CycleRatio', N'DaysSinceLastPurchase', N'EngagedInWindow', N'OpenComplaintDays', N'RecentAvgRating', N'LifetimeValue', N'ReceiptsCount')),
        CONSTRAINT [CK_RetentionRuleConditions_Operator] CHECK ([Operator] IN (N'GT', N'GTE', N'LT', N'LTE', N'EQ', N'NEQ')),
        CONSTRAINT [CK_RetentionRuleConditions_Setting] CHECK ([CompareToSetting] IS NULL OR [CompareToSetting] IN (N'RecencyMultiplier', N'LostMultiplier', N'ComplaintTimeLimitDays', N'LowRatingThreshold', N'EngagementWindowDays', N'NewCustomerDays')),
        CONSTRAINT [CK_RetentionRuleConditions_Threshold] CHECK ([ThresholdValue] IS NOT NULL OR [CompareToSetting] IS NOT NULL),
        CONSTRAINT [FK_RetentionRuleConditions_RetentionRules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [RetentionRules] ([RuleId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_TriggeredRuleId] ON [RetentionActions] ([TriggeredRuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    CREATE INDEX [IX_RetentionRuleAudits_ChangedByUserId] ON [RetentionRuleAudits] ([ChangedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    CREATE INDEX [IX_RetentionRuleAudits_RuleId_ChangedAt] ON [RetentionRuleAudits] ([RuleId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    CREATE INDEX [IX_RetentionRuleConditions_RuleId] ON [RetentionRuleConditions] ([RuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    CREATE INDEX [IX_RetentionRules_DefaultTemplateId] ON [RetentionRules] ([DefaultTemplateId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    CREATE INDEX [IX_RetentionRules_IsActive_Priority] ON [RetentionRules] ([IsActive], [Priority]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    CREATE INDEX [IX_RetentionRules_RecommendedActionTypeId] ON [RetentionRules] ([RecommendedActionTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    CREATE INDEX [IX_RetentionRules_UpdatedByUserId] ON [RetentionRules] ([UpdatedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_RetentionRules_Name] ON [RetentionRules] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD CONSTRAINT [FK_RetentionActions_RetentionRules_TriggeredRuleId] FOREIGN KEY ([TriggeredRuleId]) REFERENCES [RetentionRules] ([RuleId]) ON DELETE SET NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN

    IF NOT EXISTS (SELECT 1 FROM dbo.RetentionRules)
    BEGIN
        DECLARE @r int;
        INSERT dbo.RetentionRules (Name, Description, BusinessReason, Priority, IsActive, TargetSegment, ReasonKind, CooldownDays, IsSystemDefault)
        VALUES (N'Gone past the lost point', N'No purchase for longer than LostMultiplier times the customer''s usual gap between purchases.',
                N'A customer this far past their own buying rhythm has most likely moved to another store; the store treats them as lost and uses win-back offers, not reminders.',
                10, 1, N'Lost', N'Recency', NULL, 1);
        SET @r = SCOPE_IDENTITY();
        INSERT dbo.RetentionRuleConditions (RuleId, LogicalGroup, Metric, Operator, ThresholdValue, CompareToSetting)
        VALUES (@r, 1, N'CycleRatio', N'GT', NULL, N'LostMultiplier');

        INSERT dbo.RetentionRules (Name, Description, BusinessReason, Priority, IsActive, TargetSegment, ReasonKind, CooldownDays, IsSystemDefault)
        VALUES (N'Overdue and quiet', N'No purchase for longer than RecencyMultiplier times the usual gap, and no inquiry, complaint, rating or action within the engagement window.',
                N'Camera buyers come back for lenses, accessories and upgrades on a rhythm; missing that rhythm with no other contact is the earliest sign they are drifting away.',
                20, 1, N'At risk', N'Recency', NULL, 1);
        SET @r = SCOPE_IDENTITY();
        INSERT dbo.RetentionRuleConditions (RuleId, LogicalGroup, Metric, Operator, ThresholdValue, CompareToSetting)
        VALUES (@r, 1, N'CycleRatio', N'GT', NULL, N'RecencyMultiplier'),
               (@r, 1, N'EngagedInWindow', N'EQ', 0, NULL);

        INSERT dbo.RetentionRules (Name, Description, BusinessReason, Priority, IsActive, TargetSegment, ReasonKind, CooldownDays, IsSystemDefault)
        VALUES (N'Complaint open too long', N'An unresolved complaint has been open longer than ComplaintTimeLimitDays.',
                N'An unresolved complaint is the most direct reason a customer leaves; the store follows up before the customer gives up waiting.',
                30, 1, N'At risk', N'Complaint', NULL, 1);
        SET @r = SCOPE_IDENTITY();
        INSERT dbo.RetentionRuleConditions (RuleId, LogicalGroup, Metric, Operator, ThresholdValue, CompareToSetting)
        VALUES (@r, 1, N'OpenComplaintDays', N'GT', NULL, N'ComplaintTimeLimitDays');

        INSERT dbo.RetentionRules (Name, Description, BusinessReason, Priority, IsActive, TargetSegment, ReasonKind, CooldownDays, IsSystemDefault)
        VALUES (N'Low recent rating', N'The average of the customer''s last ratings (RatingWindow) is below LowRatingThreshold.',
                N'Low feedback means the last experience went badly; reaching out while it is recent can repair the relationship.',
                40, 1, N'At risk', N'Rating', NULL, 1);
        SET @r = SCOPE_IDENTITY();
        INSERT dbo.RetentionRuleConditions (RuleId, LogicalGroup, Metric, Operator, ThresholdValue, CompareToSetting)
        VALUES (@r, 1, N'RecentAvgRating', N'LT', NULL, N'LowRatingThreshold');
    END
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN

    DECLARE @d TABLE (t sysname, v nvarchar(400));
    INSERT @d VALUES
     (N'RetentionRules', N'Store retention rules (final round note 2): when a rule''s conditions hold, vw_CustomerRisk puts the customer in its TargetSegment. Lowest Priority wins.'),
     (N'RetentionRuleConditions', N'Conditions of a retention rule: Metric Operator threshold. AND within a LogicalGroup, OR across groups. CompareToSetting reads TenantSettings.'),
     (N'RetentionRuleAudits', N'Who changed a retention rule, when, and its JSON before and after.');
    DECLARE @t sysname, @v nvarchar(400);
    DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT t, v FROM @d;
    OPEN c; FETCH NEXT FROM c INTO @t, @v;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        IF EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 1 AND major_id = OBJECT_ID(N'dbo.' + @t) AND minor_id = 0 AND name = N'MS_Description')
            EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
        ELSE
            EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
        FETCH NEXT FROM c INTO @t, @v;
    END
    CLOSE c; DEALLOCATE c;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    EXEC(N'
    CREATE OR ALTER VIEW dbo.vw_CustomerRisk
    AS
    /*
      R6 (D1 + D11): reads normalized Receipts + Purchases lines and uses store time (UTC+08:00).
      Final round P6 (note 2): the At risk and Lost segments come from the store''s active dbo.RetentionRules, evaluated
      here so every list, count, report and graph agrees. A rule matches when all conditions in any one LogicalGroup hold;
      the matching rule with the lowest Priority sets the segment. The four system rules reproduce the R6 logic exactly.
    */
    WITH cfg AS (
        SELECT TOP (1) * FROM dbo.TenantSettings WHERE SettingsId = 1
    ),
    today AS (
        SELECT CAST(DATEADD(HOUR, 8, SYSUTCDATETIME()) AS date) AS T
    ),
    receipts AS (
        SELECT r.CustomerId, r.ReceiptNo AS Receipt,
               r.PurchaseDate AS SaleDate, SUM(p.Amount) AS Amount
        FROM dbo.Receipts r
        JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
        WHERE p.IsVoided = 0
        GROUP BY r.CustomerId, r.ReceiptNo, r.PurchaseDate
    ),
    receiptGaps AS (
        SELECT r.CustomerId, r.SaleDate, r.Amount,
               DATEDIFF(day, LAG(r.SaleDate) OVER (PARTITION BY r.CustomerId ORDER BY r.SaleDate, r.Receipt), r.SaleDate) AS Gap
        FROM receipts r
    ),
    buyers AS (
        SELECT g.CustomerId, MIN(g.SaleDate) AS FirstSaleAt, MAX(g.SaleDate) AS LastSaleAt, COUNT(*) AS Receipts,
               SUM(g.Amount) AS LifetimeValue, AVG(CAST(g.Gap AS decimal(9, 1))) AS PersonalGap
        FROM receiptGaps g
        JOIN dbo.Customers c ON c.CustomerId = g.CustomerId AND c.IsActive = 1
        GROUP BY g.CustomerId
    ),
    categoryDays AS (
        SELECT DISTINCT r.CustomerId, p.CategoryId, r.PurchaseDate
        FROM dbo.Receipts r
        JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
        WHERE p.IsVoided = 0
    ),
    categoryGaps AS (
        SELECT d.CategoryId,
               DATEDIFF(day, LAG(d.PurchaseDate) OVER (PARTITION BY d.CustomerId, d.CategoryId ORDER BY d.PurchaseDate), d.PurchaseDate) AS Gap
        FROM categoryDays d
    ),
    categoryCycle AS (
        SELECT g.CategoryId, AVG(CAST(g.Gap AS decimal(9, 1))) AS Gap
        FROM categoryGaps g
        WHERE g.Gap IS NOT NULL
        GROUP BY g.CategoryId
    ),
    lastCategory AS (
        SELECT x.CustomerId, x.CategoryId
        FROM (SELECT r.CustomerId, p.CategoryId,
                     ROW_NUMBER() OVER (PARTITION BY r.CustomerId ORDER BY r.PurchaseDate DESC, p.PurchaseId DESC) AS n
              FROM dbo.Receipts r
              JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
              WHERE p.IsVoided = 0) x
        WHERE x.n = 1
    ),
    ratings AS (
        SELECT f.CustomerId, CAST(f.Rating AS decimal(4, 2)) AS Rating,
               ROW_NUMBER() OVER (PARTITION BY f.CustomerId ORDER BY f.CreatedAt DESC, f.FeedbackId DESC) AS n
        FROM dbo.Feedback f
    ),
    recentRating AS (
        SELECT r.CustomerId, AVG(r.Rating) AS AvgRating, COUNT(*) AS Ratings
        FROM ratings r CROSS JOIN cfg
        WHERE r.n <= cfg.RatingWindow
        GROUP BY r.CustomerId
    ),
    engagement AS (
        SELECT x.CustomerId, MAX(x.At) AS LastAt
        FROM (SELECT CustomerId, CreatedAt AS At FROM dbo.Inquiries
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Complaints
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Feedback
              UNION ALL SELECT CustomerId, CreatedAt FROM dbo.RetentionActions) x
        GROUP BY x.CustomerId
    ),
    openComplaints AS (
        SELECT c.CustomerId, MAX(DATEDIFF(day, c.CreatedAt, t.T)) AS OpenDays
        FROM dbo.Complaints c CROSS JOIN today t
        WHERE c.Status <> N''Resolved''
        GROUP BY c.CustomerId
    ),
    measured AS (
        SELECT b.CustomerId, b.FirstSaleAt, b.LastSaleAt, b.Receipts, b.LifetimeValue,
               CAST(CASE
                        WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN
                            CASE WHEN b.PersonalGap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE b.PersonalGap END
                        WHEN cc.Gap IS NOT NULL THEN
                            CASE WHEN cc.Gap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cc.Gap END
                        ELSE CASE WHEN cfg.DefaultCycleDays < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cfg.DefaultCycleDays END
                    END AS decimal(9, 1)) AS ExpectedCycleDays,
               CASE WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN N''Personal''
                    WHEN cc.Gap IS NOT NULL THEN N''Category''
                    ELSE N''Default'' END AS CycleSource,
               DATEDIFF(day, b.LastSaleAt, t.T) AS DaysSinceLast,
               CASE WHEN e.LastAt >= DATEADD(day, -cfg.EngagementWindowDays, CAST(t.T AS datetime2)) THEN 1 ELSE 0 END AS Engaged,
               oc.OpenDays,
               rr.AvgRating AS RecentAvgRating, rr.Ratings,
               cfg.RecencyMultiplier, cfg.LostMultiplier, cfg.ComplaintTimeLimitDays, cfg.LowRatingThreshold, cfg.NewCustomerDays,
               t.T
        FROM buyers b
        CROSS JOIN cfg
        CROSS JOIN today t
        LEFT JOIN lastCategory lc ON lc.CustomerId = b.CustomerId
        LEFT JOIN categoryCycle cc ON cc.CategoryId = lc.CategoryId
        LEFT JOIN engagement e ON e.CustomerId = b.CustomerId
        LEFT JOIN openComplaints oc ON oc.CustomerId = b.CustomerId
        LEFT JOIN recentRating rr ON rr.CustomerId = b.CustomerId
    ),
    rules AS (
        SELECT r.RuleId, r.Priority, r.TargetSegment, r.ReasonKind, r.Name
        FROM dbo.RetentionRules r
        WHERE r.IsActive = 1
    ),
    conds AS (
        SELECT c.RuleId, c.LogicalGroup, c.Metric, c.Operator,
               CAST(COALESCE(CASE c.CompareToSetting
                                 WHEN N''RecencyMultiplier'' THEN CAST(s.RecencyMultiplier AS decimal(18, 4))
                                 WHEN N''LostMultiplier'' THEN CAST(s.LostMultiplier AS decimal(18, 4))
                                 WHEN N''ComplaintTimeLimitDays'' THEN CAST(s.ComplaintTimeLimitDays AS decimal(18, 4))
                                 WHEN N''LowRatingThreshold'' THEN CAST(s.LowRatingThreshold AS decimal(18, 4))
                                 WHEN N''EngagementWindowDays'' THEN CAST(s.EngagementWindowDays AS decimal(18, 4))
                                 WHEN N''NewCustomerDays'' THEN CAST(s.NewCustomerDays AS decimal(18, 4))
                             END, c.ThresholdValue) AS decimal(18, 4)) AS Threshold
        FROM dbo.RetentionRuleConditions c
        JOIN rules r ON r.RuleId = c.RuleId
        CROSS JOIN cfg s
    ),
    flagged AS (
        SELECT m.*,
               CAST(CASE WHEN m.DaysSinceLast > m.RecencyMultiplier * m.ExpectedCycleDays AND m.Engaged = 0 THEN 1 ELSE 0 END AS bit) AS Overdue,
               CAST(CASE WHEN m.OpenDays > m.ComplaintTimeLimitDays THEN 1 ELSE 0 END AS bit) AS OpenComplaintPastLimit
        FROM measured m
    ),
    groupHits AS (
        SELECT f.CustomerId, k.RuleId
        FROM flagged f
        CROSS JOIN conds k
        CROSS APPLY (SELECT CAST(CASE k.Metric
                                     WHEN N''CycleRatio'' THEN f.DaysSinceLast
                                     WHEN N''DaysSinceLastPurchase'' THEN f.DaysSinceLast
                                     WHEN N''EngagedInWindow'' THEN f.Engaged
                                     WHEN N''OpenComplaintDays'' THEN f.OpenDays
                                     WHEN N''RecentAvgRating'' THEN f.RecentAvgRating
                                     WHEN N''LifetimeValue'' THEN f.LifetimeValue
                                     WHEN N''ReceiptsCount'' THEN f.Receipts
                                 END AS decimal(38, 6)) AS Lhs,
                            CASE WHEN k.Metric = N''CycleRatio'' THEN f.ExpectedCycleDays ELSE CAST(1 AS decimal(9, 1)) END AS Scale) v
        GROUP BY f.CustomerId, k.RuleId, k.LogicalGroup
        HAVING MIN(CASE WHEN v.Lhs IS NULL OR k.Threshold IS NULL THEN 0
                        WHEN k.Operator = N''GT''  AND v.Lhs >  k.Threshold * v.Scale THEN 1
                        WHEN k.Operator = N''GTE'' AND v.Lhs >= k.Threshold * v.Scale THEN 1
                        WHEN k.Operator = N''LT''  AND v.Lhs <  k.Threshold * v.Scale THEN 1
                        WHEN k.Operator = N''LTE'' AND v.Lhs <= k.Threshold * v.Scale THEN 1
                        WHEN k.Operator = N''EQ''  AND v.Lhs =  k.Threshold * v.Scale THEN 1
                        WHEN k.Operator = N''NEQ'' AND v.Lhs <> k.Threshold * v.Scale THEN 1
                        ELSE 0 END) = 1
    ),
    hits AS (
        SELECT h.CustomerId, r.RuleId, r.TargetSegment, r.ReasonKind, r.Name,
               ROW_NUMBER() OVER (PARTITION BY h.CustomerId ORDER BY r.Priority, r.RuleId) AS n
        FROM (SELECT DISTINCT CustomerId, RuleId FROM groupHits) h
        JOIN rules r ON r.RuleId = h.RuleId
    ),
    ruleAgg AS (
        SELECT h.CustomerId,
               MAX(CASE WHEN h.n = 1 THEN h.RuleId END) AS MatchedRuleId,
               MAX(CASE WHEN h.n = 1 THEN h.TargetSegment END) AS RuleSegment,
               MAX(CASE WHEN h.ReasonKind = N''Recency'' THEN 1 ELSE 0 END) AS RecencyReason,
               MAX(CASE WHEN h.ReasonKind = N''Complaint'' THEN 1 ELSE 0 END) AS ComplaintReason,
               MAX(CASE WHEN h.ReasonKind = N''Rating'' THEN 1 ELSE 0 END) AS RatingReason,
               STRING_AGG(CASE WHEN h.ReasonKind IS NULL THEN h.Name END, N'' · '') WITHIN GROUP (ORDER BY h.n) AS CustomReasons
        FROM hits h
        GROUP BY h.CustomerId
    )
    SELECT f.CustomerId,
           CAST(f.FirstSaleAt AS datetime2) AS FirstSaleAt,
           CAST(f.LastSaleAt AS datetime2) AS LastSaleAt,
           f.Receipts,
           CAST(f.LifetimeValue AS decimal(18, 2)) AS LifetimeValue,
           f.ExpectedCycleDays,
           f.CycleSource,
           f.DaysSinceLast,
           f.Overdue,
           f.OpenComplaintPastLimit,
           f.RecentAvgRating,
           CASE WHEN ra.RuleSegment IS NOT NULL THEN ra.RuleSegment
                WHEN f.FirstSaleAt >= DATEADD(day, -f.NewCustomerDays, f.T) THEN N''New''
                ELSE N''Active'' END AS Segment,
           NULLIF(CONCAT_WS(N'' · '',
               CASE WHEN ra.RecencyReason = 1 THEN
                   CONCAT(N''No purchase in '', f.DaysSinceLast, N'' days (usually every '', CAST(ROUND(f.ExpectedCycleDays, 0) AS int), N'')'') END,
               CASE WHEN ra.ComplaintReason = 1 THEN
                   CONCAT(N''Complaint open '', f.OpenDays, N'' days (limit '', f.ComplaintTimeLimitDays, N'')'') END,
               CASE WHEN ra.RatingReason = 1 THEN
                   CASE WHEN f.Ratings = 1 THEN CONCAT(N''Last rating '', FORMAT(f.RecentAvgRating, N''0.0'', N''en-US''))
                        ELSE CONCAT(N''Last '', f.Ratings, N'' ratings average '', FORMAT(f.RecentAvgRating, N''0.0'', N''en-US'')) END END,
               ra.CustomReasons), N'''') AS Reasons,
           ra.MatchedRuleId
    FROM flagged f
    LEFT JOIN ruleAgg ra ON ra.CustomerId = f.CustomerId;
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216034306_FinalP6RetentionRules'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261216034306_FinalP6RetentionRules', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [PromoConversionWindowDays] int NOT NULL DEFAULT 30;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    ALTER TABLE [EmailSends] ADD [ConversionWindowDays] smallint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    ALTER TABLE [EmailSends] ADD [ConvertedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    ALTER TABLE [EmailSends] ADD [ConvertedReceiptId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    CREATE TABLE [EmailSendEvidence] (
        [SendId] int NOT NULL,
        [CheckedAt] datetime2 NOT NULL CONSTRAINT [DF_EmailSendEvidence_CheckedAt] DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        [ConsentOptIn] bit NOT NULL,
        [ConsentAt] datetime2 NULL,
        [ConsentSource] nvarchar(20) NULL,
        [Unsubscribed] bit NOT NULL,
        [AddressValid] bit NOT NULL,
        [CooldownDays] int NOT NULL,
        [LastPromoAt] datetime2 NULL,
        [CooldownPassed] bit NOT NULL,
        [SentTodayBefore] int NOT NULL,
        [DailyCap] int NOT NULL,
        [Segment] nvarchar(20) NOT NULL,
        [TemplateId] int NOT NULL,
        [RuleId] int NULL,
        [TemplateReason] nvarchar(20) NOT NULL,
        [LastCategory] nvarchar(80) NULL,
        [CategoryMatch] nvarchar(80) NULL,
        [ValueBand] nvarchar(30) NULL,
        [LifetimeValue] decimal(18,2) NULL,
        CONSTRAINT [PK_EmailSendEvidence] PRIMARY KEY ([SendId]),
        CONSTRAINT [CK_EmailSendEvidence_DailyCap] CHECK ([SentTodayBefore] >= 0 AND [DailyCap] >= 0),
        CONSTRAINT [CK_EmailSendEvidence_TemplateReason] CHECK ([TemplateReason] IN (N'RuleDefault', N'CategoryMatch', N'StaffChoice')),
        CONSTRAINT [FK_EmailSendEvidence_EmailSends_SendId] FOREIGN KEY ([SendId]) REFERENCES [EmailSends] ([SendId]) ON DELETE CASCADE,
        CONSTRAINT [FK_EmailSendEvidence_EmailTemplates_TemplateId] FOREIGN KEY ([TemplateId]) REFERENCES [EmailTemplates] ([TemplateId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EmailSendEvidence_RetentionRules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [RetentionRules] ([RuleId]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    CREATE TABLE [RetentionActionEvidence] (
        [EvidenceId] bigint NOT NULL IDENTITY,
        [ActionId] int NOT NULL,
        [EvidenceType] nvarchar(20) NOT NULL,
        [Metric] nvarchar(40) NOT NULL,
        [Operator] nvarchar(12) NULL,
        [ObservedValue] decimal(18,4) NULL,
        [Threshold] decimal(18,4) NULL,
        [ThresholdSetting] nvarchar(40) NULL,
        [RuleId] int NULL,
        [SourceTable] nvarchar(40) NULL,
        [SourceId] int NULL,
        [Summary] nvarchar(300) NOT NULL,
        [RecordedAt] datetime2 NOT NULL CONSTRAINT [DF_RetentionActionEvidence_RecordedAt] DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        CONSTRAINT [PK_RetentionActionEvidence] PRIMARY KEY ([EvidenceId]),
        CONSTRAINT [CK_RetentionActionEvidence_EvidenceType] CHECK ([EvidenceType] IN (N'RuleCondition', N'Context')),
        CONSTRAINT [FK_RetentionActionEvidence_RetentionActions_ActionId] FOREIGN KEY ([ActionId]) REFERENCES [RetentionActions] ([ActionId]) ON DELETE CASCADE,
        CONSTRAINT [FK_RetentionActionEvidence_RetentionRules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [RetentionRules] ([RuleId]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    EXEC(N'UPDATE [TenantSettings] SET [PromoConversionWindowDays] = 30
    WHERE [SettingsId] = 1;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    EXEC(N'ALTER TABLE [TenantSettings] ADD CONSTRAINT [CK_TenantSettings_PromoConversionWindowDays] CHECK ([PromoConversionWindowDays] BETWEEN 1 AND 180)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    CREATE INDEX [IX_EmailSends_ConvertedReceiptId] ON [EmailSends] ([ConvertedReceiptId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    CREATE INDEX [IX_EmailSendEvidence_RuleId] ON [EmailSendEvidence] ([RuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    CREATE INDEX [IX_EmailSendEvidence_TemplateId] ON [EmailSendEvidence] ([TemplateId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    CREATE INDEX [IX_RetentionActionEvidence_ActionId] ON [RetentionActionEvidence] ([ActionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    CREATE INDEX [IX_RetentionActionEvidence_RuleId] ON [RetentionActionEvidence] ([RuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    ALTER TABLE [EmailSends] ADD CONSTRAINT [FK_EmailSends_Receipts_ConvertedReceiptId] FOREIGN KEY ([ConvertedReceiptId]) REFERENCES [Receipts] ([ReceiptId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN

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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN

    UPDATE s
    SET s.ConvertedReceiptId = x.ReceiptId, s.ConvertedAt = x.CreatedAt, s.ConversionWindowDays = 30
    FROM dbo.EmailSends s
    CROSS APPLY (
        SELECT TOP (1) r.ReceiptId, r.CreatedAt
        FROM dbo.Receipts r
        WHERE r.CustomerId = s.CustomerId
          AND r.PurchaseDate >= CAST(s.SentAt AS date)
          AND r.PurchaseDate <= DATEADD(day, 30, CAST(s.SentAt AS date))
          AND EXISTS (SELECT 1 FROM dbo.Purchases p WHERE p.ReceiptId = r.ReceiptId AND p.IsVoided = 0)
          AND NOT EXISTS (SELECT 1 FROM dbo.EmailSends s2
                          WHERE s2.CustomerId = s.CustomerId AND s2.TestMode = 0 AND s2.Status = N'Sent'
                            AND s2.SentAt > s.SentAt AND CAST(s2.SentAt AS date) <= r.PurchaseDate)
        ORDER BY r.PurchaseDate, r.ReceiptId
    ) x
    WHERE s.TestMode = 0 AND s.Status = N'Sent' AND s.ConvertedReceiptId IS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN

    DECLARE @d TABLE (t sysname, v nvarchar(400));
    INSERT @d VALUES
     (N'RetentionActionEvidence', N'Final round note 6/7: one frozen fact behind a retention action (rule condition with value seen and threshold, or context), written when the action is created and never updated.'),
     (N'EmailSendEvidence', N'Final round note 6/7: why one promotional email was sent (consent, opt-out, cooldown, daily cap, address, offer reason), frozen at send time. One row per EmailSends row.');
    DECLARE @t sysname, @v nvarchar(400);
    DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT t, v FROM @d;
    OPEN c; FETCH NEXT FROM c INTO @t, @v;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        IF EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 1 AND major_id = OBJECT_ID(N'dbo.' + @t) AND minor_id = 0 AND name = N'MS_Description')
            EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
        ELSE
            EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
        FETCH NEXT FROM c INTO @t, @v;
    END
    CLOSE c; DEALLOCATE c;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN

    CREATE OR ALTER TRIGGER dbo.TR_RetentionActionEvidence_Frozen ON dbo.RetentionActionEvidence AFTER UPDATE AS
    BEGIN
        SET NOCOUNT ON;
        IF UPDATE(ActionId) OR UPDATE(EvidenceType) OR UPDATE(Metric) OR UPDATE(Operator) OR UPDATE(ObservedValue) OR UPDATE(Threshold)
           OR UPDATE(ThresholdSetting) OR UPDATE(SourceTable) OR UPDATE(SourceId) OR UPDATE(Summary) OR UPDATE(RecordedAt)
            THROW 51007, N'Retention action evidence is a record of why the action was created and cannot be edited.', 1;
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN

    CREATE OR ALTER TRIGGER dbo.TR_EmailSendEvidence_Frozen ON dbo.EmailSendEvidence AFTER UPDATE AS
    BEGIN
        SET NOCOUNT ON;
        IF UPDATE(SendId) OR UPDATE(CheckedAt) OR UPDATE(ConsentOptIn) OR UPDATE(ConsentAt) OR UPDATE(ConsentSource) OR UPDATE(Unsubscribed)
           OR UPDATE(AddressValid) OR UPDATE(CooldownDays) OR UPDATE(LastPromoAt) OR UPDATE(CooldownPassed) OR UPDATE(SentTodayBefore)
           OR UPDATE(DailyCap) OR UPDATE(Segment) OR UPDATE(TemplateId) OR UPDATE(TemplateReason) OR UPDATE(LastCategory)
           OR UPDATE(CategoryMatch) OR UPDATE(ValueBand) OR UPDATE(LifetimeValue)
            THROW 51008, N'Email send evidence is a record of why the email was sent and cannot be edited.', 1;
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216050912_FinalP7Evidence'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261216050912_FinalP7Evidence', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216060916_FinalP7Holdouts'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [PromoHoldoutPercent] tinyint NOT NULL CONSTRAINT [DF_TenantSettings_PromoHoldoutPercent] DEFAULT CAST(0 AS tinyint);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216060916_FinalP7Holdouts'
)
BEGIN
    CREATE TABLE [PromotionHoldouts] (
        [HoldoutId] int NOT NULL IDENTITY,
        [CustomerId] int NOT NULL,
        [TemplateId] int NOT NULL,
        [RuleId] int NULL,
        [HeldOutAt] datetime2 NOT NULL CONSTRAINT [DF_PromotionHoldouts_HeldOutAt] DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        [HeldOutByUserId] nvarchar(450) NOT NULL,
        [Segment] nvarchar(20) NOT NULL,
        [LifetimeValue] decimal(18,2) NULL,
        [ConversionWindowDays] smallint NOT NULL CONSTRAINT [DF_PromotionHoldouts_ConversionWindowDays] DEFAULT CAST(30 AS smallint),
        [ConvertedReceiptId] int NULL,
        [ConvertedAt] datetime2 NULL,
        CONSTRAINT [PK_PromotionHoldouts] PRIMARY KEY ([HoldoutId]),
        CONSTRAINT [CK_PromotionHoldouts_Window] CHECK ([ConversionWindowDays] BETWEEN 1 AND 180),
        CONSTRAINT [FK_PromotionHoldouts_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PromotionHoldouts_EmailTemplates_TemplateId] FOREIGN KEY ([TemplateId]) REFERENCES [EmailTemplates] ([TemplateId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PromotionHoldouts_Receipts_ConvertedReceiptId] FOREIGN KEY ([ConvertedReceiptId]) REFERENCES [Receipts] ([ReceiptId]) ON DELETE SET NULL,
        CONSTRAINT [FK_PromotionHoldouts_RetentionRules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [RetentionRules] ([RuleId]) ON DELETE SET NULL,
        CONSTRAINT [FK_PromotionHoldouts_Users_HeldOutByUserId] FOREIGN KEY ([HeldOutByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216060916_FinalP7Holdouts'
)
BEGIN
    EXEC(N'ALTER TABLE [TenantSettings] ADD CONSTRAINT [CK_TenantSettings_PromoHoldout] CHECK ([PromoHoldoutPercent] BETWEEN 0 AND 50)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216060916_FinalP7Holdouts'
)
BEGIN
    CREATE INDEX [IX_PromotionHoldouts_ConvertedReceiptId] ON [PromotionHoldouts] ([ConvertedReceiptId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216060916_FinalP7Holdouts'
)
BEGIN
    CREATE INDEX [IX_PromotionHoldouts_CustomerId] ON [PromotionHoldouts] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216060916_FinalP7Holdouts'
)
BEGIN
    CREATE INDEX [IX_PromotionHoldouts_HeldOutByUserId] ON [PromotionHoldouts] ([HeldOutByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216060916_FinalP7Holdouts'
)
BEGIN
    CREATE INDEX [IX_PromotionHoldouts_RuleId] ON [PromotionHoldouts] ([RuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216060916_FinalP7Holdouts'
)
BEGIN
    CREATE INDEX [IX_PromotionHoldouts_TemplateId] ON [PromotionHoldouts] ([TemplateId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216060916_FinalP7Holdouts'
)
BEGIN

    IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 1 AND major_id = OBJECT_ID(N'dbo.PromotionHoldouts') AND minor_id = 0 AND name = N'MS_Description')
        EXEC sys.sp_addextendedproperty @name=N'MS_Description',
            @value=N'Optional control-group holdouts for eligible promotion recipients to measure incremental lift (Note 6, Decision D3=A).',
            @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=N'PromotionHoldouts';

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216060916_FinalP7Holdouts'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261216060916_FinalP7Holdouts', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [AutoRetentionEnabled] bit NOT NULL CONSTRAINT [DF_TenantSettings_AutoRetentionEnabled] DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    ALTER TABLE [TenantSettings] ADD [AutoRetentionRunHour] tinyint NOT NULL CONSTRAINT [DF_TenantSettings_AutoRetentionRunHour] DEFAULT CAST(8 AS tinyint);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    ALTER TABLE [RetentionRules] ADD [AutoSendTemplateId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    ALTER TABLE [RetentionRules] ADD [BlockIfOpenComplaint] bit NOT NULL CONSTRAINT [DF_RetentionRules_BlockIfOpenComplaint] DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    ALTER TABLE [RetentionRules] ADD [ExecutionMode] nvarchar(20) NOT NULL CONSTRAINT [DF_RetentionRules_ExecutionMode] DEFAULT N'Manual';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    ALTER TABLE [RetentionRules] ADD [MinLifetimeValue] decimal(12,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    CREATE TABLE [RetentionAutomationRuns] (
        [RunId] int NOT NULL IDENTITY,
        [StartedAt] datetime2 NOT NULL CONSTRAINT [DF_RetentionAutomationRuns_StartedAt] DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
        [FinishedAt] datetime2 NULL,
        [TriggerKind] nvarchar(20) NOT NULL,
        [RulesEvaluated] int NOT NULL CONSTRAINT [DF_RetentionAutomationRuns_RulesEvaluated] DEFAULT 0,
        [ActionsQueued] int NOT NULL CONSTRAINT [DF_RetentionAutomationRuns_ActionsQueued] DEFAULT 0,
        [EmailsAutoSent] int NOT NULL CONSTRAINT [DF_RetentionAutomationRuns_EmailsAutoSent] DEFAULT 0,
        [HoldoutsAssigned] int NOT NULL CONSTRAINT [DF_RetentionAutomationRuns_HoldoutsAssigned] DEFAULT 0,
        [SkippedCount] int NOT NULL CONSTRAINT [DF_RetentionAutomationRuns_SkippedCount] DEFAULT 0,
        [Status] nvarchar(20) NOT NULL,
        [Summary] nvarchar(500) NULL,
        CONSTRAINT [PK_RetentionAutomationRuns] PRIMARY KEY ([RunId]),
        CONSTRAINT [CK_RetentionAutomationRuns_Status] CHECK ([Status] IN (N'Running', N'Completed', N'Halted', N'Failed')),
        CONSTRAINT [CK_RetentionAutomationRuns_TriggerKind] CHECK ([TriggerKind] IN (N'Scheduled', N'ManualRun'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    EXEC(N'UPDATE [TenantSettings] SET [AutoRetentionRunHour] = CAST(8 AS tinyint)
    WHERE [SettingsId] = 1;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    EXEC(N'ALTER TABLE [TenantSettings] ADD CONSTRAINT [CK_TenantSettings_AutoRetentionRunHour] CHECK ([AutoRetentionRunHour] BETWEEN 0 AND 23)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    CREATE INDEX [IX_RetentionRules_AutoSendTemplateId] ON [RetentionRules] ([AutoSendTemplateId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    EXEC(N'ALTER TABLE [RetentionRules] ADD CONSTRAINT [CK_RetentionRules_ExecutionMode] CHECK ([ExecutionMode] IN (N''Manual'', N''AutoQueue'', N''Autonomous''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    EXEC(N'ALTER TABLE [RetentionRules] ADD CONSTRAINT [CK_RetentionRules_MinLifetimeValue] CHECK ([MinLifetimeValue] IS NULL OR [MinLifetimeValue] >= 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    CREATE INDEX [IX_RetentionAutomationRuns_StartedAt] ON [RetentionAutomationRuns] ([StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    ALTER TABLE [RetentionRules] ADD CONSTRAINT [FK_RetentionRules_EmailTemplates_AutoSendTemplateId] FOREIGN KEY ([AutoSendTemplateId]) REFERENCES [EmailTemplates] ([TemplateId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN

    DECLARE @v nvarchar(400) = N'Audit log of scheduled and on-demand autonomous/auto-queue retention engine runs (counts queued, auto-sent, held out, skipped, and halt reason).';
    IF EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 1 AND major_id = OBJECT_ID(N'dbo.RetentionAutomationRuns') AND minor_id = 0 AND name = N'MS_Description')
        EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=N'RetentionAutomationRuns';
    ELSE
        EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=N'RetentionAutomationRuns';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172901_TenantAutomationAndGrounds'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261216172901_TenantAutomationAndGrounds', N'10.0.16');
END;

COMMIT;
GO

