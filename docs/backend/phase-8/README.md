# Phase 8 Summary — Cleanup, Service Extraction & Dead-Code Audit (Zero Behavior Change)

**Date:** 2026-12-11
**Tag:** `backend-phase-8`
**Schema changes:** None.

## What Changed

1. **Dead-Code & Caller Audit (`phase-8\dead-code-audit.txt`):**
   - Verified all 6 routes without a WinForms caller (`/auth/me`, `/companies`, `/company-databases`, `/unsubscribe`, `/tenant/complaints`, `/tenant/feedback`) — **0 dead routes** to delete (all kept per `CRM_ARCHITECTURE_PLAN.md` §3.1).
   - Found and removed 2 unused `ApplySort` extension overloads in `TenantApi.cs` (0 callers anywhere in the repository).
2. **Helper Consolidation & Internal Renames (`TenantApi.cs`, `BiEndpoints.cs`, `ReportEndpoints.cs`, `BiService.cs`):**
   - Added shared `TenantApi.DateRange(from, to, defaultDays)` and `TenantApi.DateRangeMonths(from, to, defaultMonths)` and replaced 5 duplicated date-range parsers in `BiEndpoints.Period` and `ReportEndpoints` (4 routes).
   - Internal C# rename: `Aperture.api.Services.RiskRow` → `BiRiskEntry` (eliminating collision with `Aperture.api.Endpoints.Tenant.RiskRow`; internal only, zero JSON change).
3. **Service Extraction (`STR-11`, `Program.cs`):**
   - Extracted data queries and command workflows out of the 5 heaviest endpoint files into scoped services under `Aperture.api\Services\`, leaving the endpoint files as thin route maps + DTO definitions:
     - `Services\CustomerService.cs` ← `Endpoints\Tenant\CustomerEndpoints.cs`
     - `Services\SalesService.cs` ← `Endpoints\Tenant\SalesEndpoints.cs`
     - `Services\InteractionService.cs` ← `Endpoints\Tenant\InteractionEndpoints.cs`
     - `Services\StockService.cs` ← `Endpoints\Tenant\StockEndpoints.cs`
     - `Services\RetentionService.cs` ← `Endpoints\Tenant\RetentionEndpoints.cs`
   - Updated internal API callers (`SyncEndpoints`, `HomeService`, `FollowUpService`, `BiService`, `BiEndpoints`, `BiRecords`, `ReportEndpoints`, `OperationalReport`) to call the services directly.
4. **Updated `Aperture.api\Aperture.api.http`:**
   - Expanded to the complete final route list (Auth, Home/Follow-ups, Branches, Customers + KPI drill-downs, Interactions + Inquiry board, Sales + serialNo/voidNote, Sync, Operational & BI PDFs, BI Dashboard, Retention + Email + Unsubscribe, Store Settings, Availability/Items/Waitlist, Users, and Master Panel + Mode B Onboarding), using placeholders only (zero real passwords or credentials).

## Safe Stop Verification

| Step | Result | Evidence |
|---|---|---|
| Build (`Build-All.ps1`) | **BUILD OK** — 0 errors, 0 API warnings, 1 baseline client warning (`CS0618`) | `phase-8\build.txt` |
| Byte-for-byte identity (`Compare-Get.ps1`) | **24/24 PASS** across all refactored GET routes vs `backend-phase-7` | `phase-8\compare-get.txt` |
| V-numbers (`Compare-BiSummary.ps1 -Ref backend-phase-7`) | **0 differences** | `phase-8\numbers\diff.txt` |
| Sign-in (`Check-SignIn.ps1`) | **ALL PASSED** (15/15 users) | `phase-8\check-signin.txt` |
| Home (`Check-Home.ps1`) | **ALL PASSED** (warm 865 ms, cold 761 ms, countsOnly 279 ms, size 8 571 ms) | `phase-8\check-home.txt` |
| Customer panel (`Check-CustomerPanel.ps1`) | **ALL PASSED** (median **838 ms**, byte-for-byte match vs `backend-phase-7`) | `phase-8\check-customer-panel.txt` |
| List sorting (`Check-ListQuery.ps1`) | **40/40 PASSED** | `phase-8\check-list-query.txt` |
| Revision API (`Check-RevisionApi.ps1`) | **39/39 ALL PASSED** (all 7/7 KPI count pairs, feedback 189 == 189 after cleanup) | `phase-8\check-revision-api.txt` |
| Regression (`Invoke-Regression.ps1`) | **18 of 19 passed** (same Tenant A baseline; PII redacted) | `phase-8\regression.txt` |
