/*
  Revision task 4.6 (PERF-15): the estimated plans of the queries the PerfIndexes migration is for. Read-only (SHOWPLAN: nothing runs).
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantB_Aperture -Table -File tools\checks\Plans-PerfIndexes.sql
  Expected after the migration: Index Seek on IX_Purchases_CustomerId_IsVoided with no Key Lookup, and on the CreatedAt and OutcomeAt indexes.
*/
SET SHOWPLAN_TEXT ON;
GO
DECLARE @c int = 1, @from datetime2 = DATEADD(day, -30, SYSDATETIME()), @to datetime2 = SYSDATETIME();
-- a customer's totals (customer list and record): count, value, last date, sales (D1: Receipts + Purchases)
SELECT COUNT(*), SUM(p.Amount), MAX(r.PurchaseDate), COUNT(DISTINCT r.ReceiptNo)
FROM dbo.Receipts r
JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
WHERE r.CustomerId = @c AND p.IsVoided = 0;
-- the BI counts for a date range
SELECT COUNT(*) FROM dbo.Inquiries WHERE CreatedAt >= @from AND CreatedAt < @to;
SELECT COUNT(*) FROM dbo.Complaints WHERE CreatedAt >= @from AND CreatedAt < @to;
SELECT AVG(CAST(Rating AS decimal(5, 2))), COUNT(*) FROM dbo.Feedback WHERE CreatedAt >= @from AND CreatedAt < @to;
SELECT COUNT(*) FROM dbo.Customers WHERE CreatedAt >= @from AND CreatedAt < @to;
SELECT COUNT(*) FROM dbo.RetentionActions WHERE OutcomeAt >= @from AND OutcomeAt < @to;
GO
SET SHOWPLAN_TEXT OFF;
GO
