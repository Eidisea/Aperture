-- Backup of dbo.Suppliers (TenantB_Aperture) WHERE 1=1, 2026-12-06 13:23: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[Suppliers] ON;
INSERT dbo.[Suppliers] ([SupplierId], [SupplierCode], [SupplierName], [ContactPerson], [ContactNumber], [EmailAddress], [Address], [IsActive], [CreatedAt]) VALUES (1, N'SUP001', N'Cebu Office Supply', N'Ana Lim', N'09186667777', N'sales@cebuofficesupply.com', N'Cebu City', 1, N'2026-09-10T13:20:00');
SET IDENTITY_INSERT dbo.[Suppliers] OFF;
COMMIT TRANSACTION;
