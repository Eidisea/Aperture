/*
  Tenant B: removes the retention action the Phase 14 check logged for Bianca Reyes (ActionId 26, Follow-up call,
  outcome No response), so she is At risk again for the Phase 15 rehearsal. No other table references RetentionActions.
  Exact ID, customer and justification; one transaction; rolls back if the count differs.
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantB_Aperture -Table -File database\cleanup\Cleanup_TenantB_Phase14Bianca.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

IF (SELECT COUNT(*) FROM dbo.RetentionActions a JOIN dbo.Customers c ON c.CustomerId = a.CustomerId
    WHERE a.ActionId = 26 AND c.CustomerName = N'Bianca Reyes' AND a.Justification LIKE N'Regular accessory buyer every 40 days, now 76 days%') <> 1
    THROW 50101, 'Action 26 is not the Phase 14 action for Bianca Reyes. Nothing was deleted.', 1;

DECLARE @Deleted int;
BEGIN TRANSACTION;
DELETE FROM dbo.RetentionActions WHERE ActionId = 26;
SET @Deleted = @@ROWCOUNT;
SELECT N'RetentionActions' AS TableName, 1 AS Expected, @Deleted AS Deleted, CASE WHEN @Deleted = 1 THEN 'ok' ELSE 'DIFFERENT' END AS Result;
IF @Deleted <> 1
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50100, 'The count differs from what was expected. Everything was rolled back; nothing was deleted.', 1;
END;
COMMIT TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.RetentionActions) AS RetentionActionsLeft,
       (SELECT Segment FROM dbo.vw_CustomerRisk WHERE CustomerId = 3) AS BiancaSegment;
PRINT 'Phase 14 action for Bianca Reyes removed.';
