# R0 Baseline — MVC Layers & Database Design Revision

- **Date:** 2026-12-12
- **Start tag:** `mvcdb-start` (`da372be`, directly after `e99e3b9`)
- **Scope:** Baseline capture only — no product behavior or schema changes. Only added the `list-routes` CLI mode to `Aperture.api\Program.cs`, upgraded `Compare-Get.ps1`, added `get-cases.txt`, `get-ignore.txt`, and `Compare-Errors.ps1`, and added a PowerShell 5.1 fallback to `Check-Isolation.ps1`.
- **Evidence folder:** `docs\revision-mvc-db\r0\` (no secrets, no customer names, mobiles, or emails).

---

## 1. Build & Route Inventory

- **Build (`Build-All.ps1`):** `BUILD OK` — 0 errors, 1 allowed baseline warning (`CS0618 ChartTheme.cs:110`), 0 new warnings (`r0\build.txt`).
- **Route inventory (`list-routes`):** **104** registered routes (`r0\routes.txt`):
  - **53 GET**, **36 POST**, **14 PUT**, **1 DELETE**
  - Includes `GET ping` (`anonymous`), `GET openapi/{documentName}.json` (`anonymous`, Development only), `GET/POST unsubscribe` (`anonymous`), `POST auth/login` (`anonymous`), `GET auth/me` and `POST auth/change-password` (`authenticated`), 10 `/master/*` and foundation routes (`SuperAdmin`), and 87 `/tenant/*` routes (`TenantUser`, `ManagerOrAdmin+TenantUser`, or `AdminClient+TenantUser`).
  - Patterns are normalized with `.Trim('/')` (no leading or trailing slash) and policies are deduplicated and sorted alphabetically so Minimal APIs and MVC Controllers emit identical lines.

---

## 2. API Parity Harnesses

### 2.1 GET Parity (`Compare-Get.ps1` + `tools\checks\get-cases.txt`)
- **Result:** **72 / 72 PASS** across all **53 GET routes** (`r0\compare-get.txt`).
- **Roles covered:** `anonymous`, `manager2` (Tenant B Manager), `lenslight.admin` (Tenant B AdminClient), `aperture.admin` (Tenant C AdminClient), `manager.main` (Tenant C branch Manager), `staff` (Tenant A Staff), `superadmin` (Master).
- **Noise list (`tools\checks\get-ignore.txt`):**
  1. `openapi/v1.json|$.servers[0].url` — differs only by port (`7199` vs `7198`).
  2. `pdf|tenant/reports/bi` — QuestPDF embeds creation timestamps/IDs; status, `Content-Type`, `Content-Disposition` filename, and `%PDF-` header are still verified.
  3. `pdf|tenant/reports/operational` — same as above.
- **SQL statement counts (`r0\get-statements.txt`):** Every GET case's statement count is recorded from `RequestTimingMiddleware`.
  - Note: `TenantStatusGuard` caches company status in `MasterCrm` for 60 seconds; any single request crossing a 60-second boundary adds `+1` statement (`SELECT IsActive, Status, SubscriptionEnd FROM Companies`). Steady-state baseline counts for key routes:
    - `ping`, `openapi/v1.json`, `unsubscribe`, `auth/me`, `tenant/settings` (warm): `0 stmts`
    - `master/dashboard`: `2 stmts`; `master/plans`, `master/tenants`, `master/tenants/{id}`: `1 stmt`
    - `tenant/home`: `7 stmts` (Manager/Tenant C), `5 stmts` (Basic Staff), `2 stmts` (AdminClient)
    - `tenant/follow-ups`: `4 stmts`
    - `tenant/customers` (list): `2 stmts` (single-branch), `3 stmts` (multi-branch); `picks`: `1 stmt`; `customers/{id}`: `7 stmts`; `customers/{id}/history`: `6 stmts`
    - `tenant/sales` (list): `2 stmts`; `next-receipt` / `sales/{receiptNo}`: `1 stmt`
    - `tenant/bi/summary`: `18 stmts` (Tenant B), `20 stmts` (Tenant C with `branchId`)
    - `tenant/reports/bi` (PDF): `21 stmts`; `tenant/reports/operational` (PDF): `7 stmts` (8 on cache refresh)

### 2.2 Error Parity (`Compare-Errors.ps1`)
- **Result:** **20 / 20 PASS** (`r0\compare-errors.txt`), covering:
  - Unauthenticated (`401`), unknown login (`401`)
  - Bad `page=abc` (`400`, empty `errors`, empty `detail` — key baseline for R4 `[ApiController]` `InvalidModelStateResponseFactory`)
  - Bad `sortBy` (`400`, `errors=[sortBy]`), bad `sortDir` (`400`, `errors=[sortDir]`), reversed date range (`400`)
  - Unknown IDs (`404` on customer, inquiry, receipt, tenant)
  - Branch scope violation (`403`, `manager.main` requesting `branchId=2`)
  - Role gates (`403`: Staff on BI/risk, Manager on users, AdminClient on master) and plan gate (`403`: Basic on BI)
  - Invalid POST/PUT bodies (`400` with `errors`: customer, sale, plan, subscription dates)
  - *Note on suspended/expired store:* All 3 live tenants (COMP001, COMP002, COMP003) are `Active` through `2027-11-19` and must not be mutated; `Compare-Errors.ps1` supports `-SuspendedUser`/`-SuspendedPassword` when a disposable suspended tenant is present.

### 2.3 BI Numbers (`Compare-BiSummary.ps1 -Ref HEAD`)
- **Result:** **0 differences** between `da372be` and the working build (`r0\bi-summary-diff.txt`).

---

## 3. Read-Only Checks & Client Regression

| Check | Result | Notes / Evidence |
|---|---|---|
| `Check-SignIn.ps1` | **PASS** (20/20) | All 15 demo users + 4 negative cases + `LastSignInAt` (`r0\check-signin.txt`) |
| `Check-Home.ps1` | **PASS** (all) | Warm median 1062 ms, cold 1419 ms, follow-ups counts 327 ms (`r0\check-home.txt`) |
| `Check-CustomerPanel.ps1` | **PASS** (all) | Panel median 970 ms across 3 users / 23 customers (`r0\check-customer-panel.txt`) |
| `Check-Picks.ps1` | **PASS** | Tenant A: 45, Tenant B: 224 (`r0\check-picks.txt`) |
| `Check-ListQuery.ps1` | **PASS** (40/40) | All 10 sorted list endpoints (`r0\check-listquery.txt`) |
| `Check-Master.ps1` | **PASS** (all) | 24 auth checks + 16 master route/BI/validation checks (`r0\check-master.txt`) |
| `Check-Isolation.ps1` | **PASS** (3/3) | Added PS 5.1 fallback because `.NET 9` DLL cannot load in PS 5.1; proved Tenant A reads own `Customers` (45) and gets SQL Msg 916 on Tenant B & Master (`r0\check-isolation.txt`) |
| `Check-TenantCache.ps1` | **PASS** (all) | 0 cross-tenant leaks across 40 requests; warm median 496 ms (`r0\check-tenantcache.txt`) |
| `Check-Startup.ps1` | **2 PASS, 2 FAIL (known timing)** | Listening 1148 ms (PASS), sign-in median 775 ms / 2 stmts (PASS); cold Home at 0 ms wait hit 4849 ms vs 4 s target (warm median 1113 ms) due to remote MonsterASP cold pool latency (`r0\check-startup.txt`) |
| `Invoke-Regression.ps1` | **18 / 19 PASS (expected)** | Only failure is the known baseline `date filter (This month)` (`r0\regression.txt`) |

*Write checks (`Check-Branches`, `Check-Consent`, `Check-Email`, `Check-EmailUi`, `Check-Fld01`, `Check-RevisionApi`, `Check-Sync`) were intentionally not run in R0 (read-only baseline). `Check-Email`'s 3 known failures from Tenant B's Gmail state are tracked for later phases.*

---

## 4. Database Schema Inventory (4 Databases)

Full inventories: `r0\schema-MasterCrm.txt`, `r0\schema-TenantA_Aperture.txt`, `r0\schema-TenantB_Aperture.txt`, `r0\schema-TenantC_Aperture.txt`.
Idempotent EF scripts: `r0\MasterSchema-idempotent.sql`, `r0\TenantSchema-idempotent.sql`.

### 4.1 Schema Parity & Object Counts

All three tenant databases (`TenantA_Aperture`, `TenantB_Aperture`, `TenantC_Aperture`) have **identical** columns, keys/indexes, foreign keys, CHECK constraints, applied EF migrations, views, and stored procedures.

| Database | User Tables (+ History) | Columns | Keys & Indexes | Foreign Keys | CHECKs | Views / Procs | Applied Migrations |
|---|---:|---:|---:|---:|---:|---:|---:|
| `MasterCrm` | 10 (+1) | 66 | 22 | 9 | 1 | 0 / 0 | 10 |
| `TenantA_Aperture` | 20 (+1) | 220 | 74 | 26 | 31 | 1 / 4 | 22 |
| `TenantB_Aperture` | 20 (+1) | 220 | 74 | 26 | 31 | 1 / 4 | 22 |
| `TenantC_Aperture` | 20 (+1) | 220 | 74 | 26 | 31 | 1 / 4 | 22 |

**Tenant Views & Stored Procedures (identical on A, B, C):**
- View: `dbo.vw_CustomerRisk`
- Stored Procedures: `dbo.usp_AddToStock`, `dbo.usp_RecordPurchase`, `dbo.usp_SetStockCount`, `dbo.usp_VoidPurchase`

### 4.2 Row Counts Snapshot

**MasterCrm:** `Plans` 3, `Companies` 3, `CompanyDatabases` 4, `AspNetRoles` 4, `AspNetUsers` 15, `AspNetUserRoles` 15, `AspNetRoleClaims`/`UserClaims`/`UserLogins`/`UserTokens` 0.

| Tenant Table | Tenant A | Tenant B | Tenant C |
|---|---:|---:|---:|
| `Branches` | 1 | 1 | 3 |
| `Customers` | 45 | 224 | 100 |
| `CustomFields` | 1 | 1 | 1 |
| `CustomerFieldValues` | 20 | 195 | 88 |
| `ProductCategories` | 6 | 7 | 7 |
| `Products` | 30 | 38 | 38 |
| `Inventories` | 30 | 33 | 99 |
| `Purchases` | 221 | 1,676 | 682 |
| `Inquiries` | 73 | 254 | 240 |
| `ComplaintTypes` | 6 | 5 | 5 |
| `Complaints` | 25 | 214 | 70 |
| `Feedback` | 61 | 247 | 150 |
| `StatusChanges` | 0 | 0 | 0 |
| `StockCountLogs` | 0 | 0 | 0 |
| `RetentionActionTypes` | 7 | 7 | 7 |
| `RetentionActions` | 0 | 210 | 90 |
| `EmailTemplates` | 1 | 1 | 1 |
| `EmailSends` | 0 | 0 | 0 |
| `GmailConnections` | 0 | 0 | 0 |
| `TenantSettings` | 1 | 1 | 1 |
