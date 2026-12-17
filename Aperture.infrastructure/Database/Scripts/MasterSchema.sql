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
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE TABLE [Companies] (
        [CompanyId] int NOT NULL IDENTITY,
        [CompanyCode] nvarchar(50) NOT NULL,
        [CompanyName] nvarchar(200) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Companies] PRIMARY KEY ([CompanyId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE TABLE [CompanyDatabases] (
        [CompanyDatabaseId] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ServerName] nvarchar(200) NOT NULL,
        [DatabaseName] nvarchar(200) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_CompanyDatabases] PRIMARY KEY ([CompanyDatabaseId]),
        CONSTRAINT [FK_CompanyDatabases_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([CompanyId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Companies_CompanyCode] ON [Companies] ([CompanyCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    CREATE INDEX [IX_CompanyDatabases_CompanyId] ON [CompanyDatabases] ([CompanyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111070728_InitialMasterCrm'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261111070728_InitialMasterCrm', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114075908_AddDeviceToMasterCrm'
)
BEGIN
    CREATE TABLE [Devices] (
        [DeviceId] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [DeviceCode] nvarchar(50) NOT NULL,
        [DeviceName] nvarchar(200) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Devices] PRIMARY KEY ([DeviceId]),
        CONSTRAINT [FK_Devices_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([CompanyId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114075908_AddDeviceToMasterCrm'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Devices_CompanyId_DeviceCode] ON [Devices] ([CompanyId], [DeviceCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114075908_AddDeviceToMasterCrm'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261114075908_AddDeviceToMasterCrm', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118201912_AddCreatedAtToDevice'
)
BEGIN
    ALTER TABLE [Devices] ADD [CreatedAt] datetime2 NOT NULL DEFAULT '0001-01-01T00:00:00.0000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118201912_AddCreatedAtToDevice'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118201912_AddCreatedAtToDevice', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118213257_AddCredentialKeyToCompanyDatabase'
)
BEGIN
    ALTER TABLE [CompanyDatabases] ADD [CredentialKey] nvarchar(max) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118213257_AddCredentialKeyToCompanyDatabase'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118213257_AddCredentialKeyToCompanyDatabase', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001048_AddPlansAndSubscriptions'
)
BEGIN
    ALTER TABLE [Companies] ADD [PlanCode] nvarchar(10) NOT NULL DEFAULT N'BASIC';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001048_AddPlansAndSubscriptions'
)
BEGIN
    ALTER TABLE [Companies] ADD [Status] nvarchar(10) NOT NULL DEFAULT N'Active';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001048_AddPlansAndSubscriptions'
)
BEGIN
    ALTER TABLE [Companies] ADD [SubscriptionEnd] datetime2 NOT NULL DEFAULT '0001-01-01T00:00:00.0000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001048_AddPlansAndSubscriptions'
)
BEGIN
    ALTER TABLE [Companies] ADD [SubscriptionStart] datetime2 NOT NULL DEFAULT '0001-01-01T00:00:00.0000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001048_AddPlansAndSubscriptions'
)
BEGIN
    CREATE TABLE [Plans] (
        [PlanCode] nvarchar(10) NOT NULL,
        [PlanName] nvarchar(50) NOT NULL,
        [MonthlyFee] decimal(10,2) NOT NULL,
        CONSTRAINT [PK_Plans] PRIMARY KEY ([PlanCode])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001048_AddPlansAndSubscriptions'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'PlanCode', N'MonthlyFee', N'PlanName') AND [object_id] = OBJECT_ID(N'[Plans]'))
        SET IDENTITY_INSERT [Plans] ON;
    EXEC(N'INSERT INTO [Plans] ([PlanCode], [MonthlyFee], [PlanName])
    VALUES (N''BASIC'', 1499.0, N''Basic''),
    (N''PREMIUM'', 5999.0, N''Premium''),
    (N''STANDARD'', 2999.0, N''Standard'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'PlanCode', N'MonthlyFee', N'PlanName') AND [object_id] = OBJECT_ID(N'[Plans]'))
        SET IDENTITY_INSERT [Plans] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001048_AddPlansAndSubscriptions'
)
BEGIN
    CREATE INDEX [IX_Companies_PlanCode] ON [Companies] ([PlanCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001048_AddPlansAndSubscriptions'
)
BEGIN
    EXEC(N'ALTER TABLE [Companies] ADD CONSTRAINT [CK_Companies_Status] CHECK ([Status] IN (''Active'', ''Suspended''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001048_AddPlansAndSubscriptions'
)
BEGIN
    ALTER TABLE [Companies] ADD CONSTRAINT [FK_Companies_Plans_PlanCode] FOREIGN KEY ([PlanCode]) REFERENCES [Plans] ([PlanCode]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001048_AddPlansAndSubscriptions'
)
BEGIN

    UPDATE dbo.Companies SET SubscriptionStart = CAST(GETDATE() AS date),
                             SubscriptionEnd   = DATEADD(YEAR, 1, CAST(GETDATE() AS date));
    UPDATE dbo.Companies SET PlanCode = 'BASIC'    WHERE CompanyCode = 'COMP001';
    UPDATE dbo.Companies SET PlanCode = 'STANDARD' WHERE CompanyCode = 'COMP002';
    UPDATE dbo.Companies SET PlanCode = 'PREMIUM'  WHERE CompanyCode = 'COMP003';
    UPDATE dbo.Companies SET CompanyName = N'Shutter Corner'          WHERE CompanyCode = 'COMP001';
    UPDATE dbo.Companies SET CompanyName = N'Lens & Light'            WHERE CompanyCode = 'COMP002';
    UPDATE dbo.Companies SET CompanyName = N'Aperture Digital Cameras' WHERE CompanyCode = 'COMP003';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001048_AddPlansAndSubscriptions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119001048_AddPlansAndSubscriptions', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001819_AddApplicationUser'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [BranchId] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001819_AddApplicationUser'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [CompanyId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001819_AddApplicationUser'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [CreatedAt] datetime2 NOT NULL DEFAULT '0001-01-01T00:00:00.0000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001819_AddApplicationUser'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [FullName] nvarchar(100) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001819_AddApplicationUser'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001819_AddApplicationUser'
)
BEGIN
    CREATE INDEX [IX_AspNetUsers_CompanyId] ON [AspNetUsers] ([CompanyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001819_AddApplicationUser'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD CONSTRAINT [FK_AspNetUsers_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([CompanyId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119001819_AddApplicationUser'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119001819_AddApplicationUser', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122002356_UserLastSignIn'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [LastSignInAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122002356_UserLastSignIn'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261122002356_UserLastSignIn', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122091942_UserMustChangePassword'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [MustChangePassword] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122091942_UserMustChangePassword'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261122091942_UserMustChangePassword', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123014054_RemoveDevices'
)
BEGIN
    DROP TABLE [Devices];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123014054_RemoveDevices'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123014054_RemoveDevices', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211044042_TenantCredentialsInMaster'
)
BEGIN
    ALTER TABLE [CompanyDatabases] ADD [SqlPasswordEnc] nvarchar(512) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211044042_TenantCredentialsInMaster'
)
BEGIN
    ALTER TABLE [CompanyDatabases] ADD [SqlUserId] nvarchar(128) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211044042_TenantCredentialsInMaster'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211044042_TenantCredentialsInMaster', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103726_MasterR6Expand'
)
BEGIN
    DROP INDEX [IX_CompanyDatabases_CompanyId] ON [CompanyDatabases];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103726_MasterR6Expand'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Companies]') AND [c].[name] = N'CreatedAt');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Companies] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Companies] ADD DEFAULT (SYSUTCDATETIME()) FOR [CreatedAt];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103726_MasterR6Expand'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[AspNetUsers]') AND [c].[name] = N'CreatedAt');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [AspNetUsers] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [AspNetUsers] ADD DEFAULT (SYSUTCDATETIME()) FOR [CreatedAt];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103726_MasterR6Expand'
)
BEGIN
    CREATE TABLE [CompanyStatuses] (
        [StatusCode] nvarchar(10) NOT NULL,
        [DisplayName] nvarchar(40) NOT NULL,
        [SortOrder] smallint NOT NULL,
        CONSTRAINT [PK_CompanyStatuses] PRIMARY KEY ([StatusCode])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103726_MasterR6Expand'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'StatusCode', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[CompanyStatuses]'))
        SET IDENTITY_INSERT [CompanyStatuses] ON;
    EXEC(N'INSERT INTO [CompanyStatuses] ([StatusCode], [DisplayName], [SortOrder])
    VALUES (N''Active'', N''Active'', CAST(1 AS smallint)),
    (N''Suspended'', N''Suspended'', CAST(2 AS smallint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'StatusCode', N'DisplayName', N'SortOrder') AND [object_id] = OBJECT_ID(N'[CompanyStatuses]'))
        SET IDENTITY_INSERT [CompanyStatuses] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103726_MasterR6Expand'
)
BEGIN

    DELETE FROM dbo.CompanyDatabases
    WHERE CompanyDatabaseId = 3 AND CompanyId = 1 AND DatabaseName = N'db79622' AND CredentialKey = N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103726_MasterR6Expand'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_CompanyDatabases_ActiveCompany] ON [CompanyDatabases] ([CompanyId]) WHERE [IsActive] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103726_MasterR6Expand'
)
BEGIN
    EXEC(N'ALTER TABLE [CompanyDatabases] ADD CONSTRAINT [CK_CompanyDatabases_Encrypted] CHECK ([SqlPasswordEnc] IS NULL OR [SqlPasswordEnc] LIKE N''v1:%'')');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103726_MasterR6Expand'
)
BEGIN
    CREATE INDEX [IX_Companies_Status] ON [Companies] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103726_MasterR6Expand'
)
BEGIN
    EXEC(N'ALTER TABLE [Companies] ADD CONSTRAINT [CK_Companies_SubscriptionDates] CHECK ([SubscriptionEnd] >= [SubscriptionStart])');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103726_MasterR6Expand'
)
BEGIN
    ALTER TABLE [Companies] ADD CONSTRAINT [FK_Companies_CompanyStatuses_Status] FOREIGN KEY ([Status]) REFERENCES [CompanyStatuses] ([StatusCode]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103726_MasterR6Expand'
)
BEGIN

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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212103726_MasterR6Expand'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212103726_MasterR6Expand', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125753_MasterR7Contract'
)
BEGIN

    IF EXISTS (SELECT 1 FROM dbo.CompanyDatabases WHERE LEN(CredentialKey) > 60)
        THROW 51101, N'R7 contract aborted: CompanyDatabases.CredentialKey has a value longer than 60 characters.', 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125753_MasterR7Contract'
)
BEGIN
    ALTER TABLE [Companies] DROP CONSTRAINT [CK_Companies_Status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125753_MasterR7Contract'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Companies]') AND [c].[name] = N'IsActive');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [Companies] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [Companies] DROP COLUMN [IsActive];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125753_MasterR7Contract'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CompanyDatabases]') AND [c].[name] = N'CredentialKey');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [CompanyDatabases] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [CompanyDatabases] ALTER COLUMN [CredentialKey] nvarchar(60) NOT NULL;
    ALTER TABLE [CompanyDatabases] ADD DEFAULT N'' FOR [CredentialKey];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125753_MasterR7Contract'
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
    WHERE [MigrationId] = N'20261212125753_MasterR7Contract'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212125753_MasterR7Contract', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121731_MasterP5Descriptions'
)
BEGIN

    DECLARE @desc TABLE (Tbl nvarchar(128) NOT NULL, Txt nvarchar(400) NOT NULL);
    INSERT INTO @desc (Tbl, Txt) VALUES
    (N'Plans', N'Subscription tier catalog (BASIC, STANDARD, PREMIUM) with monthly fee (UC-09).'),
    (N'CompanyStatuses', N'Lookup of tenant lifecycle statuses (Active, Suspended) (UC-09).'),
    (N'Companies', N'Registered CRM tenant stores, subscription plans, dates, and status (UC-09/UC-10).'),
    (N'CompanyDatabases', N'Per-tenant SQL Server routing and AES-256-GCM encrypted SQL logins (LF-R7).'),
    (N'AspNetUsers', N'Platform-wide Identity accounts (SuperAdmin, AdminClient, Manager, Staff) with CompanyId and BranchId.'),
    (N'AspNetRoles', N'ASP.NET Core Identity role catalog.'),
    (N'AspNetUserRoles', N'Many-to-many junction assigning Identity roles to users.'),
    (N'AspNetUserClaims', N'ASP.NET Core Identity user claims.'),
    (N'AspNetUserLogins', N'ASP.NET Core Identity external login mappings.'),
    (N'AspNetUserTokens', N'ASP.NET Core Identity authentication tokens.'),
    (N'AspNetRoleClaims', N'ASP.NET Core Identity role claims.');

    DECLARE @t nvarchar(128), @v nvarchar(400);
    DECLARE dcur CURSOR LOCAL FAST_FORWARD FOR SELECT Tbl, Txt FROM @desc;
    OPEN dcur;
    FETCH NEXT FROM dcur INTO @t, @v;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        IF EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 1 AND major_id = OBJECT_ID(N'dbo.' + @t) AND minor_id = 0 AND name = N'MS_Description')
            EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
        ELSE
            EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
        FETCH NEXT FROM dcur INTO @t, @v;
    END;
    CLOSE dcur; DEALLOCATE dcur;

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215121731_MasterP5Descriptions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261215121731_MasterP5Descriptions', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172841_MasterTermsOfService'
)
BEGIN
    CREATE TABLE [TermsVersions] (
        [TermsVersionId] int NOT NULL IDENTITY,
        [VersionCode] nvarchar(20) NOT NULL,
        [Title] nvarchar(120) NOT NULL,
        [SummaryBullets] nvarchar(1000) NOT NULL,
        [ContentMarkdown] nvarchar(max) NOT NULL,
        [EffectiveAt] datetime2 NOT NULL,
        [IsCurrent] bit NOT NULL CONSTRAINT [DF_TermsVersions_IsCurrent] DEFAULT CAST(0 AS bit),
        [CreatedAt] datetime2 NOT NULL CONSTRAINT [DF_TermsVersions_CreatedAt] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_TermsVersions] PRIMARY KEY ([TermsVersionId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172841_MasterTermsOfService'
)
BEGIN
    CREATE TABLE [UserTermsAcceptances] (
        [AcceptanceId] bigint NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [TermsVersionId] int NOT NULL,
        [AcceptedAt] datetime2 NOT NULL CONSTRAINT [DF_UserTermsAcceptances_AcceptedAt] DEFAULT (SYSUTCDATETIME()),
        [AppVersion] nvarchar(40) NULL,
        [UserAgent] nvarchar(200) NULL,
        CONSTRAINT [PK_UserTermsAcceptances] PRIMARY KEY ([AcceptanceId]),
        CONSTRAINT [FK_UserTermsAcceptances_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_UserTermsAcceptances_TermsVersions_TermsVersionId] FOREIGN KEY ([TermsVersionId]) REFERENCES [TermsVersions] ([TermsVersionId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172841_MasterTermsOfService'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_TermsVersions_SingleCurrent] ON [TermsVersions] ([IsCurrent]) WHERE [IsCurrent] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172841_MasterTermsOfService'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_TermsVersions_VersionCode] ON [TermsVersions] ([VersionCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172841_MasterTermsOfService'
)
BEGIN
    CREATE INDEX [IX_UserTermsAcceptances_TermsVersionId] ON [UserTermsAcceptances] ([TermsVersionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172841_MasterTermsOfService'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_UserTermsAcceptances_User_Version] ON [UserTermsAcceptances] ([UserId], [TermsVersionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216172841_MasterTermsOfService'
)
BEGIN

    IF NOT EXISTS (SELECT 1 FROM dbo.TermsVersions WHERE VersionCode = N'2026.1')
    BEGIN
        INSERT dbo.TermsVersions (VersionCode, Title, SummaryBullets, ContentMarkdown, EffectiveAt, IsCurrent)
        VALUES (
            N'2026.1',
            N'Aperture CRM Terms of Service & RA 10173 Data Privacy Policy',
            N'• Customer records, phone numbers, emails, and receipts are confidential under Republic Act No. 10173 (Philippine Data Privacy Act of 2012).' + CHAR(10) +
            N'• Promotional emails may only be sent to customers with recorded opt-in consent and must honor instant opt-out / unsubscribe requests.' + CHAR(10) +
            N'• All logins, rule edits, retention actions, email sends, and voided transactions are immutably audited under your user account.' + CHAR(10) +
            N'• You may only access data belonging to your assigned store and branch; never export or share credentials or customer PII.',
            N'# Aperture CRM Terms of Service & RA 10173 Data Privacy Policy (Version 2026.1)' + CHAR(10) + CHAR(10) +
            N'## 1. Confidentiality & Republic Act No. 10173 (Data Privacy Act of 2012)' + CHAR(10) +
            N'All customer personal information (names, mobile numbers, email addresses, purchase histories, complaints, and ratings) stored in Aperture CRM is processed strictly for legitimate retail service, warranty/repair support, and consented retention outreach. Staff and managers must not export, photograph, or disclose customer PII outside authorized store operations.' + CHAR(10) + CHAR(10) +
            N'## 2. Acceptable Use of Promotional & Retention Communications' + CHAR(10) +
            N'Promotional offers sent through Aperture CRM require explicit customer opt-in recorded with source and timestamp. Store personnel must never bypass cooldown limits, daily caps, or opt-out/unsubscribe flags.' + CHAR(10) + CHAR(10) +
            N'## 3. Immutable Audit Accountability' + CHAR(10) +
            N'Every sign-in, retention rule edit, action creation, email send, voided receipt, and stock adjustment is recorded under your authenticated account and retained for operational and regulatory auditability.' + CHAR(10) + CHAR(10) +
            N'## 4. Account Security & Tenant Isolation' + CHAR(10) +
            N'Credentials are personal and non-transferable. You agree to protect your password and immediately report suspected unauthorized access to your Admin Client or Platform SuperAdmin.',
            '2026-12-16T00:00:00',
            1
        );
    END

    DECLARE @curId int = (SELECT TOP (1) TermsVersionId FROM dbo.TermsVersions WHERE VersionCode = N'2026.1');
    IF @curId IS NOT NULL
    BEGIN
        INSERT dbo.UserTermsAcceptances (UserId, TermsVersionId, AppVersion, UserAgent)
        SELECT u.Id, @curId, N'seed-2026.1', N'Pre-existing demo seed account'
        FROM dbo.AspNetUsers u
        WHERE NOT EXISTS (
            SELECT 1 FROM dbo.UserTermsAcceptances a WHERE a.UserId = u.Id AND a.TermsVersionId = @curId
        );
    END

    DECLARE @d TABLE (t sysname, v nvarchar(400));
    INSERT @d VALUES
     (N'TermsVersions', N'Platform-wide Terms of Service and RA 10173 Data Privacy Policy versions (IsCurrent = 1 marks the active clickwrap version).'),
     (N'UserTermsAcceptances', N'Immutable audit record of each user clickwrap acceptance of a TermsVersions policy.');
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
    WHERE [MigrationId] = N'20261216172841_MasterTermsOfService'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261216172841_MasterTermsOfService', N'10.0.16');
END;

COMMIT;
GO

