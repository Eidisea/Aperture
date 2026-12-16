# Aperture CRM — Retention & Analytics Strategy Guide (`STRATEGY.md`)

This document is written so any team member can defend **every KPI, graph, retention rule, and promotion type** out loud during an oral defense. Every definition here matches `Aperture.domain/Rules/BiMetricCatalog.cs`, `Aperture.domain/Rules/ValueBands.cs`, `dbo.vw_CustomerRisk`, the BI API (`GET /tenant/bi/summary`), and the "Data sources and definitions" section printed in both PDF reports.

---

## 0. The 30-Second Defense Pitch

> *"A specialty camera store does not survive on one-time camera body sales; it survives on repeat ecosystem purchases — lenses, memory cards, tripods, sensor cleanings, repairs, and body upgrades. Because every customer buys on their own personal rhythm (a wedding photographer every 45 days; a hobbyist every 6 months), a fixed '90-day inactive' rule flags hobbyists too early and wedding shooters too late. Aperture CRM therefore measures each customer against their **own personal buying cycle**, combines that recency signal with live service health (open complaints and recent ratings) through **admin-configurable retention rules**, freezes the **immutable evidence** behind every action and promotion, enforces **RA 10173 consent and opt-out rules**, and proves whether promotions actually worked via **receipt conversion attribution and optional holdout control groups**."*

**Foundational sources:**
- Reichheld, F. F. & Sasser, W. E. (1990). *"Zero Defections: Quality Comes to Services."* *Harvard Business Review*, 68(5), 105–111.
- Fader, P. S., Hardie, B. G. S., & Lee, K. L. (2005). *"RFM and CLV: Using Iso-Value Curves for Customer Base Analysis."* *Journal of Marketing Research*, 42(4), 415–430.
- Hughes, A. M. (1994). *Strategic Database Marketing.* Probus Publishing.

---

## 1. The Seven KPIs (Semantic Layer: `BiMetricCatalog`)

Every KPI returned by `GET /tenant/bi/summary` carries an additive `evidence` object (definition, period, counted rows, excluded rows + reason, timestamp, and `lowSample` warning when the denominator is below `minSample`) and supports row-level drill-through via `GET /tenant/bi/kpis/{key}/records`.

### KPI 1 — Active Customers (`active-customers`)
- **Business goal & reason:** Measure the size of the healthy customer base currently buying on their usual rhythm. In specialty camera retail, protecting active repeat buyers is far cheaper than acquiring replacements.
- **Evidence it uses:**
  - *Formula:* Count of customers whose segment in `dbo.vw_CustomerRisk` is `New` or `Active` today (neither `At risk` nor `Lost`).
  - *Sources:* `dbo.vw_CustomerRisk`, `Customers.IsActive`, `Customers.BranchId`.
  - *Filters & grain:* Point-in-time snapshot as of today; excludes inactive customers (`IsActive = 0`) and prospects with zero recorded purchases (no buying rhythm yet); scoped by branch. Minimum sample: `0` (stock count).
- **Action it leads to:** Balances store budget between retention outreach vs. new-buyer acquisition. If active count falls while new-customer sales hold steady, buyers are slipping into `At risk` — inspect the At-Risk list immediately.
- **Named source:** Hughes (1994) *Strategic Database Marketing*; Fader, Hardie & Lee (2005), *JMR* 42(4) (Recency-based customer base health).

### KPI 2 — Repeat Customer Rate (`repeat-customer-rate`)
- **Business goal & reason:** Track whether buyers in the period are returning buyers rather than one-and-done transactions. Repeat purchase is the clearest operational proof of loyalty and ecosystem lock-in (body → lens → accessories).
- **Evidence it uses:**
  - *Formula:* `Buyers in the period with >= 2 non-voided receipts up to period end ÷ total buyers in the period`.
  - *Sources:* `Receipts.CustomerId`, `Receipts.PurchaseDate`, `Purchases.IsVoided`.
  - *Filters & grain:* Per customer in the selected date range (with equal-length prior-period delta); excludes voided sale lines (`IsVoided = 1`); scoped by branch. Minimum sample: `30` buyers (below 30, `lowSample = true` warns against over-reacting to small-sample swings).
- **Action it leads to:** A declining repeat rate means first-time buyers are not returning; managers inspect Graph 1 (New vs. Returning trend) and schedule post-purchase follow-ups (care calls, sensor cleaning reminders, accessory vouchers).
- **Named source:** Reichheld & Sasser (1990), *"Zero Defections: Quality Comes to Services,"* *HBR* 68(5).

### KPI 3 — Inquiry Conversion (`inquiry-conversion`)
- **Business goal & reason:** Measure how effectively the store converts existing inbound product demand into closed sales. Converting a customer who already walked in or messaged is much cheaper than cold marketing.
- **Evidence it uses:**
  - *Formula:* `Inquiries created in the period with Status = 'Converted' ÷ total inquiries created in the period`.
  - *Sources:* `Inquiries.CreatedAt`, `Inquiries.Status`, `Inquiries.ConvertedReceiptId`.
  - *Filters & grain:* Per inquiry created in the date range (still-open inquiries count in the denominator as unconverted); scoped by branch. Minimum sample: `30` inquiries.
- **Action it leads to:** Separates **sales-skill gaps** from **inventory gaps**. Low conversion paired with high `Waiting for Stock` waitlist counts points directly to restocking (`UC-12`), not staff retraining; low conversion with stock on hand points to follow-up discipline.
- **Named source:** Kotler, P. & Keller, K. L. (2016). *Marketing Management* (15th ed.), Pearson (Sales funnel lead-to-customer conversion).

### KPI 4 — Complaint Resolution (`complaint-resolution`)
- **Business goal & reason:** Ensure service failures (faulty lenses, delayed repairs, billing disputes) are closed rather than abandoned. Service recovery literature shows a well-resolved complaint can retain — or even strengthen — loyalty, whereas an unresolved complaint is the #1 trigger of permanent defection.
- **Evidence it uses:**
  - *Formula:* `Complaints created in the period with Status = 'Resolved' ÷ total complaints created in the period`.
  - *Sources:* `Complaints.CreatedAt`, `Complaints.Status`, `Complaints.ResolvedAt`.
  - *Filters & grain:* Per complaint logged in the period; scoped by branch. Minimum sample: `30` complaints.
- **Action it leads to:** Read alongside Graph 5 (resolution speed). If open complaints linger past `TenantSettings.ComplaintTimeLimitDays`, the *Complaint open too long* retention rule automatically flags the customer `At risk` for manager intervention.
- **Named source:** Tax, S. S., Brown, S. W., & Chandrashekaran, M. (1998), *"Customer Evaluations of Service Complaint Experiences,"* *Journal of Marketing* 62(2); **ISO 10002:2018** (*Quality management — Customer satisfaction — Guidelines for complaints handling*).

### KPI 5 — Average Rating (`average-rating`)
- **Business goal & reason:** Capture post-visit customer satisfaction (CSAT) as a **leading indicator** — ratings drop weeks or months before sales drop.
- **Evidence it uses:**
  - *Formula:* `SUM(Feedback.Rating) ÷ COUNT(Feedback)` on a 1–5 scale.
  - *Sources:* `Feedback.Rating`, `Feedback.CreatedAt`.
  - *Filters & grain:* Per rating submitted in the period; scoped by branch. Minimum sample: `10` ratings.
- **Action it leads to:** Guides counter/service staff coaching and feeds the *Low recent rating* retention rule (`RecentAvgRating < LowRatingThreshold`) to reach out to dissatisfied buyers while the visit is still fresh.
- **Named source:** Fornell, C. et al. (1996), *"The American Customer Satisfaction Index,"* *Journal of Marketing* 60(4).

### KPI 6 — At-Risk Customers (`at-risk-customers`)
- **Business goal & reason:** Quantify the exact pool of customers currently showing churn signals who are **still saveable** (distinct from `Lost` customers).
- **Evidence it uses:**
  - *Formula:* Count of active customers whose segment in `dbo.vw_CustomerRisk` is `At risk` today under the tenant's active `RetentionRules`.
  - *Sources:* `dbo.vw_CustomerRisk`, `RetentionRules`, `RetentionRuleConditions`, `TenantSettings`.
  - *Filters & grain:* Point-in-time today; excludes `IsActive = 0`, zero-purchase prospects, and `Lost` customers (counted separately in Graph 6); scoped by branch. Minimum sample: `0`.
- **Action it leads to:** Sets the weekly retention workload. Managers drill into the At-Risk list (ordered by lifetime value / priority), review each customer's matched rule and observed metrics, and assign targeted retention actions or offers.
- **Named source:** Hughes (1994); Fader, Hardie & Lee (2005), *JMR* 42(4) (Proactive churn intervention).

### KPI 7 — Retention Success (`retention-success`)
- **Business goal & reason:** Hold the store's **own retention program accountable**. Without outcome measurement, retention outreach becomes unverified busywork.
- **Evidence it uses:**
  - *Formula:* `Retention actions with Status = 'Retained' and OutcomeAt in period ÷ actions with any recorded outcome (Retained, No response, Lost) in period`.
  - *Sources:* `RetentionActions.Status`, `RetentionActions.OutcomeAt`, plus automated receipt attribution on `EmailSends.ConvertedSaleId` / `EmailSends.ConvertedAt`.
  - *Filters & grain:* Per closed retention action in the period; excludes `Pending` actions (no outcome yet); scoped by branch. Minimum sample: `30` closed actions.
- **Action it leads to:** Determines which action types and offers to scale vs. retire (broken down in Graph 4). Low success with high `No response` signals wrong channel, stale timing, or weak offer fit.
- **Named source:** Blattberg, R. C., Kim, B.-D., & Neslin, S. A. (2008), *Database Marketing: Analyzing and Managing Customers*, Springer.

---

## 2. The Six BI Graphs

Every graph is rendered identically in WinForms (`ScottPlot.WinForms`) and PDF (`ScottPlot` via `Shared/BiChartKit.cs`), carries its `BiMetricCatalog` evidence object, and supports record-level drill-through.

| # | Graph Title | Business Goal & Reason | Evidence Used (Formula, Sources, Min Sample) | Action It Leads To | Named Source |
|---|---|---|---|---|---|
| **Graph 1** | **Are we keeping the customers we win?** | Diagnose whether monthly revenue relies on costly acquisition or healthy repeat business. | Monthly receipt counts split by first-ever receipt (`New`) vs. subsequent receipts (`Returning`) from `Receipts` + `Purchases` (`IsVoided = 0`). Min sample: `0`. | If only the `New` bar grows while `Returning` stagnates, strengthen post-purchase follow-ups and accessory onboarding. | Reichheld, F. F. (1996), *The Loyalty Effect*, Harvard Business School Press. |
| **Graph 2** | **What are customers asking about?** | Turn everyday customer questions into structured demand-sensing intelligence. | Inquiries created in the period grouped by `ProductCategories.Name` (small categories grouped into `Other`). Sources: `Inquiries`, `ProductCategories`. Min sample: `10`. | Guides purchasing/stocking (`UC-12`), staff product training, and category-matched email templates (`EmailTemplateCategories`). | Kotler & Keller (2016), *Marketing Management* (15th ed.). |
| **Graph 3** | **Where do we let customers down?** | Identify the vital few operational defects driving the majority of customer friction (80/20 rule). | Complaints created in the period grouped by `ComplaintTypes.Name`, sorted descending. Sources: `Complaints`, `ComplaintTypes`. Min sample: `10`. | Focuses operational fixes on the tallest bar first (e.g., repair turnaround or warranty communication) rather than scattering effort. | Juran, J. M. & De Feo, J. A. (2010), *Juran's Quality Handbook* (6th ed.), McGraw-Hill (Pareto analysis). |
| **Graph 4** | **Which retention actions work?** | Compare effectiveness across retention tactics so effort goes into what actually saves customers. | Closed `RetentionActions` in the period (`Status <> 'Pending'`) grouped by `RetentionActionTypes.Name` and outcome (`Retained` / `No response` / `Lost`), incorporating receipt-attributed email conversions. Min sample: `10`. | Reallocates budget/time toward high-converting action types (e.g., `Maintenance voucher` or `Priority service`) and rewrites underperforming scripts/templates. | Blattberg, Kim & Neslin (2008), *Database Marketing*, Springer. |
| **Graph 5** | **Are complaints handled fast enough?** | Verify that service recovery meets the store's promised turnaround SLA, not just eventual closure. | Monthly average of `DATEDIFF(day, CreatedAt, ResolvedAt)` for resolved complaints compared against `TenantSettings.ComplaintTimeLimitDays`. Unresolved complaints excluded (no resolution time yet). Min sample: `5`. | Any month whose bar exceeds the SLA reference line triggers staffing or escalation changes in the repair/support workflow. | **ISO 10002:2018** (*Guidelines for complaints handling in organizations*). |
| **Graph 6** | **How much customer value is at risk?** | Prioritize retention outreach by **economic value at stake** instead of treating all customers equally. | `At risk` and `Lost` customers today from `dbo.vw_CustomerRisk`, bucketed across the four `ValueBands` (`₱150k and up`, `₱75k to 150k`, `₱30k to 75k`, `Under ₱30k`) by cumulative non-voided lifetime spend. Min sample: `0`. | Directs managers to call/intervene on the top two bands (`₱150k+` and `₱75k–150k`) first, where saving one professional photographer protects more revenue than ten casual buyers. | Gupta, S. et al. (2006), *"Modeling Customer Lifetime Value,"* *Journal of Service Research* 9(2). |

---

## 3. Dynamic Retention Rules (Note 2 — Rules as Data)

### Why Rules Live in Tables Instead of Hard-Coded `CASE` Logic
Previously, churn thresholds and segment conditions were hard-coded in SQL. In **P6**, Aperture CRM moved to the industry-standard **Rules-as-Data** architecture:
- `RetentionRules` stores the rule's `Name`, `Description`, `BusinessReason`, `Priority` (lowest wins), `IsActive`, `TargetSegment` (`At risk` or `Lost`), `ReasonKind`, optional `RecommendedActionTypeId`, `DefaultTemplateId`, and `CooldownDays`.
- `RetentionRuleConditions` stores composable predicates (`Metric Operator ThresholdValue/CompareToSetting`), with **AND** inside a `LogicalGroup` and **OR** across groups. Supported metrics: `CycleRatio`, `DaysSinceLastPurchase`, `EngagedInWindow`, `OpenComplaintDays`, `RecentAvgRating`, `LifetimeValue`, `ReceiptsCount`.
- `RetentionRuleAudits` records every create, edit, toggle, and reorder (`ChangedByUserId`, `ChangedAt`, `BeforeJson`, `AfterJson`) for full governance.
- `dbo.vw_CustomerRisk` evaluates active rules dynamically from the tables and exposes `MatchedRuleId`, which is stamped onto `RetentionActions.TriggeredRuleId` and unpacked into immutable `RetentionActionEvidence` rows.
- **Named source:** Fowler, M. (2002), *Patterns of Enterprise Application Architecture* / Rules Engine pattern; Kimball, R. & Ross, M. (2013), *The Data Warehouse Toolkit* (3rd ed.) (externalizing business logic for auditability).

### The Four Seeded System Rules (Zero-Diff Baseline)

Every tenant starts with four active system rules whose thresholds bind dynamically to `TenantSettings` (so Store Settings sliders continue to work seamlessly):

| Priority | Rule Name | Conditions (`RetentionRuleConditions`) | Target Segment | Business Goal & Reason | Evidence Frozen (`RetentionActionEvidence`) | Recommended Action | Named Source |
|---|---|---|---|---|---|---|---|
| **10** | **Gone past the lost point** | `CycleRatio > LostMultiplier` (default `2.5×` personal cycle) | `Lost` | A buyer this far past their personal buying rhythm has very likely switched competitors. Separating `Lost` from `At risk` prevents wasting high-touch calls on dormant accounts and reserves win-back campaigns for them. | `CycleRatio`, `DaysSinceLastPurchase`, personal `ExpectedCycleDays`, last `ReceiptId`, `LifetimeValue` + `ValueBand`. | Win-back `Email offer` or `Personal offer` (never routine reminders). | Fader, Hardie & Lee (2005), *JMR* 42(4) (Personal inter-purchase time / BG-NBD recency decay). |
| **20** | **Overdue and quiet** | `CycleRatio > RecencyMultiplier` (default `1.5×`) **AND** `EngagedInWindow = 0` (default 30 days) | `At risk` | Camera buyers return on a rhythm for consumables, lenses, and maintenance. Going past 1.5× their own cycle *with zero inquiries, complaints, ratings, or actions* is the earliest quiet-drift signal. | `CycleRatio`, `DaysSinceLastPurchase`, `EngagedInWindow` (`LastEngagedAt` vs `EngagementWindowDays`), last `ReceiptId`, `LifetimeValue`. | `Maintenance voucher`, `Sensor cleaning reminder`, or category-matched `Email offer`. | Hughes (1994) *Strategic Database Marketing*; Fader, Hardie & Lee (2005). |
| **30** | **Complaint open too long** | `OpenComplaintDays > ComplaintTimeLimitDays` (default 7 days) | `At risk` | An unresolved complaint past the store's promised turnaround is the sharpest immediate cause of defection; intervening before the buyer gives up recovers trust. | `OpenComplaintDays`, oldest open `ComplaintId`, `ComplaintTimeLimitDays`, `LifetimeValue`. | `Follow-up call` by manager + `Priority service` on the repair/claim. | Tax, Brown & Chandrashekaran (1998), *JM* 62(2); **ISO 10002:2018**. |
| **40** | **Low recent rating** | `RecentAvgRating < LowRatingThreshold` (default `< 3.0` over last `RatingWindow` ratings) | `At risk` | Poor recent feedback signals a bad store/repair experience before the customer disappears silently. Reaching out while the visit is fresh can repair the relationship. | `RecentAvgRating`, latest `FeedbackId`, `LowRatingThreshold`, `LifetimeValue`. | Manager `Follow-up call` + `Personal offer` or service recovery voucher. | Fornell et al. (1996), *JM* 60(4) (CSAT leading indicator of churn). |

*Extensibility example for defense:* An Admin Client can add a custom Priority `15` rule — *"High-Value Early Warning"*: `LifetimeValue >= 75000` AND `CycleRatio > 1.2` → `At risk` — via `POST /tenant/retention-rules` with zero code deployment, and every edit is recorded in `RetentionRuleAudits`.

---

## 4. Promotion & Retention Action Types (Note 6 & Note 7)

### Action & Promotion Portfolio (`RetentionActionTypes`)

| Action / Promotion Type | Business Goal & Why | Primary Trigger / Evidence Used | Operational Action Taken | Named Source |
|---|---|---|---|---|
| **Maintenance voucher** | Lower the friction of returning to the physical store by offering a complimentary or discounted gear check; once a photographer visits the counter, accessory/upgrade attachment rises naturally. | `Overdue and quiet` rule (`CycleRatio > 1.5×`), high/mid `ValueBand`, last purchased body/lens category. | Staff issues voucher tied to the action; counter records follow-up visit and outcome (`Retained` / `No response` / `Lost`). | Reichheld (1996), *The Loyalty Effect* (Value-added service retention vs. pure price cuts). |
| **Sensor cleaning reminder** | Align outreach with a real technical need of interchangeable-lens camera owners (dust accumulation after outdoor/event shoots) rather than spam. | `Overdue and quiet` rule + prior camera body / lens purchase in `Receipts` / `Purchases`. | Staff sends timely reminder or schedules counter drop-off; builds trust through technical expertise. | Peppers, D. & Rogers, M. (2016), *Managing Customer Experience and Relationships* (3rd ed.), Wiley (Needs-based relevance). |
| **Personal offer** | Tailor a one-to-one bundle or trade-in quote for high-value buyers without eroding public store pricing. | `Graph 6` (`₱75k–150k` or `₱150k+` band), `Gone past the lost point`, or `Low recent rating` recovery. | Manager crafts individualized offer justified in `RetentionActions.Justification` and logs outcome. | Blattberg, Kim & Neslin (2008), *Database Marketing* (Value-tiered targeted incentives). |
| **Follow-up call** | High-empathy human contact for service recovery and top-tier VIPs where an automated email feels impersonal. | `Complaint open too long` (`OpenComplaintDays > SLA`), `Low recent rating` (`< 3.0`), or `₱150k+` at-risk buyer. | Assigned staff/manager calls customer, resolves blocker, logs notes and outcome. | Tax, Brown & Chandrashekaran (1998) (Interactional justice in service recovery). |
| **Priority service** | Expedite repair/warranty queue for customers who previously experienced slow turnaround or who depend on gear professionally. | `Complaint open too long` + `Graph 5` SLA breach history, or VIP `ValueBand`. | Flags customer's active service ticket for priority bench handling to restore SLA confidence. | ISO 10002:2018 (Escalation and expedited remediation). |
| **Loyalty discount** | Reward sustained repeat spend with a modest margin-controlled discount to lock in the next upgrade cycle. | `Overdue and quiet` on multi-receipt repeat buyers (`ReceiptsCount >= 2`). | Applies tracked loyalty discount on next receipt; tracked via `RetentionActions` outcome and `Graph 4`. | Reichheld & Sasser (1990), *HBR* 68(5). |
| **Email offer (`EMAIL_OFFER`)** | Scale personalized, consent-compliant promotional outreach (e.g., *"We miss you"* template with `{VoucherCode}` and `{LastCategory}`) at near-zero marginal cost via Google's official Gmail SDK (`Google.Apis.Auth` + `Google.Apis.Gmail.v1`). | Immutable `RetentionActionEvidence` + `EmailSendEvidence` (why this customer, why this template via `EmailTemplateCategories` / rule default / `ValueBand`, and all 6 send-time eligibility checks). | Previewed (`POST /tenant/email/preview` with full evidence block), checked against RA 10173 consent/opt-out/cooldown/daily cap, sent via least-privilege `gmail.send` scope, or assigned to holdout control. | **RA 10173** (Data Privacy Act of 2012, Philippines) & NPC Circulars; Blattberg, Kim & Neslin (2008); Kohavi, Tang & Xu (2020). |

### Immutable Promotion Evidence, Attribution & Holdout Control (Note 6)

Every promotional email send is auditable end-to-end across three guarantees:
1. **Immutable pre-send & send evidence (`RetentionActionEvidence` + `EmailSendEvidence`):** Written once at creation/send time and never mutated:
   - *Why this customer:* Exact matched rule (`TriggeredRuleId`), observed metric values vs. thresholds, and source IDs (`ReceiptId`, `ComplaintId`, `FeedbackId`).
   - *Why this template/offer:* Whether chosen by the rule's `DefaultTemplateId`, matched via `EmailTemplateCategories` against the customer's `LastCategory`, or selected manually, plus the customer's `ValueBand`.
   - *Eligibility snapshot at send time:* Consent (`EmailOptIn`, `EmailOptInAt`, `EmailOptInSource`), not unsubscribed (`EmailUnsubscribedAt IS NULL`), valid email format, cooldown clear (`EmailCooldownDays` / rule `CooldownDays`), daily cap clear (`EmailDailyCap`), and test-mode routing state.
2. **Privacy & RA 10173 compliance:** Staff only see customers within their authorized branch/tenant; marketing emails require affirmative opt-in (`EmailOptIn = 1`), carry a signed one-click unsubscribe link (`GET /unsubscribe/{companyId}/{token}` with RFC 8058 `List-Unsubscribe`), and never expose another customer's PII.
3. **Attribution & incremental lift (`EmailSends.ConvertedSaleId` + `PromotionHoldouts`):**
   - When a customer makes a purchase within `TenantSettings.ConversionWindowDays` (default **30 days**) after a sent email, `SalesRepository` → `PromotionEvidence.MarkConvertedAsync` automatically stamps `ConvertedSaleId` and `ConvertedAt` on the send and marks the retention action `Retained` — feeding `Retention success` and `Graph 4` with concrete receipt proof.
   - When a store enables `TenantSettings.PromoHoldoutPercent` (`0–50%`, default `0%`), that percentage of eligible customers is deterministically held out (recorded in `PromotionHoldouts`, receiving no email) and tracked over the exact same `ConversionWindowDays` window. Comparing **Sent conversion rate − Holdout conversion rate** (`GET /tenant/email/holdouts`) measures **true incremental lift**, not just organic repeat purchases that would have happened anyway.
   - **Named source:** Kohavi, R., Tang, D., & Xu, Y. (2020), *Trustworthy Online Controlled Experiments*, Cambridge University Press (Randomized holdout control groups for measuring causal lift).

---

## 5. Hard Panel Questions & 20-Second Answers

1. **"Why not just use a flat 90-day inactivity rule for everyone?"**
   - *Answer:* A commercial photographer buys supplies every 40 days; a casual traveler buys once every 7 months. A flat 90-day cutoff misses the photographer until they have already moved to a rival and spams the traveler prematurely. Comparing `DaysSinceLastPurchase` against each customer's own median/mean inter-purchase cycle (`CycleRatio`) adapts automatically to both (Fader, Hardie & Lee 2005).
2. **"Why is `BiMetricCatalog` in C# code instead of a database table?"**
   - *Answer:* The SQL and LINQ formulas live in code (`BiRepository`, `vw_CustomerRisk`). Keeping the metric catalog in versioned code (`Aperture.domain/Rules/BiMetricCatalog.cs`) guarantees the displayed definition, PDF "Data sources and definitions" section, and executed formula are reviewed and deployed together — an admin cannot edit the text of a formula without changing the actual calculation, which would make the evidence lie.
3. **"How do you prove a promotion actually caused the customer to buy?"**
   - *Answer:* First, `SalesRepository` stamps `EmailSends.ConvertedSaleId` when a recipient buys within `ConversionWindowDays` (30 days), giving receipt-level attribution rather than guesswork. Second, stores can turn on `PromoHoldoutPercent` (`PromotionHoldouts`) to withhold the email from a random control slice of eligible buyers; the difference between sent conversion and holdout conversion is the true causal lift (Kohavi et al. 2020).
4. **"What stops a store from spamming customers or violating the Data Privacy Act?"**
   - *Answer:* Four database-enforced and server-enforced gates: explicit opt-in (`EmailOptIn = 1` with source & timestamp per RA 10173), instant one-click unsubscribe (`EmailUnsubscribedAt`), per-customer cooldown (`EmailCooldownDays`), and daily send cap (`EmailDailyCap`) — all frozen into `EmailSendEvidence` at send time, sent over Google's official `Google.Apis.Gmail.v1` SDK with least-privilege `gmail.send` scope.
