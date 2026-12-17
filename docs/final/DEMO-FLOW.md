# Aperture CRM — End-to-End Use-Case Flow & Final Defense Script

Use this script to walk panelists cleanly through **how Aperture CRM works end-to-end** — from the moment a customer first calls or walks in, through inventory, sales, complaints, BI analytics, dynamic retention rules, promotional email evidence, and multi-tenant governance.

---

## 0. Demo Accounts & Store Tiers (Subscription Plans)

| Plan Tier | Store | Database | Key Demo Accounts | What It Demonstrates |
| --- | --- | --- | --- | --- |
| **Basic** | Shutter Corner | `TenantA_Aperture` | `admin`, `manager`, `staff` | Core CRM: Contacts, Sales, Stock, Inquiries, Complaints, Feedback, Operational PDF |
| **Standard** | Lens & Light *(Main Demo)* | `TenantB_Aperture` | `admin.lenslight`, `manager2` / `manager.lenslight`, `ana.lenslight` | Everything in Basic **+** BI Dashboard (7 KPIs, 6 Graphs, Evidence & Drill-Through), Retention & Dynamic Rules, Gmail Promotions, BI PDF |
| **Premium** | Aperture Digital Cameras | `TenantC_Aperture` | `aperture.admin`, `manager.main`, `staff.main` | Everything in Standard **+** Multi-Branch (`Main Branch`, `IT Park`, `SM Seaside`) branch scoping, Staff Messaging & Mentions |
| **Platform** | SuperAdmin | `MasterCrm` | `superadmin` | Tenant onboarding, plan & subscription management, dedicated DB-per-tenant provisioning |

*(All active customers across all 3 stores are opted in for promotional emails with RA 10173 counter consent, and every store carries 7+ tailored email templates matched to every retention action type.)*

---

## Scenario 1 — Customer Calls for an Inquiry → Waitlist → Stock Arrives → Sale & Consent
**Actors:** Staff (`ana.lenslight` on Lens & Light)  
**Use Cases Covered:** Manage Customers · Log Customer Interaction (Inquiry) · Check Item Availability & Stock Count · Record Customer Transaction

1. **Customer calls asking about a lens (e.g., 24-70mm f/2.8):**
   - Go to **Customers** → click **`+ New customer`** (or open an existing customer) → enter name, mobile (`0917 ...`), email, and tick **Promotional email opt-in** (records RA 10173 consent timestamp, `Counter` source, staff user, and unique unsubscribe token).
2. **Log the Inquiry & Check Stock:**
   - Open the customer's panel → **Log inquiry** (Channel: `Phone`, Category: `Lenses`, Product: out-of-stock item, Subject: *"Checking stock for wedding shoot next month"*).
   - Because stock is `0`, status becomes **`Waiting for Stock`** and the customer joins the product's waitlist (`WaitlistStatus = 'Waiting'`).
   - **Follow-ups** badge in the sidebar automatically increments (overdue inquiry threshold controlled by `TenantSettings.InquiryFollowUpDays`).
3. **Stock arrives & Counter Staff Updates Shelf Count:**
   - Go to **Stock** → click the product → **Record stock count** (enter new quantity, e.g., `5`).
   - The system logs an immutable `StockCountLogs` audit row, flips `vw_ItemAvailability` from `Out of stock` → **`In stock`**, and surfaces the **Waiting customers** list so staff can call them (`Ready to call` in Follow-ups!).
   - Staff clicks **Mark contacted** → `InquiryStatusChanges` logs `Waiting → Contacted`.
4. **Customer Visits & Buys — Closed-Loop Inquiry Conversion:**
   - Go to **Sales** → **`+ Record sale`** → pick the customer, add the lens + accessory lines (with serial number if applicable), pick payment method (`Card` / `Cash` / `E-Wallet`), and save.
   - **What happens automatically in SQL Server:**
     - Generates sequential receipt (`Receipts` + `Purchases`), deducts `Inventories` atomically.
     - Automatically links and closes the open inquiry as **`Converted`** (`Inquiries.ConvertedReceiptId` → receipt!).
     - Immediately stamps any recent promotional email within `PromoConversionWindowDays` (`EmailSends.ConvertedReceiptId`) for closed-loop campaign attribution!
     - Recomputes `LifetimeValue`, `PurchaseCount`, and personal buying cycle live in `vw_CustomerRisk` (never stale cached columns).

---

## Scenario 2 — Post-Sale Complaint → SLA Escalation → Resolution & Low Rating
**Actors:** Staff (`ana.lenslight`) → Manager (`manager2`)  
**Use Cases Covered:** Log Complaint · Follow-Ups & Notifications · Staff Messaging · Record Feedback

1. **Customer reports a defect or repair delay:**
   - Open customer → **Log complaint** → pick Complaint Type (`Delay` or `Product defect`), Priority (`High`), optionally link the specific Receipt, save.
   - Status starts as **`Open`**; `ComplaintStatusChanges` logs the creation.
2. **SLA Tracking & Team Coordination:**
   - Open **Follow-ups** (or click the **Bell** icon in the top bar) → complaints approaching or past `ComplaintTimeLimitDays` (`7 days`) highlight in **Overdue**.
   - On Premium (`Aperture Digital Cameras`), staff can open **Messages** and `@mention` a branch manager to escalate.
3. **State-Machine Resolution (Append-Only Audit):**
   - Open the complaint → transition status pill **`Open → In Progress → Resolved`** with mandatory resolution notes (`ResolvedAt`, `ResolvedBy`, immutable `ComplaintStatusChanges` entry).
   - Notice operational records (`Receipts`, `Inquiries`, `Complaints`, `Feedback`) have **no Edit/Delete CRUD clutter** — mistakes on a receipt use **Void Line** with a required reason so financial/audit history is never rewritten.
4. **Customer Leaves Post-Service Feedback:**
   - Log a 2-star rating (`Feedback`) → `vw_CustomerRisk` averages the last `RatingWindow` (`3`) ratings; if `< LowRatingThreshold` (`2.5`), the customer immediately surfaces under **At risk** via Dynamic Rule #40 (`Low recent rating`)!

---

## Scenario 3 — BI Dashboard → Metric Evidence → Dynamic Rules → 4-Pillar Promotion Dossier → Email Offer → Conversion Lift
**Actors:** Manager (`manager2` on Lens & Light)  
**Use Cases Covered:** View BI Dashboard · Manage Retention Actions · Send Email Offer · Generate PDF Reports

1. **Start on Insights → Dashboard (Executive View):**
   - Show the **7 KPI tiles** and **6 question-titled Graphs** (`Are we keeping the customers we win?`, `What are customers asking about?`, `Where do we let customers down?`, `Which retention actions work?`, `Are complaints handled fast enough?`, `How much customer value is at risk?`).
   - Switch period chips (`Last 12 months` → `Last 3 months`) — tiles and graphs update live.
2. **Defend Any Number Instantly (`ⓘ` Evidence & Drill-Through):**
   - Click the bottom-right **`ⓘ`** icon on any KPI tile (e.g., `Active customers` or `Retention success`) → **Metric Evidence Drawer** slides open showing:
     - Exact business question, why the metric was chosen, decision it supports, formula, grain, SQL tables queried, active filters, counted rows, and explicit **excluded rows** (e.g., voided lines, contacts with no purchases).
     - Amber low-sample warning whenever `counted < minSample` so managers never overreact to tiny samples.
   - Click **`View underlying rows`** → calls `GET /tenant/bi/kpis/{key}/records` and displays the exact live customer/receipt rows backing that tile!
   - Click any bar/slice on **Graph 6 (`How much customer value is at risk?`)** or **`View records`** → jumps straight into **Retention › At risk** filtered to that exact cohort.
3. **Retention › At risk (Rule-Driven Segmentation):**
   - Every row shows `[Matched Rule Name]` + concrete behavioral reason (e.g., `[Gone past the lost point] No purchase in 267 days (usually every 60)`), **Lifetime value**, and **`Email consent = Opted in`**.
   - Tick one or more opted-in customers → click **`Email offer`**.
4. **Pre-Send 4-Pillar Grounds Preview & Tailored Template:**
   - Pick a tailored template matching the action (e.g., `Maintenance Voucher`, `Sensor Cleaning Reminder`, `Personal Gear Offer`, `Priority Service Pass`, `Loyalty Appreciation Discount`).
   - Preview shows the rendered email **plus** the **4-Pillar Promotion Grounds** header (trigger rule, plain-English offer rationale, RA 10173 compliance gate status) *before* sending.
   -*(Note for defense: `Email:TestMode = true` in Development routes test emails safely to the configured test inbox only — never spamming real customer addresses, while still executing the real Google Gmail API SDK + PKCE OAuth flow!)*
5. **Inspect Frozen Evidence & Attribution Lift (`Promotions & lift` Tab):**
   - Switch to **Retention › Promotions & lift**:
     - Top card shows **Promotion attribution & holdout lift** (`GET /tenant/email/holdouts` — sent conversion rate vs. held-out control group rate and incremental lift in percentage points, or a clean `0%` empty state when holdouts are off).
     - Click any sent promotion row → **4-Pillar Promotion Grounds Dossier** slides open showing all 4 pillars:
       1. **Behavioral & Risk Grounds (Trigger):** matched rule, evaluated conditions (observed vs. threshold), anchor receipt & last purchased items, open complaints, recent rating.
       2. **Offer & Merchandising Grounds:** LTV tier (`VIP` / `High` / `Regular`), purchase count, last category, category match (`EmailTemplateCategories`), and plain-English `OfferRationaleSummary`.
       3. **RA 10173 Compliance & Frequency Grounds:** immutable send-time snapshot (`Opt-in`, `ConsentSource`, `Unsubscribed = No`, `Valid Email`, `Cooldown passed`, `Daily Cap` check) protected by SQL `TR_EmailSendEvidence_Frozen` trigger.
       4. **Closed-Loop Attribution Grounds:** whether the customer returned and bought within `PromoConversionWindowDays` (`Converted Receipt #` + amount + days to convert) or was held out as a control.
6. **Export Signed PDF Reports:**
   - Go to **Insights → Reports** → choose **BI report** or **Operational report** → preview summary counts → export clean PDF with charts, KPIs, and evidence footnotes.

---

## Scenario 4 — Semi-Autonomous & Autonomous Retention Engine
**Actors:** Admin Client (`aperture.admin` on Aperture Digital Cameras)  
**Use Cases Covered:** Configure Store Settings (Thresholds & Automation, Dynamic Retention Rules)

1. Go to **Store settings → Retention rules**:
   - Show the 4 seeded system rules evaluated in priority order (`10`, `20`, `30`, `40`), live `Matched` customer counts, and `Execution` mode (`Manual` | `AutoQueue` | `Autonomous`).
   - Click **`+ New rule`** (or double-click an existing rule) → show:
     - **AND/OR condition builder** (`Group 1 = AND`, `Group 2 = OR`) across `DaysSinceLastPurchase`, `CycleRatio`, `OpenComplaintDays`, `RecentAvgRating`, `LifetimeValue`, `ReceiptsCount`.
     - **Commercial Guardrails:** `MinLifetimeValue` (e.g., only offer VIP vouchers above ₱50,000 LTV) and `BlockIfOpenComplaint` (never send a promo email to an angry customer with an unresolved complaint!).
     - **Execution Mode:**
       - `Manual`: flags customer on `At risk` only.
       - `AutoQueue`: daily background worker automatically drafts a `Pending` action with frozen `RetentionActionEvidence` ready for 1-click manager approval.
       - `Autonomous`: automatically rolls holdout dice, verifies RA 10173 gates + daily cap + Gmail connection, sends the email, freezes `EmailSendEvidence`, and closes the loop with zero manual click.
   - Click **`Audit history`** → shows `RetentionRuleAudits` (every create/edit/reorder/toggle logged with before/after JSON and actor name).
2. Switch to **Store settings → Thresholds & automation**:
   - Show the **Autonomous retention & promotion attribution** card: daily sweep kill-switch (`AutoRetentionEnabled`), run hour (`UTC+8`), `PromoConversionWindowDays`, `PromoHoldoutPercent`, **`Run automation now`** on-demand sweep button, and the live `RetentionAutomationRuns` log table.
3. Switch to **Store settings → Email** & **Catalogs**:
   - Show Gmail OAuth status, daily cap / cooldown limits, the 7+ tailored email templates with **Promoted Categories** checklist, **Build with blocks** visual HTML email builder (400 KB PNG/JPEG header upload), and inline-editable **Catalogs** (`StoreListCard` — zero Add/Edit/Archive modal clutter).

---

## Scenario 5 — Security, Legal Compliance & Multi-Tenant Architecture
**Actors:** SuperAdmin (`superadmin`) & Admin Client (`aperture.admin`)

1. **RA 10173 Terms of Service Clickwrap Gate:**
   - Create a new staff user in **Users** → log in as that user → `POST /auth/login` returns `mustAcceptTerms = true`, API middleware blocks every `/tenant/*` and `/master/*` endpoint with **`403 TERMS_ACCEPTANCE_REQUIRED`**, and WinForms immediately displays the **Terms of Service & RA 10173 Data Privacy Policy** modal (`Version 2026.1`).
   - User must tick the checkbox and click **Accept & Continue** → writes an immutable `UserTermsAcceptances` row in `MasterCrm` before any customer PII can be viewed.
2. **True Multi-Tenant Database Isolation + Subscription Branching:**
   - Every tenant company has its **own physical SQL Server database** (`TenantA_Aperture`, `TenantB_Aperture`, `TenantC_Aperture`) with a **dedicated per-tenant SQL login** (`Check-Isolation.ps1` proves cross-DB queries fail at the SQL Server engine with `Msg 916`).
   - **Basic** = core CRM (1 branch); **Standard** = BI + Retention + Gmail; **Premium** = multi-branch (`dbo.Branches` scoping inside the tenant's own database so cross-branch customer LTV, loyalty, and warranty lookups stay unified without distributed joins).
3. **Strict 4-Project MVC & Security Posture:**
   - `Check-Layers.ps1` enforces 7/7 rules: `Aperture.domain` (0 packages, 0 refs), `Aperture.infrastructure` (EF Core, AES-256-GCM `SecretProtector`, `StoreClock`), `Aperture.api` (zero `DbContext`/SQL, HSTS, per-IP rate limiting on `/auth/login` & `/unsubscribe`), `Aperture` WinForms (View-only; only `*Client.cs` calls `ApiClient`).
   - Zero build warnings, zero transitive CVEs across all 4 projects (`Microsoft.Data.Sqlite 10.0.16`, official `Google.Apis.Auth` + `Google.Apis.Gmail.v1`).
