/*
  Tenant B: removes the records the revision's phase 3 harness pass uploaded (tools\r1beh, full run, 2026-12-06):
    - contact #225 "R1 Offline Test 181507" (09177899676), with its Camera system value
    - inquiry #241 "R1 offline test: does the 50mm come with a hood?", with its first status step
    - sale S-2026-0001 (#1631): one line, a service (no stock to put back)
  The oversell r1beh also queued was refused by the server, so it never reached the database.
  Exact IDs, names and the ClientRowIds the run gave them; one transaction; rolls back if a count differs.
  The script prints the rows before deleting them (the record of what it removed). Backup: backup\Backup_TenantB_Phase3Harness.sql.
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantB_Aperture -Table -File database\cleanup\Cleanup_TenantB_Phase3Harness.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

IF (SELECT COUNT(*) FROM dbo.Customers WHERE CustomerId = 225 AND CustomerName = N'R1 Offline Test 181507' AND ClientRowId = '3B696F93-5BB3-41B1-9B86-D64BDF1C4BF8') <> 1
   OR (SELECT COUNT(*) FROM dbo.Inquiries WHERE InquiryId = 241 AND CustomerId = 225 AND ClientRowId = 'AE7C20CE-127F-4A07-808A-937AB64FCD94') <> 1
   OR (SELECT COUNT(*) FROM dbo.Purchases WHERE PurchaseId = 1631 AND ReceiptNo = N'S-2026-0001' AND CustomerId = 225 AND ClientRowId = '58AD33A2-9A12-469D-A9AC-424DCBB6977F') <> 1
   OR EXISTS (SELECT 1 FROM dbo.Purchases WHERE (CustomerId = 225 AND PurchaseId <> 1631) OR (ReceiptNo = N'S-2026-0001' AND PurchaseId <> 1631))
   OR EXISTS (SELECT 1 FROM dbo.Inquiries WHERE CustomerId = 225 AND InquiryId <> 241)
   OR EXISTS (SELECT 1 FROM dbo.Complaints WHERE CustomerId = 225)
   OR EXISTS (SELECT 1 FROM dbo.Feedback WHERE CustomerId = 225)
   OR EXISTS (SELECT 1 FROM dbo.RetentionActions WHERE CustomerId = 225)
   OR EXISTS (SELECT 1 FROM dbo.Purchases p JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId WHERE p.PurchaseId = 1631 AND c.Kind <> N'Service')
    THROW 50101, 'A listed record no longer matches, or the test contact has other records. Nothing was deleted.', 1;

PRINT 'Rows to delete:';
SELECT 'Customer' AS [Kind], CustomerId AS [Id], CustomerName AS [What], CONVERT(varchar(19), CreatedAt, 120) AS [CreatedAt] FROM dbo.Customers WHERE CustomerId = 225
UNION ALL SELECT 'CustomerFieldValue', CustomerId, CONVERT(nvarchar(10), FieldId) + ' = ' + ISNULL(Value, N''), NULL FROM dbo.CustomerFieldValues WHERE CustomerId = 225
UNION ALL SELECT 'Inquiry', InquiryId, Subject, CONVERT(varchar(19), CreatedAt, 120) FROM dbo.Inquiries WHERE InquiryId = 241
UNION ALL SELECT 'StatusChange', StatusChangeId, RecordKind + ' ' + CONVERT(nvarchar(10), RecordId) + ' -> ' + ToStatus, CONVERT(varchar(19), ChangedAt, 120)
    FROM dbo.StatusChanges WHERE RecordKind = N'Inquiry' AND RecordId = 241
UNION ALL SELECT 'Purchase', PurchaseId, ReceiptNo + N' · ' + ItemName, CONVERT(varchar(19), CreatedAt, 120) FROM dbo.Purchases WHERE PurchaseId = 1631;

DECLARE @FieldValues int = (SELECT COUNT(*) FROM dbo.CustomerFieldValues WHERE CustomerId = 225);
DECLARE @Steps int = (SELECT COUNT(*) FROM dbo.StatusChanges WHERE RecordKind = N'Inquiry' AND RecordId = 241);
DECLARE @Counts TABLE (Step int IDENTITY, TableName sysname, Expected int, Deleted int);
BEGIN TRANSACTION;
DELETE FROM dbo.Purchases WHERE PurchaseId = 1631 AND CustomerId = 225;
INSERT @Counts VALUES (N'Purchases', 1, @@ROWCOUNT);
DELETE FROM dbo.StatusChanges WHERE RecordKind = N'Inquiry' AND RecordId = 241;
INSERT @Counts VALUES (N'StatusChanges', @Steps, @@ROWCOUNT);
DELETE FROM dbo.Inquiries WHERE InquiryId = 241 AND CustomerId = 225;
INSERT @Counts VALUES (N'Inquiries', 1, @@ROWCOUNT);
DELETE FROM dbo.CustomerFieldValues WHERE CustomerId = 225;
INSERT @Counts VALUES (N'CustomerFieldValues', @FieldValues, @@ROWCOUNT);
DELETE FROM dbo.Customers WHERE CustomerId = 225 AND CustomerName = N'R1 Offline Test 181507';
INSERT @Counts VALUES (N'Customers', 1, @@ROWCOUNT);

SELECT Step, TableName, Expected, Deleted, CASE WHEN Expected = Deleted THEN 'ok' ELSE 'DIFFERENT' END AS Result FROM @Counts ORDER BY Step;
IF EXISTS (SELECT 1 FROM @Counts WHERE Expected <> Deleted)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50100, 'A count differs from what was expected. Everything was rolled back; nothing was deleted.', 1;
END;
COMMIT TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.Customers) AS CustomersLeft, (SELECT COUNT(*) FROM dbo.Inquiries) AS InquiriesLeft,
       (SELECT COUNT(*) FROM dbo.Purchases WHERE IsVoided = 0) AS NonVoidedPurchases;
PRINT 'Phase 3 harness records removed.';
