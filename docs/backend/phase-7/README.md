# Phase 7 Summary — Revision Backend Items (`6.1`, `6.3`, `6.4`, `6.5`, `7.1`, `7.2`)

**Date:** 2026-12-11
**Tag:** `backend-phase-7`
**Schema changes:** Two expand-only tenant migrations applied in strict order (`TenantC_Aperture` first, then `TenantA_Aperture` and `TenantB_Aperture`), each with a working `Down()`:
- `20261211050020_SaleFields`: widens `Purchases.ItemName` (`nvarchar(100)` → `nvarchar(200)`), adds nullable `Purchases.SerialNo nvarchar(40)` and `Purchases.VoidNote nvarchar(200)`.
- `20261211061247_ConvertedReceipt`: adds nullable `Inquiries.ConvertedReceiptNo nvarchar(20)`.

## What Changed

1. **Task 6.1 — Mobiles (`MobileNumber.cs`, `CustomerEndpoints.cs`, `RiskEndpoints.cs`, `StockEndpoints.cs`):**
   - `tools\checks\customer-data.sql` audit across all 3 tenants:
     - `TenantA_Aperture`: 45 customers, 0 null/empty, 0 non-normalizable, 0 needing normalization, 0 duplicate mobiles, 0 duplicate codes.
     - `TenantB_Aperture`: 224 customers, 0 null/empty, 0 non-normalizable, 0 needing normalization, 0 duplicate mobiles, 0 duplicate codes; **1 stray feedback row** matching `Comment LIKE N'%jhsagdiljas%'` (backed up to `database\cleanup\backup\Backup_TenantB_TestFeedback.sql`; delete script `database\cleanup\Cleanup_TenantB_TestFeedback.sql` awaits user confirmation).
     - `TenantC_Aperture`: 100 customers, 0 null/empty, 0 non-normalizable, 0 needing normalization, 0 duplicate mobiles, 0 duplicate codes.
   - Normalizes PH mobiles (`09`, `+63`, `63`, `9`) to `09XXXXXXXXX` on create, update, and offline sync (including legacy pre-upgrade payloads).
   - Digit-aware search (`MobileNumber.SearchDigits`) across Customers, Risk, and Waitlist (`09175550142`, `0917 555 0142`, `+63 917 555 0142` all match).
   - Kept scripts: `database\cleanup\Normalize_CustomerMobiles.sql` and deferred contract DDL `database\cleanup\Contract_CustomerFields_Deferred.sql` (outside EF `Migrations/`, awaits frontend).
2. **Task 6.3 — Field Errors & API Limits (`CustomerEndpoints`, `StoreListEndpoints`, `SettingsEndpoints`, `AuthEndpoints`, `SalesEndpoints`, `InteractionEndpoints`, `RetentionEndpoints`, `StockEndpoints`, `EmailEndpoints`):**
   - Field errors consistently return RFC 7807 `ProblemDetails` with `errors["<fieldKey>"]` beside `detail` and legacy `field` (`fieldValues.{id}`, `fieldType`, `lostMultiplier`, `newPassword`, `saleDate`, `qty`, `amount`, `serialNo`, `reason`, `voidNote`, `convertedReceiptNo`, `username`).
   - Enforced server-side limits: custom text ≤200, number/date/choice validation, `lostMultiplier >= recencyMultiplier + 0.1`, `newPassword != currentPassword`, `saleDate >= Today.AddYears(-1)`, line `amount <= 1_000_000`, complaint `priority` defaults to `Medium`.
3. **Task 6.4 — Sales, Void Reasons, Usernames & Deactivate Role Gate (`Purchase.cs`, `SalesEndpoints.cs`, `UsernameRules.cs`, `UserEndpoints.cs`, `CustomerEndpoints.cs`):**
   - `Quantity` 1–999 (`errors.qty` + `line`), optional product-line `SerialNo` (≤40) persisted atomically and searchable via `GET /tenant/sales?q=`, service `ItemName` cap widened to 200.
   - Void reasons restricted to `VoidReasons.All` (`Wrong item`, `Wrong amount`, `Customer returned it`, `Duplicate entry`, `Other`) plus optional `VoidNote` (≤200).
   - `UsernameRules.FromFullName` folds diacritics (`Niña Peña` → `nina.pena`); `POST /tenant/users` checks ASCII `a-z0-9._-` with `errors.username`.
   - Decision 11: `POST /tenant/customers/{id}/deactivate` and `/reactivate` require `Policies.ManagerOrAdmin` (`403` for Staff).
4. **Task 6.5 — Inquiries, Operational PDF & G3 Insight (`Inquiry.cs`, `InteractionEndpoints.cs`, `OperationalReport.cs`, `BiInsights.cs`):**
   - Optional `convertedReceiptNo` on `PUT /tenant/inquiries/{id}/status` when `Status == Converted` (validated against the customer's non-voided receipts); omitted from JSON when null (`[JsonIgnore(WhenWritingNull)]`) so existing `Check-CustomerPanel` stays byte-for-byte identical.
   - `OperationalReport` adds Section 1 `Inquiries by channel` table (`Walk-in`, `Phone`, `Chat`, `Email`) while keeping `PermitModifyDocument = false`.
   - `BiInsights` Graph 3 suggestion dynamically uses `top.Label` (`DATA-07`, no hardcoded `"Delay"` / `"repair turnaround"` branch).
5. **Tasks 7.1 & 7.2 — KPI Drill-Down Filters & Definitions (`CustomerEndpoints.cs`, `InteractionEndpoints.cs`, `RetentionEndpoints.cs`, `BiEndpoints.cs`, `BiService.cs`, `BiReport.cs`):**
   - Added optional list filters: `customers` (`segment=New,Active`, `repeatFrom`, `repeatTo`), `inquiries` (`from`, `to`), `complaints` (`from`, `to`, `sort=openFirst`), `feedback` (`from`, `to`, `sort=ratingAsc`), `retention/actions` (`outcomeFrom`, `outcomeTo`).
   - Updated Repeat customer rate per Decision 10; added `previousBase` and `changeShown` (`false` & `previous = null` when `previousBase < 30`) on `Kpi` and `BiReport`.

## Safe Stop Verification

| Step | Result | Evidence |
|---|---|---|
| Build (`Build-All.ps1`) | **BUILD OK** — 0 errors, 0 API warnings, 1 baseline client warning (`CS0618`) | `phase-7\build.txt` |
| Tenant migrations | `SaleFields` + `ConvertedReceipt` applied to `TenantC_Aperture`, then `TenantA_Aperture`, `TenantB_Aperture` | `Update-AllDatabases.ps1` |
| Revision API (`Check-RevisionApi.ps1`) | **39/39 ALL PASSED** (including all **7/7 KPI tile count pairs**) | `phase-7\check-revision-api.txt`, `phase-7\count-pairs.txt` |
| BI PDF (`tools\p14beh\p14_check.py`) | **9/9 structural/security/KPI/access checks passed** (locked PDF, 7 KPIs with `n = 23` on Retention success; only historical Bianca Reyes action check from Phase 14 absent on current DB) | `phase-7\p14-check.txt` |
| V-numbers (`Compare-BiSummary.ps1 -Ref backend-phase-6`) | **20 named Phase 7 differences** (0 unexpected diffs: `previousBase`/`changeShown`, Repeat rate Decision 10, Retention `n=23 -> previous=null`, G3 `DATA-07`) | `phase-7\numbers\diff.txt` |
| Sign-in (`Check-SignIn.ps1`) | **ALL PASSED** (15/15 users) | `phase-7\check-signin.txt` |
| Home (`Check-Home.ps1`) | **ALL PASSED** (warm 772 ms, cold 1,147 ms, countsOnly 253 ms, size 8 507 ms) | `phase-7\check-home.txt` |
| Customer panel (`Check-CustomerPanel.ps1`) | **ALL PASSED** (median **703 ms**, byte-for-byte match vs `backend-phase-6`) | `phase-7\check-customer-panel.txt` |
| List sorting (`Check-ListQuery.ps1`) | **40/40 PASSED** | `phase-7\check-list-query.txt` |
| Regression (`Invoke-Regression.ps1`) | **18 of 19 passed** (same Tenant A baseline; PII redacted) | `phase-7\regression.txt` |

## Pending User Confirmation
- **Tenant B stray feedback cleanup:** `tools\checks\customer-data.sql` found **1 row** in `TenantB_Aperture.dbo.Feedback` matching `Comment LIKE N'%jhsagdiljas%'`. It is backed up to `database\cleanup\backup\Backup_TenantB_TestFeedback.sql`. Reply yes if you want me to run `database\cleanup\Cleanup_TenantB_TestFeedback.sql` to delete that 1 row.
