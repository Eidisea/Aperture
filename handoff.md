# Aperture CRM: Build session handoff (Phases 0 to 15, and the revisions after Lab 2)

For the planning session that picks up the Final Lab (Branches, Companies and the Platform dashboard).

Sources this build followed:
- `01 Documentation\Aperture CRM - Build Handoff by Phase.md` (Phases 0 to 8, and the rules)
- `01 Documentation\Aperture CRM - Lab 2 Build Plan.md` (Part A decisions, Phases 9 to 15)
- `01 Documentation\Aperture CRM - Forms and Fields Plan.md` ("plan 5.x")
- `01 Documentation\Aperture CRM UI Guide.html` ("guide S1 to S9, P1 to P6")

State on 2026-11-24: Phases 0 to 15 are done and reported. Every phase's Done-when passed. The Lab 2 rehearsal (LAB-REQUIREMENTS §4.5) passed all 8 checks on tenant B. The regression test (19 checks) passes after Phase 15.

State on 2026-12-02: the prof's revisions after Lab 2 (R1 to R4) are done and reported; see section 4, which also holds the defense notes. R2 replaced three of the six graphs, so the Phase 13 list below is the original set. The regression test passes 18 of 19 since R1: the "This month" date filter finds no December sales for tenant A, which is the calendar, not a fault.

State on 2026-12-12: the Final Lab is built. The backend (phases 0 to 9) is in `docs\backend\` with its contract for the client, `docs\backend\FRONTEND-HANDOFF.md`; the client side of it (frontend pass F1 to F7) is section 5. The §5.4 checklist, both columns, is `docs\backend\phase-9\acceptance-checklist.md`. Revision phase 9 closed the revisions the same day: the Lab 2 checklist (§4.5) passes again on tenant B, and the speed numbers and three more defense notes are in section 4.

Evidence for each phase is in `ui-check\phase-N\`:
- Phases 0 to 8: screenshots at scale-150 and scale-100, plus check logs.
- Phases 9 to 14: text only (SQL counts, API JSON, build output), as the Lab 2 plan asked.
- Phase 15: every Lab 2 screenshot at both scales, the PDF pages, the mockups compared, and the rehearsal logs.
- Revisions R1 to R4: `ui-check\revisions\` (text checks, and the R4 screenshots at both scales).

---

## How the code is laid out (what a planner needs to know)

- **Solution:** `Aperture CRM.slnx`
  - `Aperture`: the WinForms client. .NET Framework 4.7.2, Per-Monitor V2, exe `Aperture CRM.exe` (built to `bin\Debug\net472`).
  - `Aperture.api`: .NET 10 minimal APIs, with JWT and Identity. Swagger UI is at `/swagger` in Development.
  - `Aperture.domain`: entities.
  - `Aperture.infrastructure`: EF Core 10, migrations, the stored procedures and the risk view.
- **Databases:**
  - The master database holds the identity users, companies, plans and subscriptions.
  - Each company has its own tenant database, all on MonsterASP:
    - A = COMP001 "Shutter Corner", Basic
    - B = COMP002 "Lens & Light", Standard (the Lab 2 demo tenant)
    - C, Premium
  - Apply migrations to all of them with `tools\Update-AllDatabases.ps1`.
- **Tenant migrations:** `dotnet ef migrations add X --context TenantCrmDbContext --project Aperture.infrastructure --startup-project Aperture.api --output-dir Migrations/TenantCrmDb`. Master migrations go in `Migrations/` with `--context MasterCrmDbContext`.
- **Client folders (MVC, by use case):**
  - `Views\<use case>\`: the forms, panels and dialogs of one use case, for example `Views\Manage Customers\` (UC-02). `Views\Shared\` holds the shell, Home, Follow-ups, the bases (`Base\`) and the reusable controls (`Components\`).
  - `Controllers\`: one controller per use case (`ManageCustomersController`, and so on), plus `HomeController`, `SessionController` and `SyncController`. Controllers call the API and apply the rules; views never call `ApiClient` or the offline store.
  - `Models\`: the DTOs, the rows the grids show (`Rows\`) and the input rules (`Rules\`).
  - `Services\`: the API client, the session, plan and role gating (`Features`), lookups, app events and the offline queue (`Offline\`).
  - `Themes\`: everything about the look (the three-file split below).
- **The three-file UI split, kept everywhere:**
  1. **The blueprint is each view's `.Designer.cs`.** In Solution Explorer, expand a view (for example `Views\Manage Customers\ManageCustomersView.cs`) to see its `.Designer.cs`. Double-click the view to open it in the Visual Studio designer, and change the screen there: drag, drop, set properties. The designer file stays plain: no colors, fonts or padding, only each control's role in `Tag` (for example `primary`, `chips`, `message`).
  2. **The values are in `Themes\`:** `Palette.cs`, `Tints.cs`, `Shades.cs`, `Tones.cs`, `Tokens.cs` and `Icons.cs` are the only place colors, fonts and sizes live.
  3. **The styling is `Themes\UiTheme.cs`** (with its parts `UiTheme.Inputs.cs`, `UiTheme.Grids.cs`, `UiTheme.Details.cs` and `UiTheme.Drawing.cs`), applied at run time: `UiTheme.Apply(root)` walks the controls and styles each one by its `Tag` role. `ChartTheme` styles every chart. The reusable controls (`Pager`, `ChipGroup`, `FilterChips`, the timeline, big numbers and stars) are in `Views\Shared\Components\`.
  - The Python scripts that used to generate the designer files are retired to `tools\_retired\designer\` (revision task 3.1). Nothing writes into `Aperture\` any more: edit screens only in Visual Studio.
- **What the designer holds, and what stays in code (revision task 3.5, DES-02):**
  - Declared in the `.Designer.cs` files: the fixed grid columns (11 grids, with the `col…` names the harnesses read), the fixed chip options as RadioButtons (12 chip groups; the BI report chip and the Retention history chip are hidden by plan at run time), one nav button per screen in the sidebar (hidden by role and plan at run time), the side panel's Back button, the top bar's error line (`ViewBase.ShowError`) and the dashboard's one ToolTip.
  - Built in code, because the rows come from data:
    - Custom-field rows on the contact panel (`ContactPanel`): one label and editor per store custom field.
    - Sale lines on Record sale (`RecordSalePanel`, `SaleLine`): one row per item.
    - Timeline entries (waitlist, stock history, customer history), painted by `TimelineView`.
    - Home's queue rows (Needs you today, Today's sales): data rows in grids whose columns are declared.
    - Filter chips (`FilterChips`): one per active filter, and Clear all.
    - The pager's page pills. The pager's own parts are built by the `Pager` Toolbox control.
    - Grid columns that change with the mode: the four Store settings lists (`ListEditor`) and the graph detail's records (`GraphDetailPanel`), through `UiBinding.ShowRows(rows, columns)`.
  - Painted, not controls: big numbers, stars, summaries and the chart hover card. The Debug-only component gallery still fills its chips in code.
- **Two things kept as they are, on purpose (revision task 3.6, STR-13 and STR-14):**
  - The offline check uses `System.Windows.Forms.Timer` (`Services\Offline`). Its Tick runs on the UI thread, so the banner, the waiting count and the screens' refresh can be updated directly. A `System.Threading.Timer` would tick on a pool thread, and every update would need an `Invoke`.
  - The client's DTOs (`Models\CrmDtos.cs` and the rows) are written by hand, not shared with the API. The client is .NET Framework 4.7.2 and the API is .NET 10, so sharing them would need a fifth, netstandard project for little gain. The harnesses check that the client reads what the API sends.
- **API template and test leftovers removed (revision task 3.6, STR-07 and STR-12):** the WeatherForecast controller (with `AddControllers` and `MapControllers`), the two `Class1.cs`, the temporary `/diag/chart-check`, the old single-line `/tenant/purchases` routes, `GET /tenant/products` and the `/products/{id}/waiting` alias. The client called none of them. Every route left has a caller in the client or a UC note in its code. `Aperture.api\Aperture.api.http` lists the current routes with `{{host}}` and password placeholders, and is tracked: type a demo password from `SeedUsers` into your copy only, and never commit it.
- **Bases the client uses:**
  - `ViewBase`: lists, through `LoadPageAsync(query, page, size)`, a 250 ms search, filter chips and the pager.
  - `SidePanelBase`: 440 px panels over a dimmed list; Enter saves, Esc closes. Methods: `SwitchTo`, `SetViewOnly`, `ResumeEditing`.
  - `DialogBase`: small centered dialogs, only for confirming or one short input.
  - `MainShellForm.Current.OpenPanel(panel)` opens a side panel.
  - `AppEvents.Raise(...)` tells open screens to refresh. Events: Customers, Sales, Interactions, Stock, Users, StoreLists, FollowUpScope, Retention.
- **List API contract:** every list takes `q`, `page` and `size` and returns `{ items, total }`. Pickers use `size=8`.
- **Who sees what:** roles and plans are gated in `Services\Features.cs` (Basic, Standard, Premium; Staff, Manager, AdminClient, SuperAdmin). The API checks the same rules again; `AppClaims.IsStandardOrUp(u)` is the server's plan gate.
  - `Feature.BusinessIntelligence` (Dashboard) and `Feature.Retention` are built, for Standard and up.
  - `Feature.Branches` (Premium) has its screens since F3: the Users | Branches tabs and the top-bar switcher. The Super Admin's Platform screens came in F4 (section 5).
- **Packages:**
  - Client: Newtonsoft.Json, **ScottPlot.WinForms 5.0.47** (the dashboard charts; added in Phase 13).
  - API: PDFsharp-MigraDoc 6.2.4 (both PDFs, including the BI report's charts).
- **Tools in the repo:**
  - `tools\Invoke-AppSql.ps1 -Database <name> [-Query|-File] [-Table]`: runs SQL against a database named in `appsettings.json`, never prints the password, and always sets `QUOTED_IDENTIFIER ON` (the filtered indexes need it for deletes).
  - `tools\Seed-TenantA.ps1`, `tools\Seed-TenantB.ps1`: regenerate a tenant's seed for today's date and run it.
  - `tools\behtest\`: the 19-check regression.
  - `tools\p13beh\`, `tools\p14beh\`: dashboard and Reports behavior checks (arg `manager` for the Basic store, `manager2` for tenant B).
  - `tools\p9beh\p9_rehearsal.py checks|demo`: the §4.5 rehearsal for the R2 graph set (revision phase 9). The demo steps change tenant B; undo them with the matching script in `database\cleanup\`.
  - `tools\fNbeh\`, `tools\fNshot\`: the frontend pass checks and screenshots (section 5).
  - `tools\p15shot\`: the screenshot harness (`run-all.ps1`), the rehearsal script (`p15_rehearsal.py checks|demo`) and the PDF page renderer (`render-pdf.ps1`, which uses Windows' own PDF API).
  - The harnesses run against a test API on `https://localhost:7199`, started in Development.

---

## 1. What was built, screen by screen, and what is left

### Phase 0: Brand, fonts and tokens
- The Inter fonts are bundled in `Fonts\` and loaded by `UiKit.LoadFonts()` (now `UiTheme.LoadFonts()`, revision task 3.3).
- The palette and tokens are in Models (now `Themes\`, revision task 3.2) (espresso night `#1A1410`, tungsten amber `#E8A33D`).
- The app icon and wordmark are set.

### Phase 1: API changes (no UI)
- **Sign-in:** username and password only. Usernames are unique across all stores; the store comes from the username.
- **Sales by receipt:**
  - Lines are grouped by receipt.
  - A blank receipt number is filled in automatically (`S-YYYY-NNNN`).
  - Voiding needs a reason.
  - Overselling returns 409 with the line and the amount on hand.
- **Services:** categories have a Kind (Product or Service). Services skip stock entirely.
- **Contact or Customer:** worked out from sales, never stored.
- **Waitlist:** entry statuses Waiting, Contacted, Sold and Not interested.
- **Settings:** the store's settings row, holding inquiry follow-up days, the low-stock threshold and the complaint time limit.
- **Other endpoints:** duplicate-mobile lookup, username suggestion.
- **Swagger UI** added (asked for by the user).

### Phase 2: Shared components (UiKit, split into `Themes\` and `Views\Shared\Components\` in revision task 3.3)
Roles for:
- status pills, field errors (red, under the field), section labels
- timeline, big numbers, summary row, key and value rows
- side panel header, body and footer, close button
- chips and segmented choices, the searchable picker
- grid styling: hover tint, button cells, pill cells

A debug-only gallery (`--gallery`) shows them all.

### Phase 3: Sign in and the shell
- **Sign-in:** a split login screen with no company code.
- **Sidebar:**
  - the search box, which Ctrl K focuses (focus only, as the user chose)
  - nav tiles that open the existing screens
  - the Shortcuts list with counts
  - the Insights list: Dashboard, Retention and Reports on Standard and up; Reports only on Basic
  - the plan card: plan name, "Renews <date>" and a bar for how much of the subscription period has passed (plans differ by features, not user limits)
  - the user card with its menu: Change password, Sign out
- **Top bar:** breadcrumb, "Updated just now" and a bell.

### Phase 4: Home, Customers and the customer panel
- **Home:** different per role.
  - Staff: their to-dos.
  - Manager: 4 KPI tiles plus the whole store's to-dos.
  - Admin Client: admin shortcuts.
- **Customers list:** Status (Contact or Customer) and an "added" date filter. Lab 2 added a Segment column and filter (Standard and up) and a "Details missing" filter.
- **Customer panel:**
  - summary row and details
  - history with chips: All, Sales, Inquiries, Complaints, Waitlist, Feedback, and Retention on Standard and up
  - entries open their own panels
  - Record sale and Log interaction start with the customer filled in
  - Lab 2 added the segment pill, the "Why: …" line, the "Missing: …" callout with **Complete details**, and **Log action** / **Open action**
- **Add and Edit contact panel:**
  - a live duplicate-mobile check: "This number belongs to X." with Open profile, and saving is blocked
  - custom fields under Additional details: a Choice field with 5 or fewer options shows as chips, otherwise a dropdown
  - Deactivate, with a confirm dialog

### Phase 5: Record sale and Sales
- **Record sale panel:**
  - customer picker with an inline "+ Add contact"
  - receipt number (blank means automatic) and date
  - payment chips
  - item lines: one picker for products and services, quantity and amount
  - a total that updates as lines change
  - a note when this customer is waiting for one of the items
  - "Sale saved. OR … · ₱…" with Record another
- **Sales list:** one row per receipt. Filters: Period (Today, This week, This month, Custom) and Payment.
- **Sale panel:** view only. **Void sale** opens a dialog that needs a reason, and the stock comes back.

### Phase 6: Interactions and Follow-ups
- **Log interaction panel:** Inquiry, Complaint or Feedback.
  - Inquiry: category, item picker, what they asked, channel chips, status. "Waiting for stock" is offered only when the item is out of stock.
  - Complaint: type, priority, what happened, optional related sale.
  - Feedback: star rating and comment.
- **Interactions list:** Type and Status filters, and Overdue only. Lab 2 added period, category and complaint-type filters, for the dashboard's click-through.
- **Interaction panel:**
  - the record's details
  - a history of each status change: who and when, with the notes
  - Change status: Staff resolve Low and Medium; only a Manager resolves High.
- **Follow-ups:**
  - groups: Complaints to resolve, Ready to call, Inquiries to follow up, and (Standard and up) Retention actions due
  - My items only or Everyone
  - row actions: Resolve; Mark contacted → Sold (opens Record sale) or Not interested; Mark converted; Close; Record outcome
- **Time fix:** the stock procedures now take the app's time (`@Now`), and past sales were corrected (the user asked for this).

### Phase 7: Stock and the waitlist (UC-12)
- **Stock list:**
  - columns: Item, Category, On hand, Status (In stock, Low stock, Out of stock), Waiting
  - search covers items and categories; Status filter
  - Count stock; Add item for the Manager only
  - services are not listed
- **Item panel:**
  - summary: On hand, Waiting, Last count
  - the callout when people are waiting
  - waitlist rows with buttons: Waiting → Mark contacted → Sold or Not interested
  - stock history: counts with what the system had before, sales, and voids that put stock back
- **Count stock dialog:** after a count, "N people are waiting for this item. They're in Follow-ups." with Done.
- **Add item panel (Manager):** Name, Category, Starting count (hidden for a service). No price and no reorder level.

### Phase 8: Admin screens and Reports
- **Users (Admin Client):**
  - List: Name, Username, Role, Last sign-in, Status, with search and a Role filter.
  - Add user: the username is suggested from the name; role chips Staff and Manager; the temporary password is shown once, with Copy.
  - **First sign-in:** a user with a temporary password must choose their own before the app opens.
  - User panel: details, then **Disable user** or Enable.
- **Store settings (Admin Client), five tabs:**
  - Categories (with Kind), Complaint types and (Lab 2, Standard and up) Retention actions: Add, Rename and Deactivate, with a short dialog.
  - Custom fields: a side panel with Label, Type chips, Choices one per line, and a Required switch. Up to 10 in use.
  - Thresholds: Follow-ups and Stock settings, and (Lab 2, Standard and up) the At-risk rules, each with a one-line explanation.
- **Reports (Manager and Admin Client):**
  - Report chips (Operational; BI on Standard and up) and Period chips (This month, Last month, This year, Custom with two dates).
  - A preview line for each report.
  - **Export PDF** saves to `Documents\Aperture Reports`: "Saved to Documents\Aperture Reports. Editing is locked." with Open.

### Phase 9: Workarounds and cleanup (Lab 2)
- **Tenant A cleanup:** `database\cleanup\Cleanup_TenantA_TestData.sql` and `Cleanup_Master_TestUsers.sql`, run with the user's approval. They match exact IDs and names, run in one transaction each, and roll back if a count differs. Every deleted row was exported first to `database\cleanup\backup\`.

  | Table | Deleted |
  | --- | --- |
  | StatusChanges | 73 |
  | Complaints (#28–#32) | 5 |
  | Inquiries (#75–#115) | 41 |
  | Purchases (S-2026-0001…0011) | 15 |
  | CustomerFieldValues | 1 |
  | StockCountLogs | 25 |
  | Inventories | 9 |
  | Products (#31–#42) | 12 |
  | CustomFields (#3–#8) | 6 |
  | Customers (#47–#68) | 21 |
  | Master: AspNetUserRoles / AspNetUsers | 6 / 6 |

  Tenant A kept 215 non-voided purchases and 45 customers. `Cleanup_TenantA_Phase9Tests.sql` later removed the Phase 9 check's own test records (3 contacts, 4 fields), also with the user's approval.
- **Required fields, flag and nudge:** `GET /customers/{id}` returns `missingRequired`; the customer panel shows "Missing: …" with **Complete details**; the Customers list has a "Details missing" filter. The short "+ Add contact" is unchanged.
- **Operational PDF by receipt:** one row per receipt, from the same query as `GET /sales` (`SalesEndpoints.SaleRows`). The preview counts the same rows, including voided receipts ("(1 voided)").
- **Old endpoints removed:** `/test-tenant/{id}`, `POST /devices` with the `Device` entity and the `Devices` table, the `/tenant/{companyId}/products|customers|suppliers` foundation routes, and `CompanyRouteFilter`. The client called none of them. `/companies` and `/company-databases` are kept for the Final Lab, Super Admin only.

### Phase 10: Lens & Light demo data (tenant B)
- `database\seed\make_seed_tenantB.py` writes `Seed_TenantB_LensLight.sql`; `tools\Seed-TenantB.ps1` regenerates it for today and runs it, then `Seed_TenantB_Retention.sql`. `Reset_TenantB_Seed.sql` removes the seeded rows (keeping the foundation rows) so the seed can be rerun.
- **Dates are relative to the day the seed runs.** So the acceptance customers drift by one day per day: Bianca Reyes was "75 days" on Nov 23 and is "76 days" on Nov 24. **Reset and reseed tenant B on the demo morning** if the exact "75 days" matters.
- **Counts:** 65 customers (60 buyers, 5 contacts); 316 receipts (506 non-voided lines, 6 voided receipts); 160 inquiries; 45 complaints; 100 feedback; 7 categories (5 product, 2 service); 5 complaint types; the Required custom field Camera system (8 customers have no value, for the Missing callout).
- **Planted patterns:** December peaks in both years; Lenses lead the inquiries; Delay complaints are the most common in the last 12 months and the slowest to resolve, with a rating dip in the same months; about 15% of buyers past 1.5× their cycle and 5% past 3×.
- **The acceptance customers:** Paolo Navarro (4 body purchases about 700 days apart, the last about 200 days ago): Active. Bianca Reyes (8 accessory purchases about 40 days apart, the last about 75 days ago, no recent contact): At risk.
- **Users** (passwords only in `appsettings.Development.json` → SeedUsers): `lenslight.admin` Rhea Domingo (Admin Client), `manager2` Paolo Lim (Manager), `ana.lenslight` Ana Villareal and `jun.lenslight` Jun Pascual (Staff).
- **Retention seed:** 6 action types and 12 actions: 5 Retained, 4 No response, 1 Lost, 2 Pending (Edgar Rosales for the Manager, Gino Bello for Ana).

### Phase 11: Risk rules, settings and segments
- **Nine settings** on `TenantSettings`, with the plan defaults: `MinPurchasesForPersonalCycle` 3, `DefaultCycleDays` 365, `MinCycleDays` 30, `RecencyMultiplier` 1.5, `LostMultiplier` 3.0, `EngagementWindowDays` 60, `RatingWindow` 3, `LowRatingThreshold` 2.5, `NewCustomerDays` 30. `ComplaintTimeLimitDays` (7) is the complaint rule.
- **`dbo.vw_CustomerRisk`:** one row per active customer with a non-voided sale.
  - Expected cycle: personal (average gap between receipts, from `LAG`), otherwise the category's repeat gap, otherwise the default; never below the minimum.
  - Segments in order: Lost, At risk (Overdue with no inquiry, complaint, feedback or retention action in the engagement window; a complaint past the limit; or low recent ratings), New, Active.
  - Reasons are sentences joined with " · ", e.g. "No purchase in 76 days (usually every 40)".
  - No day numbers are written into the view; every limit is a setting.
- **Client:** the Segment column, filter, pill and Why line (Standard and up; hidden on Basic), and the **At-risk rules** group on Thresholds with a live line, "With these rules: 11 at risk · 3 lost".
- Tenant B today: 43 Active, 11 At risk, 3 Lost, 3 New. The at-risk count is 11 at 1.5 and 7 or 8 at 2.0 (it was 8 when Phase 11 tested it, and 7 in Phase 15's demo).

### Phase 12: Retention (UC-07)
- **Data:** `RetentionActionTypes` (a store list) and `RetentionActions`. The database allows one Pending action per customer (a filtered unique index), a justification of at least 15 characters, and Lost only with notes. The risk reasons are copied onto the action when it's saved and never recomputed.
- **Retention screen** (Insights, Manager, Standard and up), two tabs under "Retention · Customers we may be losing, and what we did about it":
  - **At risk:** Customer, Segment, Lifetime value, Last sale, Why, and an Action button (Log action, or Open action when one is Pending). Sorted by lifetime value; filter At risk / Lost / Both; search.
  - **Actions:** Date, Customer, Action, Based on, Assigned to, Due (with "· overdue"), Status pill. Filters: Status, and My actions / Everyone.
- **Log action panel:** read-only "Why they're at risk"; Action; Based on (13 chips: the 7 KPIs and the 6 graphs by topic name); Why this action (error "Write why this action fits this customer."); Assigned to (default me); Due (default today + 7).
- **Action panel:** details, an Overdue tag, and **Record outcome** (Retained, No response, Lost; notes required for Lost).
- Also: the customer panel's Log action and Retention history chip, the Follow-ups card **Retention actions due**, and the Store settings **Retention actions** tab.

### Phase 13: BI dashboard (UC-06)
- **API:** `GET /bi/summary?from=&to=` returns the 7 KPIs (each with the previous period of the same length and the counts behind both) and the data of the 6 graphs, in one call. Every number is computed in `BiEndpoints.BuildAsync`, which the BI PDF also uses.
- **The 7 KPIs:** Active customers (today), Repeat customer rate, Inquiry conversion, Complaint resolution, Average rating, At-risk customers (today), Retention success.
- **The 6 graphs, each titled with its question:**
  1. Is interest turning into sales? (inquiries and receipts per month)
  2. What are customers asking about? (inquiries by category)
  3. Where do we let customers down? (complaints by type)
  4. Is satisfaction rising or falling? (average rating per month)
  5. Are complaints handled fast enough? (average days to resolve, with the time limit dashed)
  6. How healthy is our customer base? (segments today, a doughnut)
- **Dashboard screen** (Insights, Manager and Admin Client, Standard and up):
  - Header with the store and period, **Export BI report**, and a row of period chips (Last 30 days, Last 3 months, Last 12 months by default, This year, Custom) with "Compared with the previous 12 months".
  - 7 KPI tiles: value, a green or red change line ("▲ 20.6 pts") or "as of today", and a tooltip with the definition and counts.
  - The 6 graphs in a 3 × 2 grid of cards, each with a one-line finding ("Delay: 10 of 27 complaints").
- **Click-through:** Graph 1 → Interactions (Inquiries, the period); Graph 2 → that category's inquiries; Graph 3 → that complaint type; Graph 6 → Retention › At risk. Export BI report → Reports with BI and the period picked.
- Tenant B's figures for the last 12 months are in `ui-check\phase-13\phase13-checks.txt` (for example Retention success 50%, 5 of 10; Delay 10 of 27 complaints; a December peak of 50 receipts and 35 inquiries).

### Phase 14: BI report PDF (UC-05, Lab 2 part)
- **API:** `GET /reports/bi?from=&to=` (the locked PDF) and `GET /reports/bi/preview`, for Standard and up. Both PDFs use the same lock, `OperationalReport.Lock()`: an owner password from `Reports:OwnerPassword`, and modification off ("Changing the document: Not allowed"; printing and copying text allowed).
- **Contents, in order (7 pages for tenant B):** a cover (store, period, previous period, generated by and when); the 7 KPIs with the previous period and counts; the 6 graphs, two per page, each with its question and one line saying what it shows; the at-risk customers (At risk and Lost, by lifetime value, with reasons); the retention actions in the period (logged or given an outcome in it) with the reason and outcome.
- **Charts:** MigraDoc's own chart support (already in PDFsharp-MigraDoc), so the API needs no chart package. Graph 6 is a pie, because MigraDoc has no doughnut.
- **Reports screen:** the BI chip with the preview line "7 KPIs · 6 graphs · 11 at risk · 3 lost · 12 actions", the same export and message.

### Phase 15: Lab 2 rehearsal and screenshots
- **The §4.5 checklist, all pass on tenant B:**
  - 7 KPIs and 6 graphs from 686 records
  - every graph titled with its question
  - the at-risk list with reasons, by lifetime value
  - Paolo not flagged at about 200 days; Bianca flagged at about 75
  - an action without a justification blocked (400)
  - an outcome update changes Retention success (50% → 54.5%)
  - the BI PDF locked
  - Shutter Corner sees no Dashboard or Retention (403 on all four routes)
- **The demo script ran end to end,** including the optional multiplier step (at risk 10 → 7 → 10, then put back). The demo's two data changes were undone afterwards with `Cleanup_TenantB_Phase15Rehearsal.sql`, at the user's request, so tenant B is back to the seed.
- **Screenshots** at 100% and 150% in `ui-check\phase-15\scale-100\` and `scale-150\`, taken after the cleanup so they show seed data. The PDF pages are in `ui-check\phase-15\pdf\`, and the UI Guide mockups they were compared with are in `ui-check\phase-15\mocks\`.
- **Fixed after looking** (details in the Phase 15 report):
  - the "&" in "Lens & Light" disappearing from every label
  - the dashboard's period row, tiles and charts (scaling, colors, legend, doughnut)
  - the at-risk grid's columns
  - the Log action chips being cut off
  - the Actions grid's column weights (a shared fix in `UiBinding.ShowRows`)
  - Follow-ups truncation
  - the Thresholds tab's overflow and overlapping help text
  - the Customers toolbar count being cut off
  - the BI PDF's charts (Graph 5 as columns with blank months left empty; Graph 4 skipping months with no ratings) and its date column

### What is left (Final Lab, to be planned before building)
*Built since: Branches (F3), Companies and the Platform dashboard (F4). See section 5. The list below is kept as it was planned.*
- **Branches (Premium):** Name, Address, Active.
  - This adds the Branch column and filter to the lists, the Branch field on Add user, the Branch chip on Reports, the dashboard's branch filter, and "stock at other branches" in the item panel.
  - None of these are built; every screen shows the user's own branch (every row is on branch 1).
- **Companies (Super Admin):** list, Add company (with the first Admin Client), Suspend. `/companies` and `/company-databases` exist for this, Super Admin only.
- **Platform dashboard.** Today the Super Admin sees only a placeholder screen (`PlatformPlaceholderView`).
- **Two by-hand items from the Phase 15 checklist, for the student:** screenshot the BI PDF's Security section in Edge (… → Document properties), and retake the first-sign-in screenshot in the real app.

---

## 2. API, migration and procedure names touched

### Migrations (all applied to master and tenants A, B and C)
| Database | Migration | Phase | What it does |
| --- | --- | --- | --- |
| Tenant | `SalesByReceiptWaitlistSettings` | 1 | Receipt grouping, category Kind, waitlist status, settings row, procedures |
| Master | `UserLastSignIn` | 4 | `AspNetUsers.LastSignInAt` |
| Tenant | `InteractionStatusHistory` | 6 | `StatusChanges` table (inquiry and complaint history) |
| Tenant | `ProceduresUseAppTime` | 6 | Procedures take `@Now`; past rows shifted +8 h |
| Tenant | `ProceduresUseAppTimeCorrection` | 6 | −1 h correction: the DB server is UTC+1, not UTC |
| Tenant | `StockCountLog` | 7 | `StockCountLogs` table (who counted, when, the count before) |
| Master | `UserMustChangePassword` | 8 | `AspNetUsers.MustChangePassword` |
| Tenant | `CustomFieldRequired` | 8 | `CustomFields.IsRequired` |
| Master | `RemoveDevices` | 9 | Drops the `Devices` table (its one row is in `database\cleanup\backup\`) |
| Tenant | `RiskSettings` | 11 | Nine `TenantSettings` columns, three check constraints, the view `vw_CustomerRisk` |
| Tenant | `Retention` | 12 | `RetentionActionTypes` (seeded with 6 types) and `RetentionActions`; the view counts retention actions as engagement |

The earlier migrations, from before Phase 0 (`InitialMasterCrm` … `AddApplicationUser`, `InitialTenantCrm` … `AddCrmInteractionsAndPurchases`), were not changed.

### Stored procedures and views (tenant)
- `usp_RecordPurchase`, `usp_VoidPurchase`, `usp_AddToStock`, `usp_SetStockCount`.
- They were created in Phase 1, when the user chose to create them. `usp_RecordPurchase` and `usp_VoidPurchase` gained `@Now` in Phase 6. No procedure was touched in Lab 2.
- They keep `ROLLBACK` before `THROW`, and the negative-count guard **50012** in `usp_SetStockCount`.
- The API calls them through `Aperture.api/Endpoints/Tenant/StockProcedures.cs`.
- `dbo.vw_CustomerRisk` (Phases 11 and 12), mapped as the keyless entity `CustomerRisk`.

### Endpoints (all under `/tenant`, company from the token, unless noted)
- **Auth (`/auth`):**
  - `POST /login`: no company code. Returns the subscription dates and `mustChangePassword`.
  - `POST /change-password`: clears `mustChangePassword`.
  - `GET /me`: who a token belongs to (UC-01). The client reads the same values from `/login`; this one is for checking a token by hand.
- **Customers:**
  - `GET /customers`: status, added-date, `segment` (Standard and up) and `detailsMissing` filters; rows carry `segment` (null on Basic)
  - `GET /customers/{id}`: detail with first sale, open complaints, `segment`, `riskReasons` and `missingRequired`
  - `GET /customers/{id}/history`: includes retention actions on Standard and up
  - `GET /customers/by-mobile/{n}`
  - `POST /customers`: errors name the field; a duplicate mobile returns 409; Required custom fields are checked when `fieldValues` is sent
  - `PUT /customers/{id}`
  - `POST /customers/{id}/deactivate` and `/reactivate`
- **Sales:**
  - `GET /sales`, `GET /sales/{receiptNo}`, `GET /sales/next-receipt`
  - `POST /sales`: a sale to a waiting customer marks their entry Sold
  - `POST /sales/{receiptNo}/void`
- **Interactions:**
  - `GET` and `POST` `/inquiries`, `/complaints`, `/feedback`, plus `GET /{kind}/{id}`
  - `PUT /inquiries/{id}/status` and `PUT /complaints/{id}/status`: Staff can't resolve High
  - `GET /interactions`: the mixed list, with `overdueOnly`, `from`, `to`, `categoryId` and `complaintType`
  - `GET /interactions/{kind}/{id}/changes`
- **Follow-ups:** `GET /follow-ups?scope=mine|everyone` returns the groups (including `retentionDue` on Standard and up) and the settings.
- **Stock:**
  - `GET /availability`: services excluded unless `includeServices`
  - `GET /items/{id}`, `GET /items/{id}/history`, `GET /items/{id}/waitlist?status=All`
  - `POST /items` (Manager only), `POST /stock-count`, `POST /waitlist/{id}/status`
- **Store lists** (read by everyone, changed by Admin Client): `GET`, `POST` and `PUT` on `/categories`, `/complaint-types` and `/custom-fields`.
- **Settings:** `GET /settings`, and `PUT /settings` (Admin Client): the original three settings and the nine risk settings (multipliers 1.0 to 10, days 1 to 3650, Lost after Overdue).
- **Users (Admin Client):** `GET /users`, `GET /users/suggest-username`, `POST /users`, `POST /users/{id}/disable` and `/enable`.
- **Risk (Standard and up; Manager and Admin Client):** `GET /risk?segment=&q=&page=&size=`, sorted by lifetime value, with reasons, the customer's Pending action, and segment `counts`.
- **Retention (Standard and up):**
  - `GET /retention/actions?status=&assigned=mine|everyone&customerId=&q=&page=&size=` and `GET /retention/actions/{id}`
  - `POST /retention/actions`: 400 without a justification, 409 if a Pending action exists
  - `POST /retention/actions/{id}/outcome`: notes required for Lost
  - `GET`, `POST` and `PUT` `/retention/action-types`; `GET /retention/assignees`
  - Manager logs and records outcomes; Staff only on actions assigned to them; Admin Client reads only.
- **BI (Standard and up; Manager and Admin Client):** `GET /bi/summary?from=&to=`.
- **Reports (Manager and Admin Client):**
  - `GET /reports/operational` and `/reports/operational/preview`
  - `GET /reports/bi` and `/reports/bi/preview` (Standard and up)
- **Master (Super Admin only):** `POST /companies`, `POST /company-databases`, for UC-09 Manage Tenants and Subscriptions (Final Lab). No screen calls them yet.

---

## 3. What couldn't be followed as written, and why

Each item was either asked about and decided by the user, or reported at the end of its phase. Items 1 to 17 are from Phases 0 to 8; the Lab 2 plan's Part A recorded a decision on each, noted after the arrow.

**Phases 0 to 8**
1. **Stock procedures didn't exist (Phase 1).** The user chose to create them, and to give the waitlist its own status column. → Accepted.
2. **100% screenshots.** The display stays at 150%. The 100% shots come from a window run at 96 DPI; the user accepted this. → Accepted, and used again in Phase 15.
3. **Plan card** shows the plan, "Renews <date>" and a period bar, not a seat count. → Accepted.
4. **Time zone (Phase 6):** the procedures take `@Now` from the API; past sales corrected in two migrations. → Accepted.
5. **Phase 7 test items** left in tenant A. → Changed: removed by the Phase 9 cleanup.
6. **New tables and columns the plan didn't name:** `StatusChanges`, `StockCountLogs`, `MustChangePassword`, `CustomFields.IsRequired`. → Accepted.
7. **Required custom fields** apply on the full Add contact form only. → Flag and nudge, built in Phase 9.
8. **Out-of-stock callout wording.** → Accepted.
9. **Add item is Manager only, in the API too.** → Accepted.
10. **Add user's role chips are Staff and Manager only.** → Accepted; the first Admin Client comes from Super Admin onboarding (Final Lab).
11. **BI report, At-risk rules and Retention actions flagged, not built.** → Built in Phases 11 to 14.
12. **Branches not built.** → Final Lab.
13. **PDF security given as text, not a viewer screenshot.** → The student takes that screenshot in Edge (Phase 15 checklist).
14. **Report preview counted receipts while the PDF listed lines.** → PDF by receipt, built in Phase 9.
15. **First-sign-in screenshot is a composite.** → The student retakes it in the real app.
16. **The Phase 6 "60 days" check failed as expected.** → Accepted.
17. **Test records left in tenant A.** → Removed by the Phase 9 cleanup scripts.

**Lab 2 (Phases 9 to 15)**

18. **Two cleanup files, not one (Phase 9):** the test users live in master. The master script failed once on `QUOTED_IDENTIFIER` and rolled back completely; `Invoke-AppSql.ps1` now always sets it.
19. **"N sales" in the operational preview counts voided receipts too** (the PDF lists them marked Voided); the ₱ total is recorded sales only.
20. **User approvals asked for during Lab 2:**
    - dropping the `Devices` table
    - installing Python's `cryptography` package, to read the locked PDF
    - removing the Phase 9 test records
    - installing ScottPlot (the user installed it from Visual Studio, because this session's permission check blocked the package install)
    - handling Bianca's Phase 14 action
    - running the Phase 14 and Phase 15 cleanup scripts
21. **Seed notes have no passwords (Phase 10).** The plan asked for them there; writing plaintext passwords into a new file was blocked. They live only in `appsettings.Development.json` → SeedUsers.
22. **The tenant B Manager is the existing `manager2` (Paolo Lim).** The foundation rows CUST001 and PROD001 were kept and reused (PROD001 renamed "Lens pen").
23. **Paolo's purchases go back 6.3 years:** four purchases 700 days apart can't fit in the plan's 24-month spread.
24. **Tenant B was seeded more than once:** once more in Phase 10, to get about a quarter of complaints as Delay, and again in Phase 13, so the Delay months fall inside the default 12-month view. Each time only the seeded rows were reset.
25. **"Lost must come after Overdue" (Phase 11):** an extra rule in the API and a database constraint, so the segment order makes sense.
26. **Logging an action counts as engagement**, so it takes the customer off At risk (the plan's own rule). The Phase 12 test action on Bianca was deleted, and so was her Phase 14 action after the PDF check (user's choice), so the Phase 15 check could still flag her.
27. **"Based on" stores "Graph 1" to "Graph 6"** as the plan says, but the chips show topic names. The build made these names up. Since R3 they follow the final six: Returning vs new, Inquiry topics, Complaint types, Retention outcomes, Resolution speed, Value at risk.
28. **The Retention screen is for the Manager only,** as the UI Guide's roles table says. Staff reach their actions through Follow-ups and the customer panel.
29. **Small additions:** an **Open action** button where a Pending action exists; a due date can't be in the past.
30. **"Today" KPIs (Phase 13):** Active customers, At-risk customers and Graph 6 are snapshots of today, so they don't change with the period and have no previous value ("as of today"). Repeat customer rate is counted up to the end of the period, so it can have a previous value. Retention success has no previous value in the seed (no outcomes before).
31. **Reports preview for BI adds "· 3 lost"** (the at-risk section lists At risk and Lost). "Retention actions in the period" means logged in it or given an outcome in it.
32. **The BI PDF's Graph 6 is a pie**, because MigraDoc charts have no doughnut.
33. **Behavior checks laid charts out in memory (Phases 13 and 14)**, to test bar clicks while the no-rendering rule was in force. The images were thrown away, never saved or looked at.
34. **Charts now scale with Windows** (`Plot.ScaleFactor` set to the window's DPI, Phase 15). The click mapping takes its scale from the drawn chart, and the click-through check still passes 13/13.
35. **The 100% screenshots come from a 96 DPI window,** as before. During capture runs the shell window was sometimes minimized from the desktop; the harness restores it before each shot.
36. **Shared fixes from Phase 15 touch Lab 1 screens too:**
    - labels no longer treat "&" as a shortcut marker (every label)
    - `ShowRows` re-applies the asked-for column weights after binding (every list)
    - the Customers toolbar was re-laid out to fit
37. **Left as is after Phase 15:**
    - at 100% the at-risk grid's "LAST SALE" header wraps onto two lines
    - the plan card sits close under Reports in the sidebar
    - the Due date picker shows "Dec  1" with Windows' spacing
38. **Exports in `Documents\Aperture Reports`:** the check runs saved a few test PDFs there; they weren't deleted.

**Data state at handoff** (Phase 15; for the state after the revisions, see section 4)
- Tenant A (Shutter Corner, Basic): cleaned; 215 non-voided purchases, 45 customers.
- Tenant B (Lens & Light, Standard): the Phase 10 seed plus the 12 seeded retention actions, unchanged by the rehearsal (its changes were undone). Reseed on the demo morning to reset the relative dates.
- Tenant C: migrations applied; not seeded for Lab 2.

**Standing rules for the next session:**
- Never show Suppliers, `Product.UnitPrice` or `Inventory.ReorderLevel`.
- No message boxes for validation; errors go in red under the field.
- Keep the three-file split; change screens in the Visual Studio designer (the generator scripts are retired).
- Keep `ROLLBACK` before `THROW` and the 50012 guard in the stock procedures.
- Screenshots: Lab 2 took them once, at the end (Phase 15); the revisions took them in R4 only. Agree the rule for the Final Lab before starting.
- Show the expected row counts before running any cleanup, and back up what it deletes.
- Don't echo the passwords in `appsettings*.json`.
- The APP folder is a git repository since revision phase 0. Commit only what you changed, and never commit the values in `appsettings*.json`.
- Wait for "go" between phases, and ask instead of working around something.

---

## 4. Revisions after Lab 2 (R1 to R4)

From `01 Documentation\Aperture CRM - Revisions After Lab 2.md`, done one phase at a time with a report after each, on 2026-12-01 and 2026-12-02. Evidence is in `ui-check\revisions\`: text checks for R1 to R3, and the R4 screenshots at both scales in `scale-100\` and `scale-150\`.

### What each phase did
- **R1, `IsSynced` and a small offline mode.** Nine tenant tables got `IsSynced`, `SyncedAt` and `ClientRowId` (migration `IsSyncedColumns`). Add contact, Log interaction and Record sale save to a SQLite file on the computer while the API can't be reached, and upload by themselves through `POST /tenant/sync` when it answers again. Refused uploads go to **Sync issues** (Fix or Discard). Checks: `r1-checks.txt` (20/20), `r1-cloud.txt`, `r1-regression.txt`; the test rows were removed afterwards (`r1-cleanup.txt`).
- **R2, the six graphs reviewed** against the file's five tests. Three were replaced; the decision is under "Why these six graphs?" below. No code changed in R2.
- **R3, descriptions, hover, detail and insights.** Every graph says what it shows and how to read it, has a hover card with the exact value, opens a 560 px detail panel with the records behind the number, and ends with a rule-based insight and suggestions. Tenant B was reseeded so every table the KPIs and graphs read has 200 or more rows, with the same planted patterns. Checks: `r3-api.txt` (17/17), `r3-checks.txt` (45/45), `r3-pdf.txt` (6/6), `r3-regression.txt`.
- **R4, screenshots, fixes and these notes.** 13 window screenshots and the 3 BI PDF graph pages, at 100% and 150%. The 100% shots come from a 96 DPI window, as in earlier phases. The offline run sent nothing to tenant B: the contact, inquiry and sale saved offline were discarded on the computer before the connection came back, so only the oversell uploaded, and the server refused it. Tenant B's row counts and stock were the same before and after. Rechecks after the fixes: `r4-r3-recheck.txt` (45/45) and `r4-regression.txt`.

### R4 screenshots (`ui-check\revisions\scale-100\` and `scale-150\`)
| File | Shows |
| --- | --- |
| `r4-dashboard-top.png`, `r4-dashboard-bottom.png` | The dashboard: Graph 1 big on the top left, 2 and 3 on its right, 4 to 6 along the bottom; each card's description and Insight line |
| `r4-hover-bar-graph3.png` | The hover card on a bar (Graph 3, Delay: 44 complaints, 37%) |
| `r4-hover-column-graph5.png` | The hover card on a column (Graph 5, June 2026: 12.7 days). The file asked for "a line point", but none of the final six is a line graph since R2, so a column was used |
| `r4-graph-detail-source-records.png`, `r4-graph-detail-suggests.png` | The graph detail panel: where the number comes from, the 44 records, the pager, and what it suggests |
| `r4-log-action-from-graph.png` | Log action opened from Graph 6: Customer to pick, Based on = Value at risk |
| `r4-offline-topbar-waiting.png` | The top bar offline: the amber "Offline · 4 waiting to sync" pill |
| `r4-list-not-synced-customers.png`, `r4-list-not-synced-sales.png` | Lists with **Not synced** rows ("Number on upload" for the receipt) |
| `r4-sync-issues-waiting.png`, `r4-sync-issues-refused.png` | Sync issues while offline (4 waiting), and after the upload (the oversell refused, with the server's reason) |
| `r4-online-topbar-sync-issue.png` | Back online: the red "1 sync issue" link, and Home reloaded |
| `r4-bi-pdf-graphs-p3.png` to `-p5.png` | The BI PDF's graph pages, each graph with what it shows, its insight and suggestions |

### Fixed in R4 after looking at the screenshots
1. **The graph detail panel's contents ran past its right edge** (the source text, the Status column, the count, the pager). Its controls are anchored while the base panel is still 440 px wide, so they stretched 120 px too far at 560. They are now sized to the panel in code. The grid is as tall as its page of rows, so the panel has one scroll bar instead of a grid scrolling inside a scrolling panel, and its columns were re-weighted.
2. **A graph's hover card stayed on top of a side panel** when the panel opened while the mouse was on the graph. Opening any side panel now hides it.
3. **The bottom row of graph cards was too short** at the 1120 × 680 window. Graph 4's legend covered its bars, Graph 5's plot was tiny and its title was cut off, and Graph 6's values were clipped. Now:
   - the bottom row is taller (rows 30/30/40, minimum page height 1240 px)
   - titles wrap to two lines
   - long row labels wrap ("Sensor cleaning / reminder")
   - Graph 4 has no legend (its "how to read it" line names the colours)
   - Graph 6 shows the customer count under each band, and its values have room
   - month labels thin out in narrow cards and are evenly spaced (Dec 25 · Jun · Dec 26)
4. **The offline pill was plain text** ("Offline · 4 waiting to sync" with no amber). Its designer tag was `status`, which UiKit doesn't style; it is now `status-pill` (`tools\designer\p3_designer.py`).
5. **"1 sync issue" ran into "✓ Updated just now"** in the top bar. The placement assumed right-aligned text; it now reads the label's alignment.
6. **Screens loaded while offline still said "You're offline" after the connection came back.** The screen on display reloads, and every other screen reloads the next time it is opened. The dashboard's refresh now reloads its summary.
7. **Sync issues cut off the server's reason** ("Only 1 on hand…."). The record and the reason now wrap, and the column header is "Reason" (it wrapped as "WHY IT DIDN'T GO / IN").
8. **"1 people"** in the Customers count: every list now says "1 person", "1 category" and so on for one.
9. **"Number on upload" was cut off** in the Sales list's OR number column; the column is wider.
10. **The BI PDF's Graph 6** now reads "(9 customers)" instead of "(9)", with thousands separators on its values.
11. **The R3 API** had crashed on `/bi/summary` (the top value band's limit, `decimal.MaxValue`, overflowed a decimal(18,2) parameter), and three suggestion lines were reworded. Both were fixed in R3, before its report.

Left as is: the KPI tiles' captions end in "…" at this window width ("Active custom…"). The UI Guide's own CSS for `.kpi .c` sets `white-space: nowrap; text-overflow: ellipsis`, so this matches the guide; the tile's tooltip gives the full name and definition.

### Speed (revision phase 4, 2026-12-07)
The API still runs on the laptop, so every SQL statement crosses the internet to MonsterASP, at about 277 ms a round trip. Phase 4 cut the number of statements per request, since that is what the time depends on. Full report: `audit\baseline\phase-4-after\README.md`.

| Request | Before | After | What changed |
|---|---|---|---|
| Sign-in | 1.67 s | 0.79 s | 2 statements |
| Home | 4.80 s (10 calls) | 1.14 s warm (1 call) | One `/tenant/home` request, follow-up counts in one statement |
| Dashboard, last 12 months | 12.27 s | 2.22 s | 39 statements down to 18, on three connections at once |
| Customers list, page 1 | 1.02 s | 0.55 s | Count and page read together, new indexes |
| Customer side panel | 3.37 s | 0.94 s | One request |
| API ready after start | 12.5-21 s | about 1 s | The seed check after listening, pools opened early |
| 20-item offline upload | 76.3 s | 9.8-11.1 s | 172 statements down to 54, in up to 4 lanes |
| 2-line sale | 2.38-3.17 s | 1.41-1.81 s | 6 statements down to 3 |

Answers are also gzip-compressed (the dashboard's is 38% of its JSON). The upload and the sale sit at the edge of their targets (10 s and 1.5 s) because of the round trips. Hosting the API on MonsterASP next to the databases (`docs\HOSTING.md`) removes most of that, and publishing is the student's decision.

### Defense notes

**What is `IsSynced`, and why is it always 1 in the cloud?**
- `IsSynced` is a yes/no column on the nine tables staff write to during the day: Customers, CustomerFieldValues, Purchases, Inquiries, Complaints, Feedback, StatusChanges, StockCountLogs and RetentionActions. It says whether a record has reached the cloud database.
- When the counter's connection drops, Add contact, Log interaction and Record sale still work. The record is saved in a small SQLite file on that computer (`%LOCALAPPDATA%\Aperture\offline.db`) with `IsSynced = 0`. The lists show it as **Not synced**, and the top bar says "Offline · N waiting to sync".
- Every 30 seconds the app asks the API whether it is there (`GET /ping`). When it answers, the app uploads the waiting records by itself (`POST /tenant/sync`). Nobody has to press anything.
- **In the cloud it is always 1**, because a row only exists in the cloud once it has arrived there. The cloud database is the source of truth; the 0s live only in the file on the computer until they upload. Two more columns support it:
  - `SyncedAt` says when an offline record arrived. It is empty for records saved online directly.
  - `ClientRowId` is the ID the computer gave the record. It is unique, so if the connection drops in the middle of an upload and the app sends the same record again, the server answers "Duplicate" and returns the existing row instead of making a second one.
- Only these nine tables have it, because they are the records a counter creates while serving customers. Settings and lists (categories, complaint types, custom fields, items, stock) change online only, so there is nothing to reconcile.

**What happens to a sale made offline that would oversell?**
- Offline, the computer only knows its last copy of the stock, so it can't know that another counter sold the last unit. If its copy shows enough, it accepts the sale and queues it with `IsSynced = 0`.
- When it uploads, the server saves it exactly like an online sale: the same stock procedure, inside a transaction. If the stock isn't there, the server refuses that one item with its reason, for example "Only 1 on hand. Lower the quantity or count the stock again." Nothing of that sale is saved, and the stock doesn't move. The other records in the same upload still go in.
- The refused sale is never lost. It moves to **Sync issues** on that computer, and the top bar shows a red "1 sync issue" link. **Fix** opens the sale as it was saved, to lower the quantity and send it again under the same `ClientRowId`. **Discard**, after a confirm, takes it out of the queue but keeps it in the file, marked Discarded.
- This was checked twice: in R1, and again for the R4 screenshots. In R4 the sale was a Nikon Z6 III body × 3 when the cloud had 1. It was refused, and tenant B's counts and stock were the same before and after.

**Why these six graphs?**

R2 judged the original six against five tests:
1. It answers a real question a camera-store manager asks.
2. It leads to an action.
3. It uses only the CRM's own data.
4. It isn't a KPI tile drawn again.
5. It shows a pattern on Lens & Light's data.

Three originals failed or were weak:
- *Average rating per month* and *Customer segments* failed test 4: they were the Average rating, Active customers and At-risk customers tiles drawn again.
- *Monthly inquiries vs sales* couldn't show the conversion its title promised; the Inquiry conversion tile does that.

They were replaced by three of the file's candidates. The fourth candidate, Waitlist outcomes, showed no pattern on the data (test 5). The final six:

| # | Graph | The question | The action it leads to |
| --- | --- | --- | --- |
| 1 | Receipts per month, returning vs new customers | Are we keeping the customers we win? | Keep returning customers coming (most receipts are theirs); consider a first-visit offer when new customers dry up |
| 2 | Inquiries by product category | What are customers asking about? | Keep the most-asked items in stock; follow up open inquiries |
| 3 | Complaints by type | Where do we let customers down? | Fix the top cause; offer Priority service to the customers it hit |
| 4 | Retention outcomes by action type | Which retention actions work? | Choose the next action from what worked; stop the ones that don't |
| 5 | Average days to resolve a complaint, by month | Are complaints handled fast enough? | Clear the slow ones; look at the type that makes them slow |
| 6 | At-risk and lost customers by lifetime-value band | How much customer value is at risk? | Log retention actions, starting with the top band |

Graph 4 is the one that closes the loop: insight, action, outcome.

**Where does each number come from?**
- Every number on the dashboard and in the BI PDF comes from one place in the API, `BiEndpoints.BuildAsync`, reading the tenant's own tables. The PDF uses the same code, so the two always agree.
- Clicking any bar or column opens the detail panel. It states the table and the rule in plain words, then lists exactly the rows behind the number. The count equals the number on the graph, checked for two parts of every graph (`r3-checks.txt`).

| # | Table | Rule (as the detail panel says it) |
| --- | --- | --- |
| 1 | Purchases | Receipts dated in the month (voided ones left out); "new" when it was the customer's first-ever receipt, otherwise "returning" |
| 2 | Inquiries | Inquiries logged in the period, grouped by category, any status |
| 3 | Complaints | Complaints logged in the period, grouped by type, any status |
| 4 | RetentionActions | Actions whose outcome (Retained, No response, Lost) was recorded in the period, by action type |
| 5 | Complaints | Complaints logged in the month and resolved; days to resolve = resolved minus logged; the graph shows their average against the store's time limit |
| 6 | vw_CustomerRisk | Customers At risk or Lost today, banded by lifetime value (their recorded, not voided, sales); the segment comes from the at-risk rules in Store settings |

The 7 KPIs are defined in `DEVELOPMENT.md` §10.1, and each tile's tooltip shows its definition and the counts behind it.

**How do the suggestions turn into documented retention actions?**
1. **Suggestions come from fixed rules,** computed in the API from the same numbers as the graph (`BiInsights.cs`). There is no AI text, and they are worded as suggestions ("Consider…", "Start with…"). Examples: "Delay leads with 44 of 119 complaints (37%)" leads to "Review repair turnaround first, and consider Priority service for the 40 customers a delay affected." The top value band leads to "Start with the top band: log actions for Pia Vergara, Cheska Medina, Jerome Pineda and the others."
2. **The manager clicks the bar.** The detail panel shows the records, the insight and the suggestions side by side, with **Log retention action**.
3. **Log action opens with the evidence filled in:**
   - Based on is already that graph; it is stored as "Graph 6" and so on, in `RetentionActions.InsightSource`.
   - The Customer list holds exactly the customers behind the number.
   - Picking a customer shows why they are at risk.
4. **The manager documents it.** They pick the action type and write why this action fits this customer; that is required, at least 15 characters, and stored in `Justification`. They assign it to Staff or a Manager and set the due date. It saves as Pending, with the at-risk reasons copied in as they were that day (`RiskReasons`).
5. **The outcome is recorded later:** Retained, No response or Lost. It feeds the Retention success KPI and Graph 4, which shows which actions work. The BI PDF lists every action in the period, with its reason and outcome.

This is the Lab 2 requirement "actions based on BI, documented with reason" (L2-R4), with the evidence next to the action.

**Isn't the Email offer a campaign tool? DESIGN-JUSTIFICATION §2.2 left email campaigns out.** (revision phase 8)
- It is one documented retention action per at-risk customer, inside UC-07, not a campaign. There are no mailing lists, no blasts to everyone and no open or click tracking.
- The manager ticks at most 20 customers on Retention › At risk. Only customers who agreed at the counter ("OK to send promos by email"), have an email, haven't unsubscribed and have no Pending action can be ticked. The others show why ("No consent", "No email", "Emailed 12 days ago (wait 18)").
- Each email is saved as an "Email offer" action with the same evidence as any other action: Based on (a KPI or graph), why (15+ characters), who follows up, the due date and the at-risk reasons of that day. Its outcome (Retained, No response, Lost) feeds Retention success and Graph 4 like the others.
- Limits that keep it from becoming a campaign: by default no second offer to the same customer within 30 days and at most 100 a day per store (Store settings › Email), and an unsubscribe link in every email that the API honours at once (RA 10173 consent and opt-out).
- Test mode is on by default and only the person running the API can turn it off. In test mode nothing reaches a customer's address. All seeded customers use `example.com`.
- Security: the store connects its own Gmail with Google's sign-in (OAuth with PKCE, permission to send only). The client secret stays in the API's user secrets. The refresh token is stored encrypted (AES-256-GCM) and never reaches the laptop. Setup: `docs\GMAIL-SETUP.md`.
- Before the demo: reconnect Gmail in Store settings › Email (Google ends Testing connections after 7 days).

**Why are the client's folders MVC, named after the use cases?** (revision phase 3)
- Before revision phase 3, the client had no controllers, and 33 of its 42 forms called the API themselves. The folders were grouped by widget type (Base, Dialogs, Panels, Views), and `Models\` held the colors and fonts instead of data. The audit rated this the biggest risk under "MVC Design and Project Organization".
- The client now has the three layers. `Views\` holds the forms, `Controllers\` holds one controller per use case, and `Models\` holds the data the screens show (the DTOs, the grid rows and the input rules). A view never calls `ApiClient` or the offline store. It asks its controller, and the controller calls the API and applies the rules.
- The view folders are named after the use cases in the use-case diagram, for example `Views\Manage Customers\`, `Views\Record Customer Transaction\` and `Views\View BI Dashboard\`. Since the names match the diagram, a grader can start from a use case and find its screens and its controller (`ManageCustomersController`) without asking us. A QA classmate gave the same advice before the audit.
- Screens that more than one use case needs (the shell, sign-in, Home, Follow-ups and the shared controls) are in `Views\Shared\`. The look stays out of the three layers, in `Themes\`, so each `.Designer.cs` holds only the layout and still opens in the Visual Studio designer.

**Where does each KPI's number come from?**
- All seven numbers come from one request, `GET /tenant/bi/summary`, which the API's `BiService` counts from the store's own tables. The client does no math on them. It shows what the API returns, with the numerator and the denominator behind each one.
- Five KPIs are counted over the period picked on the dashboard (Last 12 months by default):
  - Repeat customer rate: buyers in the period who have 2 or more receipts up to the period's end, divided by the buyers in the period (Decision 10).
  - Inquiry conversion: inquiries created in the period that are Converted, divided by the inquiries created in the period.
  - Complaint resolution: complaints created in the period that are Resolved, divided by the complaints created in the period.
  - Average rating: the sum of the feedback ratings in the period divided by their count.
  - Retention success: actions marked Retained, divided by the actions given any outcome in the period.
- Active customers and At-risk customers are counts as of today. They come from the risk view (`vw_CustomerRisk`), which places every customer in a segment (New, Active, At risk or Lost) from that customer's own buying cycle and the multipliers in Store settings. Since no day limit is hard-coded, a different Overdue multiplier gives a different count. For example, on tenant B on 2026-12-12, setting it to 2.0 dropped the at-risk count from 38 to 33.
- The change against the previous period shows only when the previous period has at least 30 records behind it. Below that, the tile shows the base instead (for example "n = 23"), since a percentage change from a small base can look large without meaning much.
- Each number can be checked against its records. A tile opens the list behind it, filtered to the same period, and the list's total equals the tile. The F7 check compared 40 of these pairs (tiles and graph marks, in two stores), and all 40 were equal.

**How does an email offer stay safe and legal?** (revision phase 8)
- Consent comes first. The Data Privacy Act of 2012 (RA 10173) expects a store to have the customer's consent before it uses their email for promotions. The contact panel has an "OK to send promos by email" box that is never ticked in advance and only works once an email is filled in. The date and the source of the consent are saved with the customer, and every customer who existed before phase 8 started with no consent.
- Opting out works at once. Every email has an unsubscribe link with its own token, which is never shown on a screen. When the customer opens it, the API records the opt-out, and that customer can't be picked again unless they give consent again at the counter.
- Only customers the rules allow can be picked: at risk, with consent, not unsubscribed, with a valid email and no pending action, and at most 20 in one send. A store can't email the same customer again within 30 days or send more than 100 emails a day. Both limits are in Store settings › Email.
- Each email is saved as a retention action with its evidence: the KPI or graph it was based on, a reason of at least 15 characters, who follows it up and the due date. Hence, every email sent has a documented reason, the same as a call or a voucher.
- The store's Gmail stays protected. It connects through Google's own sign-in (OAuth with PKCE) and asks only for permission to send. The client secret stays in the API's user secrets, and the refresh token is encrypted with AES-256-GCM before it is saved, so it never reaches the counter's computer.
- Test mode is on by default, and only the person running the API can turn it off. In test mode every email goes to the test address instead of the customer, and the seeded customers all use `example.com` addresses, so the checks and the demo can't reach a real person.

**What happens when the app hits an unexpected error?** (2026-12-13)
- Most errors are expected ones, and each screen handles them where they happen. A rule the API refuses comes back as RFC 7807 ProblemDetails, and its message shows under the control it belongs to (no MessageBox). A lost connection switches the app to offline mode, and a 401 signs the shell out with the API's message.
- An error that no screen catches is handled in the client's `Program.cs`. It is written to `%LOCALAPPDATA%\Aperture CRM\crash.log`, and a red banner at the bottom of the window says "Something went wrong. The error was logged, so you can keep working or try again." The banner has a Dismiss button and closes by itself after 8 seconds. Since the app keeps running, the user doesn't lose the screen they were on.
- On the API, an unexpected error (for example a database timeout) returns a ProblemDetails 500 instead of an empty reply, with no stack trace outside Development. A request the user cancels, for example by switching screens while a list loads, still ends quietly as 499 and is not logged as an error.
- PDF downloads and email images go through the same handling as every other API call, so a dropped connection during a PDF preview shows a message instead of closing the app.

**How does Request stock work, and when does it close?** (2026-12-13)
- Request stock records that the branch has asked for more of an item. It is a note for the team, not a purchase order, since Aperture is a CRM and keeps no suppliers (the unused Suppliers table was dropped in DATA-01).
- In the Stock drawer, Request stock saves a row in `RestockRequests` with the status "On order", an optional quantity and an optional expected date. Only one request per item and branch can be open at a time (a filtered unique index), so asking again updates the open one. The Stock list shows "On order" with an amber dot and the expected date.
- The request closes in one of two ways. Cancel request marks it Cancelled. A stock count that goes up marks it Received by itself, since a higher count means the order arrived. A count that stays the same leaves it open.
- Notify waiting marks every customer still Waiting for that item at the branch as Contacted, and records the change in the status history. When a count puts the item back in stock, the waiting customers move to Follow-ups under Ready to call.
- Both flows were checked on tenant C on 2026-12-13 through the test API (8 of 8 passed), and the data was put back as it was afterwards.
### Data state after the revisions
- **Tenant B (Lens & Light)** was reseeded in R3: 214 customers, 1,066 receipts, 240 inquiries, 210 complaints, 240 feedback and 210 retention actions. Segments today: Active 156, At risk 33, Lost 10, New 7. Paolo is not flagged at 200 days (his cycle is 700); Bianca is flagged at 75 days ("usually every 40"). Neither has an action.
- R1's test rows were removed. The R3 and R4 checks saved nothing to the cloud.
- This computer's `offline.db` keeps the test records of the R1 and R4 runs, all marked Synced or Discarded; nothing is waiting.
- Reseed tenant B on the demo morning so the relative dates are fresh: `tools\Seed-TenantB.ps1`.

---

## 5. Frontend pass after the backend (F1 to F7, 2026-12-11 and 12)

The client was changed only in `Aperture\`, `Shared\BiChartKit.cs` and the client check harnesses under `tools\`. Each phase stopped for a "go". Every check ran against a test API on port 7199 (`tools\checks\Start-TestApi.ps1 -Port 7199`), never the 7117 one.

| Phase | Commit | What the client gained | Evidence |
|---|---|---|---|
| F1 | ef07218 | The API's whole `errors` map, each message under its control (no MessageBox). A 401 signs the shell out, and the sign-in window shows the API's message. Session branch, with `branchId` on every list, Home, Follow-ups, dashboard and PDF request. Sorting by column header on 7 lists. Mobiles shown as `0917 555 0142`. | `audit\baseline\frontend-f1\` (f1beh 74/74) |
| F2 | 7001079, 1ef9e3d | The off-white theme (Page `#F2EFE9`, Surface `#FBFAF7`), darker input borders, a 2 px focus ring, the doughnut's hues. No pure-white surface. | `ui-check\revisions-2\phase-5\` |
| F3 | c77b1dc | Users & Branches (two tabs), the branch panel, a Branch picker on users, the top-bar switcher (Admin Client, Premium) and a read-only pill (Manager, Staff). | `frontend-f3\` (f3beh 48/48) |
| F4 | a4e2335 | Platform for the Super Admin: Overview (tiles, plans, 12-month revenue), Tenants & Subscriptions, the store panel (plan, dates, Suspend, Reactivate), Onboard tenant (Mode B, temporary password shown once). | `frontend-f4\` (f4beh 67/67) |
| F5 | 474faca | Serial No on product lines, the API's sale limits, Void with 5 reason chips and a note, the converted receipt picker on inquiries. | `frontend-f5\` (f5beh 43/43) |
| F6 | a352b33 | Each KPI tile opens its list for the period, with removable chips; "n = 23" when the earlier period is too small. | `frontend-f6\` |
| F7 | 35af3ce | "View records" on each graph card; tiles answer Tab, Enter and Space and show an amber outline on hover; month axes like "Dec 2025"; a partial last month shaded, its tick "Dec 1–12". Sign-in errors under each box; Staff don't see Deactivate; the contact form stops sending `Address`. Home titled with the day; one-line empty texts; "Loading…" until a list's first page. The full screenshot set at 100% and 150%. | `frontend-f7\` (f6beh, f7beh, 40 count pairs) |

### What the next session should know
- **Checks.** Each phase has a harness, `tools\fNbeh\` (text only, off-screen) and `tools\fNshot\` (screenshots). Run one with `tools\checks\Invoke-Harness.ps1 -Name fNbeh -Out <file>`, after `tools\checks\Build-All.ps1`. f5beh records and voids one real ₱100 sale in store C each run, so it isn't run for phases that don't touch sales.
- **Not run live:** a real onboarding (201) and a real suspend. Both need a disposable MonsterASP database and tenant; suspending one of the three demo stores would lock its users out. The client paths are checked with made-up replies.
- **For the backend:** the client no longer reads or sends `Customers.Address` and always requires the mobile, so `database\cleanup\Contract_CustomerFields_Deferred.sql` can be applied when the backend chooses. Until then, saving an edited contact clears its old address.
- **Known small things, not fixed:** Graph 5's "View records" and its months' "Open full list" filter complaints by the date they were logged, which is how the graph groups them. The optional List | Board toggle for inquiries wasn't built. (Graph 5's key, which covered the dashed limit line, was removed after phase 9, in the dashboard and the BI PDF.)

---

## 6. Fixes and checks after the frontend pass (2026-12-13)

This round fixed what the F7 screenshots and a full audit found, and ran the checks that were still missing. The client changes stayed in `Aperture\` and the check tools, except for the restock feature and the API error handler, which the user approved for the backend.

| Commit | What changed | Evidence |
|---|---|---|
| f4310ee | NuGet packages with known vulnerabilities moved to their patch versions (still .NET 10). | `dotnet list package --vulnerable`: 0 |
| b6a24c4 | A cancelled request ends as 499 and the client ignores it. Sales and Customers have one-row toolbars (`FilterBar`). Stock gained a Unit price column, Request stock and Notify waiting, with the `RestockRequests` table (migration `20261213035926_TenantRestockRequests`, applied to A, B and C). At risk shows an "Email consent" column, and a dimmed tick says why it can't be picked. Messages has an auto-growing composer and initials avatars. | Restock endpoints 12/12, regression 19/19, f1beh, f3beh, f4beh, f7beh, r1beh, u89beh |
| 637bc99 | Messages uses a pill composer: a 36 px pill with a "Message..." hint, an emoji picker and a paper-plane Send that turns amber when there is text. Enter sends, and Shift+Enter adds a line, up to four. The sign-in eye button stays inside the password box, and the Stock drawer has no stray scroll bar. | u89beh (4 pill checks), f7shot screenshots |
| 2cfff86 | `Build-All.ps1` fails with STALE when a project's output was not rebuilt, and `Invoke-Harness.ps1` refuses a client build older than the client source. | Tested both ways |
| 8baaf58 | The 64-bit SQLite DLL is taken from the restored package (2.1.13) instead of a fixed 2.1.6 path, so offline mode works on a clean computer. Both `Program.cs` files catch unexpected errors (see the defense note above). `GetBytesAsync` handles a lost connection, a timeout and a 401 like the other calls. | Clean Debug and Release builds, Check-Layers 7/7, Check-RevisionApi 39/39, r1beh (offline) |
| 4b3f0e6 | The error banner's wording. `Check-EmailUi.ps1` keeps the real master key, since a made-up one can't decrypt the tenant connection strings. | p8beh 23/23 |
| 4fcd763 | The email offer preview shows "[voucher code]" and "[end date]" until they are filled in, instead of "show voucher  at the counter until ." | p8beh 24/24 |

### What the next session should know
- **Commit IDs.** On 2026-12-13 the history was rewritten to remove the co-author lines, so every commit ID changed while the code stayed the same. The IDs in this file are the new ones. The repository is on GitHub (`Eidisea/Aperture`), and commits list only the user as author.
- **Build first, and read the whole output.** Piping `Build-All.ps1` into `Select-Object -First` stops it before the client builds. Wait for the last line, `BUILD OK`.
- **p8beh is safe to run** through `tools\checks\Check-EmailUi.ps1` only. It uses a stand-in Gmail and `example.com` addresses, so no real email is sent, and it deletes what it made in tenant B at the end.
- **Moved out of the project:** `publish\`, `tools\clientbuild\`, `scratch\` and `.superpowers\` are in `..\ApertureCRM-Archive\2026-12-13-cleanup\`. The harness folders (`tools\*beh`, `tools\*shot`) stay, since the checks still run them.
- **Known, not fixed:** the audit's list of rare edge cases (for example a panel closed while it is still loading), kept as known limitations. `App.Release.config` still points to `localhost:7117`, which is right while the demo runs on this computer. The emoji picker draws in black and white, since WinForms on .NET Framework can't draw color emoji. Most tenant B products have a price of 0, so the Unit price column falls back to the last sale price.