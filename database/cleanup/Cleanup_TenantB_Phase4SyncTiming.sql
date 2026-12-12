/*
  Tenant B: removes what the revision's task 4.6 sync check uploaded (tools\checks\Check-Sync.ps1): contacts named 'PERF46 ...'
  with their inquiries (and status steps), complaints (and status steps), feedback and service sales (no stock moved).
  Guards: every sale line of those contacts is a service line; nothing else points at them (retention actions, field values).
  The script prints the rows before deleting them (the record of what it removed; they were test rows made by the check).
  One transaction; rolls back if a count differs.
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantB_Aperture -Table -File database\cleanup\Cleanup_TenantB_Phase4SyncTiming.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @C TABLE (CustomerId int PRIMARY KEY);
INSERT @C SELECT CustomerId FROM dbo.Customers WHERE CustomerName LIKE N'PERF46 %';

IF EXISTS (SELECT 1 FROM dbo.Purchases p JOIN @C c ON c.CustomerId = p.CustomerId JOIN dbo.ProductCategories k ON k.CategoryId = p.CategoryId WHERE k.Kind <> N'Service')
    THROW 50111, 'A PERF46 contact has a product line (stock). Nothing was deleted.', 1;
IF EXISTS (SELECT 1 FROM dbo.RetentionActions a JOIN @C c ON c.CustomerId = a.CustomerId)
    THROW 50112, 'A PERF46 contact has a retention action. Nothing was deleted.', 1;

PRINT 'Rows to delete:';
SELECT 'Customer' AS Kind, CustomerId AS Id, CustomerName AS What, CONVERT(varchar(19), CreatedAt, 120) AS CreatedAt FROM dbo.Customers WHERE CustomerId IN (SELECT CustomerId FROM @C)
UNION ALL SELECT 'Inquiry', InquiryId, Subject, CONVERT(varchar(19), CreatedAt, 120) FROM dbo.Inquiries WHERE CustomerId IN (SELECT CustomerId FROM @C)
UNION ALL SELECT 'Complaint', ComplaintId, Details, CONVERT(varchar(19), CreatedAt, 120) FROM dbo.Complaints WHERE CustomerId IN (SELECT CustomerId FROM @C)
UNION ALL SELECT 'Feedback', FeedbackId, CONCAT(N'Rating ', Rating), CONVERT(varchar(19), CreatedAt, 120) FROM dbo.Feedback WHERE CustomerId IN (SELECT CustomerId FROM @C)
UNION ALL SELECT 'Purchase', PurchaseId, ReceiptNo + N' - ' + ItemName, CONVERT(varchar(19), CreatedAt, 120) FROM dbo.Purchases WHERE CustomerId IN (SELECT CustomerId FROM @C)
UNION ALL SELECT 'StatusChange', s.StatusChangeId, s.RecordKind, CONVERT(varchar(19), s.ChangedAt, 120) FROM dbo.StatusChanges s
    WHERE (s.RecordKind = N'Inquiry' AND s.RecordId IN (SELECT InquiryId FROM dbo.Inquiries WHERE CustomerId IN (SELECT CustomerId FROM @C)))
       OR (s.RecordKind = N'Complaint' AND s.RecordId IN (SELECT ComplaintId FROM dbo.Complaints WHERE CustomerId IN (SELECT CustomerId FROM @C)));

DECLARE @Counts TABLE (TableName nvarchar(40), Expected int, Deleted int);
BEGIN TRANSACTION;
DECLARE @e int;
IF OBJECT_ID(N'dbo.InquiryStatusChanges', N'U') IS NOT NULL
BEGIN
    SELECT @e = COUNT(*) FROM dbo.InquiryStatusChanges WHERE InquiryId IN (SELECT InquiryId FROM dbo.Inquiries WHERE CustomerId IN (SELECT CustomerId FROM @C));
    DELETE FROM dbo.InquiryStatusChanges WHERE InquiryId IN (SELECT InquiryId FROM dbo.Inquiries WHERE CustomerId IN (SELECT CustomerId FROM @C));
    INSERT @Counts VALUES (N'InquiryStatusChanges', @e, @@ROWCOUNT);
END;
IF OBJECT_ID(N'dbo.ComplaintStatusChanges', N'U') IS NOT NULL
BEGIN
    SELECT @e = COUNT(*) FROM dbo.ComplaintStatusChanges WHERE ComplaintId IN (SELECT ComplaintId FROM dbo.Complaints WHERE CustomerId IN (SELECT CustomerId FROM @C));
    DELETE FROM dbo.ComplaintStatusChanges WHERE ComplaintId IN (SELECT ComplaintId FROM dbo.Complaints WHERE CustomerId IN (SELECT CustomerId FROM @C));
    INSERT @Counts VALUES (N'ComplaintStatusChanges', @e, @@ROWCOUNT);
END;
IF OBJECT_ID(N'dbo.StatusChanges', N'U') IS NOT NULL
BEGIN
    SELECT @e = COUNT(*) FROM dbo.StatusChanges s
        WHERE (s.RecordKind = N'Inquiry' AND s.RecordId IN (SELECT InquiryId FROM dbo.Inquiries WHERE CustomerId IN (SELECT CustomerId FROM @C)))
           OR (s.RecordKind = N'Complaint' AND s.RecordId IN (SELECT ComplaintId FROM dbo.Complaints WHERE CustomerId IN (SELECT CustomerId FROM @C)));
    DELETE s FROM dbo.StatusChanges s
        WHERE (s.RecordKind = N'Inquiry' AND s.RecordId IN (SELECT InquiryId FROM dbo.Inquiries WHERE CustomerId IN (SELECT CustomerId FROM @C)))
           OR (s.RecordKind = N'Complaint' AND s.RecordId IN (SELECT ComplaintId FROM dbo.Complaints WHERE CustomerId IN (SELECT CustomerId FROM @C)));
    INSERT @Counts VALUES (N'StatusChanges', @e, @@ROWCOUNT);
END;
SELECT @e = COUNT(*) FROM dbo.Feedback WHERE CustomerId IN (SELECT CustomerId FROM @C);
DELETE FROM dbo.Feedback WHERE CustomerId IN (SELECT CustomerId FROM @C);
INSERT @Counts VALUES (N'Feedback', @e, @@ROWCOUNT);
SELECT @e = COUNT(*) FROM dbo.Complaints WHERE CustomerId IN (SELECT CustomerId FROM @C);
DELETE FROM dbo.Complaints WHERE CustomerId IN (SELECT CustomerId FROM @C);
INSERT @Counts VALUES (N'Complaints', @e, @@ROWCOUNT);
SELECT @e = COUNT(*) FROM dbo.Inquiries WHERE CustomerId IN (SELECT CustomerId FROM @C);
DELETE FROM dbo.Inquiries WHERE CustomerId IN (SELECT CustomerId FROM @C);
INSERT @Counts VALUES (N'Inquiries', @e, @@ROWCOUNT);
SELECT @e = COUNT(*) FROM dbo.Purchases WHERE CustomerId IN (SELECT CustomerId FROM @C);
DELETE FROM dbo.Purchases WHERE CustomerId IN (SELECT CustomerId FROM @C);
INSERT @Counts VALUES (N'Purchases', @e, @@ROWCOUNT);
IF OBJECT_ID(N'dbo.Receipts', N'U') IS NOT NULL
BEGIN
    SELECT @e = COUNT(*) FROM dbo.Receipts WHERE CustomerId IN (SELECT CustomerId FROM @C);
    DELETE FROM dbo.Receipts WHERE CustomerId IN (SELECT CustomerId FROM @C);
    INSERT @Counts VALUES (N'Receipts', @e, @@ROWCOUNT);
END;
SELECT @e = COUNT(*) FROM dbo.CustomerFieldValues WHERE CustomerId IN (SELECT CustomerId FROM @C);
DELETE FROM dbo.CustomerFieldValues WHERE CustomerId IN (SELECT CustomerId FROM @C);
INSERT @Counts VALUES (N'CustomerFieldValues', @e, @@ROWCOUNT);
SELECT @e = COUNT(*) FROM @C;
DELETE FROM dbo.Customers WHERE CustomerId IN (SELECT CustomerId FROM @C);
INSERT @Counts VALUES (N'Customers', @e, @@ROWCOUNT);
SELECT TableName, Expected, Deleted, CASE WHEN Expected = Deleted THEN 'ok' ELSE 'DIFFERENT' END AS Result FROM @Counts;
IF EXISTS (SELECT 1 FROM @Counts WHERE Expected <> Deleted)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50113, 'A deleted count differs. Rolled back.', 1;
END
COMMIT TRANSACTION;
