# P7: Evidence Behind Every KPI, Graph, and Promotion (Notes 4, 6, and 7)

**Date:** 2026-12-16  
**Migrations applied to all live tenant databases (`TenantA_Aperture`, `TenantB_Aperture`, `TenantC_Aperture`):**
- `20261216034306_FinalP6RetentionRules` (P6 dynamic rules — applied now that MonsterASP port 1433 is reachable)
- `20261216050912_FinalP7Evidence` (`RetentionActionEvidence`, `EmailSendEvidence`, frozen-evidence triggers `TR_RetentionActionEvidence_Frozen` / `TR_EmailSendEvidence_Frozen`, `EmailSends.ConvertedReceiptId`/`ConvertedAt`/`ConversionWindowDays`, `TenantSettings.PromoConversionWindowDays`)
- `20261216060916_FinalP7Holdouts` (Decision **D3 = A**: `PromotionHoldouts` control-group table + `TenantSettings.PromoHoldoutPercent` default `0`)

---

## 1. KPIs & Graphs — Semantic Layer (`BiMetricCatalog`)
- **Catalog location (`Aperture.domain\Rules\BiMetricCatalog.cs`):** Kept as a strongly-typed code catalog in `Aperture.domain` (zero extra DB round-trips, compile-time verified alongside `BiService` & `BiReport`, versioned in git with the exact SQL/LINQ formulas it describes; argued code-vs-table in `DEBATE.md`).
- **Coverage:** Every one of the **7 KPIs** and **6 Graphs** defines its `Key`, `Name`, `Question`, `WhyChosen`, `Decision`, `Reading`, `Formula`, `Sources`, `Filters`, `Grain`, `MinSample`, and `Method`.
- **Additive `Evidence` on `GET /tenant/bi/summary`:** Every `Kpi` and `GraphNote` now carries an additive `evidence` object combining the catalog entry with live run facts (`from`, `to`, `readAt`, `counted`, `excluded`, `lowSample`, `sampleNote`, `recordsRoute`). Graph 4's `sampleNote` also reports email offer conversion counts within `PromoConversionWindowDays`.
- **KPI drill-through:** New route `GET /tenant/bi/kpis/{key}/records` mirrors `GET /tenant/bi/graphs/{n}/records` across all 7 KPI keys (`active-customers`, `repeat-customer-rate`, `inquiry-conversion`, `complaint-resolution`, `average-rating`, `at-risk-customers`, `retention-success`).
- **PDF parity:** Both `BiReport.cs` and `OperationalReport.cs` now render their "Data sources and definitions" appendix directly from `BiMetricCatalog`, guaranteeing screen and PDF never disagree.

## 2. Promotions — Immutable Decision Audit, Eligibility, Attribution & Holdouts
- **`RetentionActionEvidence`:** Write-once rows frozen by `TR_RetentionActionEvidence_Frozen` recording every matched rule condition (`ObservedValue`, `Threshold`, `ThresholdSetting`, `RuleId`, `SourceTable`, `SourceId`, human `Summary`) plus customer context (`LifetimeValue` & band, `DaysSinceLastPurchase`). Written atomically with every manual or email-offer retention action.
- **`EmailSendEvidence`:** 1:1 frozen snapshot (`TR_EmailSendEvidence_Frozen`) of send-time eligibility (RA 10173 `ConsentOptIn`, `ConsentAt`, `ConsentSource`, `Unsubscribed`, `AddressValid`, `CooldownDays`, `CooldownPassed`, `SentTodayBefore`, `DailyCap`) and offer rationale (`TemplateReason`: `RuleDefault` / `CategoryMatch` via `EmailTemplateCategories` / `StaffChoice`, `LastCategory`, `CategoryMatch`, `ValueBand`, `LifetimeValue`).
- **Outcome attribution (`PromotionEvidence.StampConversionAsync`):** Last-touch attribution within `TenantSettings.PromoConversionWindowDays` (default 30 days) excluding test-mode sends, failed sends, and voided sales — automatically stamped when `SalesRepository` records a purchase, and backfilled for historical sends.
- **Optional Holdout Control Group (Decision D3 = A):** `PromotionHoldouts` + `TenantSettings.PromoHoldoutPercent` (default `0%` so existing sends are untouched unless turned on) + `GET /tenant/email/holdouts` computing emailed conversion rate vs holdout conversion rate (incremental lift).
- **Additive Routes & Privacy:**
  - `GET /tenant/retention/actions/{id}/evidence` (Staff scoped strictly to own assigned actions)
  - `GET /tenant/email/sends/{id}/evidence` (`ManagerOrAdmin`)
  - `POST /tenant/email/preview` includes additive `evidence` per recipient (never sends)
  - `GET /tenant/email/holdouts` (`ManagerOrAdmin`)

## 3. Verification Evidence
- `docs\final\p7\evidence-proof.txt` — `Check-Evidence.ps1` on throwaway LocalDB: **19/19 PASS** (`RESULT: PASS`), proving backfill last-touch rules, frozen triggers, `Down`/re-`Up` reversibility, and 0 system-named defaults.
- `docs\final\p7\api-live-proof.txt` — Live API against migrated MonsterASP `TenantB_Aperture`: **17/17 PASS**, 0 failures, **0 non-evidence differences** on `Compare-BiSummary.ps1` vs `570d24d`.
- `Check-Layers.ps1`: **7/7 PASS**. `Build-All.ps1`: **`BUILD OK` (0 errors, 0 new warnings)**.
