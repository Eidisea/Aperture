# 03 Backend handoff: Final Lab backend and CRM architecture cleanup

**For:** the backend agent (Gemini, Google AI Pro).
**From:** Claude (Opus 5.5). Claude did the audit and revision phases 0 to 4 and 8, and will do the frontend (the WinForms client) after you.
**Written:** 2026-12-11. The facts below were checked against the code on that day, at commit `f127e0b` on branch `main`.

**How to use this file:**
1. Read this whole file once.
2. Do Phase 0.
3. End each phase with the safe stop (section 5): a commit, a short report and a stop until the user types **"go"**.

**What you need:** a terminal on the user's Windows laptop, with PowerShell, the .NET 10 SDK, Python and git. If you can't run commands there, do Phase 1 from the code alone, and say which checks you couldn't run.

The user's own brief is in Appendix A, word for word. This file adapts it to this codebase and to the professor's requirements, and adds the rest of the Final Lab.

---

## 1. Your role and your lane

Act as a Principal .NET Solutions Architect and Enterprise CRM Domain Specialist. You own the **backend only**.

**You may change:**
- `Aperture.api\`, `Aperture.domain\`, `Aperture.infrastructure\`: code and migrations.
- `database\`: seed and cleanup scripts.
- `tools\`, but only these:
  - `tools\checks\*.ps1`
  - `tools\Update-AllDatabases.ps1`, `tools\Invoke-AppSql.ps1`
  - `tools\Seed-*.ps1`
  - new API-side check scripts
- `docs\backend\`: new; your outputs go here.
- `Aperture.api\Aperture.api.http`: the route list, with password placeholders only.

**You must not change:**
- `Aperture\`: the WinForms client (Views, Controllers, Models, Services, Themes). Claude does the frontend.
- `Shared\BiChartKit.cs`: the client compiles it too.
- The client harnesses: `tools\behtest`, `clickbeh`, `navbeh`, `p8beh`, `p13beh`, `p14beh`, `p15shot`, `r1beh`, `r3beh`, `r4shot`, `r5beh`.
- `audit\`, `ui-check\`, `prompts\` (except committing this file in Phase 0), `.superpowers\`, `handoff.md`.
- Anything in `..\..\01 Documentation\` without asking.
- Values in `Aperture.api\appsettings.json` or `appsettings.Development.json`. Both are git-ignored and hold passwords. Never print them, and never commit them.

**If a backend change would need a client change to keep working, don't make it.** Write it under "Needs the frontend first" in `docs\backend\FRONTEND-HANDOFF.md` (section 7). Claude does it later.

---

## 2. Project facts

### Layout

APP = `C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM`. Solution: `Aperture CRM.slnx`.

| Project | What it is |
|---|---|
| `Aperture` | WinForms client, .NET Framework 4.7.2.<br>- DTOs are written by hand in `Aperture\Models\CrmDtos.cs` and read with Newtonsoft.Json, which ignores unknown JSON fields.<br>- Offline queue in SQLite, replayed through `POST /tenant/sync`.<br>- Plan and role gating in `Aperture\Services\Features.cs`. |
| `Aperture.api` | .NET 10 minimal API: JWT, and ASP.NET Identity with its users in master.<br>- JSON is camelCase (web defaults) with `ReferenceHandler.IgnoreCycles` (`Program.cs:106-107`).<br>- Responses are compressed except under `/auth` (PERF-08).<br>- Errors are ProblemDetails with `detail` (`Results.Problem`). |
| `Aperture.domain` | Entities, in `entities\`. |
| `Aperture.infrastructure` | EF Core 10: `MasterCrmDbContext`, `TenantCrmDbContext`, migrations, the stored procedures, the risk view `vw_CustomerRisk`, `services\SecretProtector.cs` (AES-256-GCM) and `services\StoreClock.cs` (the store's "today"). |

### Route groups

| Group | Who can call it |
|---|---|
| `/auth` (`login`, `me`, `change-password`) | Anyone |
| `/tenant/...` | Policy `TenantUser`, with the company taken from the token |
| `/tenant/users` | `AdminClient` |
| `/tenant/email/...` | As set in `EmailEndpoints.cs` |
| `/companies`, `/company-databases` | `SuperAdmin` |
| `/unsubscribe` | Anonymous |

### Roles, plans and contracts

- **Roles:** Staff, Manager, AdminClient and SuperAdmin.
- **Plans:** BASIC, STANDARD and PREMIUM. The server's plan gate is `AppClaims.IsStandardOrUp(u)`. There is no Premium helper yet.
- **List contract:** every list takes `q`, `page` and `size`, and returns `{ "items": [...], "total": n }`. `page` starts at 1. `size` defaults to 25, with a maximum of 100; pickers use 8. The helpers `Paged<T>`, `ToPagedAsync` and `ToPageItemsAsync` are in `Aperture.api\Endpoints\Tenant\TenantApi.cs`.
- **The store's date:** use `StoreClock` for every "today" or "this month". Don't use `DateTime.Now` or SQL `GETDATE()`: the database server runs on UTC+01:00, and the store is in the Philippines, at UTC+08:00.

### Databases

All databases are on MonsterASP, over the internet, at about 280 ms a round trip. Every SQL statement costs that, so count statements.

| Database | What it holds |
|---|---|
| Master | Identity users, companies, plans and subscriptions |
| `TenantA_Aperture` | COMP001 "Shutter Corner", Basic |
| `TenantB_Aperture` | COMP002 "Lens & Light", Standard. The demo tenant; its numbers are the reference. |
| `TenantC_Aperture` | Premium. 19 tables and 1 test customer, as counted on 2026-12-06. Its Final Lab data is not seeded yet. |

### Migrations

- **Tenant:** `dotnet ef migrations add <Name> --context TenantCrmDbContext --project Aperture.infrastructure --startup-project Aperture.api --output-dir Migrations/TenantCrmDb`
- **Master:** `--context MasterCrmDbContext`, with the output in `Migrations/`.
- **Apply:** `tools\Update-AllDatabases.ps1` updates master, A, B and C in that order. It has no way to pick one database yet; you add one in Phase 3.

### Revision state

The revision follows `audit\REVISION-PLAN.md`.

| Phase | State |
|---|---|
| 0 to 4, and 8 (retention email) | Done |
| 5 (theme) | Pending. Frontend; Claude does it. |
| 6 (screens, copy, fields) | Pending. Its backend parts are yours (Phase 7 below). |
| 7 (dashboard drill-down) | Pending. Its backend parts are yours (Phase 7 below). |
| 9 (regression and docs) | Pending |

The decisions in that plan's "Decisions" section stand. In particular:
- Decision 5: minimal APIs stay; services go behind them.
- Decision 10: the repeat customer rate definition.
- Decision 11: customer deactivation is for Manager and Admin Client only.
- Decision 12: `SecretProtector` instead of ASP.NET Data Protection.

### Final Lab status

These requirements are from `LAB-REQUIREMENTS.md` §5.

| Req | What exists | What is missing |
|---|---|---|
| LF-R1 Branching | - `Branches` table (`BranchId`, `BranchName`, `Address`, `IsActive`)<br>- `BranchId` on Customers (home branch), Inquiries, Complaints, Feedback, Purchases, RetentionActions and Inventories<br>- `ApplicationUser.BranchId` and the `branch_id` claim; new records take the signed-in user's branch | - No branch routes<br>- `UserCreate(Username, FullName, Role)` has no branch<br>- `IdentitySeeder` sets `BranchId = 1` for everyone<br>- No `branchId` filter on lists, `bi/summary`, `home` or the reports<br>- Manager and Staff are not limited to their branch. `GetBranchId` is used only for new records and stock. |
| LF-R2, LF-R3 Plan gating | `IsStandardOrUp` on the server and `Features.cs` on the client | A Premium gate for the branch routes |
| LF-R4 Master panel | - The `SuperAdmin` role and policy<br>- `POST /companies` and `POST /company-databases`, which bind the EF entities straight from the request body (mass assignment) and have no caller | Tenant list and detail, editing plan and subscription, suspend and reactivate, the plan list, one-step onboarding |
| LF-R5 Master BI | Nothing | A platform dashboard from master only |
| LF-R6 Subscriptions | - `Company.PlanCode`, `Status` (Active or Suspended), `SubscriptionStart` and `SubscriptionEnd`<br>- Sign-in refuses an inactive, suspended or expired store (`AuthEndpoints.cs:83-85`) | Routes to change them. A token already issued keeps working until it expires. |
| LF-R7 Isolation | - One database and SQL login per tenant<br>- `SecretProtector` exists | - Tenant SQL passwords still come from configuration `TenantCredentials:{CredentialKey}:UserId/Password` (`TenantDbContextFactory.cs`), not encrypted in master<br>- No isolation proof script<br>- No provisioning |
| §7 Sample data | Seeds for A and B (`database\seed\make_seed_tenantB.py`, `tools\Seed-TenantB.ps1`) | Tenant C: 3 branches, 100 customers, 380+ purchases, 240 inquiries, 70 complaints and 150 feedback, dated relative to today, with the planted patterns |

---

## 3. Read first, in this order

Read only what each phase needs. Search big files instead of loading them whole.

1. This file.
2. `..\..\01 Documentation\LAB-REQUIREMENTS.md`: §5 (Final Lab), §6 (technical rules), §7 (sample data) and §8 (open questions).
3. `audit\REVISION-PLAN.md`: "Global constraints", "Decisions", phases 6 and 7, and "Won't do".
4. `handoff.md`: "How the code is laid out" (the first 85 lines) and the migration table.
5. `audit\baseline\phase-4-after\README.md`: what the speed phase already fixed. Don't redo it.
6. `audit\AUDIT-REPORT.md`: §0, and the findings table rows for the IDs in your current phase only. The file is 131 KB.
7. `..\..\01 Documentation\DESIGN-JUSTIFICATION.md`: §2.3 (the CRM/ERP boundary) and §4.3 (cross-cutting decisions), before you propose any new entity.

---

## 4. Rules

### 4.1 Scope: the professor's requirements beat enterprise CRM habits

- **CRM, not ERP.** No supplier, purchase order, invoice, ledger or tax tables. `UnitPrice`, `ReorderLevel` and supplier fields appear on no screen and no report.
- **Exactly 6 graphs** on the dashboard and in the BI PDF, each of a different chart type. Don't add graph data that implies a seventh.
- **No new field without a reason.** The student was criticized for unjustified fields. A new column or DTO field must name the use case (UC-01 to UC-12), the requirement (L1/L2/LF-R) or the KPI or graph that reads it. Otherwise it goes in "considered, not added".
- **Keep the business rules.** Relative recency (`vw_CustomerRisk`, `TenantSettings`), plan gating, the `BranchId` rules, locked PDFs, store-defined lists (UC-11), availability rather than inventory management, and the R1 offline sync. Restructure around them; don't rewrite them.
- **Aperture is B2C:** a camera store's walk-in and repeat customers. Enterprise concepts usually exist here under another name (section 6, Phase 1 concept map). Map them; don't duplicate them.

### 4.2 Compatibility: the program must still run after every phase

The client's DTOs are written by hand, and the user's installed client cannot change at the same time as your API. So:

- **Adding is safe:** a new route, a new optional query parameter whose default gives today's behavior, a new field in a response.
- **These break the client, so don't do them:**
  - renaming, removing or retyping a JSON field
  - changing a route's path or verb, or making an optional parameter required
  - changing the `{ items, total }` shape
  - changing enum or status strings (`"Open"`, `"Converted"`, `"Active"`, `"Suspended"`, `"BASIC"` …) or date formats
  - changing an error's status code for a case the client already handles
  - refusing an offline payload that an older client already queued (`fieldValues: {}`, mobiles as typed, no consent fields)
- **Errors stay ProblemDetails with `detail`.** For field errors, add an `errors` map (`{ "fieldKey": ["message"] }`) beside `detail`. Don't replace `detail`.
- **New configuration keys need a fallback** that keeps today's behavior. Otherwise the user's own run from Visual Studio breaks. Launch profiles stay as they are.
- **No new NuGet package without asking.**

### 4.3 Data

- **Schema changes are expand-only in this work:** new tables, new nullable columns or columns with defaults, new indexes, and widening a column. Both the previous phase's API and the new one must run on the new schema; the safe stop proves this.
- **Contract steps wait for the frontend.** These are drops, NOT NULL on existing data, renames and narrowing. List them under "Needs the frontend first", with the migration ready but not applied.
- **Order of application:** apply to `TenantC_Aperture` first. Then run master, A and B, once C is fine.
- **Every migration has a working `Down()`.** Don't run it on the live databases. A bad migration is fixed with a new forward migration, unless the user says otherwise.
- **Back up before you rewrite or delete rows.** Use `tools\export_table_backup.py` and keep the backup under `database\cleanup\backup\`. Deleting data in tenants A or B needs the user's yes, with the row count shown first.
- **SQL against the live databases goes through `tools\Invoke-AppSql.ps1` only.** It never prints the password. Prefer counts to row dumps.

### 4.4 Secrets, logins and the user's running app

- Never print or commit values from `appsettings*.json`. Never ask for a secret in chat. New secrets go into `dotnet user-secrets` through a script the **user** runs, which prints names only.
- Use demo users only. Scripts read the passwords from `Aperture.api\appsettings.Development.json` (`SeedUsers`) and never print them. Sign in only to a localhost API, never to a deployed one.
- The user may have the client or the API open in Visual Studio. **Never stop their processes.** Their API uses port **7117**; test APIs use **7199** (new) and **7198** (reference). Build only with `tools\checks\Build-All.ps1`, which builds to the scratch folder and never into a project's `bin`.
- **Nothing outward.** Send no real email and call no Google API; the email checks use the stand-in. Don't publish the API.
- **Git:** one commit per phase, or one per task when a phase is big, and a tag `backend-phase-N` at each safe stop. There is no remote, so don't push. Never amend, reset, rebase or force anything. Commit only files in your lane. End commit messages with a line naming you as the author model.

### 4.5 Work efficiently

- Search for what you need instead of reading whole folders. Reuse the existing helpers: `ToPagedAsync`, `Actor`, `StoreClock`, `SecretProtector`, the services in `Aperture.api\Services\`, and `tools\checks\Common.ps1`.
- Touch only the files the current phase lists. A problem you spot outside the phase goes into the plan or FRONTEND-HANDOFF.md, not into the code.
- Write plainly: short sentences, no filler, numbers instead of adjectives. The user wants low token use, so keep chat reports to 12 lines and put details in files.

---

## 5. The safe stop (every phase ends with this)

A phase is done only when every step holds. Save each step's output as text in `docs\backend\phase-N\`, with no secrets and no customer names, mobiles or emails. Run the scripts with `powershell -ExecutionPolicy Bypass -File tools\checks\<script>.ps1 …`.

1. **Build.** Run `Build-All.ps1`. Expect 0 errors and no warning outside its allowed list (CS8604 in `CustomerEndpoints.cs` and CS0618 in `ChartTheme.cs`).
2. **Migrations.** If the phase added any, apply them now (C first, then the rest; see 4.3). They go in before steps 4 and 5, so that the old API is tested on the new schema.
3. **Test API.** Run `Start-TestApi.ps1 -Port 7199`.
4. **Numbers.** Run `Compare-BiSummary.ps1 -Ref backend-phase-<N-1>`. It builds the previous phase's API, runs it on 7198, and compares `GET /tenant/bi/summary` for tenant B over the last 12 months. Expect no differing JSON path, or every difference named in the report with its reason.
5. **Same answers.**
   - Compare-BiSummary stops its 7198 API when it finishes, so start the reference again: `Start-TestApi.ps1 -Port 7198 -Source <scratch>\ref-build\<short sha>`. That build folder is the one Compare-BiSummary just made.
   - Run `Check-SignIn.ps1` and `Check-Home.ps1` (7199 against 7198). Expect a pass.
   - Also run every other `Check-*.ps1` for an area the phase touched: `Check-TenantCache` after any change to caching or tenant resolution, `Check-Consent` and `Check-Email` after any customer or email change, and `Check-CustomerPanel` and `Check-Picks` after any customer route change.
   - `Check-Sync` writes test rows to tenant B, so run it only when sync code changed. Then run its cleanup script (`database\cleanup\Cleanup_TenantB_Phase4SyncTiming.sql` is the pattern).
6. **Client regression.** Run `Invoke-Regression.ps1`. Expect 18 of 19, the only failure "date filter (This month)". It becomes 19 of 19 once demo data reaches today (Phase 3). Any other failure blocks the phase.
7. **Stop the test APIs.** Run `Stop-TestApi.ps1 -Port 7199` and `-Port 7198`. Never stop anything else.
8. **Commit and tag.** `git status` must show only files in your lane. Commit, then tag `backend-phase-N`. The user rolls back code with `git checkout backend-phase-<N-1>`; schema changes stay, which is why they must be expand-only.
9. **Write the handoff.** Update `docs\backend\FRONTEND-HANDOFF.md` (section 7).
10. **Report and stop.** Report in chat in at most 12 lines: what changed, the result of each step with numbers, any named differences, what the frontend must do, and open questions. Then stop until "go".

Phases 0 and 1 change no product code. Their safe stop is steps 1, 3, 4 (with `-Ref HEAD`), 6, 7, 8 and 10.

---

## 6. Phases

### Phase 0: Baseline and probes (no product change)

- [ ] **Clean tree.** Run `git status`.
  - If this file is the only untracked file, commit it alone ("Backend handoff for the backend agent").
  - If anything else is uncommitted, stop and ask. It may be the user's work.
- [ ] **Tools.** Run `dotnet tool restore`.
- [ ] **Gate check.** Run the safe stop on HEAD (Compare-BiSummary with `-Ref HEAD`; expect zero differences). This proves the scripts work on this machine.
- [ ] **Timings.** Run `audit\timings\Measure-Api.ps1 -Api https://localhost:7199/ -ApiLog <scratch>\api-7199.log -Out docs\backend\phase-0\` while the test API runs. `Common.ps1` defines the scratch folder.
- [ ] **Payload sizes.** Record the response bytes (uncompressed and compressed) of the main lists, `home`, `bi/summary` and `customers/{id}`.
- [ ] **Hosting rights.** This probe is read-only and decides Phase 6's provisioning mode. Run it through `Invoke-AppSql.ps1` against master:
  ```sql
  SELECT IS_SRVROLEMEMBER('dbcreator') AS DbCreator, IS_SRVROLEMEMBER('securityadmin') AS SecurityAdmin,
         HAS_PERMS_BY_NAME(NULL, NULL, 'CREATE ANY DATABASE') AS CreateAnyDb,
         HAS_PERMS_BY_NAME(NULL, NULL, 'ALTER ANY LOGIN') AS AlterAnyLogin;
  ```
- [ ] **Tenant C counts.** Count the rows per table in `TenantC_Aperture`, and the identity users per company in master. Counts only.
- [ ] **Route callers.** For every route in `Aperture.api`, search the client (`Aperture\Controllers`, `Aperture\Services`), the harnesses and `Aperture.api.http` for a caller. This feeds the dead-code audit.
- [ ] **Write `docs\backend\BASELINE.md`** with: HEAD, the gate results, the timings and payload table, the 4 probe values, the tenant C counts, and the route table (route, verb, policy, plan gate, caller found yes or no, file:line).

**Done when:** `BASELINE.md` exists, the gate passed on HEAD, and the commit is tagged `backend-phase-0`.

### Phase 1: CRM_ARCHITECTURE_PLAN.md (plan only; stop for approval)

Do the user's brief (Appendix A) against this codebase. Write `docs\backend\CRM_ARCHITECTURE_PLAN.md` with these 7 sections:

1. **Domain alignment (gap analysis).** Start from the concept map below. For each enterprise concept, pick one:
   - it exists as X
   - it is missing and needed, by a named UC, requirement or KPI
   - it is missing and not needed, with the reason

   **Renames:** give a table "current name, better name, where it shows (DB column, JSON field, client file)". Mark every rename of a column, JSON field or route **recommend only**: it would break the client (4.2). Internal C# names (private members, locals) may be renamed in Phase 8.
2. **Query and loading performance.** For each endpoint, check:
   - tracking
   - entity returned instead of a projection
   - N+1
   - unbounded lists
   - missing server-side sort or filter
   - payload bytes, from Phase 0

   Start from what revision phase 4 left: PERF-20 (part) and STR-11 (part) in REVISION-PLAN's "Won't do". Also check `ReferenceHandler.IgnoreCycles`: it hints that some endpoint still returns entities with navigation properties, so find them. Rank the findings by user-visible time saved.
3. **Cleanup and dead code.** Cover:
   - routes with no caller (from BASELINE.md)
   - duplicated logic
   - endpoint files doing data work that belongs in a service
   - the mass assignment in `FoundationEndpoints.cs`
   - a folder and namespace proposal for the lowercase `entities\`, `data\`, `services\` and `identity\` folders. This is a proposal only, because EF migration snapshots name the types.
4. **Frontend handoff contract.** Give the exact C# DTO records and the JSON, current and after your phases, for:
   - Dashboard: `GET /tenant/home`, `GET /tenant/bi/summary`, `GET /tenant/bi/graphs/{n}/records`
   - Contacts: `GET /tenant/customers`
   - Leads: `GET /tenant/inquiries`
   - The pipeline: see the concept map
   - Record detail: `GET /tenant/customers/{id}` and `/history`
   - Every route you add: branches, master tenants, master dashboard, onboarding

   Mark each field **Added** (safe) or **Changed** (needs the frontend first).

   **Query parameters:** keep `q`, `page` and `size`. The new ones are `sortBy`, `sortDir` (`asc` or `desc`), `branchId`, `from`, `to`, and per-list filters. Don't add a `pageSize` alias. Leave the existing `search` alias on customers as it is. The response stays `{ items, total }`.
5. **Final Lab backend design.** Cover LF-R1 to LF-R7, from the table in section 2: routes, DTOs, rules, migrations, and the provisioning mode chosen from the Phase 0 probe (Phase 6).
6. **Phase schedule.** Phases 2 to 9 below, adjusted. List every change with its phase, files, "Additive" or "Needs the frontend first", and done-when.
7. **Won't do**, with reasons.

**Concept map (checked in the code):**

| Enterprise concept | In Aperture |
|---|---|
| Account or Company (B2B) | None. Walk-in retail, where the customer is the contact. Recommend no Accounts table unless a UC needs one. |
| Contact | `Customers`: code, name, mobile, email, address, home `BranchId`, consent fields, custom fields (`CustomFields` plus values) |
| Lead | `Inquiries` (`Status`, starting as `InquiryStatus.Open`) |
| Lead source | `Inquiries.Channel` |
| Deal, opportunity, pipeline | An inquiry moves from Open to Converted (revision task 6.5 adds `ConvertedReceiptNo`). The sale is a receipt in `Purchases`. There are no deal amounts or win probabilities; don't add them. |
| Owner, assigned rep | `CreatedBy`/`CreatedByName` on records, `RetentionActions.AssignedToUserId`, and the follow-up scope "Mine or Everyone" |
| Next follow-up date | `FollowUpService` rules (`InquiryFollowUpDays`, overdue complaints, `RetentionActions.DueDate`), at `GET /tenant/follow-ups` |
| Activity timeline, audit log | `StatusChanges` (record kind, from and to, who, when), `GET /tenant/customers/{id}/history`, `GET /tenant/interactions/{kind}/{id}/changes`, `StockCountLogs` |
| Cases, tickets | `Complaints` (Priority, Status, ResolvedAt, ReceiptNo) |
| CSAT | `Feedback.Rating` (1 to 5) |
| Health or churn score | `vw_CustomerRisk` (relative recency) and segments |
| Campaign | None, on purpose. The retention email is one logged offer per at-risk customer inside UC-07, not a campaign tool. |
| Products | `Products`/`Items`, availability through `ItemStock` (not inventory management) |

**The pipeline view:** give the contract as inquiries grouped by status. One option is `GET /tenant/inquiries/board?branchId=&from=&to=`, returning a count per status and the first N cards of each. Mark it optional; Claude decides on the frontend whether a screen uses it.

**Then stop.** The user and Claude review the plan. Once approved, the plan overrides this file where the two differ, and only there.

**Done when:** the plan has all 7 sections, every change is classed, and the user has said "go".

### Phase 2: List plumbing and read performance (no schema change, no number change)

- [ ] **One list helper** in `TenantApi.cs`: a `ListQuery` (`q`, `page`, `size`, `sortBy`, `sortDir`, `branchId`, `from`, `to`) and a sort with a whitelist per list.
  - The default order stays exactly today's.
  - An unknown `sortBy` gets a 400 with `errors.sortBy`.
  - Sort the whole filtered set, then page.
- [ ] **Add optional `sortBy` and `sortDir`** to `customers`, `sales`, `inquiries`, `complaints`, `feedback`, `interactions`, `retention/actions`, `risk`, `users` and `availability`.
- [ ] **Fix the approved Phase 1 performance items:**
  - `AsNoTracking` on reads, per query
  - projections into DTO records instead of entities
  - N+1 fixes
  - bounded lists
- [ ] Don't wire `branchId` yet; that is Phase 4.

**Done when:**
- The safe stop passes.
- Compare-BiSummary shows zero differences.
- `docs\backend\phase-2\timings.md` shows each endpoint before and after (Measure-Api), and none is more than 10% slower.
- The payload bytes are shown before and after.
- Each new sort parameter has one check in a new `tools\checks\Check-ListQuery.ps1` (sorted order, page 2, unknown key giving 400).

### Phase 3: Tenant C data and demo data (Final Lab §7, revision task 6.7)

- [ ] **Pick one database.** Add `-Only <DatabaseName>` to `tools\Update-AllDatabases.ps1`. The default, all databases, stays unchanged.
- [ ] **Seed generator.** Write `database\seed\make_seed_tenantC.py`, modeled on `make_seed_tenantB.py`. It covers:
  - 3 branches: Main Branch plus 2
  - 100 customers, with home branches spread across the 3
  - 380+ purchases, plus 240 inquiries, 70 complaints, 150 feedback and some retention actions marked Retained
  - dates over the last 24 months, relative to the store's date
  - LAB-REQUIREMENTS §7's planted patterns: December peaks, lenses leading inquiries, *Delay* complaints slower, about 15% of customers past 1.5× their cycle and about 5% past 3×
  - one branch resolving complaints more slowly
  - some customers who bought at two branches, for the lifetime-value demo

  Add `tools\Seed-TenantC.ps1`, modeled on `Seed-TenantB.ps1`.
- [ ] **Back up first.** Back up tenant C's rows before reseeding; it has 1 test customer. Never touch A or B here.
- [ ] **Demo users for tenant C:** Admin Client, plus one Manager and one Staff per branch.
  - Give `SeedUser` an optional `BranchId`, which defaults to 1 so A and B don't change. `IdentitySeeder` uses it.
  - Write the new `SeedUsers` entries into the git-ignored `appsettings.Development.json` with a script that generates the passwords and never prints them.
  - Tell the user the usernames and where the passwords are.
- [ ] **Demo data up to today.** Write `tools\Seed-DemoUntil.ps1 -Until <yyyy-MM-dd>` (revision task 6.7). It adds tenant B sales and interactions from Nov 28 up to that date, tagged `CreatedBy = 'demo-seed'`, and removes its own earlier rows first, so it can run again before the demo.
- [ ] **Number changes.** Compare-BiSummary still shows zero differences, because both builds read the same data. So save tenant B's `bi/summary` before and after the demo seed in `docs\backend\phase-3\`, and name what the demo data changed. The regression becomes 19 of 19.

**Done when:**
- Tenant C has 380+ non-voided purchases (`SELECT COUNT(*) FROM dbo.Purchases WHERE IsVoided = 0`), 3 active branches and 100 customers.
- Each new tenant C user signs in on 7199.
- Tenant A's and B's counts are unchanged, apart from tenant B's `demo-seed` rows.
- The safe stop passes.

### Phase 4: Branches (LF-R1, LF-R2)

- [ ] **Premium gate.** Add `AppClaims.IsPremium(u)`.
- [ ] **Branch routes:**
  - `GET /tenant/branches`, for any tenant user, for pickers. It returns `{ items, total }`, with `includeInactive=true` for Admin Client.
  - `POST /tenant/branches` and `PUT /tenant/branches/{id}`, for Admin Client on Premium only, with 403 otherwise. The name is required and unique.
  - The Main Branch (id 1) can't be deactivated.
  - There is no schema change: the acceptance test is "adds a branch and assigns a user without any schema change".
- [ ] **Users.**
  - Add an optional `branchId` to user create and edit. It must name an active branch, and defaults to 1.
  - `UserView` already returns `BranchId`; add `BranchName`.
- [ ] **Branch scope.** Get the rule approved in Phase 1. The recommendation:
  - Manager and Staff see only their branch in lists: records by their `BranchId`, customers by home branch.
  - Pickers, `customers/by-mobile/{n}` and `customers/{id}` stay store-wide, so any branch can serve any customer.
  - Admin Client sees all and may pass `branchId`.
  - A Manager or Staff who passes another branch's `branchId` gets a 403.
- [ ] **`branchId` filter** on lists, `bi/summary`, `bi/graphs/{n}/records`, `home`, `follow-ups` and both PDFs. The PDF header says which branch.
- [ ] **What stays store-wide:** customer lifetime value and the risk recency (`vw_CustomerRisk`) never change with the filter. Acceptance: a customer's lifetime value is the same under every filter. Write in the plan and in FRONTEND-HANDOFF.md how each of the 7 KPIs and 6 graphs behaves under a branch filter.
- [ ] **Tenants A and B** have only Main Branch, so their numbers must not change.
- [ ] **Check script** `tools\checks\Check-Branches.ps1`, on tenant C:
  - add a branch
  - assign a user
  - that user's lists hold only their branch
  - the dashboard under each filter differs
  - one cross-branch customer has the same lifetime value under every filter
  - Basic and Standard get 403 on the branch routes

**Done when:** Check-Branches passes, the safe stop passes, and tenant B shows zero differences.

### Phase 5: Master panel, subscriptions and master BI (LF-R4, LF-R5, LF-R6)

- [ ] **Routes under `/master`** (SuperAdmin), returning DTOs, never entities:
  - `GET /master/plans`
  - `GET /master/tenants` (`q`, `page`, `size`, `plan`, `status`, `expiringWithinDays`)
  - `GET /master/tenants/{id}`
  - `PUT /master/tenants/{id}/plan`
  - `PUT /master/tenants/{id}/subscription` (start and end; end on or after start)
  - `POST /master/tenants/{id}/suspend` and `/reactivate`
- [ ] **`GET /master/dashboard`,** from master only, opening no tenant database:
  - tenants per plan
  - active, expiring (within 30 days) and expired or suspended subscriptions
  - monthly subscription revenue (the sum of `Plans.MonthlyFee` over active tenants)
  - a 12-month revenue line from the subscription dates
- [ ] **Suspend blocks sign-in** (already in `AuthEndpoints`).
  - Clear the tenant resolver's cache on suspend.
  - Decide in Phase 1 whether `/tenant/*` calls also refuse a suspended store, through a status check cached for about a minute. The recommendation is yes, with a 401 and the same message as sign-in.
- [ ] **Mass assignment.** Make `POST /companies` and `POST /company-databases` bind small input records instead of entities. Keep both routes.
- [ ] **Check script** `tools\checks\Check-Master.ps1`:
  - the dashboard figures equal SQL counts on master
  - suspending a **test** tenant blocks its sign-in, and reactivating restores it
  - Admin Client gets 403 on `/master/*`

  Never suspend A, B or C. Use the test tenant from Phase 6, or create one only after the user's yes.

**Done when:** Check-Master passes and the safe stop passes.

### Phase 6: Credentials in master, onboarding and the isolation proof (LF-R7, LF-R4, revision task 6.8, SEC-06, SEC-07)

- [ ] **Master migration** `TenantCredentialsInMaster`: `CompanyDatabases.SqlUserId nvarchar(128) NULL` and `SqlPasswordEnc nvarchar(512) NULL`.
  - `TenantDbContextFactory` reads master first and decrypts with `SecretProtector`.
  - It **falls back** to the configuration `TenantCredentials:{key}` when the columns are empty, so the user's runs keep working before they move their secrets.
  - `LAB-REQUIREMENTS.md` names this `Tenants.TenantSqlUser`/`TenantSqlPassword` with `ENCRYPTBYKEY`. The code uses `Companies`/`CompanyDatabases` and `SecretProtector` (decision 12). Don't rename the tables. Write the mapping under FRONTEND-HANDOFF's rules, for the defense.
- [ ] **`tools\Move-SecretsToUserSecrets.ps1`,** which **the user runs**:
  - creates the 32-byte `Secrets:MasterKey` if it is missing
  - moves the connection strings, `Jwt:Key` and `Reports:OwnerPassword` into user secrets
  - runs a one-time `dotnet run --project Aperture.api -- protect-tenant-credentials`, which writes the encrypted tenant passwords to master
  - blanks those values in `appsettings.json`
  - prints names only

  Teach `Invoke-AppSql.ps1` and `Update-AllDatabases.ps1` to read user secrets when `appsettings.json` has none.
- [ ] **SEC-07.** Try `TrustServerCertificate=False` against MonsterASP. If the certificate doesn't validate, keep True and write the reason in `docs\backend\phase-6\README.md`.
- [ ] **One-step onboarding:** `POST /master/tenants`. The input: company code and name, plan, subscription dates, and the first Admin Client (full name, username). The database part depends on the Phase 0 probe:
  - **Mode A, create** (only if the probe allows it): `CREATE DATABASE`, `CREATE LOGIN`, a user mapped to the database with data reader, writer and `EXECUTE` rights. Then run the tenant migrations, and the defaults the seed sets: Branch 1, `TenantSettings`, retention action types, store lists.
  - **Mode B, register** (MonsterASP shared hosting usually refuses mode A): the Super Admin first creates the database and its login in the MonsterASP panel. The route takes server, database, SQL user and password; tests the connection; runs the migrations and defaults; stores the encrypted password in master; and creates the company and the first Admin Client, who must change the temporary password.
  - **Both modes:** all or nothing from the caller's side. If a step fails, undo the master rows and the identity user already made, and **never drop a database automatically**. The temporary password is returned once and never logged.

  Ask the user before the first real run: it creates a database on their hosting.
- [ ] **Isolation proof.** Write `tools\checks\Check-Isolation.ps1`. It connects as tenant A's SQL login, with the credentials resolved like the API and never printed, and expects:
  - Msg 916 on `SELECT TOP (1) * FROM TenantB_Aperture.dbo.Customers;`
  - 916 or 229 on the master `Companies` table

  Read-only.
- [ ] **Cleanup.** Write `database\cleanup\Cleanup_Master_OnboardingTest.sql` for the test tenant, with exact IDs, run with the user's yes. Dropping its database is the user's own step in the MonsterASP panel.

**Done when:**
- A scan of `appsettings.json` finds no password after the user's move.
- Tenants A, B and C load through master credentials.
- One test tenant was onboarded and signed in as its Admin Client, and was then suspended and blocked (Check-Master).
- Check-Isolation passes.
- The safe stop passes.

### Phase 7: Revision backend items (revision tasks 6.1, 6.3, 6.4, 6.5, 7.1, 7.2)

Do the API side only. The screens are Claude's.

- [ ] **6.1, mobiles.**
  - Normalize mobiles to `09XXXXXXXXX` on create, update and sync, including old queued items. Accept `+63` and `63`.
  - Search compares digits.
  - Back up, then normalize the stored mobiles with a kept script.
  - Count (counts only) the duplicates after normalizing, per tenant. The user decides the merges.
  - The unique indexes, `ContactNumber NOT NULL`, the drop of `Address` and the column widths are contract steps. Prepare that migration, but don't apply it; list it under "Needs the frontend first".
- [ ] **6.3, field errors.**
  - Field errors come back in `errors` with keys (`fieldValues.{id}`, `fieldType`, `username`, `newPassword` …), beside `detail`.
  - Mirror the client's limits on the server: custom text up to 200, numbers parse, Lost greater than Overdue.
  - A new password must differ from the current one.
  - A sale date can be at most one year back, and a line amount at most ₱1,000,000.
  - Complaint priority defaults to Medium.
- [ ] **6.4, sales and users.**
  - Migration `SaleFields`: `Purchases.SerialNo nvarchar(40) NULL`, `VoidNote nvarchar(200) NULL`, and `ItemName` widened to 200.
  - Quantity is 1 to 999, with key `qty`.
  - Sales search finds the serial number.
  - Void reasons come from a fixed list, plus the optional note.
  - Usernames: fold accents in the suggestion (Niña Peña becomes nina.pena), and check the allowed characters with key `username`.
  - Deactivate and reactivate customers: Manager and Admin Client only, 403 for Staff (decision 11).
- [ ] **6.5, inquiries and reports.**
  - Migration `ConvertedReceipt`: `Inquiries.ConvertedReceiptNo nvarchar(20) NULL`, with an optional parameter on Mark converted.
  - The operational PDF gains inquiries by channel. The lock stays, and `tools\p14beh\p14_check.py` must still pass; run it, don't edit it.
  - The G3 suggestion uses the top complaint type (`BiInsights.cs`).
  - Back up, then delete the "jhsagdiljas" feedback on tenant B, with the row count shown to the user first.
- [ ] **7.1, list filters for the KPI tiles.** All optional:
  - customers: `segment` (comma list, for example `New,Active`), `repeatFrom`, `repeatTo`
  - inquiries: `status`, `from`, `to`
  - complaints: `from`, `to`, `sort=openFirst`
  - feedback: `from`, `to`, `sort=ratingAsc`
  - retention actions: `outcomeFrom`, `outcomeTo`

  Each list's `total` must equal its tile's number for the same period. Write a check for each of the 7 tiles.
- [ ] **7.2, KPI definitions.**
  - The repeat customer rate follows decision 10.
  - Retention success is counted per period.
  - When the previous base is under 30, return the base and a null change. Add the fields `previousBase` and `changeShown`; the client draws "n = 19" with no arrow.
  - These two KPIs are the named V-numbers differences.

**Done when:** each item's done-when from REVISION-PLAN passes on the API side, the count pairs are saved, and the safe stop passes.

### Phase 8: Cleanup and dead code (no behavior change)

- [ ] **Remove the approved dead code** only: zero callers in the client, the harnesses, `Aperture.api.http` and the API, with the search output saved.
- [ ] **Move data work out of endpoint files** into `Aperture.api\Services\`, where it removes duplication. Routes, parameters and responses stay byte-for-byte the same; Compare-Get (`tools\checks\Compare-Get.ps1`) on the changed routes proves it.
- [ ] **Internal renames** only. No column, JSON or route renames.
- [ ] **Update `Aperture.api.http`** to the final route list, with placeholders only.

**Done when:** Compare-Get shows the same answers on every changed route, and the safe stop passes.

### Phase 9: Close

- [ ] **Full gate.** Run every `Check-*.ps1`, Check-Branches, Check-Master, Check-Isolation, Check-ListQuery and the regression.
- [ ] **Walk the acceptance list.** Go through `LAB-REQUIREMENTS.md` §5.4 item by item on the API: what passes on the API, and what waits for a screen.
- [ ] **Finish `docs\backend\FRONTEND-HANDOFF.md`** (section 7). Capture the JSON examples from the test API, with customer names, mobiles and emails masked.
- [ ] **Commit and tag** `backend-phase-9` and `backend-done`.

**Done when:** every check passes, and FRONTEND-HANDOFF.md is complete enough for Claude to build every screen without reading your code.

---

## 7. Output files

| File | Written in | What it is |
|---|---|---|
| `docs\backend\BASELINE.md` | Phase 0 | Starting point: gate, timings, payloads, probe, route table |
| `docs\backend\CRM_ARCHITECTURE_PLAN.md` | Phase 1 | The plan the user approves. After approval, change it only with a dated "Changes after approval" entry. |
| `docs\backend\phase-N\` | Each phase | The safe stop's outputs and the phase notes |
| `docs\backend\FRONTEND-HANDOFF.md` | Each phase | **Claude's input for the frontend.** Keep it true to the code at the latest tag. |

**FRONTEND-HANDOFF.md layout** (keep these headings):

1. **State.** The last tag, the date, and the phases done.
2. **How to run.** API port, test users per tenant and role (usernames only), new scripts.
3. **Endpoint catalog.** Every route added or changed, as a table: verb, path, policy, plan, query parameters with defaults, response DTO, errors (status, `errors` keys).
4. **DTOs.** A C# record and a JSON example for each, masked. Every field marked new or existing.
5. **Rules the UI must show.** Branch filter behavior per KPI and graph, KPI definitions (`previousBase`, `changeShown`), suspended and expired messages, onboarding's temporary password, consent and mobile formats.
6. **Frontend to-do for Claude**, ordered. Each item gives: what, why (requirement or finding ID), the endpoint and parameters, the client files likely touched (`Aperture\Controllers\…`, `Aperture\Views\<use case>\…`, `Aperture\Models\CrmDtos.cs`), and how to check it. At minimum:
   - UC-08 Manage Branches screen
   - branch picker on the user form
   - branch filter on lists and the dashboard
   - Super Admin sign-in path and master screens (tenants, subscriptions, onboarding, dashboard)
   - KPI tiles opening their lists
   - serial number and void note
   - converted receipt picker
   - mobile display `0917 555 0142`
   - field errors under the controls
   - deactivate hidden for Staff
7. **Needs the frontend first.** Contract steps prepared but not applied (migrations by name, and why each waits).
8. **Named number changes**, per phase.
9. **Open questions** for the user.

---

## 8. Stop and ask (one short question) when

- `git status` shows changes you didn't make.
- A step would create a database or login, suspend a real tenant, delete or rewrite rows in tenants A or B, or apply a contract migration.
- Phase 0's probe allows neither provisioning mode, or MonsterASP refuses a migration.
- A requirement and a recommendation from the brief disagree, and section 4.1 doesn't settle it.
- A safe stop step fails and the cause is outside your lane: the client or a client harness.
- You need a secret, a new package, or the user's Google or MonsterASP account.

Never guess past one of these, and never work around a failing check by changing the check.

---

## Appendix A: the user's brief (verbatim)

How this file applies it:
- Its four sections become `CRM_ARCHITECTURE_PLAN.md` in Phase 1.
- "Claude Opus 5.5 … refactor the frontend UI" means the WinForms client in `Aperture\`.
- "Paginated frontend tables" use the existing `{ items, total }` contract with `q`, `page` and `size`, plus the new sort and filter parameters.
- "Do not rewrite the codebase yet" is the stop at the end of Phase 1.

> Act as a Principal .NET Solutions Architect and Enterprise CRM Domain Specialist. Review my current C# CRM codebase to plan a structural cleanup and data-layer optimization.
>
> ### Context & Constraints
> - Preserve Core Logic: My underlying C# business logic works well—do NOT rewrite working domain rules from scratch. Focus on elevating the data structure, API performance, and codebase hygiene to match how a real-world, professional B2B/B2C CRM operates (similar to HubSpot, Salesforce, or Pipedrive).
> - Downstream Handoff: Your output will be passed directly to Claude Opus 5.5 to refactor the frontend UI and fix slow frontend rendering. Be explicit about data contracts, DTO shapes, and pagination parameters.
>
> ### Your Tasks
> Audit my C# models, database context, services, and controllers/endpoints, then generate a comprehensive CRM_ARCHITECTURE_PLAN.md divided into four sections:
>
> #### 1. Professional CRM Domain Alignment (Gap Analysis)
> - Compare my current entities and fields against real-world enterprise CRM workflows.
> - Identify missing standard fields or relationships (e.g., separating Companies/Accounts from Contacts, LeadSource, DealStage with win probability, OwnerId for rep assignment, NextFollowUpDate, or an Activity/AuditLog timeline).
> - Recommend cleanups for awkward naming conventions or redundant properties so the domain model reads like an enterprise product.
>
> #### 2. Query & Data-Loading Performance Fixes
> - Identify why data payloads might be bottlenecking frontend rendering.
> - Flag any missing server-side pagination, sorting, or filtering on list endpoints.
> - Spot over-fetching (returning full EF Core entities instead of lightweight projection DTOs via .Select()), missing .AsNoTracking() on read queries, or N+1 query issues.
>
> #### 3. Codebase Cleanup & Dead Code Audit
> - List unused services, redundant endpoints, bloated controllers, or tangled dependencies that should be consolidated or removed.
> - Propose a cleaner folder/namespace organization if needed without breaking existing logic.
>
> #### 4. Frontend Handoff Contract (For Opus 5.5)
> - Provide the exact C# DTO / JSON response schemas for the core CRM views (Dashboard metrics, Contacts/Leads list, Deal pipeline/kanban, and Record detail view).
> - Specify the query parameters for pagination and filtering (e.g., ?page=1&pageSize=25&search=&stage=&sortBy=) so Opus can wire up fast, paginated frontend tables immediately.
>
> Do not rewrite the codebase yet—present the plan first so we can review and approve the changes together.
>
> **Added by the user:** do it by phase, efficiently; end with an md file Claude can use later to fix the frontend; and every phase must end safely, so the program can still run.
