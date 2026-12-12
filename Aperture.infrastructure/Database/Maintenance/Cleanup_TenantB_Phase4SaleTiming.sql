/*
  Tenant B: removes the sales the revision's task 4.4 timing recorded (tools\checks\Time-Sale.ps1): receipts PERF44-..., each
  two service lines (Sensor cleaning), so no stock moved and no waitlist entry closed.
  Guard: every PERF44 line is a service line (a service never moves stock). One transaction; rolls back if a count differs.
  The script prints the rows before deleting them (the record of what it removed; they were test rows made by the timing).
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantB_Aperture -Table -File Aperture.infrastructure\Database\Maintenance\Cleanup_TenantB_Phase4SaleTiming.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

IF EXISTS (SELECT 1 FROM dbo.Purchases p
           JOIN dbo.Receipts r ON r.ReceiptId = p.ReceiptId
           JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
           WHERE r.ReceiptNo LIKE N'PERF44-%' AND c.Kind <> N'Service')
    THROW 50102, 'A PERF44 receipt has a product line (stock). Nothing was deleted.', 1;

PRINT 'Rows to delete:';
SELECT p.PurchaseId, r.ReceiptNo, r.CustomerId, p.ItemName, p.Quantity, p.Amount, CONVERT(varchar(19), r.CreatedAt, 120) AS CreatedAt
FROM dbo.Purchases p
JOIN dbo.Receipts r ON r.ReceiptId = p.ReceiptId
WHERE r.ReceiptNo LIKE N'PERF44-%'
ORDER BY p.PurchaseId;

DECLARE @ExpectedPurchases int = (SELECT COUNT(*) FROM dbo.Purchases p JOIN dbo.Receipts r ON r.ReceiptId = p.ReceiptId WHERE r.ReceiptNo LIKE N'PERF44-%');
DECLARE @ExpectedReceipts int = (SELECT COUNT(*) FROM dbo.Receipts WHERE ReceiptNo LIKE N'PERF44-%');
BEGIN TRANSACTION;
DELETE p FROM dbo.Purchases p JOIN dbo.Receipts r ON r.ReceiptId = p.ReceiptId WHERE r.ReceiptNo LIKE N'PERF44-%';
DECLARE @DeletedPurchases int = @@ROWCOUNT;
DELETE FROM dbo.Receipts WHERE ReceiptNo LIKE N'PERF44-%';
DECLARE @DeletedReceipts int = @@ROWCOUNT;
SELECT N'Purchases' AS TableName, @ExpectedPurchases AS Expected, @DeletedPurchases AS Deleted, CASE WHEN @ExpectedPurchases = @DeletedPurchases THEN 'ok' ELSE 'DIFFERENT' END AS Result
UNION ALL
SELECT N'Receipts', @ExpectedReceipts, @DeletedReceipts, CASE WHEN @ExpectedReceipts = @DeletedReceipts THEN 'ok' ELSE 'DIFFERENT' END;
IF @ExpectedPurchases <> @DeletedPurchases OR @ExpectedReceipts <> @DeletedReceipts
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50103, 'The deleted count differs. Rolled back.', 1;
END
COMMIT TRANSACTION;
