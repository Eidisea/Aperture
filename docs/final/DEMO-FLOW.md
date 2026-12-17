# Aperture CRM — Final Lab Defense Playbook & End-to-End Demo Script

> **Goal:** Score **Excellent (95–90)** on every single row of the **IT13/L Final Laboratory Exam Rubric** by walking panelists smoothly through the full customer lifecycle, live evidence trail, rich HTML promotions, multi-tenant architecture, and security controls in **~7 minutes**.

---

## 0. 30-Second Pre-Flight Checklist (Before Panelists Sit Down)

1. **Start the API (`Aperture.api`):**
   - Visual Studio: Right-click Solution → *Configure Startup Projects* → **Multiple startup projects** → `Aperture.api` (**Start**) + `Aperture` (**Start**) → press **F5**.
   - *Or* PowerShell:
     ```powershell
     dotnet run --project Aperture.api --launch-profile https
     ```
     Wait for `Now listening on: https://localhost:7117`, then launch **`Aperture CRM.exe`** (latest Release build: `C:\Users\User\AppData\Local\Temp\aperture-work\revision\build\client-release\Aperture CRM.exe`).
2. **Open SSMS in the background** connected to MonsterASP showing **`MasterCrm`**, **`TenantA_Aperture`**, **`TenantB_Aperture`**, and **`TenantC_Aperture`** so you can prove live writes and database isolation instantly.
3. **Keep one PowerShell terminal ready** in the repo root in case the panel asks for live automated proof:
   - `powershell -ExecutionPolicy Bypass -File tools\checks\Check-Layers.ps1` → **7/7 PASS** (MVC layer enforcement)
   - `powershell -ExecutionPolicy Bypass -File tools\checks\Check-Isolation.ps1` → **3/3 PASS** (SQL Server `Msg 916` tenant isolation)

---

## 1. Demo Account Directory (By Hierarchy)

*(Passwords are stored in `Aperture.api\appsettings.Development.json` under `SeedUsers`.)*

| Hierarchy / Store | Plan Tier | Database | Role | Username | Best Used For |
| --- | --- | --- | --- | --- | --- |
| **Platform** | SuperAdmin | `MasterCrm` | SuperAdmin | `superadmin` | Master BI, Tenant Onboarding, Plan/Subscription Control |
| **COMP001 — Shutter Corner** | **Basic** | `TenantA_Aperture` | AdminClient / Manager / Staff | `admin`, `manager`, `staff` | Showing Basic plan gate (BI & Retention hidden) |
| **COMP002 — Lens & Light** *(Main Demo)* | **Standard** | `TenantB_Aperture` | AdminClient | `lenslight.admin` | Settings, Email Builder, Gmail Connected |
| **COMP002 — Lens & Light** *(Main Demo)* | **Standard** | `TenantB_Aperture` | **Manager** | **`manager2`** | **BI Dashboard + Evidence + Retention + Email Offer + 4-Pillar Dossier** |
| **COMP002 — Lens & Light** *(Main Demo)* | **Standard** | `TenantB_Aperture` | **Staff** | **`ana.lenslight`** | **Customer, Inquiry/Waitlist, Stock Count, Multi-Line Sale, Complaint** |
| **COMP003 — Aperture Digital Cameras** | **Premium** *(3 Branches)* | `TenantC_Aperture` | **AdminClient** | **`aperture.admin`** | **Dynamic Rules Editor, Rule Audits, Automation Sweep, Email Builder, Catalogs** |
| **COMP003 — Aperture Digital Cameras** | **Premium** *(3 Branches)* | `TenantC_Aperture` | Manager / Staff (3 branches) | `manager.main`, `staff.main`, `manager.itpark`, `staff.itpark`, `manager.seaside`, `staff.seaside` | Branch scoping + Staff Messaging & `@mentions` |

*(All active customers across all 3 stores are opted in with RA 10173 counter consent, and all 3 stores carry 7 rich multi-block HTML email templates with custom `1200×400` header banners.)*

---

## 2. Timed 7-Minute Live Demo Script (Exact Clicks & Spoken Lines)

### Act 1 — Core CRM Lifecycle: Inquiry → Waitlist → Stock → Sale → Complaint (~1.5 min)
**Sign in as:** `ana.lenslight` *(Staff · Lens & Light · Standard)*

1. **Customer & Consent (`Customers`):**
   - Click **`+ New customer`** (or open an existing customer). Point out clean inline validation and the **Promotional email opt-in** checkbox (records RA 10173 `EmailOptInAt`, `EmailOptInSource = 'Counter'`, staff user, and unique `UnsubscribeToken`).
   - Show live search (`Ctrl+K` quick jump or search box), segment pills, and sortable columns.
2. **Customer Calls for an Out-of-Stock Lens (`Log inquiry`):**
   - Open a customer → **Log inquiry** (`Phone`, Category: `Lenses`, pick an out-of-stock item, subject *"Need 24-70mm f/2.8 for weekend wedding"*).
   - **Say:** *"Because stock is 0, Aperture sets status to `Waiting for Stock` and places them on the item's waitlist automatically. Notice our Follow-ups bell and badge track overdue inquiries against the store's threshold."*
3. **Stock Arrives (`Stock` → `Record stock count`):**
   - Open **Stock** → click the item → **Record stock count** (enter new quantity).
   - **Say:** *"Stock counts never silently overwrite numbers—every adjustment writes an immutable `StockCountLogs` audit row, flips `vw_ItemAvailability` to `In stock`, and immediately surfaces waiting customers under Follow-ups → Ready to call."*
4. **Record Multi-Line Sale (`Sales` → `+ Record sale`):**
   - Pick the customer, add 1–2 items, pick payment method (`Card` / `Cash` / `E-Wallet`), save.
   - **Say:** *"In one atomic SQL transaction, Aperture creates the `Receipt` and `Purchases`, deducts `Inventories`, auto-converts the customer's open waitlist inquiry (`Inquiries.ConvertedReceiptId`), stamps any recent promo email for closed-loop conversion attribution (`EmailSends.ConvertedReceiptId`), and updates `vw_CustomerRisk` live. Receipts are append-only—corrections use `Void Line` with a mandatory reason, never silent edits or deletes."*
5. **Post-Sale Complaint & Low Rating (`Follow-ups` / `Complaints`):**
   - Open an open complaint → show the state-machine pill (**`Open → In Progress → Resolved`**) with mandatory resolution notes (`ComplaintStatusChanges` audit log).
   - **Say:** *"If a complaint stays open past the store's 7-day SLA—or the customer leaves a low feedback rating—our rule engine immediately flags them for management."*

---

### Act 2 — Executive BI Dashboard, Metric Evidence & PDF Reports (~1.5 min)
**Sign in as:** `manager2` *(Manager · Lens & Light · Standard)*

1. **7 KPIs & 6 Question-Titled Charts (`Insights → Dashboard`):**
   - Switch period chips (`Last 12 months` → `Last 3 months`) so panelists see every KPI tile and chart recompute live.
2. **Prove Every Number (`ⓘ` Evidence Drawer + Drill-Through):**
   - Click the bottom-right **`ⓘ`** icon on **`Active customers`** or **`Retention success`**.
   - Show the **Metric Evidence Drawer**: business question, why chosen, decision supported, exact formula, SQL tables queried, filters, counted rows, **excluded rows**, and amber low-sample warning whenever `counted < minSample`.
   - Click **`View underlying rows`** → proves live drill-through via `GET /tenant/bi/kpis/{key}/records`.
   - Click **Graph 6 (`How much customer value is at risk?`)** or **`View records`** → jumps directly into **Retention › At risk** filtered to that exact cohort.
3. **Export PDF Report (`Insights → Reports`):**
   - Show **Operational report** and **BI report** preview counts, then click **Export PDF** to display a formatted report with charts, KPIs, and evidence footnotes.

---

### Act 3 — THE CORE DEFENSE MOMENT: Evidence & Offer Basis for Promotional Emails (~2 min)
**Stay signed in as:** `manager2` *(Manager · Lens & Light · Standard)*

> *This directly answers: "What is the basis for offering promotional emails, where is the evidence from the database, and how do staff know what to offer?"*

1. **Show the Live Rules & Offer Guide (`Retention → Rules & offer guide`):**
   - Click the **`Rules & offer guide`** tab right beside `At risk`.
   - Point straight at the live database decision table (`dbo.RetentionRules` + `dbo.RetentionRuleConditions`):
     - **#10 `Gone past the lost point`** · `CycleRatio > LostMultiplier` → Recommended: **`We miss you`**
     - **#20 `Overdue and quiet`** · `CycleRatio > RecencyMultiplier · EngagedInWindow = 0` → Recommended: **`Personal Gear Offer`**
     - **#30 `Complaint open too long`** · `OpenComplaintDays >= ComplaintTimeLimitDays` → Recommended: **`Priority Service Pass`**
     - **#40 `Low recent rating`** · `RecentAvgRating < LowRatingThreshold` → Recommended: **`Maintenance Voucher`**
   - **Say:** *"Staff and managers never guess who needs an email or what to offer. Every priority rule, its exact SQL condition, its business reason, and its recommended email template live right here in the database."*
2. **Show Quantitative Per-Customer Evidence (`Retention → At risk`):**
   - Switch to **`At risk`** → point to the **`Why`** column (`[Gone past the lost point] No purchase in 267 days (usually every 60)`), **`Lifetime value`**, and **`Email consent = Opted in`**.
   - Click a customer's **name** to prove their raw receipts, purchase dates, complaints, ratings, and RA 10173 consent timestamp.
3. **Show Auto-Guided Offer Selection (`Tick 2–3 customers → Email offer`):**
   - Point to the sage **`Rule basis & recommended offer`** box at the top of the drawer listing every selected customer's matched rule, live risk evidence, LTV, and recommended template.
   - Point out that **`Template` automatically pre-selects** the rule's recommended template, **`Based on`** defaults to `At-risk customers`, and **`Why this offer`** drafts a rule-grounded justification.
   - Scroll to **`Preview`** to show the **`[4-Pillar Grounds]`** summary header right above the email copy, and click **`4-Pillar Grounds`** in the top action bar to open the full pre-send dossier *before* sending.
   - *(Reassure the panel: in Development, `Email:TestMode = true` routes sends only to configured test recipients so real customers are never spammed, while running the real Google Gmail API SDK + PKCE OAuth flow.)*
4. **Show Immutable Post-Send Evidence & Conversion Lift (`Retention → Promotions & lift`):**
   - Switch to **`Promotions & lift`** → point out the **Holdout Lift** banner (`GET /tenant/email/holdouts` comparing sent conversion rate vs. held-out control group) and click any sent promotion row.
   - Walk through all **4 Pillars** in the **Promotion Grounds Dossier** (backed by trigger-frozen `RetentionActionEvidence` + `EmailSendEvidence` tables):
     1. **Behavioral & Risk Grounds:** Matched rule, observed vs. threshold, anchor Receipt # & last purchased items, open complaint #, recent rating.
     2. **Offer & Merchandising Grounds:** LTV tier, last category, promoted category match (`EmailTemplateCategories`), and plain-English `OfferRationaleSummary`.
     3. **RA 10173 Compliance Grounds:** Frozen send-time opt-in, source, unsubscribed check, valid email, cooldown check, daily cap check.
     4. **Closed-Loop Attribution Grounds:** Converted Receipt # & amount within 30 days, or held out as a lift control.

---

### Act 4 — Rich HTML Email Builder, Dynamic Rules & Autonomous Retention (~1 min)
**Sign in as:** `aperture.admin` *(AdminClient · Aperture Digital Cameras · Premium · 3 Branches)*

1. **Dynamic Retention Rules & Governance (`Store settings → Retention rules`):**
   - Click **`+ New rule`** → show the **AND/OR condition builder**, **`ExecutionMode`** (`Manual` | `AutoQueue` | `Autonomous`), and commercial guardrails (**`MinLifetimeValue`** + **`BlockIfOpenComplaint`** so the engine never sends a promo email to someone with an unresolved complaint!).
   - Click **`Audit history`** → shows `RetentionRuleAudits` (who changed what rule, when, with before/after JSON).
2. **Autonomous Retention & Attribution (`Store settings → Thresholds & automation`):**
   - Point to the **Autonomous retention & promotion attribution** card: daily sweep kill-switch (`AutoRetentionEnabled`), run hour (`UTC+8`), `PromoConversionWindowDays`, `PromoHoldoutPercent`, **`Run automation now`** button, and live `RetentionAutomationRuns` log.
3. **Rich Multi-Block HTML Email Builder (`Store settings → Email`):**
   - Show all **7 tailored templates** (`We miss you`, `Maintenance Voucher`, `Sensor Cleaning Reminder`, `Personal Gear Offer`, `Follow-Up Check-In`, `Priority Service Pass`, `Loyalty Appreciation Discount`) and the **Promoted categories** checklist (`EmailTemplateCategories`).
   - Click **`Build with blocks`** on `We miss you` or `Loyalty Appreciation Discount` → show the live **Desktop / Phone** HTML preview with our custom `1200×400` Leica-style banner header, personalized placeholders, voucher callout, CTA button, and mandatory RA 10173 unsubscribe footer.
4. **Anti-Clutter Inline Catalogs (`Store settings → Catalogs`):**
   - Show the 4 inline-editable `StoreListCard` grids (`Categories`, `Complaint types`, `Custom fields`, `Retention actions`) — zero repetitive Add/Edit/Archive modal bars; soft-delete (`IsActive = 0`) preserves historical records.

---

### Act 5 — SuperAdmin, Multi-Tenant Isolation & Legal Compliance (~1 min)
**Sign in as:** `superadmin` *(Platform · `MasterCrm`)*

1. **Platform Overview & Subscription Tiers:**
   - Show the 4 Master KPIs, 12-month subscription revenue chart, and 3 plans (`Basic` · `Standard` · `Premium`).
2. **Automated Tenant Onboarding (`Tenants → Onboard tenant`):**
   - Explain the 7-step Mode B onboarding flow: validates plan/code/username → tests live SQL handshake → runs `MigrateAsync()` to create all 60 tables/views/procs/triggers automatically → encrypts SQL password with **AES-256-GCM (`SecretProtector`)** → creates the first `AdminClient` with one-time temp password + compensating rollback on error.
3. **RA 10173 Clickwrap Gate & Isolation Proof:**
   - Explain that any newly created user hits **`403 TERMS_ACCEPTANCE_REQUIRED`** on all `/tenant/*` & `/master/*` endpoints until they accept **`Version 2026.1`** in `TermsAcceptanceDialog` (logged immutably to `MasterCrm.dbo.UserTermsAcceptances`).
   - Show SSMS (4 separate databases) and cite `Check-Isolation.ps1` (**SQL Server `Msg 916`** blocks cross-tenant queries at the login level).

---

## 3. IT13/L Final Laboratory Exam Rubric — Exact Scoring Checklist (95–90 Excellent)

| Rubric Criterion (Excellent 95–90) | Live Demo Proof | Automated / Technical Proof |
| --- | --- | --- |
| **1. MVC Design and Project Organization**<br>*"MVC architecture and project structure are correctly implemented with no errors."* | Show 4 projects in Solution Explorer (`Aperture.domain`, `Aperture.infrastructure`, `Aperture.api`, `Aperture`) grouped by `Actor\Package\UseCase\`. | `Check-Layers.ps1` **7/7 PASS** (`domain` = 0 pkgs/refs; `api` = 0 `DbContext`/SQL; WinForms = View-only, only `*Client.cs` calls `ApiClient`). |
| **2. Database Integration and CRUD**<br>*"Database connection and all CRUD operations work correctly with no errors."* | Show live MonsterASP SSMS (`MasterCrm` 13 tables + 3 Tenant DBs 60 tables / 115 FKs); demo Customer/Rule/Catalog CRUD + atomic multi-line Sale + Void Line. | Repeatable EF Core migrations (`Update-AllDatabases.ps1`), `TRY/CATCH` procs, frozen SQL triggers (`TR_*_Frozen`), soft-delete `IsActive`, `MS_Description` on all tables/columns. |
| **3. Search, Validation, and Security**<br>*"Search, input validation, and exception handling work correctly with no errors."* | Demo `Ctrl+K`, live search/filter/sort; trigger inline validation (empty sale / `<15`-char reason); show RBAC/Plan gates & RA 10173 ToS clickwrap. | Dual client + ProblemDetails validation, JWT/RBAC, AES-256-GCM `SecretProtector`, non-Dev `UseHsts()`, IP rate limiter (`/auth/login`, `/unsubscribe`), `Check-Isolation.ps1` (`Msg 916`), `Check-Terms.ps1` **8/8 PASS**, **0 NuGet CVEs**. |
| **4. Report Generation and User Interface**<br>*"Report/summary and user interface are complete, organized, and functional with no errors."* | Show 7 KPIs + 6 charts + `ⓘ` Metric Evidence + `View underlying rows`; generate Operational & BI PDFs; open Email Builder HTML preview & 4-Pillar Dossier. | DPI-aware Inter UI, single primary CTA per list, inline-editable catalogs, 7 custom `1200×400` PNG banners (`<=400 KB`), `f6beh` **143/143 PASS**, `p13beh`/`r3beh`/`u89beh` PASS. |
| **5. Program Completeness**<br>*"All required features are completed and fully functional."* | Walk Acts 1–5 across Basic, Standard, Premium (3 branches + Messaging), SuperAdmin, Autonomous Retention, and SQLite offline cache. | `Build-All.ps1 -Release` **0 errors, 0 warnings**, `Invoke-Regression.ps1` **19/19 PASS**, `Check-Evidence.ps1` **19/19 PASS**, `Check-RetentionRules.ps1` **12/12 PASS**, `Check-GmailSdk.ps1` **20/20 PASS**, `Check-Automation.ps1` **7/7 PASS**. |

---

## 4. Rapid-Fire Panel Q&A Cheat Sheet (Top 10 Expected Questions)

1. **Q: What is the basis for offering promotional emails? How do staff know what to offer?**
   > **A:** *"Open `Retention → Rules & offer guide`. Every rule in `dbo.RetentionRules` defines the exact database condition (`CycleRatio > LostMultiplier`, `OpenComplaintDays >= 7`, `RecentAvgRating < 2.5`) and maps directly to a recommended email template (`We miss you`, `Personal Gear Offer`, `Priority Service Pass`, `Maintenance Voucher`). When staff click `Email offer`, Aperture automatically displays each customer's matched rule and quantitative evidence and pre-selects the recommended template—then freezes all 4 pillars into `RetentionActionEvidence` and `EmailSendEvidence`."*

2. **Q: Can you prove from the database that a customer really needed that email?**
   > **A:** *"Yes—two ways. Before sending, `vw_CustomerRisk` computes their personal buying cycle, days since last purchase, open complaints, and rating average live from `Receipts`, `Complaints`, and `Feedback`. After sending, `RetentionActionEvidence` and `EmailSendEvidence` are protected by SQL `UPDATE` freeze triggers (`TR_RetentionActionEvidence_Frozen`, `TR_EmailSendEvidence_Frozen`) pointing directly to the anchor `ReceiptId`, `ComplaintId`, or `FeedbackId`."*

3. **Q: How do you ensure compliance with RA 10173 (Philippine Data Privacy Act)?**
   > **A:** *"Three enforced layers: (1) Staff cannot access any `/tenant/*` endpoint until accepting our RA 10173 ToS clickwrap (`403 TERMS_ACCEPTANCE_REQUIRED`, logged to `UserTermsAcceptances`). (2) Promotional emails require recorded opt-in (`EmailOptIn = 1`, timestamp, source, staff ID) and fail closed if unsubscribed, missing email, inside cooldown, or over daily cap. (3) Every email appends a mandatory 1-click unsubscribe link (`UnsubscribeToken`) that works even while logged out."*

4. **Q: What prevents automation from emailing an angry customer with an open complaint?**
   > **A:** *"Every `RetentionRule` has explicit commercial guardrails: `BlockIfOpenComplaint` (default `true`) and `MinLifetimeValue`. During automated sweeps, `RetentionAutomationRepository` skips customers with open complaints or below LTV threshold, enforces `PromoDailyCap`, and immediately halts if `GmailConnections.Status != 'Connected'` or `AutoRetentionEnabled = 0`."*

5. **Q: How do you measure whether promotional emails actually drove sales (not just coincidence)?**
   > **A:** *"Closed-loop last-touch attribution plus an optional holdout control group. When a customer buys within `PromoConversionWindowDays` (default 30 days), the sale stamps `EmailSends.ConvertedReceiptId`. If `PromoHoldoutPercent > 0`, a random control group is recorded in `PromotionHoldouts` without receiving the email so `GET /tenant/email/holdouts` measures true incremental lift in percentage points."*

6. **Q: Why DB-per-tenant with `dbo.Branches` instead of a separate database per branch?**
   > **A:** *"That is the Microsoft Learn and AWS SaaS Lens industry standard (siloed per-tenant isolation + shared tenant schema for branches). Different companies never share a database or SQL login (`Msg 916` isolation), while branches of the same company share one customer profile so cross-branch lifetime value, warranty receipts, and loyalty work without distributed cross-DB transactions."*

7. **Q: How do you prove strict MVC separation?**
   > **A:** *"Run `tools\checks\Check-Layers.ps1` (7/7 PASS): `Aperture.domain` has zero packages and zero project references; `Aperture.api` has zero `DbContext`, EF Core, or SQL; `Aperture.infrastructure` owns all persistence; and the WinForms `Aperture` client has no `Controllers\` folder and only allows `*Client.cs` classes to call `ApiClient`."*

8. **Q: What happens when SuperAdmin onboards a new tenant?**
   > **A:** *"SuperAdmin enters the company details, plan, and pre-created SQL DB login (Mode B). `OnboardingRepository` tests live SQL connectivity, runs EF Core `MigrateAsync()` to create all 60 tables/views/procs/triggers automatically, encrypts the DB password with AES-256-GCM (`SecretProtector`), creates the first `AdminClient` with a one-time temporary password, and rolls everything back if any step fails."*

9. **Q: Can SuperAdmin edit subscription plan pricing or modules?**
   > **A:** *"Pricing (`MonthlyFee`) is data-driven in `MasterCrm.dbo.Plans`, and SuperAdmin manages tenant onboarding, plan upgrades/downgrades, renewals, and suspensions live. Tier module entitlements are enforced centrally at the API authorization and client feature-gate layers so billing tiers remain consistent; a `PUT /master/plans/{code}` editor is a straightforward extension on top of `Plans`."*

10. **Q: What happens if the store's internet connection drops?**
    > **A:** *"The WinForms client maintains an encrypted-friendly local SQLite (`Microsoft.Data.Sqlite 10.0.16`, 0 CVEs) cache refreshed after Home loads (~700 ms median). Staff can keep looking up customers/stock and queue offline transactions with idempotent `ClientRowId` GUIDs that sync safely once the API reconnects."*
