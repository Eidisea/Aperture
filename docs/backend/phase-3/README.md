# Phase 3 Summary — Tenant C Data and Demo Data

**Date:** 2026-12-11
**Tag:** `backend-phase-3`

## What Changed

1. **`tools\Update-AllDatabases.ps1`:** Added optional `-Only <DatabaseName>` parameter (`MasterCrm`, `TenantA_Aperture`, `TenantB_Aperture`, `TenantC_Aperture`); default remains all 4 databases. Verified `-Only TenantC_Aperture`.
2. **Tenant C Backup:** Exported pre-seed Tenant C rows (`Branches`, `Customers`, `Products`, `TenantSettings`, `RetentionActionTypes`, `EmailTemplates`) to `database\cleanup\backup\Backup_TenantC_*.sql`.
3. **Tenant C Seed (`database\seed\make_seed_tenantC.py`, `tools\Seed-TenantC.ps1`, `database\seed\Reset_TenantC_Seed.sql`):**
   - 3 active branches (`Main Branch`, `IT Park Branch`, `SM Seaside Branch`)
   - 100 customers spread across branches (38 / 33 / 29; 94 buyers, 6 contacts-only)
   - 416 non-voided receipts / **671 non-voided purchase lines** (requirement: 380+), +6 voided receipts, 124 December receipts
   - 240 inquiries (Lenses leading: 95), 70 complaints (Branch 3 slow: avg 10.83 d vs B1 3.43 d / B2 4.38 d), 150 feedback, 90 retention actions (39 Retained)
   - `vw_CustomerRisk` segments: Active 66, At risk 17, Lost 5, New 6
   - 18 cross-branch buyers (`CUST001`, `CUST002`, `CUST003`, ...) for Phase 4 store-wide LTV verification
4. **Tenant C Demo Users (`Aperture.api\Auth\IdentitySeeder.cs`, `tools\Seed-TenantCUsers.ps1`):**
   - Added optional `BranchId` (defaults to `1`) to `SeedUser` and `IdentitySeeder`.
   - Generated 7 Tenant C demo users in git-ignored `Aperture.api\appsettings.Development.json` (`aperture.admin`, `manager.main`, `staff.main`, `manager.itpark`, `staff.itpark`, `manager.seaside`, `staff.seaside`; passwords never printed) and seeded into `MasterCrm`.
5. **Tenant B Demo Catch-Up (`tools\Seed-DemoUntil.ps1 -Until 2026-12-11`):**
   - Idempotent (`CreatedBy = 'demo-seed'` deleted and re-inserted in one transaction; verified identical across two runs).
   - Added 32 receipts (46 purchase lines), 14 inquiries, 4 complaints, and 7 feedback entries from 2026-11-28 through 2026-12-11 on already-Active Tenant B customers only (Paolo Navarro, Bianca Reyes, At risk, and Lost untouched).
   - Tenant B "This month" (`2026-12-01`–`2026-12-11`) now returns 26 receipts (`508,660.00`); "Today's sales" returns 2 receipts (`89,280.00`).

## Safe Stop Verification

| Step | Result | Evidence |
|---|---|---|
| Build (`Build-All.ps1`) | **BUILD OK** — 0 errors, 0 API warnings, 1 client baseline warning (`CS0618`) | `phase-3\build.txt` |
| V-numbers (`Compare-BiSummary.ps1 -Ref backend-phase-2`) | **0 differences** | `phase-3\numbers\diff.txt` |
| Tenant B before/after `demo-seed` | Documented (Active=159, At risk=37, Repeat=96.6%, Retention=41.4% unchanged; Dec receipts 0→26) | `phase-3\tenantB-before-after.md` |
| Sign-in (`Check-SignIn.ps1`) | **ALL PASSED** (all 15 `SeedUsers` incl. 7 new Tenant C users with branches 1/2/3 + error cases + `LastSignInAt`) | `phase-3\check-signin.txt` |
| Home (`Check-Home.ps1`) | **ALL PASSED** (warm 1,691 ms, cold 1,706 ms, countsOnly 475 ms, size 8 1,441 ms) | `phase-3\check-home.txt` |
| Regression (`Invoke-Regression.ps1`) | **18 of 19 passed** (`BehTest` signs in as `staff` on Tenant A `COMP001`, which stays untouched with 0 Dec sales per Phase 3 rules; Tenant B Dec sales verified above) | `phase-3\regression.txt` |
| DB counts (A / B / C) | Tenant A untouched; Tenant B unchanged except `demo-seed`; Tenant C meets all §7 targets | `phase-3\db-counts.txt` |
