/*
  Revision task 6.5 (DATA-09): Deletes the stray test feedback entry containing 'jhsagdiljas' on Tenant B.
  Backup saved at: database\cleanup\backup\Backup_TenantB_TestFeedback.sql
  Run ONLY after user confirmation:
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantB_Aperture -Table -File database\cleanup\Cleanup_TenantB_TestFeedback.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;
DELETE FROM dbo.Feedback WHERE Comment LIKE N'%jhsagdiljas%';
SELECT @@ROWCOUNT AS DeletedFeedbackRows;
COMMIT TRANSACTION;
