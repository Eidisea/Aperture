/*
  Tenant B: removes the records the revision's task 4.5 check (offline refresh) uploaded (tools\r1beh, full run, 2026-12-06):
    - contact #226 "R1 Offline Test 223159" (09175122794), with its Camera system value
    - inquiry #242 "R1 offline test: does the 50mm come with a hood?", with its first status step
    - sale S-2026-0001 (#1644): one line, a service (no stock to put back)
  The oversell r1beh also queued was refused by the server, so it never reached the database.
  Exact IDs, names and the ClientRowIds the run gave them; one transaction; rolls back if a count differs.
  The script prints the rows before deleting them (the record of what it removed). Backup: backup\Backup_TenantB_Phase4Harness.sql.
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantB_Aperture -Table -File database\cleanup\Cleanup_TenantB_Phase4Harness.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

IF (SELECT COUNT(*) FROM dbo.Customers WHERE CustomerId = 226 AND CustomerName = N'R1 Offline Test 223159' AND ClientRowId = '9559BAA2-DF4D-49E3-AF21-8775A67C4171') <> 1
   OR (SELECT COUNT(*) FROM dbo.Inquiries WHERE InquiryId = 242 AND CustomerId = 226 AND ClientRowId = 'B45A25BA-09F1-4DA0-868F-810AD5489C6C') <> 1
   OR (SELECT COUNT(*) FROM dbo.Purchases WHERE PurchaseId = 1644 AND ReceiptNo = N'S-2026-0001' AND CustomerId = 226 AND ClientRowId = 'EEE3278A-EBE0-4FE3-8008-92F320E7F190') <> 1
   OR EXISTS (SELECT 1 FROM dbo.Purchases WHERE (CustomerId = 226 AND PurchaseId <> 1644) OR (ReceiptNo = N'S-2026-0001' AND PurchaseId <> 1644))
   OR EXISTS (SELECT 1 FROM dbo.Inquiries WHERE CustomerId = 226 AND InquiryId <> 242)
   OR EXISTS (SELECT 1 FROM dbo.Complaints WHERE CustomerId = 226)
   OR EXISTS (SELECT 1 FROM dbo.Feedback WHERE CustomerId = 226)
   OR EXISTS (SELECT 1 FROM dbo.RetentionActions WHERE CustomerId = 226)
   OR EXISTS (SELECT 1 FROM dbo.Purchases p JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId WHERE p.PurchaseId = 1644 AND c.Kind <> N'Service')
    THROW 50101, 'A listed record no longer matches, or the test contact has other records. Nothing was deleted.', 1;

PRINT 'Rows to delete:';
SELECT 'Customer' AS [Kind], CustomerId AS [Id], CustomerName AS [What], CONVERT(varchar(19), CreatedAt, 120) AS [CreatedAt] FROM dbo.Customers WHERE CustomerId = 226
UNION ALL SELECT 'CustomerFieldValue', CustomerId, CONVERT(nvarchar(10), FieldId) + ' = ' + ISNULL(Value, N''), NULL FROM dbo.CustomerFieldValues WHERE CustomerId = 226
UNION ALL SELECT 'Inquiry', InquiryId, Subject, CONVERT(varchar(19), CreatedAt, 120) FROM dbo.Inquiries WHERE InquiryId = 242
UNION ALL SELECT 'StatusChange', StatusChangeId, RecordKind + ' ' + CONVERT(nvarchar(10), RecordId) + ' -> ' + ToStatus, CONVERT(varchar(19), ChangedAt, 120)
    FROM dbo.StatusChanges WHERE RecordKind = N'Inquiry' AND RecordId = 242
UNION ALL SELECT 'Purchase', PurchaseId, ReceiptNo + N' · ' + ItemName, CONVERT(varchar(19), CreatedAt, 120) FROM dbo.Purchases WHERE PurchaseId = 1644;

DECLARE @FieldValues int = (SELECT COUNT(*) FROM dbo.CustomerFieldValues WHERE CustomerId = 226);
DECLARE @Steps int = (SELECT COUNT(*) FROM dbo.StatusChanges WHERE RecordKind = N'Inquiry' AND RecordId = 242);
DECLARE @Counts TABLE (Step int IDENTITY, TableName sysname, Expected int, Deleted int);
BEGIN TRANSACTION;
DELETE FROM dbo.Purchases WHERE PurchaseId = 1644 AND CustomerId = 226;
INSERT @Counts VALUES (N'Purchases', 1, @@ROWCOUNT);
DELETE FROM dbo.StatusChanges WHERE RecordKind = N'Inquiry' AND RecordId = 242;
INSERT @Counts VALUES (N'StatusChanges', @Steps, @@ROWCOUNT);
DELETE FROM dbo.Inquiries WHERE InquiryId = 242 AND CustomerId = 226;
INSERT @Counts VALUES (N'Inquiries', 1, @@ROWCOUNT);
DELETE FROM dbo.CustomerFieldValues WHERE CustomerId = 226;
INSERT @Counts VALUES (N'CustomerFieldValues', @FieldValues, @@ROWCOUNT);
DELETE FROM dbo.Customers WHERE CustomerId = 226 AND CustomerName = N'R1 Offline Test 223159';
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
PRINT 'Task 4.5 harness records removed.';
