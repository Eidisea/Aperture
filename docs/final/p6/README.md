# P6: Dynamic retention rules (professor's notes 2 and 7)

Done by Claude on 2026-12-16, continuing prompt 07 after Gemini's P5. Migration `20261216034306_FinalP6RetentionRules` (tenant).

## What changed

At-risk and lost were decided by fixed `CASE` logic inside `dbo.vw_CustomerRisk`. They are now decided by **rules
stored as data**, following the "rules as data" pattern: an admin edits the rules, one engine evaluates them, and every
change is logged.

| Table | Purpose |
|---|---|
| `RetentionRules` | Name (unique), description, **business reason**, priority, active flag, target segment (`At risk` / `Lost`), reason kind, recommended action type (FK), default email template (FK), cooldown days, system-default flag, who/when updated. |
| `RetentionRuleConditions` | `Metric Operator Threshold`. The threshold is either a fixed `ThresholdValue` or `CompareToSetting`, a TenantSettings column, so the Store settings sliders keep working. Conditions in one `LogicalGroup` are ANDed; groups are ORed. FK to the rule with `ON DELETE CASCADE`. |
| `RetentionRuleAudits` | One row per change: `Created`, `Updated`, `Reordered`, `Toggled`; who, when, the rule as JSON before and after. FK to the rule with `ON DELETE SET NULL`, so the history outlives the rule. |
| `RetentionActions.TriggeredRuleId` | New nullable FK (`SET NULL`): the rule that put the customer at risk when the action was created. It is set by both the manual action route and the email-offer route. |
| `vw_CustomerRisk.MatchedRuleId` | New view column: the rule that decided the customer's segment (lowest priority that matched). |

Every key, check and index is named. CHECK constraints limit the segment, reason kind, metric, operator, setting
name, logical group (1 to 9), priority (1 to 9,999) and cooldown (0 to 365). All three tables have `MS_Description`.

**Metrics a condition can test.** These are the ones the risk view already computes: `CycleRatio` (days since the last
purchase divided by the customer's expected cycle), `DaysSinceLastPurchase`, `EngagedInWindow` (0/1),
`OpenComplaintDays`, `RecentAvgRating`, `LifetimeValue` and `ReceiptsCount`.

**Operators:** `GT`, `GTE`, `LT`, `LTE`, `EQ` and `NEQ`. A metric with no value (for example, no open complaint) never
matches.

### The four system rules (seeded by the migration, so every tenant and every newly onboarded store gets them)

| Priority | Rule | Segment | Conditions |
|---|---|---|---|
| 10 | Gone past the lost point | Lost | CycleRatio > `LostMultiplier` |
| 20 | Overdue and quiet | At risk | CycleRatio > `RecencyMultiplier` AND EngagedInWindow = 0 |
| 30 | Complaint open too long | At risk | OpenComplaintDays > `ComplaintTimeLimitDays` |
| 40 | Low recent rating | At risk | RecentAvgRating < `LowRatingThreshold` |

Each rule carries a business reason, which P7's evidence and `STRATEGY.md` show.

## Where the evaluator lives, and why it is not in `Aperture.api\Services`

Prompt 07 suggested a rule evaluator in `Aperture.api\Services\`. The evaluator is **inside `vw_CustomerRisk`** instead,
for three reasons:

1. **One answer everywhere.** The segment is filtered and counted in SQL by six repositories: Risk, Bi, Report,
   Customer, Email and Retention. The BI graphs and the PDF reports group by it too. If the evaluator were in C#, each
   of those would need every customer loaded into memory, or a second copy of the logic. Kept in the view, every
   consumer reads the rules without any change.
2. **It scales with the database.** The view evaluates the rules for every customer in one set-based query. A C#
   evaluator would pull every customer's measures across the network on each dashboard load.
3. **Additive and reversible.** No repository query changed shape. `Down` restores the previous view exactly, which
   the check proves.

The API owns everything else about rules: validation (`RetentionRuleService`), persistence and the audit trail
(`RetentionRuleRepository`), and the routes. The rule *definitions* are data; the view is only the engine that reads them.

## Routes (`RetentionRulesController`, folder `Controllers\AdminClient\StoreAdministration`)

| Method and route | Who | What |
|---|---|---|
| `GET tenant/retention/rules` | Manager or Admin | Rules in priority order, with conditions and `matchedCustomers` (how many customers each rule decides right now). |
| `GET tenant/retention/rules/audits?ruleId=&take=` | Manager or Admin | The audit trail, newest first (1 to 500 rows). |
| `POST tenant/retention/rules` | Admin Client | Adds a rule (audited `Created`). |
| `PUT tenant/retention/rules/{id}` | Admin Client | Edits a rule and replaces its conditions (audited `Updated`, before and after). |
| `PUT tenant/retention/rules/reorder` | Admin Client | `{ruleIds:[...]}` in the new order; priorities become 10, 20, 30 and so on (audited `Reordered`). |
| `PUT tenant/retention/rules/{id}/active` | Admin Client | `{isActive:false}` switches a rule off (audited `Toggled`). |

There is no delete route. A store switches a rule off instead, which keeps `TriggeredRuleId` history meaningful.

**Validation** (400 with a field key):
- name: 1 to 80 characters, unique (409 when taken)
- business reason: 15 to 500 characters
- target segment: `At risk` or `Lost`
- 1 to 10 conditions, each with a known metric and operator, and either a value or a known setting
- the recommended action type must be active, and the template must exist

**Additive fields on `GET tenant/risk` rows:** `matchedRuleId`, `matchedRule`, `recommendedActionTypeId` and
`recommendedTemplateId`. Existing fields are unchanged.

## Proof

`tools\checks\Check-RetentionRules.ps1` (result in `rules-proof.txt`) runs on a **throwaway LocalDB** database, never
a store's:

- The database is built to P5, with 600 synthetic customers (`retention-rules-seed.sql`). `vw_CustomerRisk` is
  snapshotted, P6 is applied, and every column of every row is compared.
  - **Identical** under the default settings and under changed settings (Recency 1.2, Lost 2.0, Complaint 3 days,
    Low rating 3.5, Engagement 30 days, Rating window 2). This proves the rules read the settings.
- A custom rule with two OR groups of AND conditions matches exactly the customers it describes. Its name joins their
  reasons, the lower priority wins, switching a rule off removes its segment and its reasons, and deleting it cascades
  to its conditions.
- `Down` restores the pre-P6 view row for row and removes the tables.
- Speed: the first version (a correlated `OUTER APPLY`) took about 78 ms on 600 customers, against about 20 ms for the
  old view. The shipped version is set-based (`groupHits` > `hits` > `ruleAgg`, one `LEFT JOIN`) and takes about 30 to
  45 ms, with identical output.

**Not yet run against the stores' databases.** On 2026-12-16 the hosted SQL Server's port 1433 could not be reached
from this network (DNS and HTTPS to the host worked), so the migration is **not applied** to MasterCrm or Tenant A/B/C.

When the port opens:
1. Run `tools\Update-AllDatabases.ps1`.
2. Run `Compare-BiSummary.ps1` and `Compare-Get.ps1`, then a `vw_CustomerRisk` snapshot diff per tenant. All three must
   show zero differences.
3. Exercise the routes on the 7199 test API.

P10 records the results.
