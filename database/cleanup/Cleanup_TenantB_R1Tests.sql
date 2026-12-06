/*
  Tenant B: removes the records the two Revisions R1 offline-mode check runs uploaded through POST /tenant/sync:
    - contacts #68 "R1 Offline Test 224045" and #69 "R1 Offline Test 224355", with their Camera system values
    - inquiries #161 and #162 "R1 offline test: does the 50mm come with a hood?", with their first status step
    - sales S-2026-0001 (#515) and S-2026-0002 (#516): one line each, the service "General camera service" (no stock to put back)
  Exact IDs, exact names and the ClientRowIds the runs gave them; one transaction; rolls back if a count differs.
  The script prints the rows before deleting them (the record of what it removed).
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantB_Aperture -Table -File database\cleanup\Cleanup_TenantB_R1Tests.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @Customers TABLE (CustomerId int PRIMARY KEY, CustomerName nvarchar(200), ClientRowId uniqueidentifier);
INSERT @Customers VALUES (68, N'R1 Offline Test 224045', '50DF7DD9-1C8C-4461-B7A9-0F7BF176D030'),
                         (69, N'R1 Offline Test 224355', 'B762D76A-DB22-4100-A3AE-B496F5785AA8');
DECLARE @Inquiries TABLE (InquiryId int PRIMARY KEY, ClientRowId uniqueidentifier);
INSERT @Inquiries VALUES (161, '083997B3-819D-49EE-BC97-DEA5456554AC'), (162, 'B706D803-8E9C-4057-B52C-6DF5317FAFAA');
DECLARE @Purchases TABLE (PurchaseId int PRIMARY KEY, ReceiptNo nvarchar(30), ClientRowId uniqueidentifier);
INSERT @Purchases VALUES (515, N'S-2026-0001', 'DBF8DD58-9407-4D39-BDA5-F95637D8FDF1'), (516, N'S-2026-0002', '44E8B8CC-CD5F-4956-866A-C5A21409F2F4');

IF (SELECT COUNT(*) FROM dbo.Customers c JOIN @Customers t ON t.CustomerId = c.CustomerId AND t.CustomerName = c.CustomerName AND t.ClientRowId = c.ClientRowId) <> 2
   OR (SELECT COUNT(*) FROM dbo.Inquiries i JOIN @Inquiries t ON t.InquiryId = i.InquiryId AND t.ClientRowId = i.ClientRowId AND i.CustomerId IN (68, 69)) <> 2
   OR (SELECT COUNT(*) FROM dbo.Purchases p JOIN @Purchases t ON t.PurchaseId = p.PurchaseId AND t.ReceiptNo = p.ReceiptNo AND t.ClientRowId = p.ClientRowId AND p.CustomerId IN (68, 69)) <> 2
   OR EXISTS (SELECT 1 FROM dbo.Purchases WHERE CustomerId IN (68, 69) AND PurchaseId NOT IN (515, 516))
   OR EXISTS (SELECT 1 FROM dbo.Inquiries WHERE CustomerId IN (68, 69) AND InquiryId NOT IN (161, 162))
   OR EXISTS (SELECT 1 FROM dbo.Complaints WHERE CustomerId IN (68, 69))
   OR EXISTS (SELECT 1 FROM dbo.Feedback WHERE CustomerId IN (68, 69))
   OR EXISTS (SELECT 1 FROM dbo.RetentionActions WHERE CustomerId IN (68, 69))
    THROW 50101, 'A listed record no longer matches, or the test contacts have other records. Nothing was deleted.', 1;

PRINT 'Rows to delete:';
SELECT 'Customer' AS [Kind], CustomerId AS [Id], CustomerName AS [What], CONVERT(varchar(19), CreatedAt, 120) AS [CreatedAt] FROM dbo.Customers WHERE CustomerId IN (68, 69)
UNION ALL SELECT 'CustomerFieldValue', CustomerId, CONVERT(nvarchar(10), FieldId) + ' = ' + ISNULL(Value, N''), NULL FROM dbo.CustomerFieldValues WHERE CustomerId IN (68, 69)
UNION ALL SELECT 'Inquiry', InquiryId, Subject, CONVERT(varchar(19), CreatedAt, 120) FROM dbo.Inquiries WHERE InquiryId IN (161, 162)
UNION ALL SELECT 'StatusChange', StatusChangeId, RecordKind + ' ' + CONVERT(nvarchar(10), RecordId) + ' -> ' + ToStatus, CONVERT(varchar(19), ChangedAt, 120)
    FROM dbo.StatusChanges WHERE RecordKind = N'Inquiry' AND RecordId IN (161, 162)
UNION ALL SELECT 'Purchase', PurchaseId, ReceiptNo + N' · ' + ItemName, CONVERT(varchar(19), CreatedAt, 120) FROM dbo.Purchases WHERE PurchaseId IN (515, 516);

DECLARE @Counts TABLE (Step int IDENTITY, TableName sysname, Expected int, Deleted int);
BEGIN TRANSACTION;
DELETE FROM dbo.Purchases WHERE PurchaseId IN (515, 516) AND CustomerId IN (68, 69);
INSERT @Counts VALUES (N'Purchases', 2, @@ROWCOUNT);
DELETE FROM dbo.StatusChanges WHERE RecordKind = N'Inquiry' AND RecordId IN (161, 162);
INSERT @Counts VALUES (N'StatusChanges', 2, @@ROWCOUNT);
DELETE FROM dbo.Inquiries WHERE InquiryId IN (161, 162) AND CustomerId IN (68, 69);
INSERT @Counts VALUES (N'Inquiries', 2, @@ROWCOUNT);
DELETE FROM dbo.CustomerFieldValues WHERE CustomerId IN (68, 69);
INSERT @Counts VALUES (N'CustomerFieldValues', 2, @@ROWCOUNT);
DELETE c FROM dbo.Customers c JOIN @Customers t ON t.CustomerId = c.CustomerId AND t.CustomerName = c.CustomerName;
INSERT @Counts VALUES (N'Customers', 2, @@ROWCOUNT);

SELECT Step, TableName, Expected, Deleted, CASE WHEN Expected = Deleted THEN 'ok' ELSE 'DIFFERENT' END AS Result FROM @Counts ORDER BY Step;
IF EXISTS (SELECT 1 FROM @Counts WHERE Expected <> Deleted)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50100, 'A count differs from what was expected. Everything was rolled back; nothing was deleted.', 1;
END;
COMMIT TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.Customers) AS CustomersLeft, (SELECT COUNT(*) FROM dbo.Inquiries) AS InquiriesLeft,
       (SELECT COUNT(*) FROM dbo.Purchases WHERE IsVoided = 0) AS NonVoidedPurchases, (SELECT COUNT(*) FROM dbo.Purchases WHERE SyncedAt IS NOT NULL) AS RowsArrivedBySync;
PRINT 'R1 test records removed.';
