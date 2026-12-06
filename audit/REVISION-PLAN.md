# Aperture CRM revision plan (phases 2 to 9)

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans (the revision prompt fixes it), loaded once at the start of phase 2. Load `superpowers:verification-before-completion` before every phase report. Steps use checkboxes (`- [ ]`).

**Goal:** make the 95 audit findings' revisions, one phase at a time, without breaking a prof requirement or changing a number by accident.

**Architecture:** the WinForms client becomes MVC with folders named by use case (`Controllers\`, `Models\`, `Services\`, `Themes\`, `Views\<use case>\`), each `.Designer.cs` is the blueprint again, and styling stays in `Themes\UiTheme`. The .NET 10 minimal API keeps its endpoints and gets services, caches and one Home endpoint behind them. Schema changes are tenant migrations applied to A, B and C.

**Tech stack:** .NET Framework 4.7.2 WinForms client (ScottPlot.WinForms 5.0.47, SQLite offline store), .NET 10 minimal API with EF Core, SQL Server on MonsterASP (one database per tenant plus master), Gmail API (phase 8).

**Spec:** `prompts\02-revision-prompt.md` (decisions D1 to D7, phases, rules) and `audit\AUDIT-REPORT.md` (findings, done-when checks, appendices). Read both. Where this plan and the spec differ, section "Decisions" below says why.

**Status:** phase 0 done (`13880dd` baseline, `54ad2db` outputs in `audit\baseline\revision-start\`). Phase 1 is this file. Each phase ends with a report, a commit and a stop for "go".

---

## Global constraints

Every task includes these. They come from the prompt's section 2.

- One phase at a time: finish, report (prompt section 6), commit, stop until "go".
- Work in `APP` itself, not a git worktree. Never stop the user's running app. Build the client with `-p:OutDir=<scratch>\client\`, never into `Aperture\bin`.
- Build all four projects: 0 errors, no new warnings. Baseline warnings: CS8604 at `CustomerEndpoints.cs:113` (API) and CS0618 at `UiKit.cs:3927` (client; the line moves with the split).
- Regression `tools\behtest` at the end of every phase: 18 of 19, the only failure "date filter (This month)". Any other failure blocks the phase. After UI-03 (phase 6) the expected result becomes 19 of 19.
- Harnesses: when a class moves or is renamed, update every harness that uses it in the same phase (column "harnesses or scripts that break" in `audit\path-table.csv`).
- Real clicks: every new click check posts `WM_LBUTTONDOWN` and `WM_LBUTTONUP` to the control's window handle. No reflection for clicks.
- Keep working: exactly 6 graphs of 6 different chart types, each titled with its question; R3 hover cards, click-through and rule-based insights; the 7 KPIs and the at-risk settings; locked PDFs; plan gating (`Features.cs` and the API's own checks); `BranchId` rules; offline mode and sync (R1); no supplier, `UnitPrice` or `ReorderLevel` on any screen or report; no message boxes; side panels for records and `ViewBase` for lists.
- Numbers: after any API change, compare `GET /tenant/bi/summary` (tenant B, last 12 months) with a reference taken the same day from the code before the change. Name every difference.
- Secrets: never print or commit values from `appsettings*.json`. Google's client ID and secret, the sending account and the allow-list go into `dotnet user-secrets`, typed by the user. Never ask for a secret in chat.
- Logins: demo users only, passwords read from `appsettings.Development.json` (`SeedUsers`) and never printed, and only against a localhost API.
- Tenant data: migrations or scripts kept in the repo, applied to A, B and C with `tools\Update-AllDatabases.ps1`. Back up rows before dropping or rewriting them.
- UI copy: short labels, no filler, no greetings, no decorative symbols (D4).
- Never edit anything in `ROOT\01 Documentation` without asking. Never delete anything outside `APP` without asking.

## Decisions

### The user's answers (audit section 5)

| Q | Answer | Where it lands |
|---|---|---|
| 1 Designer opens? | The user checks in phase 3 | Phase 3 done-when |
| 2 Gmail account, test recipients | The user picks them and sets the user secrets in phase 8 | Phase 8b |
| 3 Drop `Suppliers` | Yes, with a migration, rows backed up | Task 2.4 |
| 4 Host the API next to the database | Yes if MonsterASP allows it. I prepare the steps; publishing waits for the user's word | Task 4.8 |
| 5 Convert the API to controllers | No. Minimal APIs stay; services go behind them | Task 4.3, STR-11 |
| 6 Link "Mark converted" to a sale | Yes (FLD-09) | Task 6.5 |
| 7 Off-white values | The prompt's D3 values (input border `#8A857F`) | Task 5.1 |
| 8 Demo data in December | Yes: data up to the demo date, and same-days-last-month comparison | Task 6.7 |

### Where this plan departs from the prompt or the audit, and why

1. **Graph card descriptions (COPY-01, D4).** R3 item 1 asks for "Descriptions on every graph card, under the question title": a "What it shows" line and a "How to read it" line. D4 moves both behind an info icon. A prof requirement beats a decision (prompt section 1), so both lines stay on the card, under the title, cut to one short line each (about 8 words). The card then holds the title, those two lines, the chart and one insight line: about 35 visible words, down from 38 to 61 plus 2 or 3 suggestions. COPY-01's 25-word target gives way to R3. If the user wants D4's info icon anyway, only task 6.6 changes.
2. **Suggestion wording (D4).** R3 item 4 says "Word them as suggestions ("Consider…", "Start with…"), never as orders." D4's example ("Call the 4 customers…") is an order. Suggestions keep R3's wording and gain D4's number: "Start with the 4 customers who rated 2 or below." At most 2, detail panel only (R3 item 3 puts them there). COPY-02 removes "Consider…" only where it is filler, not in R3 suggestions.
3. **The "Insight" label.** R3 calls it "an **Insight** line". The card keeps the word as a small Muted label and drops the "·" (D4: no decorative symbols).
4. **Why "as of today" values change (Appendix E2, D6).** The prompt guessed the segment rules compare times. Phase 0 showed otherwise: `vw_CustomerRisk` takes today from `CAST(GETDATE() AS date)`, and the tenant server runs on UTC+01:00, so "today" changes at 07:00 Philippine time (`audit\baseline\revision-start\README.md`). Task 4.7 makes the API and the view use the store's date.
5. **FLD-01 fixes both sides.** The prompt offers "send null" or "treat an empty map as not given". Offline contacts already queued on a laptop hold `fieldValues: {}` in SQLite (`Offline.PostOrQueueAsync` stores the serialized body), so the client sends null and the API's create path also treats an empty map as not given.
6. **Speed target for `bi/summary`.** The audit's phase table says 5 s; PERF-01's own done-when and D6 say 3 s. The plan uses 3 s.
7. **STR-16 (folder clutter).** The audit says to move the work folders out; the prompt keeps `ui-check\` and `audit\` tracked in `APP` as defense evidence. They stay. `prompts\` and `database\` stay too. Moving the .docx and `FIRST-LAB-RUNBOOK.md` into `01 Documentation`, and deleting `publish\` (untracked, so it can't be undone), wait for the user's yes.
8. **Harness setup.** The audit lists behtest as broken. Phase 0 showed it runs once the whole client build is copied into its bin. The plan scripts that (task 2.1). p13beh and p14beh are repointed, not archived (task 3.8).
9. **One extra shared controller.** D1 names one controller per use case plus SessionController and HomeController. `SyncIssuesPanel` reads the offline store directly and belongs to no use case, so it gets `SyncController`.
10. **Repeat customer rate (DASH-03, D5).** Exact definition: customers with at least one receipt in the period who have at least two receipts dated on or before the period's end, divided by customers with at least one receipt in the period. The previous period uses its own window. A previous base under 30 shows "n = 19" and no arrow.
11. **Customer deactivation (SEC-05).** Manager and Admin Client only, enforced in the API (403) and hidden for Staff. Deactivating hides a customer from lists and KPIs, which is a manager's call.
12. **Encryption at rest (SEC-06, RET-02).** One `SecretProtector` (AES-256-GCM, 32-byte key from configuration `Secrets:MasterKey`, kept in user secrets locally and in the host's configuration when hosted) encrypts the tenant SQL passwords in master and, later, the Gmail refresh tokens. ASP.NET Data Protection was the other choice; its key ring would not move to MonsterASP with the database.
13. **UI-06 moves to phase 7.** It is a chart-axis label fix in `BiChartKit.cs`, next to DASH-07.
14. **Chosen limits.** DATA-04: sale date no earlier than one year back, line amount at most ₱1,000,000. DATA-06: widen `Purchases.ItemName` to 200 (keeps item names as they are). FLD-06: chips in `VoidReason`, the optional note in a new `VoidNote`. DATA-02 and DATA-03: mobiles stored as `09XXXXXXXXX` (11 characters); `+63` and `63` are converted on input.

## Review focus

The five conditions no finding's done-when covers that are most likely to bite. Each has a check in the task named.

1. **The designer saves runtime styling into `InitializeComponent`** when `UiTheme.Apply`, a controller or a font load runs at design time. Expect: opening and saving a view in Visual Studio changes nothing in its `.Designer.cs`. Check: task 3.7 step "designer save check".
2. **A cache returns one tenant's data to another** (PERF-04 caches). Expect: requests from tenant A and tenant B, interleaved 20 times, each return their own customer totals. Check: task 4.2.
3. **Offline items queued before an upgrade** sync after it: old payloads with `fieldValues: {}`, mobiles as typed, no consent fields. Expect: they sync, mobiles are normalized, consent defaults to "not given". Check: tasks 2.3 and 6.1.
4. **A test-mode email reaches a real customer** through some path other than the Send button: a retry, a resend after a failure, an empty allow-list. Expect: every send goes through one recipient router, and with no allow-list it goes to the signed-in user only. Check: task 8.4.
5. **Clicks and labels at 150%**, the user's own display scale. Expect: posted clicks open the same records at 96 DPI and at 150%, and nothing overlaps. Check: `tools\clickbeh` runs at both scales (tasks 2.1 and 7.3).

---

## How every phase verifies (V-steps)

Task 2.1 builds these scripts. Later tasks just name them.

- **V-build:** `tools\checks\Build-All.ps1`: builds domain, infrastructure, API and client (Debug) to `<scratch>\build\<name>\`, prints errors and warnings, and fails on any warning not in the baseline list. `-Release` adds a Release client build.
- **V-api:** `tools\checks\Start-TestApi.ps1 [-Port 7199] [-Source <folder>]`: starts the built API with `ASPNETCORE_ENVIRONMENT=Development` on `https://localhost:<port>`, logs to `<scratch>\api-<port>.log`, writes the pid. `Stop-TestApi.ps1 -Port <port>`.
- **V-regress:** `tools\checks\Invoke-Regression.ps1`: copies the client build to `tools\clientbuild\`, builds behtest, copies the whole client build into its bin, runs it and writes the result to the given file.
- **V-harness:** `tools\checks\Invoke-Harness.ps1 -Name r3beh`: builds the harness with `-p:AppBin=<scratch>\build\client`, copies the client build into its bin and runs it.
- **V-numbers:** `tools\checks\Compare-BiSummary.ps1`: exports the previous commit with `git archive` into `<scratch>\ref\`, builds and starts it on port 7198, fetches `bi/summary` (manager2, last 12 months) from 7198 and 7199, and prints every differing JSON path. Run it after 07:00 Philippine time (decision 4) until task 4.7 lands.
- **V-time:** `audit\timings\Measure-Api.ps1 -Api https://localhost:7199/ -ApiLog <log> -Out audit\baseline\<phase>\`.

---

## Phase 2: the three quick Blockers

Skills: `superpowers:executing-plans` (once), `backend-design:review-migration` (task 2.4).

### Task 2.1: Check scripts and the posted-click harness

**Files:**
- Create: `tools\checks\Common.ps1`, `Build-All.ps1`, `Start-TestApi.ps1`, `Stop-TestApi.ps1`, `Invoke-Regression.ps1`, `Invoke-Harness.ps1`, `Compare-BiSummary.ps1`
- Create: `tools\clickbeh\ClickBeh.csproj`, `tools\clickbeh\Program.cs` (copy r5beh's csproj shape: net472, `$(AppBin)` references, `app.manifest`)

**Interfaces:**
- `Common.ps1`: `Connect-Api -User <name> [-Api <url>]` returns a token (password from `SeedUsers`, never printed); `Invoke-Api -Method <verb> -Path <path> [-Body <object>] -Token <t>` returns `@{ Status; Json; Ms }`.
- `clickbeh`: `ClickBeh.exe <scale: 100|150> <out folder>`; prints `PASS|FAIL  <check>  -- <detail>`, ends with `ALL PASSED` or `<n> FAILED`. At 100 it sets the thread DPI context to UNAWARE first thing in `Main` (as `r4shot` does).
- `static void PostClick(Control target, Point client)`: `PostMessage(target.Handle, WM_LBUTTONDOWN, MK_LBUTTON, MAKELPARAM(x, y))`, then `WM_LBUTTONUP`, then pump messages until the shell's side panel changes or 3 s pass.

- [ ] **Step 1:** Write the V-scripts. Run V-build, V-api and V-regress. Expected: the phase 0 results (0 errors, same 2 warnings, 18 of 19).
- [ ] **Step 2:** Write `clickbeh` with 6 checks, one per graph: sign in as manager2, open the dashboard, wait for data, take a mark's point the way `r5beh` computes it for `plot_MouseClick`, and post the click to `plotN.Controls[0]` (the `SKControl`, which fills the `FormsPlot`, so client coordinates are the same). Expected panel: graphs 1 to 5, `GraphDetailPanel` with that graph's number; graph 6 (a dot), `CustomerPanel` for that customer.
- [ ] **Step 3:** Run `clickbeh 150`. Expected: `6 FAILED`, "nothing opened" (this is DASH-01, proved red).
- [ ] **Step 4:** Commit: "Check scripts and posted-click harness".

### Task 2.2: DASH-01, real graph clicks

**Files:**
- Modify: `Aperture\Forms\Views\DashboardView.cs` (`plot_MouseClick` at `:480`, the constructor or `OnLoad`)
- Modify: `Aperture\Forms\Views\DashboardView.Designer.cs:176,246,316,386,456,526` (remove the six `plotN.MouseClick +=` lines)

**Interfaces:**
- Produces: `private static FormsPlot PlotFrom(object sender)` returns `sender as FormsPlot ?? ((Control)sender).Parent as FormsPlot`. `plot_MouseClick(object sender, MouseEventArgs e)` keeps its name and signature (r3beh and r5beh still invoke it by reflection with the `FormsPlot` as sender).

- [ ] **Step 1:** In the view, after `InitializeComponent` (or in `OnHandleCreated` if `plotN.Controls` is still empty there), at runtime only, subscribe `plotN.Controls[0].MouseClick += plot_MouseClick` and `plotN.Controls[0].MouseLeave += plot_MouseLeave` for the 6 plots. Remove the designer's `MouseClick` lines so a future ScottPlot that forwards clicks can't open the panel twice. `plot_MouseClick` resolves its plot with `PlotFrom(sender)`.
- [ ] **Step 2:** Run `clickbeh` at 150 and 100. Expected: `ALL PASSED` (6 of 6) at both.
- [ ] **Step 3:** Run V-harness for r3beh and r5beh. Expected: both pass as before.
- [ ] **Step 4:** Commit: "DASH-01: graph clicks reach the handler from the SKControl".

### Task 2.3: FLD-01, + Add contact on tenant B

**Files:**
- Modify: `Aperture\Core\Api\CrmDtos.cs:147` (`CustomerSave.FieldValues`: no initializer, so null by default)
- Modify: `Aperture\Forms\Panels\ContactPanel.cs` (always set `FieldValues`, empty or not)
- Modify: `Aperture.api\Endpoints\Tenant\CustomerEndpoints.cs` (create path only: `if (values is { Count: 0 }) values = null;` before `SaveFieldValuesAsync`)
- Create: `tools\checks\Check-Fld01.ps1`, `database\cleanup\Cleanup_TenantB_RevisionTests.sql`
- Modify: `tools\r1beh\Program.cs` (3 checks)

- [ ] **Step 1:** Write `Check-Fld01.ps1`: as manager2, `POST tenant/customers` with `{ customerName: "Revision test <time>", contactNumber: <unused 0999 number>, fieldValues: {} }`, and `POST tenant/sync` with one queued contact item carrying the same body shape. Run it against the unchanged API. Expected: 400 "Enter Camera system." for both.
- [ ] **Step 2:** Add 3 checks to r1beh, signed in as manager2: + Add contact inside Record sale saves online; with the network off it queues, and sync accepts it; the customer panel shows "Missing: Camera system" and the "Details missing" filter lists the contact. Run them. Expected: FAIL on the first two.
- [ ] **Step 3:** Make the three code changes above.
- [ ] **Step 4:** Run `Check-Fld01.ps1` and r1beh. Expected: 201 and "accepted"; all r1beh checks pass.
- [ ] **Step 5:** Run `Cleanup_TenantB_RevisionTests.sql` on tenant B (deletes customers named `Revision test %` created today, and their field values). Expected: the count it deletes equals the count the checks created.
- [ ] **Step 6:** Commit: "FLD-01: the short contact box sends no field values; create treats an empty map as not given".

### Task 2.4: DATA-01, drop Suppliers

**Files:**
- Create: `tools\export_table_backup.py` (pattern of `export_cleanup_backup.py`; CLI `python -I tools\export_table_backup.py <Database> <Table> "<where>" <out.sql>`, writes INSERT statements, prints row counts only)
- Create: `database\cleanup\backup\Backup_Tenant{A,B,C}_Suppliers.sql`
- Delete: `Aperture.domain\entities\Supplier.cs`; Modify: `Aperture.infrastructure\data\TenantCrmDbContext.cs:18` (the DbSet)
- Create: `Aperture.infrastructure\Migrations\TenantCrmDb\<stamp>_DropSuppliers.cs` (+ Designer, snapshot update)

- [ ] **Step 1:** Back up `Suppliers` from A, B and C. Expected: 3 files, one row count each.
- [ ] **Step 2:** Remove the entity and DbSet; `dotnet ef migrations add DropSuppliers --context TenantCrmDbContext --project Aperture.infrastructure --startup-project Aperture.api`. Review it with `backend-design:review-migration`. Its `Down` recreates the table.
- [ ] **Step 3:** Check nothing else is pending for master (`dotnet ef migrations list --context MasterCrmDbContext`), then run `tools\Update-AllDatabases.ps1`.
- [ ] **Step 4:** Verify: `SELECT name FROM sys.tables WHERE name = 'Suppliers'` returns nothing on A, B and C; the snapshot has no `Supplier`. V-build passes.
- [ ] **Step 5:** Commit: "DATA-01: drop Suppliers (rows backed up)".

### Phase 2 close

- [ ] V-build, V-regress (18 of 19), V-numbers (expected: no difference). Report with each finding's done-when. Commit, stop.

---

## Phase 3: structure and designer (D1, D2)

Skills: `superpowers:verification-before-completion` before the report. Ask the user to close the solution in Visual Studio before task 3.2 and to reopen it at the end.

Findings: STR-01 to STR-10, STR-12, STR-13, STR-14 (decision only), STR-15, STR-16 (partly, decision 7), STR-17, DES-01 to DES-07.

Namespaces follow Visual Studio's default for the folder: root `Aperture_CRM`, spaces become underscores (`Aperture_CRM.Views.Manage_Customers`, `Aperture_CRM.Views.Shared.Base`, `Aperture_CRM.Services.Offline`).

### Task 3.1: Retire the designer generators (DES-01, DES-04)

- [ ] `git mv tools\designer tools\_retired\designer`; add `tools\_retired\designer\README.md`: "Retired: these scripts overwrote the Visual Studio designer files. The `.Designer.cs` files are the blueprint now. Kept for history only."
- [ ] Verify: no script under `tools\` writes into `Aperture\` (`grep -rl "Designer.cs" tools --include=*.py` lists only `_retired`). Commit.

### Task 3.2: Move and rename the client files (STR-02, STR-03, STR-04, STR-07)

**Files:** every row of `audit\path-table.csv` (127). `Aperture.csproj:21` (`Compile Remove="Views\Shared\Debug\**"`), `:79` (BiChartKit link `Themes\BiChartKit.cs`). `Aperture.csproj.user` SubType paths (git-ignored; update it locally so Visual Studio opens the designers).

- [ ] **Step 1:** `git mv` each row. For the 9 main views, rename the class in both the `.cs` and the `.Designer.cs` (the partial class and `this.Name`). Delete the three root stubs (`CustomersView.cs`, `InteractionsView.cs`, `SalesView.cs`).
- [ ] **Step 2:** Update namespaces, `using`s, the full type names in designer files (`RecordSalePanel.Designer.cs:12`, `LogInteractionPanel.Designer.cs:16`, `RetentionView.Designer.cs:11`, `StoreSettingsView.Designer.cs:11-17`), and `MainShellForm`'s nav table (`:26-50`).
- [ ] **Step 3:** V-build (Debug and Release). Expected: 0 errors, baseline warnings only. Commit: "D1: folders by use case (moves and renames only)". This commit changes no behavior.

### Task 3.3: Split UiKit.cs (STR-06)

**Files:** `Themes\UiTheme.cs` (Apply and role styling; class `UiTheme`, `public static void Apply(Control root)`), `Themes\ChartTheme.cs` (`StyleChart`, `ShowChartTip`, `HideChartTip`), `Views\Shared\Components\` (`Pager`, `CustomerPicker`, `ChipGroup`, `FilterChips`, `TabStrip` as UserControls with designer files; `Stars`, `Timeline`, `BigNums`, `Veil`, `SlideIn`, nav painting as helpers), `Views\Shared\Base\IListHost.cs`, `Models\PickItem.cs`, `Models\Timeline.cs` (TimelineDot, TimelineEntry), `Models\Trend.cs`, `Models\BigNum.cs`.

- [ ] **Step 1:** Move each region to its file. `UiTheme.Apply` returns at once at design time. Every Component has a parameterless constructor and touches no `Session`, `ApiClient` or font file at design time.
- [ ] **Step 2:** Verify: no file in `Themes\` is over about 800 lines (`wc -l`); V-build. Commit.

### Task 3.4: Controllers and the shared rules (STR-01, STR-05, STR-10)

**Files:**
- Create: `Controllers\SessionController.cs`, `HomeController.cs`, `SyncController.cs`, `ManageUsersController.cs`, `ManageCustomersController.cs`, `LogCustomerInteractionController.cs`, `RecordCustomerTransactionController.cs`, `GeneratePdfReportController.cs`, `ViewBiDashboardController.cs`, `ManageRetentionActionsController.cs`, `ConfigureStoreSettingsController.cs`, `ManageItemAvailabilityController.cs`
- Create: `Models\Rules\FieldRules.cs`, `Models\InputException.cs`, `Models\Rows\*.cs` (the 18 nested row classes, named per screen, for example `CustomerListRow`)

**Interfaces:**
- Controllers are `public sealed class` with a parameterless constructor that does nothing, and `async Task<...>` methods. They own the API calls, the `Lookups` calls, the offline fallback, DTO-to-row mapping, and the role, plan and status rules (they call `Services\Features`). Views keep one field, for example `private readonly ManageCustomersController _controller = new ManageCustomersController();`.
- `FieldRules`: `static string MobileError(string input)`, `static string NormalizeMobile(string input)` (returns `09XXXXXXXXX` or null), `static string EmailError(string input)`, `static string FirstName(string fullName)`, `static string ReceiptTitle(string receiptNo, DateTime date)`. Each replaces both copies listed in STR-05.
- `InputException(string field, string message)` with `Field`. Controllers throw it for client rules; `ApiException` (existing, with `Field`) stays for API errors. `SidePanelBase.ShowError(Exception ex)` puts either under the control named by `Field`, else in the footer.
- Status transitions (`InteractionPanel.cs:127-148`, the nested `Next`) move to `LogCustomerInteractionController`.

- [ ] **Step 1:** One use case at a time, move the calls out of its views into its controller. After each use case: V-build and V-regress.
- [ ] **Step 2:** Verify: `grep -rlE "ApiClient\.|OfflineStore|Lookups\.[A-Za-z]+Async" Aperture/Views` returns nothing; each use-case folder has its controller; each STR-05 rule exists once. Commit per use case.

### Task 3.5: Designer completeness (DES-02, DES-03, DES-05, DES-06, DES-07, STR-17)

- [ ] DES-02: declare grid columns, pagers, filter chips and one nav button per feature in the `.Designer.cs` files (nav buttons hidden by plan at runtime). Only repeating rows stay in code: custom-field rows, sale lines, timeline entries, Home's queue rows. List them in `handoff.md`.
- [ ] DES-03: move `ListEditorMode` to `Views\Configure Store Settings\ListEditorMode.cs`.
- [ ] DES-06: the three nested lists subscribe to `AppEvents.Changed` in `OnLoad` behind a runtime check and unsubscribe on dispose; their constructors only call `InitializeComponent`.
- [ ] DES-07: the sidebar tiles are declared in the designer; `LayoutSidebar` only toggles `Visible`.
- [ ] STR-17: one `ToolTip` component in `ViewBiDashboardView.Designer.cs`, used for every tile and label.
- [ ] STR-09: `ViewBase.ShowError` writes to the inline `ErrorSink`. Verify: `grep -r MessageBox Aperture --include=*.cs` returns nothing.
- [ ] V-build, V-regress. Commit.

### Task 3.6: Strays, drafts and the API template (STR-07, STR-12, STR-13, STR-14, STR-15, STR-16)

- [ ] Delete `Aperture.api\Controllers\WeatherForecastController.cs`, `Aperture.api\WeatherForecast.cs`, `Aperture.domain\Class1.cs`, `Aperture.infrastructure\Class1.cs`; remove `AddControllers` (`Program.cs:84`) and `MapControllers` (`:105`). Verify: GET `/WeatherForecast` returns 404.
- [ ] STR-12: delete the unused DTOs and the diagnostics endpoint; give each platform route a UC note. Rewrite `Aperture.api.http` with current routes, `{{host}}` variables and password placeholders, then remove it from `.gitignore` and track it.
- [ ] STR-15: move `ROOT\03 Source Code\Core\` and `ROOT\03 Source Code\Models\` into `ROOT\03 Source Code\_archive\`. They sit outside the repo, so this is a plain move, not `git mv`.
- [ ] STR-16: ask the user about the .docx, `FIRST-LAB-RUNBOOK.md` and `publish\` (decision 7).
- [ ] STR-13 and STR-14: write the decisions in `handoff.md` (keep `System.Windows.Forms.Timer` in `Offline`, because its events must land on the UI thread; keep hand-written client DTOs, checked by the harnesses, since a shared netstandard project adds a fifth project for little gain).
- [ ] Commit.

### Task 3.7: Docs and the designer save check (D2, review focus 1)

- [ ] Rewrite the "three-file UI split" section of `handoff.md`: the blueprint is each view's `.Designer.cs` (expand the view in Solution Explorer; double-click the view to open the designer); the styling is `Themes\UiTheme.cs`, applied at runtime by `Tag` role; the Python scripts are retired. Ask before changing the UI Guide in `01 Documentation` (DES-01 and STR-02 name it).
- [ ] Designer save check: record each `.Designer.cs` hash, have the user open and save `ViewBiDashboardView`, `ManageCustomersView` and one view of their choice, and diff. Expected: no change, or only Visual Studio's own reordering, which gets committed as is.

### Task 3.8: Harnesses (STR-08)

- [ ] Update `using`s, class names and reflection strings in behtest, p13beh, p14beh, p15shot, r1beh, r3beh, r4shot, r5beh and clickbeh. Repoint p13beh and p14beh to `$(AppBin)`. Update `audit\scripts\extract_copy.py` to the new paths (phase 6 re-counts copy with it).
- [ ] Verify: V-harness passes for p15shot, r1beh, r3beh, r4shot, r5beh and clickbeh; V-regress is 18 of 19.

### Phase 3 close

- [ ] V-build Debug and Release; V-regress; the 5 live harnesses and clickbeh; the grep in task 3.4; the user opens the designers (Q1). Report the new tree, moved, renamed and deleted counts, the controllers, and what resisted. Commit, stop. The user reopens the solution.

---

## Phase 4: speed (D6)

Skills: `backend-design:performance-and-scaling`; `backend-design:review-migration` for task 4.6.

Before starting: V-time into `audit\baseline\phase-4-before\` (same day as the end of the phase).

### Task 4.1: Log every request (PERF-16)

**Files:** `Aperture.api\Diagnostics\RequestTimingMiddleware.cs`, `Aperture.api\Diagnostics\SqlCommandCounter.cs` (a `DbCommandInterceptor` that counts per request through `HttpContext.Items`), `Aperture.infrastructure\services\TenantDbContextFactory.cs:46-48` (add the interceptor and logger to the tenant options), `Program.cs`.

- [ ] One log line per request: `{method} {path} {status} {ms} ms {statements} stmts`. Pass `RequestAborted` to the EF calls of the heavy endpoints (bi, follow-ups, customers).
- [ ] Verify: `Measure-Api.ps1`'s "SQL stmts" column, fed from these lines, matches the audit's section 2 counts (39 for bi/summary, 11 for follow-ups). Update `Measure-Api.ps1` to read the new line. Commit.

### Task 4.2: Cache tenant resolution and settings (PERF-04, review focus 2)

**Files:** `TenantDatabaseResolver.cs:15-36`, `TenantDbContextFactory.cs:22`, `SettingsEndpoints.cs:25-27,69`, `Program.cs:26-27`.

- [ ] `IMemoryCache`, keys `tenantdb:{companyId}` and `settings:{companyId}`, 10 minutes; `PUT /settings` removes `settings:{companyId}`. No key without the company id.
- [ ] Verify: the log shows the `CompanyDatabases` query once per company per 10 minutes; customers page 1 ≤ 0.75 s; interleave 20 requests as `staff` (tenant A) and manager2 (tenant B): every answer has its own tenant's customer total. Commit.

### Task 4.3: bi/summary (PERF-01, PERF-07, STR-11 for this file)

**Files:** `BiEndpoints.cs:96,130-245,275-279`, `BiInsights.cs:45-209`; Create `Aperture.api\Services\BiService.cs`.

- [ ] Each KPI pair (both periods) in one conditional-count statement; `vw_CustomerRisk` read once per request, then segments, flagged, at-risk counts, sums, names, pending and lost value worked out in memory; reuse `resolved` and the first `pastLimit`. The endpoint handler calls `BiService`.
- [ ] Verify: V-numbers shows no difference; V-time median ≤ 3 s; the tenant SQL log shows the view read once. Commit.

### Task 4.4: One Home request and the follow-ups badge (PERF-02, PERF-05, PERF-13, PERF-14, PERF-12, PERF-20 for touched files, STR-11 for these files)

**Files:** Create `Aperture.api\Endpoints\Tenant\HomeEndpoints.cs`, `Aperture.api\Services\HomeService.cs`, `FollowUpService.cs`; Modify `FollowUpEndpoints.cs`, `SalesEndpoints.cs`; client `HomeController.cs`, `Views\Shared\HomeView.cs`, `MainShellForm.cs` (`_stale` at `:125,:286`).

- [ ] `GET /tenant/home` returns `HomeSummary { Numbers, Needs (8), TodaySales (8), Counts }` with today's definitions (UI-03 changes them in phase 6). Follow-up counts in one statement; `countsOnly` skips the pages; retention skipped on Basic. Sales totals as SUM and COUNT in one statement. Sale lines saved with one `SaveChanges` (PERF-12).
- [ ] Shell: counts refresh after saves (debounced 0.5 s) and on a 60 s timer, never on `Open`. Hidden views are marked stale instead of reloading; a sync raises one combined event.
- [ ] Verify: Home's request ≤ 2 s warm and ≤ 4 s cold; its numbers and counts equal the old 10 calls' answers (script compares both); `follow-ups?size=1` ≤ 0.7 s and `size=8` ≤ 1.5 s; opening a screen sends no follow-ups call (API log); a 2-line sale ≤ 1.5 s. Commit.

### Task 4.5: Offline refresh off Home's path (PERF-03, PERF-19)

**Files:** `Services\Offline\Offline.cs`, `OfflineStore.cs` (`_cacheAt` in SQLite); API `GET /tenant/customers/picks` (id, name, mobile, email, status; all rows, one call); `LogInteractionPanel` lists with `Task.WhenAll`.

- [ ] Verify: Home finishes with no offline request in flight (API log order); the refresh ≤ 2.5 s; r1beh passes with the network off. Commit.

### Task 4.6: Connections, N+1 loops, indexes, start-up, sign-in (PERF-06, PERF-09, PERF-10, PERF-11, PERF-15, PERF-17, PERF-18, PERF-21)

- [ ] PERF-06: warm one tenant connection after sign-in; `Min Pool Size=2` on the tenant connection string. PERF-09: one statement for the customer aggregates, the view row read with the customer, the pending action in the detail response, history paged in SQL. PERF-10: users and assignees in one join. PERF-11: one context per sync batch, cached lookup, saved ids returned. PERF-15: tenant migration `PerfIndexes` (CreatedAt on Inquiries, Complaints, Feedback, Customers; OutcomeAt on RetentionActions; Purchases (CustomerId, IsVoided) INCLUDE; CustomerName index after phase 6 bounds it, so that one lands in task 6.1), reviewed with `backend-design:review-migration`. PERF-17: one `UiTheme.Apply` per view; SQLite counts off the UI thread. PERF-18: one query decides whether seeding is needed. PERF-21: `ExecuteUpdateAsync` for `LastSignInAt`; user, company and roles in one query.
- [ ] Verify each done-when (users list 1 statement; 20-item sync ≤ 10 s; panel ≤ 1.5 s; API listening ≤ 2 s after start; sign-in ≤ 0.9 s; first Home burst after restart within about 1 s of warm). Commit per item group.

### Task 4.7: The store's date (Appendix E2)

**Files:** Create `Aperture.infrastructure\services\StoreClock.cs` (`Today`, `Now`, from `TimeZoneInfo` "Singapore Standard Time", UTC+08:00 with no daylight saving, the same offset as the Philippines); tenant migration `StoreDateInRiskView` changing `vw_CustomerRisk`'s `T` to `CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'Singapore Standard Time' AS date)`.

- [ ] Replace `DateTime.Today` and `DateTime.Now` in `Aperture.api` with `StoreClock` (needed anyway once the API runs on MonsterASP's clock).
- [ ] Verify: before 07:00 and after 07:00 Philippine time, `daysSinceLast` for one customer is the same; V-numbers names the as-of-today values as the only differences (if run before 07:00). Commit.

### Task 4.8: Client HTTP and hosting (PERF-08, Q4)

- [ ] `ApiClient` static constructor: `ServicePointManager.DefaultConnectionLimit = 16`, `Expect100Continue = false`, `UseNagleAlgorithm = false`; `HttpClientHandler` with gzip and deflate; timeout at least 100 s. API: `AddResponseCompression`. Independent client calls start together (`Task.WhenAll`).
- [ ] Hosting: write `docs\HOSTING.md` (publish profile for MonsterASP, the production configuration keys without values, how the key `Secrets:MasterKey` and the connection strings get there). Add `App.Release.config` with the hosted `ApiBaseUrl` and `<AppConfig Condition="'$(Configuration)'=='Release'">App.Release.config</AppConfig>` in `Aperture.csproj`. Publish only when the user says so; then the user runs the timing script against the hosted URL (logins against a hosted API are theirs).

### Phase 4 close

- [ ] V-time into `audit\baseline\phase-4-after\`; a before and after table in which each target is met or explained from the network floor (277 ms per round trip times the statements left); V-numbers with every difference named; V-regress. Report, commit, stop.

---

## Phase 5: theme (D3)

Skills: `design:design-system`.

### Task 5.1: Tokens and contrast (THEME-01, THEME-02, DASH-04)

**Files:** `Themes\Palette.cs`, `Tints.cs`, `Shades.cs`, `Tones.cs`, `Tokens.cs` (keep the lecture's Palette, Tints, Shades and Tones pattern), `Themes\UiTheme.cs` (focus ring), `Shared\BiChartKit.cs:130-133` (DASH-04 slice colors), heatmap % text.

| Token | New |
|---|---|
| Page | `#F2EFE9` (window and content background) |
| Surface | `#FBFAF7` (cards, inputs, dialogs, side panels, grid rows, sidebar replacing `SidebarLight`, top bar) |
| Muted | `#66625E` |
| Input border (new) | `#8A857F` (inputs, pickers, chip borders) |
| Amber text (new) | `#8A5A12` |
| Focus ring (new) | 2 px `#B07419` plus the `#FAEDD8` halo, every focusable control |
| Text, Amber, Selected, Tile, Line, status pills | unchanged; amber only on the one primary action, the active nav item, the selected chip, focus and the highlighted series |

- [ ] **Step 1:** Write `tools\checks\contrast.py` (WCAG ratio for each pair in D3's list). Run it on the new tokens. Expected: every pair at or above the D3 figures (text 17.5:1 on Surface, Muted 5.3:1 on Page, input border 3.2:1 on Page, amber text 5.2:1, focus ring 3.4:1, espresso on amber 8.5:1). Cards keep their Line edge.
- [ ] **Step 2:** Change the tokens; heatmap % on Good uses Text; doughnut slices get 3 or 4 theme hues plus one gray for Other, in size order.
- [ ] **Step 3:** Render Home, Customers, Dashboard and Retention at 100% (96 DPI window, `r4shot` pattern) and **stop for the user's "go"**.

### Task 5.2: Apply everywhere

- [ ] Every color from `Themes\Tokens`. Verify: `grep -rnE "#[0-9A-Fa-f]{6}|Color\.(White|Black)|SystemColors" Aperture --include=*.cs` outside `Themes\` returns nothing, or uses justified in the report.
- [ ] THEME-03: the logo PNG on the new Surface (no white box; re-export with transparency if needed). PDFs stay white (paper).
- [ ] DASH-04: `validate_palette.js` (from the `dataviz` skill) passes for the slice colors.
- [ ] Screenshots of every screen at 100% and 150% into `ui-check\revisions-2\phase-5\`: no pure-white surface (a pixel scan for `#FFFFFF` in each PNG, the logo area excepted).
- [ ] V-regress. Report, commit, stop.

---

## Phase 6: screens, copy and fields

Skills: `ui-design-review:ui-polish`, `design-skills:ux-writing`, `backend-design:review-migration`. Before starting: screenshots of every screen at 100% (before set) and copy counts per screen (`audit\scripts\extract_copy.py`).

### Task 6.1: Customer fields (DATA-02, DATA-03, FLD-04, DATA-08, PERF-15's CustomerName index, review focus 3)

- [ ] **Step 1:** Script `tools\checks\customer-data.sql` (counts only): null or empty mobiles, mobiles that don't normalize, duplicates after normalizing, duplicate codes, rows with an Address, per tenant. Back up every row the cleanup will change (`export_table_backup.py`). The user decides how to merge or fix duplicates before the unique keys (list by customer code, no other data printed).
- [ ] **Step 2:** Normalize stored mobiles to `09XXXXXXXXX` with a kept script.
- [ ] **Step 3:** Tenant migration `CustomerFields`: CustomerName nvarchar(200) NOT NULL, ContactNumber nvarchar(11) NOT NULL with a unique index, EmailAddress nvarchar(256), CustomerCode nvarchar(20) with a unique index, CustomerName index, drop Address. Reviewed, applied to A, B and C.
- [ ] **Step 4:** API: normalize on create, update and sync (old queued items too); search compares digits. Client: `FieldRules.NormalizeMobile`, display `0917 555 0142`, helper "09XX XXX XXXX". Number custom fields saved as invariant strings.
- [ ] Verify: 09175550142, 0917 555 0142 and +63 917 555 0142 find the same customer in Customers, At risk and the waitlist search; a duplicate mobile or code inserted with SQL fails; a queued pre-upgrade contact with `0917-555-0142` syncs.

### Task 6.2: Consent fields (FLD-02)

- [ ] Tenant migration `EmailConsent`: `EmailOptIn bit NOT NULL DEFAULT 0`, `EmailOptInAt datetime2 NULL`, `EmailOptInSource nvarchar(20) NULL` (Counter, Edit), `EmailOptInBy nvarchar(100) NULL`, `EmailOptOutAt datetime2 NULL`, `UnsubscribeToken uniqueidentifier NULL` (set on opt-in). Contact panel: "OK to send promos by email" checkbox, never pre-ticked, enabled only when Email is filled; consent date and source shown read-only. Offline payload carries it; absent means not given.
- [ ] Verify: a contact shows consent with date and source; a recipient query (used in phase 8) excludes no-consent and unsubscribed customers.

### Task 6.3: Field errors and API limits (FLD-03, SEC-03, SEC-04, FLD-10, UI-05, DATA-04, DATA-05)

- [ ] API returns field keys (`fieldValues.{id}`, `fieldType`, `username`, `newPassword`, ...); the client maps them under the control. Client pre-checks: custom text MaxLength 200, number parse; Lost minimum = Overdue + 0.1; Type chips locked when editing. Mirror the client limits in the API (SEC-03). New password ≠ current (SEC-04). Live duplicate notice in the short contact box (FLD-10). Sign-in errors under each field (UI-05). Sale date ≥ one year back, line amount ≤ ₱1,000,000 (DATA-04). `Complaint` priority defaults to Medium (DATA-05; migration if the database has a default).
- [ ] Verify each case: red text under its control, footer empty.

### Task 6.4: Record sale and users (SEC-01, FLD-08, FLD-06, DATA-06, SEC-02, SEC-05)

- [ ] Tenant migration `SaleFields`: `Purchases.SerialNo nvarchar(40) NULL`, `Purchases.VoidNote nvarchar(200) NULL`, `Purchases.ItemName nvarchar(200)`. Quantity 1 to 999 with `short.TryParse` and the error under Qty; an `Application.ThreadException` handler writes to the shell's error area (no dialog). Serial number field on product lines only; Sales search finds it. Void dialog: chips Wrong item, Wrong amount, Customer returned it, Duplicate entry, Other, plus the optional note.
- [ ] Usernames: accents folded in the suggestion (Niña Peña → nina.pena); the API checks Identity's allowed characters with key `username`. Deactivate and reactivate: Manager and Admin Client only (decision 11).
- [ ] Verify: 40000 on a service line shows a red error under Qty and no dialog; "Niña Peña" saves as nina.pena and typing peña shows the error under Username; Staff gets 403 on deactivate.

### Task 6.5: Interactions and reports (FLD-09, FLD-07, DATA-07, DATA-09, FLD-05)

- [ ] Tenant migration `ConvertedReceipt`: `Inquiries.ConvertedReceiptNo nvarchar(20) NULL`; Mark converted picks from the customer's receipts. Operational PDF gains inquiries by channel (lock unchanged, `tools\p14beh\p14_check.py` passes). The G3 suggestion uses the top complaint type. Back up and delete the "jhsagdiljas" feedback on tenant B. Sidebar box labelled "Search customers".
- [ ] Verify each done-when.

### Task 6.6: Copy and loading states (COPY-01 per decision 1, COPY-02, COPY-03, COPY-04, UI-01, UI-02, UI-04)

- [ ] Run `ui-design-review:ui-polish` screen by screen on the audit's UI findings and apply D4: titles of 2 to 4 words; Home titled with the day ("Today · Sat, Dec 6"), no greeting; labels as nouns; helper text only where the format isn't obvious, 8 words at most; placeholders as short examples; empty states as one line plus the fixing button; loading never shows empty-state text or default axes; errors in one line under the field.
- [ ] Graph cards: title, "What it shows" and "How to read it" (one short line each, R3), the chart, one insight line with the small "Insight" label; suggestions (at most 2, R3 wording with a number) only in the detail panel; the chart-type badge stays but quiet. KPI labels fit at 100% and 150% (shorter names: Active, Repeat rate, Inquiry conversion, Complaints resolved, Average rating, At risk, Retention success). Why column readable (wrap to two lines or cell ToolTip). Branch name from `Branches` in the session (sign-in response). No lab or task numbers on screen.
- [ ] Verify: copy counts per screen before and after (from `copy-inventory.csv` re-run); no row classed Filler or "Repeats the label"; before and after screenshots of every changed screen at 100%.

### Task 6.7: Month-to-date and demo data (UI-03, Q8)

- [ ] Home compares month-to-date with the same days of last month ("vs Nov 1–6"); Sales opens on "This month" with rows once the demo data reaches today. `tools\Seed-DemoUntil.ps1 -Until <yyyy-MM-dd>` adds tenant B sales and interactions from Nov 28 up to the given date, tagged `CreatedBy = 'demo-seed'`, and removes its own earlier rows first (re-runnable before the demo). Expected numbers change: named in V-numbers.
- [ ] Verify: on the run day Home compares Dec 1 to today with Nov 1 to the same day; behtest's "This month" check passes (19 of 19).

### Task 6.8: Tenant secrets and TLS (SEC-06, SEC-07)

- [ ] `Aperture.infrastructure\services\SecretProtector.cs` (`string Protect(string plain)`, `string Unprotect(string cipher)`, AES-256-GCM, key `Secrets:MasterKey`). Master migration `TenantCredentialsInMaster`: `CompanyDatabases.SqlUserId nvarchar(128) NULL`, `SqlPasswordEnc nvarchar(512) NULL`. `TenantDbContextFactory` reads and decrypts (through the task 4.2 cache).
- [ ] `tools\Move-SecretsToUserSecrets.ps1`, **run by the user**: creates the 32-byte key, copies the master connection string, the tool connection strings, `Jwt:Key` and `Reports:OwnerPassword` into `dotnet user-secrets` for `Aperture.api`, runs the one-time `dotnet run --project Aperture.api -- protect-tenant-credentials` that writes the encrypted tenant passwords to master, and blanks those values in `appsettings.json`. Prints names only. `Invoke-AppSql.ps1` and `Update-AllDatabases.ps1` read connection strings from `dotnet user-secrets list` when `appsettings.json` has none.
- [ ] SEC-07: try `TrustServerCertificate=False` against MonsterASP; keep True with the reason written in `handoff.md` if the certificate doesn't validate.
- [ ] Verify: a scan of `appsettings.json` finds no password; the API serves tenants A, B and C; `Invoke-AppSql.ps1` and `Update-AllDatabases.ps1` still work.

### Phase 6 close

- [ ] V-build, V-regress, V-numbers (named differences: demo data, any KPI copy), every finding's done-when, copy counts, screenshots. Report, commit, stop.

---

## Phase 7: dashboard drill-down (D5)

Skills: `dataviz`.

### Task 7.1: KPI tiles open their lists (DASH-02)

**Files:** `ViewBiDashboardView` and its designer (tiles), `ViewBiDashboardController`, the receiving views and controllers; API list filters.

| Tile | Opens | New list parameters |
|---|---|---|
| Active customers | Customers | `segment=New,Active` |
| Repeat customer rate | Customers | `repeatFrom`, `repeatTo` (decision 10) |
| Inquiry conversion | Interactions › Inquiries | `status=Converted`, `from`, `to` (created) |
| Complaint resolution | Interactions › Complaints | `from`, `to`, `sort=openFirst` |
| Average rating | Interactions › Feedback | `from`, `to`, `sort=ratingAsc` |
| At-risk customers | Retention › At risk | (tab only) |
| Retention success | Retention › Actions | `outcomeFrom`, `outcomeTo` |

- [ ] The whole tile is the target: hand cursor, 1 px amber border on hover, focusable, Enter or Space opens it, ToolTip "View records". Each view gets `Open(<UseCase>Filter filter)` from its controller.
- [ ] Add 7 checks to `clickbeh` (posted click on each tile, and Enter on a focused tile). Expected first run: FAIL; after the change: each list's count equals the tile's number.

### Task 7.2: KPI definitions (DASH-03)

- [ ] Repeat customer rate per decision 10; Retention success counted per period; a previous base under 30 shows "n = <base>" and no arrow. V-numbers: these two KPIs are the named differences.

### Task 7.3: Graph cards and marks (DASH-05, DASH-06, DASH-07, UI-06, partial month)

- [ ] "View records" in each card footer opens the detail panel for the whole graph. Graph 6: a dot opens the customer, a band label opens the band's list. Hit areas: the doughnut by angle across the whole ring, the line by the nearest point within about 12 px, so at least 30% of each plot hits a part. The hand cursor only over something clickable.
- [ ] Heatmap: 4 headers drawn as plot text above the first row, rectangles with a transparent stroke. Doughnut total beside the ring; band labels in the right margin; legends above the plot. Month axes as "Dec 2025". The partial current month marked on graphs 1 and 5.
- [ ] Add to `clickbeh`: a posted click on 2 marks per graph and on each footer link, at 100% and 150%. Count pairs: for the 7 tiles and 2 marks per graph, the opened list's total equals the number on screen; write them to `ui-check\revisions-2\phase-7\count-pairs.txt`.
- [ ] Verify: r3beh and r5beh pass; nothing overlaps at 100% or 150% (screenshots); the palette check passes. Report, commit, stop.

---

## Phase 8: retention emails (D7)

Skills: `backend-design:design` (8a), `zizi-skills:integrations` (8b), `backend-design:security-discipline` before the report.

### 8a: Design (stop for "go")

- [ ] Write `docs\RETENTION-EMAIL-DESIGN.md` with `backend-design:design`: data (`EmailTemplates`, `EmailSends`, the per-tenant Gmail token encrypted with `SecretProtector`, tenant settings `PromoCooldownDays` default 30 and `PromoDailyCap`), endpoints (connect, disconnect, status, templates, preview, send, `GET /unsubscribe?t=…`), the OAuth flow (Desktop app client, loopback `http://127.0.0.1:<port>` with PKCE, scope `gmail.send` only, the client catches the code and the API exchanges it with the secret from its user secrets), screens (At risk selection with reasons for disabled rows, template, preview per customer, justification of 15+ characters and Based on, Send), safety (below), and tests (the D7 done-when list). Show it to the user and stop.

### 8b: Build (tasks fixed by D7; details from the approved design)

- [ ] **8.1** Tenant migration `RetentionEmail` (templates, sends, token, settings) on A, B and C; the "Email offer" action type found by a fixed code.
- [ ] **8.2** Gmail connection in Store settings (RET-02, Admin Client): Connect, Disconnect, "Expired · Reconnect" on `invalid_grant`; the token and the secret never on a laptop or in a log.
- [ ] **8.3** Send step in Retention › At risk (RET-01, RET-04) (Manager and Admin Client, Standard and Premium, online only): one retention action with the L2-R4 fields plus one `EmailSends` row per customer; retry updates the failed row; Send disabled while sending; cooldown and daily cap enforced in the API; today's count and last connection shown.
- [ ] **8.4** Recipient router (RET-03, review focus 4): `string Route(string customerEmail, out string subjectPrefix)`. Test mode on by default; the allow-list is the signed-in user plus the test recipients from user secrets; any other address goes to the signed-in user with the real recipient named in the subject. Every send path calls it. A check script exercises a non-allow-listed address, an empty allow-list and a retry.
- [ ] **8.5** Unsubscribe: a visible link in every email, `GET /unsubscribe?t=…` sets `EmailOptOutAt`; shown working on the laptop with a localhost API.
- [ ] **8.6** `docs\GMAIL-SETUP.md` from Appendix G (project, Gmail API, consent screen External and Testing with test users, Desktop app client, `dotnet user-secrets set` commands with placeholders, links to Google's pages). The user does the console steps and sets the secrets.
- [ ] **8.7** Defense notes in `handoff.md`: one logged offer per at-risk customer inside UC-07, not a campaign tool (`DESIGN-JUSTIFICATION.md` §2.2). Ask before editing `01 Documentation`.
- [ ] Verify (test mode, tenant B): a send to 2 at-risk customers creates 2 actions and 2 `EmailSends` rows with Gmail message IDs, reaching only allow-listed addresses; a second send within the cooldown is refused with the reason; the unsubscribe link sets `EmailOptOutAt` and the customer can't be selected again; connect and disconnect work and the token isn't readable in the database; Shutter Corner (Basic) sees no send option and the API answers 403; V-regress. Report, commit, stop.

---

## Phase 9: regression, screenshots and docs

Skills: `my-voice` for the defense notes.

- [ ] Full regression, every harness, all count pairs; the Lab 2 acceptance checklist (`LAB-REQUIREMENTS.md` §4.5) on tenant B, item by item.
- [ ] Screenshots of every screen at 100% (96 DPI window) and 150% in `ui-check\revisions-2\`.
- [ ] `handoff.md`: the new layout; where the designer blueprint and the theme live; what changed for speed, with numbers; defense notes for "Why MVC folders by use case?", "Where does each KPI's number come from?" and "How does an email offer stay safe and legal?" in the student's voice. Report, commit, stop.

---

## Won't do, and why

| Item | Reason |
|---|---|
| Branch fields: home branch on the contact, branch on users and reports, the dashboard branch filter (field matrix "Add" rows) | Final Lab work (prompt section 1, `LAB-REQUIREMENTS.md` §4.7). The `BranchId` rules stay as they are. |
| Folders and controllers for UC-08, UC-09, UC-10 | Final Lab (D1). |
| Converting the API to controllers | Q5 answer. |
| STR-11 for endpoint files no phase changes (Stock, StoreList, Retention, Risk, Report, User, Auth, Foundation, Interaction, Customer outside tasks 2.3 and 6.x) | Minor and M; the prompt leaves M Minors outside files already changing. Listed in each report. |
| PERF-20 for endpoints no task touches | Same rule. |
| STR-14 shared contracts project | Decision recorded instead (task 3.6). |
| Moving `ui-check\` and `audit\` out of `APP` | The prompt keeps them tracked as defense evidence (decision 7). |
| Publishing the API without the user's word | D6 point 8. |
| One-click List-Unsubscribe (RFC 8058) | Google requires it above 5,000 emails a day; the daily cap is far below. The visible link and the opt-out endpoint stay. |
| DES-05's last resort (plots added in code) | Only if the designer can't show the 6 FormsPlot controls. |

## Finding coverage

| Phase | Findings |
|---|---|
| 2 | DASH-01, FLD-01, DATA-01 |
| 3 | STR-01, STR-02, STR-03, STR-04, STR-05, STR-06, STR-07, STR-08, STR-09, STR-10, STR-12, STR-13, STR-14 (decision), STR-15, STR-16 (part), STR-17, DES-01, DES-02, DES-03, DES-04, DES-05, DES-06, DES-07 |
| 4 | PERF-01, PERF-02, PERF-03, PERF-04, PERF-05, PERF-06, PERF-07, PERF-08, PERF-09, PERF-10, PERF-11, PERF-12, PERF-13, PERF-14, PERF-15, PERF-16, PERF-17, PERF-18, PERF-19, PERF-20 (part), PERF-21, STR-11 (part) |
| 5 | THEME-01, THEME-02, THEME-03, DASH-04 |
| 6 | FLD-02, FLD-03, FLD-04, FLD-05, FLD-06, FLD-07, FLD-08, FLD-09, FLD-10, DATA-02, DATA-03, DATA-04, DATA-05, DATA-06, DATA-07, DATA-08, DATA-09, SEC-01, SEC-02, SEC-03, SEC-04, SEC-05, SEC-06, SEC-07, UI-01, UI-02, UI-03, UI-04, UI-05, COPY-01, COPY-02, COPY-03, COPY-04 |
| 7 | DASH-02, DASH-03, DASH-05, DASH-06, DASH-07, UI-06 |
| 8 | RET-01, RET-02, RET-03, RET-04 |

All 95 findings appear once: 4 Blockers, 40 Majors, 51 Minors.
