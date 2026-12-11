-- Backup of dbo.Customers (TenantC_Aperture) WHERE 1=1, 2026-12-11 10:36: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[Customers] ON;
INSERT dbo.[Customers] ([CustomerId], [CustomerCode], [CustomerName], [ContactNumber], [EmailAddress], [Address], [IsActive], [CreatedAt], [BranchId], [ClientRowId], [IsSynced], [SyncedAt], [EmailOptIn], [EmailOptInAt], [EmailOptInBy], [EmailOptInSource], [EmailOptOutAt], [UnsubscribeToken]) VALUES (1, N'CUST001', N'Pedro Reyes', N'09191234567', N'pedro@example.com', N'Cagayan de Oro City', 1, N'2026-11-18T23:12:17.9282564', 1, NULL, 1, NULL, 0, NULL, NULL, NULL, NULL, NULL);
SET IDENTITY_INSERT dbo.[Customers] OFF;
COMMIT TRANSACTION;
