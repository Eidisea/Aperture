/*
  Phase 6 cleanup template for a disposable onboarding test tenant in MasterCrm.
  Fill in the exact @CompanyId returned by POST /master/tenants before running (with user confirmation).
  NEVER drops the tenant database on MonsterASP (drop that manually in the MonsterASP panel if desired).

  Example:
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database MasterCrm -File database\cleanup\Cleanup_Master_OnboardingTest.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @CompanyId int = 0; -- SET TO EXACT TEST COMPANY ID (> 3); 0 = safety guard, deletes nothing

IF @CompanyId <= 3
BEGIN
    RAISERROR('Safety guard: set @CompanyId to the exact disposable test tenant ID (> 3). Tenants A/B/C (1..3) are protected.', 16, 1);
    RETURN;
END;

BEGIN TRANSACTION;

DELETE ur
FROM dbo.AspNetUserRoles ur
JOIN dbo.AspNetUsers u ON u.Id = ur.UserId
WHERE u.CompanyId = @CompanyId;

DELETE FROM dbo.AspNetUsers WHERE CompanyId = @CompanyId;
DELETE FROM dbo.CompanyDatabases WHERE CompanyId = @CompanyId;
DELETE FROM dbo.Companies WHERE CompanyId = @CompanyId;

COMMIT TRANSACTION;

SELECT @CompanyId AS RemovedCompanyId,
       (SELECT COUNT(*) FROM dbo.Companies) AS RemainingCompanies,
       (SELECT COUNT(*) FROM dbo.AspNetUsers) AS RemainingUsers;
