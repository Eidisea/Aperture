# Aperture CRM — Backend-to-Frontend Handoff

**Audience:** Claude (frontend WinForms work in `Aperture\`).
Updated at every backend phase so it always reflects the live API at the latest tag.

---

## 1. State

- **Latest tags:** `backend-phase-9`, `backend-done`
- **Date:** 2026-12-11
- **Status:** **Backend complete (Phases 0–9 verified & tagged).** Claude can now build every Final Lab & Revision frontend screen in `Aperture\` against this contract without reading backend C# code.
- **Phases completed:**
  - Phase 0 (`backend-phase-0`): Baseline timings, payload sizes, MonsterASP hosting probe (`Mode B`), DB counts, 89-route audit.
  - Phase 1 (`backend-phase-1`): Approved `docs\backend\CRM_ARCHITECTURE_PLAN.md`.
  - Phase 2 (`backend-phase-2`): Shared `ListQuery` + whitelisted `sortBy`/`sortDir` across 10 list endpoints; `.AsNoTracking()` on reads; DTO projections for StoreList/RetentionActionTypes/EmailTemplates; parallelized/collapsed previews, item detail, risk, sales, interactions, customer/item history, and Graph 1 drill-down; `Check-ListQuery.ps1` (40/40).
  - Phase 3 (`backend-phase-3`): `-Only <DatabaseName>` on `Update-AllDatabases.ps1`; Tenant C (`COMP003`, Premium) seeded with 3 active branches, 100 customers, 671 non-voided purchase lines (416 receipts), 240 inquiries, 70 complaints (Branch 3 slower), 150 feedback, 90 retention actions, 18 cross-branch buyers; `SeedUser.BranchId` in `IdentitySeeder.cs` + 7 Tenant C demo users; idempotent `Seed-DemoUntil.ps1` for Tenant B (`demo-seed`).
  - Phase 4 (`backend-phase-4`): `AppClaims.IsPremium`; `GET/POST/PUT /tenant/branches` (zero schema changes); `BranchId`/`BranchName` on user create/list + `PUT /tenant/users/{id}`; branch scope enforcement (`403` for Manager/Staff on other `branchId`, `400` for unknown `branchId`) and `?branchId=` filter across lists, `home`, `follow-ups`, `bi/summary`, `bi/graphs/{n}/records`, and both PDFs (with branch header); store-wide LTV/risk invariant; optional `GET /tenant/inquiries/board`; `Check-Branches.ps1` (30/30).
  - Phase 5 (`backend-phase-5`): Master Admin Panel (`/master/plans`, `/master/tenants/*`, `/master/dashboard` reading MasterCrm only); 60-second cached `TenantStatusGuard` on `/tenant/*` (returns `401` on suspended/expired stores, immediately evicted on suspend/reactivate/subscription edit); hardened `POST /companies` and `POST /company-databases` against mass assignment; `Check-Master.ps1` (17/17) & `Check-TenantCache.ps1`.
  - Phase 6 (`backend-phase-6`): Expand-only Master migration `TenantCredentialsInMaster` (`SqlUserId`, `SqlPasswordEnc`); master-first `SecretProtector` decryption with config fallback; `protect-tenant-credentials` CLI + user-run `Move-SecretsToUserSecrets.ps1` + user-secrets fallback in `Invoke-AppSql.ps1`/`Update-AllDatabases.ps1`; SEC-07 `TrustServerCertificate=False` verified across all 4 MonsterASP servers and enforced; Mode B `POST /master/tenants` onboarding + `Cleanup_Master_OnboardingTest.sql`; `Check-Isolation.ps1` (SQL Msg 916 proof).
  - Phase 7 (`backend-phase-7`): Revision backend items 6.1, 6.3, 6.4, 6.5, 7.1, 7.2 — expand-only tenant migrations `SaleFields` (`Purchases.SerialNo`, `VoidNote`, `ItemName(200)`) and `ConvertedReceipt` (`Inquiries.ConvertedReceiptNo`); PH mobile normalization (`09XXXXXXXXX`) + digit search across Customers/Risk/Waitlist; `errors` map + server limits (`fieldValues.{id}`, `fieldType`, `lostMultiplier`, `newPassword`, `saleDate`, `qty`, `amount`, `serialNo`, `reason`, `username`); accent-folded username suggestions; Staff `403` on customer deactivate/reactivate; complaint priority default `Medium`; operational PDF Inquiries by channel; G3 top complaint suggestion; all 7 KPI tile list filters + 7/7 count pairs; Repeat customer rate (Decision 10) + `previousBase`/`changeShown` (`< 30` rule).
  - Phase 8 (`backend-phase-8`): Dead-code audit (removed unused `ApplySort` helpers; 0 dead routes); extracted `CustomerService`, `SalesService`, `InteractionService`, `StockService`, and `RetentionService` into `Aperture.api\Services\`; consolidated `TenantApi.DateRange`/`DateRangeMonths`; internal rename `BiRiskEntry`; updated `Aperture.api.http` to full route list with placeholders only; 24-route `Compare-Get` byte-for-byte identity & 0 BI diffs vs `backend-phase-7`.
  - Phase 9 (`backend-phase-9`, `backend-done`): Full verification gate across all checks, `LAB-REQUIREMENTS.md` §5.4 API walkthrough (`docs\backend\phase-9\acceptance-checklist.md`), and final masked live JSON examples below.
- **Phases remaining:** None (backend done).

---

## 2. How to Run

- **User's Visual Studio API port:** `https://localhost:7117` (untouched).
- **Test API ports:** `https://localhost:7199` (new build), `https://localhost:7198` (reference build).
- **Build (scratch only):** `powershell -ExecutionPolicy Bypass -File tools\checks\Build-All.ps1`
- **Scripts added / updated through Phase 7:**
  - `powershell -ExecutionPolicy Bypass -File tools\checks\Check-RevisionApi.ps1 [-CountPairsOut docs\backend\phase-7\count-pairs.txt]` (verifies mobile normalization, digit search, `errors` keys, API limits, complaint priority default, serialNo, void reasons/note, accent-folded usernames, Staff 403 deactivate, `ConvertedReceiptNo`, operational PDF channel table + lock, G3 insight, all 7 KPI tile count pairs, and `< 30` `previousBase`/`changeShown`).
  - `powershell -ExecutionPolicy Bypass -File tools\checks\Check-ListQuery.ps1` (verifies all 10 sorted lists: whitelisted keys, descending order across page 1 & 2, 400 with `errors.sortBy` and `errors.sortDir`).
  - `powershell -ExecutionPolicy Bypass -File tools\checks\Check-Branches.ps1` (verifies Premium plan gating, branch CRUD, Main Branch guard, user branch assignment/edit, 14-endpoint Manager/Staff 403 scoping, distinct BI per branch, slow Branch 3, constant cross-branch LTV, `inquiries/board`, and branch-filtered PDFs).
  - `powershell -ExecutionPolicy Bypass -File tools\checks\Check-Master.ps1` (verifies SuperAdmin-only `/master/*`, Master dashboard against `MasterCrm` SQL ground truth, DTO validation, and optional live suspend/401/reactivate test on a disposable tenant).
  - `powershell -ExecutionPolicy Bypass -File tools\checks\Check-Isolation.ps1` (read-only SQL isolation proof: Tenant A login reads own Customers, receives SQL Msg 916 on Tenant B and MasterCrm).
  - `powershell -ExecutionPolicy Bypass -File tools\Move-SecretsToUserSecrets.ps1` *(user runs once)*: generates `Secrets:MasterKey`, moves secrets to `dotnet user-secrets`, encrypts tenant SQL passwords in `MasterCrm`, blanks `appsettings.json` (prints key names only).
  - `powershell -ExecutionPolicy Bypass -File tools\Update-AllDatabases.ps1 [-Only MasterCrm|TenantA_Aperture|TenantB_Aperture|TenantC_Aperture]` (updates all DBs by default, or one named DB).
  - `powershell -ExecutionPolicy Bypass -File tools\Seed-TenantCUsers.ps1` (adds the 7 Tenant C demo users to git-ignored `appsettings.Development.json` with generated passwords; never prints passwords).
  - `powershell -ExecutionPolicy Bypass -File tools\Seed-TenantC.ps1` (regenerates and runs Tenant C's 3-branch seed + retention actions; use `database\seed\Reset_TenantC_Seed.sql` to reset first).
  - `powershell -ExecutionPolicy Bypass -File tools\Seed-DemoUntil.ps1 -Until <yyyy-MM-dd>` (idempotently refreshes Tenant B `CreatedBy = 'demo-seed'` rows from `2026-11-28` through `-Until`).
- **Demo test users (passwords in git-ignored `Aperture.api\appsettings.Development.json` → `SeedUsers`):**
  - Master: `superadmin` (`SuperAdmin`)
  - Tenant A (`COMP001` Shutter Corner, `BASIC`): `staff`, `manager`, `admin`
  - Tenant B (`COMP002` Lens & Light, `STANDARD`): `ana.lenslight`, `jun.lenslight`, `manager2`, `lenslight.admin`
  - Tenant C (`COMP003` Aperture Digital Cameras, `PREMIUM`, 3 branches):
    - Branch 1 (`Main Branch`): `aperture.admin` (`AdminClient`), `manager.main` (`Manager`), `staff.main` (`Staff`)
    - Branch 2 (`IT Park Branch`): `manager.itpark` (`Manager`), `staff.itpark` (`Staff`)
    - Branch 3 (`SM Seaside Branch`): `manager.seaside` (`Manager`), `staff.seaside` (`Staff`)

---

## 3. Endpoint Catalog (Added / Changed Through Phase 7)

Every list endpoint keeps `{ "items": [...], "total": n }`, `q`, `page` (1-based), `size` (default 25, max 100), and existing default ordering when `sortBy` is omitted. Passing an invalid `sortBy` or `sortDir` returns HTTP `400` ProblemDetails with `detail`, `field`, and `errors: { "sortBy" | "sortDir": ["..."] }`.
Every branch-scoped endpoint accepts optional `branchId`: `AdminClient` sees all branches when omitted or filters to `branchId` (`400` `errors.branchId` if unknown); `Manager` and `Staff` are locked to their own `BranchId` (`403` if passing another branch's `branchId`).

| Verb | Path | Policy | Plan | New Query Parameters / Body | Response DTO | Errors |
|---|---|---|---|---|---|---|
| `GET` | `/tenant/branches` | `TenantUser` | Any | `q`, `includeInactive` (`false`; honored for `AdminClient` only), `page`, `size` | `Paged<BranchView>` | — |
| `POST` | `/tenant/branches` | `AdminClient` | `PREMIUM` | Body: `BranchSave(branchName, address, isActive)` | `201` `BranchView` | 400 `errors.branchName`/`address`, 403 non-Premium, 409 duplicate |
| `PUT` | `/tenant/branches/{id}` | `AdminClient` | `PREMIUM` | Body: `BranchSave(branchName, address, isActive)` | `200` `BranchView` | 400 `errors.branchName`/`isActive` (Main Branch), 403 non-Premium, 404, 409 duplicate |
| `GET` | `/tenant/users` | `AdminClient` | Any | `branchId`, `sortBy` (`fullName`, `username`, `role`, `branchId`, `lastSignInAt`, `isActive`), `sortDir`; default `fullName asc` | `Paged<UserView>` *(+`branchName`)* | 400 `errors.branchId`/`sortBy`/`sortDir` |
| `POST` | `/tenant/users` | `AdminClient` | Any | Body: `UserCreate(..., branchId=1)` | `201` `UserCreated` *(+`branchName`)* | 400 `errors.branchId` (inactive/missing), 409 duplicate username |
| `PUT` | `/tenant/users/{id}` | `AdminClient` | Any | Body: `UserUpdate(fullName, role, branchId)` | `200` `UserView` | 400 `errors.fullName`/`role`/`branchId`, 404 |
| `GET` | `/tenant/customers` | `TenantUser` | Any (`Standard+` segments) | `branchId`, `segment` (comma list, e.g. `New,Active`), `repeatFrom`, `repeatTo` (Decision 10), digit phone search in `q`/`search`, `sortBy`, `sortDir` | `Paged<CustomerSummary>` *(+`branchId`, `branchName`)* | 400 `errors.branchId`/`repeatFrom`/`sortBy`/`sortDir`, 403 other branch |
| `POST`/`PUT` | `/tenant/customers` (`/{id}`) | `TenantUser` | Any | Normalizes PH mobile (`09`/`+63`/`63`/`9` → `09XXXXXXXXX`) on create/update/sync | Customer detail | 400 `errors.contactNumber`/`fieldValues.{id}`, 409 duplicate mobile |
| `POST` | `/tenant/customers/{id}/deactivate`, `/reactivate` | `ManagerOrAdmin` | Any | — *(Decision 11)* | `204` | 403 Staff, 404 |
| `GET` | `/tenant/customers/{id}/history` | `TenantUser` | Any | `branchId` (optional; default null = store-wide) | `Paged<HistoryEntry>` | 400 `kind`, 404 |
| `GET` | `/tenant/sales` | `TenantUser` | Any | `branchId`, `q` (also searches `SerialNo`), `sortBy`, `sortDir`; default `saleDate desc` | `{ items: SaleSummary[], total, totalAmount }` | 400 `errors.branchId`/`sortBy`/`sortDir`, 403 other branch |
| `POST` | `/tenant/sales` | `TenantUser` | Any | `SaleLineSave.serialNo` (optional, ≤40); `saleDate` within 1 yr; `quantity` `1..999`; `amount` `(0, 1,000,000]` | `201` `SaleSaved` | 400 `errors.saleDate`/`qty`/`amount`/`serialNo` (+ `line`), 409 |
| `GET` | `/tenant/sales/{receiptNo}` | `TenantUser` | Any | — | `SaleDetail` *(+`voidNote`, `lines[].serialNo`)* | 404 |
| `POST` | `/tenant/sales/{receiptNo}/void` | `TenantUser` | Any | Body: `VoidRequest(reason, voidNote?)` (`reason` in `VoidReasons.All`; `voidNote` ≤200) | `200` `SaleDetail` | 400 `errors.reason`/`voidNote`, 404, 409 |
| `GET` | `/tenant/inquiries` | `TenantUser` | Any | `branchId`, `from`, `to`, `status`, `sortBy`, `sortDir`; default `createdAt desc` | `Paged<InquiryView>` *(+optional `convertedReceiptNo`)* | 400, 403 other branch |
| `PUT` | `/tenant/inquiries/{id}/status` | `TenantUser` | Any | Body: `StatusChange(status, resolutionNotes, convertedReceiptNo?)` | `200` `InquiryView` | 400 `errors.convertedReceiptNo`, 404, 409 |
| `GET` | `/tenant/inquiries/board` | `TenantUser` | Any | `branchId`, `from`, `to`, `q`, `limit` (`15`, max `50`) *(optional pipeline view)* | `InquiryBoardResponse` | 400, 403 other branch |
| `POST` | `/tenant/complaints` | `TenantUser` | Any | `ComplaintSave.priority` optional (defaults to `Medium`) | `201` `ComplaintView` | 400 `errors.priority`/`details`/`receiptNo`, 404 |
| `GET` | `/tenant/complaints` | `TenantUser` | Any | `branchId`, `from`, `to`, `sort=openFirst`, `sortBy`, `sortDir`; default `createdAt desc` | `Paged<ComplaintView>` | 400, 403 other branch |
| `GET` | `/tenant/feedback` | `TenantUser` | Any | `branchId`, `from`, `to`, `sort=ratingAsc`, `sortBy`, `sortDir`; default `createdAt desc` | `Paged<FeedbackView>` | 400, 403 other branch |
| `GET` | `/tenant/interactions` | `TenantUser` | Any | `branchId`, `sortBy` (`createdAt`, `customerName`, `kind`, `status`, `priority`, `rating`), `sortDir`; default `createdAt desc` | `Paged<InteractionRow>` | 400, 403 other branch |
| `GET` | `/tenant/retention/actions` | `TenantUser` | `Standard+` | `branchId`, `outcomeFrom`, `outcomeTo`, `sortBy`, `sortDir`; default `createdAt desc` | `Paged<RetentionActionView>` | 400, 403 Basic / other branch |
| `GET` | `/tenant/risk` | `ManagerOrAdmin` | `Standard+` | `branchId`, digit phone search in `q`, `sortBy`, `sortDir`; default `lifetimeValue desc` | `{ items: RiskRow[], total, counts }` | 400, 403 Basic / other branch |
| `GET` | `/tenant/availability` | `TenantUser` | Any | `branchId`, `sortBy` (`productName`, `productCode`, `quantityOnHand`, `availability`, `waitingCustomers`), `sortDir`; default `productName asc` | `Paged<AvailabilityView>` | 400, 403 other branch |
| `GET` | `/tenant/items/{id}/waitlist` | `TenantUser` | Any | `branchId`, digit phone search in `q` | `Paged<WaitingCustomer>` | 400, 403 other branch |
| `POST` | `/auth/change-password` | Authenticated | Any | Rejects `newPassword == currentPassword` | `204` | 400 `errors.currentPassword`/`newPassword` |
| `GET` | `/tenant/users/suggest-username` | `AdminClient` | Any | Accent folding (`Niña Peña` → `nina.pena`); `POST /tenant/users` enforces ASCII `a-z0-9._-` | `{ username }` | 400 `errors.username` |
| `PUT` | `/tenant/settings` | `AdminClient` | Any | Enforces `lostMultiplier >= recencyMultiplier + 0.1` | `SettingsView` | 400 `errors.<field>` |
| `GET` | `/tenant/home` | `TenantUser` | Any | `branchId` | `HomeResponse` *(+`branchId`, `branchName`)* | 400, 403 other branch |
| `GET` | `/tenant/follow-ups` | `TenantUser` | Any | `branchId` | `FollowUpPage` | 400, 403 other branch |
| `GET` | `/tenant/bi/summary` | `ManagerOrAdmin` | `Standard+` | `from`, `to`, `branchId` | `BiSummary` | 400, 403 Basic / other branch |
| `GET` | `/tenant/bi/graphs/{n}/records` | `ManagerOrAdmin` | `Standard+` | `key`, `from`, `to`, `branchId`, `page`, `size` | `BiRecordsPage` | 400, 403 Basic / other branch, 404 |
| `GET` | `/tenant/reports/operational` | `ManagerOrAdmin` | Any | `from`, `to`, `branchId` | Locked PDF *(header prints branch label)* | 400, 403 other branch |
| `GET` | `/tenant/reports/operational/preview` | `ManagerOrAdmin` | Any | `from`, `to`, `branchId` | Preview JSON | 400, 403 other branch |
| `GET` | `/tenant/reports/bi` | `ManagerOrAdmin` | `Standard+` | `from`, `to`, `branchId` | Locked PDF *(cover prints branch label)* | 400, 403 Basic / other branch |
| `GET` | `/tenant/reports/bi/preview` | `ManagerOrAdmin` | `Standard+` | `from`, `to`, `branchId` | Preview JSON | 400, 403 Basic / other branch |
| `GET` | `/master/plans` | `SuperAdmin` | Master | — | `List<PlanView>` | 403 non-SuperAdmin |
| `GET` | `/master/tenants` | `SuperAdmin` | Master | `q`, `plan`, `status`, `expiringWithinDays`, `sortBy` (`companyName`, `companyCode`, `planCode`, `status`, `subscriptionEnd`, `daysRemaining`, `createdAt`), `sortDir`, `page`, `size` | `Paged<TenantSummary>` | 400 `errors.sortBy`/`expiringWithinDays`, 403 |
| `GET` | `/master/tenants/{id}` | `SuperAdmin` | Master | — | `TenantDetail` | 403, 404 |
| `POST` | `/master/tenants` | `SuperAdmin` | Master | Body: `TenantOnboardRequest` *(Mode B: pre-created DB + SQL login)* | `201` `TenantOnboarded` *(one-time `temporaryPassword`)* | 400 `errors.*`/`errors.database`, 403, 409 duplicate code/username, 503 missing master key |
| `PUT` | `/master/tenants/{id}/plan` | `SuperAdmin` | Master | Body: `TenantPlanChange(planCode)` | `TenantDetail` | 400 `errors.planCode`, 403, 404 |
| `PUT` | `/master/tenants/{id}/subscription` | `SuperAdmin` | Master | Body: `TenantSubscriptionChange(subscriptionStart, subscriptionEnd)` | `TenantDetail` | 400 `errors.subscriptionStart`/`subscriptionEnd`, 403, 404 |
| `POST` | `/master/tenants/{id}/suspend` | `SuperAdmin` | Master | — | `TenantDetail` | 403, 404 |
| `POST` | `/master/tenants/{id}/reactivate` | `SuperAdmin` | Master | — | `TenantDetail` | 403, 404 |
| `GET` | `/master/dashboard` | `SuperAdmin` | Master | — *(reads `MasterCrm` only; 0 tenant DB connections)* | `MasterDashboard` | 403 |
| `POST` | `/companies` | `SuperAdmin` | Master | Body: `CompanyCreateRequest` *(DTO replaces raw entity)* | `201` `CompanyView` | 400, 403, 409 duplicate code |
| `POST` | `/company-databases` | `SuperAdmin` | Master | Body: `CompanyDatabaseCreateRequest` *(DTO replaces raw entity)* | `201` `CompanyDatabaseView` | 400, 403, 404 unknown company |

*(Endpoints optimized internally in Phase 2 with unchanged routes and JSON: `/tenant/reports/operational/preview`, `/tenant/reports/bi/preview`, `/tenant/items/{id}`, `/tenant/items/{id}/history`, `/tenant/customers/{id}/history`, `/tenant/bi/graphs/1/records`, `/tenant/categories`, `/tenant/complaint-types`, `/tenant/custom-fields`, `/tenant/retention/action-types`, `/tenant/email/templates`.)*

---

## 4. DTOs

All Phase 2 DTOs preserve existing field names and types (zero breaking changes). New DTO projection records added in Phase 2 (identical JSON to the entities they replaced):

```csharp
// Existing JSON shape preserved (projected instead of raw EF entities)
public sealed record ProductCategoryDto(int CategoryId, string Name, string Kind, short SortOrder, bool IsActive);
public sealed record ComplaintTypeDto(int ComplaintTypeId, string Name, short SortOrder, bool IsActive);
public sealed record CustomFieldDto(int FieldId, string Label, string FieldType, string? Choices, short SortOrder, bool IsActive, bool IsRequired);
public sealed record RetentionActionTypeDto(int ActionTypeId, string Name, string? Code, short SortOrder, bool IsActive);
public sealed record EmailTemplateDto(int TemplateId, string Name, string Subject, string Body, short SortOrder, bool IsActive);

// Phase 4 — Branches, Users & Optional Inquiry Board
public sealed record BranchSave(string? BranchName, string? Address, bool IsActive = true);
public sealed record BranchView(int BranchId, string BranchName, string? Address, bool IsActive, int UserCount, bool IsMain);
public sealed record UserCreate(string? Username, string? FullName, string? Role, int? BranchId = null); // Added branchId (default 1)
public sealed record UserUpdate(string? FullName, string? Role, int? BranchId = null); // New PUT /tenant/users/{id}
public sealed record UserView(string UserId, string Username, string FullName, string Role, bool IsActive, int BranchId, DateTime? LastSignInAt = null, string? BranchName = null); // Added branchName
public sealed record CustomerSummary(..., int BranchId = 1, string? BranchName = null); // Added branchId, branchName
public sealed record InquiryBoardCard(int InquiryId, int CustomerId, string CustomerName, string Subject, string Channel, string? CategoryName, string? ProductName, DateTime CreatedAt, string CreatedByName, int BranchId);
public sealed record InquiryBoardColumn(string Status, int Total, IReadOnlyList<InquiryBoardCard> Items);
public sealed record InquiryBoardResponse(int? BranchId, DateTime? From, DateTime? To, int Total, IReadOnlyList<InquiryBoardColumn> Columns);
```

**Branch JSON example (`GET /tenant/branches` item):**
```json
{ "branchId": 1, "branchName": "Main Branch", "address": "Ayala Center Cebu, Cebu City", "isActive": true, "userCount": 3, "isMain": true }
```

```csharp
// Phase 5 — Master Panel & Master BI (SuperAdmin only)
public sealed record PlanView(string PlanCode, string PlanName, decimal MonthlyFee);
public sealed record TenantSummary(int CompanyId, string CompanyCode, string CompanyName, string PlanCode, string PlanName, decimal MonthlyFee, string Status, bool IsActive, DateTime SubscriptionStart, DateTime SubscriptionEnd, int DaysRemaining, bool IsExpired, bool IsExpiringSoon, int UserCount, DateTime CreatedAt);
public sealed record TenantDatabaseView(int CompanyDatabaseId, int CompanyId, string ServerName, string DatabaseName, bool IsActive, string CredentialKey, bool HasEncryptedCredentials, string? SqlUserId);
public sealed record TenantDetail(TenantSummary Tenant, TenantDatabaseView? Database, int ActiveUsers, int DisabledUsers);
public sealed record TenantPlanChange(string? PlanCode);
public sealed record TenantSubscriptionChange(DateTime? SubscriptionStart, DateTime? SubscriptionEnd);
public sealed record PlanBreakdown(string PlanCode, string PlanName, decimal MonthlyFee, int TenantCount, int ActiveCount, decimal MonthlyRevenue);
public sealed record MonthlyRevenuePoint(string Month, decimal Revenue, int ActiveTenants);
public sealed record MasterDashboard(DateTime AsOf, int TotalTenants, int ActiveTenants, int ExpiringWithin30Days, int ExpiredOrSuspended, decimal MonthlySubscriptionRevenue, IReadOnlyList<PlanBreakdown> ByPlan, IReadOnlyList<MonthlyRevenuePoint> RevenueLast12Months);

// Phase 6 — Mode B Onboarding (SuperAdmin only)
public sealed record TenantOnboardRequest(string? CompanyCode, string? CompanyName, string? PlanCode, DateTime? SubscriptionStart, DateTime? SubscriptionEnd, string? AdminFullName, string? AdminUsername, string? ServerName, string? DatabaseName, string? SqlUserId, string? SqlPassword);
public sealed record TenantOnboarded(TenantDetail Tenant, string AdminUserId, string AdminUsername, string AdminFullName, string TemporaryPassword);

// Phase 7 — Revision Backend Additions (additive, optional fields)
public sealed record SaleLineSave(int ProductId, short Quantity, decimal Amount, string? SerialNo = null);
public sealed record VoidRequest(string Reason, string? VoidNote = null); // Reason in: "Wrong item", "Wrong amount", "Customer returned it", "Duplicate entry", "Other"
public sealed record SaleLineView(int PurchaseId, int? ProductId, string ItemName, string CategoryName, string Kind, short Quantity, decimal Amount, bool IsVoided, string? SerialNo = null);
public sealed record SaleDetail(..., List<SaleLineView> Lines, string? VoidNote = null);
public sealed record StatusChange(string Status, string? ResolutionNotes, string? ConvertedReceiptNo = null);
public sealed record InquiryView(..., [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ConvertedReceiptNo = null);
public sealed record ComplaintSave(int CustomerId, int ComplaintTypeId, string? Priority, string Details, string? ReceiptNo = null); // Priority defaults to "Medium"
public sealed record Kpi(string Name, string Unit, decimal? Value, decimal? Previous, int? Numerator, int? Denominator, int? PreviousNumerator, int? PreviousDenominator, bool AsOfToday, string Definition, int? PreviousBase = null, bool ChangeShown = true);
```

**Master Dashboard JSON example (`GET /master/dashboard`):**
```json
{
  "asOf": "2026-12-11T00:00:00", "totalTenants": 3, "activeTenants": 3, "expiringWithin30Days": 0,
  "expiredOrSuspended": 0, "monthlySubscriptionRevenue": 10497.00,
  "byPlan": [
    { "planCode": "BASIC", "planName": "Basic", "monthlyFee": 1499.00, "tenantCount": 1, "activeCount": 1, "monthlyRevenue": 1499.00 },
    { "planCode": "STANDARD", "planName": "Standard", "monthlyFee": 2999.00, "tenantCount": 1, "activeCount": 1, "monthlyRevenue": 2999.00 },
    { "planCode": "PREMIUM", "planName": "Premium", "monthlyFee": 5999.00, "tenantCount": 1, "activeCount": 1, "monthlyRevenue": 5999.00 }
  ],
  "revenueLast12Months": [ { "month": "2026-11", "revenue": 10497.00, "activeTenants": 3 }, { "month": "2026-12", "revenue": 10497.00, "activeTenants": 3 } ]
}
```

**Masked Live JSON Examples (captured from `backend-phase-9`, PII masked):**

*`GET /tenant/home` (excerpt):*
```json
{
  "numbers": { "salesThisMonth": 508660.00, "salesLastMonth": 1067000.00, "newThisMonth": 10, "newLastMonth": 39, "openComplaints": 6, "waitingForStock": 3 },
  "counts": { "scope": "everyone", "settings": { "inquiryFollowUpDays": 3, "complaintTimeLimitDays": 7 }, "total": 24, "complaints": { "items": [], "total": 6, "overdue": 5 }, "readyToCall": { "items": [], "total": 0 }, "retentionDue": { "items": [], "total": 2 }, "inquiries": { "items": [], "total": 16 } },
  "branchId": 1,
  "branchName": "Main Branch"
}
```

*`GET /tenant/bi/summary` (`kpis` array — note `previousBase` and `changeShown`):*
```json
[
  { "name": "Active customers", "unit": "count", "value": 159, "previous": null, "numerator": 159, "denominator": null, "previousNumerator": null, "previousDenominator": null, "asOfToday": true, "definition": "Customers whose segment is New or Active today", "previousBase": null, "changeShown": false },
  { "name": "Repeat customer rate", "unit": "percent", "value": 96.6, "previous": 84.6, "numerator": 199, "denominator": 206, "previousNumerator": 110, "previousDenominator": 130, "asOfToday": false, "definition": "Buyers in the period who have 2+ receipts up to the period's end ÷ buyers in the period", "previousBase": 130, "changeShown": true },
  { "name": "Retention success", "unit": "percent", "value": 41.4, "previous": null, "numerator": 75, "denominator": 181, "previousNumerator": 17, "previousDenominator": 23, "asOfToday": false, "definition": "Retained ÷ retention actions given an outcome in the period", "previousBase": 23, "changeShown": false }
]
```

*`GET /tenant/customers` item (masked):*
```json
{
  "customerId": 65, "customerCode": "CUST065", "customerName": "Sample Customer", "contactNumber": "09170000001",
  "emailAddress": "customer@example.com", "isActive": true, "purchaseCount": 5, "lifetimeValue": 54940.00,
  "lastPurchaseDate": "2026-05-14T00:00:00", "segment": "Active", "status": "Customer", "salesCount": 3,
  "branchId": 2, "branchName": "IT Park Branch"
}
```

*`GET /tenant/inquiries/board?branchId=1&limit=1` (masked):*
```json
{
  "branchId": 1, "from": null, "to": null, "total": 91,
  "columns": [
    {
      "status": "Open", "total": 7,
      "items": [
        { "inquiryId": 125, "customerId": 11, "customerName": "Sample Customer", "subject": "Price check on the Canon RF 50mm f/1.8 STM", "channel": "Chat", "categoryName": "Lenses", "productName": "Canon RF 50mm f/1.8 STM", "createdAt": "2026-12-09T14:41:00", "createdByName": "Branch Manager", "branchId": 1 }
      ]
    }
  ]
}
```

*`GET /tenant/sales/{receiptNo}` (masked; includes `lines[].serialNo` and `voidNote`):*
```json
{
  "receiptNo": "DS-261211-2", "saleDate": "2026-12-11T00:00:00", "customerId": 5, "customerName": "Sample Customer",
  "contactNumber": "09170000002", "paymentMethod": "Bank Transfer", "total": 84990.00, "status": "Recorded",
  "recordedBy": "Counter Staff", "recordedAt": "2026-12-11T15:37:00", "voidReason": null, "voidedAt": null,
  "lines": [
    { "purchaseId": 1777, "productId": 5, "itemName": "Sony A6700 body", "categoryName": "Cameras", "kind": "Product", "quantity": 1, "amount": 84990.00, "isVoided": false, "serialNo": null }
  ],
  "voidNote": null
}
```

*`GET /tenant/users` item & `GET /master/tenants` item:*
```json
{ "userId": "00000000-0000-0000-0000-000000000001", "username": "staff.main", "fullName": "Branch Staff", "role": "Staff", "isActive": true, "branchId": 1, "lastSignInAt": "2026-12-11T10:29:04", "branchName": "Main Branch" }
```
```json
{ "companyId": 3, "companyCode": "COMP003", "companyName": "Aperture Digital Cameras", "planCode": "PREMIUM", "planName": "Premium", "monthlyFee": 5999.00, "status": "Active", "isActive": true, "subscriptionStart": "2026-11-19T00:00:00", "subscriptionEnd": "2027-11-19T00:00:00", "daysRemaining": 343, "isExpired": false, "isExpiringSoon": false, "userCount": 7, "createdAt": "2026-11-18T22:07:22" }
```

**Error shape (new `errors` map alongside existing `detail` and `field`):**
```json
{
  "type": "about:blank",
  "title": "Bad Request",
  "status": 400,
  "detail": "Unknown sort field 'bad'. Allowed: name, code, lifetimeValue, lastPurchaseDate, salesCount, createdAt.",
  "field": "sortBy",
  "errors": {
    "sortBy": ["Unknown sort field 'bad'. Allowed: name, code, lifetimeValue, lastPurchaseDate, salesCount, createdAt."]
  }
}
```

---

## 5. Rules the UI Must Show

- **Server-side sorting (Phase 2):** Clicking a sortable grid header should pass `sortBy=<key>&sortDir=asc|desc` and reset `page=1`. Omitting `sortBy` preserves the screen's default order.
- **Branch scoping & filter rules (Phase 4 — LF-R1, LF-R2):**
  - `AdminClient` sees **All branches** by default (`branchId` omitted) and can switch to any branch via a branch filter picker (`GET /tenant/branches`). `Manager` and `Staff` are automatically locked to their own branch (`Session.BranchId`); do not show an All-branches switcher to them (passing another `branchId` returns `403`).
  - Only `AdminClient` on `PREMIUM` can create/edit branches (`POST/PUT /tenant/branches`); hide Manage Branches on `BASIC`/`STANDARD` (`Features.Has`). Main Branch (`isMain == true`) cannot be deactivated.
  - **Store-wide customer lookup & LTV invariant:** Pickers (`customers/picks`), duplicate mobile checks (`by-mobile`), and customer detail (`customers/{id}`) stay store-wide so any branch can serve any customer. A customer's `LifetimeValue` and `vw_CustomerRisk` segment/recency NEVER change under `?branchId=X`.
  - **BI KPIs & Graphs under `?branchId=X`:** Active customers, At-risk customers, and Graph 6 filter customers by home `Customers.BranchId == X` while keeping each customer's store-wide `LifetimeValue` and `Segment`. Repeat rate, Inquiry conversion, Complaint resolution, Average rating, Retention success, and Graphs 1–5 filter records by `BranchId == X` (Graph 1 still checks store-wide first-ever receipt for New vs Returning). Both PDFs print the branch label in the header/cover.
- **Suspended / expired store behavior (Phase 5 — LF-R6):** Both `POST /auth/login` and every `/tenant/*` route return HTTP `401` with `detail = "This store's subscription has ended. Ask your administrator."` when a store is inactive, suspended, or past `SubscriptionEnd` (`StoreClock.Today`). If a signed-in user receives `401` on a `/tenant/*` call, the WinForms client should clear the session, return to the sign-in screen, and show the `detail` message.
- **Super Admin shell routing (Phase 5 — LF-R4, LF-R5):** `SuperAdmin` signs in with `companyId == null` and `planCode == null` and only accesses `/master/*` screens (Master Dashboard, Tenants & Subscriptions, Onboarding).
- **Mode B Onboarding & Temporary Password (Phase 6 — LF-R4, LF-R7):** MonsterASP shared hosting does not grant `CREATE DATABASE`/`CREATE LOGIN` (`DbCreator = 0`). The Onboarding screen collects Company info, Subscription dates, first Admin Client name/username, and the pre-created MonsterASP SQL Server/Database/User/Password; `POST /master/tenants` tests the DB, runs migrations + defaults, encrypts the SQL password, and returns `temporaryPassword` **once** (display with Copy button; remind the Super Admin it cannot be retrieved later; the new Admin Client has `MustChangePassword = true`).
- **Defense mapping (`LAB-REQUIREMENTS.md` vs code — LF-R7):** `LAB-REQUIREMENTS.md` refers to `Tenants.TenantSqlUser`/`TenantSqlPassword` with SQL `ENCRYPTBYKEY`. In Aperture CRM, these live in `MasterCrm.dbo.Companies` + `CompanyDatabases.SqlUserId`/`SqlPasswordEnc` encrypted with `SecretProtector` (AES-256-GCM, 32-byte `Secrets:MasterKey`, Revision Decision 12) over TLS (`Encrypt=True; TrustServerCertificate=False`).
- **KPI `previousBase` & `changeShown` (Phase 7 — Task 7.2):** Every period-compared KPI returns `previousBase` (the previous period's denominator) and `changeShown` (`true` when `previousBase >= 30`, `false` otherwise). When `changeShown == false` and `asOfToday == false`, `previous` is `null` and the tile should render `"n = <previousBase>"` with no trend arrow. For `asOfToday == true` KPIs, `previousBase` is `null` and `changeShown` is `false`.
- **KPI tile drill-down list mapping (Phase 7 — Task 7.1):** All 7 tiles map 1:1 to list endpoints (`Active customers` → `customers?segment=New,Active`; `Repeat customer rate` → `customers?repeatFrom=&repeatTo=`; `Inquiry conversion` → `inquiries?status=Converted&from=&to=`; `Complaint resolution` → `complaints?from=&to=&sort=openFirst`; `Average rating` → `feedback?from=&to=&sort=ratingAsc`; `At-risk customers` → `risk?segment=At risk`; `Retention success` → `retention/actions?outcomeFrom=&outcomeTo=`).
- **Mobiles, validation & roles (Phase 7 — Tasks 6.1, 6.3, 6.4, 6.5):** Mobiles are stored normalized as `09XXXXXXXXX` (accepts `09`, `+63`, `63`, `9`); format as `0917 555 0142` in the UI. Every field error returns RFC 7807 `ProblemDetails` with `errors["<field>"]` (including `fieldValues.{id}`, `qty`, `amount`, `serialNo`, `saleDate`, `reason`, `voidNote`, `convertedReceiptNo`, `username`, `newPassword`, `lostMultiplier`). Hide Deactivate/Reactivate customer for Staff (`403`). Void dialog uses the 5 fixed chips in `VoidReasons.All` plus optional `voidNote`.

---

## 6. Frontend To-Do for Claude

### 6.1 UX & Screen Consolidation Principles (User Direction: Professional, Fewer Screens, Fewer Clicks)

Build a calm, enterprise-grade WinForms UI that minimizes navigation hops, modal popups, and redundant screens:

1. **Zero extra sidebar bloat for Tenant users — combine related screens into tabs:**
   - **Combine Users + Branches into one screen (`ManageUsersView` → "Users & Branches" on `PREMIUM`):** Show a 2-tab strip (`Users` | `Branches`) for `AdminClient` on `PREMIUM` (hide the tab bar on `BASIC`/`STANDARD` so it remains plain `Users`). The Admin Client can add a branch on Tab 2 and immediately assign a user to it on Tab 1 in 1 click without switching sidebar views.
   - **Global Branch Switcher in the 44 px top bar (not duplicated on every screen):** Place one compact dropdown (`All branches ▾` / branch names) in `MainShellForm`'s top bar for `AdminClient` on `PREMIUM`. Changing it once updates `Session.ActiveBranchId` and refreshes the open view automatically (`Home`, `Customers`, `Sales`, `Interactions`, `Availability`, `BI Dashboard`, `Retention`, `Reports`). `Manager` and `Staff` see a quiet read-only branch pill instead of a dropdown.
   - **Optional Inquiry Pipeline as an inline toggle (no separate screen):** If wiring `GET /tenant/inquiries/board`, render it as a quiet `List | Board` segmented toggle inside the existing `Interactions → Inquiries` tab rather than adding another sidebar nav item.
2. **One unified Super Admin workspace (2 tabs + slide-in panels, not 4 separate screens):**
   - Replace `PlatformPlaceholderView` with a clean 2-tab `Platform` workspace for `SuperAdmin`:
     - **Tab 1 — Overview (Master BI, UC-10):** 4 top KPI cards (`Total Tenants`, `Active`, `Expiring ≤ 30d`, `Monthly Revenue`) + Plan Breakdown table + 12-month Revenue chart (`GET /master/dashboard`). Clicking `Expiring ≤ 30d` or any plan row jumps directly to **Tab 2** pre-filtered.
     - **Tab 2 — Tenants & Subscriptions (UC-09):** Searchable, sortable tenant grid with status pills (`Active` / `Expiring soon` / `Suspended`) and one primary amber `+ Onboard tenant` button.
     - **Slide-in side panels instead of chained modal dialogs:** Clicking a tenant row opens one **Tenant Detail** slide-in panel where Plan change, Subscription date update, and Suspend/Reactivate all live cleanly in one place (1–2 clicks). Clicking `+ Onboard tenant` opens one **Mode B Onboarding** slide-in panel that switches in-place on `201 Created` to show the one-time `temporaryPassword` with a single **Copy** button.
3. **Click-budget & visual discipline across all views:**
   - **1-click actions everywhere:** KPI tile click → pre-filtered list; column header click → server-side sort (`▲`/`▼`, resets to page 1); Void Sale → 1 click on a `VoidReasons` chip + optional 1-line note + Void; Inquiry Mark Converted → inline dropdown of that customer's recorded receipts right inside the status panel.
   - **Progressive disclosure:** Show `Serial No` input only on `Product` sale lines (hide on `Service` lines); hide Deactivate/Reactivate for `Staff`; show `"n = <base>"` cleanly with no trend arrow when `!asOfToday && !changeShown`.
   - **Zero `MessageBox` chains:** All validation errors from `ProblemDetails.errors` render inline under the exact offending field; keep the warm off-white palette (`Themes\Tokens`), 1 primary amber action per screen, subtle borders, generous padding, and crisp 100% / 150% DPI scaling.

### 6.2 Ordered Backlog (All 11 Items API Ready)

1. **Column sorting on list views** *(Phase 2 — **API Ready**)*
   - Wire grid column header clicks to pass `sortBy` and `sortDir` (`asc`/`desc`) on Customers, Sales, Interactions, Retention (At risk & Actions), Users, and Availability.
   - Likely files: `Aperture\Views\Shared\Base\ViewBase.cs`, list controllers (`Aperture\Controllers\*.cs`).
   - Check: sorting resets to page 1 and matches `Check-ListQuery.ps1` ordering.
2. **UC-08 Manage Branches screen** *(Phase 4 — **API Ready**)*
   - What/Why: List, add, and edit store branches on `PREMIUM` (`LF-R1`, `LF-R2`); disable deactivation toggle on `isMain == true`.
   - Endpoints: `GET /tenant/branches?includeInactive=true`, `POST /tenant/branches`, `PUT /tenant/branches/{id}`.
   - Likely files: `Aperture\Views\Manage Branches\*`, `Aperture\Controllers\BranchesController.cs`, `Aperture\Services\Features.cs`, `Aperture\Models\CrmDtos.cs`.
   - Check: Basic/Standard hide menu; Premium Admin adds branch, edits it, Main Branch deactivate blocked.
3. **Branch picker on the user form** *(Phase 4 — **API Ready**)*
   - What/Why: Assign new or edited users to an active branch (`UC-01`, `LF-R1`); display `branchName` column on Users grid.
   - Endpoints: `GET /tenant/branches` (active), `POST /tenant/users` (`branchId`), `PUT /tenant/users/{id}` (`fullName`, `role`, `branchId`).
   - Likely files: `Aperture\Views\Manage Users\*`, `Aperture\Controllers\UsersController.cs`, `Aperture\Models\CrmDtos.cs`.
4. **Branch filter on lists, Home, Dashboard, and PDFs** *(Phase 4 — **API Ready**)*
   - What/Why: Show branch dropdown (`All branches` + active branches) for `AdminClient` on `PREMIUM` (`Session.SetBranchFilter`); pass `?branchId=` to lists, `home`, `follow-ups`, `bi/summary`, `bi/graphs/{n}/records`, and operational/BI reports. Manager/Staff see their branch label read-only.
   - Likely files: `Aperture\Services\Session.cs`, `Aperture\Views\Shared\MainShellForm.cs`, `Aperture\Controllers\*.cs`.
   - Optional: `GET /tenant/inquiries/board` is ready if Claude adds a Kanban/Pipeline view.
5. **Super Admin sign-in path and Master screens (Tenants, Subscriptions, Mode B Onboarding, Master Dashboard)** *(Phases 5–6 — **API Ready**)*
   - What/Why: Route `Role == "SuperAdmin"` to Master shell (`UC-09`, `UC-10`, `LF-R4`, `LF-R5`, `LF-R6`, `LF-R7`): Master Dashboard (KPIs, plan breakdown, 12-month revenue chart), Tenants list/detail, change plan, edit subscription dates, suspend/reactivate, and Mode B Onboarding dialog (`POST /master/tenants`, shows one-time `temporaryPassword`).
   - Endpoints: `GET /master/dashboard`, `GET /master/plans`, `GET /master/tenants`, `GET /master/tenants/{id}`, `POST /master/tenants`, `PUT /master/tenants/{id}/plan`, `PUT /master/tenants/{id}/subscription`, `POST /master/tenants/{id}/suspend`, `POST /master/tenants/{id}/reactivate`.
   - Likely files: `Aperture\Views\Master\*`, `Aperture\Controllers\MasterController.cs`, `Aperture\Services\Session.cs`, `Aperture\Models\CrmDtos.cs`.
6. **KPI tiles opening their lists** *(Phase 7 — **API Ready**)*
   - Wire all 7 tiles to open their target views using the exact filters in §5 (`segment=New,Active`, `repeatFrom`/`repeatTo`, `status=Converted&from&to`, `complaints?from&to&sort=openFirst`, `feedback?from&to&sort=ratingAsc`, `risk?segment=At risk`, `retention/actions?outcomeFrom&outcomeTo`); render `"n = <previousBase>"` with no arrow when `!asOfToday && !changeShown`.
7. **Serial number and void note on Record Sale / Void dialog** *(Phase 7 — **API Ready**)*
   - Add optional `serialNo` (≤40, product lines only), enforce client limits matching API (`qty` `1..999`, `amount` ≤ `1,000,000`, `saleDate` ≥ 1 year back), and replace free-text void reason with the 5 `VoidReasons.All` chips + optional `voidNote` (≤200).
8. **Converted receipt picker on Inquiry Mark Converted** *(Phase 7 — **API Ready**)*
   - Offer optional `convertedReceiptNo` picker from the customer's recorded receipts when marking an inquiry `Converted`.
9. **Mobile display `0917 555 0142` and digit search** *(Phase 7 — **API Ready**)*
   - Display stored `09XXXXXXXXX` as `0917 555 0142` (`FieldRules.NormalizeMobile`); API normalizes `+63`/`63`/`09`/`9` on create/update/sync and matches digits on Customers, Risk, and Waitlist.
10. **Field errors under controls reading `errors` map** *(Phase 7 — **API Ready**)*
    - Map `ProblemDetails.errors` keys (`fieldValues.{id}`, `qty`, `amount`, `serialNo`, `saleDate`, `reason`, `voidNote`, `convertedReceiptNo`, `fieldType`, `lostMultiplier`, `username`, `newPassword`) directly under each control.
11. **Hide Deactivate/Reactivate customer for Staff** *(Phase 7 — **API Ready**)*
    - API now returns `403` for Staff on `/customers/{id}/deactivate` and `/reactivate`; hide the action for Staff in `CustomerPanel`.

---

## 7. Needs the Frontend First

Deferred contract changes (not applied yet):
- **`CustomerFieldsContract` (`database\cleanup\Contract_CustomerFields_Deferred.sql`):** Prepared in Phase 7 outside EF `Migrations/` (not applied yet): `ContactNumber nvarchar(11) NOT NULL` + unique index, `CustomerCode nvarchar(20)` + unique index, `CustomerName nvarchar(200)` + index, `EmailAddress nvarchar(256)`, drop `Customers.Address`. Apply only after the frontend stops reading/sending `Address` and handles `ContactNumber NOT NULL`.
- **Trimming redundant arrays from `GET /tenant/customers/{id}`:** `Purchases` (and optionally `Inquiries`/`Complaints`/`Feedback`) wait until `CustomerPanel` relies exclusively on `History`.
- **Removing `ReferenceHandler.IgnoreCycles`:** Waits until Phase 9 confirms zero EF entity serialization across all routes.

---

## 8. Named Number Changes

- **Phase 2:** **0 differences** in `GET /tenant/bi/summary` (`docs\backend\phase-2\numbers\diff.txt`).
- **Phase 3:** **0 differences** between `backend-phase-2` and `backend-phase-3` (`docs\backend\phase-3\numbers\diff.txt`). Tenant B `demo-seed` (`2026-11-28` to `2026-12-11`, Active customers only) changed Tenant B's 12-month `bi/summary` as expected (`docs\backend\phase-3\tenantB-before-after.md`): `2026-12` receipts `0 -> 26`, Inquiry conversion `29.5% (36/122) -> 30.9% (42/136)`, Complaint resolution `95.7% (111/116) -> 95.0% (114/120)`, Average rating `3.9 (707/183) -> 3.9 (739/190)`; Active (`159`), At-risk (`37`), Repeat rate (`96.6%`), Retention success (`41.4%`), and Value at risk (`47` points) are unchanged.
- **Phase 4:** **0 differences** on Tenant B in `GET /tenant/bi/summary` (`docs\backend\phase-4\numbers\diff.txt`).
- **Phase 5:** **0 differences** on Tenant B in `GET /tenant/bi/summary` (`docs\backend\phase-5\numbers\diff.txt`).
- **Phase 6:** **0 differences** on Tenant B in `GET /tenant/bi/summary` (`docs\backend\phase-6\numbers\diff.txt`).
- **Phase 7:** **20 named differences** on Tenant B in `GET /tenant/bi/summary` (`docs\backend\phase-7\numbers\diff.txt`), every one expected from Revision tasks 6.5 & 7.2:
  - `$.graphs.notes[2].suggestions[0]`: Graph 3 suggestion now uses the top complaint type dynamically (`DATA-07`) instead of hardcoding `"repair turnaround"` for `"Delay"`.
  - `$.kpis[0..6].previousBase` and `$.kpis[0..6].changeShown`: added small-base metadata fields (`Task 7.2`).
  - `$.kpis[1]` (*Repeat customer rate*): updated to Decision 10 definition (`previous`: `111/131 = 84.7%` → `110/130 = 84.6%`).
  - `$.kpis[6]` (*Retention success*): previous period base `n = 23 < 30` sets `previous: 73.9 -> null`, `changeShown: false`, `previousBase: 23`.
- **Phase 8:** **0 differences** on Tenant B in `GET /tenant/bi/summary` (`docs\backend\phase-8\numbers\diff.txt`), and **24/24 byte-for-byte identical** responses across refactored routes (`docs\backend\phase-8\compare-get.txt`). (Note: after the user-approved deletion of the 1 stray `"jhsagdiljas"` feedback row on Tenant B, Tenant B feedback count is `189` and matches `bi/summary` identically on both `backend-phase-7` and `backend-phase-8`.)
- **Phase 9:** **0 differences** on Tenant B in `GET /tenant/bi/summary` (`docs\backend\phase-9\numbers\diff.txt`).

---

## 9. Open Questions & User-Run Notes

- **Tenant A regression (`Invoke-Regression.ps1`):** `BehTest` signs in as `staff` on Tenant A (`COMP001`), which has 0 December 2026 sales because Phase 3 kept Tenant A untouched; `Invoke-Regression.ps1` therefore reports `18/19` on Tenant A while Tenant B's "This month" sales return 26 receipts (`508,660.00`).
- **User-run secrets move (`tools\Move-SecretsToUserSecrets.ps1`):** Run once on your laptop to move secrets out of `appsettings.json` into `dotnet user-secrets` and encrypt Tenant A/B/C SQL passwords into `MasterCrm`.
- **Gmail connection on Tenant B:** Running `tools\checks\Check-Email.ps1` in Phase 9 verified all 26 core email checks and cleared its test state (including `dbo.GmailConnections` on Tenant B); click **Connect Gmail** in Store settings on Tenant B if you want live Gmail reconnected for demos.
- **First live Mode B onboarding run:** Create a disposable database + SQL login in MonsterASP, test `POST /master/tenants` + `Check-Master.ps1 -TestTenantId <id>`, and clean up Master rows via `database\cleanup\Cleanup_Master_OnboardingTest.sql`.
