/*
  Tenant C (COMP003, Aperture Digital Cameras): removes everything Seed_TenantC_ApertureDigital.sql added,
  so the seed can run again (e.g. on demo morning). Keeps foundation rows: Branch 1 (Main Branch),
  customer CUST001, product PROD001 (name/category restored), TenantSettings, RetentionActionTypes, EmailTemplates.
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantC_Aperture -Table -File Aperture.infrastructure\Database\Maintenance\Reset_TenantC_Seed.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

BEGIN TRANSACTION;
IF OBJECT_ID('dbo.Notifications') IS NOT NULL EXEC (N'DELETE FROM dbo.Notifications;');
IF OBJECT_ID('dbo.MessageMentions') IS NOT NULL EXEC (N'DELETE FROM dbo.MessageMentions;');
IF OBJECT_ID('dbo.StaffMessages') IS NOT NULL EXEC (N'DELETE FROM dbo.StaffMessages;');
IF OBJECT_ID('dbo.ConversationMembers') IS NOT NULL EXEC (N'DELETE FROM dbo.ConversationMembers;');
IF OBJECT_ID('dbo.Conversations') IS NOT NULL EXEC (N'DELETE FROM dbo.Conversations;');
IF OBJECT_ID('dbo.EmailTemplateBlocks') IS NOT NULL EXEC (N'DELETE FROM dbo.EmailTemplateBlocks;');
IF OBJECT_ID('dbo.EmailImages') IS NOT NULL EXEC (N'DELETE FROM dbo.EmailImages;');
IF OBJECT_ID('dbo.EmailTemplates') IS NOT NULL EXEC (N'DELETE FROM dbo.EmailTemplates WHERE Name = N''Seasonal Gear Checkup'';');
IF OBJECT_ID('dbo.EmailSends') IS NOT NULL EXEC (N'DELETE FROM dbo.EmailSends;');
IF OBJECT_ID('dbo.RetentionActions') IS NOT NULL EXEC (N'DELETE FROM dbo.RetentionActions;');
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
UPDATE dbo.Products SET ProductName = N'Tenant C Product', CategoryId = NULL WHERE ProductCode = 'PROD001';
DELETE FROM dbo.Products WHERE ProductCode <> 'PROD001';
DELETE FROM dbo.Customers WHERE CustomerCode <> 'CUST001';
UPDATE dbo.Customers SET BranchId = 1 WHERE CustomerCode = 'CUST001';
IF OBJECT_ID('dbo.CustomFieldOptions') IS NOT NULL EXEC (N'DELETE FROM dbo.CustomFieldOptions;');
DELETE FROM dbo.CustomFields;
DELETE FROM dbo.ComplaintTypes;
DELETE FROM dbo.ProductCategories;
IF OBJECT_ID('dbo.Users') IS NOT NULL EXEC (N'UPDATE dbo.Users SET BranchId = 1 WHERE BranchId <> 1;');
DELETE FROM dbo.Branches WHERE BranchId <> 1;
UPDATE dbo.Branches SET BranchName = N'Main Branch', Address = NULL, IsActive = 1 WHERE BranchId = 1;
COMMIT TRANSACTION;

DBCC CHECKIDENT ('dbo.Branches', RESEED, 1) WITH NO_INFOMSGS;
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
IF OBJECT_ID('dbo.RetentionActions') IS NOT NULL DBCC CHECKIDENT ('dbo.RetentionActions', RESEED, 0) WITH NO_INFOMSGS;
IF OBJECT_ID('dbo.Conversations') IS NOT NULL DBCC CHECKIDENT ('dbo.Conversations', RESEED, 0) WITH NO_INFOMSGS;
IF OBJECT_ID('dbo.StaffMessages') IS NOT NULL DBCC CHECKIDENT ('dbo.StaffMessages', RESEED, 0) WITH NO_INFOMSGS;
IF OBJECT_ID('dbo.Notifications') IS NOT NULL DBCC CHECKIDENT ('dbo.Notifications', RESEED, 0) WITH NO_INFOMSGS;
IF OBJECT_ID('dbo.EmailTemplateBlocks') IS NOT NULL DBCC CHECKIDENT ('dbo.EmailTemplateBlocks', RESEED, 0) WITH NO_INFOMSGS;
IF OBJECT_ID('dbo.EmailImages') IS NOT NULL DBCC CHECKIDENT ('dbo.EmailImages', RESEED, 0) WITH NO_INFOMSGS;

SELECT (SELECT COUNT(*) FROM dbo.Branches) AS Branches, (SELECT COUNT(*) FROM dbo.Customers) AS Customers,
       (SELECT COUNT(*) FROM dbo.Products) AS Products, (SELECT COUNT(*) FROM dbo.Purchases) AS Purchases;
PRINT 'Tenant C seed removed (foundation rows kept).';
