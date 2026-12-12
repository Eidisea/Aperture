BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM dbo.CompanyDatabases WHERE LEN(CredentialKey) > 60)
    THROW 51101, N'R7 contract aborted: CompanyDatabases.CredentialKey has a value longer than 60 characters.', 1;

ALTER TABLE [Companies] DROP CONSTRAINT [CK_Companies_Status];

DECLARE @var nvarchar(max);
SELECT @var = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Companies]') AND [c].[name] = N'IsActive');
IF @var IS NOT NULL EXEC(N'ALTER TABLE [Companies] DROP CONSTRAINT ' + @var + ';');
ALTER TABLE [Companies] DROP COLUMN [IsActive];

DECLARE @var1 nvarchar(max);
SELECT @var1 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CompanyDatabases]') AND [c].[name] = N'CredentialKey');
IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [CompanyDatabases] DROP CONSTRAINT ' + @var1 + ';');
ALTER TABLE [CompanyDatabases] ALTER COLUMN [CredentialKey] nvarchar(60) NOT NULL;
ALTER TABLE [CompanyDatabases] ADD DEFAULT N'' FOR [CredentialKey];


DECLARE @renSql nvarchar(max) = N'';
SELECT @renSql += N'EXEC sp_rename N''dbo.' + QUOTENAME(dc.name) + N''', N''DF_' + t.name + N'_' + c.name + N''', N''OBJECT'';' + CHAR(10)
FROM sys.default_constraints dc
JOIN sys.tables t ON t.object_id = dc.parent_object_id
JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.name LIKE N'DF[_][_]%'
  AND t.name NOT LIKE N'[_][_]%';
IF LEN(@renSql) > 0 EXEC sp_executesql @renSql;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261212125753_MasterR7Contract', N'10.0.14');

COMMIT;
GO

