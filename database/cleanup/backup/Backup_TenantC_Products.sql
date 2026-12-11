-- Backup of dbo.Products (TenantC_Aperture) WHERE 1=1, 2026-12-11 10:36: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[Products] ON;
INSERT dbo.[Products] ([ProductId], [ProductCode], [ProductName], [UnitPrice], [IsActive], [CreatedAt], [CategoryId]) VALUES (1, N'PROD001', N'Tenant C Product', 200.0, 1, N'2026-11-18T23:12:07.3954421', NULL);
SET IDENTITY_INSERT dbo.[Products] OFF;
COMMIT TRANSACTION;
