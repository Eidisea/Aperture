BEGIN TRANSACTION;
DROP INDEX [IX_CompanyDatabases_CompanyId] ON [CompanyDatabases];

DECLARE @var nvarchar(max);
SELECT @var = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Companies]') AND [c].[name] = N'CreatedAt');
IF @var IS NOT NULL EXEC(N'ALTER TABLE [Companies] DROP CONSTRAINT ' + @var + ';');
ALTER TABLE [Companies] ADD DEFAULT (SYSUTCDATETIME()) FOR [CreatedAt];

DECLARE @var1 nvarchar(max);
SELECT @var1 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[AspNetUsers]') AND [c].[name] = N'CreatedAt');
IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [AspNetUsers] DROP CONSTRAINT ' + @var1 + ';');
ALTER TABLE [AspNetUsers] ADD DEFAULT (SYSUTCDATETIME()) FOR [CreatedAt];

CREATE TABLE [CompanyStatuses] (
    [StatusCode] nvarchar(10) NOT NULL,
    [DisplayName] nvarchar(40) NOT NULL,
    [SortOrder] smallint NOT NULL,
    CONSTRAINT [PK_CompanyStatuses] PRIMARY KEY ([StatusCode])
);

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'StatusCode', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[CompanyStatuses]'))
    SET IDENTITY_INSERT [CompanyStatuses] ON;
INSERT INTO [CompanyStatuses] ([StatusCode], [DisplayName], [SortOrder])
VALUES (N'Active', N'Active', CAST(1 AS smallint)),
(N'Suspended', N'Suspended', CAST(2 AS smallint));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'StatusCode', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[CompanyStatuses]'))
    SET IDENTITY_INSERT [CompanyStatuses] OFF;


DELETE FROM dbo.CompanyDatabases
WHERE CompanyDatabaseId = 3 AND CompanyId = 1 AND DatabaseName = N'db79622' AND CredentialKey = N'';

CREATE UNIQUE INDEX [UQ_CompanyDatabases_ActiveCompany] ON [CompanyDatabases] ([CompanyId]) WHERE [IsActive] = 1;

ALTER TABLE [CompanyDatabases] ADD CONSTRAINT [CK_CompanyDatabases_Encrypted] CHECK ([SqlPasswordEnc] IS NULL OR [SqlPasswordEnc] LIKE N'v1:%');

CREATE INDEX [IX_Companies_Status] ON [Companies] ([Status]);

ALTER TABLE [Companies] ADD CONSTRAINT [CK_Companies_SubscriptionDates] CHECK ([SubscriptionEnd] >= [SubscriptionStart]);

ALTER TABLE [Companies] ADD CONSTRAINT [FK_Companies_CompanyStatuses_Status] FOREIGN KEY ([Status]) REFERENCES [CompanyStatuses] ([StatusCode]) ON DELETE NO ACTION;


DECLARE @dropSql nvarchar(max) = N'';
SELECT @dropSql += N'ALTER TABLE dbo.Companies DROP CONSTRAINT ' + QUOTENAME(dc.name) + N';' + CHAR(10)
FROM sys.default_constraints dc
JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Companies')
  AND c.name IN (N'SubscriptionStart', N'SubscriptionEnd');
IF LEN(@dropSql) > 0 EXEC sp_executesql @dropSql;

DECLARE @renSql nvarchar(max) = N'';
SELECT @renSql += N'EXEC sp_rename N''dbo.' + QUOTENAME(dc.name) + N''', N''DF_' + t.name + N'_' + c.name + N''', N''OBJECT'';' + CHAR(10)
FROM sys.default_constraints dc
JOIN sys.tables t ON t.object_id = dc.parent_object_id
JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.name LIKE N'DF[_][_]%'
  AND t.name NOT LIKE N'[_][_]%';
IF LEN(@renSql) > 0 EXEC sp_executesql @renSql;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261212103726_MasterR6Expand', N'10.0.14');

COMMIT;
GO

