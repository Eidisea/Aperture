# 04 Revision: MVC layers and database design

**For:** the backend agent (Gemini, Google AI Pro).
**From:** Claude (Opus 5.5). Claude wrote `03-backend-handoff.md` (you finished it: tag `backend-done`) and did the frontend phases after it.
**Written:** 2026-12-12. The facts below were checked against the code that day, at commit `e99e3b9` on branch `main`.

**Why this revision exists.** The professor graded the project's **MVC at 79** ("you didn't follow MVC") and its **database structure at 78** ("it seems you didn't take your database classes seriously"). There was no other feedback. The student knows what structure the professor expects:

| Layer | Project |
|---|---|
| Controllers | `Aperture.api` |
| Models | `Aperture.domain` |
| Database | `Aperture.infrastructure` |

Today the code doesn't match that table (section 3). This revision moves the code into those layers and fixes the database design, **without changing what the API answers**. The client and the user's demo must keep working after every phase.

**This reverses a decision.** `audit\REVISION-PLAN.md` decision 5 said "Minimal APIs stay." It no longer stands: the API gets controllers.

**How to use this file:**
1. Read it once.
2. Do R0.
3. End each phase with the safe stop (section 5): a commit, a tag, a short report, then stop until the user types **"go"**.

R1 is a plan only. Nothing in the database changes until the user approves R1. The one exception the user already approved is **R1b**, the deferred customer-fields contract (drop `Customers.Address`). It runs right after R1.

The user's own words are in Appendix A.

---

## 1. Where the code must end up

```
Aperture.api\                     CONTROLLER layer
  Controllers\Auth\                 sign-in, me, change password
  Controllers\Tenant\               one controller per resource: Customers, Inquiries, Sales, ...
  Controllers\Master\               Super Admin: tenants, plans, dashboard, onboarding
  Controllers\PingController.cs, UnsubscribeController.cs
  Services\                         use-case logic: calls repositories and domain rules; no DbContext, no SQL
  Reports\                          PDF builders (they read data through services)
  Auth\, Diagnostics\, Program.cs   token, policies, request log, startup

Aperture.domain\                  MODEL layer (references nothing)
  Entities\                         one class per table
  Models\<Feature>\                 request and response models the controllers take and return
  Rules\                            pure business rules with no I/O (mobile numbers, usernames, status rules, plan rules)
  Interfaces\                       repository interfaces (I<Feature>Repository)

Aperture.infrastructure\          DATABASE layer
  Data\                             MasterCrmDbContext, TenantCrmDbContext
  Data\Configurations\Master\, Data\Configurations\Tenant\   one IEntityTypeConfiguration<T> per table
  Migrations\                       unchanged location
  Repositories\                     every EF query, SaveChanges, stored-procedure call and raw SQL
  Tenancy\, Security\, Time\, Identity\   resolver and factory; SecretProtector; StoreClock; ApplicationUser
  Database\                         ERD, data dictionary, normalization notes, schema scripts, views and procedures, seed

Aperture\ (WinForms client)       VIEW layer: unchanged in this revision
```

One request, end to end: a client view calls the API → a **controller** checks the role and binds the input → a **service** applies the rules (from `Aperture.domain\Rules`) → a **repository** runs the SQL → the controller returns a **model** from `Aperture.domain\Models`.

Project names stay as they are (`Aperture.api`, `Aperture.domain`, `Aperture.infrastructure`). So do the solution file, the launch profiles and the routes.

---

## 2. Your lane

**You may change:**
- `Aperture.api\`, `Aperture.domain\`, `Aperture.infrastructure\`: code, migrations, and the new `Database\` folder.
- `database\`: seed and cleanup scripts, and moving them into `Aperture.infrastructure\Database\` (R8).
- In `tools\`: `checks\*.ps1` (and new check scripts), `Update-AllDatabases.ps1`, `Invoke-AppSql.ps1`, `Seed-*.ps1` and `export_table_backup.py`.
- `docs\`: new outputs go in `docs\revision-mvc-db\`; also `docs\ARCHITECTURE.md` (R8).
- `Aperture.api\Aperture.api.http`, with password placeholders only.

**You must not change:**
- `Aperture\` (the WinForms client), `Shared\BiChartKit.cs`, or the client harnesses (`tools\behtest`, `clickbeh`, `navbeh`, `p8beh`, `p13beh`, `p14beh`, `p15shot`, `r1beh`, `r3beh`, `r4shot`, `r5beh`).
- `audit\`, `ui-check\`, `prompts\` (except committing this file in R0), `.superpowers\`, `handoff.md`.
- `..\..\01 Documentation\`. Propose wording changes in a file instead (R8).
- Values in `appsettings*.json` or user secrets. Never print them, and never commit them.
- Project names, the solution file, NuGet packages (no new package without asking), and the user's processes.

**If a change would need the client to change, don't make it.** Write it in `docs\revision-mvc-db\HANDOFF-TO-CLAUDE.md`.

---

## 3. What Claude found (starting points: verify each one before acting)

### 3.1 MVC

| ID | Finding | Evidence |
|---|---|---|
| M1 | **No controllers.** Every route is a minimal API, mapped by `Map*Endpoints` extension methods in `Aperture.api\Endpoints\` (22 files) and `Auth\AuthEndpoints.cs`. | `Program.cs:181-186` |
| M2 | **The models live in the API project.** 126 records, nearly all of them request and response models, are declared inside endpoint files (95) and service files (26). `Aperture.domain` holds only the entities. | e.g. `InteractionEndpoints.cs` (12 types), `BiEndpoints.cs` (11), `EmailEndpoints.cs` (11), `SalesEndpoints.cs` (10) |
| M3 | **The database code lives in the API project.** Services query `TenantCrmDbContext` directly. The stored-procedure calls are in the API, and so is raw SQL. | `CustomerService.cs` (570 lines), `InteractionService.cs` (476); stored procedures in `Endpoints\Tenant\StockProcedures.cs`; raw SQL in `SyncStamp.cs`, `SalesService.cs`, `OnboardingService.cs`, `RiskEndpoints.cs`, `UserEndpoints.cs`, `MasterEndpoints.cs` and `EmailEndpoints.cs` |
| M4 | **Endpoint files carry logic.** | `EmailEndpoints.cs` (478 lines), `SyncEndpoints.cs` (315), `StoreListEndpoints.cs` (190), `UserEndpoints.cs` (174) |
| M5 | **Folder and namespace casing.** The folders `Aperture.domain\entities`, `Aperture.infrastructure\data`, `services` and `identity` are lowercase, and so are namespaces like `Aperture.infrastructure.services`. C# convention is PascalCase. | |
| M6 | `Aperture.infrastructure\services` mixes tenancy (resolver, factory), security (`SecretProtector`) and time (`StoreClock`). | |
| M7 | **All of the EF configuration is in one place:** `TenantCrmDbContext.OnModelCreating`, 405 lines. | |
| M8 | **Pure rules sit in the API project.** | `Services\MobileNumber.cs`, `Auth\UsernameRules.cs`, and status-transition checks inside services |
| M9 | **The client has its own `Controllers\` folder**, with use-case controllers (`REVISION-PLAN.md` task 3.4). It is outside your lane. `ARCHITECTURE.md` must explain that those are view-side controllers that call the API controllers, so a grader sees one MVC chain. | |

### 3.2 Database

These are what a database instructor looks at first: normal forms, keys and foreign keys, lookup tables, naming, and types.

| ID | Finding | Rule it breaks |
|---|---|---|
| D1 | **`Purchases` holds sale lines, and the receipt is only a grouping value.** `TenantCrmDbContext.cs:290` says "a sale = the Purchases rows sharing one receipt number". `CustomerId`, `BranchId`, `PurchaseDate`, `PaymentMethod`, `ReceiptNo` and `CreatedBy` repeat on every line of a receipt. | 2NF/3NF: these depend on the receipt, not on the line |
| D2 | **Staff references have no foreign key, and every table copies the name.** Columns such as `CreatedBy`, `ChangedBy`, `CountedBy`, `VoidedBy`, `ResolvedBy`, `AssignedToUserId`, `CreatedByUserId`, `SentByUserId` and `EmailOptInBy` hold master `AspNetUsers` ids from another database. Beside them sit name copies: `CreatedByName`, `ChangedByName`, `AssignedToName`, `OutcomeByName`, `SentByName`, and others. `LAB-REQUIREMENTS.md` §6 already lists a tenant `Users` table with `BranchId`. | Referential integrity; 3NF (the name depends on the user id) |
| D3 | **Status and type values are free text guarded by CHECK lists:** `PaymentMethod`, `Channel`, inquiry `Status`, `WaitlistStatus`, complaint `Priority` and `Status`, retention `Status`, `EmailSends.Status`, `CustomFields.FieldType`, `ProductCategories.Kind` and `Companies.Status`. `RetentionActions.InsightSource` and `StatusChanges.FromStatus`/`ToStatus` have no constraint at all. | Domain integrity: no lookup (reference) tables in the ERD |
| D4 | **`StatusChanges` is polymorphic** (`RecordKind` + `RecordId`). It has no foreign key, so a row can point at a record that doesn't exist. | Referential integrity |
| D5 | **Records point at a sale by typed text:** `Inquiries.ConvertedReceiptNo` and `Complaints.ReceiptNo`. | Referential integrity |
| D6 | **`CustomFields.Choices` stores its options as one string separated by `\|`.** `CustomerFieldValues` is entity-attribute-value (EAV) by requirement: UC-11 asks for custom fields with no schema change. Keep it, and justify it. | 1NF (the `Choices` column) |
| D7 | **Uniqueness is missing.** There is no unique index on `Customers.CustomerCode` in `TenantCrmDbContext` (R1b adds it, with `ContactNumber`), and the receipt number isn't unique per branch. Also check `Companies.CompanyCode`, `Branches.BranchName`, and whether the `Products.ProductCode` index is unique. | Entity integrity (candidate keys) |
| D15 | **The deferred customer-fields contract was never applied. The user has approved it: do it in R1b.** `database\cleanup\Contract_CustomerFields_Deferred.sql` (backend Phase 7, revision task 6.1) waited for the client to stop using `Customers.Address`. It has: `handoff.md:653` says the client no longer reads or sends it and always requires the mobile. Its only `Address` uses are for branches. The API still writes `Address` (`CustomerService.cs:227,266`) and returns it in the customer detail (`CustomerService.cs:550`). | Dead column; NOT NULL and unique keys on the customer's identifying fields |
| D8 | **The types don't agree.** `Inventories.QuantityOnHand` and `ReorderLevel` are `decimal(18,2)`, `StockCountLogs` counts are `int`, and `Purchases.Quantity` is `smallint`, though all of them count whole items. `ReorderLevel` and `UnitPrice` appear on no screen (03 §4.1): justify them or drop them. | Data types |
| D9 | **Dead or doubled columns.** `IsSynced` is on the 9 server tables that implement `ISyncTracked`, and the API never reads it: sync state belongs to the client's SQLite. `Companies.IsActive` sits beside `Companies.Status`. Check whether `CompanyDatabases.IsActive` is used. | Redundancy |
| D10 | **Key names follow no one rule:** `CustomFields.FieldId`, `RetentionActions.ActionId`, `RetentionActionTypes.ActionTypeId`, `EmailSends.SendId`, `EmailTemplates.TemplateId`, `TenantSettings.SettingsId`, `GmailConnections.ConnectionId` and `ProductCategories.CategoryId`. The table `Feedback` is singular among plural names. Foreign-key names don't always match the key they point to. | Naming convention |
| D11 | **Time defaults are mixed.** Entity defaults use both `DateTime.Now` and `DateTime.UtcNow`. SQL defaults use `SYSDATETIME()`, which is server time (UTC+01:00), while the API writes store time through `StoreClock` (UTC+08:00). | Consistency |
| D12 | **The documents describe a different database.** `LAB-REQUIREMENTS.md` names `Tenants`, `TenantLogins`, `SuperAdmins`, `Items`, `ItemStock`, `vw_ItemAvailability`, a tenant `Users` table, `usp_TenantLogin`, `ENCRYPTBYKEY`, `TenantSchema.sql` and repositories. The database has `Companies`, `CompanyDatabases`, the `AspNet*` tables, `Products`, `Inventories` and `SecretProtector`, uses EF migrations, and has no `vw_ItemAvailability`, no tenant `Users` and no repositories. A grader who opens SSMS next to the document sees two different designs. | Design and implementation mismatch |
| D13 | **Nothing documents the database.** There is no ERD, data dictionary or schema script in the repository. The 4 procedures and the 1 view exist only as strings inside migrations. | Documentation |
| D14 | **`database\` reads as leftovers.** It is mostly one-off test cleanup scripts and backups named after test sessions (e.g. `Cleanup_TenantB_Phase14Bianca.sql`), next to 1.5 MB generated seed files. | Presentation |

**Keep these. They are good and a grader should see them:**
- 31 named CHECK constraints
- `Restrict` deletes, for append-only history
- filtered unique indexes (one pending retention action per customer; the unsubscribe token)
- `vw_CustomerRisk`
- the stock procedures, which run in transactions
- one database and one SQL login per tenant (Check-Isolation passes), with tenant credentials encrypted in master

---

## 4. Rules

### 4.1 The API answers must not change

The client's DTOs are written by hand (`Aperture\Models\CrmDtos.cs`, read by Newtonsoft), so the API contract is frozen. Keep all of these the same:
- route paths and verbs
- query parameter names and their defaults
- JSON field names, types and the order of fields
- status strings (`"Open"`, `"Converted"`, `"BASIC"` …) and date formats
- status codes
- the `{ items, total }` shape
- ProblemDetails with `detail`, plus the `errors` map where there is one today
- file names and content types of the PDFs, and the HTML unsubscribe page
- the offline payloads that `POST /tenant/sync` accepts

A new extra field is allowed only if section 5's comparison names it with a reason. The safe stop proves all of this.

**One exception, approved by the user (R1b):** the `address` field leaves the customer request bodies and the customer detail response. The client no longer reads or sends it. The API must still accept an older queued payload that carries `address`: System.Text.Json ignores unknown fields, so don't turn on `UnmappedMemberHandling.Disallow`.

### 4.2 Move code; don't rewrite it

- Move each LINQ query and each SQL string **as it is**. Every request must keep the same number of SQL statements as at R0 (the request log prints `{statements} stmts`), with the same transactions and the same number of DbContexts. Home opens three contexts at once on purpose (PERF-06).
- **A transaction never spans two repositories.** A use case that writes several tables in one transaction gets one repository method (for example, recording a sale).
- **Repository interfaces never return `IQueryable`.** They return lists, models or `Paged<T>`. `ToPagedAsync` and `ToPageItemsAsync` move to `Aperture.infrastructure\Repositories`, and `Paged<T>` moves to `Aperture.domain\Models\Common`.
- `Aperture.domain` references no package and no project. `Aperture.infrastructure` references only `Aperture.domain`. `Aperture.api` references both.

### 4.3 Database changes

- Each approved change goes in four steps: **expand** (new tables and columns) → **backfill** → **switch the code** → **contract** (drops, renames, NOT NULL on existing data, narrowing).
- **Expand happens in R6. Contract happens only in R7,** after the user's yes for each database. The only exception is R1b, which the user approved directly.
- In R6 the new code still writes the old columns too, so a build from the R5 tag still runs on the R6 schema.
- Apply to `TenantC_Aperture` first, then master, A and B. Every migration has a working `Down()`. A view or procedure that reads a changed table is updated in the same migration (`CREATE OR ALTER`), and `Down()` restores the old text.
- **Before rewriting or dropping anything,** back up the affected tables with `tools\export_table_backup.py`, and show the row counts.
- **A backfill that finds a conflict stops for the user.** Conflicts are: receipt lines that disagree on customer, date or payment; orphan ids; duplicates under a new unique key; fractional quantities.
- **Every change cites the rule it fixes** (section 3.2). **Every finding you don't fix gets a defense line** in the plan's "Considered, not changed" list. The student must defend the design in person.
- **Keep the professor's requirements:**
  - CRM, not ERP: no supplier, purchase order, invoice, ledger or tax tables
  - relative recency (`TenantSettings`, `vw_CustomerRisk`)
  - `BranchId` on the core tables
  - store-defined lists (UC-11)
  - lifetime value is calculated, never stored
  - 200+ `Purchases` rows per tenant, counted as `SELECT COUNT(*) FROM dbo.Purchases WHERE IsVoided = 0`
  - exactly 6 graphs
- The seed generators (`database\seed\make_seed_tenant*.py`) must produce the new structure. Prove this by reseeding **tenant C only**. Reseeding A or B needs the user's yes.

### 4.4 These rules from `03-backend-handoff.md` still apply

- **§4.4: secrets, logins and ports.** Demo users only. Never print secrets. Test APIs on 7199 and 7198; never touch 7117 or the user's processes. Build only with `Build-All.ps1`. Nothing outward. One commit per phase, or per task, and no push, amend, reset or force.
- **§4.5: efficiency.** Use scripts for mechanical moves, search instead of reading whole folders, and keep chat reports to 12 lines with the details in files.
- **On Windows,** a case-only folder rename needs two steps: `git mv entities entities_tmp`, then `git mv entities_tmp Entities`.

---

## 5. The safe stop (every phase ends with this)

Save each step's output in `docs\revision-mvc-db\rN\`, with no secrets and no customer names, mobiles or emails.

1. **Build.** Run `Build-All.ps1`: 0 errors, and no new warning. If an allowed baseline warning moves with its file (e.g. CS8604 in `CustomerEndpoints.cs`), update the allowed list to the new file name and say so. Fixing the warning is better.
2. **Migrations.** Apply them in the 4.3 order, before steps 4 and 5.
3. **Test API.** Run `Start-TestApi.ps1 -Port 7199`.
4. **Numbers.** Run `Compare-BiSummary.ps1 -Ref mvcdb-r<N-1>`. Expect 0 differences. The reference is the previous phase's tag: R1b compares with `mvcdb-r1`, and R2 with `mvcdb-r1b`.
5. **Same answers.** Restart 7198 from the reference build Compare-BiSummary just made (`Start-TestApi.ps1 -Port 7198 -Source <scratch>\ref-build\<short sha>`). Then:
   - **Routes:** `dotnet run --project Aperture.api -- list-routes` (added in R0) on both builds. The diff must be empty.
   - **GET answers:** `Compare-Get.ps1 -CasesFile tools\checks\get-cases.txt` (added in R0). Expect identical answers, apart from the paths on the R0 noise list.
   - **Errors:** `Compare-Errors.ps1` (R0) gives the same status, `detail` and `errors` keys.
   - **Statements:** each GET case runs the same number of SQL statements as at R0.
   - **Checks:** `Check-SignIn`, `Check-Home`, and every `Check-*.ps1` for an area the phase touched. Refactor phases (R2 to R5) touch every area, so run them all.
   - **Sync:** `Check-Sync` writes rows to tenant B. Run it only when sync code moved or changed, and then run its cleanup script.
6. **Client regression.** Run `Invoke-Regression.ps1`. It must match R0: today that is 18 of 19, the only failure "date filter (This month)". Check-Email's 3 known failures come from tenant B's Gmail state, and must also match R0.
7. **Layers.** From R2 on, run `Check-Layers.ps1` (written in R2). It passes for every layer the phase finished.
8. **Stop the test APIs** (7199 and 7198), and nothing else.
9. **Commit and tag** `mvcdb-r<N>`. `git status` shows only files in your lane, with no `scratch\` and no `SESSION_HANDOFF.md`.
10. **Report and stop.** At most 12 lines in chat: what changed, each step's result with numbers, any named differences, and the open questions. Then wait for "go".

R0 and R1 change no product code, apart from R0's `list-routes` command. Their safe stop is steps 1, 3, 4 (`-Ref HEAD`), 6, 8, 9 and 10.

---

## 6. Phases

### R0: Baseline (no product change)

- [ ] Commit this file. Tag the current `HEAD` `mvcdb-start`.
- [ ] Add a `list-routes` command to `Program.cs`, in the same style as `protect-tenant-credentials`.
  - Put it after the `Map*` calls and before `StartAsync`.
  - Read `((IEndpointRouteBuilder)app).DataSources`.
  - Print one sorted line per route: method, pattern (normalized: no leading slash), policy or `anonymous`.
  - It must make no database call.
- [ ] Write `tools\checks\get-cases.txt`, with **every GET route** and realistic parameters. Cover:
  - `manager2` (tenant B), an AdminClient, a tenant C branch user, and `superadmin`
  - list routes with `q`, `page`, `size`, `sortBy` and `branchId`
  - each report
  - `bi/summary` over the last 12 months
- [ ] Add `-CasesFile` to `Compare-Get.ps1`. Run it with both ports on the same build to find the paths that change between calls (times, tokens), and save them as its ignore list.
- [ ] Write `Compare-Errors.ps1`, which compares status, `detail` and `errors` keys for about 15 bad requests:
  - bad `page`
  - unknown id → 404
  - another branch → 403
  - Staff on a Manager route → 403
  - invalid body → 400 with `errors`
  - expired or suspended store
  - Use no request that writes when it is valid.
- [ ] Record each GET case's SQL statement count from the request log.
- [ ] **Schema inventory** of all 4 databases, read-only through `Invoke-AppSql.ps1`:
  - tables with row counts
  - columns (type, null, default)
  - primary, foreign and unique keys
  - CHECK constraints
  - views and procedures with their definitions
- [ ] Generate `dotnet ef migrations script --idempotent` for both contexts.
- [ ] Run every read-only `Check-*.ps1`, and record the known failures.
- [ ] Write `docs\revision-mvc-db\BASELINE.md`.

### R1: The plan (plan only; stop for approval)

Write `docs\revision-mvc-db\PLAN.md` with these sections:

1. **Move map.** Every `.cs` file in the three projects: its current path, its new path, its layer and its new namespace. Namespaces follow folders, in PascalCase, with the root namespaces `Aperture.Api`, `Aperture.Domain` and `Aperture.Infrastructure` (set `<RootNamespace>`; the project and assembly names stay).
2. **Controller map.** Every route (from `list-routes`): controller and action, policy, filters and metadata, and the current `file:line`. Name controllers after resources, like the routes. Give each controller a one-line summary naming its use case (UC-01 to UC-12).
3. **Repository map.** Every service or endpoint method that touches a DbContext, stored procedure or raw SQL: the repository method it becomes, and the transaction it keeps.
4. **Database review.** One row per finding (D1 to D14, plus anything else you find; D15 is already approved and runs in R1b), with:
   - tables and columns
   - the rule it breaks
   - evidence: counts and shapes, no personal data
   - the fix
   - the steps: expand, backfill, contract
   - API effect (must be "none")
   - seed effect
   - risk and size
   - **recommendation: Do, Optional or Don't**, with one defense line for the student

   Ideas to weigh, not orders:
   - **D1:** a receipt header table (e.g. `Receipts`: receipt number, customer, branch, date, payment method, created by), with `Purchases` kept as the line table holding `ReceiptId`, so the 200+ `Purchases` proof is unchanged. Say whether voids stay per line (today's behavior). Measure the customer list and customer panel timings.
   - **D2:** a tenant `Users` table (Identity user id as key, username, full name, role, `BranchId`, `IsActive`). Keep it in step from user create, edit and deactivate, and from `IdentitySeeder`. Backfill it from master for that company. Former users become inactive rows, named from the existing name copies. Add the foreign keys in R6; drop the name copies in R7, with the API joining for names.
   - **D3:** lookup tables keyed by the same code strings. Existing values stay valid, and the API doesn't change.
   - **D4:** one status history table per parent, each with a foreign key, or two nullable foreign keys plus a CHECK.
   - **D10:** pick one convention (plural tables, `<Singular>Id` keys, foreign keys named like the key they point to, `PK_`/`FK_`/`UQ_`/`CK_`/`IX_`/`DF_` constraint names) and list every rename.
5. **Before and after ERD** (Mermaid `erDiagram`) for master and for a tenant.
6. **Documented vs built (D12).** One row per name in `LAB-REQUIREMENTS.md`, with a recommendation: change the database, or change the document's wording. The user decides.
7. **Considered, not changed,** each item with its defense line.
8. **Phase sizes,** and anything that needs the user.

Then stop. The user answers with the IDs to do. Only approved IDs go into R6 and R7.

### R1b: Apply the deferred customer-fields contract (D15; already approved by the user)

Run this after the user's "go" on R1, whatever IDs they pick. It goes before the refactor, so the moves in R2 to R5 carry the change with them.

- [ ] **Preconditions,** read-only, on C, A and B:
  - `tools\checks\customer-data.sql` reports 0 for `NullOrEmptyMobile`, `NonNormalizableMobile`, `DuplicateMobileGroups` and `DuplicateCodeGroups`.
  - The longest value fits each new size: `CustomerName` ≤ 200, `CustomerCode` ≤ 20, `ContactNumber` ≤ 11, `EmailAddress` ≤ 256.
  - **If anything isn't 0 or doesn't fit, stop and ask.** Fixing data (e.g. with `Normalize_CustomerMobiles.sql`) needs the user's yes.
- [ ] **Back up and count.** Count the customers with a non-empty `Address` in each tenant. Back up `Customers` with `tools\export_table_backup.py` into `database\cleanup\backup\`.
- [ ] **Code:**
  - Remove `Address` from the `Customer` entity, from its configuration (`TenantCrmDbContext.cs:96`), from the customer create, update and sync request models, from `CustomerService.cs:227,266`, and from the customer detail response (`CustomerService.cs:550`).
  - **`Branches.Address` and `BranchView.Address` stay. Don't touch them.**
  - Configure the new limits:
    - `CustomerName`: `HasMaxLength(200).IsRequired()`
    - `CustomerCode`: `HasMaxLength(20).IsRequired()`
    - `ContactNumber`: `HasMaxLength(11).IsRequired()`
    - `EmailAddress`: `HasMaxLength(256)`
    - unique indexes on `ContactNumber` and on `CustomerCode`
    - an index on `CustomerName`, unless the R0 inventory shows one already exists (PERF-15)
- [ ] **Migration.** Write a tenant migration `CustomerFieldsContract` that matches the planned DDL in `Contract_CustomerFields_Deferred.sql`. `Down()` adds back `Address nvarchar(200) NULL` and reverses the rest. Only the backup can bring the address values back.
- [ ] **Nothing else may name `Customers.Address`:** no view, procedure, raw SQL, seed generator (`make_seed_tenant*.py`) or generated seed file. Search the big `Seed_*.sql` files; don't open them.
- [ ] **Apply in order.**
  1. Apply to `TenantC_Aperture` first. Run `Check-CustomerPanel`, `Check-RevisionApi`, `Check-Picks` and `Check-Consent` against C.
  2. Show the user the Address counts and the backup paths for A and B, and wait for one yes: dropping the column deletes those values.
  3. Apply to A and B.
- [ ] **Mark the script done.** Replace the notice in `Contract_CustomerFields_Deferred.sql` with a line saying it was applied as migration `CustomerFieldsContract`, and the date.
- [ ] **Safe stop.**
  - `Compare-Get` may differ only by the `address` field in the customer detail. Name that difference.
  - Run `Check-Sync` (the sync request model changed), then its cleanup.
  - Tag `mvcdb-r1b`.
  - In the report, say that **builds from tags before `mvcdb-r1b` (including `backend-done`) can no longer run against the tenant databases**, because EF would read `Address`.

### R2: Layer skeleton and naming (no behavior change)

- [ ] Rename folders to PascalCase:
  - `entities` → `Entities`
  - `data` → `Data`
  - `identity` → `Identity`
  - split `services` into `Tenancy\`, `Security\` and `Time\`
- [ ] Namespaces follow the folders, as in the R1 move map. Update `using` lines everywhere, including the migration `Designer` files.
- [ ] Split each context's `OnModelCreating` into `IEntityTypeConfiguration<T>` classes under `Data\Configurations\Master\` and `\Tenant\`. Apply them explicitly per context: `ApplyConfigurationsFromAssembly` would apply tenant configurations to master too.
- [ ] Proof: `dotnet ef migrations add R2Check` for both contexts gives an **empty** `Up()` and `Down()`. Then `migrations remove`. Never ship a migration that drops or recreates tables.
- [ ] Write `tools\checks\Check-Layers.ps1`, with one check per rule, each reported as PASS or FAIL:
  - `Aperture.domain` has no package or project reference, and no `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore` or `System.Data` usings
  - no `DbContext`, `Microsoft.EntityFrameworkCore`, `SqlConnection`, `FromSql`, `ExecuteSql` or `SqlQuery` in `Aperture.api\Controllers` or `Aperture.api\Services` (`Program.cs` registration is allowed)
  - no `Endpoints\` folder in `Aperture.api`
  - no request or response types declared in `Aperture.api`
  - `Aperture.infrastructure` doesn't reference `Aperture.api`
  - all folder names in the three projects are PascalCase

  Checks for later phases may fail until then; the report says which.

### R3: Models into `Aperture.domain`

- [ ] Move every request and response type that crosses the controller boundary into `Aperture.domain\Models\<Feature>\`:
  - features: `Common`, `Auth`, `Customers`, `Interactions`, `Sales`, `Stock`, `Retention`, `Bi`, `Reports`, `Settings`, `StoreLists`, `Users`, `Branches`, `FollowUps`, `Home`, `Sync`, `Email`, `Master`
  - keep type names, property names and property order
- [ ] Projection records used only inside a query stay private, and move with the query in R5.
- [ ] Move pure rules to `Aperture.domain\Rules\`: `MobileNumber`, `UsernameRules`, status-transition checks, and the plan order (Basic < Standard < Premium). Move `AppRoles` to `Aperture.domain` if `Check-Layers` allows it. `IsStandardOrUp(ClaimsPrincipal)` stays in `Aperture.api\Auth`, calling the domain rule.

### R4: Controllers

Replace every `Map*Endpoints` method with controllers in `Aperture.api\Controllers\`, as in the R1 controller map. Then delete `Endpoints\`.

- **Controllers stay thin:** bind, authorize, call a service, return `ActionResult<T>`. No LINQ, no DbContext.
- **Put shared helpers on a base class** (`TenantControllerBase`): company id, `Actor`, branch scope, and the problem helpers.
- **Copy every gotcha below.** Each has broken this kind of move before:
  1. **JSON:** controllers don't read `ConfigureHttpJsonOptions` (`Program.cs:115`). Add `AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles)`, plus anything else set there.
  2. **Automatic 400s:** `[ApiController]` answers bad input itself. Set `ApiBehaviorOptions.InvalidModelStateResponseFactory` so these responses match today's status and ProblemDetails (`detail`, `errors`). `Compare-Errors.ps1` proves it.
  3. **Status results:** `[ApiController]` turns a bare `NotFound()` or `Conflict()` into a ProblemDetails without `detail`. Return `Problem(detail: …, statusCode: …)` wherever today's code returns a message.
  4. **Binding names:** `q`, `page`, `size`, `sortBy`, `sortDir`, `branchId`, `from`, `to`, `scope`, `countsOnly`, `kind` and the rest stay exactly as they are. Use `[FromQuery(Name = "...")]` where the C# name differs. Defaults stay the same.
  5. **Route constraints and parameter names** (`{id:int}`) stay the same.
  6. **Policies:** keep them. Keep the fallback policy, and keep `[AllowAnonymous]` on `/ping`, `/auth/login`, `/unsubscribe`, and OpenAPI in Development.
  7. **Metadata:** every `.Add*Filter`, `.With*`, `.Require*`, rate limit or cache call in a `Map*` method becomes an attribute or a filter.
  8. **Created responses:** `Results.Created` keeps its status code, body and `Location` header.
  9. **Files:** the PDF file results keep their content type and file name. The unsubscribe HTML keeps its content type.
  10. **Sync:** `/tenant/sync` accepts the same older queued payloads. Run `Check-Sync` and its cleanup.
  11. **Compression:** the path rule in `Program.cs:175` stays as it is.
- [ ] `list-routes` before and after: the same lines.

### R5: Repositories (database code into infrastructure)

- [ ] Move every EF query, `SaveChanges`, stored-procedure call (`StockProcedures.cs`, `SyncStamp.cs`) and raw SQL out of `Aperture.api` into `Aperture.infrastructure\Repositories\<Feature>Repository.cs`. Their interfaces go in `Aperture.domain\Interfaces\`.
- [ ] Services keep the rules and call repositories. Repositories get the tenant context the same way the service does today (`ITenantDbContextFactory`), with the same number of contexts.
- [ ] Commit one feature group at a time:
  - (a) store lists, settings, branches, users
  - (b) customers, interactions, follow-ups, home
  - (c) sales, stock, sync
  - (d) BI, risk, reports, retention, email
  - (e) master, onboarding, identity seeding
- [ ] Run one safe stop at the end. `Check-Layers.ps1` must pass every rule.

### R6: Database changes, expand only (approved IDs only)

For each approved ID:
- [ ] Write the migration (expand), with the backfill and counts before and after, applied in the 4.3 order.
- [ ] Switch the repositories to the new structure, and keep writing the old columns until R7.
- [ ] Update the views and procedures in the same migration.
- [ ] Update the seed generators, and prove them on tenant C.
- [ ] Check that the counts reconcile:
  - line totals per receipt are the same as before
  - 0 orphans under each new foreign key
  - 0 duplicates under each new unique key
  - BI numbers unchanged (tenant B, and tenant C before and after its reseed)

### R7: Contract (the user's yes for each database; C first)

- [ ] Show the drops, renames, NOT NULLs and narrowings for that database, with row counts. Back up the affected tables. Wait for the yes.
- [ ] Apply it. Update the views, procedures, seeds and the raw SQL in repositories.
- [ ] `migrations script` shows only the intended changes.
- [ ] Report that **builds from tags before `mvcdb-r7` can no longer run on this schema.** Rolling back now means a restore from the backups, which the user does.

### R8: Database documentation, the `database\` folder, and `ARCHITECTURE.md`

- [ ] `Aperture.infrastructure\Database\`:
  - `README.md`:
    - how the databases are built (migrations), seeded and checked
    - the naming convention and the time rule
    - multi-tenancy and isolation (a SQL login per tenant; credentials encrypted in master)
    - a section "Names in the lab documents" (D12)
  - `ERD.md`: Mermaid `erDiagram` for master and tenant, with cardinalities. Mark the views.
  - `DATA-DICTIONARY.md`: every table, with its purpose (UC or requirement) and every column (type, null, default, key, constraint, meaning).
  - `NORMALIZATION.md`: 1NF, 2NF and 3NF for each table, and each deliberate denormalization with its reason. For example, `Purchases.ItemName` is the name at the time of sale, `vw_CustomerRisk` is computed, and lifetime value is never stored.
  - `Scripts\MasterSchema.sql` and `Scripts\TenantSchema.sql` (the name the lab document uses), generated from the migrations.
  - `Scripts\Views\*.sql` and `Scripts\StoredProcedures\*.sql`: the current definitions, read from tenant C, which must match the migrations.
  - `Seed\`: the seed generators and scripts, moved from `database\seed\`, with `tools\Seed-*.ps1` and every other path updated.
  - `Maintenance\`: the scripts worth keeping (resets, mobile normalization).
- [ ] **One-off test cleanup scripts and backups:** list them and propose moving them to an archive outside the repository. **Ask before moving or deleting anything.**
- [ ] `docs\ARCHITECTURE.md`:
  - the layer map from section 1
  - a table: UC-01 to UC-12 → client view folder → API controller → service → repository → tables
  - one request walked through every layer, with file paths (record a sale)
  - how the client's own `Controllers\` fit (M9)
- [ ] `docs\revision-mvc-db\LAB-DOC-CHANGES.md`: the wording changes for `LAB-REQUIREMENTS.md` the user approved in R1, ready to paste.

### R9: Close

- [ ] Run the full safe stop and tag `mvcdb-done`.
- [ ] Write `docs\revision-mvc-db\REPORT.md`:
  - before and after: the folder tree, and counts of controllers, models moved, repositories, tables and constraints added or removed
  - "How our MVC works," in 5 bullets
  - "Why our database is designed this way": normal forms, keys, lookups, constraints and isolation
  - 10 questions the professor is likely to ask, each with a short answer
- [ ] Write `docs\revision-mvc-db\HANDOFF-TO-CLAUDE.md`:
  - anything the client might need (expected: nothing)
  - docs that are now stale (e.g. `handoff.md`'s layout section)
  - a submission list of folders the user may want to leave out of the zip: `prompts\`, `audit\`, `ui-check\`, `.superpowers\`, `scratch\`, `publish\`, `SESSION_HANDOFF.md`. The user decides.

---

## 7. Output files

| File | Written in |
|---|---|
| `docs\revision-mvc-db\BASELINE.md` | R0 |
| `docs\revision-mvc-db\PLAN.md` | R1 |
| `docs\revision-mvc-db\rN\` (evidence for each phase) | each phase |
| `tools\checks\get-cases.txt`, `Compare-Errors.ps1`, `Check-Layers.ps1` | R0, R2 |
| `Aperture.infrastructure\Database\` (README, ERD, data dictionary, normalization, scripts, seed) | R8 |
| `docs\ARCHITECTURE.md`, `docs\revision-mvc-db\LAB-DOC-CHANGES.md` | R8 |
| `docs\revision-mvc-db\REPORT.md`, `HANDOFF-TO-CLAUDE.md` | R9 |

---

## 8. Stop and ask (one short question) when

- a database change wasn't approved in R1, or a contract step is next (R7, for each database)
- a backfill finds conflicts, orphans, duplicates or fractional quantities, or one of R1b's preconditions isn't 0
- a change would alter a JSON field, a route, a status code, the BI numbers, or a request's SQL statement count
- something would need the client to change
- you want to move or delete files out of the repository, edit `01 Documentation`, rename a project or the solution, or add a package
- a check that passed at R0 fails, and two tries haven't fixed it
- the user says time is short: then offer to write R8's ERD and data dictionary for the current schema right after R1

---

## Appendix A: the user's words (verbatim)

> i need a new revision prompt for gemini neon because my prof graded my mvc 79 cuz i didnt follow mvc and graded my database structure as 78 and told me that i seemed like i didnt take my database classes seriously and did not give me other feedback other than that so i dont really know what to improve from there, but what i do know is that the structure of our mvc is that the controllers should be in the aperture.api, models are in the aperture.domain, and the database are in aperture.infrastructure
