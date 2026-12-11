# Aperture CRM — Backend-to-Frontend Handoff

**Audience:** Claude (frontend WinForms work in `Aperture\`).
Updated at every backend phase so it always reflects the live API at the latest tag.

---

## 1. State

- **Latest tag:** `backend-phase-6`
- **Date:** 2026-12-11
- **Phases completed:**
  - Phase 0 (`backend-phase-0`): Baseline timings, payload sizes, MonsterASP hosting probe (`Mode B`), DB counts, 89-route audit.
  - Phase 1 (`backend-phase-1`): Approved `docs\backend\CRM_ARCHITECTURE_PLAN.md`.
  - Phase 2 (`backend-phase-2`): Shared `ListQuery` + whitelisted `sortBy`/`sortDir` across 10 list endpoints; `.AsNoTracking()` on reads; DTO projections for StoreList/RetentionActionTypes/EmailTemplates; parallelized/collapsed previews, item detail, risk, sales, interactions, customer/item history, and Graph 1 drill-down; `Check-ListQuery.ps1` (40/40).
  - Phase 3 (`backend-phase-3`): `-Only <DatabaseName>` on `Update-AllDatabases.ps1`; Tenant C (`COMP003`, Premium) seeded with 3 active branches, 100 customers, 671 non-voided purchase lines (416 receipts), 240 inquiries, 70 complaints (Branch 3 slower), 150 feedback, 90 retention actions, 18 cross-branch buyers; `SeedUser.BranchId` in `IdentitySeeder.cs` + 7 Tenant C demo users; idempotent `Seed-DemoUntil.ps1` for Tenant B (`demo-seed`).
  - Phase 4 (`backend-phase-4`): `AppClaims.IsPremium`; `GET/POST/PUT /tenant/branches` (zero schema changes); `BranchId`/`BranchName` on user create/list + `PUT /tenant/users/{id}`; branch scope enforcement (`403` for Manager/Staff on other `branchId`, `400` for unknown `branchId`) and `?branchId=` filter across lists, `home`, `follow-ups`, `bi/summary`, `bi/graphs/{n}/records`, and both PDFs (with branch header); store-wide LTV/risk invariant; optional `GET /tenant/inquiries/board`; `Check-Branches.ps1` (30/30).
  - Phase 5 (`backend-phase-5`): Master Admin Panel (`/master/plans`, `/master/tenants/*`, `/master/dashboard` reading MasterCrm only); 60-second cached `TenantStatusGuard` on `/tenant/*` (returns `401` on suspended/expired stores, immediately evicted on suspend/reactivate/subscription edit); hardened `POST /companies` and `POST /company-databases` against mass assignment; `Check-Master.ps1` (17/17) & `Check-TenantCache.ps1`.
  - Phase 6 (`backend-phase-6`): Expand-only Master migration `TenantCredentialsInMaster` (`SqlUserId`, `SqlPasswordEnc`); master-first `SecretProtector` decryption with config fallback; `protect-tenant-credentials` CLI + user-run `Move-SecretsToUserSecrets.ps1` + user-secrets fallback in `Invoke-AppSql.ps1`/`Update-AllDatabases.ps1`; SEC-07 `TrustServerCertificate=False` verified across all 4 MonsterASP servers and enforced; Mode B `POST /master/tenants` onboarding + `Cleanup_Master_OnboardingTest.sql`; `Check-Isolation.ps1` (SQL Msg 916 proof).
- **Phases remaining:** 7 (Revision backend items 6.1–7.2), 8 (Service extraction & cleanup), 9 (Close).

---

## 2. How to Run

- **User's Visual Studio API port:** `https://localhost:7117` (untouched).
- **Test API ports:** `https://localhost:7199` (new build), `https://localhost:7198` (reference build).
- **Build (scratch only):** `powershell -ExecutionPolicy Bypass -File tools\checks\Build-All.ps1`
- **Scripts added / updated through Phase 6:**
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

## 3. Endpoint Catalog (Added / Changed Through Phase 6)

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
| `GET` | `/tenant/customers` | `TenantUser` | Any (`Standard+` segments) | `branchId`, `sortBy` (`name`, `code`, `lifetimeValue`, `lastPurchaseDate`, `salesCount`, `createdAt`), `sortDir`; default `name asc` | `Paged<CustomerSummary>` *(+`branchId`, `branchName`)* | 400 `errors.branchId`/`sortBy`/`sortDir`, 403 other branch |
| `GET` | `/tenant/customers/{id}/history` | `TenantUser` | Any | `branchId` (optional; default null = store-wide) | `Paged<HistoryEntry>` | 400 `kind`, 404 |
| `GET` | `/tenant/sales` | `TenantUser` | Any | `branchId`, `sortBy` (`saleDate`, `receiptNo`, `customerName`, `total`, `paymentMethod`, `status`), `sortDir`; default `saleDate desc` | `{ items: SaleSummary[], total, totalAmount }` | 400 `errors.branchId`/`sortBy`/`sortDir`, 403 other branch |
| `GET` | `/tenant/inquiries` | `TenantUser` | Any | `branchId`, `sortBy` (`createdAt`, `customerName`, `status`, `channel`, `subject`), `sortDir`; default `createdAt desc` | `Paged<InquiryView>` | 400, 403 other branch |
| `GET` | `/tenant/inquiries/board` | `TenantUser` | Any | `branchId`, `from`, `to`, `q`, `limit` (`15`, max `50`) *(optional pipeline view)* | `InquiryBoardResponse` | 400, 403 other branch |
| `GET` | `/tenant/complaints` | `TenantUser` | Any | `branchId`, `sortBy` (`createdAt`, `customerName`, `priority`, `status`, `resolvedAt`, `openFirst`), `sortDir`; default `createdAt desc` | `Paged<ComplaintView>` | 400, 403 other branch |
| `GET` | `/tenant/feedback` | `TenantUser` | Any | `branchId`, `sortBy` (`createdAt`, `customerName`, `rating`), `sortDir`; default `createdAt desc` | `Paged<FeedbackView>` | 400, 403 other branch |
| `GET` | `/tenant/interactions` | `TenantUser` | Any | `branchId`, `sortBy` (`createdAt`, `customerName`, `kind`, `status`, `priority`, `rating`), `sortDir`; default `createdAt desc` | `Paged<InteractionRow>` | 400, 403 other branch |
| `GET` | `/tenant/retention/actions` | `TenantUser` | `Standard+` | `branchId`, `sortBy` (`createdAt`, `dueDate`, `customerName`, `status`, `outcomeAt`), `sortDir`; default `createdAt desc` | `Paged<RetentionActionView>` | 400, 403 Basic / other branch |
| `GET` | `/tenant/risk` | `ManagerOrAdmin` | `Standard+` | `branchId`, `sortBy` (`lifetimeValue`, `daysSinceLast`, `customerName`, `lastSaleAt`, `segment`), `sortDir`; default `lifetimeValue desc` | `{ items: RiskRow[], total, counts }` | 400, 403 Basic / other branch |
| `GET` | `/tenant/availability` | `TenantUser` | Any | `branchId`, `sortBy` (`productName`, `productCode`, `quantityOnHand`, `availability`, `waitingCustomers`), `sortDir`; default `productName asc` | `Paged<AvailabilityView>` | 400, 403 other branch |
| `GET` | `/tenant/items/{id}/waitlist` | `TenantUser` | Any | `branchId` | `Paged<WaitingCustomer>` | 400, 403 other branch |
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
  "revenueLast12Months": [ { "month": "2026-12", "revenue": 10497.00, "activeTenants": 3 } ]
}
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
- *(KPI `previousBase`/`changeShown` and mobile/consent rules will be added in Phase 7.)*

---

## 6. Frontend To-Do for Claude

Ordered backlog (items ready in the API are marked **API Ready**):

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
6. **KPI tiles opening their lists** *(Phase 7 — pending backend)*
7. **Serial number and void note on Record Sale / Void dialog** *(Phase 7 — pending backend)*
8. **Converted receipt picker on Inquiry Mark Converted** *(Phase 7 — pending backend)*
9. **Mobile display `0917 555 0142` and digit search** *(Phase 7 — pending backend)*
10. **Field errors under controls reading `errors` map** *(Phase 7 — pending backend)*
11. **Hide Deactivate/Reactivate customer for Staff** *(Phase 7 — pending backend)*

---

## 7. Needs the Frontend First

Deferred contract changes (not applied yet):
- **`CustomerFieldsContract` migration** *(to be prepared in Phase 7, not applied)*: `ContactNumber nvarchar(11) NOT NULL` + unique index, `CustomerCode nvarchar(20)` + unique index, `CustomerName nvarchar(200)` + index, `EmailAddress nvarchar(256)`, drop `Customers.Address`.
- **Trimming redundant arrays from `GET /tenant/customers/{id}`:** `Purchases` (and optionally `Inquiries`/`Complaints`/`Feedback`) wait until `CustomerPanel` relies exclusively on `History`.
- **Removing `ReferenceHandler.IgnoreCycles`:** Waits until Phase 9 confirms zero EF entity serialization across all routes.

---

## 8. Named Number Changes

- **Phase 2:** **0 differences** in `GET /tenant/bi/summary` (`docs\backend\phase-2\numbers\diff.txt`).
- **Phase 3:** **0 differences** between `backend-phase-2` and `backend-phase-3` (`docs\backend\phase-3\numbers\diff.txt`). Tenant B `demo-seed` (`2026-11-28` to `2026-12-11`, Active customers only) changed Tenant B's 12-month `bi/summary` as expected (`docs\backend\phase-3\tenantB-before-after.md`): `2026-12` receipts `0 -> 26`, Inquiry conversion `29.5% (36/122) -> 30.9% (42/136)`, Complaint resolution `95.7% (111/116) -> 95.0% (114/120)`, Average rating `3.9 (707/183) -> 3.9 (739/190)`; Active (`159`), At-risk (`37`), Repeat rate (`96.6%`), Retention success (`41.4%`), and Value at risk (`47` points) are unchanged.
- **Phase 4:** **0 differences** on Tenant B in `GET /tenant/bi/summary` (`docs\backend\phase-4\numbers\diff.txt`).
- **Phase 5:** **0 differences** on Tenant B in `GET /tenant/bi/summary` (`docs\backend\phase-5\numbers\diff.txt`).
- **Phase 6:** **0 differences** on Tenant B in `GET /tenant/bi/summary` (`docs\backend\phase-6\numbers\diff.txt`).

---

## 9. Open Questions

- **Phase 3 note (`Invoke-Regression.ps1`):** `BehTest` signs in as `staff` on Tenant A (`COMP001`), which has 0 December 2026 sales because Phase 3 keeps Tenant A's data untouched; therefore `Invoke-Regression.ps1` stays 18/19 on Tenant A while Tenant B's "This month" sales now return 26 receipts (`508,660.00`). Ask if the user also wants a `demo-seed` option for Tenant A later.
