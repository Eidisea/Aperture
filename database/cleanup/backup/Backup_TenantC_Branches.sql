-- Backup of dbo.Branches (TenantC_Aperture) WHERE 1=1, 2026-12-11 10:36: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[Branches] ON;
INSERT dbo.[Branches] ([BranchId], [BranchName], [Address], [IsActive]) VALUES (1, N'Main Branch', NULL, 1);
SET IDENTITY_INSERT dbo.[Branches] OFF;
COMMIT TRANSACTION;
