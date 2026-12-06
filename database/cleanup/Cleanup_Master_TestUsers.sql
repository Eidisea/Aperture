/*
  Master database: removes the six disabled test users that Phase 8 created for tenant A
  (handoff.md section 3, item 17). Exact usernames only; one transaction; rolls back if a count differs.

  Run from the "Aperture CRM" folder:
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database MasterCrm -Table -File database\cleanup\Cleanup_Master_TestUsers.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;   -- AspNetUsers has filtered indexes

DECLARE @Users TABLE (UserName nvarchar(256) PRIMARY KEY);
INSERT @Users VALUES (N'maria.santos'), (N'maria.santos2'), (N'maria.santos3'), (N'maria.santos4'), (N'maria.santos5'), (N'p8.test172738');

DECLARE @Ids TABLE (Id nvarchar(450) PRIMARY KEY);
INSERT @Ids SELECT u.Id FROM dbo.AspNetUsers u JOIN @Users t ON t.UserName = u.UserName
 WHERE u.CompanyId = 1 AND u.IsActive = 0;   -- tenant A, and only while still disabled

DECLARE @Counts TABLE (Step int IDENTITY, TableName sysname, Expected int, Deleted int);

BEGIN TRANSACTION;
DELETE FROM dbo.AspNetUserClaims WHERE UserId IN (SELECT Id FROM @Ids);  INSERT @Counts VALUES (N'AspNetUserClaims', 0, @@ROWCOUNT);
DELETE FROM dbo.AspNetUserLogins WHERE UserId IN (SELECT Id FROM @Ids);  INSERT @Counts VALUES (N'AspNetUserLogins', 0, @@ROWCOUNT);
DELETE FROM dbo.AspNetUserTokens WHERE UserId IN (SELECT Id FROM @Ids);  INSERT @Counts VALUES (N'AspNetUserTokens', 0, @@ROWCOUNT);
DELETE FROM dbo.AspNetUserRoles  WHERE UserId IN (SELECT Id FROM @Ids);  INSERT @Counts VALUES (N'AspNetUserRoles', 6, @@ROWCOUNT);
DELETE FROM dbo.AspNetUsers      WHERE Id IN (SELECT Id FROM @Ids);      INSERT @Counts VALUES (N'AspNetUsers', 6, @@ROWCOUNT);

SELECT Step, TableName, Expected, Deleted, CASE WHEN Expected = Deleted THEN 'ok' ELSE 'DIFFERENT' END AS Result FROM @Counts ORDER BY Step;

IF EXISTS (SELECT 1 FROM @Counts WHERE Expected <> Deleted)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50100, 'A count differs from what was expected. Everything was rolled back; nothing was deleted.', 1;
END;
COMMIT TRANSACTION;
PRINT 'Master test users removed.';
