# Frontend / WinForms Client Hand-Off (`FRONTEND.md`)

**From:** Backend & Database Audit/Remediation Agent (`final-p0` → `final-done`)  
**To:** Claude (WinForms Client Lane — `Aperture\`, `Shared\`, client harnesses)  
**Date:** 2026-12-16  

---

## 1. Backward Compatibility Guarantee

Zero files under `Aperture\`, `Shared\`, or client harnesses were edited during this round. Every backend change (P5–P8) is **strictly additive**:
- **`Compare-Errors.ps1`:** **20/20** identical to `570d24d`.
- **`Compare-BiSummary.ps1`:** **0 non-evidence differences** vs `570d24d` (only the 13 additive `.evidence` objects on the 7 KPIs + 6 graphs).
- **`Compare-Get.ps1`:** **68/72** routes byte-for-byte identical; the 4 diffs are purely additive (`openapi/v1.json`, `tenant/risk` additive `matchedRuleId`/`matchedRuleName`, `tenant/bi/summary` ×2 additive `.evidence`).
- **Existing WinForms client builds & passes:** `Build-All.ps1 -Release` (`0` errors, only baseline `CS0618`), `Invoke-Regression.ps1` (`19/19` post-archive), and 12 re-run harnesses (`435 PASS`, `0` API regressions, `0` crashes).

---

## 2. New API Routes & Additive Fields to Wire into WinForms

All JSON property names below are serialized in standard ASP.NET Core `camelCase`.

### 2.1 BI KPI & Graph Evidence + KPI Drill-Through (Note 4)

- **Additive field on `GET /tenant/bi/summary`:**
  - Each item in `kpis[]` and `graphs.notes[]` now includes an `evidence` object (`MetricEvidence`):
    ```json
    {
      "definition": {
        "key": "repeat-customer-rate",
        "name": "Repeat customer rate",
        "kind": "KPI",
        "question": "Of the people who bought in this period, how many have bought from us more than once?",
        "whyChosen": "...",
        "decision": "...",
        "reading": "...",
        "formula": "...",
        "sources": ["Receipts.CustomerId", "Receipts.PurchaseDate", "Purchases.IsVoided"],
        "filters": ["Period: ...", "Voided sale lines are left out...", "Branch: ..."],
        "grain": "Per customer, in the period",
        "minSample": 30,
        "method": "Reichheld, F. F. and Sasser, W. E. (1990) ..."
      },
      "from": "2025-12-17T00:00:00",
      "to": "2026-12-16T00:00:00",
      "readAt": "2026-12-16T14:53:02.482",
      "counted": 142,
      "excluded": [{ "reason": "Voided sale lines", "count": 12 }],
      "lowSample": false,
      "sampleNote": null,
      "recordsRoute": "tenant/bi/kpis/repeat-customer-rate/records"
    }
    ```
- **New KPI Drill-Through Route:**
  - `GET /tenant/bi/kpis/{key}/records?from=YYYY-MM-DD&to=YYYY-MM-DD&branchId=&page=1&size=25` (`ManagerOrAdmin`, Standard/Premium)
  - Valid `{key}` values: `active-customers`, `repeat-customer-rate`, `inquiry-conversion`, `complaint-resolution`, `average-rating`, `at-risk-customers`, `retention-success`.
  - Returns paged record rows matching the exact denominator/numerator behind that KPI tile.
- **Where it must appear (`Aperture\Views\Shared\ReportsAndAnalytics\ViewBiDashboard\`):**
  1. **KPI Tile Evidence Drawer/Popover:** Add an info/evidence affordance (e.g., `"Why this number?"` link or `i` icon) on each of the 7 KPI tiles showing `definition.question`, `whyChosen`, `formula`, `sources`, `filters`, `grain`, `method`, `counted`, `excluded[]`, and `readAt` timestamp, plus a **"View underlying rows"** button calling `GET /tenant/bi/kpis/{key}/records`.
  2. **Graph Card Evidence Drawer:** Extend each of the 6 graph cards' info/detail panel to render `graphs.notes[i].evidence` alongside the existing chart drill-down.

### 2.2 Dynamic Retention Rules Editor & Audit Trail (Note 2)

- **New Routes (`AdminClient\StoreAdministration\RetentionRulesController`):**
  - `GET /tenant/retention/rules` (`ManagerOrAdmin`, Standard/Premium) → `RetentionRuleDto[]`
  - `GET /tenant/retention/rules/audits?ruleId=&take=50` (`ManagerOrAdmin`, Standard/Premium) → `RetentionRuleAuditDto[]`
  - `POST /tenant/retention/rules` (`AdminClient`) — body: `RetentionRuleSave`
  - `PUT /tenant/retention/rules/{id}` (`AdminClient`) — body: `RetentionRuleSave`
  - `PUT /tenant/retention/rules/{id}/active` (`AdminClient`) — body: `{ "isActive": true|false }`
  - `PUT /tenant/retention/rules/reorder` (`AdminClient`) — body: `{ "ruleIds": [1, 2, 3, 4] }` (reassigns priorities 10, 20, 30, ...)
- **DTOs:**
  - `RetentionRuleSave`: `{ name, description, businessReason, priority, isActive, targetSegment ("At risk"|"Lost"), recommendedActionTypeId, defaultTemplateId, cooldownDays, conditions: [{ logicalGroup (1..9), metric, operator, thresholdValue, compareToSetting }] }`
  - Allowed `metric` values: `CycleRatio`, `DaysSinceLastPurchase`, `EngagedInWindow`, `OpenComplaintDays`, `RecentAvgRating`, `LifetimeValue`, `ReceiptsCount`.
  - Allowed `operator` values: `GT`, `GTE`, `LT`, `LTE`, `EQ`, `NEQ`.
  - Allowed `compareToSetting` values (or `null` when using literal `thresholdValue`): `RecencyMultiplier`, `LostMultiplier`, `ComplaintTimeLimitDays`, `LowRatingThreshold`, `EngagementWindowDays`, `NewCustomerDays`.
  - Additive fields on `GET /tenant/risk` rows: `matchedRuleId`, `matchedRuleName`.
- **Where it must appear:**
  1. **Configure Store Settings → Retention Rules tab** (`AdminClient` editable; `Manager` read-only): list rules ordered by `priority`, show live `matchedCustomers` count badge, Up/Down reorder buttons (`PUT .../reorder`), Active toggle (`PUT .../active`), Add/Edit slide-over panel (with condition rows grouped by AND/OR `logicalGroup` and dropdowns for `metric`/`operator`/`compareToSetting`), and an **"Audit history"** drawer (`GET .../audits` showing `action`, `changedByName`, `changedAt`, `beforeJson`/`afterJson`).
  2. **Manage Retention Actions → At-Risk List:** Display `matchedRuleName` chip/column so managers immediately see *which* rule flagged each customer.

### 2.3 Promotion Evidence, Template Categories, Attribution & Holdouts (Notes 1 & 6)

- **New / Extended Routes:**
  - `GET /tenant/retention/actions/{id}/evidence` (`ManagerOrAdmin`) → `ActionEvidenceView` (`actionId`, `customerId`, `customerName`, `createdAt`, `insightSource`, `ruleId`, `ruleName`, `ruleBusinessReason`, `riskReasons`, `reasonCodes[]`, `items[]` with `evidenceType`, `metric`, `operator`, `observedValue`, `threshold`, `thresholdSetting`, `sourceTable`, `sourceId`, `summary`, `recordedAt`).
  - `POST /tenant/email/preview` (existing route, additive `evidence` on each `OfferPreview`) → `PreviewEvidence` (`segment`, `reasons`, `ruleId`, `ruleName`, `ruleBusinessReason`, `templateReason`, `lastCategory`, `categoryMatch`, `canEmail`, `notEligibleReason`).
  - `GET /tenant/email/sends/{id}/evidence` (`ManagerOrAdmin`) → `SendEvidenceView` (`eligibility`: `checkedAt`, `consentOptIn`, `consentAt`, `consentSource`, `unsubscribed`, `addressValid`, `cooldownDays`, `lastPromoAt`, `cooldownPassed`, `sentTodayBefore`, `dailyCap`, `segment`; `offer`: `templateId`, `templateName`, `templateReason`, `ruleId`, `ruleName`, `lastCategory`, `categoryMatch`, `valueBand`, `lifetimeValue`; `conversion`: `converted`, `receiptNo`, `convertedAt`, `windowDays`; `action`: nested `ActionEvidenceView`).
  - `GET /tenant/email/holdouts` (`ManagerOrAdmin`) → `PromotionHoldoutSummary` (`holdoutPercent`, `conversionWindowDays`, `sentCount`, `sentConverted`, `sentConversionRatePct`, `holdoutCount`, `holdoutConverted`, `holdoutConversionRatePct`, `incrementalLiftPts`, `items[]`).
  - `GET /tenant/email/templates/{id}/categories` (`ManagerOrAdmin`) & `PUT /tenant/email/templates/{id}/categories` (`AdminClient`, body `{ "categoryIds": [1, 2] }`).
  - `PUT /tenant/email/settings` (`AdminClient`) now accepts optional `promoConversionWindowDays` (1–90, default 30) and `promoHoldoutPercent` (0–50, default 0) alongside `promoCooldownDays` and `promoDailyCap`.
- **Where it must appear:**
  1. **Retention Action detail panel (`Manage Retention Actions`):** Add a read-only **"Frozen evidence"** section calling `GET /tenant/retention/actions/{id}/evidence` showing the triggering rule, business reason, structured `reasonCodes` chips, and observed-vs-threshold table with clickable source references (`ReceiptId` / `ComplaintId` / `FeedbackId`).
  2. **Email Offer modal / Preview panel:** Display `preview.evidence` ("Why this customer", "Why this template", and green/red eligibility checks) *before* clicking Send.
  3. **Sent Email detail panel:** Call `GET /tenant/email/sends/{id}/evidence` to display the frozen send-time RA 10173 consent/opt-out/cooldown/cap checklist, offer rationale, and green **"Converted (Receipt #...)"** badge if `conversion.converted == true`.
  4. **Email Settings & Template Editor (`Configure Store Settings`):** Add multi-select **Promoted categories** checklist (`GET/PUT .../categories`), plus numeric inputs for **Conversion attribution window (days)** and **Holdout control group (%)**, and a **"Campaign Lift / Holdouts"** summary card calling `GET /tenant/email/holdouts`.

---

## 3. Required Empty & Low-Sample UI States

| State | Condition | Required UI Presentation |
|---|---|---|
| **Low-sample KPI / Graph** | `evidence.lowSample == true` (e.g., `counted < definition.minSample`: `<30` buyers/inquiries/complaints/outcomes, `<10` ratings/category inquiries, `<5` resolved complaints) | Show an amber info badge (e.g., `"Small sample (n=12; min 30)"`) and display `evidence.sampleNote`; never hide the number, but warn managers not to over-react. |
| **Zero-count KPI / Drill-through** | `counted == 0` or drill-through `items.Count == 0` | Show clean empty state explaining the active period/branch filter and showing `excluded[]` counts (e.g., `"0 eligible rows in this period · 4 voided lines excluded"`). |
| **Legacy pre-P7 action/send evidence** | `actionEvidence.items.Count == 0` OR `sendEvidence.eligibility == null` | Show muted banner: `"Recorded before structured evidence tracking was enabled; legacy risk summary shown above."` Never throw `NullReferenceException`. |
| **Holdouts disabled (`0%`)** | `holdouts.holdoutPercent == 0 && holdouts.holdoutCount == 0` | Show `"Holdout control group is off (0%). Enable a 10–20% holdout in Email Settings to measure incremental lift."` and render `sentCount` / `sentConversionRatePct` cleanly while displaying `—` for `holdoutConversionRatePct` and `incrementalLiftPts`. |
| **Empty rule audits** | `audits.Count == 0` | Show `"No rule edits yet — using the 4 seeded system default rules."` |
| **Plan / Role gates** | HTTP `403` on Basic plan (BI/Retention/Rules/Email) or Staff role | Keep existing upgrade/permission banners; hide Admin-only Edit/Reorder/Toggle controls for Managers while keeping read-only Rules/Evidence views visible. |

---

## 4. Client-Lane Findings to Fix (P1, P2, P10, P12)

| ID | Severity | Location | Root Cause & Evidence | How to Prove the Fix |
|---|---|---|---|---|
| **`P2-06`** | **Major** | `Aperture\Views\Shared\CustomerManagement\RecordCustomerTransaction\RecordSalePanel.cs:82–91` & `NewContactBox.cs:44` | Unhandled `ObjectDisposedException: Cannot access a disposed object. Object name: 'TextBox'` observed live during P2 `r1beh fld01` (screenshot captured). `ShowNextReceiptAsync` writes `txtReceipt.Text` after an `await` without checking `if (IsDisposed \|\| txtReceipt.IsDisposed) return;`; `NewContactBox.cs:44` calls `BeginInvoke` without checking `IsDisposed \|\| !IsHandleCreated`. | Add disposal guards after every `await` / before `BeginInvoke` in both controls. Re-run `powershell -ExecutionPolicy Bypass -File tools\checks\Invoke-Harness.ps1 -Name r1beh -HarnessArgs fld01` and confirm 3/3 PASS with zero modal crash dialogs (then run `Cleanup_TenantB_RevisionTests.sql`). |
| **`P1-02`** | **Major** | `Aperture\Aperture.csproj:70` | `Microsoft.Data.Sqlite` `8.0.34` is on the `.NET 8` support branch, which reached EOL on 2026-11-10 (0 CVEs today, flagged in P1 `build.txt`). | Evaluate upgrading to a supported `net472`-compatible `Microsoft.Data.Sqlite` release (updating the `IncludeSqliteWin64Native` comment if `SQLitePCLRaw` version changes), rebuild via `Build-All.ps1 -Release`, and re-run `Invoke-Regression.ps1` + `navbeh` (verifying 64-bit `e_sqlite3.dll` loads cleanly). |
| **`P1-01`** | **Minor** | `tools\behtest\BehTest.csproj` | Hard-codes `..\clientbuild\` instead of honoring `-p:AppBin=...` like the other 25 harnesses (`Invoke-Regression.ps1` works around it by copying into `tools\clientbuild\`). | Parameterize `<AppBin Condition="'$(AppBin)'==''">..\clientbuild</AppBin>`, rebuild `BehTest.csproj` with `-p:AppBin=<scratch>\build\client`, and re-run `Invoke-Regression.ps1` (19/19 PASS). |
| **`P1-03`** | **Minor** | `Aperture\Themes\ChartTheme.cs:116` | Baseline `CS0618` obsolete warning (`FormsPlotBase.Interaction` deprecated in ScottPlot 5.0.47; shifted from line 110 to 116). | Migrate to ScottPlot 5 `UserInputProcessor` (or keep documented); verify `Build-All.ps1 -Release` shows 0 warnings across all 4 projects and `clickbeh` / `r5beh` still pass 100%. |
| **`P2-03`** | **Minor** | `tools\p13beh\Program.cs:144,153` & `tools\r3beh\Program.cs:260,267` | After the U4 redesign (`MainShellForm.cs:484`), `LogCustomerInteractionView` opens inside `FollowUpsView` rather than as a direct child of `pnlContent`. Non-recursive `Controls.OfType<LogCustomerInteractionView>()` returns `null`. | Update both harnesses to search recursively (or inspect `FollowUpsView`'s active tab), re-run `Invoke-Harness.ps1 -Name p13beh -HarnessArgs manager2` (expect 13/13 PASS) and `r3beh` (44/44 PASS). |
| **`P2-04`** | **Minor** | `tools\r3beh\Program.cs:139` | Dashboard card redesign moved two-paragraph `Description + "\n\n" + HowToRead` to `InfoFor(i).TipText`, leaving `Descriptions[i].Text` single-line; harness still asserts `.Contains("\n")`. | Assert `Descriptions[i].Text` non-empty and `InfoFor(i).TipText` contains `HowToRead`; re-run `r3beh` (expect 44/44 PASS). |
| **`P2-05`** | **Minor** | `tools\navbeh\Program.cs:196–198,203` | Sidebar redesign intentionally hid `flpShortcuts` (`Visible = false`, `MainShellForm.cs:409–413`) and `navInteractions`; harness still asserts non-empty `btnOverdue` badge. | Update `navbeh` assertions to match hidden Shortcuts + Follow-ups nav tab; re-run `Invoke-Harness.ps1 -Name navbeh -HarnessArgs <scratch>\nav` (expect 14/14 PASS). |
| **`P10-01`** | **Minor** | `tools\f6beh\Program.cs` (line ~58 timing) | In P10 re-run, `f6beh` passed 142/143 with 1 timing flicker (`At-risk: segment=At risk -> tenant/risk?page=1&size=25&segment=Both`, while `total = the tile` still passed). | Wait for the chip-filter request to settle before asserting the recorded URL in `f6beh`; re-run `Invoke-Harness.ps1 -Name f6beh` (expect 143/143 PASS). |
| **`P12-01`** | **Minor** | `Shared\BiChartKit.cs:18`, `Aperture\Models\Shared\MessageStaff\MessagingDtos.cs:12`, `EmailBuilderClient.cs:26`, `MessageStaffClient.cs:18` | Comment-only mentions of archived paths (`ui-check\`, `prompts\`) discovered during P12 archive scan (zero runtime effect). | Optionally update those 4 doc comments to point at `docs\ARCHITECTURE.md` / `docs\final\REPORT.md` when next editing those files. |


---

## 5. Completion Status (Commercial Stabilization Phases A–E)

All backend P5–P7 APIs, Phase B–D capabilities, empty/low-sample UI states (§3), and client-lane findings (§4: `P2-06`, `P1-02`, `P1-01`, `P1-03`, `P2-03`, `P2-04`, `P2-05`, `P10-01`) are now **implemented in `Aperture\` (WinForms) and verified**:

- **Auth & Legal Clickwrap:** `TermsAcceptanceDialog.cs` wired in `LoginForm.cs` + `SessionClient.cs`.
- **BI Dashboard Evidence & Drill-Through:** `MetricEvidencePanel.cs` wired to all 7 KPI tiles (`ⓘ` / `⚠ ⓘ`) and 6 graph cards (`Evidence`) in `ViewBiDashboardView.cs` + `ViewBiDashboardClient.cs`.
- **Store Settings Hub:** `ConfigureStoreSettingsView.cs` consolidates `Thresholds & automation` (with `AutoRetentionEnabled`, `AutoRetentionRunHour`, `PromoConversionWindowDays`, `PromoHoldoutPercent`, Run Now + run log), `Retention rules` (`RetentionRulesPanel.cs` + `RetentionRuleEditorPanel` + `RuleAuditsPanel`), `Email` (`EmailSettingsPanel.cs` + Promoted Categories checklist), and inline-editable `Catalogs` (`StoreListCard`).
- **Retention & Promotions Pipeline:** `ManageRetentionActionsView.cs` adds Tab 3 `Promotions & lift` (`PromotionsLiftView.cs`), 4-Pillar `PromotionGroundsDrawer.cs`, pre-send dossier summary in `EmailOfferPanel.cs`, frozen evidence link in `ActionPanel.cs`, and matched-rule badges in `ManageRetentionActionsClient.cs`.
