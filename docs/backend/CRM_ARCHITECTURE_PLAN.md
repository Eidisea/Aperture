# Aperture CRM — Backend Architecture & Final Lab Plan

**Status:** Pending user & Claude review (Phase 1 — no product code changed)
**Baseline:** `backend-phase-0` (`a9de435`, 2026-12-11)
**Scope:** Backend only (`Aperture.api`, `Aperture.domain`, `Aperture.infrastructure`, `database\`, API-side `tools\`, `docs\backend\`). Every change in Phases 2–8 is strictly additive/expand-only so the existing WinForms client (`Aperture\`) keeps running after every phase.

---

## 1. Domain Alignment (Gap Analysis)

Aperture CRM is a **B2C retail CRM** for camera stores (`DESIGN-JUSTIFICATION.md` §2.2–2.3). Enterprise B2B concepts either already map to Aperture entities or are intentionally excluded to respect the CRM/ERP boundary and the professor's "no unjustified field" rule.

### 1.1 Enterprise Concept Map

| Enterprise CRM Concept | Verdict | Aperture Mapping / Justification |
|---|---|---|
| **Account / Company (B2B)** | **Missing — not needed** | Aperture serves walk-in retail B2C buyers where the customer is the contact. Adding an `Accounts` table violates the no-unjustified-field rule (no UC or KPI reads it). (`Companies` in `MasterCrm` is the SaaS tenant store, not a B2B customer account.) |
| **Contact** | **Exists as `Customers`** | Code, name, mobile (`ContactNumber`), email, home `BranchId`, consent fields (`EmailOptIn*`, `EmailOptOutAt`, `UnsubscribeToken`), and store-defined `CustomFields`/`CustomerFieldValues` (UC-02, UC-11). |
| **Lead** | **Exists as `Inquiries`** | Tracks pre-sale customer interest with statuses `Open` → `Waiting for Stock` → `Converted` / `Closed` (UC-03). |
| **Lead Source** | **Exists as `Inquiries.Channel`** | Constrained to `Walk-in`, `Phone`, `Chat`, `Email`. Currently stored and returned, but not yet surfaced in the operational PDF (addressed in Phase 7 / FLD-07). |
| **Deal / Opportunity / Pipeline** | **Exists as `Inquiries` + `Purchases`; gap: `ConvertedReceiptNo`** | An inquiry converts into a sale (`Purchases`, grouped by `ReceiptNo`). **Missing and needed:** `Inquiries.ConvertedReceiptNo` (`nvarchar(20) NULL`) to link a converted inquiry to its receipt (UC-03, FLD-09, Revision task 6.5). Deal amounts, stages, and win probabilities are **not needed** (retail counter sales have no multi-month deal quotes; no UC or KPI reads them). |
| **Owner / Assigned Rep** | **Exists as `CreatedBy`/`CreatedByName` + `RetentionActions.AssignedToUserId`** | Every interaction/purchase records who logged it (`CreatedBy`, `CreatedByName`), retention actions have an explicit assignee (`AssignedToUserId`, `AssignedToName`), and follow-ups support `scope=mine|everyone`. No separate `Customer.OwnerId` is needed: any counter staff serves any walk-in customer across branches (UC-02, UC-08). |
| **Next Follow-Up Date** | **Exists as `FollowUpService` + `RetentionActions.DueDate`** | Computed from `TenantSettings.InquiryFollowUpDays`, `ComplaintTimeLimitDays`, waitlist stock arrival, and `RetentionActions.DueDate` (`GET /tenant/follow-ups`). Computed rules beat a manually maintained column that drifts out of date. |
| **Activity Timeline / Audit Log** | **Exists as `StatusChanges`, `StockCountLogs`, `customers/{id}/history`** | `StatusChanges` logs every inquiry/complaint transition (`FromStatus`, `ToStatus`, `Notes`, `ChangedBy`, `ChangedAt`). `GET /tenant/customers/{id}/history` merges sales, inquiries, waitlist, complaints, feedback, and retention actions. |
| **Cases / Tickets** | **Exists as `Complaints`** | `Priority` (`Low`/`Medium`/`High`), `Status` (`Open`/`In Progress`/`Resolved`), `ComplaintTypeId`, `ReceiptNo`, `ResolvedAt`, `ResolvedBy`, `ResolutionNotes`, and SLA threshold (`TenantSettings.ComplaintTimeLimitDays`). |
| **CSAT / Survey** | **Exists as `Feedback`** | 1–5 `Rating` + `Comment` (UC-03), feeding the Average rating KPI and the `vw_CustomerRisk` rolling low-rating rule (`RatingWindow`, `LowRatingThreshold`). |
| **Health / Churn Score** | **Exists as `vw_CustomerRisk`** | Relative-recency view (`New`, `Active`, `At risk`, `Lost`) with `ExpectedCycleDays`, `CycleSource`, `DaysSinceLast`, `LifetimeValue`, and human-readable `Reasons` (UC-06, UC-07). |
| **Campaigns / Marketing Automation** | **Missing — not needed** | Deliberately excluded (`DESIGN-JUSTIFICATION.md` §2.2). Retention offers are logged individually per at-risk customer inside UC-07 (`EmailTemplates`, `EmailSends`, `GmailConnections`). |
| **Products / Availability** | **Exists as `Products` + `Inventories` (UC-12)** | Customer-facing availability per branch + waitlist. ERP fields (`UnitPrice`, `ReorderLevel`) remain hidden and unused; `Suppliers` was already dropped in Revision Phase 2 (`DATA-01`). **Missing and needed:** `Purchases.SerialNo` (`nvarchar(40) NULL`) for camera bodies/lenses warranty lookup and `Purchases.VoidNote` (`nvarchar(200) NULL`) for void details (UC-04, FLD-06, FLD-08, Revision task 6.4). |
| **Territories / Business Units** | **Exists as `Branches`; gap: management & filtering** | `Branches` table and `BranchId` columns already exist on all core tables. **Missing and needed:** Branch CRUD routes (`UC-08`, `LF-R1`), Premium plan gate (`LF-R2`), user branch assignment (`UC-01`, `LF-R1`), and `branchId` scoping/filtering across lists, dashboard, home, follow-ups, and PDFs (Phase 4). |
| **Multi-Tenant Platform Admin** | **Partial (`Companies`, `CompanyDatabases`, `Plans`); gap: management, BI, isolation** | **Missing and needed:** Master tenant/subscription CRUD (`UC-09`, `LF-R4`, `LF-R6`), Master platform dashboard (`UC-10`, `LF-R5`), encrypted tenant SQL credentials in `MasterCrm` (`LF-R7`, `SEC-06`), Mode B onboarding (`LF-R4`, `LF-R7`), and isolation proof script (`LF-R7`) (Phases 5–6). |

### 1.2 Naming Cleanup & Rename Table

Per Rule 4.2, renaming any database column, JSON field, or route would break the WinForms client (`CrmDtos.cs`). Every external rename is **Recommend only** (for a future major version with coordinated frontend changes). Only internal C# names may be renamed in Phase 8.

| Current Name | Better Name | Where It Shows | Disposition |
|---|---|---|---|
| `Customers.ContactNumber` | `MobileNumber` | DB column, JSON `contactNumber`, `CrmDtos.cs` | **Recommend only** |
| `Customers.CustomerName` / `CustomerCode` | `FullName` / `Code` | DB columns, JSON `customerName`/`customerCode`, `CrmDtos.cs` | **Recommend only** |
| `Customers.Address` | *(remove — unused, FLD-04)* | DB column, JSON `address`, `CrmDtos.cs` | **Contract step** (prepared in Phase 7; waits for frontend) |
| `Purchases` / `GET /tenant/sales` | `Sales` / `SaleLines` | DB table vs route `/tenant/sales` & DTO `PurchaseView` | **Recommend only** |
| `Products.UnitPrice`, `Inventories.ReorderLevel` | *(remove — ERP leftovers)* | DB columns only (not in JSON or UI) | **Recommend only** (contract drop after defense if desired; hidden everywhere today) |
| `CustomerSummary.PurchaseCount` vs `SalesCount` | `LineCount` vs `ReceiptCount` | JSON `purchaseCount`/`salesCount`, `CrmDtos.cs:79,85` | **Recommend only** |
| `Companies` / `CompanyDatabases` | `Tenants` / `TenantDatabases` | Master DB tables, `/companies`, `/company-databases` | **Recommend only** (document mapping to `LAB-REQUIREMENTS.md` `Tenants` in `FRONTEND-HANDOFF.md`) |
| `GET /tenant/customers?search=` | `?q=` only | Query parameter alias on `customers` & `availability` | **Recommend only** (keep `search` alias per Phase 1 rule) |
| `Aperture.api.Services.RiskRow` vs `Aperture.api.Endpoints.Tenant.RiskRow` | `BiRiskEntry` vs `RiskRow` | Internal C# type name collision across two namespaces | **Phase 8 internal rename** |
| Local short lambdas (`f`, `u`, `db`, `n`, `g`, `k`, `o`, `sk`) in endpoint files | Descriptive service methods (`CustomerService`, `SalesService`, etc.) | Internal C# only (`Aperture.api`) | **Phase 8 internal rename** |

---

## 2. Query & Loading Performance Audit

Every SQL statement to MonsterASP costs ~280 ms (Phase 0 measured floor: 277–310 ms). Revision Phase 4 already fixed `bi/summary` (39 → 18 stmts on 3 contexts), `tenant/home` (10 requests → 1), `follow-ups?countsOnly=true` (1 stmt), `customers/picks`, `customers/{id}` (parallel 3 contexts), `users` (1 stmt), response compression, and `PerfIndexes`. Below is what remains (`PERF-20` part, `STR-11` part, and newly audited gaps).

### 2.1 Audit Across All 6 Dimensions

1. **Tracking (`AsNoTracking` missing on read queries):**
   - `BiService.cs:127-286` (`KpisAsync`, `GraphsAsync`, `RiskAsync`, `MostAskedAsync`, `OpenInCategoryAsync`, `PeopleAsync`) — 14 read queries omit `.AsNoTracking()`.
   - `BiEndpoints.cs:128,151` (`InquiryTopicsAsync`, `ReceiptsAsync`) — omit `.AsNoTracking()`.
   - `BiRecords.cs:75,88,104` — name lookup queries omit `.AsNoTracking()`.
   - `ReportEndpoints.cs:38-47, 73-75` — 10 read queries omit `.AsNoTracking()`.
   - `EmailEndpoints.cs:348` (`master.Companies` in `/unsubscribe`) — omits `.AsNoTracking()`.
   - `StockEndpoints.cs:127,153,178,192,217,219` — read checks omit `.AsNoTracking()`.
   - `CustomerEndpoints.cs:176` (`db.Customers.AnyAsync` in `/history`) — omits `.AsNoTracking()`.
2. **Raw EF entities returned instead of DTO projections (and `ReferenceHandler.IgnoreCycles`):**
   - `Program.cs:106-107` sets `ReferenceHandler.IgnoreCycles` because **5 endpoint groups still serialize raw EF Core entities**:
     - `FoundationEndpoints.cs:26,35`: returns `Company` (has `Plan? Plan`) and `CompanyDatabase` (has `Company? Company` → `Plan? Plan`).
     - `StoreListEndpoints.cs:29,43,58,67,81,96,105,125,145`: returns raw `ProductCategory`, `ComplaintType`, `CustomField` entities.
     - `RetentionEndpoints.cs:58,71,86`: returns raw `RetentionActionType` entities.
     - `EmailEndpoints.cs:144,157,171`: returns raw `EmailTemplate` entities.
   - Projecting all 5 to explicit DTO records removes every raw entity from HTTP responses. (`ReferenceHandler.IgnoreCycles` can stay as harmless safety until Phase 9 verifies zero entity returns.)
3. **Sequential round trips & correlated subquery overhead:**
   - `GET /tenant/reports/operational/preview` (`ReportEndpoints.cs:31-49`): **7 sequential SQL statements** (~2.0 s). Can collapse into **2 parallel statements** (1 scalar-subquery SELECT for the 4 counts + 1 grouped `SaleRows` aggregate for count/voided/sum).
   - `GET /tenant/items/{id}` (`StockEndpoints.cs:169-185`): **4 sequential SQL statements** (`Products.Include(Category)`, `OnHandAsync`, `Inquiries.CountAsync`, `StockCountLogs`) (~1.1 s). Can collapse into **1 single projected query** (~280 ms).
   - `GET /tenant/customers/{id}/history` (`CustomerEndpoints.cs:170-188`): up to **6 sequential SQL statements** (`AnyAsync` + 5 table reads, ~1.7 s). Running them on 2–3 parallel contexts (like `DetailAsync`) cuts wall time to ~550 ms.
   - `GET /tenant/risk` (`RiskEndpoints.cs:25-53`): **3 sequential statements** (count + page + store segment counts) plus 2 correlated `RetentionActions` subqueries per row. Running page, count, and segment counts in parallel cuts ~900 ms → ~380 ms.
   - `GET /tenant/reports/bi/preview` (`ReportEndpoints.cs:66-77`): **3 sequential statements** (`atRisk`, `lost`, `actions`, ~850 ms). Collapses to **1 scalar-subquery statement** (~280 ms).
   - `GET /tenant/sales` (`SalesEndpoints.cs:81-89`): **2 sequential statements** (`TotalsAsync` then `PageAsync`, 697 ms warm median). Running both in parallel on 2 contexts (like `GET /tenant/customers`, 471 ms) cuts ~300 ms.
   - `GET /tenant/interactions` (`InteractionEndpoints.cs:203-269`): **2 sequential statements** (`CountAsync` + `ToListAsync` on 3-way `Concat`), plus always reads settings even when `overdueOnly != true`. Parallel count+page cuts ~300 ms.
   - `GET /tenant/bi/graphs/1/records` (`BiRecords.cs:31-52`): pulls **all** `SaleRows` across the entire 12-month window via `.ToListAsync()`, then filters to one month and pages in memory. Filtering `SaleRows` to the target month in SQL eliminates transferring 11 unnecessary months of receipts.
   - `GET /tenant/inquiries`, `/complaints`, `/feedback`, `/retention/actions`, `/availability`: each runs `CountAsync` then `ToListAsync` sequentially (2 round trips, ~600 ms). A shared `ToPagedAsync` helper supporting parallel count+page where justified (or single-round-trip `COUNT(*) OVER()` / dual-context option) cuts list latency by ~250–300 ms.
4. **Unbounded lists:**
   - `GET /tenant/customers/{id}` (`CustomerEndpoints.cs:586-612`): returns full unbounded `Purchases`, `Inquiries`, `Complaints`, and `Feedback` arrays **in addition to** `History` (first 50). Client `CrmDtos.cs` does **not** even bind `Purchases`, though `Check-CustomerPanel.ps1:45` asserts exact equality with the reference API. **Action:** Keep all arrays intact in Phases 2–8 for compatibility; flag trimming redundant arrays under "Needs the frontend first".
   - `GET /tenant/customers/picks` (`CustomerEndpoints.cs:135-143`): intentionally unbounded for offline picker cache (32.2 KB raw / 6.6 KB gzip for 206 customers). Add a soft safety cap (e.g., 5,000 rows) in Phase 2 so pathological tenants cannot OOM.
   - `GET /tenant/items/{id}/history` (`StockEndpoints.cs:188-205`): loads all `StockCountLogs` and all `Purchases` for that product into memory before `.ToPaged(page, size)`. Cap or page via SQL `Concat`/`OrderByDescending`/`Skip`/`Take`.
   - `GET /tenant/interactions/{kind}/{id}/changes` (`InteractionEndpoints.cs:384-393`): unbounded `.ToListAsync()` (add `.Take(200)` safety cap).
   - `GET /tenant/retention/assignees` (`RetentionEndpoints.cs:90-104`): unbounded `.ToListAsync()` (add `.Take(200)` safety cap).
   - `GET /tenant/email/sends` (`EmailEndpoints.cs:324-333`): already bounded (`.Take(50)`).
5. **Missing server-side sorting and filtering:**
   - **Sorting:** Zero of the 10 list endpoints (`customers`, `sales`, `inquiries`, `complaints`, `feedback`, `interactions`, `retention/actions`, `risk`, `users`, `availability`) accept `sortBy`/`sortDir`. All 10 get whitelisted server-side sorting in Phase 2 (`400` with `errors.sortBy` on invalid key; default order preserved identically).
   - **Filtering:** None accept `branchId` (Phase 4). KPI drill-down filters (`customers?segment=New,Active&repeatFrom=&repeatTo=`, `inquiries?from=&to=`, `complaints?from=&to=&sort=openFirst`, `feedback?from=&to=&sort=ratingAsc`, `retention/actions?outcomeFrom=&outcomeTo=`) are missing (Phase 7.1).
6. **Payload sizes (Phase 0 `BASELINE.md`):**
   - All tenant responses are already gzip-compressed (18–43% of uncompressed bytes).
   - Largest payloads: `customers/picks` (32.2 KB → 6.6 KB), `retention/actions` (16.0 KB → 2.9 KB), `bi/summary` (14.4 KB → 5.4 KB), `complaints` (10.8 KB → 2.2 KB), `risk` (10.4 KB → 2.1 KB), `customers/{id}` (8.6 KB → 2.4 KB).
   - No payload is currently bottlenecking WinForms rendering on the wire (all main views < 6 KB gzipped); latency is dominated by SQL round trips, not JSON bytes.

### 2.2 Ranked Performance Findings (by User-Visible Time Saved)

| Rank | Endpoint | Issue | Now (Stmts / Est. Wall) | After (Stmts / Est. Wall) | Est. Time Saved | Phase |
|---:|---|---|---|---|---:|---|
| 1 | `GET /tenant/reports/operational/preview` | 7 sequential SQL queries | 7 seq / ~1,960 ms | 2 parallel / ~450 ms | **~1,500 ms** | Phase 2 |
| 2 | `GET /tenant/customers/{id}/history` | Up to 6 sequential queries + in-memory paging | 6 seq / ~1,680 ms | 5 on 3 contexts / ~560 ms | **~1,120 ms** | Phase 2 |
| 3 | `GET /tenant/items/{id}` | 4 sequential queries + `Include(Category)` | 4 seq / ~1,120 ms | 1 projected query / ~280 ms | **~840 ms** | Phase 2 |
| 4 | `GET /tenant/reports/bi/preview` | 3 sequential queries (`atRisk`, `lost`, `actions`) | 3 seq / ~840 ms | 1 scalar-subquery SELECT / ~280 ms | **~560 ms** | Phase 2 |
| 5 | `GET /tenant/risk` | 3 sequential queries (count, page, segment counts) | 3 seq / ~880 ms | 3 parallel on 2–3 contexts / ~350 ms | **~530 ms** | Phase 2 |
| 6 | `GET /tenant/bi/graphs/1/records` | Pulls all 12 months of `SaleRows`, filters in memory | 2 heavy seq / ~1,000 ms | Month-scoped SQL + parallel / ~500 ms | **~500 ms** | Phase 2 |
| 7 | `GET /tenant/sales` | Sequential `TotalsAsync` then `PageAsync` | 2 seq / 697 ms med | 2 parallel contexts / ~380 ms | **~320 ms** | Phase 2 |
| 8 | `GET /tenant/interactions` | Sequential `CountAsync` + `ToListAsync` on 3-way `Concat` | 2 seq / ~650 ms | 2 parallel contexts / ~360 ms | **~290 ms** | Phase 2 |
| 9 | `GET /tenant/items/{id}/history` | 3 sequential queries, unbounded `Purchases` & `StockCountLogs` | 3 seq / ~840 ms | SQL `Concat` + paged (2 parallel) / ~350 ms | **~490 ms** | Phase 2 |
| 10 | `BiService` / `BiRecords` / `StoreList` / `Retention` / `Email` | Missing `.AsNoTracking()` + raw EF entity returns | Change-tracker overhead | `.AsNoTracking()` + DTO projections | ~10–50 ms + hygiene | Phase 2 |

---

## 3. Codebase Cleanup & Dead Code Audit

### 3.1 Routes Without a WinForms Client Caller (7 of 89 from `BASELINE.md`)

| Route | Caller Today | Verdict | Reason |
|---|---|---|---|
| `GET /auth/me` | `Aperture.api.http:70` | **Keep** | Standard token introspection route; useful for Super Admin / manual testing. |
| `POST /companies` | `Aperture.api.http:224` | **Keep & Harden (Phase 5)** | Replace raw `Company` entity binding with validated input DTO; return DTO. |
| `POST /company-databases` | `Aperture.api.http:233` | **Keep & Harden (Phase 5)** | Replace raw `CompanyDatabase` entity binding with validated input DTO; return DTO. |
| `GET /unsubscribe` | Customer email link; `Check-Email.ps1` | **Keep** | Public RA 10173 email opt-out endpoint (not called by WinForms). |
| `POST /unsubscribe` | Mail client one-click header | **Keep** | Public RFC 8058 handler sharing `Unsubscribe` delegate. |
| `GET /tenant/complaints` | `Check-Home.ps1`, `Measure-Api.ps1` | **Keep & Extend (Phases 2, 4, 7)** | Target of Phase 7.1 Complaint resolution KPI tile drill-down. |
| `GET /tenant/feedback` | None yet | **Keep & Extend (Phases 2, 4, 7)** | Target of Phase 7.1 Average rating KPI tile drill-down. |

**Dead routes to delete:** 0. (Revision Phase 3 `STR-07`/`STR-12` already deleted `WeatherForecastController`, `/diag/chart-check`, `/tenant/purchases`, `/tenant/products`, and `/products/{id}/waiting`.)

### 3.2 Duplicated Logic to Consolidate

1. **Field validation error helper (`Field(...)`):** Duplicated 5 times as private static methods in `SettingsEndpoints.cs:52`, `UserEndpoints.cs:106`, `StockEndpoints.cs:235`, `RetentionEndpoints.cs`, `EmailEndpoints.cs`, plus inline `Results.Problem(..., extensions: ["field"])` in `SalesEndpoints.cs:110`, `InteractionEndpoints.cs:113`, `AuthEndpoints.cs:111`.
   - **Consolidation (Phases 2 & 7):** Add shared `TenantApi.FieldError(string field, string message, int status = 400)` and `TenantApi.ValidationErrors(Dictionary<string, string[]> errors, string? detail = null, int status = 400)` returning ProblemDetails with BOTH `detail`, `errors: { "<key>": ["..."] }`, and single-field `field` (for backwards compatibility with existing client `ApiException.Field`).
2. **List query parsing & sorting:** Every list endpoint manually calls `Clean(q)`, clamps `page`/`size`, and hardcodes `OrderBy`.
   - **Consolidation (Phase 2):** Add `ListQuery` and whitelisted `ApplySort<T>(...)` in `TenantApi.cs` (and `SortErrors` returning 400 with `errors.sortBy`).
3. **Date range parsing (`Period`):** Duplicated between `BiEndpoints.Period` and `ReportEndpoints` (4 routes).
   - **Consolidation (Phase 8):** Shared `TenantApi.DateRange(from, to, defaultDaysOrMonths)`.
4. **Mobile normalization / digit matching:** Duplicated in `CustomerEndpoints.MobileKey`, `RiskEndpoints.cs:36` (raw `Contains`), `StockEndpoints.cs:93` (raw `Contains`).
   - **Consolidation (Phase 7 / task 6.1):** Shared `MobileNumber.Normalize(string?)` / `MobileNumber.DigitsOnly(string?)` in `Aperture.api\Services\MobileNumber.cs`.
5. **Temporary password generator:** Private in `UserEndpoints.cs:110`; needed again by Phase 6 onboarding (`POST /master/tenants`).
   - **Consolidation (Phase 6):** Move to `Aperture.api\Auth\PasswordGenerator.cs` (or `UsernameRules.cs`).

### 3.3 Endpoint Files Doing Data Work That Belongs in Services (`STR-11`)

Per Decision 5 of `REVISION-PLAN.md`, minimal APIs stay and services go behind them. `BiService`, `HomeService`, and `FollowUpService` already follow this pattern. In **Phase 8** (with `Compare-Get.ps1` proving byte-for-byte identical outputs), extract query/command logic out of the heaviest endpoint files into `Aperture.api\Services\`:

| Endpoint File | Lines | Extract To | What Moves |
|---|---:|---|---|
| `CustomerEndpoints.cs` | 667 | `Services\CustomerService.cs` | List query, detail composition, history assembly, save/consent/field validation |
| `SalesEndpoints.cs` | 421 | `Services\SalesService.cs` | `SaleRows`, `TotalsAsync`, `PageAsync`, `MonthSalesAsync`, `DetailAsync`, `SaveSaleAsync`, void transaction |
| `InteractionEndpoints.cs` | 398 | `Services\InteractionService.cs` | Combined `interactions` union query, save/status transition logic, `RecordChangeAsync` |
| `StockEndpoints.cs` | 242 | `Services\StockService.cs` | Availability query, item detail, stock history, stock count & item creation |
| `RetentionEndpoints.cs` | 209 | `Services\RetentionService.cs` | Action list/views, action creation & outcome recording |
| *(New in Phases 4–6)* | — | `Services\BranchService.cs`, `Services\MasterTenantService.cs`, `Services\MasterDashboardService.cs`, `Services\OnboardingService.cs` | Built service-first from day one |

### 3.4 Mass Assignment in `FoundationEndpoints.cs`

- `POST /companies` (`FoundationEndpoints.cs:22`) binds `Aperture.domain.entities.Company` directly from JSON and adds it to `MasterCrmDbContext` without validating `CompanyCode`, `PlanCode`, `Status`, or dates, and returns the EF entity.
- `POST /company-databases` (`FoundationEndpoints.cs:30`) binds `CompanyDatabase` directly without checking that `CompanyId` exists or validating `ServerName`/`DatabaseName`, and returns the EF entity.
- **Fix (Phase 5):** Replace both bindings with small validated input DTOs (`CompanyCreateRequest`, `CompanyDatabaseCreateRequest`) and return `CompanyView` / `CompanyDatabaseView` DTOs. Keep both paths (`POST /companies`, `POST /company-databases`) for compatibility.

### 3.5 Folder & Namespace Proposal (Proposal Only)

Currently four folders use lowercase names that diverge from .NET PascalCase conventions:
- `Aperture.domain\entities\` (`Aperture.domain.entities`) → proposed `Aperture.domain\Entities\` (`Aperture.Domain.Entities`)
- `Aperture.infrastructure\data\` (`Aperture.infrastructure.data`) → proposed `Aperture.infrastructure\Data\` (`Aperture.Infrastructure.Data`)
- `Aperture.infrastructure\services\` (`Aperture.infrastructure.services`) → proposed `Aperture.infrastructure\Services\` (`Aperture.Infrastructure.Services`)
- `Aperture.infrastructure\identity\` (`Aperture.infrastructure.identity`) → proposed `Aperture.infrastructure\Identity\` (`Aperture.Infrastructure.Identity`)

**Disposition: Proposal only — do NOT apply now.** All 20+ EF Core migrations and both `ModelSnapshot` files reference the lowercase namespaces in generated code. Renaming them requires rewriting migration designers or resetting migration history with zero runtime benefit and high risk.

---

## 4. Frontend Handoff Contract (For Claude Opus 5.5)

### 4.1 Global Query, Pagination & Error Contract

- **Pagination parameters:** `page` (1-based, default `1`), `size` (default `25`, max `100`; pickers use `8`). **No `pageSize` alias.**
- **Search parameter:** `q` on all lists (`search` alias preserved on `/tenant/customers` and `/tenant/availability`).
- **Sorting parameters (Added — safe, Phase 2):** `sortBy` (whitelisted per endpoint, camelCase) and `sortDir` (`asc` or `desc`; default depends on list). Unknown `sortBy` or `sortDir` returns HTTP `400` ProblemDetails with `detail` and `errors: { "sortBy": ["..."] }`.
- **Branch parameter (Added — safe, Phase 4):** `branchId` (optional `int`). Admin Client: omit for all branches, pass id to filter. Manager/Staff: omit or pass own branch id; passing another branch id returns `403`.
- **Date range parameters (Added — safe, Phases 2 & 7):** `from` and `to` (`yyyy-MM-dd`, inclusive dates).
- **List response envelope:** `{ "items": [ ... ], "total": 0 }` (unchanged everywhere; `/sales` keeps `totalAmount`, `/risk` keeps `counts`).
- **Error response envelope:** RFC 7807 `ProblemDetails` with `detail` always present. Field-level validation adds `errors: { "fieldKey": ["message"] }` beside `detail` (and keeps single `field` for existing single-field callers).

### 4.2 Sort Whitelists per List Endpoint (Phase 2)

| Endpoint | Default Sort (Unchanged) | Allowed `sortBy` Keys |
|---|---|---|
| `GET /tenant/customers` | `name` asc | `name`, `code`, `lifetimeValue`, `lastPurchaseDate`, `salesCount`, `createdAt` |
| `GET /tenant/sales` | `saleDate` desc (`purchaseId` desc) | `saleDate`, `receiptNo`, `customerName`, `total`, `paymentMethod`, `status` |
| `GET /tenant/inquiries` | `createdAt` desc | `createdAt`, `customerName`, `status`, `channel`, `subject` |
| `GET /tenant/complaints` | `createdAt` desc | `createdAt`, `customerName`, `priority`, `status`, `resolvedAt`, `openFirst` (Phase 7.1 alias: `sort=openFirst` also accepted) |
| `GET /tenant/feedback` | `createdAt` desc | `createdAt`, `customerName`, `rating` (Phase 7.1 alias: `sort=ratingAsc` also accepted) |
| `GET /tenant/interactions` | `createdAt` desc | `createdAt`, `customerName`, `kind`, `status`, `priority`, `rating` |
| `GET /tenant/retention/actions` | `createdAt` desc | `createdAt`, `dueDate`, `customerName`, `status`, `outcomeAt` |
| `GET /tenant/risk` | `lifetimeValue` desc, `customerName` asc | `lifetimeValue`, `daysSinceLast`, `customerName`, `lastSaleAt`, `segment` |
| `GET /tenant/users` | `fullName` asc | `fullName`, `username`, `role`, `branchId`, `lastSignInAt`, `isActive` |
| `GET /tenant/availability` | `productName` asc | `productName`, `productCode`, `quantityOnHand`, `availability`, `waitingCustomers` |

### 4.3 Core CRM View Contracts (Current vs After Backend Phases)

#### A. Dashboard — `GET /tenant/home`
- **Query:** `?branchId={int?}` *(Added, Phase 4)*
- **C# DTOs:**
```csharp
public sealed record HomeNumbers(
    decimal SalesThisMonth, decimal SalesLastMonth,
    int NewThisMonth, int NewLastMonth,
    int OpenComplaints, int WaitingForStock,
    DateTime? CompareFrom = null, DateTime? CompareTo = null); // Added (Phase 3/7, safe; MTD comparison window)

public sealed record HomeResponse(
    HomeNumbers? Numbers,
    FollowUpPage? Needs,
    SalePage? TodaySales,
    FollowUpSummary Counts,
    int? BranchId = null,          // Added (Phase 4, safe): active branch filter or null for all
    string? BranchName = null);    // Added (Phase 4, safe): "All branches" or branch name
```
- **JSON (after Phases 2–7, masked):**
```json
{
  "numbers": { "salesThisMonth": 84500.00, "salesLastMonth": 72100.00, "newThisMonth": 4, "newLastMonth": 6, "openComplaints": 5, "waitingForStock": 3, "compareFrom": "2026-11-01", "compareTo": "2026-11-11" },
  "needs": { "scope": "everyone", "total": 14, "overdueComplaints": 5, "complaints": [], "readyToCall": [], "inquiries": [], "retention": [] },
  "todaySales": { "items": [], "total": 2, "totalAmount": 12400.00 },
  "counts": { "scope": "everyone", "total": 14, "overdueComplaints": 5 },
  "branchId": null,
  "branchName": "All branches"
}
```
- **Field status:** All existing fields unchanged. `numbers.compareFrom`, `numbers.compareTo`, `branchId`, `branchName`: **Added (safe)**.

#### B. Dashboard — `GET /tenant/bi/summary`
- **Query:** `?from={yyyy-MM-dd}&to={yyyy-MM-dd}&branchId={int?}` *(branchId Added, Phase 4)*
- **C# DTOs:**
```csharp
public sealed record Kpi(
    string Name, string Unit, decimal? Value, decimal? Previous,
    int? Numerator, int? Denominator, int? PreviousNumerator, int? PreviousDenominator,
    bool AsOfToday, string Definition,
    int? PreviousBase = null,   // Added (Phase 7.2, safe): previous denominator/base count
    bool ChangeShown = true);   // Added (Phase 7.2, safe): false when previousBase < 30 (Previous stays null or client hides arrow)

public sealed record BiSummary(
    string Store, DateTime From, DateTime To, DateTime PreviousFrom, DateTime PreviousTo,
    IReadOnlyList<Kpi> Kpis, BiGraphs Graphs,
    int? BranchId = null,       // Added (Phase 4, safe)
    string? BranchName = null); // Added (Phase 4, safe)
```
- **JSON delta (Phase 4 & 7.2):**
  - Existing fields: `store`, `from`, `to`, `previousFrom`, `previousTo`, `kpis[]`, `graphs` (exact 6 graphs: `returningVsNew`, `inquiryTopics`, `complaintTypes`, `retentionOutcomes`, `resolutionSpeed`, `complaintTimeLimitDays`, `valueAtRisk`, `valuePoints`, `titles`, `notes`).
  - **Added (safe):** `branchId`, `branchName` on `BiSummary`; `previousBase` (`int?`) and `changeShown` (`bool`) on each `Kpi`.
  - **Named number change (Phase 7.2):** `Repeat customer rate` uses Decision 10 (per-period definition); `Retention success` is per-period; when `previousBase < 30`, `changeShown = false` and `previous = null` (so older clients also hide the misleading arrow while newer clients render `"n = 19"`).

#### C. Dashboard Drill-Down — `GET /tenant/bi/graphs/{n:int}/records`
- **Query:** `?key={string}&from={yyyy-MM-dd}&to={yyyy-MM-dd}&page=1&size=25&branchId={int?}` *(branchId Added, Phase 4)*
- **C# DTO:** `BiRecordsPage(int Graph, string Key, string Label, string Kind, string SourceText, int Total, IReadOnlyList<BiRecord> Items, int? BranchId = null, string? BranchName = null)`
- **Field status:** `branchId`, `branchName`: **Added (safe)**. All existing fields unchanged.

#### D. Contacts List — `GET /tenant/customers`
- **Query:** `?q=&search=&segment=&status=&includeInactive=&addedFrom=&addedTo=&detailsMissing=&page=1&size=25` + **Added:** `&sortBy=&sortDir=` (Phase 2), `&branchId=` (Phase 4), `&repeatFrom=&repeatTo=` (Phase 7.1; `segment` also accepts comma-separated values e.g. `New,Active`).
- **C# DTO:**
```csharp
public sealed record CustomerSummary(
    int CustomerId, string CustomerCode, string CustomerName, string? ContactNumber, string? EmailAddress,
    bool IsActive, int PurchaseCount, decimal LifetimeValue, DateTime? LastPurchaseDate, string? Segment,
    string Status, int SalesCount,
    int BranchId = 1,             // Added (Phase 4, safe): customer's home branch
    string? BranchName = null);   // Added (Phase 4, safe)
```
- **JSON (one item, masked):**
```json
{
  "customerId": 1, "customerCode": "CUST-0001", "customerName": "Sample Customer",
  "contactNumber": "09175550142", "emailAddress": "sample@example.com", "isActive": true,
  "purchaseCount": 5, "lifetimeValue": 48500.00, "lastPurchaseDate": "2026-11-15T00:00:00",
  "segment": "Active", "status": "Customer", "salesCount": 3,
  "branchId": 1, "branchName": "Main Branch"
}
```
- **Field status:** `branchId`, `branchName` **Added (safe)**; `segment` nullable annotation fixed (resolves baseline `CS8604`). Note: `lifetimeValue` and `segment` are always store-wide regardless of `branchId`.

#### E. Leads List — `GET /tenant/inquiries`
- **Query:** `?q=&customerId=&status=&page=1&size=25` + **Added:** `&sortBy=&sortDir=` (Phase 2), `&branchId=` (Phase 4), `&from=&to=` (Phase 7.1).
- **C# DTO:**
```csharp
public sealed record InquiryView(
    int InquiryId, int CustomerId, string CustomerName, int? CategoryId, string? CategoryName,
    int? ProductId, string? ProductName, string Subject, string Channel, string Status,
    DateTime CreatedAt, string CreatedByName, string? WaitlistStatus,
    int BranchId = 1,                    // Added (Phase 4, safe)
    string? BranchName = null,           // Added (Phase 4, safe)
    string? ConvertedReceiptNo = null);  // Added (Phase 7 / FLD-09, safe)
```

#### F. Pipeline / Kanban View (Optional) — `GET /tenant/inquiries/board`
- **Status:** **Optional** (added in Phase 4 or 7 if approved; Claude decides on the frontend whether a board screen uses it; does not affect existing list screens).
- **Policy:** `TenantUser`. **Query:** `?branchId={int?}&from={yyyy-MM-dd}&to={yyyy-MM-dd}&q=&limit=15` (`limit` clamped 1–50 per column).
- **C# DTOs:**
```csharp
public sealed record InquiryBoardCard(
    int InquiryId, int CustomerId, string CustomerName, string Subject, string Channel,
    string? CategoryName, string? ProductName, DateTime CreatedAt, string CreatedByName,
    int BranchId, string? ConvertedReceiptNo);

public sealed record InquiryBoardColumn(string Status, int Total, IReadOnlyList<InquiryBoardCard> Items);

public sealed record InquiryBoardResponse(
    int? BranchId, DateTime? From, DateTime? To, int Total,
    IReadOnlyList<InquiryBoardColumn> Columns); // Ordered: Open, Waiting for Stock, Converted, Closed
```

#### G. Record Detail — `GET /tenant/customers/{id}` and `/history`
- **`GET /tenant/customers/{id}`:**
  - Keeps all existing fields (`customerId`, `customerCode`, `customerName`, `contactNumber`, `emailAddress`, `address`, `isActive`, `createdAt`, `branchId`, `emailOptIn*`, `emailOptOutAt`, `purchaseCount`, `salesCount`, `firstSaleDate`, `openComplaints`, `status`, `lifetimeValue`, `lastPurchaseDate`, `segment`, `riskReasons`, `missingRequired`, `fieldValues`, `inquiries`, `complaints`, `feedback`, `purchases`, `pendingActionId`, `history`).
  - **Added (safe, Phase 4):** `branchName` (`string`), `branchSales` (`List<BranchSpendSummary>` optional breakdown showing lifetime value is store-wide across branches, e.g., `[{ "branchId": 1, "branchName": "Main Branch", "salesCount": 2, "amount": 32000.00 }]`).
  - **Needs the frontend first (deferred):** removing redundant `address` and `purchases` (and optionally `inquiries`/`complaints`/`feedback` once client relies only on `history`).
- **`GET /tenant/customers/{id}/history`:**
  - Query: `?kind=&q=&page=1&size=25` + **Added (Phase 4):** `&branchId={int?}` (optional; default null = store-wide history).
  - C# DTO `HistoryEntry`: existing fields unchanged + **Added (safe, Phase 4):** `int? BranchId = null, string? BranchName = null`.

#### H. Sales Detail & List — `GET /tenant/sales` & `GET /tenant/sales/{receiptNo}`
- `SaleSummary`: existing fields + **Added (safe, Phase 4):** `int BranchId = 1, string? BranchName = null`.
- `SaleLineSave` / `SaleLineView`: existing fields + **Added (safe, Phase 7 / task 6.4):** `string? SerialNo = null`.
- `VoidRequest` / `SaleDetail`: existing fields + **Added (safe, Phase 7 / task 6.4):** `string? VoidNote = null`.

#### I. New Final Lab Routes (Phases 4, 5, 6)

1. **Branches (Phase 4 — `UC-08`, `LF-R1`, `LF-R2`):**
   - `GET /tenant/branches?q=&includeInactive=false&page=1&size=25` (`TenantUser`; `includeInactive=true` honored for `AdminClient` only) → `Paged<BranchView>`
   - `POST /tenant/branches` (`AdminClient` + `IsPremium`, else `403`) → `201 Created` `BranchView`
   - `PUT /tenant/branches/{id:int}` (`AdminClient` + `IsPremium`, else `403`) → `200 OK` `BranchView`
   ```csharp
   public sealed record BranchSave(string BranchName, string? Address, bool IsActive = true);
   public sealed record BranchView(int BranchId, string BranchName, string? Address, bool IsActive, int UserCount, bool IsMain);
   ```
   - **Users update (Phase 4):**
     - `UserCreate(string? Username, string? FullName, string? Role, int? BranchId = null)` (**Added, defaults to 1**).
     - `PUT /tenant/users/{id}` (`AdminClient`) with `UserUpdate(string? FullName, string? Role, int? BranchId)` (**Added**).
     - `UserView`: existing fields + **Added (safe):** `string? BranchName = null`.

2. **Master Tenants & Subscriptions (Phase 5 — `UC-09`, `LF-R4`, `LF-R6`):** All require `Policies.SuperAdmin` (`403` for any tenant user).
   - `GET /master/plans` → `List<PlanView>`
   - `GET /master/tenants?q=&plan=&status=&expiringWithinDays=&sortBy=&sortDir=&page=1&size=25` → `Paged<TenantSummary>`
   - `GET /master/tenants/{id:int}` → `TenantDetail`
   - `PUT /master/tenants/{id:int}/plan` (`TenantPlanChange(string PlanCode)`) → `TenantDetail`
   - `PUT /master/tenants/{id:int}/subscription` (`TenantSubscriptionChange(DateTime SubscriptionStart, DateTime SubscriptionEnd)`) → `TenantDetail`
   - `POST /master/tenants/{id:int}/suspend` → `TenantDetail`
   - `POST /master/tenants/{id:int}/reactivate` → `TenantDetail`
   ```csharp
   public sealed record PlanView(string PlanCode, string PlanName, decimal MonthlyFee);
   public sealed record TenantSummary(
       int CompanyId, string CompanyCode, string CompanyName, string PlanCode, string PlanName, decimal MonthlyFee,
       string Status, bool IsActive, DateTime SubscriptionStart, DateTime SubscriptionEnd,
       int DaysRemaining, bool IsExpired, bool IsExpiringSoon, int UserCount, DateTime CreatedAt);
   public sealed record TenantDatabaseView(
       int CompanyDatabaseId, int CompanyId, string ServerName, string DatabaseName,
       bool IsActive, string CredentialKey, bool HasEncryptedCredentials, string? SqlUserId);
   public sealed record TenantDetail(
       TenantSummary Tenant, TenantDatabaseView? Database, int ActiveUsers, int DisabledUsers);
   ```

3. **Master Dashboard (Phase 5 — `UC-10`, `LF-R5`):** `SuperAdmin` only; reads `MasterCrm` only (zero tenant DB connections).
   - `GET /master/dashboard` → `MasterDashboard`
   ```csharp
   public sealed record PlanBreakdown(string PlanCode, string PlanName, decimal MonthlyFee, int TenantCount, int ActiveCount, decimal MonthlyRevenue);
   public sealed record MonthlyRevenuePoint(string Month, decimal Revenue, int ActiveTenants);
   public sealed record MasterDashboard(
       DateTime AsOf, int TotalTenants, int ActiveTenants, int ExpiringWithin30Days, int ExpiredOrSuspended,
       decimal MonthlySubscriptionRevenue,
       IReadOnlyList<PlanBreakdown> ByPlan,
       IReadOnlyList<MonthlyRevenuePoint> RevenueLast12Months);
   ```

4. **One-Step Tenant Onboarding (Phase 6 — `UC-09`, `LF-R4`, `LF-R7` — Mode B Register):** `SuperAdmin` only.
   - `POST /master/tenants` → `201 Created` `TenantOnboarded`
   ```csharp
   public sealed record TenantOnboardRequest(
       string CompanyCode, string CompanyName, string PlanCode,
       DateTime SubscriptionStart, DateTime SubscriptionEnd,
       string AdminFullName, string AdminUsername,
       string ServerName, string DatabaseName, string SqlUserId, string SqlPassword);

   public sealed record TenantOnboarded(
       TenantDetail Tenant,
       string AdminUserId, string AdminUsername, string AdminFullName,
       string TemporaryPassword); // Returned once; never logged; MustChangePassword = true
   ```

---

## 5. Final Lab Backend Design (LF-R1 to LF-R7)

### 5.1 Branching & Plan Gating (LF-R1, LF-R2, LF-R3)

- **Premium gate:** Add `AppClaims.IsPremium(this ClaimsPrincipal u) => u.GetPlan() == PlanCodes.Premium;`.
- **Plan enforcement matrix:**
  - `BASIC`: Operational routes (`customers`, `sales`, `interactions`, `inquiries`, `complaints`, `feedback`, `availability`, `items`, `stock-count`, `follow-ups`, `home`, `settings`, `categories`, `complaint-types`, `custom-fields`, `users`, `reports/operational`, `sync`, `GET /tenant/branches`).
  - `STANDARD`: Basic + `bi/*`, `risk`, `retention/*`, `email/*`, `reports/bi*`.
  - `PREMIUM`: Standard + `POST/PUT /tenant/branches` (for `AdminClient`).
- **Branch management rules:**
  - `BranchName` required, trimmed, max 80 chars, unique (case-insensitive) within the store (`409` on duplicate).
  - Main Branch (`BranchId == 1`) cannot be deactivated (`400` ProblemDetails).
  - Assigning a user to a branch (`POST /tenant/users`, `PUT /tenant/users/{id}`) validates the branch exists and `IsActive == true`; defaults to `1` if omitted.
  - Zero schema changes (`Branches` and `BranchId` columns already exist).
- **Branch scoping rule (Decision for user approval):**
  - **Admin Client:** sees all branches by default (`branchId = null`); may pass `?branchId=X` to filter to branch `X` (must be a valid branch id, else `400`).
  - **Manager & Staff:** restricted to their own `u.GetBranchId()` on all branch-scoped lists, dashboard, home, follow-ups, and reports. Passing another branch's `branchId` returns **`403 Forbidden`**.
  - **Store-wide lookups (never branch-restricted):** `GET /tenant/customers/picks`, `GET /tenant/customers/by-mobile/{n}`, `GET /tenant/customers/{id}`, and customer picker queries (`?scope=all` or mobile lookup) stay store-wide so any branch can serve any customer without creating duplicates.
- **How each KPI and Graph behaves under `?branchId=X` (Store-Wide Invariant):**
  - **Never changes with branch filter:** a customer's `LifetimeValue` (all non-voided purchases store-wide) and `vw_CustomerRisk` segment/recency (computed store-wide across all purchases/complaints/ratings).
  - **7 KPIs under `?branchId=X`:**
    1. *Active customers:* Customers whose `Customers.BranchId == X` (home branch) AND store-wide segment is `New` or `Active` today.
    2. *Repeat customer rate:* Among customers who made a recorded receipt at branch `X` in the period, share who have ≥2 store-wide receipts up to period end (Decision 10).
    3. *Inquiry conversion:* Inquiries with `Inquiries.BranchId == X` created in period that are `Converted` ÷ total inquiries at branch `X`.
    4. *Complaint resolution:* Complaints with `Complaints.BranchId == X` created in period that are `Resolved` ÷ total complaints at branch `X`.
    5. *Average rating:* Average `Feedback.Rating` where `Feedback.BranchId == X` in period.
    6. *At-risk customers:* Customers whose `Customers.BranchId == X` AND store-wide segment is `At risk` today.
    7. *Retention success:* `RetentionActions` with `BranchId == X` given an outcome in period: `Retained` ÷ total outcomes.
  - **6 Graphs under `?branchId=X`:**
    1. *Returning vs New receipts:* Receipts where `Purchases.BranchId == X`; "new" vs "returning" still checks whether it was the customer's first-ever store-wide receipt.
    2. *Inquiry topics:* `Inquiries.BranchId == X`.
    3. *Complaint types:* `Complaints.BranchId == X`.
    4. *Retention outcomes:* `RetentionActions.BranchId == X`.
    5. *Complaint resolution speed:* Resolved `Complaints.BranchId == X`.
    6. *Value at risk (scatter & bands):* Customers whose `Customers.BranchId == X` and store-wide segment is `At risk` or `Lost`; each dot's `LifetimeValue` and `DaysSinceLast` remain **store-wide** (acceptance criterion: same customer LTV under every filter).
  - **PDF Reports (`operational`, `bi`):** Accept optional `?branchId=X` (enforcing same role scope). Subtitle/header prints the branch name (e.g., `Main Branch` or `All branches`).

### 5.2 Master Panel, Subscriptions & Master BI (LF-R4, LF-R5, LF-R6)

- **Suspended / expired tenant enforcement on `/tenant/*` (Decision for user approval):**
  - Today, `AuthEndpoints.cs:83-85` blocks sign-in for inactive, suspended, or expired stores, but an already-issued JWT keeps working until expiration.
  - **Recommended design:** Add a lightweight endpoint filter on the `/tenant` route group that checks `TenantStatusCache` (reads `Companies.IsActive`, `Status`, `SubscriptionEnd` from `MasterCrm`, cached per `companyId` in `IMemoryCache` for **60 seconds**). On suspend, reactivate, or subscription update, immediately evict both `tenantstatus:{companyId}` and `tenantdb:{companyId}`. If inactive/suspended/expired, return **`401 Unauthorized`** with the exact sign-in detail (`"This store's subscription has ended. Ask your administrator."`).
- **Master Dashboard (`GET /master/dashboard`):**
  - Opens `MasterCrmDbContext` only; never injects `ITenantDbContextFactory`.
  - Uses `StoreClock.Today` for expiry boundaries (`ExpiringWithin30Days`: `IsActive && Status == "Active" && SubscriptionEnd >= today && SubscriptionEnd <= today.AddDays(30)`).
  - `MonthlySubscriptionRevenue` = sum of `Plans.MonthlyFee` across currently active, non-expired companies (`IsActive && Status == "Active" && SubscriptionEnd >= today`).
  - `RevenueLast12Months` = for each of the last 12 calendar months `m`, sum `Plans.MonthlyFee` of companies active during month `m` (`SubscriptionStart <= monthEnd && SubscriptionEnd >= monthStart && IsActive && Status == "Active"`).

### 5.3 Tenant Credentials in Master, Mode B Onboarding & Isolation (LF-R7, SEC-06, SEC-07)

- **Master migration `TenantCredentialsInMaster` (expand-only):**
  - Adds `CompanyDatabases.SqlUserId nvarchar(128) NULL` and `CompanyDatabases.SqlPasswordEnc nvarchar(512) NULL`.
  - `TenantDatabaseInfo` carries `SqlUserId` and `SqlPasswordEnc`.
  - `TenantDbContextFactory` reads `SqlUserId` + `SecretProtector.Unprotect(SqlPasswordEnc)` first; if null/empty, falls back to `TenantCredentials:{CredentialKey}:UserId/Password` so the user's Visual Studio runs keep working before running the secret-migration script.
  - **Defense note:** `LAB-REQUIREMENTS.md` names `Tenants.TenantSqlUser`/`TenantSqlPassword` with SQL `ENCRYPTBYKEY`; Aperture uses `Companies`/`CompanyDatabases` with `SecretProtector` (AES-256-GCM, Revision Decision 12) so key management stays portable on MonsterASP shared hosting.
- **Secret migration script (`tools\Move-SecretsToUserSecrets.ps1` — run by the user):**
  - Generates 32-byte base64 `Secrets:MasterKey` in `dotnet user-secrets` if absent.
  - Copies `ConnectionStrings:*`, `Jwt:Key`, `Reports:OwnerPassword` into `dotnet user-secrets`.
  - Runs `dotnet run --project Aperture.api -- protect-tenant-credentials` to encrypt and store A/B/C tenant SQL logins in `MasterCrm.dbo.CompanyDatabases`.
  - Blanks secrets in `appsettings.json` and prints key names only.
  - Updates `tools\Invoke-AppSql.ps1` and `tools\Update-AllDatabases.ps1` to fall back to `dotnet user-secrets list` when `appsettings.json` entries are blank.
- **SEC-07 (TLS):** Probe `TrustServerCertificate=False` against MonsterASP in Phase 6; if the hosting certificate fails chain validation, retain `True` and document the exact error in `docs\backend\phase-6\README.md`.
- **Mode B Onboarding (`POST /master/tenants`):**
  - Chosen because Phase 0 probe returned `DbCreator=0, SecurityAdmin=0, CreateAnyDb=0, AlterAnyLogin=0` on MonsterASP.
  - Steps (all-or-nothing from caller's view):
    1. Validate company code uniqueness, plan code, date range (`end >= start`), admin username uniqueness across all stores, and required DB connection fields.
    2. Test SQL connection to `ServerName`/`DatabaseName` with `SqlUserId`/`SqlPassword` (`SELECT 1`). Return `400` with `errors.database` if unreachable or login fails.
    3. Apply all pending `TenantCrmDbContext` migrations to the new database (`Database.MigrateAsync()`), and ensure default seed rows exist (Branch 1 "Main Branch", `TenantSettings`, 7 `RetentionActionTypes` incl. `EMAIL_OFFER`, default `EmailTemplate`).
    4. Encrypt `SqlPassword` with `SecretProtector`.
    5. Insert `Company` + `CompanyDatabase` in `MasterCrm` and create first `ApplicationUser` (`AdminClient`, `BranchId = 1`, `MustChangePassword = true`, generated temporary password).
    6. **Failure rollback:** If step 4 or 5 fails after partial master writes, delete any newly inserted `ApplicationUser`, `CompanyDatabase`, and `Company` rows in a compensating block. **Never drop any database automatically.**
    7. Return `201 Created` with `TenantOnboarded` (temporary password returned once, never logged).
- **Isolation proof (`tools\checks\Check-Isolation.ps1`):**
  - Resolves Tenant A's SQL login (from master encrypted creds or fallback config, never printed), connects directly via `sqlcmd`/SqlClient, and verifies:
    - `SELECT TOP (1) * FROM TenantB_Aperture.dbo.Customers;` → SQL Error **916**
    - `SELECT TOP (1) * FROM MasterCrm.dbo.Companies;` → SQL Error **916** or **229**

---

## 6. Adjusted Phase Schedule (Phases 2 to 9)

| Phase | Scope / Key Changes | Primary Files | Compatibility | Done-When |
|---|---|---|---|---|
| **Phase 2** | `ListQuery` + whitelisted `sortBy`/`sortDir` on 10 lists; `.AsNoTracking()` across reads; DTO projections for StoreList/Retention/Email; parallelized `operational/preview`, `bi/preview`, `items/{id}`, `risk`, `sales`, `interactions`, `customers/{id}/history`, `items/{id}/history`, `bi/graphs/1/records`; safety caps on unbounded reads. | `TenantApi.cs`, `CustomerEndpoints.cs`, `SalesEndpoints.cs`, `InteractionEndpoints.cs`, `StockEndpoints.cs`, `RiskEndpoints.cs`, `RetentionEndpoints.cs`, `ReportEndpoints.cs`, `StoreListEndpoints.cs`, `EmailEndpoints.cs`, `UserEndpoints.cs`, `BiEndpoints.cs`, `BiRecords.cs`, `BiService.cs`, `tools\checks\Check-ListQuery.ps1` | **Additive** | Safe stop passes; 0 V-numbers diffs; `Check-ListQuery.ps1` passes all 10 lists; `phase-2\timings.md` shows no endpoint >10% slower and major drops on previews/panels/lists. |
| **Phase 3** | `-Only <Db>` on `Update-AllDatabases.ps1`; backup Tenant C; `make_seed_tenantC.py` + `Seed-TenantC.ps1` (3 branches, 100 customers, 380+ purchases, 240 inq, 70 cmp, 150 fb, planted patterns + slow branch + cross-branch buyers); `SeedUser.BranchId` in `IdentitySeeder` + Tenant C demo users; `Seed-DemoUntil.ps1` for Tenant B (`demo-seed`). | `tools\Update-AllDatabases.ps1`, `database\seed\make_seed_tenantC.py`, `tools\Seed-TenantC.ps1`, `tools\Seed-DemoUntil.ps1`, `Aperture.api\Auth\IdentitySeeder.cs` | **Additive** | Tenant C has 380+ non-voided purchases, 3 active branches, 100 customers; all Tenant C demo users sign in; regression reaches **19 of 19**; safe stop passes. |
| **Phase 4** | `AppClaims.IsPremium`; `GET/POST/PUT /tenant/branches`; `BranchId`/`BranchName` on users (`POST/PUT /tenant/users`); branch scope enforcement (Staff/Mgr 403 on other branch; AdminClient optional `branchId`); `branchId` filter on lists, `bi/summary`, `bi/graphs/{n}/records`, `home`, `follow-ups`, operational & BI PDFs; store-wide LTV & risk invariant; optional `GET /tenant/inquiries/board`. | `AppClaims.cs`, `Endpoints\Tenant\BranchEndpoints.cs`, `Services\BranchService.cs`, `UserEndpoints.cs`, `BiService.cs`, `BiRecords.cs`, `HomeService.cs`, `FollowUpService.cs`, list endpoints, `OperationalReport.cs`, `BiReport.cs`, `tools\checks\Check-Branches.ps1` | **Additive** | `Check-Branches.ps1` passes on Tenant C (add branch, assign user, branch-scoped lists, distinct dashboard per branch, constant cross-branch LTV, 403 on Basic/Standard); 0 V-numbers diffs on Tenant B; safe stop passes. |
| **Phase 5** | `/master/plans`, `/master/tenants` (list/detail/plan/subscription/suspend/reactivate), `/master/dashboard` (master-only); 60s cached tenant-status guard on `/tenant/*` (401 on suspended/expired); harden `POST /companies` & `POST /company-databases` (DTOs, no mass assignment). | `Endpoints\MasterEndpoints.cs`, `Services\MasterTenantService.cs`, `Services\MasterDashboardService.cs`, `Endpoints\FoundationEndpoints.cs`, `TenantApi.cs`, `tools\checks\Check-Master.ps1` | **Additive** | `Check-Master.ps1` passes (dashboard matches Master SQL counts, AdminClient gets 403); safe stop passes. |
| **Phase 6** | Master migration `TenantCredentialsInMaster`; `TenantDbContextFactory` master-first with config fallback; `protect-tenant-credentials` CLI mode; `Move-SecretsToUserSecrets.ps1` + user-secrets fallback in `Invoke-AppSql.ps1`/`Update-AllDatabases.ps1`; SEC-07 TLS probe; Mode B `POST /master/tenants` onboarding; `Check-Isolation.ps1`; `Cleanup_Master_OnboardingTest.sql`. | `CompanyDatabase.cs`, `MasterCrmDbContext.cs`, `Migrations\*TenantCredentialsInMaster*`, `TenantDatabaseResolver.cs`, `TenantDbContextFactory.cs`, `Services\OnboardingService.cs`, `Program.cs`, `tools\Move-SecretsToUserSecrets.ps1`, `tools\Invoke-AppSql.ps1`, `tools\Update-AllDatabases.ps1`, `tools\checks\Check-Isolation.ps1` | **Additive (expand-only migration)** | `appsettings.json` has no secrets after user runs script; A/B/C load via master creds; 1 test tenant onboarded, signed in, suspended & blocked (with user approval); `Check-Isolation.ps1` passes; safe stop passes. |
| **Phase 7** | Revision backend items 6.1 (mobile normalization, digit search, backup+normalize stored rows, duplicate count report; prepare unapplied contract migration `CustomerFieldsContract`), 6.3 (`errors` map + server limits + new≠current password + complaint priority default Medium), 6.4 (expand migration `SaleFields`: `SerialNo`, `VoidNote`, `ItemName(200)`; qty 1–999; serial search; fixed void reasons; accent-folded username suggestion; deactivate/reactivate `ManagerOrAdmin`), 6.5 (expand migration `ConvertedReceipt`; operational PDF inquiries by channel; G3 top complaint suggestion; backup+delete test feedback on B with user yes), 7.1 (all 7 KPI tile drill-down list filters + 7 count-pair checks), 7.2 (Repeat rate Decision 10, Retention per-period, `previousBase`/`changeShown` when <30). | `Services\MobileNumber.cs`, `CustomerEndpoints.cs`, `SalesEndpoints.cs`, `InteractionEndpoints.cs`, `UserEndpoints.cs`, `UsernameRules.cs`, `AuthEndpoints.cs`, `BiService.cs`, `BiInsights.cs`, `OperationalReport.cs`, `Migrations\TenantCrmDb\*`, `tools\checks\Check-RevisionApi.ps1` | **Additive** *(contract migration prepared, NOT applied)* | All 7 KPI tile count pairs match; `p14_check.py` passes; named V-numbers diffs for Repeat rate & Retention success; safe stop passes. |
| **Phase 8** | Extract data logic from endpoint files into `Services\` (`CustomerService`, `SalesService`, `InteractionService`, `StockService`, `RetentionService`); consolidate `FieldError`/`DateRange`; internal C# renames only; update `Aperture.api.http` with placeholders. | `Aperture.api\Endpoints\Tenant\*.cs`, `Aperture.api\Services\*.cs`, `Aperture.api\Aperture.api.http` | **Additive (zero behavior change)** | `Compare-Get.ps1` shows byte-for-byte identical answers on every refactored route; safe stop passes. |
| **Phase 9** | Run full check suite (`Check-*`, `Check-Branches`, `Check-Master`, `Check-Isolation`, `Check-ListQuery`, regression); walk `LAB-REQUIREMENTS.md` §5.4 API acceptance checklist; finalize `docs\backend\FRONTEND-HANDOFF.md` with masked live JSON samples; tag `backend-phase-9` and `backend-done`. | `docs\backend\FRONTEND-HANDOFF.md`, `docs\backend\phase-9\` | **Additive** | Every check green; `FRONTEND-HANDOFF.md` complete for Claude. |

### 6.1 Deferred Contract Steps ("Needs the Frontend First")

These changes will **not** be applied during Phases 2–9 because they could break the current WinForms client or unmigrated data; they will be documented in `docs\backend\FRONTEND-HANDOFF.md`:
1. **`CustomerFieldsContract` migration (prepared in Phase 7, not applied):** `ContactNumber nvarchar(11) NOT NULL` + unique index, `CustomerCode nvarchar(20)` + unique index, `CustomerName nvarchar(200)` + index, `EmailAddress nvarchar(256)`, drop `Customers.Address` (waits for user duplicate-merge decisions and frontend removing `Address` binding).
2. **Trimming redundant arrays from `GET /tenant/customers/{id}`:** Dropping unused `Purchases` (and potentially `Inquiries`/`Complaints`/`Feedback` once `CustomerPanel` uses `History` exclusively) waits for Claude's frontend refactor + `Check-CustomerPanel.ps1` update.
3. **Removing `ReferenceHandler.IgnoreCycles`:** Keep until Phase 9 confirms zero EF entity serialization across all routes and client tests pass without it.
4. **Role-gating `POST /tenant/sales/{receiptNo}/void` and `POST /tenant/stock-count`:** Currently `TenantUser` (no role check). Recommend tightening to `ManagerOrAdmin` only after confirming with the user and updating frontend visibility/tests (Staff currently cannot see Void in UI, wait for frontend confirmation).

---

## 7. Won't Do (With Reasons)

| Item | Reason |
|---|---|
| **B2B `Accounts` table, Deal amounts, Win probabilities, Quotes** | Aperture is B2C retail; no UC or KPI reads them; violates the professor's "no unjustified fields" rule. |
| **ERP tables (`Suppliers`, POs, invoices, ledger, tax, `UnitPrice`, `ReorderLevel`)** | Violates CRM-not-ERP requirement (`LAB-REQUIREMENTS.md` §6, `DESIGN-JUSTIFICATION.md` §2.3). |
| **Seventh dashboard chart or extra KPI** | Professor's requirement fixes exactly 6 graphs (6 distinct chart types) and 7 KPIs. |
| **Marketing campaign engine** | Deliberately out of scope (`DESIGN-JUSTIFICATION.md` §2.2); retention offers stay one-to-one inside UC-07. |
| **`pageSize` query alias** | Existing contract is `q`, `page`, `size`; handoff §6 Phase 1 explicitly forbids adding `pageSize`. |
| **Mode A automatic `CREATE DATABASE` / `CREATE LOGIN`** | Phase 0 probe proved MonsterASP grants `0` for `dbcreator`, `securityadmin`, `CREATE ANY DATABASE`, and `ALTER ANY LOGIN`. Mode B (register) is the only working path on this host. |
| **Breaking DB column / JSON field / route renames** | Would break the installed WinForms client (`Aperture\Models\CrmDtos.cs`) and harnesses (Rule 4.2). |
| **PascalCase rename of `entities\`, `data\`, `services\`, `identity\`** | EF Core migration snapshots embed the CLR namespaces; high migration risk for zero user benefit (proposal only). |
| **Converting minimal APIs to MVC Controllers** | Settled in `REVISION-PLAN.md` Decision 5: minimal APIs stay; services go behind them. |
| **Touching `Aperture\`, `Shared\BiChartKit.cs`, or client harnesses** | Outside backend lane; owned by Claude's frontend phase. |

---

## 8. Open Decisions for Approval Before Phase 2

1. **Branch scope rule (§5.1):** Manager/Staff locked to their own branch on lists/dashboard/reports (`403` on other `branchId`); pickers, `by-mobile`, and `customers/{id}` stay store-wide; Admin Client sees all and may filter. Confirm?
2. **Suspended-store guard on `/tenant/*` (§5.2):** Enforce a 60-second cached check returning `401` on already-issued tokens when a store is suspended/expired (evicted immediately on suspend/reactivate). Confirm?
3. **Optional `GET /tenant/inquiries/board` (§4.3 F):** Include in Phase 4 for Claude's optional pipeline/kanban use, or skip?
4. **Role check on `POST /tenant/sales/{receiptNo}/void` (§6.1):** Leave as `TenantUser` (current behavior) or restrict to `ManagerOrAdmin` in Phase 7 alongside `deactivate`/`reactivate`?
