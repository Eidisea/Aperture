# Aperture CRM: Master Revision Prompt

**Run this after the audit.** The audit is done: `audit\AUDIT-REPORT.md` (95 findings: 4 Blocker, 40 Major, 51 Minor). Decide its open questions (section 5 of the report). Then open a new Claude Code session in `C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code` and send:

```
Read "Aperture CRM\prompts\02-revision-prompt.md" and follow it.
My answers to the audit's open questions: <your answers, or "use your recommendations">
```

Two short names used below:
- `ROOT` = `C:\Users\User\Desktop\IT13 Visual Programming`
- `APP` = `ROOT\03 Source Code\Aperture CRM`

This prompt changes many files. Phase 0 makes a git baseline first, so every phase can be undone.

---

## 1. Your job

Make the revisions the audit found, one phase at a time.

Inputs:
- `APP\audit\AUDIT-REPORT.md`: the revision queue (section 3, with a done-when check for every finding) and the open questions (section 5). Behind it: `APP\audit\notes\`, `path-table.csv`, `field-matrix.csv`, `copy-inventory.csv` and `timings\`. If the report is missing, stop and say so.
- The user's answers to the open questions, in the message that started you. "Use your recommendations" means the audit's recommended answers.
- The decisions in section 3 of this prompt. They already take the audit's evidence into account.
- The documents listed in section 2 of `APP\prompts\01-audit-prompt.md`.

Do every Blocker and Major. Do the Minors the audit's queue puts in a phase when they're small (S); leave M and L Minors unless they sit in a file you're already changing, and list what you skipped.

If the audit's evidence contradicts a decision here, follow the evidence and say so in the plan. If anything contradicts a prof requirement, the requirement wins.

Out of scope: the Final Lab features (Branches, Companies, the Platform dashboard). Don't build them, but don't make them harder to build.

## 2. Rules for every phase

- **One phase at a time.** Finish, report (section 6), commit, then stop until the user says "go".
- **Work in this folder**, not a git worktree: the user runs it from Visual Studio.
- **Build** all four projects with 0 errors and no new warnings. Build the client to a scratchpad folder with `/p:OutDir=`, because the user may be running it from Visual Studio, which locks `Aperture\bin\Debug\net472`. Never stop their app.
- **Regression** (`APP\tools\behtest`) at the end of every phase. The audit's baseline is 18 of 19 (`audit\baseline\regression-behtest.txt`); the one failure is the calendar-dependent "This month" check. Any other failure blocks the phase.
- **Harnesses** in `APP\tools\` compile against client namespaces and reflect on private members (STR-08; 3 are already broken). When you rename or move a class, update every harness that uses it in the same phase. The "harnesses or scripts that break" column of `path-table.csv` lists them.
- **Real clicks, not reflection.** The R3 and R5 harnesses call `plot_MouseClick` by reflection, so they passed while real clicks were broken (DASH-01). Every click check you add posts a real click to the control's window handle (`WM_LBUTTONDOWN` and `WM_LBUTTONUP`).
- **Keep these working** (prof requirements and earlier decisions):
  - exactly 6 graphs, 6 different chart types, each titled with its question
  - R3's hover cards, click-through to the source records, and rule-based insights
  - the 7 KPIs and the at-risk settings
  - locked PDFs, plan gating (`Features.cs` and the API's own checks), `BranchId` rules
  - offline mode and sync (R1)
  - CRM, not ERP: no supplier, `UnitPrice` or `ReorderLevel` on any screen or report
  - no message boxes; side panels for records and `ViewBase` for lists
- **Numbers don't change by accident.** After any API change, compare `GET /bi/summary` for tenant B, last 12 months, with `APP\audit\timings\bi-summary-baseline.json` for the same dates. Only intended differences are allowed, and you name each one.
- **Secrets:** never print or commit values from `appsettings*.json`. Google's client ID and secret, the sending account and the test allow-list go into `dotnet user-secrets`, and the user types them, not you. Never ask for secrets or passwords in chat.
- **Logins:** only the demo users (your scripts read their passwords from `Aperture.api\appsettings.Development.json` under `SeedUsers` and never print them), and only against an API on localhost. For a hosted API, give the user the command to run the timing script themselves.
- **Tenant data:** schema and data changes go through migrations or scripts kept in the repo, applied to tenants A, B and C with `APP\tools\Update-AllDatabases.ps1`. Back up rows before you drop or rewrite them (`APP\tools\export_cleanup_backup.py` shows the pattern).
- **UI copy:** short labels, no filler, no greetings, no decorative symbols (D4).
- **Skills:** load the ones listed for a phase when that phase starts (section 4). Load `anthropic-skills:computer-use` only if you must click through the running app yourself.

## 3. Decisions already made

### D1. MVC folders, named by use case

Follow `audit\path-table.csv` row by row (127 client files). The target tree:

```
Aperture\
  Controllers\     one per use case (ManageCustomersController.cs, ...), plus SessionController (sign-in, password)
                   and HomeController (Home, Follow-ups). They own the API calls and the offline fallback.
  Models\          DTOs and view models (moved from Core\Api\*Dtos.cs)
  Services\        ApiClient, the offline store and sync, Session, Features, AppEvents, Lookups
  Themes\          Palette, Tints, Shades, Tones, Tokens, Icons, UiTheme.cs (styling by Tag role), ChartTheme.cs
  Views\
    Manage Users\                  ManageUsersView                 (was UsersView, UC-01)
    Manage Customers\              ManageCustomersView             (was CustomersView, UC-02)
    Log Customer Interaction\      LogCustomerInteractionView      (was InteractionsView, UC-03)
    Record Customer Transaction\   RecordCustomerTransactionView   (was SalesView, UC-04)
    Generate PDF Report\           GeneratePdfReportView           (was ReportsView, UC-05)
    View BI Dashboard\             ViewBiDashboardView             (was DashboardView, UC-06)
    Manage Retention Actions\      ManageRetentionActionsView      (was RetentionView, UC-07)
    Configure Store Settings\      ConfigureStoreSettingsView      (was StoreSettingsView, UC-11)
    Manage Item Availability\      ManageItemAvailabilityView      (was StockView, UC-12)
    Shared\                        LoginForm, MainShellForm, HomeView, FollowUpsView, PlatformPlaceholderView,
                                   Base\, Dialogs\, Components\, Debug\
  Assets\  Fonts\  Properties\
```

- Folder names are the use case names from the diagram. The main view in each folder is named after its use case. Panels and dialogs keep their clear names and live with the use case that opens them.
- Namespaces follow Visual Studio's default for the folder (`Aperture_CRM.Views.Manage_Customers`), so a file the student adds later in Visual Studio lands in the right namespace.
- Views keep events and drawing only. Validation, role, plan and status rules move into the controllers or one shared rules class, written once (STR-05).
- UC-08, UC-09 and UC-10 get folders when the Final Lab builds them.
- Delete the strays and template leftovers (STR-07), including the API's `AddControllers` and `MapControllers` calls that only serve `WeatherForecastController`. Move the October drafts outside the solution (`ROOT\03 Source Code\Core\`, `ROOT\03 Source Code\Models\`) to `ROOT\03 Source Code\_archive\`. Ask before deleting anything outside `APP`.
- API: keep the minimal APIs (open question 5).

### D2. The designer file is the blueprint

- Each `.Designer.cs` becomes the source of truth again, edited in the Visual Studio designer by drag and drop. Retire `APP\tools\designer\*.py` in the same change as the folder move (DES-01, DES-04): move them to `APP\tools\_retired\designer\` with a one-line README saying why.
- Declare every fixed control in its `.Designer.cs`: grid columns, pagers, filter chips, the nav (DES-02). Only repeating rows stay in code, and those come from a control in `Views\Shared\Components\` with its own designer file. List the exceptions.
- Styling stays out of the designer: roles in `Tag`, applied at runtime by `Themes\UiTheme.Apply(root)` (today's `UiKit.Apply`). This is the file that dresses the blueprint. Don't let it run at design time, or the designer saves the styled values into `InitializeComponent`.
- Split `UiKit.cs` by job (STR-06): `Themes\UiTheme.cs`, `Themes\ChartTheme.cs` (StyleChart and the chart hover card), `Views\Shared\Components\` (pager, chips, pickers, tab strip as Toolbox controls) and `Services\` for anything that isn't UI. Move its 6 data types out. No file in `Themes\` over about 800 lines.
- Custom controls need a parameterless constructor and must not touch `Session`, `ApiClient` or font files at design time.
- `ListEditor`: move its enum to its own file so the designer opens it (DES-03).
- `ViewBase.ShowError` uses `MessageBox` (STR-09): route errors to the inline error sink that already exists.
- Rewrite the "three-file UI split" section of `APP\handoff.md`: where the blueprint is (expand a view in Solution Explorer to see its `.Designer.cs`; double-click the view to open the designer), where the styling is, and that the Python scripts are retired.

### D3. Off-white theme, brand colors as accents

The audit's measured values (open question 7), with one change: the input border is a little darker so it also passes on the page. Change them in `Themes\Palette.cs`, keeping the lecture's Palette, Tints, Shades and Tones pattern.

| Token | Today | New | Where |
|---|---|---|---|
| Page | `#FAFAF9` | `#F2EFE9` | the window and content background behind cards |
| Surface | `#FFFFFF` | `#FBFAF7` | cards, inputs, dialogs, side panels, grid rows, the sidebar (replacing `SidebarLight`) and the top bar |
| Muted | `#767270` | `#66625E` | secondary text, column headers |
| Input border (new) | Line `#D1D0CF` | `#8A857F` | input, picker and chip borders. The audit's `#8F8A84` drops to 2.98:1 where an input sits on Page. |
| Amber text (new) | none | `#8A5A12` | amber-colored text or links. Amber itself is never a text color (2.1:1). |
| Focus ring (new) | amber-soft halo only | 2 px `#B07419` plus the `#FAEDD8` halo | every focusable control |
| Text, Amber, Selected, Tile, Line, status pills | keep | keep | amber only on the one primary action per screen (espresso text on it), the active nav item, the selected chip, focus and the highlighted chart series |

- Checked when this prompt was updated (WCAG): text 17.5:1 on Surface and 15.9:1 on Page; Muted 5.3:1 on Page, 5.8:1 on Surface, 4.9:1 on Tile, 5.6:1 on Selected; input border 3.5:1 on Surface and 3.2:1 on Page; amber text 5.2:1 on Page; focus ring 3.4:1 on Page; espresso on amber 8.5:1. Cards stand off the page at only 1.10:1, so keep their Line edge.
- Also fix the other failing pair in THEME-02 (the heatmap's % on Good, 4.07:1) and the doughnut palette (DASH-04), and check the logo PNG on the new surface (THEME-03).
- Every color comes from `Themes\Tokens`. A grep for hex values, `Color.White`, `Color.Black` and `SystemColors` outside `Themes\` returns nothing, or only uses you justify in the report.
- Before applying it everywhere, render Home, Customers, Dashboard and Retention with the new tokens at 100% and show the user. Continue on "go".

### D4. Copy

- Screen title: 2 to 4 words. A subtitle only when it carries information the screen shows nowhere else (the dashboard's period, for example).
- Home: no greeting. Title it with the day ("Today · Sat, Dec 6").
- Field labels are nouns. Helper text only when the format isn't obvious, 8 words at most ("09XX XXX XXXX"). Placeholders show a short example, not a sentence.
- Empty state: one line saying what's missing, and the button that fixes it. A loading state never shows empty-state text or default axes (UI-01).
- Error: what's wrong and how to fix it, in one line, under its own field (FLD-03).
- Graph card: the question title, the chart and one insight line, at most 25 visible words (COPY-01). "What it shows" and "How to read it" move behind an info icon (hover card) and into the detail panel's header; they still exist (R3). Keep the chart-type badge (`tools\r5beh` checks it), but make it quiet.
- Suggestions: only in the detail panel, 2 at most, each starting with a verb and a number ("Call the 4 customers who rated 2 or below").
- Symbols stay only where they carry data: ▲ and ▼ next to a change, with its sign and color.
- Remove filler and repeated labels (COPY-02) and lab or task numbers (COPY-04). The audit's copy inventory is the checklist: report the count per screen before and after.

### D5. Drill-down from KPIs and graphs

- **Fix the broken click first (DASH-01).** `FormsPlot` gets clicks on its child `SKControl`. `FormsPlotBase` forwards MouseDown, MouseUp and MouseMove from it, but not MouseClick, so `plot_MouseClick` never runs. Subscribe on `plotN.Controls[0]` (MouseClick and MouseLeave), or use MouseUp with a small move tolerance. Prove it with a posted click on the `SKControl` handle.
- **KPI tiles** open their list with the filter in the audit's Appendix E3:

  | Tile | Opens |
  |---|---|
  | Active customers | Customers, Segment New and Active |
  | Repeat customer rate | Customers with a receipt in the period and an earlier one |
  | Inquiry conversion | Interactions: Inquiries, status Converted, created in the period |
  | Complaint resolution | Interactions: Complaints created in the period, open first |
  | Average rating | Interactions: Feedback in the period, lowest first |
  | At-risk customers | Retention › At risk |
  | Retention success | Retention › Actions with an outcome in the period |

  The list's count matches the tile. The whole tile is the target, not just the panel behind its labels: hand cursor, a 1 px amber border on hover, focusable, Enter or Space opens it, and the tooltip says "View records" (DASH-02).
- **KPI definitions (DASH-03):** compute Repeat customer rate and Retention success per period. A change on a small base shows its n, or no arrow.
- **Graph cards:** "View records" in each card footer opens the detail panel for the whole graph. Clicking a mark opens that mark; on graph 6, a dot opens the customer and a band label opens the band's list. At least 30% of each plot area hits a part (DASH-06). The hand cursor shows only over something clickable.
- Also in this phase: heatmap headers and outlines (DASH-05), label overlaps (DASH-07), and the partial current month marked on graphs 1 and 5.
- **Count pairs:** for all 7 tiles, and for 2 marks of each graph, the total of the list or panel that opens equals the number on screen. Report them.

### D6. Speed

Targets are the audit's PERF done-when checks, measured with `APP\audit\timings\Measure-Api.ps1`:
- `bi/summary` 3 s or less (median) on the laptop setup, with its JSON identical to the baseline (PERF-01)
- Home's requests 2 s or less warm and 4 s or less cold (PERF-02); customers page 1 in 0.75 s or less (PERF-04); follow-ups 0.7 s or less at size 1 and 1.5 s or less at size 8 (PERF-05); the customer panel 1.5 s or less (PERF-09); sign-in 0.9 s or less (PERF-21)
- once the API is hosted next to the database (PERF-08): `bi/summary` and Home 1.5 s or less each, from the client

Order of work:
1. Log one line per API request: path, status, milliseconds and statement count (PERF-16).
2. Cache the tenant database info and the settings per company for a few minutes (PERF-04). Key the cache by company, so no tenant ever gets another tenant's data.
3. `bi/summary`: both periods in one statement per table, `vw_CustomerRisk` read once, insights built from data already loaded (PERF-01, PERF-07).
4. One `GET /tenant/home` for Home's numbers and queue (PERF-02). Refresh the follow-ups badge on a timer and after saves, not on every navigation (PERF-05).
5. Start the offline cache refresh after Home has drawn, and fetch only what offline mode shows (PERF-03).
6. Warm one SQL connection at start-up (PERF-06). Fix the N+1 loops (PERF-10, PERF-11).
7. Client: raise `ServicePointManager.DefaultConnectionLimit` and the timeouts (PERF-08). The .NET Framework default lets only 2 requests to one host run at once. Start independent calls together.
8. Hosting (open question 4). If yes, the user publishes the API to MonsterASP next to the database: prepare the steps, and publish only if the user tells you to. Add a Release setting of the client that points at the hosted URL for the demo.

Also check why the "as of today" values changed between runs on the same day (audit Appendix E2): the segment rules may compare times instead of dates.

Re-run `Measure-Api.ps1`. Report a before and after table, and the `bi-summary` comparison.

### D7. Retention emails through the Gmail API

Design first with `backend-design:design`, show the design to the user, and wait for "go" before writing code. These decisions are fixed (the audit's RET findings and Appendix G):

**Where it lives (UC-07).** In Retention › At risk, the manager selects customers. Only customers with consent, a valid email, no unsubscribe and no Pending action can be selected; the others show why. Then: pick a template → see a preview per customer → write the justification (15+ characters, the existing rule) and Based on → Send. Each email creates one retention action of type "Email offer" (find the type by a fixed code, not its display name) with the L2-R4 fields (`RiskReasons` copied, `InsightSource`, `Justification`, `AssignedTo`), plus one `EmailSends` row. A repeat send within the cooldown is refused.

**The Gmail connection.** OAuth client of type **Desktop app**, loopback redirect `http://127.0.0.1:<port>` with PKCE, scope `https://www.googleapis.com/auth/gmail.send` only. The Admin Client clicks "Connect Gmail" in Store settings. The WinForms client opens the system browser and catches the code on the loopback port, then sends the code, the PKCE verifier and the redirect URI to the API. The API exchanges them using the client secret from its user secrets, and stores the refresh token encrypted per tenant. "Disconnect" deletes it. The API sends the email. The token and the client secret never sit on a laptop or in a log.

**Data** (tenant migrations on A, B and C):
- the consent fields on `Customer` from FLD-02: consent, consent date, consent source, unsubscribe date (`EmailOptOutAt`) and unsubscribe token. These are added in phase 6, with the other field changes.
- `EmailTemplates`: a store list in Store settings (name, subject, body with `{FirstName}`, `{StoreName}`, `{LastCategory}`, `{VoucherCode}`, `{ValidUntil}`)
- `EmailSends`: customer, action, to, subject, body as sent, Gmail message ID, status, error, sent at, sent by; one row per action
- the encrypted Gmail token, one per tenant

**Safety:**
- Test mode is on by default (RET-03). Mail goes only to the allow-list: the signed-in user's address and the named test recipients, from user secrets. Any other recipient's email goes to the signed-in user instead, with the real recipient named in the subject. No email ever leaves for a customer's address in test mode. (All 260 seeded customers use `example.com`, audit H4.)
- No double sends: one `EmailSends` row per action, a retry updates the failed row, and the Send button is disabled while sending.
- Cooldown: no offer to the same customer within `PromoCooldownDays` (a tenant setting, default 30).
- Daily cap: a tenant setting below Gmail's limit of about 500 a day for a personal account. Show today's count and when the store last connected (RET-04).
- Every email has a visible unsubscribe link to `GET /unsubscribe?t=…`, which sets `EmailOptOutAt` (RA 10173, IRR Sec. 34; Gmail's sender guidelines). The link only opens for a recipient if the API is hosted (open question 4). With a localhost API, show it working on the laptop.
- Online only (like other retention actions in R1). Standard and Premium only. Manager and Admin Client only.
- When Google answers `invalid_grant` (refresh tokens of apps in Testing expire after 7 days), mark the connection "Expired · Reconnect" and stop sending. Reconnect right before the demo.

**The user's part.** Write `APP\docs\GMAIL-SETUP.md` from the audit's Appendix G: create the project, enable the Gmail API, set up the OAuth consent screen (External, Testing, with test users), create the Desktop app client, and run the `dotnet user-secrets set` commands (with placeholders). Link Google's pages. The user creates the credentials, sets the secrets, picks the sending account and the test recipients (open question 2), and goes through Google's consent screen; you never handle them.

**Defense framing.** `DESIGN-JUSTIFICATION.md` §2.2 excluded email campaigns. Present this as one logged offer per at-risk customer inside UC-07, not a campaign tool. Put that in the handoff's defense notes, and ask before editing anything in `ROOT\01 Documentation`.

**Done when (test mode, tenant B):**
- a send to 2 at-risk customers creates 2 retention actions and 2 `EmailSends` rows with Gmail message IDs, and the mail reaches only allow-listed addresses
- a second send within the cooldown is refused, with the reason
- the unsubscribe link sets `EmailOptOutAt`, and that customer can't be selected again
- a store connects and disconnects Gmail, and the token can't be read from the database in plain text
- Shutter Corner (Basic) sees no send option, and the API refuses it (403)
- the regression passes

## 4. Skills by phase

| Phase | Load |
|---|---|
| 0 Safety and baseline | `superpowers:verification-before-completion` |
| 1 Plan | `superpowers:writing-plans` |
| 2 to 9 | `superpowers:executing-plans` once at the start of phase 2; `superpowers:verification-before-completion` before every report |
| 2 Quick Blockers | `backend-design:review-migration` (the `Suppliers` drop) |
| 4 Speed | `backend-design:performance-and-scaling`; `backend-design:review-migration` for the index migration |
| 5 Theme | `design:design-system` |
| 6 Screens, copy and fields | `ui-design-review:ui-polish`, `design-skills:ux-writing`, `backend-design:review-migration` |
| 7 Drill-down | `dataviz` |
| 8 Retention emails | `backend-design:design` (8a); `zizi-skills:integrations` (8b); `backend-design:security-discipline` before the report |
| 9 Wrap-up | `my-voice` for the defense notes the student will read aloud |

## 5. Phases

### Phase 0: Safety and baseline (no product changes)
1. `git init` in `APP`. `.gitignore`: `bin/`, `obj/`, `.vs/`, `publish/`, `*.user`, `tools/client/`, `tools/clientbuild/`, `Aperture.api/appsettings.json` and `Aperture.api/appsettings.Development.json` (they hold passwords). Add `Aperture.api/appsettings.example.json` with the same keys and placeholder values. `ui-check\` (about 23 MB) and `audit\` stay tracked as defense evidence.
2. Before the first commit, check that `git status` lists no file containing a password or key. Commit: "Baseline before revisions".
3. Build, run the regression and run `Measure-Api.ps1`. Save the output in `APP\audit\baseline\revision-start\`, so later phases compare with today's state.
4. Report: the commit hash, the build result, the regression count, the timings.

### Phase 1: Plan
With `superpowers:writing-plans`, turn the audit's revision queue, the user's answers and D1 to D7 into `APP\audit\REVISION-PLAN.md`: tasks per phase with files, steps and the audit's done-when checks, and anything you won't do, with the reason. Stop for "go".

### Phase 2: The three quick Blockers
The audit asks for these first; each takes under an hour.
- **DASH-01:** real graph clicks (D5, first point), with a posted-click check.
- **FLD-01:** "+ Add contact" on tenant B. Send `null` for the field values, or treat an empty map as "not given" on create. Offline copies hit the same check at sync, so test both.
- **DATA-01:** if the answer to open question 3 is yes, drop `Suppliers` with a tenant migration on A, B and C. Back up its rows first (one per tenant).
- Done when: each finding's done-when in the audit's section 3 passes.

### Phase 3: Structure and designer (D1, D2; the STR and DES findings)
- Ask the user to close the solution in Visual Studio first, and to reopen it after this phase.
- Move files with `git mv`, following `path-table.csv`. Rename the main views. Update namespaces, `using`s, `MainShellForm`'s nav items, the `Forms\Debug` exclusion in `Aperture.csproj`, and the paths in `Aperture.csproj.user`. Keep each `.Designer.cs` next to its view, with the same class name.
- Add the controllers, then move the API calls, the `Lookups` calls and the offline fallback out of the views.
- Split `UiKit.cs`, retire the generators, delete the strays, and update the harnesses (D2).
- Done when: Debug and Release builds pass; regression at baseline; the 5 live harnesses (p15shot, r1beh, r3beh, r4shot, r5beh) pass against the new exe; a grep finds no `ApiClient.`, `OfflineStore` or `Lookups.*Async` under `Views\`; every use case has its folder and controller; the user opens `DashboardView`, `CustomersView` and one view of their choice in the Visual Studio designer and sees the full layout with no error page (open question 1).
- Report: the new tree; counts of moved, renamed and deleted files; the controllers; anything that resisted.

### Phase 4: Speed (D6)
Done when: each target is met, or explained from the network floor of 277 ms per round trip; the `bi-summary` comparison shows only named differences; the regression passes.

### Phase 5: Theme (D3)
Done when: the user approved the 4 sample screens; the grep is clean; the contrast table passes; screenshots of every screen at 100% and 150% show no pure-white surface.

### Phase 6: Screens, copy and fields (D4; the audit's FLD, DATA, SEC, UI and COPY findings)
- Run `ui-design-review:ui-polish` on the audit's UI findings, screen by screen, and apply D4 to the copy.
- Apply the field matrix verdicts, with the same validation in the client, the API and the database. This phase includes:
  - FLD-02, the consent fields that phase 8 needs
  - SEC-06: tenant passwords leave `appsettings.json` and are stored encrypted in master (LF-R7). `tools\Invoke-AppSql.ps1` must keep working.
  - DATA-02: clean up duplicate mobiles before you add the unique keys
  - SEC-01, SEC-02, DATA-03, FLD-03, UI-01 and UI-02
  - UI-03: compare month-to-date with the same days of last month, and, if the answer to open question 8 is yes, add demo data up to the demo date
  - FLD-09, if the answer to open question 6 is yes
- Done when: each finding's done-when passes; every screen meets its copy target; before and after screenshots of every changed screen at 100%.

### Phase 7: Dashboard drill-down (D5)
Done when: posted clicks open every graph's records (graph 6: the customer); every tile opens its list with a matching count; all count pairs match; the tiles work from the keyboard; the palette check passes; nothing overlaps at 100% or 150%; `tools\r3beh` and `tools\r5beh` still pass.

### Phase 8: Retention emails (D7)
- 8a: the design (data, endpoints, the OAuth flow, screens, safety, tests). Stop for "go".
- 8b: build it and write `docs\GMAIL-SETUP.md`. The user does the Google Cloud Console steps and sets the secrets. Then run the done-when checks in test mode.

### Phase 9: Regression, screenshots and docs
- The full regression; the Lab 2 acceptance checklist (LAB-REQUIREMENTS §4.5) on tenant B; all count pairs.
- Screenshots of every screen at 100% (96 DPI window) and 150% in `APP\ui-check\revisions-2\`.
- Update `APP\handoff.md`: the new layout; where the designer blueprint and the theme live; what changed for speed, with numbers; and defense notes answering "Why MVC folders by use case?", "Where does each KPI's number come from?" and "How does an email offer stay safe and legal?". Use `my-voice` for the notes the student will read aloud.

## 6. Report after every phase

- What changed (files and counts)
- Checks run and their results (build, regression, the phase's done-when)
- Before and after numbers where they apply
- What isn't done or isn't verified
- The commit hash

Then stop and wait for "go".
