# Phase 0 Baseline

Client paths here predate 2026-12-12; the client's controllers are now `Aperture\Views\<Use Case>\*Client.cs`.

**Date:** 2026-12-11
**Branch:** `main`
**HEAD before Phase 0:** `f127e0b` (Phase 8 close)
**HEAD after committing handoff (`prompts/03-backend-handoff.md`):** `0a0d633`
**Local tools:** `dotnet tool restore` OK (`dotnet-ef` 10.0.14)

---

## 1. Gate Check on HEAD (`0a0d633`)

All evidence files are saved under `docs\backend\phase-0\` (secrets and customer PII excluded).

| Step | Script | Result | Evidence |
|---|---|---|---|
| Build | `tools\checks\Build-All.ps1` | **BUILD OK** — 0 errors, 2 baseline warnings (0 new): `CS8604 CustomerEndpoints.cs:129`, `CS0618 ChartTheme.cs:109` | `phase-0\build.txt` |
| Test API | `tools\checks\Start-TestApi.ps1 -Port 7199` | Started cleanly on `https://localhost:7199`, ready in 3,769 ms | `phase-0\start-api.txt` |
| V-numbers | `tools\checks\Compare-BiSummary.ps1 -Ref HEAD` | **0 differences** between `0a0d633` (port 7198) and working build (port 7199) for `manager2`, `2025-12-12` to `2026-12-11` | `phase-0\numbers\diff.txt` |
| Regression | `tools\checks\Invoke-Regression.ps1` | **18 of 19 passed**; only failure is baseline `date filter (This month)` (`total=0`, calendar gap until Phase 3 demo seed) | `phase-0\regression.txt` |
| Teardown | `tools\checks\Stop-TestApi.ps1 -Port 7199` | Test API stopped cleanly; port 7198 already stopped | — |

---

## 2. API Timings (`Measure-Api.ps1`)

Measured 2026-12-11 09:20 against `https://localhost:7199/` (`manager2`, Tenant B on MonsterASP, 5 runs; run 1 cold). Full output in `phase-0\api-timings-summary.txt` and `phase-0\api-timings-raw.csv`.

| Request | Cold (ms) | Min (ms) | Median (ms) | Warm Med (ms) | Max (ms) | SQL Stmts | SQL ms |
|---|---:|---:|---:|---:|---:|---:|---:|
| Sign in (`POST /auth/login`) | 937 | 704 | 937 | 813 | 1050 | 2 | 705 |
| Home: one request (`GET /tenant/home`) | 1277 | 979 | 1084 | 988 | 1334 | 8 | 2592 |
| Shell: counts only (`follow-ups?countsOnly=true`) | 466 | 315 | 351 | 316 | 664 | 1 | 310 |
| Home: sales this month (`size=1`) | 1028 | 659 | 685 | 678 | 1028 | 2 | 995 |
| Home: sales last month (`size=1`) | 833 | 671 | 710 | 691 | 833 | 2 | 705 |
| Home: new customers this month (`size=1`) | 755 | 334 | 443 | 335 | 755 | 2 | 1105 |
| Home: new customers last month (`size=1`) | 532 | 319 | 468 | 342 | 577 | 2 | 659 |
| Home: open complaints (`size=1`) | 794 | 706 | 759 | 721 | 955 | 2 | 751 |
| Home: waiting for stock (`size=1`) | 636 | 636 | 671 | 671 | 1429 | 2 | 1424 |
| Home: follow-ups counts (`everyone, size=1`) | 1197 | 1038 | 1197 | 1104 | 1519 | 5 | 2671 |
| Home: needs you today (`everyone, size=8`) | 1043 | 1043 | 1139 | 1139 | 1284 | 5 | 1859 |
| Home: today's sales (`size=8`) | 1114 | 665 | 683 | 666 | 1114 | 2 | 677 |
| Shell: sidebar counts (`follow-ups?size=1`) | 1341 | 978 | 1172 | 1128 | 1405 | 5 | 1993 |
| Offline cache: categories (100) | 872 | 716 | 761 | 757 | 872 | 2 | 815 |
| Offline cache: complaint types (100) | 765 | 628 | 715 | 678 | 884 | 2 | 670 |
| Offline cache: custom fields (100) | 704 | 603 | 700 | 670 | 759 | 2 | 753 |
| Offline cache: customers page 1 (100) | 1114 | 755 | 817 | 814 | 1114 | 2 | 911 |
| Offline cache: customers page 2 (100) | 1280 | 1089 | 1224 | 1094 | 1420 | 2 | 1243 |
| Offline cache: customers page 3 (100) | 1522 | 1363 | 1503 | 1470 | 1850 | 2 | 311 |
| Offline cache: availability (100) | 832 | 641 | 760 | 756 | 2774 | 2 | 751 |
| Dashboard: `bi/summary` (last 12 months) | 2168 | 2168 | 2638 | 2638 | 21215 | 18 | 6194 |
| Customers list page 1 (25) | 424 | 424 | 471 | 471 | 5672 | 2 | 741 |
| Sales list page 1 (25), default This month | 724 | 624 | 724 | 631 | 8205 | 2 | 818 |
| Sales list page 1 (25), no period | 780 | 670 | 698 | 697 | 4478 | 2 | 688 |
| Home's 10 requests together (wall time) | 5808 | 2546 | 2870 | 2684 | 5808 | 29 | 10012 |

---

## 3. Payload Sizes (Uncompressed vs Gzip)

Measured against `https://localhost:7199/` (`manager2` on Tenant B; `admin` on Tenant A for `/tenant/users`). Full output in `phase-0\payloads.txt`.

| Endpoint | Status | Uncompressed (B) | Gzip (B) | Ratio | Encoding |
|---|---:|---:|---:|---:|---|
| `GET /tenant/home` | 200 | 5,534 | 2,366 | 42.8% | gzip |
| `GET /tenant/bi/summary` (12m) | 200 | 14,372 | 5,397 | 37.6% | gzip |
| `GET /tenant/customers?page=1&size=25` | 200 | 7,591 | 1,733 | 22.8% | gzip |
| `GET /tenant/customers/picks` | 200 | 32,189 | 6,591 | 20.5% | gzip |
| `GET /tenant/customers/{id}` | 200 | 8,643 | 2,421 | 28.0% | gzip |
| `GET /tenant/customers/{id}/history?page=1&size=50` | 200 | 2,322 | 915 | 39.4% | gzip |
| `GET /tenant/sales?page=1&size=25` | 200 | 6,019 | 1,409 | 23.4% | gzip |
| `GET /tenant/interactions?page=1&size=25` | 200 | 6,427 | 2,115 | 32.9% | gzip |
| `GET /tenant/inquiries?page=1&size=25` | 200 | 8,191 | 2,212 | 27.0% | gzip |
| `GET /tenant/complaints?page=1&size=25` | 200 | 10,824 | 2,165 | 20.0% | gzip |
| `GET /tenant/feedback?page=1&size=25` | 200 | 4,475 | 1,191 | 26.6% | gzip |
| `GET /tenant/risk?page=1&size=25` | 200 | 10,379 | 2,059 | 19.8% | gzip |
| `GET /tenant/retention/actions?page=1&size=25` | 200 | 16,015 | 2,929 | 18.3% | gzip |
| `GET /tenant/availability?page=1&size=25` | 200 | 5,198 | 1,073 | 20.6% | gzip |
| `GET /tenant/follow-ups?scope=everyone&size=25` | 200 | 7,099 | 2,783 | 39.2% | gzip |
| `GET /tenant/users?page=1&size=25` (admin, Tenant A) | 200 | 582 | 395 | 67.9% | gzip |

---

## 4. Hosting Rights Probe (`MasterCrm`)

Run via `tools\Invoke-AppSql.ps1 -Database MasterCrm` (`phase-0\hosting-rights.txt`).

| Permission / Role | Value |
|---|---:|
| `IS_SRVROLEMEMBER('dbcreator')` (`DbCreator`) | `0` |
| `IS_SRVROLEMEMBER('securityadmin')` (`SecurityAdmin`) | `0` |
| `HAS_PERMS_BY_NAME(NULL, NULL, 'CREATE ANY DATABASE')` (`CreateAnyDb`) | `0` |
| `HAS_PERMS_BY_NAME(NULL, NULL, 'ALTER ANY LOGIN')` (`AlterAnyLogin`) | `0` |

**Implication for Phase 6:** MonsterASP shared hosting does not grant server-level database or login creation rights. Phase 6 onboarding (`POST /master/tenants`) must use **Mode B (register)**: Super Admin creates the database and SQL login in the MonsterASP panel first, and the onboarding route validates connectivity, runs tenant migrations and default seeding, encrypts and stores the tenant SQL credentials in master, creates the company record, and creates the first Admin Client with a temporary password.

---

## 5. Database Counts

### `TenantC_Aperture` Row Counts (`phase-0\tenantC-counts.txt`)

21 tables (20 application tables + `__EFMigrationsHistory`):

| Table | Rows |
|---|---:|
| `__EFMigrationsHistory` | 20 |
| `Branches` | 1 |
| `Complaints` | 0 |
| `ComplaintTypes` | 0 |
| `CustomerFieldValues` | 0 |
| `Customers` | 1 |
| `CustomFields` | 0 |
| `EmailSends` | 0 |
| `EmailTemplates` | 1 |
| `Feedback` | 0 |
| `GmailConnections` | 0 |
| `Inquiries` | 0 |
| `Inventories` | 0 |
| `ProductCategories` | 0 |
| `Products` | 1 |
| `Purchases` | 0 |
| `RetentionActions` | 0 |
| `RetentionActionTypes` | 7 |
| `StatusChanges` | 0 |
| `StockCountLogs` | 0 |
| `TenantSettings` | 1 |

### Identity Users per Company in `MasterCrm` (`phase-0\master-user-counts.txt`)

| CompanyId | CompanyCode | CompanyName | PlanCode | Status | Users |
|---|---|---|---|---|---:|
| `NULL` | `(none)` | `(SuperAdmin)` | `-` | `-` | 1 |
| `1` | `COMP001` | Shutter Corner | `BASIC` | `Active` | 3 |
| `2` | `COMP002` | Lens & Light | `STANDARD` | `Active` | 4 |
| `3` | `COMP003` | Aperture Digital Cameras | `PREMIUM` | `Active` | 0 |

---

## 6. Route Inventory and Callers (89 Routes)

Searched `Aperture\Controllers\`, `Aperture\Services\`, `Aperture\Views\`, `tools\` (harnesses and checks), and `Aperture.api\Aperture.api.http`.
"Client Caller" = called by the WinForms client (`Aperture\Controllers\` or `Aperture\Services\`).

| # | Verb | Route | Policy / Role Check | Plan Gate | Client Caller | Caller Location(s) |
|---|---|---|---|---|---|---|
| 1 | `GET` | `/ping` | `AllowAnonymous` | None | Yes | `Aperture\Services\Offline\Offline.cs:124`; `.http:76` |
| 2 | `POST` | `/auth/login` | `AllowAnonymous` | None | Yes | `Aperture\Controllers\SessionController.cs:20`; harnesses; `.http:24` |
| 3 | `POST` | `/auth/change-password` | Authenticated | None | Yes | `Aperture\Controllers\SessionController.cs:33` |
| 4 | `GET` | `/auth/me` | Authenticated (fallback policy) | None | **No** | `.http:70` (manual token check only) |
| 5 | `POST` | `/companies` | `SuperAdmin` | None | **No** | `.http:224` (Final Lab UC-09; raw EF entity binding) |
| 6 | `POST` | `/company-databases` | `SuperAdmin` | None | **No** | `.http:233` (Final Lab UC-09; raw EF entity binding) |
| 7 | `GET` | `/unsubscribe` | `AllowAnonymous` | None | **No** | Email footer public link; `tools\checks\Check-Email.ps1:107` |
| 8 | `POST` | `/unsubscribe` | `AllowAnonymous` | None | **No** | Public one-click unsubscribe handler (`EmailEndpoints.cs:366`) |
| 9 | `GET` | `/tenant/home` | `TenantUser` (role-shaped) | `IsStandardOrUp` for retention | Yes | `Aperture\Controllers\HomeController.cs:42`; `Check-Home.ps1` |
| 10 | `GET` | `/tenant/bi/summary` | `ManagerOrAdmin` | `IsStandardOrUp` | Yes | `Aperture\Controllers\ViewBiDashboardController.cs:24`; `.http:194` |
| 11 | `GET` | `/tenant/bi/graphs/{n:int}/records` | `ManagerOrAdmin` | `IsStandardOrUp` | Yes | `Aperture\Controllers\ViewBiDashboardController.cs:33`; `.http:200` |
| 12 | `GET` | `/tenant/customers` | `TenantUser` | `IsStandardOrUp` for segments | Yes | `Aperture\Controllers\ManageCustomersController.cs:33`; `Lookups.cs:70` |
| 13 | `GET` | `/tenant/customers/picks` | `TenantUser` | None | Yes | `Aperture\Services\Offline\Offline.cs:265`; `Check-Picks.ps1` |
| 14 | `GET` | `/tenant/customers/by-mobile/{n}` | `TenantUser` | None | Yes | `Aperture\Controllers\ManageCustomersController.cs:113`; `.http:97` |
| 15 | `GET` | `/tenant/customers/{id:int}/history` | `TenantUser` | `IsStandardOrUp` for retention lines | Yes | `Aperture\Controllers\ManageCustomersController.cs:67`; `.http:92` |
| 16 | `GET` | `/tenant/customers/{id:int}` | `TenantUser` | `IsStandardOrUp` for segments/pending | Yes | `Aperture\Services\Lookups.cs:48`; `.http:87` |
| 17 | `POST` | `/tenant/customers` | `TenantUser` | None | Yes | `Aperture\Controllers\ManageCustomersController.cs:134,153`; `.http:102` |
| 18 | `PUT` | `/tenant/customers/{id:int}` | `TenantUser` | None | Yes | `Aperture\Controllers\ManageCustomersController.cs:126` |
| 19 | `POST` | `/tenant/customers/{id:int}/deactivate` | `TenantUser` (Phase 7 → `ManagerOrAdmin`) | None | Yes | `Aperture\Controllers\ManageCustomersController.cs:139` |
| 20 | `POST` | `/tenant/customers/{id:int}/reactivate` | `TenantUser` (Phase 7 → `ManagerOrAdmin`) | None | Yes | `Aperture\Controllers\ManageCustomersController.cs:139` |
| 21 | `GET` | `/tenant/email/status` | `ManagerOrAdmin` | `IsStandardOrUp` | Yes | `Aperture\Controllers\RetentionEmailController.cs:23` |
| 22 | `POST` | `/tenant/email/connect/start` | `AdminClient` | `IsStandardOrUp` | Yes | `Aperture\Controllers\RetentionEmailController.cs:48` |
| 23 | `POST` | `/tenant/email/connect/finish` | `AdminClient` | `IsStandardOrUp` | Yes | `Aperture\Controllers\RetentionEmailController.cs:52` |
| 24 | `DELETE` | `/tenant/email/connect` | `AdminClient` | `IsStandardOrUp` | Yes | `Aperture\Controllers\RetentionEmailController.cs:56` |
| 25 | `PUT` | `/tenant/email/settings` | `AdminClient` | `IsStandardOrUp` | Yes | `Aperture\Controllers\RetentionEmailController.cs:59` |
| 26 | `GET` | `/tenant/email/templates` | `ManagerOrAdmin` | `IsStandardOrUp` | Yes | `Aperture\Controllers\RetentionEmailController.cs:63` |
| 27 | `POST` | `/tenant/email/templates` | `AdminClient` | `IsStandardOrUp` | Yes | `Aperture\Controllers\RetentionEmailController.cs:66` |
| 28 | `PUT` | `/tenant/email/templates/{id:int}` | `AdminClient` | `IsStandardOrUp` | Yes | `Aperture\Controllers\RetentionEmailController.cs:67` |
| 29 | `GET` | `/tenant/email/recipients` | `ManagerOrAdmin` | `IsStandardOrUp` | Yes | `Aperture\Controllers\RetentionEmailController.cs:74` |
| 30 | `POST` | `/tenant/email/preview` | `ManagerOrAdmin` | `IsStandardOrUp` | Yes | `Aperture\Controllers\RetentionEmailController.cs:78` |
| 31 | `POST` | `/tenant/email/send` | `ManagerOrAdmin` | `IsStandardOrUp` | Yes | `Aperture\Controllers\RetentionEmailController.cs:79` |
| 32 | `POST` | `/tenant/email/sends/{id:int}/retry` | `ManagerOrAdmin` | `IsStandardOrUp` | Yes | `Aperture\Controllers\RetentionEmailController.cs:80` |
| 33 | `GET` | `/tenant/email/sends` | `ManagerOrAdmin` | `IsStandardOrUp` | Yes | `Aperture\Controllers\RetentionEmailController.cs:81` |
| 34 | `GET` | `/tenant/follow-ups` | `TenantUser` (Staff forced `mine`) | `IsStandardOrUp` for retention | Yes | `Aperture\Controllers\HomeController.cs:148,183`; `.http:117` |
| 35 | `GET` | `/tenant/inquiries` | `TenantUser` | None | Yes | `Aperture\Controllers\RecordCustomerTransactionController.cs:144` |
| 36 | `GET` | `/tenant/interactions` | `TenantUser` | None | Yes | `Aperture\Controllers\LogCustomerInteractionController.cs:35`; `.http:112` |
| 37 | `POST` | `/tenant/inquiries` | `TenantUser` | None | Yes | `Aperture\Controllers\LogCustomerInteractionController.cs:118`; `.http:122` |
| 38 | `PUT` | `/tenant/inquiries/{id:int}/status` | `TenantUser` | None | Yes | `Aperture\Controllers\LogCustomerInteractionController.cs:206,214` |
| 39 | `GET` | `/tenant/complaints` | `TenantUser` | None | **No** | `tools\checks\Check-Home.ps1:63`, `Measure-Api.ps1:41` (Phase 7.1 KPI drill-down target) |
| 40 | `GET` | `/tenant/complaints/{id:int}` | `TenantUser` | None | Yes | `Aperture\Controllers\LogCustomerInteractionController.cs:147` |
| 41 | `GET` | `/tenant/inquiries/{id:int}` | `TenantUser` | None | Yes | `Aperture\Controllers\LogCustomerInteractionController.cs:149` |
| 42 | `POST` | `/tenant/complaints` | `TenantUser` | None | Yes | `Aperture\Controllers\LogCustomerInteractionController.cs:96`; `.http:130` |
| 43 | `PUT` | `/tenant/complaints/{id:int}/status` | `TenantUser` (High=Manager; Staff/Mgr resolve) | None | Yes | `Aperture\Controllers\LogCustomerInteractionController.cs:202,211` |
| 44 | `GET` | `/tenant/feedback` | `TenantUser` | None | **No** | None today (Phase 7.1 KPI drill-down target) |
| 45 | `GET` | `/tenant/feedback/{id:int}` | `TenantUser` | None | Yes | `Aperture\Controllers\LogCustomerInteractionController.cs:148` |
| 46 | `GET` | `/tenant/interactions/{kind}/{id:int}/changes` | `TenantUser` | None | Yes | `Aperture\Controllers\LogCustomerInteractionController.cs:154` |
| 47 | `POST` | `/tenant/feedback` | `TenantUser` | None | Yes | `Aperture\Controllers\LogCustomerInteractionController.cs:108`; `.http:138` |
| 48 | `GET` | `/tenant/reports/operational` | `ManagerOrAdmin` | None | Yes | `Aperture\Controllers\GeneratePdfReportController.cs:77`; `.http:182` |
| 49 | `GET` | `/tenant/reports/operational/preview` | `ManagerOrAdmin` | None | Yes | `Aperture\Controllers\GeneratePdfReportController.cs:64`; `.http:177` |
| 50 | `GET` | `/tenant/reports/bi` | `ManagerOrAdmin` | `IsStandardOrUp` | Yes | `Aperture\Controllers\GeneratePdfReportController.cs:77` |
| 51 | `GET` | `/tenant/reports/bi/preview` | `ManagerOrAdmin` | `IsStandardOrUp` | Yes | `Aperture\Controllers\GeneratePdfReportController.cs:60`; `.http:187` |
| 52 | `GET` | `/tenant/retention/action-types` | `TenantUser` | `IsStandardOrUp` | Yes | `ConfigureStoreSettingsController.cs:60`; `ManageRetentionActionsController.cs:81` |
| 53 | `POST` | `/tenant/retention/action-types` | `AdminClient` | `IsStandardOrUp` | Yes | `Aperture\Controllers\ConfigureStoreSettingsController.cs:117` |
| 54 | `PUT` | `/tenant/retention/action-types/{id:int}` | `AdminClient` | `IsStandardOrUp` | Yes | `Aperture\Controllers\ConfigureStoreSettingsController.cs:117` |
| 55 | `GET` | `/tenant/retention/assignees` | `ManagerOrAdmin` | `IsStandardOrUp` | Yes | `Aperture\Controllers\ManageRetentionActionsController.cs:82` |
| 56 | `GET` | `/tenant/retention/actions` | `TenantUser` (Staff forced `mine`) | `IsStandardOrUp` | Yes | `ManageRetentionActionsController.cs:46`; `ManageCustomersController.cs:86` |
| 57 | `GET` | `/tenant/retention/actions/{id:int}` | `TenantUser` (Staff own only) | `IsStandardOrUp` | Yes | `Aperture\Controllers\ManageRetentionActionsController.cs:59` |
| 58 | `POST` | `/tenant/retention/actions` | `TenantUser` (in-handler Manager only) | `IsStandardOrUp` | Yes | `Aperture\Controllers\ManageRetentionActionsController.cs:107` |
| 59 | `POST` | `/tenant/retention/actions/{id:int}/outcome` | `TenantUser` (AdminClient 403; Staff own only) | `IsStandardOrUp` | Yes | `Aperture\Controllers\ManageRetentionActionsController.cs:71` |
| 60 | `GET` | `/tenant/risk` | `ManagerOrAdmin` | `IsStandardOrUp` | Yes | `ManageRetentionActionsController.cs:27`; `ConfigureStoreSettingsController.cs:33` |
| 61 | `POST` | `/tenant/sales` | `TenantUser` | None | Yes | `Aperture\Controllers\RecordCustomerTransactionController.cs:209`; `.http:158` |
| 62 | `GET` | `/tenant/sales` | `TenantUser` | None | Yes | `RecordCustomerTransactionController.cs:35`; `LogCustomerInteractionController.cs:81` |
| 63 | `GET` | `/tenant/sales/next-receipt` | `TenantUser` | None | Yes | `Aperture\Controllers\RecordCustomerTransactionController.cs:79`; `.http:153` |
| 64 | `GET` | `/tenant/sales/{receiptNo}` | `TenantUser` | None | Yes | `Aperture\Controllers\RecordCustomerTransactionController.cs:225` |
| 65 | `POST` | `/tenant/sales/{receiptNo}/void` | `TenantUser` (no role check yet) | None | Yes | `Aperture\Controllers\RecordCustomerTransactionController.cs:240`; `.http:167` |
| 66 | `GET` | `/tenant/settings` | `TenantUser` | None | Yes | `Aperture\Controllers\ConfigureStoreSettingsController.cs:26`; `.http:243` |
| 67 | `PUT` | `/tenant/settings` | `AdminClient` | None | Yes | `Aperture\Controllers\ConfigureStoreSettingsController.cs:53` |
| 68 | `GET` | `/tenant/availability` | `TenantUser` | None | Yes | `ManageItemAvailabilityController.cs:33`; `Lookups.cs:52,114,129`; `Offline.cs:285` |
| 69 | `GET` | `/tenant/items/{id:int}/waitlist` | `TenantUser` | None | Yes | `Aperture\Controllers\ManageItemAvailabilityController.cs:46`; `.http:280` |
| 70 | `POST` | `/tenant/waitlist/{inquiryId:int}/status` | `TenantUser` | None | Yes | `Aperture\Controllers\LogCustomerInteractionController.cs:218` |
| 71 | `POST` | `/tenant/stock-count` | `TenantUser` (no role check yet) | None | Yes | `Aperture\Controllers\ManageItemAvailabilityController.cs:97`; `.http:285` |
| 72 | `GET` | `/tenant/items/{id:int}` | `TenantUser` | None | Yes | `Aperture\Controllers\ManageItemAvailabilityController.cs:45`; `.http:270` |
| 73 | `GET` | `/tenant/items/{id:int}/history` | `TenantUser` | None | Yes | `Aperture\Controllers\ManageItemAvailabilityController.cs:47`; `.http:275` |
| 74 | `POST` | `/tenant/items` | `TenantUser` (in-handler Manager only) | None | Yes | `Aperture\Controllers\ManageItemAvailabilityController.cs:85` |
| 75 | `GET` | `/tenant/categories` | `TenantUser` | None | Yes | `ConfigureStoreSettingsController.cs:59`; `HomeController.cs:109`; `Lookups.cs:40` |
| 76 | `POST` | `/tenant/categories` | `AdminClient` | None | Yes | `Aperture\Controllers\ConfigureStoreSettingsController.cs:111` |
| 77 | `PUT` | `/tenant/categories/{id:int}` | `AdminClient` | None | Yes | `Aperture\Controllers\ConfigureStoreSettingsController.cs:111` |
| 78 | `GET` | `/tenant/complaint-types` | `TenantUser` | None | Yes | `ConfigureStoreSettingsController.cs:59`; `Lookups.cs:43`; `.http:253` |
| 79 | `POST` | `/tenant/complaint-types` | `AdminClient` | None | Yes | `Aperture\Controllers\ConfigureStoreSettingsController.cs:123` |
| 80 | `PUT` | `/tenant/complaint-types/{id:int}` | `AdminClient` | None | Yes | `Aperture\Controllers\ConfigureStoreSettingsController.cs:123` |
| 81 | `GET` | `/tenant/custom-fields` | `TenantUser` | None | Yes | `ConfigureStoreSettingsController.cs:60`; `Lookups.cs:46`; `.http:258` |
| 82 | `POST` | `/tenant/custom-fields` | `AdminClient` | None | Yes | `Aperture\Controllers\ConfigureStoreSettingsController.cs:135` |
| 83 | `PUT` | `/tenant/custom-fields/{id:int}` | `AdminClient` | None | Yes | `Aperture\Controllers\ConfigureStoreSettingsController.cs:135` |
| 84 | `POST` | `/tenant/sync` | `TenantUser` | None | Yes | `Aperture\Services\Offline\Offline.cs:210`; `Check-Sync.ps1` |
| 85 | `GET` | `/tenant/users` | `AdminClient` | None | Yes | `Aperture\Controllers\ManageUsersController.cs:28`; `HomeController.cs:110` |
| 86 | `POST` | `/tenant/users` | `AdminClient` | None | Yes | `Aperture\Controllers\ManageUsersController.cs:58` |
| 87 | `GET` | `/tenant/users/suggest-username` | `AdminClient` | None | Yes | `Aperture\Controllers\ManageUsersController.cs:47`; `.http:300` |
| 88 | `POST` | `/tenant/users/{id}/disable` | `AdminClient` | None | Yes | `Aperture\Controllers\ManageUsersController.cs:62` |
| 89 | `POST` | `/tenant/users/{id}/enable` | `AdminClient` | None | Yes | `Aperture\Controllers\ManageUsersController.cs:62` |

### Routes without a WinForms Client Caller (7 of 89)

1. `GET /auth/me` — manual token inspection (`Aperture.api.http:70`).
2. `POST /companies` — Final Lab UC-09 foundation route (mass assignment; hardened in Phase 5).
3. `POST /company-databases` — Final Lab UC-09 foundation route (mass assignment; hardened in Phase 5).
4. `GET /unsubscribe` — public customer email opt-out link (called by browsers, tested in `Check-Email.ps1`).
5. `POST /unsubscribe` — public one-click unsubscribe handler (`EmailEndpoints.cs:366`).
6. `GET /tenant/complaints` — formerly called by Home; kept for Phase 7.1 KPI tile drill-down and tested in `Check-Home.ps1`.
7. `GET /tenant/feedback` — no current caller; kept for Phase 7.1 KPI tile drill-down.
