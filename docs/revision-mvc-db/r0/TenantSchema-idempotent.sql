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
    VALUES (N'20261118211701_InitialTenantCrm', N'10.0.14');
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
    VALUES (N'20261118222428_AddCustomersToTenantCrm', N'10.0.14');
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
    VALUES (N'20261118224452_AddSuppliersToTenantCrm', N'10.0.14');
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
    VALUES (N'20261118225535_AddInventoriesToTenantCrm', N'10.0.14');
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
    VALUES (N'20261119001100_AddBranches', N'10.0.14');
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
    VALUES (N'20261119002705_AddCrmInteractionsAndPurchases', N'10.0.14');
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
    VALUES (N'20261121163116_SalesByReceiptWaitlistSettings', N'10.0.14');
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
    VALUES (N'20261122012639_InteractionStatusHistory', N'10.0.14');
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
    VALUES (N'20261122020909_ProceduresUseAppTime', N'10.0.14');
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
    VALUES (N'20261122021235_ProceduresUseAppTimeCorrection', N'10.0.14');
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
    VALUES (N'20261122084927_StockCountLog', N'10.0.14');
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
    VALUES (N'20261122091954_CustomFieldRequired', N'10.0.14');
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
    VALUES (N'20261123064525_RiskSettings', N'10.0.14');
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
    VALUES (N'20261123152940_Retention', N'10.0.14');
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
    VALUES (N'20261201135500_IsSyncedColumns', N'10.0.14');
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
    VALUES (N'20261206052349_DropSuppliers', N'10.0.14');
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
    VALUES (N'20261206215225_PerfIndexes', N'10.0.14');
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
    VALUES (N'20261206220330_StoreDateInRiskView', N'10.0.14');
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
    VALUES (N'20261206231713_EmailConsent', N'10.0.14');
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
    VALUES (N'20261206232119_RetentionEmail', N'10.0.14');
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
    VALUES (N'20261211050020_SaleFields', N'10.0.14');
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
    VALUES (N'20261211061247_ConvertedReceipt', N'10.0.14');
END;

COMMIT;
GO

