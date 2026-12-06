/*
  Tenant A: removes the records the Phase 9 check runs left (3 short-form test contacts, 4 test custom fields).
  Exact IDs and exact names; one transaction; rolls back if a count differs.
  Backup: database\cleanup\backup\Backup_TenantA_Phase9Tests.sql
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantA_Aperture -Table -File database\cleanup\Cleanup_TenantA_Phase9Tests.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @Customers TABLE (CustomerId int PRIMARY KEY, CustomerName nvarchar(200));
INSERT @Customers VALUES (69, N'P9 Short Form Test 095114'), (70, N'P9 Short Form Test 095205'), (71, N'P9 Short Form Test 095818');
DECLARE @Fields TABLE (FieldId int PRIMARY KEY, Label nvarchar(60));
INSERT @Fields VALUES (9, N'Camera system (P9 test 095048)'), (10, N'Camera system (P9 test 095114)'),
                      (11, N'Camera system (P9 test 095205)'), (12, N'Camera system (P9 test 095818)');

IF (SELECT COUNT(*) FROM dbo.Customers c JOIN @Customers t ON t.CustomerId = c.CustomerId AND t.CustomerName = c.CustomerName AND c.IsActive = 0) <> 3
   OR (SELECT COUNT(*) FROM dbo.CustomFields f JOIN @Fields t ON t.FieldId = f.FieldId AND t.Label = f.Label AND f.IsActive = 0) <> 4
    THROW 50101, 'A listed contact or field no longer matches (name, or it is active again). Nothing was deleted.', 1;

DECLARE @Counts TABLE (Step int IDENTITY, TableName sysname, Expected int, Deleted int);
BEGIN TRANSACTION;
DELETE FROM dbo.CustomerFieldValues WHERE CustomerId IN (SELECT CustomerId FROM @Customers) OR FieldId IN (SELECT FieldId FROM @Fields);
INSERT @Counts VALUES (N'CustomerFieldValues', 3, @@ROWCOUNT);
DELETE c FROM dbo.Customers c JOIN @Customers t ON t.CustomerId = c.CustomerId AND t.CustomerName = c.CustomerName;
INSERT @Counts VALUES (N'Customers', 3, @@ROWCOUNT);
DELETE f FROM dbo.CustomFields f JOIN @Fields t ON t.FieldId = f.FieldId AND t.Label = f.Label;
INSERT @Counts VALUES (N'CustomFields', 4, @@ROWCOUNT);

SELECT Step, TableName, Expected, Deleted, CASE WHEN Expected = Deleted THEN 'ok' ELSE 'DIFFERENT' END AS Result FROM @Counts ORDER BY Step;
IF EXISTS (SELECT 1 FROM @Counts WHERE Expected <> Deleted)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50100, 'A count differs from what was expected. Everything was rolled back; nothing was deleted.', 1;
END;
COMMIT TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.Customers) AS CustomersLeft, (SELECT COUNT(*) FROM dbo.CustomFields) AS CustomFieldsLeft,
       (SELECT COUNT(*) FROM dbo.Purchases WHERE IsVoided = 0) AS NonVoidedPurchases;
PRINT 'Phase 9 test records removed.';
