/*
  Tenant B (COMP002, Lens & Light): removes everything Seed_TenantB_LensLight.sql added, so the seed can run again
  (for example on the morning of the demo, to make every date current). Keeps the foundation rows: customer CUST001,
  product PROD001 (its name and category put back), the supplier and the settings row. One transaction.
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantB_Aperture -Table -File Aperture.infrastructure\Database\Maintenance\Reset_TenantB_Seed.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

BEGIN TRANSACTION;
IF OBJECT_ID('dbo.Notifications') IS NOT NULL EXEC (N'DELETE FROM dbo.Notifications;');
IF OBJECT_ID('dbo.MessageMentions') IS NOT NULL EXEC (N'DELETE FROM dbo.MessageMentions;');
IF OBJECT_ID('dbo.StaffMessages') IS NOT NULL EXEC (N'DELETE FROM dbo.StaffMessages;');
IF OBJECT_ID('dbo.EmailSends') IS NOT NULL EXEC (N'DELETE FROM dbo.EmailSends;');
IF OBJECT_ID('dbo.RetentionActions') IS NOT NULL EXEC (N'DELETE FROM dbo.RetentionActions;');   -- the action types stay
IF OBJECT_ID('dbo.InquiryStatusChanges') IS NOT NULL EXEC (N'DELETE FROM dbo.InquiryStatusChanges;');
IF OBJECT_ID('dbo.ComplaintStatusChanges') IS NOT NULL EXEC (N'DELETE FROM dbo.ComplaintStatusChanges;');
DELETE FROM dbo.StockCountLogs;
DELETE FROM dbo.Feedback;
DELETE FROM dbo.Complaints;
DELETE FROM dbo.Inquiries;
DELETE FROM dbo.Purchases;
IF OBJECT_ID('dbo.Receipts') IS NOT NULL EXEC (N'DELETE FROM dbo.Receipts;');
DELETE FROM dbo.CustomerFieldValues;
DELETE FROM dbo.Inventories;
UPDATE dbo.Products SET ProductName = N'Tenant B Product', CategoryId = NULL WHERE ProductCode = 'PROD001';
DELETE FROM dbo.Products WHERE ProductCode <> 'PROD001';
DELETE FROM dbo.Customers WHERE CustomerCode <> 'CUST001';
IF OBJECT_ID('dbo.CustomFieldOptions') IS NOT NULL EXEC (N'DELETE FROM dbo.CustomFieldOptions;');
DELETE FROM dbo.CustomFields;
DELETE FROM dbo.ComplaintTypes;
DELETE FROM dbo.ProductCategories;
COMMIT TRANSACTION;

-- new rows start right after the foundation ones again
DBCC CHECKIDENT ('dbo.Customers', RESEED, 1) WITH NO_INFOMSGS;
DBCC CHECKIDENT ('dbo.Products', RESEED, 1) WITH NO_INFOMSGS;
DBCC CHECKIDENT ('dbo.ProductCategories', RESEED, 0) WITH NO_INFOMSGS;
DBCC CHECKIDENT ('dbo.ComplaintTypes', RESEED, 0) WITH NO_INFOMSGS;
DBCC CHECKIDENT ('dbo.CustomFields', RESEED, 0) WITH NO_INFOMSGS;
IF OBJECT_ID('dbo.CustomFieldOptions') IS NOT NULL DBCC CHECKIDENT ('dbo.CustomFieldOptions', RESEED, 0) WITH NO_INFOMSGS;
DBCC CHECKIDENT ('dbo.Inventories', RESEED, 0) WITH NO_INFOMSGS;
IF OBJECT_ID('dbo.Receipts') IS NOT NULL DBCC CHECKIDENT ('dbo.Receipts', RESEED, 0) WITH NO_INFOMSGS;
DBCC CHECKIDENT ('dbo.Purchases', RESEED, 0) WITH NO_INFOMSGS;
DBCC CHECKIDENT ('dbo.Inquiries', RESEED, 0) WITH NO_INFOMSGS;
DBCC CHECKIDENT ('dbo.Complaints', RESEED, 0) WITH NO_INFOMSGS;
DBCC CHECKIDENT ('dbo.Feedback', RESEED, 0) WITH NO_INFOMSGS;
IF OBJECT_ID('dbo.InquiryStatusChanges') IS NOT NULL DBCC CHECKIDENT ('dbo.InquiryStatusChanges', RESEED, 0) WITH NO_INFOMSGS;
IF OBJECT_ID('dbo.ComplaintStatusChanges') IS NOT NULL DBCC CHECKIDENT ('dbo.ComplaintStatusChanges', RESEED, 0) WITH NO_INFOMSGS;

SELECT (SELECT COUNT(*) FROM dbo.Customers) AS Customers, (SELECT COUNT(*) FROM dbo.Products) AS Products,
       (SELECT COUNT(*) FROM dbo.Purchases) AS Purchases, (SELECT COUNT(*) FROM dbo.Inquiries) AS Inquiries;
PRINT 'Tenant B seed removed (foundation rows kept).';
