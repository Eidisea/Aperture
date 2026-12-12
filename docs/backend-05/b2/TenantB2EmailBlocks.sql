BEGIN TRANSACTION;
ALTER TABLE [EmailTemplates] ADD [PreviewText] nvarchar(150) NULL;

CREATE TABLE [EmailBlockTypes] (
    [BlockTypeId] tinyint NOT NULL,
    [Name] nvarchar(30) NOT NULL,
    CONSTRAINT [PK_EmailBlockTypes] PRIMARY KEY ([BlockTypeId])
);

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

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'BlockTypeId', N'Name') AND [object_id] = OBJECT_ID(N'[EmailBlockTypes]'))
    SET IDENTITY_INSERT [EmailBlockTypes] ON;
INSERT INTO [EmailBlockTypes] ([BlockTypeId], [Name])
VALUES (CAST(1 AS tinyint), N'Header image'),
(CAST(2 AS tinyint), N'Heading'),
(CAST(3 AS tinyint), N'Text'),
(CAST(4 AS tinyint), N'Image'),
(CAST(5 AS tinyint), N'Button'),
(CAST(6 AS tinyint), N'Divider');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'BlockTypeId', N'Name') AND [object_id] = OBJECT_ID(N'[EmailBlockTypes]'))
    SET IDENTITY_INSERT [EmailBlockTypes] OFF;

CREATE UNIQUE INDEX [UQ_EmailBlockTypes_Name] ON [EmailBlockTypes] ([Name]);

CREATE INDEX [IX_EmailImages_UploadedByUserId] ON [EmailImages] ([UploadedByUserId]);

CREATE INDEX [IX_EmailTemplateBlocks_BlockTypeId] ON [EmailTemplateBlocks] ([BlockTypeId]);

CREATE INDEX [IX_EmailTemplateBlocks_ImageId] ON [EmailTemplateBlocks] ([ImageId]);

CREATE UNIQUE INDEX [UX_EmailTemplateBlocks_TemplateId_SortOrder] ON [EmailTemplateBlocks] ([TemplateId], [SortOrder]);


DECLARE @sql nvarchar(max) = N'';
SELECT @sql += N'EXEC sp_rename N''dbo.' + QUOTENAME(dc.name) + N''', N''DF_' + t.name + N'_' + col.name + N''', N''OBJECT'';' + CHAR(10)
FROM sys.default_constraints dc
JOIN sys.tables t ON t.object_id = dc.parent_object_id
JOIN sys.columns col ON col.object_id = dc.parent_object_id AND col.column_id = dc.parent_column_id
WHERE dc.name LIKE N'DF[_][_]%' AND t.name NOT LIKE N'[_][_]%';
IF LEN(@sql) > 0 EXEC sp_executesql @sql;


INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261212170822_TenantB2EmailBlocks', N'10.0.14');

COMMIT;
GO

