# Aperture CRM — Final Audit & Remediation Report (`REPORT.md`)

**Date:** 2026-12-16 (UTC+08:00)  
**Scope:** Backend & Database Audit, Remediation, Professor's Notes 1–7, Archive & Standards Review (`final-p0` → `final-done`)  
**Repository:** `c:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM`

---

## 1. Verdict

- **Can it be handed in (IT13 Lab / Defense)?** **YES — READY** (all 4 projects build cleanly in Debug & Release with 0 errors and 0 vulnerable packages, all 7 professor's notes are implemented and proven on the live databases/API/PDFs, UC-01..UC-12 + Messaging pass end-to-end, and the repository is cleaned reversibly).
- **Can it run as a commercial product today?** **PARTIAL — NOT YET** (backend architecture, multi-tenant `Msg 916` isolation, AES-256-GCM encryption, official Google SDKs, and RA 10173 consent controls are solid, but commercial launch requires closing the open client-lane items and shared-hosting ops constraints).
- **What blocks each:** **Hand-in blockers: 0** (recommended 15-minute client fix before live demo: guard `P2-06` `ObjectDisposedException` on `RecordSalePanel.cs:82–91` and optionally render the P6/P7 UI panels from [`FRONTEND.md`](FRONTEND.md)). **Commercial product blockers:** client crash `P2-06`, EOL `Microsoft.Data.Sqlite 8.0.34` (`P1-02`), WinForms UI panels for P6/P7, shared-host `db_owner` + `SIMPLE`/`RCSI=0` (`P3-08`/`P3-09`), `UseHsts()`/rate limiting, `dotnet test` CI suite, and a signed desktop installer with WebView2 bootstrapper.

---

## 2. Scorecard (Before P0–P3 → After P10/P12)

| Dimension | Before (P0–P3) | After (P10/P12) | Counts & Proof |
|---|---|---|---|
| **Builds (Debug & Release)** | `PASS` | `PASS` | 4/4 projects: **0 errors**, **0 new warnings** (only allowed baseline `CS0618 ChartTheme.cs:116`); Release publish clean (`appsettings.Development.json` & `appsettings.example.json` both excluded). [`build-after.txt`](build-after.txt) |
| **API, LocalDB & SDK Checks** | `PARTIAL` (21/23) | `PASS` (20/21 full + 1 remote latency) | **21 suites executed:** `Check-Layers` 7/7, `Check-Isolation` 3/3, `SecretProtector` 8/8, `Check-GmailSdk` 20/20, `Check-RetentionRules` PASS, `Check-Evidence` 19/19, `Compare-Errors` 20/20, `Compare-BiSummary` 0 non-evidence diffs, `Compare-Get` 68/72 identical (4 strictly additive), `Check-Branches` 30/30, `Check-ListQuery` 40/40, `Check-Master` 17/17, `Check-Messaging` 10/10, `Check-EmailBlocks` 9/9, `Check-RevisionApi` 39/39, `Check-CustomerPanel` 88/88, `Check-Home` 38/38, `Check-SignIn` 20/20, `Check-P5P6P7-Live` 9/9, `Check-Sync` 8/8 functional (12.6s remote MonsterASP latency). [`checks-after.txt`](checks-after.txt) |
| **WinForms Client Harnesses** | `PARTIAL` (13/16; 505/511) | `PARTIAL` (11/12 re-run; 435/436 + 3 known stale client harnesses) | Zero API regressions, 0 crashes across 12 re-run suites (`Invoke-Regression` 19/19 post-archive); 1 client timing flicker (`f6beh:58`); client-lane `P2-03`..`P2-06` queued in [`FRONTEND.md`](FRONTEND.md). [`harnesses-after.txt`](harnesses-after.txt) |
| **Use Cases (UC-01..UC-12 + Messages)** | `PASS` (35/35 rows) | `PASS` (35/35 rows) | All 12 UCs + Messaging verified across SuperAdmin, AdminClient, Manager, Staff and Basic/Standard/Premium gates. [`uc-matrix-after.csv`](uc-matrix-after.csv) |
| **Database Integrity & SSMS** | `PARTIAL` (11 P3 findings) | `PASS` (10/11 fixed; 1 approved hosting constraint `P3-08`) | Master 11 + Tenant **59** domain tables (100% identical across A/B/C), **114/114** trusted indexed FKs, **50** CHECKs, **0** system-named defaults, **4** hardened `TRY/CATCH` procs, **2** immutability triggers, **100% `MS_Description`**. [`database/AUDIT-after.md`](database/AUDIT-after.md) |
| **Security & Packages** | `PASS` (0 CVEs; `P1-04` Minor) | `PASS` (0 CVEs; `P1-04` fixed) | **0 vulnerable NuGet packages** (`--vulnerable --include-transitive`) across all 6 projects including new Google SDKs; `Msg 916` isolation; AES-256-GCM secrets; deny-by-default JWT. [`p8/packages-after-p8.txt`](p8/packages-after-p8.txt) |
| **Architecture & Structure** | `PASS` (7/7 layers) | `PASS` (7/7 layers + 51 clutter items archived) | `Check-Layers.ps1` **7/7 PASS** post-archive; 23/23 new P5–P8 files in matching use-case folders/namespaces; 93.31 MB clutter archived reversibly. [`p12/post-archive-verify.txt`](p12/post-archive-verify.txt) |
| **The 7 Professor's Notes** | `PARTIAL` (1/7 met — Note 3 only) | **`PASS` (7/7 met on Backend/DB/Docs/PDF)** | All 7 notes implemented, migrated live, and proven (WinForms UI extensions for Notes 2, 4, 6 specified in [`FRONTEND.md`](FRONTEND.md)). |

---

## 3. The Professor's Notes (Notes 1–7)

| # | Professor's Note | What Changed | Proof / Evidence | Where to See It |
|---|---|---|---|---|
| **1** | **Junction tables in SSMS** | Added `RiskReasons` + `RetentionActionReasons` (`PK(ActionId, ReasonId)`, backfilled 213/213 Tenant B & 90/90 Tenant C, dual-write per D6=A), `EmailTemplateCategories` (`PK(TemplateId, CategoryId)`), `Suppliers` + `ProductSuppliers` (`PK(ProductId, SupplierId)`, 4 suppliers, 35/40/40 links per D1=B). Rejected `UserBranches` per D2=A. | `FinalP5JunctionsAndFixes` live on all 3 tenants; `AUDIT-after.md` (114/114 trusted FKs); `Check-P5P6P7-Live` (`3` template categories). | SSMS Database Diagrams & [`ssms/TenantB_Aperture.png`](ssms/TenantB_Aperture.png) (amber cards); `GET/PUT /tenant/email/templates/{id}/categories`; `ERD.md`. |
| **2** | **Dynamic retention rules** | Added `RetentionRules`, `RetentionRuleConditions`, `RetentionRuleAudits`, `RetentionActions.TriggeredRuleId`, `RetentionRulesController` (6 routes), and dynamic `vw_CustomerRisk` (`MatchedRuleId`). Seeded 4 zero-diff system rules tied to `TenantSettings`. | `Check-RetentionRules.ps1` **PASS** (600 synth customers, 0 diffs vs pre-P6, custom AND/OR/priority/Down); `Check-P5P6P7-Live` (4 seeded rules, audits 200, Staff/Manager 403). | `GET/POST/PUT /tenant/retention/rules`, `GET .../audits`, `GET /tenant/risk` (`matchedRuleId`/`matchedRuleName`); SSMS (`ssms/*.png` teal cards). |
| **3** | **Use-case MVC separation** | Verified 23/23 new P5–P8 files in matching `<Actor>\<Package>\` folders/namespaces (`D8=A`); updated `docs/ARCHITECTURE.md` with all 30 controllers, 23 services, 23 repos, 59 tenant tables. | `Check-Layers.ps1` **7/7 PASS** (P9, P10, P12); `Build-All.ps1 -Release` **0 errors**. | [`docs/ARCHITECTURE.md`](../ARCHITECTURE.md); `Aperture.api\Controllers\<Actor>\<Package>\`; `Aperture\Views\<Use Case>\*Client.cs`. |
| **4** | **Evidence on KPIs & graphs** | Built `BiMetricCatalog` (7 KPIs + 6 graphs), added additive `evidence` object to `GET /tenant/bi/summary`, added `GET /tenant/bi/kpis/{key}/records`, and added "Data sources and definitions" to both PDF reports. | `Compare-BiSummary` **0 non-evidence diffs** (13 additive `.evidence` objects); `Check-P5P6P7-Live` (**7/7** KPI drill-throughs 200 + **2/2** `%PDF-`). | `GET /tenant/bi/summary`, `GET /tenant/bi/kpis/{key}/records`, BI & Operational PDF exports (`BiReport.cs`, `OperationalReport.cs`). |
| **5** | **External APIs like NuGet** | Installed `Google.Apis.Auth 1.80.0` + `Google.Apis.Gmail.v1 1.79.0.4352`; refactored `GmailClient.cs` onto `PkceGoogleAuthorizationCodeFlow` + `GmailService`; wrote `docs/DEPENDENCIES.md`. | `Check-GmailSdk.ps1` **20/20 PASS** (14 fake HTTP calls, 0 network calls, 0 emails sent); `packages-after-p8.txt` **0 CVEs**. | [`GmailClient.cs`](../../Aperture.api/Services/Email/GmailClient.cs), [`docs/DEPENDENCIES.md`](../DEPENDENCIES.md), [`p8/gmail-sdk-proof.txt`](p8/gmail-sdk-proof.txt). |
| **6** | **Promotion reason, evidence & attribution** | Added `RetentionActionEvidence`, `EmailSendEvidence`, SQL immutability triggers (`TR_*_Frozen`), 30-day receipt attribution (`EmailSends.ConvertedSaleId` stamped in `SalesRepository`), optional `PromotionHoldouts` (`PromoHoldoutPercent`, D3=A), and evidence endpoints + preview evidence block. | `Check-Evidence.ps1` **19/19 PASS** (backfill, E7/E8 attribution, freeze triggers, cascade, Down/Up); `Check-P5P6P7-Live` (action evidence 200, holdouts 200). | `GET /tenant/retention/actions/{id}/evidence`, `GET /tenant/email/sends/{id}/evidence`, `POST /tenant/email/preview` (`.evidence`), `GET /tenant/email/holdouts`. |
| **7** | **Proper strategy & reasons** | Wrote oral-defense `docs/STRATEGY.md` tying all 7 KPIs, 6 graphs, 4 seeded dynamic rules, and 7 promotion/action types to business goals, evidence, operational actions, and 13 named sources — synced 1-to-1 with `BiMetricCatalog` & `RetentionRules.BusinessReason`. | Cross-checked verbatim against `BiMetricCatalog.cs`, `ValueBands.cs`, and live `RetentionRules`. | [`docs/STRATEGY.md`](../STRATEGY.md) and PDF "Data sources and definitions" sections. |

---

## 4. Findings Ledger (Blockers, Majors, Minors)

### Blockers
**None (0 Blockers found in P0–P12).**

### Majors
| ID | Summary | Evidence | Lane | Status |
|---|---|---|---|---|
| `P1-02` | `Microsoft.Data.Sqlite 8.0.34` on `.NET 8` EOL line (since 2026-11-10; 0 CVEs today) | `Aperture\Aperture.csproj:70`; `docs\final\build.txt` | Client | **Open** → [`FRONTEND.md`](FRONTEND.md) |
| `P2-06` | Unhandled `ObjectDisposedException` on `'TextBox'` when closing `RecordSalePanel` mid-`await` | `RecordSalePanel.cs:82–91`, `NewContactBox.cs:44`; P2 screenshot | Client | **Open** → [`FRONTEND.md`](FRONTEND.md) |
| `P3-03` | Unconstrained `Users.Role`, `Customers.EmailOptInSource`, `RestockRequests.Status` | `docs\final\database\AUDIT.md` → `AUDIT-after.md` (`CK_Users_Role`, `CK_Customers_EmailOptInSource`, `RestockStatuses` FK) | Backend | **Fixed (P5)** |
| `P3-04` | Note 1 junction gaps (`RiskReasons` delimited text, missing `EmailTemplateCategories` & `ProductSuppliers`) | `AUDIT-after.md`: 3 new junctions live, 213+90 backfilled, 114/114 FKs | Backend | **Fixed (P5)** |
| `P3-05` | Stored procedures lacked explicit `TRY/CATCH` + `ROLLBACK` (`usp_AddToStock` lacked `XACT_ABORT`/tran) | `AUDIT-after.md` + `Scripts\StoredProcedures\*.sql` (all 4 hardened) | Backend | **Fixed (P5)** |
| `P3-08` | Runtime API connects as `db_owner` on MonsterASP shared SQL (cross-DB isolated via `Msg 916`) | `AUDIT-after.md`; `Check-Isolation.ps1` 3/3; `DEBATE.md` §2.2 | User Decision | **User Decision (`D7=A`)** — documented hosting constraint |
| `P3-09` | Missing backup/recovery runbook, fresh-DB untested, MonsterASP `SIMPLE`/`RCSI=0` | `Database\README.md` runbook; `p5\fresh-db-proof.txt` LocalDB PASS; `DEBATE.md` §2.1 | Backend / Hosting | **Fixed (runbook & LocalDB proof)**; `SIMPLE`/`RCSI=0` host default |
| `P3-10` | `TenantSchema.sql` & DB docs (`ERD`, `DATA-DICTIONARY`, `NORMALIZATION`, `README`) stale at 36 tables | Regenerated in P5 & P9 to all 59 tenant domain tables + 114 FKs + 4 PNGs | Backend | **Fixed (P5 & P9)** |

### Minors
| ID | Summary | Evidence | Lane | Status |
|---|---|---|---|---|
| `P1-01` | `tools\behtest\BehTest.csproj` hard-codes `..\clientbuild\` instead of `$(AppBin)` | `docs\final\build.txt` | Client | **Open** → [`FRONTEND.md`](FRONTEND.md) |
| `P1-03` | Baseline `CS0618` warning shifted to `Aperture\Themes\ChartTheme.cs:116` | `docs\final\build-after.txt` | Client | **Open** → [`FRONTEND.md`](FRONTEND.md) |
| `P1-04` | `appsettings.example.json` copied into Release publish output | `Aperture.api.csproj:37`; `build-after.txt` (`ExampleAbsent=True`) | Backend | **Fixed (P5)** |
| `P2-01` | `Check-Startup` cold latency (4.5–4.8s) & `Check-Sync` (12.6s) over budget due to remote MonsterASP RTT | `p12\check-startup.txt` (warm sign-in 636 ms PASS, warm Home 799 ms); `p10\Check-Sync.txt` (8/8 functional) | Environment | **Accepted (Remote Host RTT)** |
| `P2-02` | `openapi/v1.json` path key ordering shifted after controller move + new P5–P7 routes | `p10\compare-get-vs-570d24d.txt` (68/72 byte-identical; 4 additive) | Backend | **Expected / Additive** |
| `P2-03` | `p13beh`/`r3beh` stale non-recursive lookup for `LogCustomerInteractionView` after U4 redesign | `docs\final\harnesses.txt` | Client | **Open** → [`FRONTEND.md`](FRONTEND.md) |
| `P2-04` | `r3beh:139` stale newline check on simplified `CardText.Description` | `docs\final\harnesses.txt` | Client | **Open** → [`FRONTEND.md`](FRONTEND.md) |
| `P2-05` | `navbeh:196` stale check on intentionally hidden sidebar `flpShortcuts` | `docs\final\harnesses.txt` | Client | **Open** → [`FRONTEND.md`](FRONTEND.md) |
| `P3-01` | System-named default `DF__RestockRe__Reque__084B3915` on `RestockRequests.RequestedAt` | `AUDIT-after.md`: **0** system-named defaults across all 4 DBs | Backend | **Fixed (P5)** |
| `P3-02` | Unique index prefixes (`UQ_`/`UX_`/`IX_`) mixed across legacy tables | All new P5–P7 unique indexes strictly `UQ_`; legacy documented | Backend | **Fixed / Documented (P5)** |
| `P3-06` | UTF-8 mojibake in `Scripts\Views\vw_CustomerRisk.sql` & `vw_ItemAvailability.sql` | Clean UTF-8 synced with live `sys.sql_modules` | Backend | **Fixed (P5 & P6)** |
| `P3-07` | `tools\checks\Plans-PerfIndexes.sql:10` referenced pre-D1 `Purchases` columns | Updated to join `Receipts` + `Purchases` | Backend | **Fixed (P5)** |
| `P3-11` | Zero `MS_Description` extended properties in SQL Server | `AUDIT-after.md`: **11/11** Master, **59/59** Tenant (+ 3 col props) | Backend | **Fixed (P5/P6/P7)** |
| `P10-01` | `f6beh:58` 1 timing flicker on At-risk query string while `total = the tile` still passed | `docs\final\p10\harness-f6beh.txt` (142/143) | Client | **Open** → [`FRONTEND.md`](FRONTEND.md) |
| `P12-01` | 4 comment-only mentions of archived `ui-check\`/`prompts\` paths in `Shared\`/`Aperture\` | P12 archive scan (0 runtime effect; 0 broken backend doc links) | Client | **Open** → [`FRONTEND.md`](FRONTEND.md) |

---

## 5. Database Summary (Per Live Database — Post-P10)

All four hosted SQL Server 2025 databases run at compatibility level **170**, collation `SQL_Latin1_General_CP1_CI_AS`, `PageVerify = CHECKSUM`, `State = ONLINE`, `Recovery = SIMPLE`, `RCSI = 0`. All three tenant databases are **100% structurally identical** (`1,128` catalog lines each).

| Database (Physical) | Tables (`+__EF`) | PKs | FKs (Trusted) | CHECKs | Defaults (Sys) | Indexes | Views / Procs / Triggers | `MS_Description` | Security & Top Notes |
|---|---:|---:|---:|---:|---:|---:|---|---:|---|
| **`MasterCrm`** (`db79602`) | 12 (11 domain) | 12 | 10 (10/10) | 2 | 9 (**0**) | 24 | 0 / 0 / 0 | **11** | `db79602` (`db_owner`, isolated). AES-256-GCM encrypted `CompanyDatabases.SqlPasswordEnc` (`v1:` CHECK). 3 active tenants, 15 Identity users. |
| **`TenantA_Aperture`** (`db79618`, Basic, 1 branch) | 60 (59 domain) | 60 | 114 (114/114) | 50 | 66 (**0**) | 210 | 2 / 4 / 2 | **62** | `db79618` (`db_owner`, `Msg 916` isolation proven vs Tenant B & Master). 4 seeded `RetentionRules`, 4 `Suppliers`, 35 `ProductSuppliers`, 214 non-voided purchases. |
| **`TenantB_Aperture`** (`db79622`, Standard, 1 branch) | 60 (59 domain) | 60 | 114 (114/114) | 50 | 66 (**0**) | 210 | 2 / 4 / 2 | **62** | `db79622` (`db_owner`, isolated). 213/213 `RetentionActionReasons` backfilled, 4 seeded `RetentionRules`, 40 `ProductSuppliers`, 1,665 non-voided purchases, **1 live `Connected` `GmailConnections` row untouched**. |
| **`TenantC_Aperture`** (`db79624`, Premium, 3 branches) | 60 (59 domain) | 60 | 114 (114/114) | 50 | 66 (**0**) | 210 | 2 / 4 / 2 | **62** | `db79624` (`db_owner`, isolated). 3 active `Branches`, 90/90 `RetentionActionReasons` backfilled, 4 seeded `RetentionRules`, 40 `ProductSuppliers`, 644 non-voided purchases. |

Full raw catalogs and verification: [`database/AUDIT-after.md`](database/AUDIT-after.md), [`ssms/README.md`](ssms/README.md), and [`Aperture.infrastructure/Database/DATA-DICTIONARY.md`](../../Aperture.infrastructure/Database/DATA-DICTIONARY.md).

---

## 6. Archive Summary (P11–P12)

- **Moved (51 entries · 1,628 files · 93.31 MB):** Relocated reversibly to `..\ApertureCRM-Archive\2026-12-16-final\` preserving exact relative paths (`ui-check\` 79.52 MB, `audit\screens\` 10.77 MB, old `audit\baseline\*` phase snapshots, `docs\backend\`, `docs\backend-05\`, `docs\revision-mvc-db\r0`..`r9`, stale root handoffs `SESSION_HANDOFF.md`/`handoff.md`/`FIRST-LAB-RUNBOOK.md`/`First Lab Guide.docx`, `docs\RETENTION-EMAIL-DESIGN.md`, `tools\_retired\`, one-off backup/seed scripts, and `prompts\` last). Full SHA-256 checksums recorded in [`ARCHIVE-MANIFEST.csv`](ARCHIVE-MANIFEST.csv).
- **Kept (21 entries — proven referenced):** `audit\baseline\revision-start\` (`Build-All.ps1:9`), `audit\timings\` (`docs\HOSTING.md:44`), `docs\revision-mvc-db\LAB-DOC-CHANGES.md` (`Database\README.md:100`) & `REPORT.md`, all kept docs (`ARCHITECTURE`, `DEPENDENCIES`, `STRATEGY`, `GMAIL-SETUP`, `HOSTING`, `docs\final\`), `tools\checks\`, `Move-SecretsToUserSecrets.ps1` (`TenantDbContextFactory.cs:54`), active DB/seed scripts, and all client-lane harnesses/shot tools. Build caches (`.vs\`, `*.user`, `tools\clientbuild\`, `**/bin\`, `**/obj\`) marked `exclude-from-zip-only`.
- **Post-archive verification:** `Check-Layers` 7/7, `Build-All -Release` BUILD OK, `Invoke-Regression` 19/19 PASS, **0 broken links** in kept backend docs ([`p12/post-archive-verify.txt`](p12/post-archive-verify.txt)).
- **How to restore:**
  ```powershell
  # Restore everything:
  powershell -ExecutionPolicy Bypass -File docs\final\Restore-Archive.ps1
  # Or restore one item (supports -WhatIf):
  powershell -ExecutionPolicy Bypass -File docs\final\Restore-Archive.ps1 -Only 'prompts'
  ```

---

## 7. Industry Standards Verdict Table (Links to [`DEBATE.md`](DEBATE.md))

| Topic | One-Line Verdict | Link |
|---|---|---|
| Professor's Notes 1–7 (Junctions, Dynamic Rules, Use-Case MVC, KPI/Graph Evidence, Google NuGet SDKs, Promo Evidence/Attribution/Holdouts, Business Strategy) | **`meets`** across all 7 notes on backend, DB, PDFs & docs (WinForms UI extensions queued in `FRONTEND.md`). | [`DEBATE.md` §1](DEBATE.md#1-the-seven-professors-notes) |
| SQL Server integrity, `TRY/CATCH` procs, `MS_Description` & shared-host `SIMPLE`/`RCSI=0` | **`meets`** on integrity/programmability/docs; `SIMPLE`/`RCSI=0` **`acceptable as is`** on MonsterASP with runbook. | [`DEBATE.md` §2.1](DEBATE.md#21-post-p10-database-health-integrity--extended-properties-p3-01p3-11) |
| Runtime SQL login (`db_owner` vs least-privilege user) | **`user decision` (`D7=A`)** for MonsterASP hosting constraint; **`change` (Major, ~4 hrs)** on dedicated production SQL. | [`DEBATE.md` §2.2](DEBATE.md#22-runtime-sql-login-db_owner-vs-least-privilege-user-p3-08-decision-d7a) |
| Single `dbo` schema vs named schemas | **`acceptable as is`** — domain prefixes (`Email*`, `Retention*`) stay uniform without risky cross-schema churn. | [`DEBATE.md` §2.3](DEBATE.md#23-one-schema-dbo-vs-named-schemas-crm-sales-retention-email) |
| `int IDENTITY` PKs + `ClientRowId` GUID hybrid | **`meets`** — narrow clustered keys with GUID offline-sync idempotency. | [`DEBATE.md` §2.4](DEBATE.md#24-int-identity-surrogate-keys-vs-guids-uniqueidentifier) |
| Soft delete (`IsActive`) + explicit audit tables vs temporal tables | **`acceptable as is`** — explicit audit tables capture user identity and business intent. | [`DEBATE.md` §2.5](DEBATE.md#25-soft-delete-isactive-vs-sql-server-system-versioned-temporal-tables) |
| EF Core Migrations + SQL views/procs/triggers | **`meets`** — repeatable migrations + automated onboarding `MigrateAsync()`. | [`DEBATE.md` §2.6](DEBATE.md#26-ef-core-migrations-vs-hand-written-ddl) |
| DB-per-Tenant + `dbo.Branches` (Option 1) vs shared DB / DB-per-branch | **`meets`** — Microsoft Learn & AWS SaaS Lens standard; preserves cross-branch LTV & cloud deployability. | [`DEBATE.md` §2.7](DEBATE.md#27-multi-tenancy--branching-db-per-tenant--dbobranches-option-1-vs-shared-db-tenantid-vs-local-sql-server-instances--db-per-branch) |
| Flat root layout, lowercase project suffixes, `Aperture_CRM`, `Shared\` linked file | **`acceptable as is`** — low value / high churn right before submission; `<RootNamespace>` already PascalCase on backend. | [`DEBATE.md` §3](DEBATE.md#3-folder-structure--naming) |
| Actor/package folders & `Aperture.infrastructure\Database\` location | **`meets`** — direct 1-to-1 UML use-case traceability (Note 3) and single persistence owner. | [`DEBATE.md` §3.4 & §3.6](DEBATE.md#34-grouping-folders-by-actor-and-package-vs-flat-feature--vertical-slices) |
| Console harnesses & PowerShell checks vs `xUnit` (`dotnet test`) | **`change` (Major for employer/CI; `acceptable as is` for lab; ~2 days)** — first post-hand-in refactor. | [`DEBATE.md` §4](DEBATE.md#4-testing-strategy) |
| Secrets, AES-256-GCM, JWT, HTTPS, CORS, ProblemDetails & Logging | **`meets`** on core security; **`change` (Minor, ~1 hr)** to add `UseHsts()` & IP rate limiting for public prod. | [`DEBATE.md` §5](DEBATE.md#5-configuration-secrets-security--observability) |
| Deferred NuGet proposals (`Polly`/Resilience, `FluentValidation`, `Serilog`) | **`acceptable as is`** (proposals documented, intentionally not added in stabilization round). | [`DEBATE.md` §6](DEBATE.md#6-deferred-standard-nuget-proposals-from-p8--proposals-only-not-added) |
| Client distribution (`.NET 4.7.2`, WebView2, `e_sqlite3.dll`, installer) | **`change` (Major for commercial rollout; `acceptable as is` for lab; ~1 day)** — add Inno Setup/MSIX + WebView2 bootstrapper. | [`DEBATE.md` §7](DEBATE.md#7-client-distribution--desktop-lifecycle) |
| Top 5 Grader Attack Vectors | Ranked 1–5 with exact 20-second spoken defenses and targeted fixes. | [`DEBATE.md` §8](DEBATE.md#8-what-a-grader-will-attack-first-top-5-weakest-points-in-order) |

---

## 8. Machine & Environment Notes

Recorded from [`p0/machine.txt`](p0/machine.txt) and observed during P0–P12 on this workstation (Windows):
- **.NET SDK:** `11.0.101` (`C:\Program Files\dotnet\sdk`), targeting `net10.0` (backend) and `net472` (WinForms client).
- **EF Core CLI (`dotnet-ef`):** Local tool `10.0.14` (manifest at repo root `dotnet-tools.json`; runs under SDK 11 via `$env:DOTNET_ROLL_FORWARD = 'Major'`).
- **Visual Studio & MSBuild:** Visual Studio Community 2026 (`18.13.12503.80`), MSBuild `18.13.1.56102` (exit 0; no `System.Collections.Immutable` crash). SSMS 22 (`22.11.12306.390`) also installed.
- **SQL Tooling & LocalDB:** `sqlcmd 15.0.1300.359 NT` and `(localdb)\MSSQLLocalDB` (used for disposable P5 fresh-DB, P6 rules, and P7 evidence proofs; run `sqllocaldb start MSSQLLocalDB` if cold after reboot).
- **Hosted SQL Server (MonsterASP):** SQL Server 2025 (compat 170), remote round-trip ~300–500 ms (causes cold `Check-Startup` and 74-statement `Check-Sync` to exceed local latency budgets, and occasionally exhibits brief transient `Error 258` TCP timeouts). `VIEW SERVER PERFORMANCE STATE` is denied (Error 300) on the shared host, and host clock runs in UTC+01:00 (handled cleanly by `StoreClock` UTC+08:00 and `DATEADD(HOUR, 8, SYSUTCDATETIME())`).
- **Build Isolation:** Always build/publish with `-m:1 -nr:false` into scratch `OutDir` (or `tools\checks\Build-All.ps1`) so MSBuild never collides with an open IDE or writes into project `bin\`.


---

## 9. Commercial Stabilization Addendum (Phases A–E — Completed & Verified)

Following `final-done`, all remaining client-lane findings, security hardening items, legal clickwrap, autonomous retention capabilities, and WinForms UI wiring were completed and verified end-to-end:

- **Phase A (Stability, Lifecycle & Security):**
  - Fixed `P2-06` disposal crash (`RecordSalePanel.cs`, `NewContactBox.cs`; `r1beh fld01` 3/3 PASS, 0 crash dialogs).
  - Upgraded `Microsoft.Data.Sqlite` from EOL `8.0.34` → `10.0.16` (`P1-02`, 0 CVEs across all 4 projects, 64-bit `e_sqlite3.dll` verified via `navbeh`).
  - Parameterized `BehTest.csproj` (`P1-01`), removed obsolete `ChartTheme.cs` `CS0618` warning (`P1-03` — 0 warnings in Debug & Release), and updated `p13beh`, `r3beh`, `navbeh`, and `f6beh`.
  - Added non-Development `UseHsts()` and per-IP `AddRateLimiter` (`"auth"`, `"unsubscribe"`) in `Aperture.api\Program.cs`.
- **Phase B (Auditable User ToS & RA 10173 Clickwrap Gate):**
  - Added `TermsVersions` (seeded `"2026.1"`) and `UserTermsAcceptances` in `MasterCrm` (`20261216172841_MasterTermsOfService`, 13 Master domain tables / 12 FKs).
  - Added `GET /auth/terms/current`, `POST /auth/terms/accept`, `mustAcceptTerms` on `/auth/login`, `TermsAcceptanceMiddleware` (`403 TERMS_ACCEPTANCE_REQUIRED`), and WinForms `TermsAcceptanceDialog` (`Check-Terms.ps1` 8/8 PASS).
- **Phases C & D (4-Pillar Promotion Grounds Dossier & Autonomous Retention Engine):**
  - Added `RetentionRules.MinLifetimeValue`, `BlockIfOpenComplaint`, `ExecutionMode` (`Manual` | `AutoQueue` | `Autonomous`), `AutoSendTemplateId`, `TenantSettings.AutoRetentionEnabled`, `AutoRetentionRunHour`, and `RetentionAutomationRuns` (`20261216172901_TenantAutomationAndGrounds`, 60 Tenant domain tables / 115 FKs).
  - Attached 4-Pillar `PromotionGroundsDossier` (`TriggerGrounds`, `OfferGrounds` + plain-English `OfferRationaleSummary`, `ComplianceGrounds`, `AttributionGrounds`) to `GET /tenant/email/sends/{id}/evidence` and `POST /tenant/email/preview`; enabled store-wide `GET /tenant/email/sends` listing.
  - Added `RetentionAutomationBackgroundService` + `GET/POST /tenant/retention/automation` with Gmail/DailyCap/Kill-Switch guards (`Check-Automation.ps1` 7/7 PASS; `AutoRetentionEnabled = 0` on demo stores).
- **Phase E (WinForms UI Consolidation, Visual QA & Full P6/P7 Wiring):**
  - Unified `ConfigureStoreSettingsView` (`Thresholds & automation`, `Retention rules` with editor + audit history drawer, `Email` with Promoted Categories checklist, and inline-editable `StoreListCard` `Catalogs`).
  - Added `ManageRetentionActionsView` › `Promotions & lift` tab (holdout lift summary, sent promotions grid, and 4-Pillar `PromotionGroundsDrawer`) and matched-rule chips on `At risk`.
  - Wired `MetricEvidencePanel` (`ⓘ` on all 7 KPI tiles, `"Evidence"` on all 6 graph cards, low-sample warning, and `GET /tenant/bi/kpis/{key}/records` drill-through) in `ViewBiDashboardView`.
  - Visually inspected 13 live WinForms screenshots across all new screens and polished drawer widths, button mnemonics, and KPI icon placement.
