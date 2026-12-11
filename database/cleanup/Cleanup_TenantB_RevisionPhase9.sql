/*
  Tenant B: undoes the two Lab 2 demo steps run in revision phase 9 (2026-12-12), so the real demo starts from the seed.
    1. deletes RetentionActions 257 (Yna Lagman, Maintenance voucher, Pending, logged 2026-12-12)
    2. puts RetentionActions 168 (Rochelle Del Mundo) back to Pending (clears the 2026-12-12 Retained outcome)
  The multiplier step already put RecencyMultiplier back to 1.5.
  Exact IDs and customers; one transaction; rolls back if a count differs. EmailSends is the only table that
  references RetentionActions, and #257 has no email.
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantB_Aperture -Table -File database\cleanup\Cleanup_TenantB_RevisionPhase9.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

IF (SELECT COUNT(*) FROM dbo.RetentionActions a JOIN dbo.Customers c ON c.CustomerId = a.CustomerId
    WHERE a.ActionId = 257 AND c.CustomerName = N'Yna Lagman' AND a.Status = N'Pending') <> 1
   OR (SELECT COUNT(*) FROM dbo.RetentionActions a JOIN dbo.Customers c ON c.CustomerId = a.CustomerId
    WHERE a.ActionId = 168 AND c.CustomerName = N'Rochelle Del Mundo' AND a.Status = N'Retained'
      AND CAST(a.OutcomeAt AS date) = '2026-12-12') <> 1
   OR EXISTS (SELECT 1 FROM dbo.EmailSends WHERE ActionId = 257)
    THROW 50101, 'Action 257 or 168 is not as the phase 9 demo left it. Nothing was changed.', 1;

DECLARE @Counts TABLE (Step int IDENTITY, Change nvarchar(80), Expected int, Done int);
BEGIN TRANSACTION;
DELETE FROM dbo.RetentionActions WHERE ActionId = 257;
INSERT @Counts VALUES (N'RetentionActions deleted (#257)', 1, @@ROWCOUNT);
UPDATE dbo.RetentionActions SET Status = N'Pending', OutcomeAt = NULL, OutcomeNotes = NULL, OutcomeByName = NULL WHERE ActionId = 168;
INSERT @Counts VALUES (N'RetentionActions back to Pending (#168)', 1, @@ROWCOUNT);

SELECT Step, Change, Expected, Done, CASE WHEN Expected = Done THEN 'ok' ELSE 'DIFFERENT' END AS Result FROM @Counts ORDER BY Step;
IF EXISTS (SELECT 1 FROM @Counts WHERE Expected <> Done)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50100, 'A count differs from what was expected. Everything was rolled back; nothing was changed.', 1;
END;
COMMIT TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.RetentionActions) AS RetentionActionsLeft,
       (SELECT COUNT(*) FROM dbo.RetentionActions WHERE Status = N'Pending') AS Pending;
PRINT 'Phase 9 demo changes undone.';
