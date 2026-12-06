-- Backup of dbo.Suppliers (TenantC_Aperture) WHERE 1=1, 2026-12-06 13:23: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[Suppliers] ON;
INSERT dbo.[Suppliers] ([SupplierId], [SupplierCode], [SupplierName], [ContactPerson], [ContactNumber], [EmailAddress], [Address], [IsActive], [CreatedAt]) VALUES (1, N'SUP001', N'CDO Hardware Supply', N'Liza Tan', N'09198887777', N'sales@cdohardware.com', N'Cagayan de Oro City', 1, N'2026-11-18T23:12:23.7683749');
SET IDENTITY_INSERT dbo.[Suppliers] OFF;
COMMIT TRANSACTION;
