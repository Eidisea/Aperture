# Phase 6 Summary — Master Credentials, Mode B Onboarding, SEC-07 & Isolation (`LF-R7`, `LF-R4`, `SEC-06`, `SEC-07`)

**Date:** 2026-12-11
**Tag:** `backend-phase-6`
**Schema changes:** Expand-only Master migration `20261211044042_TenantCredentialsInMaster` (`CompanyDatabases.SqlUserId nvarchar(128) NULL`, `SqlPasswordEnc nvarchar(512) NULL`; working `Down()`). Applied to `MasterCrm`.

## What Changed

1. **Master Encrypted Credentials (`TenantCredentialsInMaster`, `TenantDatabaseResolver.cs`, `TenantDbContextFactory.cs`, `MasterTenantService.cs`):**
   - Added nullable `SqlUserId` and `SqlPasswordEnc` columns on `MasterCrm.dbo.CompanyDatabases`.
   - `TenantDbContextFactory` reads `SqlUserId` + `SecretProtector.Unprotect(SqlPasswordEnc)` from Master first, falling back to `TenantCredentials:{CredentialKey}:UserId/Password` when null/empty so existing setups keep working until `Move-SecretsToUserSecrets.ps1` is run.
   - `MasterTenantService.GetDetailAsync` reports `hasEncryptedCredentials` and `sqlUserId` on `TenantDatabaseView`.
2. **Secret Migration & CLI (`Program.cs`, `tools\Move-SecretsToUserSecrets.ps1`, `tools\Invoke-AppSql.ps1`, `tools\Update-AllDatabases.ps1`):**
   - Added one-time CLI mode `dotnet run --project Aperture.api -- protect-tenant-credentials` (encrypts tenant SQL passwords into `MasterCrm`, prints company/key/login names only, never passwords).
   - Added user-run script `tools\Move-SecretsToUserSecrets.ps1` (creates 32-byte `Secrets:MasterKey` if absent, moves `ConnectionStrings:*`, `Jwt:Key`, `Reports:OwnerPassword` into `dotnet user-secrets`, runs `protect-tenant-credentials`, blanks `appsettings.json`, prints key names only).
   - Taught `Invoke-AppSql.ps1` and `Update-AllDatabases.ps1` to fall back to `dotnet user-secrets list` when `appsettings.json` values are blank.
3. **SEC-07 TLS Validation (`sec-07-tls-probe.txt`, `TenantDbContextFactory.cs`, `OnboardingService.cs`):**
   - Probed `Encrypt=True; TrustServerCertificate=False` against all 4 MonsterASP servers (`MasterCrm`, `TenantA`, `TenantB`, `TenantC`); all 4 validated cleanly (`ExitCode = 0`).
   - Enforced `TrustServerCertificate=False` in `TenantDbContextFactory` and `OnboardingService`.
4. **Mode B Onboarding (`OnboardingService.cs`, `PasswordGenerator.cs`, `MasterEndpoints.cs`, `Cleanup_Master_OnboardingTest.sql`):**
   - `POST /master/tenants` (`SuperAdmin` only): validates inputs, tests SQL connection (`SELECT 1`), applies `TenantCrmDbContext` migrations + defaults, encrypts `SqlPassword` with `SecretProtector`, creates `Company`, `CompanyDatabase`, and first `AdminClient` (`MustChangePassword = true`, temporary password returned once, never logged), with compensating rollback on Master/Identity rows (never drops any database).
5. **SQL Isolation Proof (`tools\checks\Check-Isolation.ps1`):**
   - Read-only check connecting as Tenant A (`db79618`): reads own `dbo.Customers` (45 rows), gets **SQL Msg 916** on Tenant B (`[db79622].dbo.Customers`) and **SQL Msg 916** on Master (`[db79602].dbo.Companies`).

## Safe Stop Verification

| Step | Result | Evidence |
|---|---|---|
| Build (`Build-All.ps1`) | **BUILD OK** — 0 errors, 0 API warnings, 1 baseline client warning (`CS0618`) | `phase-6\build.txt` |
| Master migration | `20261211044042_TenantCredentialsInMaster` applied cleanly to `MasterCrm` | `Update-AllDatabases.ps1 -Only MasterCrm` |
| SEC-07 TLS probe | **4/4 MonsterASP servers validated** with `TrustServerCertificate=False` | `phase-6\sec-07-tls-probe.txt` |
| Isolation proof (`Check-Isolation.ps1`) | **ALL PASSED** — own Customers=45, Tenant B **Msg 916**, Master **Msg 916** | `phase-6\check-isolation.txt` |
| Master checks (`Check-Master.ps1` + onboarding validation) | **ALL PASSED** (17/17 + `POST /master/tenants` 403 for AdminClient, 400 with 11 field errors) | `phase-6\check-master.txt` |
| Tenant cache (`Check-TenantCache.ps1`) | **ALL PASSED** (`0 wrong`, `0` master lookups, warm median **524 ms**) | `phase-6\check-tenant-cache.txt` |
| V-numbers (`Compare-BiSummary.ps1 -Ref backend-phase-5`) | **0 differences** (proves Phase 5 runs cleanly on expanded Master schema) | `phase-6\numbers\diff.txt` |
| Sign-in (`Check-SignIn.ps1`) | **ALL PASSED** (15/15 users) | `phase-6\check-signin.txt` |
| Home (`Check-Home.ps1`) | **ALL PASSED** (warm 1,205 ms, cold 842 ms, countsOnly 370 ms, size 8 806 ms) | `phase-6\check-home.txt` |
| Regression (`Invoke-Regression.ps1`) | **18 of 19 passed** (same Tenant A baseline) | `phase-6\regression.txt` |

## Pending User-Run Steps (Never Run Automatically by Agent)
1. Run `powershell -ExecutionPolicy Bypass -File tools\Move-SecretsToUserSecrets.ps1` on your laptop to move secrets out of `appsettings.json` into `dotnet user-secrets` and encrypt Tenant A/B/C passwords in `MasterCrm`.
2. Optional live Mode B onboarding test: create a disposable database + SQL login in MonsterASP, test `POST /master/tenants` + `Check-Master.ps1 -TestTenantId <id> ...`, then clean up Master rows via `database\cleanup\Cleanup_Master_OnboardingTest.sql`.
