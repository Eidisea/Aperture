# Phase 5 Summary — Master Panel, Subscriptions, Master BI & Guard (`LF-R4`, `LF-R5`, `LF-R6`)

**Date:** 2026-12-11
**Tag:** `backend-phase-5`
**Schema changes:** None (0 migrations).

## What Changed

1. **Master Admin Panel (`MasterTenantService.cs`, `MasterEndpoints.cs`, `Policies.SuperAdmin` only, DTOs only):**
   - `GET /master/plans` → `List<PlanView>`
   - `GET /master/tenants?q=&plan=&status=&expiringWithinDays=&sortBy=&sortDir=&page=1&size=25` → `Paged<TenantSummary>` (whitelisted sorting; `400` `errors.sortBy`)
   - `GET /master/tenants/{id}` → `TenantDetail` (tenant summary + active database info + active/disabled user counts)
   - `PUT /master/tenants/{id}/plan`, `PUT /master/tenants/{id}/subscription` (`end >= start`), `POST /master/tenants/{id}/suspend`, `POST /master/tenants/{id}/reactivate` — all immediately evict `tenantstatus:{id}` and `tenantdb:{id}`.
2. **Master Business Intelligence (`MasterDashboardService.cs`, `GET /master/dashboard`):**
   - Reads `MasterCrmDbContext` only (zero tenant DB connections).
   - Returns `AsOf` (`StoreClock.Today`), `TotalTenants`, `ActiveTenants`, `ExpiringWithin30Days`, `ExpiredOrSuspended`, `MonthlySubscriptionRevenue`, `ByPlan` (`PlanBreakdown[]`), and `RevenueLast12Months` (`MonthlyRevenuePoint[]`).
3. **Suspended / Expired Tenant Guard (`TenantStatusGuard.cs`, `TenantApi.cs`, `AuthEndpoints.cs`):**
   - Added 60-second cached endpoint filter on `/tenant/*` checking `IsActive && Status == "Active" && SubscriptionEnd >= StoreClock.Today` in `MasterCrm`, returning `401` (`"This store's subscription has ended. Ask your administrator."`) when blocked.
   - Primed at sign-in (`AuthEndpoints.cs`) so active sessions pay 0 extra SQL round trips; immediately evicted on suspend/reactivate/subscription edit.
4. **Mass Assignment Fix (`FoundationEndpoints.cs`):**
   - Replaced direct EF entity binding on `POST /companies` and `POST /company-databases` with validated DTOs (`CompanyCreateRequest`, `CompanyDatabaseCreateRequest`) and DTO outputs (`CompanyView`, `CompanyDatabaseView`).

## Safe Stop Verification

| Step | Result | Evidence |
|---|---|---|
| Build (`Build-All.ps1`) | **BUILD OK** — 0 errors, 0 API warnings, 1 baseline client warning (`CS0618`) | `phase-5\build.txt` |
| Master checks (`Check-Master.ps1`) | **ALL PASSED** (17/17: 24 non-SuperAdmin 403 checks, plans/tenants/dashboard match MasterCrm SQL `total=3, active=3, rev=10497.00`, DTO validation; live suspend/reactivate deferred to Phase 6 disposable test tenant) | `phase-5\check-master.txt` |
| Tenant cache (`Check-TenantCache.ps1`) | **ALL PASSED** (`0 wrong` on 40 interleaved/concurrent requests, `0` master DB lookups, customers warm median **598 ms**) | `phase-5\check-tenant-cache.txt` |
| V-numbers (`Compare-BiSummary.ps1 -Ref backend-phase-4`) | **0 differences** on Tenant B | `phase-5\numbers\diff.txt` |
| Sign-in (`Check-SignIn.ps1`) | **ALL PASSED** (15/15 users + errors + `LastSignInAt`) | `phase-5\check-signin.txt` |
| Home (`Check-Home.ps1`) | **ALL PASSED** (warm 1,106 ms, cold 1,151 ms, countsOnly 394 ms, size 8 885 ms) | `phase-5\check-home.txt` |
| Regression (`Invoke-Regression.ps1`) | **18 of 19 passed** (only baseline Tenant A `date filter (This month)`) | `phase-5\regression.txt` |
