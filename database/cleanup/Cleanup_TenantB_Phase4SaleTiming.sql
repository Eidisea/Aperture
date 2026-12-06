/*
  Tenant B: removes the sales the revision's task 4.4 timing recorded (tools\checks\Time-Sale.ps1): receipts PERF44-..., each
  two service lines (Sensor cleaning), so no stock moved and no waitlist entry closed.
  Guard: every PERF44 line is a service line (a service never moves stock). One transaction; rolls back if a count differs.
  The script prints the rows before deleting them (the record of what it removed; they were test rows made by the timing).
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantB_Aperture -Table -File database\cleanup\Cleanup_TenantB_Phase4SaleTiming.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

IF EXISTS (SELECT 1 FROM dbo.Purchases p JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
           WHERE p.ReceiptNo LIKE N'PERF44-%' AND c.Kind <> N'Service')
    THROW 50102, 'A PERF44 receipt has a product line (stock). Nothing was deleted.', 1;

PRINT 'Rows to delete:';
SELECT PurchaseId, ReceiptNo, CustomerId, ItemName, Quantity, Amount, CONVERT(varchar(19), CreatedAt, 120) AS CreatedAt
FROM dbo.Purchases WHERE ReceiptNo LIKE N'PERF44-%' ORDER BY PurchaseId;

DECLARE @Expected int = (SELECT COUNT(*) FROM dbo.Purchases WHERE ReceiptNo LIKE N'PERF44-%');
BEGIN TRANSACTION;
DELETE FROM dbo.Purchases WHERE ReceiptNo LIKE N'PERF44-%';
DECLARE @Deleted int = @@ROWCOUNT;
SELECT N'Purchases' AS TableName, @Expected AS Expected, @Deleted AS Deleted, CASE WHEN @Expected = @Deleted THEN 'ok' ELSE 'DIFFERENT' END AS Result;
IF @Expected <> @Deleted
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50103, 'The deleted count differs. Rolled back.', 1;
END
COMMIT TRANSACTION;
