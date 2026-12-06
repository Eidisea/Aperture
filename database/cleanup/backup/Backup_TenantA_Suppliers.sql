-- Backup of dbo.Suppliers (TenantA_Aperture) WHERE 1=1, 2026-12-06 13:22: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[Suppliers] ON;
INSERT dbo.[Suppliers] ([SupplierId], [SupplierCode], [SupplierName], [ContactPerson], [ContactNumber], [EmailAddress], [Address], [IsActive], [CreatedAt]) VALUES (1, N'SUP001', N'Davao Tech Supply', N'Carlos Reyes', N'09175551234', N'sales@davaotechsupply.com', N'Davao City', 1, N'2026-09-10T09:00:00');
SET IDENTITY_INSERT dbo.[Suppliers] OFF;
COMMIT TRANSACTION;
