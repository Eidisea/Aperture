# Aperture CRM — Backend-to-Frontend Handoff

**Audience:** Claude (frontend WinForms work in `Aperture\`).
Updated at every backend phase so it always reflects the live API at the latest tag.

---

## 1. State

- **Latest tag:** `backend-phase-3`
- **Date:** 2026-12-11
- **Phases completed:**
  - Phase 0 (`backend-phase-0`): Baseline timings, payload sizes, MonsterASP hosting probe (`Mode B`), DB counts, 89-route audit.
  - Phase 1 (`backend-phase-1`): Approved `docs\backend\CRM_ARCHITECTURE_PLAN.md`.
  - Phase 2 (`backend-phase-2`): Shared `ListQuery` + whitelisted `sortBy`/`sortDir` across 10 list endpoints; `.AsNoTracking()` on reads; DTO projections for StoreList/RetentionActionTypes/EmailTemplates; parallelized/collapsed previews, item detail, risk, sales, interactions, customer/item history, and Graph 1 drill-down; `Check-ListQuery.ps1` (40/40).
  - Phase 3 (`backend-phase-3`): `-Only <DatabaseName>` on `Update-AllDatabases.ps1`; Tenant C (`COMP003`, Premium) seeded with 3 active branches, 100 customers, 671 non-voided purchase lines (416 receipts), 240 inquiries, 70 complaints (Branch 3 slower), 150 feedback, 90 retention actions, 18 cross-branch buyers; `SeedUser.BranchId` in `IdentitySeeder.cs` + 7 Tenant C demo users; idempotent `Seed-DemoUntil.ps1` for Tenant B (`demo-seed`).
- **Phases remaining:** 4 (Branches), 5 (Master panel & BI), 6 (Master credentials, Mode B onboarding & isolation), 7 (Revision backend items 6.1–7.2), 8 (Service extraction & cleanup), 9 (Close).

---

## 2. How to Run

- **User's Visual Studio API port:** `https://localhost:7117` (untouched).
- **Test API ports:** `https://localhost:7199` (new build), `https://localhost:7198` (reference build).
- **Build (scratch only):** `powershell -ExecutionPolicy Bypass -File tools\checks\Build-All.ps1`
- **Scripts added / updated through Phase 3:**
  - `powershell -ExecutionPolicy Bypass -File tools\checks\Check-ListQuery.ps1` (verifies all 10 sorted lists: whitelisted keys, descending order across page 1 & 2, 400 with `errors.sortBy` and `errors.sortDir`).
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

## 3. Endpoint Catalog (Added / Changed Through Phase 2)

Every list endpoint keeps `{ "items": [...], "total": n }`, `q`, `page` (1-based), `size` (default 25, max 100), and existing default ordering when `sortBy` is omitted. Passing an invalid `sortBy` or `sortDir` returns HTTP `400` ProblemDetails with `detail`, `field`, and `errors: { "sortBy" | "sortDir": ["..."] }`.

| Verb | Path | Policy | Plan | New Query Parameters & Whitelisted `sortBy` Keys | Response DTO | Errors |
|---|---|---|---|---|---|---|
| `GET` | `/tenant/customers` | `TenantUser` | Any (`Standard+` segments) | `sortBy` (`name`, `code`, `lifetimeValue`, `lastPurchaseDate`, `salesCount`, `createdAt`), `sortDir` (`asc`\|`desc`); default `name asc` | `Paged<CustomerSummary>` | 400 `errors.sortBy`, `errors.sortDir` |
| `GET` | `/tenant/sales` | `TenantUser` | Any | `sortBy` (`saleDate`, `receiptNo`, `customerName`, `total`, `paymentMethod`, `status`), `sortDir`; default `saleDate desc` | `{ items: SaleSummary[], total, totalAmount }` | 400 `errors.sortBy`, `errors.sortDir` |
| `GET` | `/tenant/inquiries` | `TenantUser` | Any | `sortBy` (`createdAt`, `customerName`, `status`, `channel`, `subject`), `sortDir`; default `createdAt desc` | `Paged<InquiryView>` | 400 `errors.sortBy`, `errors.sortDir` |
| `GET` | `/tenant/complaints` | `TenantUser` | Any | `sortBy` (`createdAt`, `customerName`, `priority`, `status`, `resolvedAt`, `openFirst`), `sortDir`; default `createdAt desc` | `Paged<ComplaintView>` | 400 `errors.sortBy`, `errors.sortDir` |
| `GET` | `/tenant/feedback` | `TenantUser` | Any | `sortBy` (`createdAt`, `customerName`, `rating`), `sortDir`; default `createdAt desc` | `Paged<FeedbackView>` | 400 `errors.sortBy`, `errors.sortDir` |
| `GET` | `/tenant/interactions` | `TenantUser` | Any | `sortBy` (`createdAt`, `customerName`, `kind`, `status`, `priority`, `rating`), `sortDir`; default `createdAt desc` | `Paged<InteractionRow>` | 400 `errors.sortBy`, `errors.sortDir` |
| `GET` | `/tenant/retention/actions` | `TenantUser` | `Standard+` | `sortBy` (`createdAt`, `dueDate`, `customerName`, `status`, `outcomeAt`), `sortDir`; default `createdAt desc` | `Paged<RetentionActionView>` | 400 `errors.sortBy`, `errors.sortDir`; 403 Basic |
| `GET` | `/tenant/risk` | `ManagerOrAdmin` | `Standard+` | `sortBy` (`lifetimeValue`, `daysSinceLast`, `customerName`, `lastSaleAt`, `segment`), `sortDir`; default `lifetimeValue desc` | `{ items: RiskRow[], total, counts }` | 400 `errors.sortBy`, `errors.sortDir`; 403 Basic |
| `GET` | `/tenant/users` | `AdminClient` | Any | `sortBy` (`fullName`, `username`, `role`, `branchId`, `lastSignInAt`, `isActive`), `sortDir`; default `fullName asc` | `Paged<UserView>` | 400 `errors.sortBy`, `errors.sortDir` |
| `GET` | `/tenant/availability` | `TenantUser` | Any | `sortBy` (`productName`, `productCode`, `quantityOnHand`, `availability`, `waitingCustomers`), `sortDir`; default `productName asc` | `Paged<AvailabilityView>` | 400 `errors.sortBy`, `errors.sortDir` |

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
- *(Branch filter rules, KPI `previousBase`/`changeShown`, suspended messages, onboarding temporary password, and mobile/consent rules will be added as Phases 4–7 land.)*

---

## 6. Frontend To-Do for Claude

Ordered backlog (items ready in the API are marked **API Ready**):

1. **Column sorting on list views** *(Phase 2 — **API Ready**)*
   - Wire grid column header clicks to pass `sortBy` and `sortDir` (`asc`/`desc`) on Customers, Sales, Interactions, Retention (At risk & Actions), Users, and Availability.
   - Likely files: `Aperture\Views\Shared\Base\ViewBase.cs`, list controllers (`Aperture\Controllers\*.cs`).
   - Check: sorting resets to page 1 and matches `Check-ListQuery.ps1` ordering.
2. **UC-08 Manage Branches screen** *(Phase 4 — pending backend)*
3. **Branch picker on the user form** *(Phase 4 — pending backend)*
4. **Branch filter on lists and the dashboard** *(Phase 4 — pending backend)*
5. **Super Admin sign-in path and master screens (tenants, subscriptions, onboarding, dashboard)** *(Phases 5–6 — pending backend)*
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

---

## 9. Open Questions

- **Phase 3 note (`Invoke-Regression.ps1`):** `BehTest` signs in as `staff` on Tenant A (`COMP001`), which has 0 December 2026 sales because Phase 3 keeps Tenant A's data untouched; therefore `Invoke-Regression.ps1` stays 18/19 on Tenant A while Tenant B's "This month" sales now return 26 receipts (`508,660.00`). Ask if the user also wants a `demo-seed` option for Tenant A later.
