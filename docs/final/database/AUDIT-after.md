# Aperture CRM — Final Round P10: Post-Change Database Audit (`AUDIT-after.md`)

**Date:** 2026-12-16 (UTC+08:00)  
**Mode:** Read-only (`SELECT` only via `tools\Invoke-AppSql.ps1` using `docs\final\database\catalog.sql`).  
**Raw outputs:**
- `docs\final\database\MasterCrm-after.txt` (`db79602`)
- `docs\final\database\TenantA_Aperture-after.txt` (`db79618`)
- `docs\final\database\TenantB_Aperture-after.txt` (`db79622`)
- `docs\final\database\TenantC_Aperture-after.txt` (`db79624`)

---

## 1. Per-Database Object Summary (Before P3 → After P10)

All three tenant databases (`TenantA_Aperture`, `TenantB_Aperture`, `TenantC_Aperture`) remain **100% structurally identical** (`1,128` catalog lines each, identical object counts across every category):

| Database (Physical) | Tables (`+__EF`) | PKs | FKs (Trusted) | CHECKs | Defaults (Sys-Named) | Indexes | Views | Procs | Triggers | `MS_Description` | Compat / Collation / Recovery |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| `MasterCrm` (`db79602`) | 12 *(was 12)* | 12 | 10 (10/10) | 2 | 9 (**0**) | 24 | 0 | 0 | 0 | **11** *(was 0)* | 170 / `SQL_Latin1_General_CP1_CI_AS` / `SIMPLE` |
| `TenantA_Aperture` (`db79618`) | **60** *(was 48)* | 60 | **114** (114/114) | **50** *(was 31)* | **66** (**0**, *was 1*) | **210** *(was 172)* | 2 | 4 | **2** *(was 0)* | **62** *(was 0)* | 170 / `SQL_Latin1_General_CP1_CI_AS` / `SIMPLE` |
| `TenantB_Aperture` (`db79622`) | **60** *(was 48)* | 60 | **114** (114/114) | **50** *(was 31)* | **66** (**0**, *was 1*) | **210** *(was 172)* | 2 | 4 | **2** *(was 0)* | **62** *(was 0)* | 170 / `SQL_Latin1_General_CP1_CI_AS` / `SIMPLE` |
| `TenantC_Aperture` (`db79624`) | **60** *(was 48)* | 60 | **114** (114/114) | **50** *(was 31)* | **66** (**0**, *was 1*) | **210** *(was 172)* | 2 | 4 | **2** *(was 0)* | **62** *(was 0)* | 170 / `SQL_Latin1_General_CP1_CI_AS` / `SIMPLE` |

*(Tenant table breakdown: 59 domain tables + `__EFMigrationsHistory` = 60 tables. Master breakdown: 11 domain tables + `__EFMigrationsHistory` = 12 tables.)*

---

## 2. Verification of Every P3 Audit Finding (`P3-01` .. `P3-11`)

| ID | Severity | Status | Evidence in `*-after.txt` / Repo |
|---|---|---|---|
| `P3-01` | Minor | **FIXED (P5)** | System-named default `DF__RestockRe__Reque__084B3915` replaced by explicit `DF_RestockRequests_RequestedAt`. Live count of `is_system_named = 1` defaults across all 4 DBs is now **0**. |
| `P3-02` | Minor | **FIXED / DOCUMENTED (P5)** | All new P5–P7 unique indexes strictly use `UQ_` (`UQ_Suppliers_SupplierCode`, `UQ_RiskReasons_Code`, `UQ_RetentionRules_Name`), and legacy EF-generated `IX_`/`UX_` conventions are documented without disruptive index churn. |
| `P3-03` | Major | **FIXED (P5)** | Added `CK_Users_Role`, `CK_Customers_EmailOptInSource`, and `dbo.RestockStatuses` lookup table with `FK_RestockRequests_RestockStatuses_Status` across all 3 tenants (all enabled & trusted). |
| `P3-04` | Major | **FIXED (P5 — Note 1)** | Added `RiskReasons` + `RetentionActionReasons` (`PK(ActionId, ReasonId)`, backfilled 213/213 Tenant B and 90/90 Tenant C, 0 unparsed, dual-write with `RetentionActions.RiskReasons` per D6=A), `EmailTemplateCategories` (`PK(TemplateId, CategoryId)`), and `Suppliers` + `ProductSuppliers` (`PK(ProductId, SupplierId)` per D1=B: 4 suppliers, 35/40/40 links across A/B/C). `UserBranches` intentionally rejected per D2=A (`Users.BranchId` 1:N). |
| `P3-05` | Major | **FIXED (P5)** | All 4 stored procedures (`usp_AddToStock`, `usp_RecordPurchase`, `usp_SetStockCount`, `usp_VoidPurchase`) now enforce `SET NOCOUNT ON`, `SET XACT_ABORT ON`, explicit `BEGIN TRY ... BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; THROW; END CATCH`, and safe transaction nesting. |
| `P3-06` | Minor | **FIXED (P5/P6)** | `Aperture.infrastructure\Database\Scripts\Views\vw_CustomerRisk.sql` and `vw_ItemAvailability.sql` are clean UTF-8 matching live `sys.sql_modules` (0 mojibake). |
| `P3-07` | Minor | **FIXED (P5)** | `tools\checks\Plans-PerfIndexes.sql:10` updated to join `dbo.Receipts` + `dbo.Purchases`. |
| `P3-08` | Major | **DOCUMENTED CONSTRAINT (D7=A)** | MonsterASP shared hosting binds per-DB logins (`db79602`/`db79618`/`db79622`/`db79624`) to `db_owner` with strict cross-DB isolation (`Check-Isolation.ps1` proves `Msg 916`). Least-privilege target architecture is argued honestly in `docs\final\DEBATE.md`. |
| `P3-09` | Major | **FIXED (P5, D9=B)** | Backup/recovery runbook added to `Aperture.infrastructure\Database\README.md`; fresh-DB migration from scratch proved cleanly on throwaway LocalDB (`docs\final\p5\fresh-db-proof.txt`), and LocalDB `Up`/`Down` round-trips proved again in P10 via `Check-RetentionRules.ps1` and `Check-Evidence.ps1`. |
| `P3-10` | Major | **FIXED (P5 & P9)** | `MasterSchema.sql` and `TenantSchema.sql` regenerated cleanly through `FinalP7Holdouts`; `ERD.md`, `DATA-DICTIONARY.md`, `NORMALIZATION.md`, `README.md`, and `docs\final\ssms\*.png` are 100% synced to all 11 Master + 59 Tenant domain tables and 114 FKs. |
| `P3-11` | Minor | **FIXED (P5/P6/P7)** | `MS_Description` extended properties populated on **100% of domain tables** (11/11 in `MasterCrm`, 59/59 in every tenant DB + 3 column descriptions = 62 per tenant). |

---

## 3. P6 & P7 Schema Additions Verified Live Across All 3 Tenants

- **P6 Dynamic Retention Rules (`FinalP6RetentionRules`):** `RetentionRules` (4 seeded zero-diff system rules), `RetentionRuleConditions` (5 seeded conditions tied to `TenantSettings`), `RetentionRuleAudits`, `RetentionActions.TriggeredRuleId` FK, and updated `dbo.vw_CustomerRisk` returning `MatchedRuleId`.
- **P7 Evidence, Attribution & Holdouts (`FinalP7Evidence`, `FinalP7Holdouts`):** `RetentionActionEvidence`, `EmailSendEvidence`, `PromotionHoldouts` (Decision D3=A), `EmailSends.ConvertedSaleId`/`ConvertedAt`, `TenantSettings.ConversionWindowDays` (30) & `PromoHoldoutPercent` (0), and immutability triggers `TR_RetentionActionEvidence_Frozen` & `TR_EmailSendEvidence_Frozen`.
- **Live Data Integrity:** `TenantB_Aperture.dbo.GmailConnections` untouched (1 `Connected` row intact); all seeded sales, customers, complaints, feedback, and backfilled `RetentionActionReasons` intact across Tenants A, B, and C.
