BEGIN TRANSACTION;
DECLARE @var nvarchar(max);
SELECT @var = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[StockCountLogs]') AND [c].[name] = N'CountedAt');
IF @var IS NOT NULL EXEC(N'ALTER TABLE [StockCountLogs] DROP CONSTRAINT ' + @var + ';');
ALTER TABLE [StockCountLogs] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CountedAt];

DECLARE @var1 nvarchar(max);
SELECT @var1 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RetentionActions]') AND [c].[name] = N'CreatedAt');
IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [RetentionActions] DROP CONSTRAINT ' + @var1 + ';');
ALTER TABLE [RetentionActions] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];

ALTER TABLE [RetentionActions] ADD [OutcomeByUserId] nvarchar(450) NULL;

DECLARE @var2 nvarchar(max);
SELECT @var2 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Purchases]') AND [c].[name] = N'CreatedAt');
IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [Purchases] DROP CONSTRAINT ' + @var2 + ';');
ALTER TABLE [Purchases] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];

ALTER TABLE [Purchases] ADD [ReceiptId] int NULL;

DECLARE @var3 nvarchar(max);
SELECT @var3 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Products]') AND [c].[name] = N'CreatedAt');
IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [Products] DROP CONSTRAINT ' + @var3 + ';');
ALTER TABLE [Products] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];

DECLARE @var4 nvarchar(max);
SELECT @var4 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventories]') AND [c].[name] = N'LastUpdatedAt');
IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [Inventories] DROP CONSTRAINT ' + @var4 + ';');
ALTER TABLE [Inventories] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [LastUpdatedAt];

DECLARE @var5 nvarchar(max);
SELECT @var5 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inquiries]') AND [c].[name] = N'CreatedAt');
IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [Inquiries] DROP CONSTRAINT ' + @var5 + ';');
ALTER TABLE [Inquiries] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];

ALTER TABLE [Inquiries] ADD [ConvertedReceiptId] int NULL;

ALTER TABLE [GmailConnections] ADD [ConnectedByUserId] nvarchar(450) NULL;

DECLARE @var6 nvarchar(max);
SELECT @var6 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Feedback]') AND [c].[name] = N'CreatedAt');
IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [Feedback] DROP CONSTRAINT ' + @var6 + ';');
ALTER TABLE [Feedback] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];

DECLARE @var7 nvarchar(max);
SELECT @var7 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Customers]') AND [c].[name] = N'CreatedAt');
IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [Customers] DROP CONSTRAINT ' + @var7 + ';');
ALTER TABLE [Customers] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];

ALTER TABLE [Customers] ADD [EmailOptInByUserId] nvarchar(450) NULL;

DECLARE @var8 nvarchar(max);
SELECT @var8 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Complaints]') AND [c].[name] = N'CreatedAt');
IF @var8 IS NOT NULL EXEC(N'ALTER TABLE [Complaints] DROP CONSTRAINT ' + @var8 + ';');
ALTER TABLE [Complaints] ADD DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())) FOR [CreatedAt];

ALTER TABLE [Complaints] ADD [ReceiptId] int NULL;

CREATE TABLE [CategoryKinds] (
    [Code] nvarchar(8) NOT NULL,
    [DisplayName] nvarchar(60) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_CategoryKinds] PRIMARY KEY ([Code])
);

CREATE TABLE [ComplaintPriorities] (
    [Code] nvarchar(6) NOT NULL,
    [DisplayName] nvarchar(60) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_ComplaintPriorities] PRIMARY KEY ([Code])
);

CREATE TABLE [ComplaintStatuses] (
    [Code] nvarchar(12) NOT NULL,
    [DisplayName] nvarchar(60) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_ComplaintStatuses] PRIMARY KEY ([Code])
);

CREATE TABLE [CustomFieldOptions] (
    [CustomFieldOptionId] int NOT NULL IDENTITY,
    [FieldId] int NOT NULL,
    [OptionValue] nvarchar(80) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_CustomFieldOptions] PRIMARY KEY ([CustomFieldOptionId]),
    CONSTRAINT [FK_CustomFieldOptions_CustomFields_FieldId] FOREIGN KEY ([FieldId]) REFERENCES [CustomFields] ([FieldId]) ON DELETE NO ACTION
);

CREATE TABLE [CustomFieldTypes] (
    [Code] nvarchar(8) NOT NULL,
    [DisplayName] nvarchar(60) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_CustomFieldTypes] PRIMARY KEY ([Code])
);

CREATE TABLE [EmailSendStatuses] (
    [Code] nvarchar(12) NOT NULL,
    [DisplayName] nvarchar(60) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_EmailSendStatuses] PRIMARY KEY ([Code])
);

CREATE TABLE [GmailConnectionStatuses] (
    [Code] nvarchar(12) NOT NULL,
    [DisplayName] nvarchar(60) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_GmailConnectionStatuses] PRIMARY KEY ([Code])
);

CREATE TABLE [InquiryChannels] (
    [Code] nvarchar(10) NOT NULL,
    [DisplayName] nvarchar(60) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_InquiryChannels] PRIMARY KEY ([Code])
);

CREATE TABLE [InquiryStatuses] (
    [Code] nvarchar(17) NOT NULL,
    [DisplayName] nvarchar(60) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_InquiryStatuses] PRIMARY KEY ([Code])
);

CREATE TABLE [InsightSources] (
    [Code] nvarchar(40) NOT NULL,
    [DisplayName] nvarchar(60) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_InsightSources] PRIMARY KEY ([Code])
);

CREATE TABLE [PaymentMethods] (
    [Code] nvarchar(15) NOT NULL,
    [DisplayName] nvarchar(60) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_PaymentMethods] PRIMARY KEY ([Code])
);

CREATE TABLE [RetentionStatuses] (
    [Code] nvarchar(20) NOT NULL,
    [DisplayName] nvarchar(60) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_RetentionStatuses] PRIMARY KEY ([Code])
);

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

CREATE TABLE [WaitlistStatuses] (
    [Code] nvarchar(14) NOT NULL,
    [DisplayName] nvarchar(60) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_WaitlistStatuses] PRIMARY KEY ([Code])
);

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

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[CategoryKinds]'))
    SET IDENTITY_INSERT [CategoryKinds] ON;
INSERT INTO [CategoryKinds] ([Code], [DisplayName], [SortOrder])
VALUES (N'Product', N'Product', CAST(1 AS smallint)),
(N'Service', N'Service', CAST(2 AS smallint));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[CategoryKinds]'))
    SET IDENTITY_INSERT [CategoryKinds] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[ComplaintPriorities]'))
    SET IDENTITY_INSERT [ComplaintPriorities] ON;
INSERT INTO [ComplaintPriorities] ([Code], [DisplayName], [SortOrder])
VALUES (N'High', N'High', CAST(3 AS smallint)),
(N'Low', N'Low', CAST(1 AS smallint)),
(N'Medium', N'Medium', CAST(2 AS smallint));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[ComplaintPriorities]'))
    SET IDENTITY_INSERT [ComplaintPriorities] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[ComplaintStatuses]'))
    SET IDENTITY_INSERT [ComplaintStatuses] ON;
INSERT INTO [ComplaintStatuses] ([Code], [DisplayName], [SortOrder])
VALUES (N'In Progress', N'In Progress', CAST(2 AS smallint)),
(N'Open', N'Open', CAST(1 AS smallint)),
(N'Resolved', N'Resolved', CAST(3 AS smallint));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[ComplaintStatuses]'))
    SET IDENTITY_INSERT [ComplaintStatuses] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[CustomFieldTypes]'))
    SET IDENTITY_INSERT [CustomFieldTypes] ON;
INSERT INTO [CustomFieldTypes] ([Code], [DisplayName], [SortOrder])
VALUES (N'Choice', N'Choice', CAST(4 AS smallint)),
(N'Date', N'Date', CAST(3 AS smallint)),
(N'Number', N'Number', CAST(2 AS smallint)),
(N'Text', N'Text', CAST(1 AS smallint));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[CustomFieldTypes]'))
    SET IDENTITY_INSERT [CustomFieldTypes] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[EmailSendStatuses]'))
    SET IDENTITY_INSERT [EmailSendStatuses] ON;
INSERT INTO [EmailSendStatuses] ([Code], [DisplayName], [SortOrder])
VALUES (N'Failed', N'Failed', CAST(3 AS smallint)),
(N'Sending', N'Sending', CAST(1 AS smallint)),
(N'Sent', N'Sent', CAST(2 AS smallint));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[EmailSendStatuses]'))
    SET IDENTITY_INSERT [EmailSendStatuses] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[GmailConnectionStatuses]'))
    SET IDENTITY_INSERT [GmailConnectionStatuses] ON;
INSERT INTO [GmailConnectionStatuses] ([Code], [DisplayName], [SortOrder])
VALUES (N'Connected', N'Connected', CAST(1 AS smallint)),
(N'Expired', N'Expired', CAST(2 AS smallint));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[GmailConnectionStatuses]'))
    SET IDENTITY_INSERT [GmailConnectionStatuses] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[InquiryChannels]'))
    SET IDENTITY_INSERT [InquiryChannels] ON;
INSERT INTO [InquiryChannels] ([Code], [DisplayName], [SortOrder])
VALUES (N'Chat', N'Chat', CAST(3 AS smallint)),
(N'Email', N'Email', CAST(4 AS smallint)),
(N'Phone', N'Phone', CAST(2 AS smallint)),
(N'Walk-in', N'Walk-in', CAST(1 AS smallint));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[InquiryChannels]'))
    SET IDENTITY_INSERT [InquiryChannels] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[InquiryStatuses]'))
    SET IDENTITY_INSERT [InquiryStatuses] ON;
INSERT INTO [InquiryStatuses] ([Code], [DisplayName], [SortOrder])
VALUES (N'Closed', N'Closed', CAST(4 AS smallint)),
(N'Converted', N'Converted', CAST(3 AS smallint)),
(N'Open', N'Open', CAST(1 AS smallint)),
(N'Waiting for Stock', N'Waiting for Stock', CAST(2 AS smallint));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[InquiryStatuses]'))
    SET IDENTITY_INSERT [InquiryStatuses] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[InsightSources]'))
    SET IDENTITY_INSERT [InsightSources] ON;
INSERT INTO [InsightSources] ([Code], [DisplayName], [SortOrder])
VALUES (N'Active customers', N'Active customers', CAST(1 AS smallint)),
(N'At-risk customers', N'At-risk customers', CAST(6 AS smallint)),
(N'Average rating', N'Average rating', CAST(5 AS smallint)),
(N'Complaint resolution', N'Complaint resolution', CAST(4 AS smallint)),
(N'Graph 1', N'Graph 1', CAST(8 AS smallint)),
(N'Graph 2', N'Graph 2', CAST(9 AS smallint)),
(N'Graph 3', N'Graph 3', CAST(10 AS smallint)),
(N'Graph 4', N'Graph 4', CAST(11 AS smallint)),
(N'Graph 5', N'Graph 5', CAST(12 AS smallint)),
(N'Graph 6', N'Graph 6', CAST(13 AS smallint)),
(N'Inquiry conversion', N'Inquiry conversion', CAST(3 AS smallint)),
(N'Repeat customer rate', N'Repeat customer rate', CAST(2 AS smallint)),
(N'Retention success', N'Retention success', CAST(7 AS smallint));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[InsightSources]'))
    SET IDENTITY_INSERT [InsightSources] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[PaymentMethods]'))
    SET IDENTITY_INSERT [PaymentMethods] ON;
INSERT INTO [PaymentMethods] ([Code], [DisplayName], [SortOrder])
VALUES (N'Bank Transfer', N'Bank Transfer', CAST(4 AS smallint)),
(N'Card', N'Card', CAST(2 AS smallint)),
(N'Cash', N'Cash', CAST(1 AS smallint)),
(N'E-Wallet', N'E-Wallet', CAST(3 AS smallint));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[PaymentMethods]'))
    SET IDENTITY_INSERT [PaymentMethods] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[RetentionStatuses]'))
    SET IDENTITY_INSERT [RetentionStatuses] ON;
INSERT INTO [RetentionStatuses] ([Code], [DisplayName], [SortOrder])
VALUES (N'Lost', N'Lost', CAST(4 AS smallint)),
(N'No response', N'No response', CAST(3 AS smallint)),
(N'Pending', N'Pending', CAST(1 AS smallint)),
(N'Retained', N'Retained', CAST(2 AS smallint));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[RetentionStatuses]'))
    SET IDENTITY_INSERT [RetentionStatuses] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[WaitlistStatuses]'))
    SET IDENTITY_INSERT [WaitlistStatuses] ON;
INSERT INTO [WaitlistStatuses] ([Code], [DisplayName], [SortOrder])
VALUES (N'Contacted', N'Contacted', CAST(2 AS smallint)),
(N'Not interested', N'Not interested', CAST(4 AS smallint)),
(N'Sold', N'Sold', CAST(3 AS smallint)),
(N'Waiting', N'Waiting', CAST(1 AS smallint));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[WaitlistStatuses]'))
    SET IDENTITY_INSERT [WaitlistStatuses] OFF;

CREATE INDEX [IX_StockCountLogs_CountedBy] ON [StockCountLogs] ([CountedBy]);

CREATE INDEX [IX_RetentionActions_AssignedToUserId] ON [RetentionActions] ([AssignedToUserId]);

CREATE INDEX [IX_RetentionActions_CreatedByUserId] ON [RetentionActions] ([CreatedByUserId]);

CREATE INDEX [IX_RetentionActions_InsightSource] ON [RetentionActions] ([InsightSource]);

CREATE INDEX [IX_RetentionActions_OutcomeByUserId] ON [RetentionActions] ([OutcomeByUserId]);

CREATE INDEX [IX_Purchases_CreatedBy] ON [Purchases] ([CreatedBy]);

CREATE INDEX [IX_Purchases_PaymentMethod] ON [Purchases] ([PaymentMethod]);

CREATE INDEX [IX_Purchases_ReceiptId_IsVoided] ON [Purchases] ([ReceiptId], [IsVoided]) INCLUDE ([Amount]);

CREATE INDEX [IX_Purchases_VoidedBy] ON [Purchases] ([VoidedBy]);

CREATE INDEX [IX_ProductCategories_Kind] ON [ProductCategories] ([Kind]);

CREATE INDEX [IX_Inquiries_Channel] ON [Inquiries] ([Channel]);

CREATE INDEX [IX_Inquiries_ConvertedReceiptId] ON [Inquiries] ([ConvertedReceiptId]);

CREATE INDEX [IX_Inquiries_CreatedBy] ON [Inquiries] ([CreatedBy]);

CREATE INDEX [IX_Inquiries_Status] ON [Inquiries] ([Status]);

CREATE INDEX [IX_Inquiries_WaitlistStatus] ON [Inquiries] ([WaitlistStatus]);

CREATE INDEX [IX_GmailConnections_ConnectedByUserId] ON [GmailConnections] ([ConnectedByUserId]);

CREATE INDEX [IX_GmailConnections_Status] ON [GmailConnections] ([Status]);

CREATE INDEX [IX_Feedback_CreatedBy] ON [Feedback] ([CreatedBy]);

CREATE INDEX [IX_EmailSends_SentByUserId] ON [EmailSends] ([SentByUserId]);

CREATE INDEX [IX_CustomFields_FieldType] ON [CustomFields] ([FieldType]);

CREATE INDEX [IX_Customers_EmailOptInByUserId] ON [Customers] ([EmailOptInByUserId]);

CREATE INDEX [IX_Complaints_CreatedBy] ON [Complaints] ([CreatedBy]);

CREATE INDEX [IX_Complaints_Priority] ON [Complaints] ([Priority]);

CREATE INDEX [IX_Complaints_ReceiptId] ON [Complaints] ([ReceiptId]);

CREATE INDEX [IX_Complaints_ResolvedBy] ON [Complaints] ([ResolvedBy]);

CREATE INDEX [IX_Complaints_Status] ON [Complaints] ([Status]);

CREATE UNIQUE INDEX [UQ_Branches_BranchName] ON [Branches] ([BranchName]);

CREATE INDEX [IX_ComplaintStatusChanges_ChangedBy] ON [ComplaintStatusChanges] ([ChangedBy]);

CREATE INDEX [IX_ComplaintStatusChanges_ComplaintId_ChangedAt] ON [ComplaintStatusChanges] ([ComplaintId], [ChangedAt]);

CREATE INDEX [IX_ComplaintStatusChanges_FromStatus] ON [ComplaintStatusChanges] ([FromStatus]);

CREATE INDEX [IX_ComplaintStatusChanges_ToStatus] ON [ComplaintStatusChanges] ([ToStatus]);

CREATE UNIQUE INDEX [UQ_ComplaintStatusChanges_ClientRowId] ON [ComplaintStatusChanges] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL;

CREATE UNIQUE INDEX [UQ_CustomFieldOptions_FieldId_OptionValue] ON [CustomFieldOptions] ([FieldId], [OptionValue]);

CREATE INDEX [IX_InquiryStatusChanges_ChangedBy] ON [InquiryStatusChanges] ([ChangedBy]);

CREATE INDEX [IX_InquiryStatusChanges_InquiryId_ChangedAt] ON [InquiryStatusChanges] ([InquiryId], [ChangedAt]);

CREATE UNIQUE INDEX [UQ_InquiryStatusChanges_ClientRowId] ON [InquiryStatusChanges] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL;

CREATE INDEX [IX_Receipts_BranchId_PurchaseDate] ON [Receipts] ([BranchId], [PurchaseDate]);

CREATE INDEX [IX_Receipts_CreatedBy] ON [Receipts] ([CreatedBy]);

CREATE INDEX [IX_Receipts_CustomerId_PurchaseDate] ON [Receipts] ([CustomerId], [PurchaseDate]);

CREATE INDEX [IX_Receipts_PaymentMethod] ON [Receipts] ([PaymentMethod]);

CREATE UNIQUE INDEX [UQ_Receipts_ClientRowId] ON [Receipts] ([ClientRowId]) WHERE [ClientRowId] IS NOT NULL;

CREATE UNIQUE INDEX [UQ_Receipts_ReceiptNo] ON [Receipts] ([ReceiptNo]);

CREATE INDEX [IX_Users_BranchId] ON [Users] ([BranchId]);

CREATE UNIQUE INDEX [UQ_Users_Username] ON [Users] ([Username]);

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

ALTER TABLE [Complaints] ADD CONSTRAINT [FK_Complaints_ComplaintPriorities_Priority] FOREIGN KEY ([Priority]) REFERENCES [ComplaintPriorities] ([Code]) ON DELETE NO ACTION;

ALTER TABLE [Complaints] ADD CONSTRAINT [FK_Complaints_ComplaintStatuses_Status] FOREIGN KEY ([Status]) REFERENCES [ComplaintStatuses] ([Code]) ON DELETE NO ACTION;

ALTER TABLE [Complaints] ADD CONSTRAINT [FK_Complaints_Receipts_ReceiptId] FOREIGN KEY ([ReceiptId]) REFERENCES [Receipts] ([ReceiptId]) ON DELETE NO ACTION;

ALTER TABLE [Complaints] ADD CONSTRAINT [FK_Complaints_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;

ALTER TABLE [Complaints] ADD CONSTRAINT [FK_Complaints_Users_ResolvedBy] FOREIGN KEY ([ResolvedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;

ALTER TABLE [Customers] ADD CONSTRAINT [FK_Customers_Users_EmailOptInByUserId] FOREIGN KEY ([EmailOptInByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;

ALTER TABLE [CustomFields] ADD CONSTRAINT [FK_CustomFields_CustomFieldTypes_FieldType] FOREIGN KEY ([FieldType]) REFERENCES [CustomFieldTypes] ([Code]) ON DELETE NO ACTION;

ALTER TABLE [EmailSends] ADD CONSTRAINT [FK_EmailSends_EmailSendStatuses_Status] FOREIGN KEY ([Status]) REFERENCES [EmailSendStatuses] ([Code]) ON DELETE NO ACTION;

ALTER TABLE [EmailSends] ADD CONSTRAINT [FK_EmailSends_Users_SentByUserId] FOREIGN KEY ([SentByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;

ALTER TABLE [Feedback] ADD CONSTRAINT [FK_Feedback_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;

ALTER TABLE [GmailConnections] ADD CONSTRAINT [FK_GmailConnections_GmailConnectionStatuses_Status] FOREIGN KEY ([Status]) REFERENCES [GmailConnectionStatuses] ([Code]) ON DELETE NO ACTION;

ALTER TABLE [GmailConnections] ADD CONSTRAINT [FK_GmailConnections_Users_ConnectedByUserId] FOREIGN KEY ([ConnectedByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;

ALTER TABLE [Inquiries] ADD CONSTRAINT [FK_Inquiries_InquiryChannels_Channel] FOREIGN KEY ([Channel]) REFERENCES [InquiryChannels] ([Code]) ON DELETE NO ACTION;

ALTER TABLE [Inquiries] ADD CONSTRAINT [FK_Inquiries_InquiryStatuses_Status] FOREIGN KEY ([Status]) REFERENCES [InquiryStatuses] ([Code]) ON DELETE NO ACTION;

ALTER TABLE [Inquiries] ADD CONSTRAINT [FK_Inquiries_Receipts_ConvertedReceiptId] FOREIGN KEY ([ConvertedReceiptId]) REFERENCES [Receipts] ([ReceiptId]) ON DELETE NO ACTION;

ALTER TABLE [Inquiries] ADD CONSTRAINT [FK_Inquiries_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;

ALTER TABLE [Inquiries] ADD CONSTRAINT [FK_Inquiries_WaitlistStatuses_WaitlistStatus] FOREIGN KEY ([WaitlistStatus]) REFERENCES [WaitlistStatuses] ([Code]) ON DELETE NO ACTION;

ALTER TABLE [ProductCategories] ADD CONSTRAINT [FK_ProductCategories_CategoryKinds_Kind] FOREIGN KEY ([Kind]) REFERENCES [CategoryKinds] ([Code]) ON DELETE NO ACTION;

ALTER TABLE [Purchases] ADD CONSTRAINT [FK_Purchases_PaymentMethods_PaymentMethod] FOREIGN KEY ([PaymentMethod]) REFERENCES [PaymentMethods] ([Code]) ON DELETE NO ACTION;

ALTER TABLE [Purchases] ADD CONSTRAINT [FK_Purchases_Receipts_ReceiptId] FOREIGN KEY ([ReceiptId]) REFERENCES [Receipts] ([ReceiptId]) ON DELETE NO ACTION;

ALTER TABLE [Purchases] ADD CONSTRAINT [FK_Purchases_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;

ALTER TABLE [Purchases] ADD CONSTRAINT [FK_Purchases_Users_VoidedBy] FOREIGN KEY ([VoidedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;

ALTER TABLE [RetentionActions] ADD CONSTRAINT [FK_RetentionActions_InsightSources_InsightSource] FOREIGN KEY ([InsightSource]) REFERENCES [InsightSources] ([Code]) ON DELETE NO ACTION;

ALTER TABLE [RetentionActions] ADD CONSTRAINT [FK_RetentionActions_RetentionStatuses_Status] FOREIGN KEY ([Status]) REFERENCES [RetentionStatuses] ([Code]) ON DELETE NO ACTION;

ALTER TABLE [RetentionActions] ADD CONSTRAINT [FK_RetentionActions_Users_AssignedToUserId] FOREIGN KEY ([AssignedToUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;

ALTER TABLE [RetentionActions] ADD CONSTRAINT [FK_RetentionActions_Users_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;

ALTER TABLE [RetentionActions] ADD CONSTRAINT [FK_RetentionActions_Users_OutcomeByUserId] FOREIGN KEY ([OutcomeByUserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;

ALTER TABLE [StockCountLogs] ADD CONSTRAINT [FK_StockCountLogs_Users_CountedBy] FOREIGN KEY ([CountedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;


DECLARE @renSql nvarchar(max) = N'';
SELECT @renSql += N'EXEC sp_rename N''dbo.' + QUOTENAME(dc.name) + N''', N''DF_' + t.name + N'_' + c.name + N''', N''OBJECT'';' + CHAR(10)
FROM sys.default_constraints dc
JOIN sys.tables t ON t.object_id = dc.parent_object_id
JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.name LIKE N'DF[_][_]%'
  AND t.name NOT LIKE N'[_][_]%';
IF LEN(@renSql) > 0 EXEC sp_executesql @renSql;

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

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261212103750_TenantR6Expand', N'10.0.14');

COMMIT;
GO

