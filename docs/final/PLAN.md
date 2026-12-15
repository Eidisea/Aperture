# Aperture CRM — Final Round P4: Remediation & Feature Plan (`PLAN.md`)

**Date:** 2026-12-15 (UTC+08:00)  
**Baseline tags:** `final-p0` (`6234d1c`), `final-p1` (`e711571`), `final-p2` (`ad6ad5e` + `daab183`), `final-p3` (`f488535`).  
**Status:** **WAITING FOR USER APPROVAL.** No code, schema, or archive changes will begin until you approve this plan and answer the decisions in Section 4.

---

## 1. Non-Negotiable Guardrails
- **Lanes:** Backend agent edits only `Aperture.api\`, `Aperture.domain\`, `Aperture.infrastructure\`, `docs\`, and API-side `tools\checks\`. Client (`Aperture\`, `Shared\`, and client harnesses) is **never edited** here — all client tasks go into `docs\final\FRONTEND.md` for Claude.
- **Additive API & zero-diff defaults:** Existing routes and JSON fields stay intact; new fields/routes are additive. Seeded default retention rules must produce **0 differences** in `Compare-BiSummary.ps1` and the exact same at-risk customer list.
- **Expand → Backfill → Contract:** All schema changes ship via EF Core migrations (`Update-AllDatabases.ps1`). No column is dropped or narrowed without explicit per-database user approval and a table backup to `ROOT\03 Source Code\ApertureCRM-Archive\`.
- **Nothing outward:** Never send a real or test-mode email; never call Google APIs or the deployed API; never touch `TenantB_Aperture.dbo.GmailConnections`.
- **Graded architecture kept:** Option 1 confirmed by user (Database-per-Tenant on MonsterASP + `dbo.Branches` + per-tenant SQL logins with `Msg 916`, MVC 4-project layering, actor/package/use-case folders).

---

## 2. Audit Findings from P1 to P3 (All Blockers & Majors + Bundled Minors)

**Blockers found in P1–P3:** **0** (all 4 projects + 26 harnesses/checks build with 0 errors and 0 new warnings; 0 vulnerable NuGet packages; 0 secrets in git or publish output; 21/23 executed checks passed).

### 2.1 Majors (8 Total)

| ID | Phase | Severity | Lane | Finding & Evidence | Proposed Resolution |
|---|---|---|---|---|---|
| `P1-02` | P1 | **Major** | **Client** | `Aperture\Aperture.csproj` uses `Microsoft.Data.Sqlite 8.0.34` (.NET 8 LTS reached End of Support on Nov 10, 2026; latest `11.0.1`, current LTS `10.x`). | **Hand off to `FRONTEND.md`** for Claude to evaluate upgrading to a supported `netstandard2.0`-compatible `Microsoft.Data.Sqlite` release on `net472`. |
| `P2-06` | P2 | **Major** | **Client** | Unhandled `ObjectDisposedException` (`Object name: 'TextBox'`) dialog during `r1beh-fld01`: `RecordSalePanel.cs:82-91` (`ShowNextReceiptAsync` / `LoadAsync`) and `NewContactBox.cs:44` (`BeginInvoke`) touch `TextBox` controls after `ClosePanel()` disposes the panel. | **Hand off to `FRONTEND.md`** for Claude to add `if (IsDisposed \|\| txtReceipt.IsDisposed) return;` guards in `RecordSalePanel.cs` and `NewContactBox.cs`. |
| `P3-03` | P3 | **Major** | **Backend** | Unconstrained string columns: `Users.Role` (`nvarchar(30)`) and `Customers.EmailOptInSource` (`nvarchar(20)`) lack lookup FKs or `CHECK` constraints; `RestockRequests.Status` uses `CHECK` instead of a lookup table. | **Fix in P5 (`N4`):** Add `CK_Users_Role` (`AdminClient`, `Manager`, `Staff`) and `CK_Customers_EmailOptInSource` (or lookup table `EmailOptInSources` + FK), and `RestockStatuses` lookup + FK (or keep `CK_RestockRequests_Status` — see `N4`). |
| `P3-04` | P3 | **Major** | **Backend** | Note 1 junction gaps: `RetentionActions.RiskReasons` is `' · '`-delimited text (213 rows Tenant B, 90 rows Tenant C); no `EmailTemplateCategories` junction; `Suppliers` already dropped; `UserBranches` TBD. | **Fix in P5 (`N1`, `N2`):** Add `RiskReasons` lookup + `RetentionActionReasons` junction (backfill all 303 rows across B & C) and `EmailTemplateCategories` junction. (`Suppliers`/`ProductSuppliers` and `UserBranches` gated on Decisions **D1** and **D2**.) |
| `P3-05` | P3 | **Major** | **Backend** | `usp_RecordPurchase`, `usp_VoidPurchase`, `usp_SetStockCount` lack explicit `TRY/CATCH` + `IF @@TRANCOUNT > 0 ROLLBACK; THROW;`; `usp_AddToStock` lacks `SET XACT_ABORT ON`, transaction, and `TRY/CATCH`. | **Fix in P5 (`N5`):** EF migration updating all 4 stored procedures with `SET NOCOUNT ON; SET XACT_ABORT ON; BEGIN TRY ... BEGIN TRANSACTION ... COMMIT; END TRY BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; THROW; END CATCH`, and sync `Database\Scripts\StoredProcedures\*.sql`. |
| `P3-08` | P3 | **Major** | **User Decision** | Runtime API connects to all 4 MonsterASP DBs as `db_owner` (`dbo`) instead of a least-privilege runtime user (`db_datareader`/`db_datawriter`/`EXECUTE`). | **Decision D7** (document MonsterASP shared-hosting constraint and least-privilege target in `DEBATE.md` and `HOSTING.md`). |
| `P3-09` | P3 | **Major** | **Backend / User Decision** | `SIMPLE` recovery model, `RCSI = 0`, no documented backup/restore runbook, and fresh DB creation from `Scripts\*.sql` / `dotnet ef database update` untested. | **Fix in P5/P9:** Add a Backup, Recovery & Operations section to `Aperture.infrastructure\Database\README.md` (covering RPO/RTO, MonsterASP backup cadence, `RCSI` rationale, and restore drill). Fresh-DB test gated on **Decision D9**. |
| `P3-10` | P3 | **Major** | **Backend** | `Scripts\TenantSchema.sql` misses B3 `RestockRequests`; `ERD.md`, `DATA-DICTIONARY.md`, `NORMALIZATION.md`, and `README.md` are stale at 36 tables (missing all 11 B1–B3 tables + stale PK/column names). | **Fix in P5 & P7:** Regenerate `Scripts\MasterSchema.sql` and `Scripts\TenantSchema.sql` via `dotnet ef migrations script --idempotent` and fully update `ERD.md`, `DATA-DICTIONARY.md`, `NORMALIZATION.md`, and `README.md` to cover all current + new P5–P7 tables. |

### 2.2 Minors Bundled Into P5–P9 (Backend) vs. `FRONTEND.md` (Client)
- **Backend fixes bundled:** `P1-04` (exclude `appsettings.example.json` from publish output via `CopyToPublishDirectory="Never"`), `P3-01` (replace system-named `DF__RestockRe__Reque__084B3915` with explicit `DF_RestockRequests_RequestedAt`), `P3-06` (fix UTF-8 mojibake in `vw_CustomerRisk.sql` & `vw_ItemAvailability.sql`), `P3-07` (update `tools\checks\Plans-PerfIndexes.sql:10` to join `dbo.Receipts`), `P3-11` (add `MS_Description` extended properties if **Decision D5** approved). (`P2-01` cold latency, `P2-02` OpenAPI JSON key order, and `P3-02` unique-index prefix history will be documented in `REPORT.md` / `DEBATE.md`.)
- **Client items routed to `FRONTEND.md`:** `P1-01` (`BehTest.csproj` `$(AppBin)`), `P1-03` (`ChartTheme.cs:116` `CS0618`), `P2-03` (`p13beh`/`r3beh` U4 `FollowUpsView` lookup), `P2-04` (`r3beh` `CardText` newline), `P2-05` (`navbeh` hidden Shortcuts).

---

## 3. Plan for the 7 Professor's Notes (P5 to P9)

### Note 1 — "It should be junction tables sa SSMS" (Phase P5)
- **Standard & source:** Codd's First Normal Form (1NF — atomic attributes, no repeating groups) and Relational Many-to-Many Associative Entity Modeling (Microsoft Learn: *Database Design Basics* / Elmasri & Navathe, *Fundamentals of Database Systems*, Ch. 7 & 14).
- **Owning Use Cases:** UC-07 (`Manager\ReportsAndAnalytics\ManageRetentionActions`), UC-11 (`AdminClient\StoreAdministration\ConfigureStoreSettings`).
- **Schema decisions:**
  - **`N1` — `RiskReasons` lookup + `RetentionActionReasons` junction (`PK(ActionId, ReasonId)`):**
    - `RiskReasons` (`ReasonId tinyint PK`, `Code nvarchar(40) UQ`, `Label nvarchar(120)`, `Category nvarchar(30)`, `SortOrder smallint`, `IsActive bit`): seeded with canonical codes matching `vw_CustomerRisk` (`OVERDUE_CYCLE`, `LOST_CYCLE`, `OPEN_COMPLAINT_PAST_LIMIT`, `LOW_RECENT_RATING`, `RULE_CUSTOM`).
    - `RetentionActionReasons` (`ActionId int FK -> RetentionActions(ActionId) ON DELETE CASCADE`, `ReasonId tinyint FK -> RiskReasons(ReasonId) ON DELETE NO ACTION`, `ObservedSummary nvarchar(200) NULL`, composite `PK_RetentionActionReasons (ActionId, ReasonId)`, secondary index `IX_RetentionActionReasons_ReasonId`).
    - **Backfill:** Parse all existing `RetentionActions.RiskReasons` across Tenant B (213 rows) and Tenant C (90 rows) by splitting `' · '` and matching prefixes (`No purchase in ...` → `OVERDUE_CYCLE`/`LOST_CYCLE`, `Complaint open ...` → `OPEN_COMPLAINT_PAST_LIMIT`, `Last rating...`/`Last N ratings...` → `LOW_RECENT_RATING`); log any unparseable rows.
    - **Dual-write / Contract:** Keep `RetentionActions.RiskReasons` populated alongside `RetentionActionReasons` during this round so the existing WinForms client & `Compare-Get` stay 100% compatible (see **Decision D6**).
  - **`N2` — `EmailTemplateCategories` junction (`PK(TemplateId, CategoryId)`):**
    - `EmailTemplateCategories` (`TemplateId int FK -> EmailTemplates(TemplateId) ON DELETE CASCADE`, `CategoryId int FK -> ProductCategories(CategoryId) ON DELETE CASCADE`, composite `PK_EmailTemplateCategories (TemplateId, CategoryId)`, secondary index `IX_EmailTemplateCategories_CategoryId`).
    - Backfill sensible default category links on existing demo templates (without breaking template reads). Used in P7 for "why this offer".
  - **`N3` — Optional junctions (pending User Decisions D1 & D2):**
    - `Suppliers` + `ProductSuppliers` (`PK(ProductId, SupplierId)`, `IsPreferred bit`, `SupplierProductCode nvarchar(40)`, `LastCost decimal(12,2)`) — **only if D1 approved**; otherwise documented as deliberately rejected (CRM boundary vs ERP).
    - `UserBranches` (`PK(UserId, BranchId)`, `IsPrimary bit`) — **only if D2 approved**; otherwise documented as 1:N by design.
  - **`N4` — Approved P3 integrity & naming fixes:**
    - Rename `DF__RestockRe__Reque__084B3915` → `DF_RestockRequests_RequestedAt`.
    - Add `CK_Users_Role` (`Role IN ('AdminClient','Manager','Staff')`) and `CK_Customers_EmailOptInSource` (`EmailOptInSource IS NULL OR EmailOptInSource IN ('InStore','Form','Import','Manual','Online','SignUp','ContactForm','Edit')` — verified against live data values before adding!).
    - Add `RestockStatuses` lookup table + FK on `RestockRequests.Status` (consistent with the other 12 lookup tables under D3).
  - **`N5` — Stored procedure `TRY/CATCH` hardening + `MS_Description` extended properties (if D5 approved):**
    - Update `usp_RecordPurchase`, `usp_VoidPurchase`, `usp_SetStockCount`, `usp_AddToStock` with `SET NOCOUNT ON; SET XACT_ABORT ON; BEGIN TRY ... END TRY BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; THROW; END CATCH`.
    - Update `ERD.md`, `DATA-DICTIONARY.md`, `NORMALIZATION.md`, `README.md`, regenerate `Scripts\MasterSchema.sql` and `Scripts\TenantSchema.sql`, fix mojibake in `Views\*.sql`, and export SSMS Database Diagrams to `docs\final\ssms\` (note: exporting images from SSMS GUI requires either SSMS diagram generation or user export — I will verify whether SSMS CLI/automation is available or provide exact steps + generated ERD fallback).
- **Routes (additive):** `GET/PUT /tenant/email/templates/{id}/categories` (under `EmailController`, UC-07/UC-11) and `categories` array added to `EmailTemplate` views.
- **Proof:** `catalog.sql` confirms all new composite PKs, dual FKs, secondary indexes, named constraints, 0 system-named defaults, and 100% backfill count on Tenant B (213) & C (90); `Compare-Get`/`Compare-BiSummary` show 0 regressions.

---

### Note 2 — "It should be dynamic sa mga retentions" (Phase P6)
- **Standard & source:** Externalized Business Rules / Rule Engine Pattern (Martin Fowler, *Patterns of Enterprise Application Architecture* & *RulesEngine*; Microsoft's *RulesEngine* / decision-table CRM segmentation pattern).
- **Owning Use Cases:** UC-11 (`AdminClient\StoreAdministration\ConfigureStoreSettings` for rule management) and UC-07 (`Manager\ReportsAndAnalytics\ManageRetentionActions` for rule evaluation & suggestions).
- **Schema decisions:**
  - **`N6` — `RetentionRules` + `RetentionRuleConditions` + `RetentionRuleAudits`:**
    - `RetentionRules`: `RuleId int PK IDENTITY`, `Name nvarchar(80) UQ`, `Description nvarchar(300)`, `BusinessReason nvarchar(500)` (ties to Note 7), `Priority smallint` (evaluation order), `IsActive bit`, `TargetSegment nvarchar(20)` (`At risk` / `Lost`, `CK`), `RecommendedActionTypeId int NULL FK -> RetentionActionTypes(ActionTypeId)`, `DefaultTemplateId int NULL FK -> EmailTemplates(TemplateId)`, `CooldownDays int NULL` (`CK >= 0 AND <= 365`), `IsSystemDefault bit`, `CreatedAt datetime2`, `UpdatedAt datetime2`, `UpdatedByUserId nvarchar(450) NULL FK -> Users(UserId)`.
    - `RetentionRuleConditions`: `ConditionId int PK IDENTITY`, `RuleId int FK -> RetentionRules(RuleId) ON DELETE CASCADE`, `Metric nvarchar(40)` (`CK` over supported metrics: `DaysSinceLastPurchase`, `CycleRatio` [`DaysSinceLast / ExpectedCycleDays`], `EngagedInWindow`, `OpenComplaintDays`, `ComplaintPastLimit`, `RecentAvgRating`, `LifetimeValue`, `ReceiptsCount`), `Operator nvarchar(12)` (`GT`, `GTE`, `LT`, `LTE`, `EQ`, `NEQ`), `ThresholdValue decimal(18,4) NULL`, `CompareToSetting nvarchar(40) NULL` (allows referencing `TenantSettings` dynamically, e.g. `LostMultiplier`, `RecencyMultiplier`, `ComplaintTimeLimitDays`, `LowRatingThreshold` so existing `TenantSettings` sliders continue to work seamlessly!), `LogicalGroup tinyint` (AND within group, OR across groups).
    - `RetentionRuleAudits`: `AuditId int PK IDENTITY`, `RuleId int NULL FK -> RetentionRules(RuleId) ON DELETE SET NULL`, `Action nvarchar(20)` (`Created`/`Updated`/`Reordered`/`Toggled`), `ChangedByUserId nvarchar(450) FK -> Users(UserId)`, `ChangedAt datetime2`, `BeforeJson nvarchar(max) NULL`, `AfterJson nvarchar(max) NULL`.
- **Service & Evaluator (`Aperture.api\Services\RetentionRuleEvaluator.cs`):**
  - Reads raw customer metrics (from `vw_CustomerRisk` / `IRiskRepository`) and evaluates active `RetentionRules` in `Priority` order.
  - **Zero-diff default seed:** Seed 4 default rules per tenant mirroring `vw_CustomerRisk` verbatim:
    1. Priority 10 (`Lost`): `CycleRatio > LostMultiplier` → Segment `Lost`
    2. Priority 20 (`At risk — Overdue`): `CycleRatio > RecencyMultiplier` AND `EngagedInWindow = 0` → Segment `At risk`
    3. Priority 30 (`At risk — Open complaint past limit`): `ComplaintPastLimit = 1` → Segment `At risk`
    4. Priority 40 (`At risk — Low recent rating`): `RecentAvgRating < LowRatingThreshold` → Segment `At risk`
  - Because the default rules reference `TenantSettings` dynamically via `CompareToSetting`, existing tenants get **100% identical risk lists and 0 differences in `Compare-BiSummary.ps1`**, while an Admin Client can now add custom rules (e.g., VIP `LifetimeValue >= 150000` & `DaysSinceLastPurchase > 45`), edit thresholds, reorder priority, or switch rules off!
  - Link `RetentionActions.TriggeredRuleId int NULL FK -> RetentionRules(RuleId) ON DELETE SET NULL` (additive nullable column) so every action records which rule fired.
- **Routes (additive, under `AdminClient\StoreAdministration` / `RetentionRulesController`):**
  - `GET /tenant/retention/rules` (`ManagerOrAdmin`) — list rules + conditions + recent audits
  - `POST /tenant/retention/rules` (`AdminClient`) — create rule + conditions (audited)
  - `PUT /tenant/retention/rules/{id}` (`AdminClient`) — update rule + conditions (audited)
  - `PUT /tenant/retention/rules/reorder` (`AdminClient`) — bulk priority reorder (audited)
  - `PUT /tenant/retention/rules/{id}/active` (`AdminClient`) — toggle active on/off (audited)
  - `GET /tenant/retention/rules/audits` (`AdminClient`) — view rule change audit log
  - `GET /tenant/risk` response adds additive `matchedRules` / `recommendedActionTypeId` / `recommendedTemplateId` per customer while keeping all existing fields identical.
- **Proof:** `Compare-BiSummary.ps1` = 0 differences; `GET /tenant/risk` default list = identical customers; new `Check-RetentionRules.ps1` tests CRUD, reorder, toggle, rule evaluation change, audit log, and reverts cleanly.

---

### Note 4 — "It should have an evidence sa graphs" (Phase P7, Part A)
- **Standard & source:** Semantic Layer / Governed Metric Catalog Pattern (Kimball & Ross, *The Data Warehouse Toolkit*, 3rd ed., Ch. 1–2; Gartner / dbt Semantic Layer standard: single source of truth for KPI definition, grain, lineage, filters, and statistical sample-size caveats).
- **Owning Use Cases:** UC-06 (`Shared\ReportsAndAnalytics\BiController`), UC-05 (`Shared\ReportsAndAnalytics\ReportsController`).
- **Design decision (`N7` — Metric Catalog in `Aperture.domain` code vs DB table):**
  - **Proposal: strongly-typed catalog in `Aperture.domain\Rules\BiMetricCatalog.cs`** (zero DB round-trips, compile-time checked alongside `BiService` & `BiReport`, versioned in git with the formulas it describes — we will argue code vs table explicitly in `DEBATE.md`).
  - Covers all **7 KPIs** (`active-customers`, `repeat-customer-rate`, `inquiry-conversion`, `complaint-resolution`, `average-rating`, `at-risk-customers`, `retention-success`) and all **6 Graphs** (`graph-1` .. `graph-6`) with:
    - `Key`, `Name`, `BusinessQuestion`, `WhyChosen` (camera-store retention rationale), `DecisionSupported`, `GoodBadGuidance`, `Formula`, `SourceTables` (tables & columns), `DefaultFilters`, `Grain`, `MinSampleSize`, `MethodSource` (named reference: e.g., Fader & Hardie *Customer-Base Audit*, Reichheld / Bain retention economics, Kimball RFM/recency).
- **Additive API fields & routes:**
  - Add optional `Evidence` property (`MetricEvidence`) to `Kpi` and `GraphNote` in `GET /tenant/bi/summary`: carries the catalog entry **plus** live run facts (`PeriodFrom`, `PeriodTo`, `BranchScope`, `RowsCounted`, `RowsExcluded`, `ExclusionReason`, `DataAsOf`, `SampleSize`, `IsLowSample`). Existing `Kpi` and `GraphNote` properties stay untouched!
  - Add **`GET /tenant/bi/kpis/{key}/records`** (mirroring `GET /tenant/bi/graphs/{n}/records`, returning `BiRecordsPage` with `SourceText` + structured `Evidence`) so **every single KPI** drills through to its underlying rows.
  - Upgrade **both PDF reports** (`BiReport.cs` and `OperationalReport.cs`) to build their **"Data sources, methodology, and definitions"** appendix directly from `BiMetricCatalog` so screen and PDF never disagree.
- **Proof:** `Compare-BiSummary.ps1` (ignoring only the new additive `$.kpis[*].evidence` and `$.graphs.notes[*].evidence` paths) shows 0 differences on all existing numbers; new `Check-Evidence.ps1` verifies `Evidence` on all 7 KPIs + 6 graphs, tests `GET /tenant/bi/kpis/{key}/records` for all 7 KPI keys, and verifies PDF text/bytes build cleanly.

---

### Note 6 — "The reason and evidence sa promotion" (Phase P7, Part B)
- **Standard & source:** Immutable Marketing Decision Audit Log & Attribution Window Standard (DMA / ANA Attribution Guidelines; Philippine Data Privacy Act of 2012 **RA 10173** §12 & §16 and **NPC Circular 2023-04** on verifiable consent & opt-out evidence).
- **Owning Use Case:** UC-07 (`Manager\ReportsAndAnalytics\RetentionController`, `Shared\ReportsAndAnalytics\EmailController`).
- **Schema decisions:**
  - **`N8` — `RetentionActionEvidence` (immutable write-once evidence rows):**
    - `EvidenceId int PK IDENTITY`, `ActionId int FK -> RetentionActions(ActionId) ON DELETE CASCADE`, `EvidenceType nvarchar(30)` (`RiskMetric`, `RuleMatch`, `SourceRecord`, `ManualNote`), `MetricName nvarchar(60)`, `ObservedValue nvarchar(120)`, `ThresholdValue nvarchar(120) NULL`, `RuleId int NULL FK -> RetentionRules(RuleId) ON DELETE SET NULL`, `SourceTable nvarchar(40) NULL` (`Receipts`/`Complaints`/`Feedback`/`Inquiries`), `SourceRecordId int NULL`, `CapturedAt datetime2` (`DF_RetentionActionEvidence_CapturedAt`). Written when an action is created and never updated.
  - **`N9` — `EmailSendEvidence` (1:1 immutable send-time decision & eligibility snapshot) + Outcome Attribution:**
    - `EmailSendEvidence`: `SendId int PK FK -> EmailSends(SendId) ON DELETE CASCADE`, `TemplateId int NULL FK -> EmailTemplates(TemplateId) ON DELETE SET NULL`, `MatchedRuleId int NULL FK -> RetentionRules(RuleId) ON DELETE SET NULL`, `WhyCustomer nvarchar(500)` (captured from action evidence), `WhyOffer nvarchar(500)` (rule default template, `EmailTemplateCategories` category match, customer lifetime value band), `ConsentOptIn bit`, `ConsentOptInAt datetime2 NULL`, `ConsentOptInSource nvarchar(40) NULL`, `NotUnsubscribed bit`, `CooldownPassed bit`, `CooldownDaysUsed int`, `DailyCapPassed bit`, `DailySentCountAtSend int`, `DailyCapUsed int`, `ValidEmailAddress bit`, `AllChecksPassed bit`, `CapturedAt datetime2`.
    - **Conversion / Outcome attribution (`N10`):**
      - Add `PromoConversionWindowDays int NOT NULL CONSTRAINT DF_TenantSettings_PromoWindow DEFAULT (30)` (`CK BETWEEN 1 AND 180`) to `TenantSettings`.
      - Add nullable columns on `EmailSends`: `ConvertedReceiptId int NULL FK -> Receipts(ReceiptId) ON DELETE SET NULL`, `ConvertedAt datetime2 NULL`, `ConversionWindowDays int NULL`, plus (if **Decision D3** approved) `IsHoldout bit NOT NULL CONSTRAINT DF_EmailSends_IsHoldout DEFAULT (0)` (or a dedicated `PromotionHoldouts` table so holdout customers never create a fake send!).
      - When a sale is recorded (`SalesRepository`), check if the customer has a `Sent` `EmailSend` within `PromoConversionWindowDays` (not yet attributed) and automatically stamp `ConvertedReceiptId` & `ConvertedAt` as verifiable purchase evidence — fed into Graph 4 & KPI evidence!
- **Routes (additive):**
  - `GET /tenant/retention/actions/{id}/evidence` (`ManagerOrAdmin`, Staff only for own assigned actions)
  - `GET /tenant/email/sends/{id}/evidence` (`ManagerOrAdmin`)
  - `POST /tenant/email/preview` adds an additive `evidence` block per previewed recipient (`whyCustomer`, `whyOffer`, `eligibilityChecks`) — **never sends**.
- **Privacy (RA 10173):** Staff see only their assigned action's evidence (no other customers' PII); consent date, source, and opt-out status are captured verbatim at preview/send time.
- **Proof:** `Check-Evidence.ps1` verifies immutable evidence rows on action creation, preview evidence payload, consent/eligibility snapshot, and conversion attribution on a cleaned-up test sale (zero emails sent).

---

### Note 5 — "It should use API like NuGet" (Phase P8)
- **Claude's reading (confirm in Decision D4):** Use established NuGet libraries and official SDKs for external APIs instead of hand-written HTTP code, starting with Gmail (`Google.Apis.Gmail.v1` + `Google.Apis.Auth`), and document every NuGet package in `docs\DEPENDENCIES.md`.
- **Owning Use Case:** UC-07 (`Aperture.api\Services\Email\GmailClient.cs`).
- **Changes:**
  - Add `Google.Apis.Gmail.v1` and `Google.Apis.Auth` to `Aperture.api\Aperture.api.csproj`.
  - Refactor `GmailClient.cs` to use `GoogleAuthorizationCodeFlow` / `GmailService` (`Users.Messages.Send`) backed by an injectable `HttpClientFactory` / `HttpMessageHandler`, keeping `IGmailClient`, stored encrypted tokens (`GmailConnections`), OAuth scopes (`gmail.send`), and `GmailException` behavior 100% identical.
  - Write a dedicated check (`tools\checks\GmailSdkCheck` or unit-style harness with a fake `HttpMessageHandler`) proving authorization URL, PKCE token exchange, refresh, RFC 2822 send, `invalid_grant`, `429` busy, and daily-limit error mapping — **with zero real HTTP calls and zero emails sent**.
  - Verify `dotnet list package --vulnerable --include-transitive` remains **0 vulnerabilities** across all projects.
  - Write `docs\DEPENDENCIES.md` listing every NuGet package across all 4 projects (version, license, purpose, alternative considered).
  - In `DEBATE.md` (P13), argue whether other hand-written parts (e.g., Polly retries, FluentValidation, Serilog) should adopt standard packages (proposals only; not added in this round).

---

### Note 3 — "It should be based sa USE CASE mvc" (Phase P9, Part A)
- **Standard & source:** Feature-Sliced / Use-Case-Driven MVC (Microsoft Learn: *ASP.NET Core Architecture* & Clean/Layered MVC; graded decision confirmed 2026-12-15).
- **Changes:**
  - Every new controller, service, repository, model, entity, and EF configuration created in P5–P8 lands in its owning use-case folder with a matching namespace.
  - Update `docs\ARCHITECTURE.md` to reflect the confirmed actor/package/use-case folder layout and add every new table, route, service, and repository to the UC-01..UC-12 traceability table.
  - Verify `Check-Layers.ps1` passes **7 of 7**.
  - *(Alignment of existing pre-move backend namespaces in `Aperture.api\Controllers\*` and `Aperture.domain\Entities\*` is gated on **Decision D8**.)*

---

### Note 7 — "Proper strategic and reasons" (Phase P9, Part B)
- **Standard & source:** Balanced Scorecard / Goal-Question-Metric (GQM — Basili et al.) & Customer-Base Audit methodology (Fader, Hardie & Ross).
- **Deliverable:** `docs\STRATEGY.md`, structured for oral defense: ties **every KPI (7), every graph (6), every retention rule (default + custom patterns), and every promotion type** to:
  1. The business goal & why it matters for a specialty camera store (long body-upgrade cycle vs frequent lens/accessory cycle)
  2. The exact database evidence it reads
  3. The operational/strategic action it leads to
  4. The named academic/industry source.

---

## 4. Decisions Needed from You Before P5 Begins

Please reply with your choices for **D1–D9** (or say **"approve all recommended"** to accept every recommended default):

| # | Question | Options | Recommended |
|---|---|---|---|
| **D1** | **`Suppliers` & `ProductSuppliers` (Note 1):** `Suppliers` was already dropped in migration `20261206052349_DropSuppliers.cs` (`NORMALIZATION.md` notes CRM vs ERP boundary). Should we re-introduce `Suppliers` + `ProductSuppliers` so products link to suppliers in SSMS? | **A)** Keep `Suppliers` dropped (document rationale in `NORMALIZATION.md` & `DEBATE.md`; rely on `RetentionActionReasons`, `EmailTemplateCategories`, `ConversationMembers`, `MessageMentions`, `CustomerFieldValues`, `Purchases`).<br>**B)** Re-introduce `Suppliers` + `ProductSuppliers` (`PK(ProductId, SupplierId)`, `IsPreferred`, `SupplierProductCode`, `LastCost`) with seed rows so SSMS diagrams show it. | **A** (or **B** if your professor specifically asked to see `ProductSuppliers` in SSMS) |
| **D2** | **Multi-branch staff (`UserBranches` junction):** Can a staff member/manager work at more than one branch? | **A)** Keep 1:N (`Users.BranchId` — one branch per user, simpler branch scoping).<br>**B)** Add `UserBranches` (`PK(UserId, BranchId)`, `IsPrimary bit`) for multi-branch assignments. | **A** (keeps current `Check-Branches` & client auth claims intact) |
| **D3** | **Promotion holdout group (Note 6 / P7):** Should promotions support a holdout/control group (eligible customers intentionally not emailed) to measure true incremental lift, or only conversion-window attribution? | **A)** Conversion-window attribution (`EmailSends.ConvertedReceiptId` within `PromoConversionWindowDays`) **plus** an optional `PromotionHoldouts` table / opt-in holdout flag (`HoldoutPercent`, default `0%` so existing behavior is unchanged until turned on).<br>**B)** Conversion-window attribution only (no holdout group). | **A** (zero impact at `0%` default, strong oral-defense proof of industry A/B lift methodology) |
| **D4** | **Note 5 ("API like NuGet"):** Do you confirm Claude's reading — replacing hand-written HTTP calls in `GmailClient.cs` with Google's official NuGet libraries (`Google.Apis.Gmail.v1`, `Google.Apis.Auth`) and documenting all NuGet packages in `docs\DEPENDENCIES.md`? | **A)** Yes — proceed with Google SDKs + `DEPENDENCIES.md`.<br>**B)** You meant something else (please describe). | **A** |
| **D5** | **SQL Server `MS_Description` extended properties (P3-11):** Should P5 add `sp_addextendedproperty 'MS_Description'` for tables and key columns so SSMS Table Designer & Diagrams show descriptions? | **A)** Yes — add `MS_Description` for all tables and new/key columns via EF migration.<br>**B)** Keep data dictionary in Markdown only. | **A** |
| **D6** | **Contract step on `RetentionActions.RiskReasons`:** After adding `RetentionActionReasons` and backfilling, should we keep `RetentionActions.RiskReasons` (dual-write) for backward compatibility with the current WinForms client, or drop it? | **A)** Keep `RetentionActions.RiskReasons` in dual-write (additive, zero client breakage; `Compare-Get` stays 0 diffs).<br>**B)** Contract/drop `RetentionActions.RiskReasons` after backing up tables (will require Claude to update the client before it works). | **A** (required so the client keeps working unchanged per Section 4 & 8) |
| **D7** | **SQL runtime login (`P3-08` — `db_owner` on MonsterASP):** MonsterASP provisions one `db_owner` login per database. | **A)** Keep current per-tenant logins (already isolated with `Msg 916`), document the hosting constraint & ideal least-privilege architecture in `DEBATE.md` and `HOSTING.md`.<br>**B)** Attempt creating a least-privilege contained DB user (`db_datareader`/`db_datawriter`/`EXECUTE`) on MonsterASP (risks host permission denial). | **A** |
| **D8** | **Backend namespaces on staged controller/entity move (P0 finding):** All 30 `Aperture.api\Controllers\*` and 29 `Aperture.domain\Entities\*` files were moved into actor/package folders (staged by you/Claude) without updating their C# `namespace` declarations. | **A)** Align namespaces on **new** P5–P8 files only; leave the already-staged 59 moved files untouched (avoids modifying staged work in progress).<br>**B)** Update namespaces on all moved backend controllers/entities too (note: touches files already staged in git). | **A** (cleanest separation from the staged move; note in `DEBATE.md` & `REPORT.md`) |
| **D9** | **Fresh-DB creation proof (`P3-09`):** Brief asks whether a fresh DB can be built from `Scripts\*.sql` or `dotnet ef database update` alone, only on a throwaway DB after asking you. | **A)** Report as untested (no throwaway DB created).<br>**B)** Test on a throwaway LocalDB database on this PC (create → `dotnet ef database update` → verify → drop) if LocalDB is installed, without touching MonsterASP. | **B** (if LocalDB is available; falls back to **A** if not) |
| **D10** | **SSMS Database Diagrams images (`docs\final\ssms\`):** P5 calls for one SSMS Database Diagrams image per database. Because SSMS is a desktop GUI tool, how should we handle this? | **A)** I initialize/verify all FK metadata and generate clean high-res rendered ERD PNGs automatically, **plus** give you a 2-minute checklist to click *Save Diagram* in SSMS if you want literal SSMS screenshots.<br>**B)** Pause at P5 so you can export the literal SSMS Database Diagram PNGs into `docs\final\ssms\` yourself before I tag `final-p5`. | **B** (literal SSMS diagrams directly answer Note 1 *"sa SSMS"*) |

---

## 5. Execution Sequence After Approval
- **P5 (`final-p5`):** Junction tables (`N1`–`N3`), approved P3 DB fixes (`N4`–`N5`), backfill, doc & schema-script refresh, SSMS diagrams.
- **P6 (`final-p6`):** Dynamic retention rules (`N6`), `RetentionRuleEvaluator`, zero-diff default seed, Admin CRUD + audit routes.
- **P7 (`final-p7`):** `BiMetricCatalog` (`N7`), additive `Evidence` on KPIs & graphs, `GET /bi/kpis/{key}/records`, PDF sources appendix, `RetentionActionEvidence` (`N8`), `EmailSendEvidence` (`N9`), outcome attribution (`N10`), preview evidence.
- **P8 (`final-p8`):** `Google.Apis.Gmail.v1` + `Google.Apis.Auth` refactor, fake `HttpMessageHandler` verification, vulnerability check, `docs\DEPENDENCIES.md`.
- **P9 (`final-p9`):** Use-case placement check (`Check-Layers.ps1` 7/7), updated `docs\ARCHITECTURE.md`, oral-defense `docs\STRATEGY.md`.
- **P10 (`final-p10`):** Full `-after` verification (P1, P2, P3 re-runs + zero-diff `Compare-*`).
- **P11–P14:** Archive plan (approval stop) → archive moves → `DEBATE.md` → `REPORT.md` & `FRONTEND.md` (`final-done`).
