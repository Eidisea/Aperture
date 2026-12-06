/*
  Tenant B: undoes the two Phase 15 demo steps so the real demo starts from the seed.
    1. deletes RetentionActions 27 (Bettina Estrella, Maintenance voucher, Pending, logged 2026-11-24)
    2. puts RetentionActions 18 (Edgar Rosales, Personal offer) back to Pending (clears the 2026-11-24 Retained outcome)
  Exact IDs and customers; one transaction; rolls back if a count differs. No other table references RetentionActions.
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantB_Aperture -Table -File database\cleanup\Cleanup_TenantB_Phase15Rehearsal.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

IF (SELECT COUNT(*) FROM dbo.RetentionActions a JOIN dbo.Customers c ON c.CustomerId = a.CustomerId
    WHERE a.ActionId = 27 AND c.CustomerName = N'Bettina Estrella' AND a.Status = N'Pending') <> 1
   OR (SELECT COUNT(*) FROM dbo.RetentionActions a JOIN dbo.Customers c ON c.CustomerId = a.CustomerId
    WHERE a.ActionId = 18 AND c.CustomerName = N'Edgar Rosales' AND a.Status = N'Retained') <> 1
    THROW 50101, 'Action 27 or 18 is not as the Phase 15 demo left it. Nothing was changed.', 1;

DECLARE @Counts TABLE (Step int IDENTITY, Change nvarchar(80), Expected int, Done int);
BEGIN TRANSACTION;
DELETE FROM dbo.RetentionActions WHERE ActionId = 27;
INSERT @Counts VALUES (N'RetentionActions deleted (#27)', 1, @@ROWCOUNT);
UPDATE dbo.RetentionActions SET Status = N'Pending', OutcomeAt = NULL, OutcomeNotes = NULL, OutcomeByName = NULL WHERE ActionId = 18;
INSERT @Counts VALUES (N'RetentionActions back to Pending (#18)', 1, @@ROWCOUNT);

SELECT Step, Change, Expected, Done, CASE WHEN Expected = Done THEN 'ok' ELSE 'DIFFERENT' END AS Result FROM @Counts ORDER BY Step;
IF EXISTS (SELECT 1 FROM @Counts WHERE Expected <> Done)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50100, 'A count differs from what was expected. Everything was rolled back; nothing was changed.', 1;
END;
COMMIT TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.RetentionActions) AS RetentionActionsLeft,
       (SELECT COUNT(*) FROM dbo.RetentionActions WHERE Status = N'Pending') AS Pending,
       (SELECT Segment FROM dbo.vw_CustomerRisk WHERE CustomerId = (SELECT CustomerId FROM dbo.Customers WHERE CustomerName = N'Bettina Estrella')) AS BettinaSegment;
PRINT 'Phase 15 demo changes undone.';
