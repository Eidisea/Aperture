/*
  Tenant A (COMP001, Shutter Corner): removes the test records the Phase 0 to 8 build left behind
  (handoff.md section 3, item 17; Lab 2 Build Plan, Phase 9 item 1).

  - Only exact IDs and exact names; no LIKE.
  - One transaction. Each DELETE's row count is checked against what was expected; if any differs,
    everything rolls back and the script stops with error 50100.
  - Back up first: tools\Export-TenantATestData.ps1 writes the rows to database\cleanup\backup\.
  - The master-database test users are in Cleanup_Master_TestUsers.sql (a different database).

  Run from the "Aperture CRM" folder:
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantA_Aperture -Table -File database\cleanup\Cleanup_TenantA_TestData.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @Counts TABLE (Step int IDENTITY, TableName sysname, What nvarchar(200), Expected int, Deleted int);

-- What goes, by exact key and exact name ---------------------------------------------------------
DECLARE @Receipts TABLE (ReceiptNo nvarchar(30) PRIMARY KEY);
INSERT @Receipts VALUES ('S-2026-0001'), ('S-2026-0002'), ('S-2026-0003'), ('S-2026-0004'), ('S-2026-0005'), ('S-2026-0006'),
                        ('S-2026-0007'), ('S-2026-0008'), ('S-2026-0009'), ('S-2026-0010'), ('S-2026-0011');

DECLARE @Customers TABLE (CustomerId int PRIMARY KEY, CustomerName nvarchar(200));
INSERT @Customers VALUES
 (47, N'P4 Test Contact'), (48, N'P4 Test Contact'), (49, N'P4 Test Contact'),
 (50, N'P7 Waiting A 165749'), (51, N'P7 Waiting B 165749'),
 (52, N'Mika Reyes (P7 test a)'), (53, N'Jon Cruz (P7 test a)'), (54, N'Mika Reyes (P7 test a)'), (55, N'Jon Cruz (P7 test a)'),
 (56, N'Mika Reyes (P7 test b)'), (57, N'Jon Cruz (P7 test b)'), (58, N'Mika Reyes (P7 test a)'), (59, N'Jon Cruz (P7 test a)'),
 (60, N'Mika Reyes (P7 test b)'), (61, N'Jon Cruz (P7 test b)'), (62, N'Mika Reyes (P7 test a)'), (63, N'Jon Cruz (P7 test a)'),
 (64, N'Mika Reyes (P7 test b)'), (65, N'Jon Cruz (P7 test b)'),
 (67, N'P8 Required Test'), (68, N'P8 Inline Test');

DECLARE @Products TABLE (ProductId int PRIMARY KEY, ProductName nvarchar(200));
INSERT @Products VALUES
 (31, N'Sensor cleaning (P1 test)'),
 (32, N'P7 Test Lens 165731'), (33, N'P7 Test Service 165731'), (34, N'P7 Test Lens 165749'), (35, N'P7 Test Service 165749'),
 (36, N'Sigma 56mm f/1.4 DC DN (P7 test a1700)'), (37, N'Sigma 56mm f/1.4 (P7 test a1702)'), (38, N'Sigma 56mm f/1.4 (P7 test b1703)'),
 (39, N'Sigma 56mm f/1.4 (P7 test a1705)'), (40, N'Sigma 56mm f/1.4 (P7 test b1706)'), (41, N'Sigma 56mm f/1.4 (P7 test a1708)'),
 (42, N'Sigma 56mm f/1.4 (P7 test b1709)');

DECLARE @Fields TABLE (FieldId int PRIMARY KEY, Label nvarchar(60));
INSERT @Fields VALUES
 (3, N'P8 Lens mount 172738'), (4, N'Lens mount (P8 test a1730)'), (5, N'Lens mount (P8 test a1732)'),
 (6, N'Lens mount (P8 test b1733)'), (7, N'Lens mount (P8 test a1735)'), (8, N'Lens mount (P8 test b1737)');

-- Every listed key must still carry its listed name, or nothing is touched ------------------------
IF (SELECT COUNT(*) FROM dbo.Customers c JOIN @Customers t ON t.CustomerId = c.CustomerId AND t.CustomerName = c.CustomerName) <> 21
   OR (SELECT COUNT(*) FROM dbo.Products p JOIN @Products t ON t.ProductId = p.ProductId AND t.ProductName = p.ProductName) <> 12
   OR (SELECT COUNT(*) FROM dbo.CustomFields f JOIN @Fields t ON t.FieldId = f.FieldId AND t.Label = f.Label AND f.IsActive = 0) <> 6
BEGIN
    THROW 50101, 'A listed customer, item or custom field no longer has its listed name (or the field is active). Nothing was deleted.', 1;
END;

BEGIN TRANSACTION;

-- 1. Status history of the test inquiries and complaints
DELETE FROM dbo.StatusChanges
 WHERE (RecordKind = N'Inquiry' AND RecordId BETWEEN 75 AND 115) OR (RecordKind = N'Complaint' AND RecordId BETWEEN 28 AND 32);
INSERT @Counts VALUES (N'StatusChanges', N'history of inquiries #75-#115 and complaints #28-#32', 73, @@ROWCOUNT);

-- 2. Complaints #28-#32 (P1 and P6 tests, on Andrea Lim)
DELETE FROM dbo.Complaints WHERE ComplaintId BETWEEN 28 AND 32;
INSERT @Counts VALUES (N'Complaints', N'#28-#32', 5, @@ROWCOUNT);

-- 3. Inquiries #75-#115 (P1, P5, P6 tests and the P7 waitlist entries; includes the waitlist links of the test sales)
DELETE FROM dbo.Inquiries WHERE InquiryId BETWEEN 75 AND 115;
INSERT @Counts VALUES (N'Inquiries', N'#75-#115', 41, @@ROWCOUNT);

-- 4. Sale lines of receipts S-2026-0001 to 0011 (all voided; their stock already came back with the voids)
DELETE p FROM dbo.Purchases p JOIN @Receipts r ON r.ReceiptNo = p.ReceiptNo;
INSERT @Counts VALUES (N'Purchases', N'lines of receipts S-2026-0001 to S-2026-0011', 15, @@ROWCOUNT);

-- 5. Custom field values of the test contacts and of the test fields
DELETE v FROM dbo.CustomerFieldValues v
 WHERE v.CustomerId IN (SELECT CustomerId FROM @Customers) OR v.FieldId IN (SELECT FieldId FROM @Fields);
INSERT @Counts VALUES (N'CustomerFieldValues', N'values of the test contacts and test fields', 1, @@ROWCOUNT);

-- 6. Stock counts and stock rows of the test items
DELETE FROM dbo.StockCountLogs WHERE ProductId IN (SELECT ProductId FROM @Products);
INSERT @Counts VALUES (N'StockCountLogs', N'counts of items #31-#42', 25, @@ROWCOUNT);
DELETE FROM dbo.Inventories WHERE ProductId IN (SELECT ProductId FROM @Products);
INSERT @Counts VALUES (N'Inventories', N'stock rows of items #31-#42', 9, @@ROWCOUNT);

-- 7. The test items, fields and contacts themselves
DELETE p FROM dbo.Products p JOIN @Products t ON t.ProductId = p.ProductId AND t.ProductName = p.ProductName;
INSERT @Counts VALUES (N'Products', N'items #31-#42 (P1/P7 test products and services)', 12, @@ROWCOUNT);
DELETE f FROM dbo.CustomFields f JOIN @Fields t ON t.FieldId = f.FieldId AND t.Label = f.Label;
INSERT @Counts VALUES (N'CustomFields', N'inactive test fields #3-#8', 6, @@ROWCOUNT);
DELETE c FROM dbo.Customers c JOIN @Customers t ON t.CustomerId = c.CustomerId AND t.CustomerName = c.CustomerName;
INSERT @Counts VALUES (N'Customers', N'test contacts #47-#68', 21, @@ROWCOUNT);

SELECT Step, TableName, Expected, Deleted, CASE WHEN Expected = Deleted THEN 'ok' ELSE 'DIFFERENT' END AS Result, What FROM @Counts ORDER BY Step;

IF EXISTS (SELECT 1 FROM @Counts WHERE Expected <> Deleted)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50100, 'A count differs from what was expected. Everything was rolled back; nothing was deleted.', 1;
END;

COMMIT TRANSACTION;

SELECT (SELECT COUNT(*) FROM dbo.Purchases WHERE IsVoided = 0) AS NonVoidedPurchasesLeft,
       (SELECT COUNT(*) FROM dbo.Customers) AS CustomersLeft;
PRINT 'Tenant A cleanup committed.';
