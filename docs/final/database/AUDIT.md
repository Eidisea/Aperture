# Aperture CRM — Final Round P3: Database Audit (As Seen in SSMS)

**Date:** 2026-12-15 (UTC+08:00)  
**Mode:** Read-only (`SELECT` only via `tools\Invoke-AppSql.ps1` using `docs\final\database\catalog.sql`).  
**Raw outputs:**
- `docs\final\database\catalog.sql`
- `docs\final\database\MasterCrm.txt` (`db79602`)
- `docs\final\database\TenantA_Aperture.txt` (`db79618`)
- `docs\final\database\TenantB_Aperture.txt` (`db79622`)
- `docs\final\database\TenantC_Aperture.txt` (`db79624`)

---

## 1. Per-Database Object Summary

All three tenant databases (`TenantA_Aperture`, `TenantB_Aperture`, `TenantC_Aperture`) have **100% identical schema structure** (`Compare-Object` over columns, keys, FKs, CHECKs, defaults, indexes, and SQL modules returned **0 differences**).

| Database (Physical) | Tables | PK/UQ Const. | FKs (Indexed) | CHECKs | Defaults (Sys-Named) | Indexes | Views | Procs | Ext. Props | Compat / Collation / Recovery |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| `MasterCrm` (`db79602`) | 12 | 12 | 10 (10/10) | 2 | 9 (0) | 24 | 0 | 0 | 0 | 170 / `SQL_Latin1_General_CP1_CI_AS` / `SIMPLE` |
| `TenantA_Aperture` (`db79618`) | 48 | 48 | 89 (89/89) | 31 | 50 (1) | 172 | 2 | 4 | 0 | 170 / `SQL_Latin1_General_CP1_CI_AS` / `SIMPLE` |
| `TenantB_Aperture` (`db79622`) | 48 | 48 | 89 (89/89) | 31 | 50 (1) | 172 | 2 | 4 | 0 | 170 / `SQL_Latin1_General_CP1_CI_AS` / `SIMPLE` |
| `TenantC_Aperture` (`db79624`) | 48 | 48 | 89 (89/89) | 31 | 50 (1) | 172 | 2 | 4 | 0 | 170 / `SQL_Latin1_General_CP1_CI_AS` / `SIMPLE` |

---

## 2. Audit by P3 Criterion

### 2.1 Naming
- **Tables:** Consistently plural PascalCase across all domain tables (`Customers`, `Receipts`, `Purchases`, `RetentionActions`, `Conversations`, etc.), with `Feedback` singular (uncountable noun) and standard ASP.NET Identity `AspNet*` tables in Master.
- **Views & Stored Procedures:** Consistently `vw_*` (`vw_CustomerRisk`, `vw_ItemAvailability`) and `usp_*` (`usp_AddToStock`, `usp_RecordPurchase`, `usp_SetStockCount`, `usp_VoidPurchase`); zero `sp_*` prefixes.
- **Primary keys & Foreign keys:** 100% explicitly named (`PK_*`, `FK_<Child>_<Parent>_<Col>`), zero system-generated PK/FK/CHECK names across all 4 databases.
- **Finding `P3-01` (Minor, Backend):** One **system-generated default constraint** exists on all three tenant databases: `RestockRequests.RequestedAt` → `DF__RestockRe__Reque__084B3915` (added in Backend 05 Step B3). This contradicts `Aperture.infrastructure\Database\README.md` §3, which states *"0 system-generated `DF__*` names in Master or any Tenant DB"*.
- **Finding `P3-02` (Minor, Backend):** Unique indexes use **three inconsistent prefixes** across tenant tables: `UQ_` (`UQ_Receipts_ReceiptNo`, `UQ_Branches_BranchName`, `UQ_Users_Username`), `UX_` (`UX_Customers_ClientRowId`, `UX_RetentionActions_OnePending`, `UX_Notifications_Daily_*`, `UX_EmailTemplateBlocks_TemplateId_SortOrder`), and `IX_` (`IX_Customers_ContactNumber`, `IX_Customers_CustomerCode`, `IX_Products_ProductCode`, `IX_EmailSends_ActionId`, `IX_RestockRequests_ProductId_BranchId`), contradicting `README.md` §3 (`UQ_` for unique, `IX_` for non-unique).

### 2.2 Types
- **Money / Decimals:** 100% `decimal(p, s)` (`decimal(12,2)` on `Purchases.Amount`, `Products.UnitPrice`; `decimal(10,2)` on `Plans.MonthlyFee`; `decimal(4,2)` on `TenantSettings` multipliers/rating threshold). Zero `float`, `real`, `money`, or `smallmoney` columns.
- **Dates & Times:** 100% `date` or `datetime2` (plus standard `datetimeoffset` on `AspNetUsers.LockoutEnd`). Zero legacy `datetime` or `smalldatetime` columns. Time rule (UTC in Master, UTC+08:00 `DATEADD(HOUR, 8, SYSUTCDATETIME())` in Tenant) is applied consistently across defaults, views, and procedures.
- **String lengths & `MAX` columns:** Zero `nvarchar(max)` columns on searched/indexed columns (`Customers.CustomerName` is properly bounded; `Suppliers` was already dropped). The only `MAX` columns are legitimate payload blobs (`EmailSends.Body` `nvarchar(max)`, `EmailImages.Bytes` `varbinary(max)`) and standard ASP.NET Identity columns in `MasterCrm`.
- **Flags:** 100% `bit`.
- **Unconstrained string status/role columns (`P3-03`, Major, Backend):**
  - `Users.Role` (`nvarchar(30)`) in tenant databases has **no FK and no `CHECK` constraint** (Master enforces roles via `AspNetRoles`, while Tenant `Users.Role` accepts any string).
  - `Customers.EmailOptInSource` (`nvarchar(20)`) has **no FK and no `CHECK` constraint**.
  - `RestockRequests.Status` (`nvarchar(20)`) uses `CK_RestockRequests_Status` (`'On order'`, `'Received'`, `'Cancelled'`) rather than a lookup table like the other 12 status/kind lookups (D3).
  - *(Note: `InquiryStatusChanges.FromStatus`/`ToStatus` deliberately use `CK_InquiryStatusChanges_FromStatus`/`ToStatus` spanning both `InquiryStatuses` and `WaitlistStatuses` because one audit table tracks transitions for both columns; `RetentionActions.InsightSource` already has `FK_RetentionActions_InsightSources_InsightSource`.)*

### 2.3 Integrity
- **Primary keys:** 100% of tables have a PK (12/12 in Master, 48/48 in each Tenant).
- **Foreign keys:** 10/10 in Master and 89/89 in each Tenant are enabled (`is_disabled = 0`), trusted (`is_not_trusted = 0`), have deliberate delete actions, and **100% (99/99) have a leading non-disabled index** on the child FK column(s).
- **Unique business keys:** Enforced in SQL Server via unique indexes: `Companies.CompanyCode`, `Receipts.ReceiptNo`, `Customers.CustomerCode`, `Customers.ContactNumber`, `Products.ProductCode`, `Branches.BranchName`, `Users.Username`, `Inventories(ProductId, BranchId)`, `CustomFieldOptions(FieldId, OptionValue)`, `EmailSends.ActionId`, `RetentionActions(CustomerId) WHERE Status='Pending'`, plus all `ClientRowId` offline-sync dedupe indexes.
- **CHECK constraints:** 2 in Master (`CK_Companies_SubscriptionDates`, `CK_CompanyDatabases_Encrypted`), 31 in each Tenant covering ratings (`1..5`), quantities (`> 0`), amounts (`> 0`), inventory (`>= 0`), stock counts (`>= 0`), justification length (`>= 15`), lost notes required, single-row tables, encryption prefix `v1:`, email image content-type/dimensions/size, block button/image fields, and all 7 `TenantSettings` threshold ranges. All 33 CHECK constraints are enabled and trusted.
  - *Minor gap:* `SalesService` enforces `Quantity <= 999` and `Amount <= 1,000,000` in C#, while DB `CK_Purchases_Quantity` / `CK_Purchases_Amount` check only `> 0`.

### 2.4 Junction Tables (Professor's Note 1)
- **Existing proper junction tables (composite PKs + dual FKs):**
  1. `AspNetUserRoles` (`PK(UserId, RoleId)`) in `MasterCrm`
  2. `ConversationMembers` (`PK(ConversationId, UserId)`) in Tenant
  3. `MessageMentions` (`PK(MessageId, UserId)`) in Tenant
  4. `CustomerFieldValues` (`PK(CustomerId, FieldId)`) in Tenant
  5. `Purchases` (`PK(PurchaseId)` — associative receipt-line table linking `Receipts` and `Products`/`ProductCategories` with quantity, price, serial, void state)
- **Delimited text / missing junction gaps (`P3-04`, Major — Professor's Note 1):**
  1. **`RetentionActions.RiskReasons`** (`nvarchar(500)`): stores multiple reasons joined by `' · '` (e.g. `No purchase in 206 days (usually every 128) · Complaint open ...`). Live row counts: Tenant A = 0, Tenant B = 213/213 populated, Tenant C = 90/90 populated. Needs a `RiskReasons` lookup table + `RetentionActionReasons` (`PK(ActionId, ReasonId)`) junction table (P5), plus immutable `RetentionActionEvidence` rows for exact observed numbers (P7).
  2. **`EmailTemplates` ↔ `ProductCategories`:** No junction table exists (`EmailTemplateCategories` (`PK(TemplateId, CategoryId)`)) to tie promotional templates to the product categories they promote ("why this offer" in P7).
  3. **`Suppliers` / `ProductSuppliers`:** `Suppliers` was already dropped in migration `20261206052349_DropSuppliers.cs` and does not exist in any live database (`NORMALIZATION.md` §3 notes CRM boundary vs ERP). Re-introducing `Suppliers` + `ProductSuppliers` is a **user decision** at P4.
  4. **`UserBranches`:** Currently `Users.BranchId` is 1:N (one branch per user). Multi-branch user assignment (`UserBranches`) is a **user decision** at P4.

### 2.5 Normalization
- Walking `Aperture.infrastructure\Database\NORMALIZATION.md` against the live schema:
  - 1NF/2NF/3NF claims hold for all 12 Master tables and all 36 pre-B1 tables **except** `RetentionActions.RiskReasons` (1NF repeating-group delimited text when multiple risk flags fire simultaneously — addressed in P5) and `NORMALIZATION.md` itself is **out of date** (see `P3-08`).
  - Deliberate denormalizations documented in §3 (`Purchases.ItemName`, `Purchases.CategoryId`, `EmailSends` sent-message snapshot, `CustomerFieldValues` EAV, derived `vw_CustomerRisk`/`vw_ItemAvailability`, tenant `Users` projection for `Msg 916` isolation) are well-reasoned and grader-defensible.
  - The 11 undocumented Backend 05 tables (B1 Messaging, B2 Email blocks/images, B3 RestockRequests) also satisfy 1NF/2NF/3NF, though `RestockRequests.Status` uses a `CHECK` instead of a lookup table.

### 2.6 Programmability
- **Objects:** 2 views (`vw_CustomerRisk`, `vw_ItemAvailability`) and 4 stored procedures (`usp_AddToStock`, `usp_RecordPurchase`, `usp_SetStockCount`, `usp_VoidPurchase`) in all 3 tenant DBs; 0 in Master.
- **Good practices verified:** All 6 objects use schema-qualified `dbo.*` names, `ANSI_NULLS ON`, `QUOTED_IDENTIFIER ON`, zero dynamic SQL, and `SET NOCOUNT ON` on all 4 procedures.
- **Finding `P3-05` (Major, Backend — Stored Procedure Error Handling & Atomicity):**
  - `usp_RecordPurchase`, `usp_VoidPurchase`, and `usp_SetStockCount` use `SET XACT_ABORT ON` + `BEGIN TRANSACTION`, but lack explicit `BEGIN TRY ... END TRY BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; THROW; END CATCH` blocks.
  - `usp_AddToStock` has **no `SET XACT_ABORT ON`, no transaction, and no `TRY/CATCH`**, and performs a non-atomic `UPDATE` followed by `IF @@ROWCOUNT = 0 INSERT` (race condition if called outside an enclosing transaction).
- **Finding `P3-06` (Minor, Backend — Script Encoding Drift):**
  - All 4 stored procedure `.sql` files in `Aperture.infrastructure\Database\Scripts\StoredProcedures\` match live `sys.sql_modules` byte-for-byte.
  - Both view `.sql` files (`vw_CustomerRisk.sql` and `vw_ItemAvailability.sql`) contain UTF-8 double-encoded mojibake (`Â·` vs live `·`; `Â§` vs live `§`), causing live-vs-file comparison diffs.

### 2.7 Indexes
- **Coverage:** 172 indexes per tenant DB, 24 in Master; 100% of FKs indexed.
- **DMV visibility:** MonsterASP denies `VIEW SERVER PERFORMANCE STATE` (SQL Error `300`), so `sys.dm_db_missing_index_details` and `sys.dm_db_index_usage_stats` cannot be queried on the shared host.
- **Overlapping leading-key indexes inspected:**
  - `Inquiries`: `IX_Inquiries_ProductId_Status` `(ProductId, Status)` and `IX_Inquiries_ProductId_WaitlistStatus` `(ProductId, WaitlistStatus)` share leading key `ProductId` (Minor overlap; both support distinct predicates on waitlist vs status queries — could optionally be consolidated or kept).
  - `Notifications`: 5 indexes lead on `UserId`, all distinct and purposeful (1 timeline index, 1 filtered unread index `WHERE ReadAt IS NULL`, and 3 filtered unique daily-dedupe constraints for Action/Complaint/Item alerts).
- **Finding `P3-07` (Minor, Backend — Stale Index Plan Script):** `tools\checks\Plans-PerfIndexes.sql:10` still queries pre-D1 columns `p.CustomerId`, `p.PurchaseDate`, `p.ReceiptNo` on `dbo.Purchases` (which moved to `dbo.Receipts` in D1) and errors if run today.

### 2.8 Security
- **Finding `P3-08` (Major — User Decision / Hosting Constraint):**
  - All 4 databases connect via MonsterASP's per-database login (`db79602`, `db79618`, `db79622`, `db79624`), which maps to database user **`dbo`** with **`IS_MEMBER('db_owner') = 1`** (`IS_SRVROLEMEMBER('sysadmin') = 0`).
  - **Strength:** Strict per-tenant database isolation is proven (`Check-Isolation.ps1` confirms `Msg 916` on cross-tenant and Master queries), and passwords are encrypted with AES-256-GCM (`SecretProtector`).
  - **Gap vs. industry standard (OWASP & Microsoft Learn Least Privilege):** The runtime API login has `db_owner` (can `DROP TABLE` / `ALTER` schema) instead of a dedicated least-privilege runtime user (`db_datareader` + `db_datawriter` + `EXECUTE` on `usp_*`), separated from a migration login. On MonsterASP shared hosting, creating extra SQL Server logins is typically restricted by the host control panel (contained DB users or host plan upgrade may be required). **Recorded as a User Decision for P4 and DEBATE.md.**

### 2.9 Operations
- **Engine & settings (all 4 DBs):** Compatibility level **170** (SQL Server 2025), Collation `SQL_Latin1_General_CP1_CI_AS`, `PageVerify = CHECKSUM`, `State = ONLINE`.
- **Finding `P3-09` (Major — Operations / Documentation):**
  - **Recovery model is `SIMPLE`** on all 4 DBs (no transaction-log point-in-time recovery; MonsterASP shared hosting default), and **`RCSI = 0` (`is_read_committed_snapshot_on = 0`)** (readers can acquire shared locks and block writers during concurrent BI/sale traffic).
  - **No backup & restore policy/runbook exists** in `docs\` or `Aperture.infrastructure\Database\README.md` (neither backup frequency, retention, RPO/RTO, nor restore-drill steps).
  - **Fresh DB creation from `Scripts\*.sql` or `dotnet ef database update`:** **Untested** in P3 (per brief rule: do not create/drop a throwaway DB without user approval). Furthermore, `Scripts\TenantSchema.sql` is currently **out of date** (missing B3 `RestockRequests`, see `P3-10`).

### 2.10 Documentation in the Database & Markdown Drift
- **Finding `P3-10` (Major, Backend — Database Docs & Schema Script Drift):**
  - `Aperture.infrastructure\Database\Scripts\TenantSchema.sql` includes B1 & B2 (`Conversations`, `EmailTemplateBlocks`) but is **missing B3 (`RestockRequests`)** — regenerating via `dotnet ef migrations script --idempotent` is required.
  - `ERD.md`, `DATA-DICTIONARY.md`, `NORMALIZATION.md`, and `README.md` are **frozen at `mvcdb-r7` (36 tenant tables)** and omit all **11 Backend 05 tables** (`Conversations`, `ConversationKinds`, `ConversationMembers`, `StaffMessages`, `MessageMentions`, `Notifications`, `NotificationKinds`, `EmailTemplateBlocks`, `EmailBlockTypes`, `EmailImages`, `RestockRequests`), and `NORMALIZATION.md` has stale PK/column names (`CustomerFieldValues.ValueId` instead of composite `(CustomerId, FieldId)`; `EmailSends.ToEmail`/`BodyPreview` instead of `ToAddress`/`Body`).
- **Finding `P3-11` (Minor, Backend — Zero `MS_Description` Extended Properties):**
  - `sys.extended_properties` has **0 rows** in all 4 databases; the data dictionary exists only in Markdown, so SSMS Table Designer and Database Diagrams show blank descriptions.
  - **SSMS Database Diagrams readiness:** All 10 Master FKs and 89 Tenant FKs are valid, enabled, and trusted, so SSMS Database Diagrams can draw every relationship cleanly once `sysdiagrams` is initialized (note: `db_owner` permission is present, which SSMS requires to initialize Database Diagrams).

---

## 3. Summary of P3 Findings (Input to P4 `PLAN.md`)

| ID | Severity | Lane | Summary |
|---|---|---|---|
| `P3-01` | Minor | Backend | System-generated default constraint `DF__RestockRe__Reque__084B3915` on `RestockRequests.RequestedAt` (all 3 tenants). |
| `P3-02` | Minor | Backend | Inconsistent unique-index naming prefixes (`UQ_`, `UX_`, `IX_`) vs `README.md` §3 (`UQ_`). |
| `P3-03` | Major | Backend | Unconstrained string columns `Users.Role` (`nvarchar(30)`) and `Customers.EmailOptInSource` (`nvarchar(20)`) lack lookup FKs or `CHECK` constraints (`RestockRequests.Status` uses `CHECK` instead of lookup table). |
| `P3-04` | Major | Backend | Note 1 junction gaps: `RetentionActions.RiskReasons` is delimited `' · '` text (213 rows Tenant B, 90 rows Tenant C); no `EmailTemplateCategories` junction; `Suppliers`/`ProductSuppliers` and `UserBranches` are user decisions. |
| `P3-05` | Major | Backend | Stored procedures (`usp_RecordPurchase`, `usp_VoidPurchase`, `usp_SetStockCount`) lack explicit `TRY/CATCH` + `IF @@TRANCOUNT > 0 ROLLBACK; THROW;`; `usp_AddToStock` lacks `XACT_ABORT`, transaction, and `TRY/CATCH`. |
| `P3-06` | Minor | Backend | Saved view scripts (`vw_CustomerRisk.sql`, `vw_ItemAvailability.sql`) contain UTF-8 mojibake (`Â·`, `Â§`) causing diffs vs live `sys.sql_modules`. |
| `P3-07` | Minor | Backend | `tools\checks\Plans-PerfIndexes.sql:10` references pre-D1 `Purchases` columns (`CustomerId`, `PurchaseDate`, `ReceiptNo`). |
| `P3-08` | Major | User Decision | Runtime API connects as `db_owner` (`dbo`) on all 4 MonsterASP DBs instead of least-privilege login (`db_datareader`/`db_datawriter`/`EXECUTE`). |
| `P3-09` | Major | Backend / User Decision | `SIMPLE` recovery model, `RCSI = 0`, no documented backup/restore plan, and fresh DB creation from `Scripts\*.sql` / `dotnet ef database update` untested. |
| `P3-10` | Major | Backend | `TenantSchema.sql` misses B3 `RestockRequests`; `ERD.md`, `DATA-DICTIONARY.md`, `NORMALIZATION.md`, `README.md` are stale at 36 tables (missing 11 B1–B3 tables + stale PK/column names). |
| `P3-11` | Minor | Backend | Zero `MS_Description` extended properties in SQL Server (data dictionary is Markdown-only). |
