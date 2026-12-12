BEGIN TRANSACTION;
CREATE TABLE [ConversationKinds] (
    [KindId] tinyint NOT NULL,
    [Name] nvarchar(30) NOT NULL,
    CONSTRAINT [PK_ConversationKinds] PRIMARY KEY ([KindId])
);

CREATE TABLE [NotificationKinds] (
    [KindId] tinyint NOT NULL,
    [Name] nvarchar(40) NOT NULL,
    CONSTRAINT [PK_NotificationKinds] PRIMARY KEY ([KindId])
);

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

CREATE TABLE [ConversationMembers] (
    [ConversationId] int NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [LastReadMessageId] int NULL,
    [JoinedAt] datetime2 NOT NULL DEFAULT (DATEADD(HOUR, 8, SYSUTCDATETIME())),
    CONSTRAINT [PK_ConversationMembers] PRIMARY KEY ([ConversationId], [UserId]),
    CONSTRAINT [FK_ConversationMembers_Conversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [Conversations] ([ConversationId]) ON DELETE CASCADE,
    CONSTRAINT [FK_ConversationMembers_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
);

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

CREATE TABLE [MessageMentions] (
    [MessageId] int NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_MessageMentions] PRIMARY KEY ([MessageId], [UserId]),
    CONSTRAINT [FK_MessageMentions_StaffMessages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [StaffMessages] ([MessageId]) ON DELETE CASCADE,
    CONSTRAINT [FK_MessageMentions_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
);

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

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'KindId', N'Name') AND [object_id] = OBJECT_ID(N'[ConversationKinds]'))
    SET IDENTITY_INSERT [ConversationKinds] ON;
INSERT INTO [ConversationKinds] ([KindId], [Name])
VALUES (CAST(1 AS tinyint), N'Branch team'),
(CAST(2 AS tinyint), N'Direct');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'KindId', N'Name') AND [object_id] = OBJECT_ID(N'[ConversationKinds]'))
    SET IDENTITY_INSERT [ConversationKinds] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'KindId', N'Name') AND [object_id] = OBJECT_ID(N'[NotificationKinds]'))
    SET IDENTITY_INSERT [NotificationKinds] ON;
INSERT INTO [NotificationKinds] ([KindId], [Name])
VALUES (CAST(1 AS tinyint), N'Mention'),
(CAST(2 AS tinyint), N'Direct message'),
(CAST(3 AS tinyint), N'Back in stock'),
(CAST(4 AS tinyint), N'Complaint near limit'),
(CAST(5 AS tinyint), N'Complaint past limit'),
(CAST(6 AS tinyint), N'Retention action due'),
(CAST(7 AS tinyint), N'Assigned to you');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'KindId', N'Name') AND [object_id] = OBJECT_ID(N'[NotificationKinds]'))
    SET IDENTITY_INSERT [NotificationKinds] OFF;

CREATE UNIQUE INDEX [UQ_ConversationKinds_Name] ON [ConversationKinds] ([Name]);

CREATE INDEX [IX_ConversationMembers_UserId] ON [ConversationMembers] ([UserId]);

CREATE INDEX [IX_Conversations_KindId] ON [Conversations] ([KindId]);

CREATE UNIQUE INDEX [UX_Conversations_BranchTeam] ON [Conversations] ([BranchId]) WHERE [KindId] = 1 AND [BranchId] IS NOT NULL;

CREATE INDEX [IX_MessageMentions_UserId] ON [MessageMentions] ([UserId]);

CREATE UNIQUE INDEX [UQ_NotificationKinds_Name] ON [NotificationKinds] ([Name]);

CREATE INDEX [IX_Notifications_ActionId] ON [Notifications] ([ActionId]);

CREATE INDEX [IX_Notifications_ComplaintId] ON [Notifications] ([ComplaintId]);

CREATE INDEX [IX_Notifications_CustomerId] ON [Notifications] ([CustomerId]);

CREATE INDEX [IX_Notifications_InquiryId] ON [Notifications] ([InquiryId]);

CREATE INDEX [IX_Notifications_ItemId] ON [Notifications] ([ItemId]);

CREATE INDEX [IX_Notifications_KindId] ON [Notifications] ([KindId]);

CREATE INDEX [IX_Notifications_MessageId] ON [Notifications] ([MessageId]);

CREATE INDEX [IX_Notifications_UserId_NotificationId] ON [Notifications] ([UserId], [NotificationId] DESC);

CREATE INDEX [IX_Notifications_UserId_Unread] ON [Notifications] ([UserId]) WHERE [ReadAt] IS NULL;

CREATE UNIQUE INDEX [UX_Notifications_Daily_Action] ON [Notifications] ([UserId], [KindId], [ActionId], [NoticeDay]) WHERE [ActionId] IS NOT NULL AND [NoticeDay] IS NOT NULL;

CREATE UNIQUE INDEX [UX_Notifications_Daily_Complaint] ON [Notifications] ([UserId], [KindId], [ComplaintId], [NoticeDay]) WHERE [ComplaintId] IS NOT NULL AND [NoticeDay] IS NOT NULL;

CREATE UNIQUE INDEX [UX_Notifications_Daily_Item] ON [Notifications] ([UserId], [KindId], [ItemId], [NoticeDay]) WHERE [ItemId] IS NOT NULL AND [NoticeDay] IS NOT NULL;

CREATE INDEX [IX_StaffMessages_ComplaintId] ON [StaffMessages] ([ComplaintId]);

CREATE INDEX [IX_StaffMessages_ConversationId_MessageId] ON [StaffMessages] ([ConversationId], [MessageId]);

CREATE INDEX [IX_StaffMessages_CustomerId] ON [StaffMessages] ([CustomerId]);

CREATE INDEX [IX_StaffMessages_InquiryId] ON [StaffMessages] ([InquiryId]);

CREATE INDEX [IX_StaffMessages_ItemId] ON [StaffMessages] ([ItemId]);

CREATE INDEX [IX_StaffMessages_SenderUserId] ON [StaffMessages] ([SenderUserId]);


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


INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261212160307_TenantB1Messaging', N'10.0.14');

COMMIT;
GO

