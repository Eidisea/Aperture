# Aperture CRM — MVC & Database Design Revision Report (`REPORT.md`)

**Revision span:** `mvcdb-start` (`da372be`) → `mvcdb-done` (Phases R0, R1, R1b, R2, R3, R4, R5, R6, R7, R8 + 04b Addendum, R9)
**Date:** 2026-12-12
**Goal:** Re-architect the backend into strict, verifiable **MVC layers** (`Aperture` View → `Aperture.api` Controller → `Aperture.domain` Model → `Aperture.infrastructure` Database) and normalize the Master and Tenant SQL Server databases to **3NF** with full referential integrity, lookup tables, views, and documentation — with **zero breaking API changes** (`104/104` routes and BI numbers preserved).

---

## 1. Before and After

### 1.1 Solution Folder Tree (Before `mvcdb-start` vs After `mvcdb-done`)

```text
BEFORE (mvcdb-start)                          AFTER (mvcdb-done + 04b Addendum)
===========================================   ===========================================
Aperture\                                     Aperture\                            [VIEW]
  Controllers\ (16 client controllers)          Views\<Use Case>\*Client.cs (16 use-case clients)
  Views\<Use Case>\                             Views\<Use Case>\ (forms & panels only)
  Models\, Services\, Themes\                   Models\, Services\Offline\, Themes\

Aperture.api\                                 Aperture.api\                  [CONTROLLER]
  Auth\ (AuthEndpoints.cs)                      Auth\ (JWT & policies only)
  Endpoints\ (23 Minimal API files)             Controllers\                 <-- ONLY Controllers\ in solution
    Tenant\                                       Auth\ (1), Master\ (4), Tenant\ (19 + Base), Ping, Unsubscribe
  Services\ (mixed EF/SQL + rules)              Services\ (pure app orchestration & rules; 0 DbContext/SQL)
  Reports\ (mixed EF queries + PDF)             Reports\ (pure PDFsharp-MigraDoc builders; 0 DbContext/SQL)
  Diagnostics\, Fonts\, Properties\             Diagnostics\, Fonts\, Properties\

Aperture.domain\                              Aperture.domain\                    [MODEL]
  entities\ (lowercase, 23 entities)            Entities\ (PascalCase, normalized)
                                                Interfaces\ (21 repository contracts)
                                                Models\ (18 feature folders, 154 DTO types)
                                                Rules\ (6 pure domain rule files)

Aperture.infrastructure\                      Aperture.infrastructure\         [DATABASE]
  data\ (monolithic OnModelCreating)            Data\ (DbContexts + Configurations\Master & Tenant: 32 configs)
  identity\                                     Database\ (README, ERD, DATA-DICTIONARY, NORMALIZATION,
  services\ (tenancy/security/clock mixed)        Scripts\MasterSchema.sql & TenantSchema.sql,
  Migrations\ (+ TenantCrmDb\)                    Scripts\Views\ (2), Scripts\StoredProcedures\ (4),
                                                  Seed\ (9), Maintenance\ (6))
database\ (loose root folder:                   Identity\
  seed\, cleanup\, cleanup\backup\)             Migrations\ (+ TenantCrmDb\)
                                                Repositories\ (21 repositories + StockProcedures)
                                                Security\, Tenancy\, Time\
```

### 1.2 Quantitative Summary (Before vs After)

| Metric | Before (`mvcdb-start`) | After (`mvcdb-done`) | Change |
|---|---:|---:|---|
| `Controllers\` folders in solution | 1 (`Aperture\Controllers\`, 0 in API) | **1 (`Aperture.api\Controllers\`)** | Client is View-only (`*Client.cs` per view folder); API owns all MVC controllers |
| API Controllers (`Aperture.api\Controllers\`) | 0 (23 Minimal API endpoint files) | **26** (+ `TenantControllerBase`) | Replaced `Endpoints\` + `AuthEndpoints.cs`; all 104 routes identical |
| Domain Model types in `Aperture.domain\Models\` | 0 (declared inside `Aperture.api`) | **154** (across 18 feature folders) | 0 public request/response records left in `Aperture.api` |
| Pure domain rule files (`Aperture.domain\Rules\`) | 0 | **6** | `MobileNumber`, `UsernameRules`, `CustomFieldRules`, `PlanRules`, `StatusTransitions`, `AppRoles` |
| Repository interfaces / implementations | 0 / 0 | **21 / 21** | 0 `DbContext`, EF Core, or SQL references in `Aperture.api` Controllers/Services/Reports |
| EF `IEntityTypeConfiguration<T>` classes | 0 (monolithic `OnModelCreating`) | **32** (Master + Tenant) | Explicit per-context configuration registration |
| `Aperture.domain` package / project refs | 0 / 0 | **0 / 0** | Enforced by `Check-Layers.ps1` Rule 1 |
| `Check-Layers.ps1` automated boundary rules | 0 | **7 / 7 PASS** | Enforces all 4 layers (including Rule 7 View-only client) |
| **MasterCrm** tables / FKs / CHECKs | 10 / 9 / 1 | **11 / 10 / 2** | +`CompanyStatuses` (D3), −`Companies.IsActive` (D9), narrowed `CredentialKey` (D16), 0 `DF__*` (D10a) |
| **Tenant** tables (each of A, B, C) | 20 | **36** | +17 (`Receipts`, `Users`, `CustomFieldOptions`, `InquiryStatusChanges`, `ComplaintStatusChanges`, 12 lookups), −1 (`StatusChanges`) |
| **Tenant** Foreign Keys | 26 | **62** | **+36 enforced FKs** (staff `Users`, `Receipts`, lookup tables, split status changes, receipt links) |
| **Tenant** CHECK constraints | 31 | **20** | 12 redundant value-list CHECKs replaced by real lookup FKs; all domain/range CHECKs kept |
| **Tenant** Views / Stored Procedures | 1 / 4 | **2 / 4** | Added `vw_ItemAvailability` (D17); updated `vw_CustomerRisk` & all 4 `usp_*` procs for `Receipts` & `int QuantityOnHand` |
| System-generated `DF__*` defaults (all 4 DBs) | > 40 | **0** | Every default named deterministically `DF_<Table>_<Column>` (D10a) |
| `database\` root folder clutter | 74 one-off scripts & backups + seeds | **0** (folder removed) | Active seeds/maintenance in `Aperture.infrastructure\Database\`; 74 one-off/backup files archived outside repo |

---

## 2. How Our MVC Works (In 5 Bullets)

1. **View (`Aperture`):** The WinForms desktop project is strictly the View layer, organized by use case (`Aperture\Views\<Use Case>\`). Forms and panels handle layout, theming, and events, delegating API calls and offline queuing (`Aperture\Services\Offline\`) exclusively to one `*Client.cs` class per folder — never touching SQL Server or holding database credentials.
2. **Controller (`Aperture.api`):** The **only** `Controllers\` folder in the solution (`Aperture.api\Controllers\`) contains 26 thin ASP.NET Core MVC controllers across `Auth\`, `Master\`, and `Tenant\`. Controllers bind HTTP input, enforce JWT/role/plan policies and `TenantStatusFilter`, call application services, and return `ActionResult` / `IResult` with structured `ProblemDetails` — zero LINQ, zero `DbContext`, zero raw SQL.
3. **Model (`Aperture.domain`):** A zero-dependency pure C# class library holding all domain entities (`Entities\`), 154 request/response contract types (`Models\<Feature>\`), 6 pure domain rules (`Rules\`), and 21 repository interfaces (`Interfaces\`) that never leak `IQueryable`.
4. **Database (`Aperture.infrastructure`):** Implements all 21 repositories (`Repositories\`), EF Core `MasterCrmDbContext` and `TenantCrmDbContext` with 32 Fluent API configurations (`Data\Configurations\`), migrations, AES-256-GCM credential encryption (`Security\`), Philippine Time clock (`Time\`), per-tenant connection resolution (`Tenancy\`), and full SQL documentation/scripts/seeds (`Database\`).
5. **Automated Boundary Enforcement (`tools\checks\Check-Layers.ps1`):** Seven automated static rules verify every boundary on every build — `Aperture.domain` has zero external refs, `Aperture.infrastructure` never references `Aperture.api`, all backend folders are PascalCase, no DTO records or `Endpoints\` or `DbContext`/SQL exist in `Aperture.api`, and `Aperture` has no `Controllers\` folder or direct view API calls.

---

## 3. Why Our Database Is Designed This Way

- **Normalized to 3NF (with intentional snapshots documented):**
  - **1NF:** `CustomFields.Choices` (previously pipe-delimited `Canon|Nikon|Sony`) was extracted into `CustomFieldOptions` with `UQ (FieldId, OptionValue)` (D6).
  - **2NF:** Counter sales were split into `Receipts` (sale header: receipt number, customer, branch, date, payment method, staff) and `Purchases` (line items referencing `ReceiptId NOT NULL`), eliminating header duplication across 654 multi-line receipts while keeping per-line voiding and the 200+ `Purchases` count intact (D1).
  - **3NF:** All 12 transitive `*Name` columns (`CreatedByName`, `ResolvedByName`, `AssignedToName`, `EmailOptInBy`, etc.) were dropped and replaced by real foreign keys to a synchronized tenant `Users` table (D2); `Companies.IsActive` was dropped as functionally dependent on `Companies.Status` (D9); lifetime value and risk segments are computed dynamically in `vw_CustomerRisk`, never stored.
  - **Deliberate denormalizations:** `Purchases.ItemName`, `Purchases.CategoryId`, `RetentionActions.RiskReasons`, and `EmailSends` recipient/subject/body are preserved as immutable historical snapshots; `CustomerFieldValues` is a bounded EAV table specifically required by UC-11 (up to 10 store-defined custom fields without `ALTER TABLE`).
- **Real Foreign Keys & Eliminated Polymorphism:** Polymorphic `StatusChanges` (`RecordKind` + `RecordId` with no FK) was replaced by `InquiryStatusChanges` (`InquiryId` NOT NULL FK) and `ComplaintStatusChanges` (`ComplaintId` NOT NULL FK) (D4); free-text `Inquiries.ConvertedReceiptNo` and `Complaints.ReceiptNo` became nullable `ReceiptId` FKs to `Receipts` (D5).
- **Code-Keyed Lookup Tables (D3):** 12 tenant reference tables (`PaymentMethods`, `InquiryChannels`, `InquiryStatuses`, `WaitlistStatuses`, `ComplaintPriorities`, `ComplaintStatuses`, `RetentionStatuses`, `InsightSources`, `EmailSendStatuses`, `CustomFieldTypes`, `CategoryKinds`, `GmailConnectionStatuses`) plus Master's `CompanyStatuses` enforce domain integrity via real FKs visible in the ERD instead of brittle CHECK strings, while keeping exact string codes across the API.
- **Tightened Constraints & Clean Naming:** `Customers.Address` dropped and `ContactNumber` (`09XXXXXXXXX`) / `CustomerCode` constrained `NOT NULL UNIQUE` (D15); `Inventories.QuantityOnHand` narrowed from `decimal(18,2)` to `int NOT NULL` with `CK >= 0` and unused `ReorderLevel` dropped (D8); `CompanyDatabases.CredentialKey` narrowed from `nvarchar(max)` to `nvarchar(60)` (D16); all 4 databases have **0** system-generated `DF__*` constraints (D10a).
- **Strict Multi-Tenant Isolation (LF-R7):** Each tenant has its own SQL Server database and its own SQL login (`db79618`, `db79622`, `db79624`), with credentials encrypted in `MasterCrm.dbo.CompanyDatabases` using AES-256-GCM (`SecretProtector`, `v1:`). Cross-tenant and tenant-to-master queries are denied by SQL Server with **Msg 916** (`Check-Isolation.ps1`), while tenant `Users` enables full intra-database FK integrity without cross-DB joins.

---

## 4. Ten Questions the Professor Is Likely to Ask (Oral Defense Guide)

1. **Q: How is your solution structured as MVC? Where are the Models, Views, and Controllers?**
   **A:** `Aperture` (WinForms) is the **View** layer organized by use case (`Views\<Use Case>\`), with one `*Client.cs` per folder talking over HTTPS to the API; `Aperture.api\Controllers\` is the **only** `Controllers\` folder in the solution (26 thin ASP.NET Core MVC controllers); `Aperture.domain` is the zero-dependency **Model** layer (entities, 154 DTOs, rules, repository interfaces); and `Aperture.infrastructure` is the **Database** layer (21 repositories, EF Core DbContexts, migrations, SQL scripts). Seven automated checks in `Check-Layers.ps1` enforce these boundaries.

2. **Q: Why do you have both `Services\` in `Aperture.api` and `Repositories\` in `Aperture.infrastructure` instead of putting queries in the controllers?**
   **A:** Putting EF Core queries in controllers violates separation of concerns and couples HTTP routing to SQL Server. Our controllers only bind HTTP input, check authorization, and format HTTP status codes; services validate business rules (like date windows, role permissions, and stock limits); and repositories own every `DbContext`, transaction, view query, and stored procedure behind domain interfaces.

3. **Q: Why did you split `Purchases` into `Receipts` and `Purchases` instead of keeping one table?**
   **A:** In the old schema, a 4-item sale repeated `ReceiptNo`, `CustomerId`, `BranchId`, `PurchaseDate`, `PaymentMethod`, and `CreatedBy` four times — a classic 2NF/3NF violation across 654 multi-line receipts. Moving the sale header to `Receipts` eliminates header duplication while keeping `Purchases` as the line table so per-line voiding (`usp_VoidPurchase`) and the 200+ active `Purchases` proof (`214 / 1,665 / 644` rows) remain intact.

4. **Q: If you normalized to 3NF, why does `Purchases` still store `ItemName` and `CategoryId`?**
   **A:** Those are deliberate point-in-time historical snapshots. If a store renames a product or moves it to another category a year later — or sells an ad-hoc service with `ProductId = NULL` — past counter receipts and historical BI category graphs must still reflect what was sold on that day.

5. **Q: Why is `LifetimeValue` not a column on `Customers`?**
   **A:** Lifetime value is a derived aggregate (`SUM(Amount) WHERE IsVoided = 0`). Storing it on `Customers` would violate 3NF and risk stale totals after voids or offline sync. Computing it dynamically in queries and `vw_CustomerRisk` guarantees it is always accurate and always store-wide across branches.

6. **Q: Why did you create a `Users` table inside every tenant database when users already live in `MasterCrm.AspNetUsers`?**
   **A:** SQL Server cannot enforce foreign keys across databases, and our multi-tenant isolation blocks tenant SQL logins from reading `MasterCrm` (`Msg 916`). Maintaining a synchronized tenant `Users` table (keyed by `AspNetUsers.Id` with `BranchId`) restored real foreign keys on all staff-audit columns and let us drop 12 duplicated `*Name` columns (3NF) without breaking isolation.

7. **Q: Why use 12 code-keyed lookup tables instead of `CHECK` constraints?**
   **A:** Code-keyed lookup tables (`PaymentMethods`, `InquiryStatuses`, `InsightSources`, etc.) enforce domain integrity through real foreign keys visible on the ERD, let us constrain previously unconstrained columns like `RetentionActions.InsightSource`, and attach `DisplayName`/`SortOrder` metadata — all while preserving exact string codes in the API JSON.

8. **Q: Isn't `CustomerFieldValues` (EAV) an anti-pattern? Why did you keep it?**
   **A:** We normalized fixed choice lists out of `CustomFields.Choices` into `CustomFieldOptions` (1NF), and deliberately kept `CustomerFieldValues` as a bounded EAV table specifically to satisfy UC-11: store admins must be able to define up to 10 custom customer fields at runtime without running `ALTER TABLE`.

9. **Q: How did you evolve the live databases safely without losing data or breaking the client?**
   **A:** We used the **Expand → Backfill → Switch → Contract** pattern across two separate phases: Phase R6 added all new tables/columns/FKs, backfilled and verified 0 conflicts/orphans, and dual-wrote old columns; Phase R7 backed up every affected table (`Backup_*_R7.sql`), obtained explicit approval per database (`TenantC` first, then `Master`, `A`, `B`), dropped legacy columns/tables, and verified `0` BI differences and `104/104` identical API routes.

10. **Q: How do you prove that one store can never read another store's data?**
    **A:** Each tenant has its own SQL Server database and its own SQL login whose password is encrypted with AES-256-GCM (`SecretProtector`) in `MasterCrm.dbo.CompanyDatabases`. Running `tools\checks\Check-Isolation.ps1` connects as Tenant A's login (`db79618`), confirms it reads its own `dbo.Customers` (45 rows), and proves SQL Server denies cross-database queries to Tenant B (`db79622`) and `MasterCrm` (`db79602`) with **Msg 916**.
