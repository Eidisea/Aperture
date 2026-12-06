# B. Structure, MVC and designer blueprint (Aperture CRM)

Audit step B. Read-only. Date: 2026-12-06. Lens: tech debt (impact, risk, effort).
Paths are relative to APP (`03 Source Code\Aperture CRM`) unless they start with `03 Source Code\` or `01 Documentation\`.
The path table is in `B-path-table.csv` (same folder, 127 rows).

Method:
- Listed every file, counted lines, and read the three base classes, every code-behind constructor, the designer generators and the harnesses.
- Grepped for ApiClient, Lookups, Offline, MessageBox, gating calls and nested classes.
- Ran the 11 designer generators in memory with file writes intercepted, to compare their output with the files on disk. Nothing was written.
- No build, no app run, no SQL. The appsettings files were not opened.
- Predictions about whether a screen opens in the VS designer are reasoned from the code. They were not tested in VS.

## 1. Summary

- **Criterion 1 band today: Poor (79-75), at risk of Needs Improvement (<75).** The client has no controllers, `Models\` holds colors, and 33 of 42 forms do their own data access. The only `Controllers\` folder in the solution holds the template WeatherForecastController.
- The target tree (section 6) and `B-path-table.csv` move every client file. The 9 main views get use-case names. Folders with spaces produce namespaces with underscores (`Aperture_CRM.Views.Manage_Customers`). That is fine if every file uses the same rule.
- The blueprint the student looked for lives in 11 Python scripts, which generate 39 of the 42 designer files. Much of each screen is built in code or painted, so the designer canvas looks like a skeleton. One designer (ListEditor) will likely not open.
- Keep the minimal API. Converting its 78 routes in 18 files to controllers costs L and earns nothing in the rubric. Instead, delete the template controller and add service classes.
- The move breaks all 8 C# harnesses (3 are already broken). Retire the generators before the move, or the next generator run breaks the build.

## 2. Findings

| ID | Severity | Area | Finding | Evidence | Why it matters here | Fix direction | Done when | Effort | Prof requirement touched |
|---|---|---|---|---|---|---|---|---|---|
| STR-01 | Blocker | Client MVC | No controller layer. 33 of 42 Forms classes do their own data access: 27 call ApiClient directly and 6 call Lookups route helpers. 9 also read or write the offline store directly. | No `Controllers\` folder in `Aperture\`. `Forms/LoginForm.cs:67`; `Forms/Panels/InteractionPanel.cs:58-223` (8 calls); `Forms/Views/HomeView.cs:127-258`; `Forms/Views/DashboardView.cs:132`; `Forms/Views/CustomersView.cs:70` (Lookups.PageAsync); `Forms/Panels/SyncIssuesPanel.cs:66-67` (OfflineStore) | Syllabus criterion 1 bands: Poor (79-75) is "3 or more errors or is partially implemented"; <75 is "MVC architecture is not implemented". The student's own rule: forms call services (`01 Documentation\DEVELOPMENT.md:1045`). | Add `Controllers\`: one per use case, plus SessionController and HomeController. Move API calls, DTO-to-row mapping, gating checks and validation into them. Views call controller methods and bind the results. | Grep for `ApiClient.` and `Lookups.*Async` under `Views\` returns 0 files. Each use-case folder has a matching controller. Build and the live harnesses pass. | L | Plan gating (checks move; behavior must stay). Three-file split (code-behind gets thinner). |
| STR-02 | Major | Client Models | `Models\` holds only theme classes (Palette, Tints, Shades, Tones, Tokens, Icons). The 64 DTO classes and 2 option-list classes live in `Core\Api`. | `Models/Palette.cs:7`; `Models/Tokens.cs:35` (header "FILE 2 · every value the styler may use"); `Models/Icons.cs:31`; `Core/Api/CrmDtos.cs:10` onward (49 DTOs + InsightSources :405 + Options :446); `Core/Api/BiDtos.cs` (13); `Core/Api/Dtos.cs` (2) | A grader who opens "Models" finds colors. That is a visible MVC error on top of STR-01. | Move the theme files to `Themes\`. Move the DTO files, row models and offline models to `Models\`. | `Models\` holds only data classes. `Themes\` holds File 2. `handoff.md:42` and the UI Guide name `Themes\`. | M | Three-file split (File 2 changes folder; docs must follow). |
| STR-03 | Major | Client folders | View folders are grouped by widget type (Base, Debug, Dialogs, Panels, Views), not by use case. Main views have generic names (CustomersView, SalesView, StockView). Nothing in the tree shows the use cases. | Tree in section 3. `Forms/MainShellForm.cs:26-50` (the nav table is the only map from feature to view). `prompts/02-revision-prompt.md:56-87` (D1, folders per use case). | The syllabus asks to "Organize the project using proper naming conventions and folder structure". A QA classmate already asked for use-case folders. | Apply `B-path-table.csv`: `Views\<use case>\` with `<UseCase>View` as the main view; `Views\Shared\` for cross-use-case screens. | 9 use-case folders exist with renamed main views. Every CSV row is applied. Debug and Release builds pass. | M | Three-file split (each designer file moves and renames with its .cs). |
| STR-04 | Major | Client Core | `Core\` mixes five roles: services (ApiClient, Session, Offline, OfflineStore), business rules (Features), DTOs, view helpers (UiBinding, GraphParts) and the styler (UiKit). Lookups sits in `Core\Ui` but is a data service. | `Core/Ui/Lookups.cs:33-35` (ApiClient), `:63-136` (offline fallback); `Core/Features.cs:25-85`; `Core/Ui/GraphParts.cs:16`, `:36`; `Core/Api/CrmDtos.cs:405`, `:446` (option lists inside a DTO file) | "Core" is not an MVC layer name. The grader cannot place these classes, and it hides that a service layer exists. | Split into `Services\` (ApiClient, Session, Features, AppEvents, Lookups, Offline), `Models\` (DTOs, GraphParts, options), `Views\Shared\` (UiBinding) and `Themes\` (UiKit split). | The `Core\` folder no longer exists. | M | Plan gating (Features.cs moves). |
| STR-05 | Major | Business rules in views | Validation, role and plan checks, and status transitions are written inside views. Three rules are copied in two places. | Copies: `Forms/Panels/ContactPanel.cs:228` and `Forms/Panels/NewContactBox.cs:49` (mobile); `Forms/Panels/ItemPanel.cs:169` and `Forms/Panels/UserPanel.cs:184` (FirstName); `Forms/Panels/CustomerPanel.cs:108` and `Core/Ui/Lookups.cs:104` (receipt title). Rules in views: `ContactPanel.cs:227-229`, `LogActionPanel.cs:164`, `RecordSalePanel.cs:260`, `ReportsView.cs:105`, `:168`, `StoreSettingsView.cs:26`, `:69`, `:120`, `:132-133`, `FollowUpsView.cs:58`, `:62`, `:92`, `InteractionPanel.cs:127-148` | Criterion 1 (logic in views) and criterion 3 (validation). Copies drift apart, so one form can accept what another rejects. | Put field rules (mobile, email, names) in one validation class in `Models\` or in the controllers. Controllers call the gating checks. Status transitions go to LogCustomerInteractionController. | Each rule exists once. Views only show the error the controller returns. | M | Plan gating. |
| STR-06 | Major | UiKit | `Core\UiKit.cs` is 4031 lines. Besides styling, it builds controls (pager, chips, filter chips, pickers, nav, tab strip, chart tip), paints components, and declares 6 data or interface types before its class. | `Core/UiKit.cs:19-80` (IListHost, PickItem, TimelineDot, TimelineEntry, Trend, BigNum); `:220` Apply; `:1680-1700` BuildPager; `:1805-1835` BuildPills; `:2101` SetChips; `:2173` ShowFilters; `:2892` nav; `:3799` TabStrip; `:3972` ChartTip | The UI Guide says File 3 must "Never" hold "Screen-specific code, layout changes, data calls", yet the code builds layout. This is also why the designer looks empty (DES-02). A 4000-line file is hard to explain in a defense. | Split it: `Themes\UiTheme.cs` (Apply and role styling), `Themes\ChartTheme.cs`, and `Views\Shared\Components\` (Pager, Chips, Timeline, BigNums and Stars as real UserControls that can be dropped from the Toolbox). | No file in `Themes\` is over about 800 lines. The pager and chips appear in the Toolbox and on the designers. | L | Three-file split (scope of File 3). |
| STR-07 | Major | Template and stub files | Leftovers are visible. The API's only `Controllers\` folder holds the template WeatherForecastController, and it is live. Also: `WeatherForecast.cs`, `Class1.cs` in domain and infrastructure, and three 2-line stubs at the client root named like real views. | `Aperture.api/Controllers/WeatherForecastController.cs:5-7`; `Aperture.api/Program.cs:84` (AddControllers), `:105` (MapControllers); `Aperture.api/WeatherForecast.cs`; `Aperture.domain/Class1.cs`; `Aperture.infrastructure/Class1.cs`; `Aperture/CustomersView.cs:1-2` (same in InteractionsView.cs and SalesView.cs) | Each one reads as an organization error (criterion 1) or unfinished work (criterion 5). The template controller contradicts any MVC claim. | Delete the 7 files. Remove AddControllers and MapControllers. | No WeatherForecast, Class1 or root stub remains. GET /WeatherForecast returns 404. | S | none |
| STR-08 | Major | Harnesses | The restructure breaks all 8 C# harnesses. They compile against client namespaces and reflect on private members. Three are already broken. | `tools/*/Program.cs:9-21` (all 8 use `Aperture_CRM.Core`, `.Core.Api`, `.Forms`). Reflection on `ApiClient.Http` (all 8); on `UiKit.Pickers` and `RefreshPickerAsync` (`tools/behtest/Program.cs:119-122`); on `plot_MouseClick` and `btnExport_Click` (`tools/p13beh/Program.cs:127-158`, `tools/p14beh/Program.cs:112`); on `plot_MouseMove` (`tools/r4shot/Program.cs:186`). `tools/behtest/BehTest.csproj:10` points to `..\clientbuild`; `P13Beh.csproj:10` and `P14Beh.csproj:10` point to `..\client`; neither folder exists. | The student relies on these harnesses for screenshots and behavior checks. Without a plan, fixing them after the move costs a day of guesswork. | Use the CSV column "harnesses or scripts that break". Update the using lines and class names. Keep the private member and handler names, or update the reflection strings. Archive or repoint the 3 broken harnesses. | The 5 live harnesses (p15shot, r1beh, r3beh, r4shot, r5beh) build and pass against the new exe. | M | none |
| STR-09 | Major | Error display | ViewBase.ShowError uses MessageBox. It runs when a first load fails, when RunApiAsync fails and when a Require check fails. | `Forms/Base/ViewBase.cs:237`; callers `:73`, `:225`, `:243`; RunApiAsync users `FollowUpsView.cs:236`, `HomeView.cs:258`, `ListEditor.cs:159`; an inline ErrorSink already exists at `:232` | Breaks the "no message boxes" rule on an error path a demo can hit (API down at first load). | Send ShowError to the inline error area (ErrorSink) or to a shell banner. | Grep for `MessageBox` under `Aperture\` returns 0. | S | No message boxes |
| STR-10 | Minor | View models in views | 18 row and helper classes are nested inside views, and 22 places in views map DTOs to rows. MainShellForm.NavItem holds the view factories. | `CustomersView.cs:26`, `:74`; `HomeView.cs:29`, `:41`, `:164-225`; `FollowUpsView.cs:27`, `:94-115`; `MainShellForm.cs:26`. Full list in section 5. | Part of the MVC split, but less visible than STR-01. | Move rows to `Models\Rows\` and name them per screen (for example CustomerListRow; a DTO named InteractionRow already exists). Map in the controllers. | No nested Row class remains under `Views\`. | M | none |
| STR-11 | Minor | API layout | Endpoint files mix routing, DTO records, business constants and EF queries inside lambdas: 78 routes in 18 files. | `Aperture.api/Endpoints/Tenant/CustomerEndpoints.cs:15-35` (records), `:24`, `:38`, `:50` (PersonStatus, HistoryKinds, CustomerSegments); `Endpoints/Tenant/TenantApi.cs:58-76` | The rubric does not require it (it grades a desktop app), but a reader sees no service layer in the API. | Keep the minimal APIs. Add `Services\<Area>Service.cs` and `Contracts\` per area, starting with the 3 largest files. Write down that Endpoints are the controllers. | Endpoint handlers are 1-3 lines that call a service. | M | none |
| STR-12 | Minor | Unused code and stale files | Unused DTOs and API routes. The .http file is stale and holds sample password fields and hosted database server names. | `Core/Api/CrmDtos.cs:16`, `:75`, `:220` (never used); `:138` (Purchases never read). `Endpoints/Tenant/PurchaseEndpoints.cs:20-23` says the routes are "kept for the current client", but the client never calls them. The client also never calls tenant/products, auth/me, companies or company-databases. Diagnostics is marked temporary (`Program.cs:108-109`). `Aperture.api.http` lines 18 and 30 (password fields), 88 and 103 (serverName); values not printed. | Dead purchase and product routes read as ERP scope. Password-like and host values should not be submitted. | Delete the unused DTOs and the diagnostics endpoint. Drop or comment out the platform routes until UC-09. Rewrite the .http file with current routes and placeholders. | Every route has a caller or a UC note. The .http file has no host names or passwords. | S | CRM not ERP |
| STR-13 | Minor | Service depends on UI | The offline sync service uses System.Windows.Forms.Timer. | `Core/Offline/Offline.cs:32` | Ties a service to the UI thread. Harmless in WinForms, but it reads as a layer leak. | Keep it and document it, or use System.Threading.Timer and marshal events to the UI. | The decision is noted in handoff.md. | S | none |
| STR-14 | Minor | Duplicate contracts | Client DTOs are hand-written copies of API records. | API: `CustomerEndpoints.cs:15`, `:31`, `:35`; `RiskEndpoints.cs:10`; `SalesEndpoints.cs:16`. Client: `Core/Api/CrmDtos.cs:85`, `:346`, `:475`, `:485`, `:498` | A field added on one side silently drops on the other. | Optional: a netstandard2.0 Contracts project referenced by both. Otherwise keep the copies and test them. | The decision is recorded. | M | none |
| STR-15 | Minor | Old drafts | October drafts of the theme sit outside the solution, in another namespace. | `03 Source Code\Core\BrandTheme.cs` (165 lines, `ApertureCRM.Core`); `03 Source Code\Models\Palette.cs`, `Shades.cs`, `Tints.cs`, `Tones.cs` (`ApertureCRM.Models`); dated 2026-10-26 | If the folder is submitted, a grader sees two palettes and two namespaces. | Move them to `_archive` (revision prompt D1). | `03 Source Code` holds only the APP folder and the archive. | S | Three-file split (old copies of File 2). |
| STR-16 | Minor | Folder clutter | Non-source files sit in the APP root. | `Aperture CRM - First Lab Guide.docx`; `FIRST-LAB-RUNBOOK.md`; `Aperture CRM.slnLaunch.user`; `publish\api-r5-chartcheck.zip` (71 MB) and the `publish\` folder; `ui-check\`; `audit\` | Makes the source folder look unorganized. The zip bloats the submission. | Move the docs to `01 Documentation`. Delete the publish output. Move the work folders out. | The APP root holds only the solution, projects, tools, Shared and handoff.md. | S | none |
| STR-17 | Minor | Small code debt | DashboardView creates a new ToolTip on every load and never disposes it. A UiBinding comment names a class that does not exist. | `Forms/Views/DashboardView.cs:159`; `Core/Ui/UiBinding.cs:25` ("ControlStyler") | A small leak on every dashboard refresh. The comment misleads readers. | Declare one ToolTip in the designer. Fix the comment. | DashboardView.Designer.cs has one ToolTip component. | S | none |
| DES-01 | Major | Designer blueprint | The real blueprint of the screens is 11 Python scripts, not the VS designer. They generate 39 of the 42 designer files. The two project docs disagree about this. | `tools/designer/gen_designer.py:23-102`; script output paths, for example `p4_designer.py:88`; `handoff.md:40-41` ("edit the script and regenerate, don't hand-edit the designer file"); UI Guide lines ~551-654 (File 1: "You drag and drop the screen in the designer"). In-memory run: all 39 generated files equal the script output. | This is the student's concern: they looked for the blueprint in the designer, as the UI Guide says. A lab check that asks them to open and change a screen in the designer conflicts with the script workflow. | Make the designer the blueprint (revision prompt D2). Retire the scripts to `tools\_retired\designer\`, then edit screens only in VS. Make handoff.md and the UI Guide tell the same story. | No script writes into `Aperture\`. Both docs say the designer is the blueprint. Each screen opens in VS. | M | Three-file split (File 1 is the designer). |
| DES-02 | Major | Designer completeness | Many visible elements are not declared in the designer. They are built in code or painted. | Grid columns built in code on 13 product forms (`Core/Ui/UiBinding.cs:34-65`); pager on 9 forms (`UiKit.cs:1680-1700`, `:1805-1835`); chips on 11 product forms (`UiKit.cs:2101`); filter chips on 8 views (`UiKit.cs:2173`, called at `ViewBase.cs:139`); nav buttons (`MainShellForm.cs:171-188`); custom-field editors (ContactPanel, 6 creation sites); sale lines (RecordSalePanel, 5 sites); Back button (`SidePanelBase.cs:122-133`). Painted: timeline (`UiKit.cs:3522`), big numbers (`:3623`), stars (`:2742`), summary and key values (`:2842-2880`). | The UI Guide promises a drag-and-drop screen and shows grid columns in its designer mock. The canvas shows empty grids and blank areas, which feeds DES-01. | Declare fixed items in the designer: DataGridView columns, fixed chip options as RadioButtons, a Pager UserControl on each list view, and one nav button per feature (hidden by plan at runtime). Keep only data-driven rows (custom fields, sale lines) in code, and list them in handoff.md. | The per-form table shows 0 code-built controls except the documented data-driven ones. | L | Three-file split. Plan gating (nav buttons hidden by plan). |
| DES-03 | Major | Designer load | ListEditor will likely not open in the designer, because an enum is declared before the class in the same file. | `Forms/Views/ListEditor.cs:16` (enum ListEditorMode) comes before `:23` (class ListEditor : ViewBase). `Aperture.csproj.user:104-106` still marks it as a UserControl. | VS needs the designable class to be the first type in the file. The expected error is "The class ListEditor can be designed, but is not the first class in the file". It is part of UC-11, a screen a demo may open. | Move the enum to `ListEditorMode.cs` in the same folder, or below the class. | ListEditor opens in the designer. | S | Three-file split (File 1). |
| DES-04 | Major | Generator scripts | Running any generator overwrites its designer files. After the folder move, a run would recreate `Forms\...Designer.cs` with the old namespace and break the build. | `tools/designer/gen_designer.py:4` (hard-coded ROOT); `:27-29` (writes the namespace and a partial class with no base type); `:100-102` (makedirs and overwrite); `p4_designer.py:88` (namespace `Aperture_CRM.Forms.Views`, path `Forms\Views\CustomersView.Designer.cs`) | Designer edits are lost on the next run. After the move, a full run adds 39 stray partial classes to the build, because SDK projects compile every .cs file under the project folder. | Retire the scripts in the same commit as the move, or before it. Add a note in `tools\_retired` that they are kept for history only. | `tools\designer` has no runnable script that writes into `Aperture\`. | S | Three-file split |
| DES-05 | Minor | Third-party control at design time | DashboardView hosts 6 ScottPlot FormsPlot controls. It is uncertain whether they render in the designer. | `Forms/Views/DashboardView.Designer.cs` (6 `ScottPlot.WinForms.FormsPlot`, 82 controls); `Aperture.csproj:64-66` (ScottPlot.WinForms 5.0.47); runtime interaction disabled at `UiKit.cs:3924-3928` | If the canvas shows error boxes during a demo, the screen looks broken even though the app runs. | Open it once in VS after a Debug build. If the plots fail, accept the placeholder, or host each plot in a Panel and add it in code (last resort). | The view opens and shows 6 chart areas. | S | Exactly 6 graphs (6 declared; keep it). |
| DES-06 | Minor | Design-time side effects | Three nested list controls subscribe to the static AppEvents.Changed event in their constructors. These constructors run inside the designer when the control is nested in another screen. | `ListEditor.cs:25-30`; `RiskListView.cs:36-41`; `ActionsListView.cs:37-42`; nested in `StoreSettingsView.Designer.cs:11-17` and `RetentionView.Designer.cs:11-13` | Handlers pile up in the VS process each time the parent designer reloads. Harmless now, but a source of odd designer behavior later. | Subscribe in OnLoad behind IsRuntime, and unsubscribe on dispose. | The constructors only call InitializeComponent. | S | none |
| DES-07 | Minor | Layout in code | The shell rebuilds the sidebar tile rows and columns in code, so its designer layout differs from what runs. | `Forms/MainShellForm.cs:191-245` (LayoutSidebar); `:171-188` (BuildNav) | Editing the sidebar in the designer has no visible effect at runtime. | Declare the tiles in the designer and only toggle Visible by plan. | LayoutSidebar is gone or only toggles visibility. | M | Plan gating |

### Details for Blocker and Major findings

**STR-01 (Blocker).** The course grades MVC as three visible layers. The client shows two folder names (`Models\`, `Forms\`) and no controllers.
- 27 Forms classes call ApiClient directly. 6 more call `Lookups.PageAsync` or another `Lookups.*Async` helper with a route string (`CustomersView.cs:70`, `InteractionsView.cs:66`, `ListEditor.cs:80-104`, `StockView.cs:59`, `UsersView.cs:56`, `CustomFieldPanel.cs:44`).
- Only 9 Forms classes do no data access: the 3 bases, the 2 debug forms, ConfirmDialog, RetentionView, PlatformPlaceholderView, and SyncIssuesPanel (which reads only the local store).
- A grader will likely count this as "partially implemented", which caps criterion 1 at 79.
- The fix is mechanical but large. Each view keeps its event handlers and binding, and every `await ApiClient...` line, mapping block and gating check moves into a controller method that returns ready rows or a result object.
- Do it after the folder move (STR-03), so each controller lands next to its use case.

**STR-02 (Major).** File 2 of the three-file split was placed in `Models\` because the palette came from an earlier lecture exercise (`01 Documentation\DEVELOPMENT.md:1043`). In MVC terms, those classes are presentation.
- Move them to `Themes\`. Move `Core\Api\*Dtos.cs` into `Models\`.
- r3beh already imports `Aperture_CRM.Models`. It keeps compiling for the DTOs and GraphParts, and breaks only on `Tokens`.

**STR-03 (Major).** The CSV maps each panel and dialog to the use case that opens it (the "who opens" map is in section 6). Folder names follow the use-case list exactly. Main views are renamed: UsersView→ManageUsersView, CustomersView→ManageCustomersView, InteractionsView→LogCustomerInteractionView, SalesView→RecordCustomerTransactionView, ReportsView→GeneratePdfReportView, DashboardView→ViewBiDashboardView, RetentionView→ManageRetentionActionsView, StoreSettingsView→ConfigureStoreSettingsView, StockView→ManageItemAvailabilityView.
- No form has a .resx file, so renames do not break embedded resources.
- Three edits are easy to miss:
  - the nav factories in `MainShellForm.cs:26-50`;
  - the Debug-only glob at `Aperture.csproj:20-22`;
  - the full type names of nested controls in four designer files.

**STR-04 (Major).** `Core\` is where the services live, but its name hides them. Lookups is the clearest case: it sits under `Core\Ui`, yet it builds route strings and calls ApiClient (`Lookups.cs:19-35`), falls back to the offline cache (`:63-136`), and also formats labels (`:83-104`).
- Splitting `Core\` into `Services\`, `Models\` and `Themes\` makes the layer list match the rubric's words.

**STR-05 (Major).** The duplicated mobile rule is a real risk: ContactPanel and NewContactBox both create customers. If they disagree, the same number passes in one place and fails in the other.
- Gating checks in views (`StoreSettingsView.cs:132-133`, `FollowUpsView.cs:58`, `HomeView.cs:58-59`) also mean that plan gating is spread over 12 files. Changing a plan rule means editing views.

**STR-06 (Major).** UiKit is the reason the three-file split does not hold in practice. The guide says File 3 only styles, but UiKit creates the pager, chips, filter chips, pickers and nav at runtime.
- Splitting the control-building parts into real UserControls under `Views\Shared\Components\` solves STR-06 and most of DES-02 together: a Pager control can be dragged onto each list view.
- Keep a thin static `UiKit` facade during the move if the harnesses must keep compiling.

**STR-07 (Major).** `GET /WeatherForecast` is mapped (`Program.cs:84`, `:105`) and protected only by the fallback policy (`Program.cs:69`). It is the first thing a reader finds under "Controllers".
- Deleting it, together with the two `Class1.cs` files and the three root stubs, takes minutes and removes four "errors" a grader could count.

**STR-08 (Major).** Every harness references the exe by HintPath (no source links), so the break is at compile time, through `using` lines and class names.
- Reflection on private members (`ApiClient.Http`, `UiKit.Pickers`, `RefreshPickerAsync`, the `plot_*` handlers) also fails at runtime if those members move.
- behtest, p13beh and p14beh point to output folders that no longer exist (`..\clientbuild`, `..\client`). Archive them, or repoint them to `$(AppBin)` as P15Shot.csproj:10 does.
- Control names that the harnesses look up by string (pnlContent, dgvMain, lblTitle, btnSave, cboCustomer, txtReceipt, pnlLines, plot2, pagerPrev, btnBack and others) do not change in the move. Keep them.

**STR-09 (Major).** The base class already has an inline error path (ErrorSink at `ViewBase.cs:232`). Only the fallback still pops a MessageBox.
- One edit in the base class removes every MessageBox from the client.

**DES-01 (Major).** See section 8(f). The docs tell two stories: handoff.md says not to touch the designer, and the UI Guide says to drag and drop in it.
- The scripts and the designer files are in sync today (39 of 39 match), so retiring the scripts loses nothing.

**DES-02 (Major).** See the per-form table in section 8(a). Across 42 designers, 696 controls are declared, but every list view gets its columns, pager and filter chips only at runtime.

**DES-03 (Major).** One-line fix. VS (csproj.user) still marks the file as a UserControl, so it shows the designer icon. Opening it will likely show the "not the first class in the file" error instead of the canvas.
- StoreSettingsView still opens, because it creates ListEditor instances from the compiled type.

**DES-04 (Major).** The generator always writes `partial class X` with no base type. After the move, a stray `Forms\Views\CustomersView.Designer.cs` in namespace `Aperture_CRM.Forms.Views` would be a second class with designer code that cannot compile.
- Before the move, the danger is lost work: any change made in the designer is overwritten the next time the script runs.

## 3. Current client tree

Line counts are shown only for .cs files over 300 lines. bin, obj and .vs are left out.
Every Forms class is a pair, `X.cs` + `X.Designer.cs`: 42 pairs and no .resx files.
The client has 23,860 lines of .cs; Forms, Core and Models together hold 103 files.

```
Aperture\                                  client: net472 WinForms, RootNamespace Aperture_CRM, exe "Aperture CRM.exe" (Aperture.csproj:5-9)
├─ Aperture.csproj                         Debug-only glob :20-22; ScottPlot, Sqlite, Newtonsoft :64-66; BiChartKit link :79
├─ Aperture.csproj.user                    SubType entries with Forms\ paths :5-130
├─ App.config                              ApiBaseUrl (read at ApiClient.cs:35)
├─ app.manifest
├─ Program.cs                              LoadFonts :19; --gallery (Debug) :21-28; login/shell loop :30-42
├─ CustomersView.cs                        stub: 2 using lines, no type
├─ InteractionsView.cs                     stub: 2 using lines, no type
├─ SalesView.cs                            stub: 2 using lines, no type
├─ Assets\       Aperture.ico, aperture-mark-dark.png, aperture-mark-light.png
├─ Fonts\        Inter-Bold/Medium/Regular/SemiBold.ttf, Inter-LICENSE.txt, JetBrainsMono-Medium.ttf, JetBrainsMono-LICENSE.txt
├─ Properties\   AssemblyInfo.cs, Resources.Designer.cs, Resources.resx, Settings.Designer.cs, Settings.settings
├─ Core\
│  ├─ Features.cs                          enum Feature, Roles, Features (plan and role gating)
│  ├─ Session.cs
│  ├─ UiKit.cs                     4031    styler + control factory + painted components
│  ├─ Api\       ApiClient.cs, BiDtos.cs, CrmDtos.cs 628, Dtos.cs
│  ├─ Offline\   Offline.cs 332, OfflineStore.cs 302
│  └─ Ui\        AppEvents.cs, GraphParts.cs 314, Lookups.cs, UiBinding.cs,
│                BiChartKit.cs (link to ..\Shared\BiChartKit.cs, 377 lines)
├─ Models\       Icons.cs, Palette.cs, Shades.cs, Tints.cs, Tokens.cs, Tones.cs     (theme only)
└─ Forms\
   ├─ LoginForm.cs / .Designer.cs
   ├─ MainShellForm.cs 434 / .Designer.cs 410
   ├─ Base\      DialogBase, SidePanelBase (.cs 349), ViewBase
   ├─ Debug\     ComponentGallery (.Designer.cs 389), GalleryPanel             (Debug builds only)
   ├─ Dialogs\   ChangePasswordDialog, ConfirmDialog, CountStockDialog, ListItemDialog, VoidSaleDialog
   ├─ Panels\    ActionPanel, AddItemPanel, ContactPanel (.cs 330), CustomFieldPanel, CustomerPanel,
   │             GraphDetailPanel (.cs 311), InteractionPanel, ItemPanel, LogActionPanel,
   │             LogInteractionPanel (.Designer.cs 478), NewContactBox, RecordSalePanel (.cs 369, .Designer.cs 321),
   │             SalePanel, SyncIssuesPanel, UserPanel
   └─ Views\     ActionsListView, CustomersView, DashboardView (.cs 530, .Designer.cs 1087),
                 FollowUpsView (.Designer.cs 390), HomeView (.Designer.cs 309), InteractionsView, ListEditor,
                 PlatformPlaceholderView, ReportsView, RetentionView, RiskListView, SalesView, StockView,
                 StoreSettingsView (.Designer.cs 675), UsersView
```

## 4. Current API tree and the other projects

```
Aperture.api\                              .NET 10 minimal API
├─ Aperture.api.csproj                     BiChartKit link :35
├─ Aperture.api.csproj.user                debug profile only
├─ Aperture.api.http                       stale routes; password fields lines 18, 30; serverName lines 88, 103 (values not printed)
├─ Program.cs                              fallback auth :69; AddControllers :84; MapControllers :105; /ping :107; diagnostics :108-109; groups :110-112
├─ WeatherForecast.cs                      template
├─ appsettings.json, appsettings.Development.json      (not opened)
├─ Auth\         AppClaims, AuthEndpoints (3 routes), BearerSecurityTransformer, IdentitySeeder, TokenService, UsernameRules
├─ Controllers\  WeatherForecastController.cs          template, live ([Route("[controller]")] :6)
├─ Endpoints\    DiagnosticsEndpoints (1 route, temporary), FoundationEndpoints (2 routes)
│  └─ Tenant\    TenantApi (registers the 14 groups :58-76)
│                BiEndpoints (2), CustomerEndpoints 425 (8), FollowUpEndpoints (1), InteractionEndpoints 364 (13),
│                PurchaseEndpoints (3), ReportEndpoints (4), RetentionEndpoints (8), RiskEndpoints (1),
│                SalesEndpoints 333 (5), SettingsEndpoints (2), StockEndpoints (9), StoreListEndpoints (9),
│                SyncEndpoints (1), UserEndpoints (5)
│                helpers only: BiInsights, BiRecords, StockProcedures, SyncStamp
├─ Fonts\        Inter-*.ttf, Inter-LICENSE.txt
├─ Properties\   launchSettings.json
└─ Reports\      BiCharts, BiReport, OperationalReport, WindowsFontResolver, BiChartKit.cs (link)

Aperture.domain\           Class1.cs (template), entities\ (21 entity classes)
Aperture.infrastructure\   Class1.cs (template), Migrations\ (Master, TenantCrmDb),
                           data\MasterCrmDbContext, data\TenantCrmDbContext 375, identity\ApplicationUser,
                           5 service classes (tenant resolution, DbContext factory)
Shared\BiChartKit.cs 377   one source file linked into the client (Aperture.csproj:79) and the API (Aperture.api.csproj:35)
```

Route count: 71 tenant routes in 14 files, plus Auth 3, Foundation 2, Diagnostics 1 and /ping 1. That makes 78 minimal-API routes in 18 files, plus 1 template controller route.

## 5. MVC verdict

**Likely band for criterion 1: Poor (79-75), with a real risk of Needs Improvement (<75).**
Why, in one line: the client has no controllers, its Models folder holds colors, and 33 of 42 forms do their own data access, while the only Controllers folder in the solution is a template.

Rubric source: `IT13 Visual Programming\IT13L Syllabus.html`, Third Exam "Desktop Business Application". The exam asks to "Apply the MVC (Model-View-Controller) design pattern" and to "Organize the project using proper naming conventions and folder structure".
- Excellent (95-90): no errors.
- Good (89-85): one minor error.
- Fair (84-80): two minor errors.
- Poor (79-75): "3 or more errors or is partially implemented".
- Needs Improvement (<75): "MVC architecture is not implemented".

What already counts in the student's favor:
- Services exist (ApiClient, Session, Offline, Lookups).
- Views are true designer pairs.
- There is a shared base class for every screen.
- Plan gating sits in one rules class (`Core/Features.cs:25-85`), even though views call it.
- After the target tree (section 6) and controllers (STR-01), a band of Good or Excellent is realistic.

### 5.1 Data access from views (ApiClient count)

- The client has 82 `ApiClient.` call sites in 30 files. 27 of those files are Forms classes. The other 3 are Core (Offline.cs, Session.cs, Lookups.cs).
- 6 more Forms classes reach the API through Lookups helpers that take route strings.
- In total, **33 of 42 Forms classes do data access**. 9 Forms classes also use Offline or OfflineStore directly: MainShellForm, ContactPanel, LogInteractionPanel, NewContactBox, RecordSalePanel, SyncIssuesPanel, CustomersView, InteractionsView, SalesView.

| Kind | Count | Classes and examples |
|---|---|---|
| Dialogs, direct | 4 | ChangePasswordDialog:43, CountStockDialog:79, ListItemDialog:90/96/102/114, VoidSaleDialog:38 |
| Shell, direct | 2 | LoginForm:67 (auth/login), MainShellForm:319 (follow-up counts) |
| Panels, direct | 13 | ActionPanel:35/91, AddItemPanel:52, ContactPanel:194/245/302, CustomerPanel:94/186, GraphDetailPanel:91/245, InteractionPanel:58/71/81/102/188/190/192/223, ItemPanel:42-44/149, LogActionPanel:88-89/169, LogInteractionPanel:134/180, NewContactBox:61, RecordSalePanel:89/276, SalePanel:58, UserPanel:96/123/173 |
| Views, direct | 8 | ActionsListView:64, DashboardView:132, FollowUpsView:91/209-228, HomeView:127-258, ReportsView:115/121/175, RiskListView:67, SalesView:69, StoreSettingsView:48/106/131 |
| Through Lookups route helpers | 6 | CustomersView:70, InteractionsView:66, ListEditor:80-104, StockView:59, UsersView:56, CustomFieldPanel:44 |
| No data access | 9 | DialogBase, SidePanelBase, ViewBase, ComponentGallery, GalleryPanel, ConfirmDialog, RetentionView, PlatformPlaceholderView, SyncIssuesPanel (local store only) |

### 5.2 Every class in the wrong layer

Client:

| Classes | Now in | Acts as | Belongs in | Evidence |
|---|---|---|---|---|
| Palette, Tints, Shades, Tones | Models\ | theme colors | Themes\ | Palette.cs:7, Tints.cs:7, Shades.cs:7, Tones.cs:7 |
| Tokens, TypeToken, PillToken | Models\Tokens.cs | style tokens | Themes\ | Tokens.cs:6, :23, :35 |
| Icons, IconPart, IconToken | Models\Icons.cs | icon shapes | Themes\ | Icons.cs:4, :20, :31 |
| LoginRequest, LoginResponse | Core\Api\Dtos.cs | data models | Models\ | Dtos.cs |
| 49 CRM DTOs: `Paged<T>`, PurchasePage, InteractionRow, Category, ComplaintTypeItem, CustomFieldItem, ProductItem, CustomerSummary, FieldValue, CustomerDetail, CustomerSave, InquiryView, ComplaintView, FeedbackView, PurchaseView, PurchaseResult, AvailabilityView, WaitingCustomer, ItemDetail, LastCount, StockMove, ItemCreated, StockCountResult, UserView, UserCreated, StoreThresholds, RiskRow, RetentionActionView, RetentionActionType, Assignee, RiskCounts, RiskPage, ReportPreview, FollowUpSummary, FollowUpGroup, MobileMatch, HistoryEntry, SaleSummary, SalePage, FollowUpPage, FollowUpSettings, `FollowUpList<T>`, ComplaintFollowUp, ReadyToCallRow, InquiryFollowUp, SaleDetail, SaleLine, SaleSaved, StatusChangeView | Core\Api\CrmDtos.cs | data models | Models\ | CrmDtos.cs:10 onward |
| InsightSources, Options | Core\Api\CrmDtos.cs | business option lists | Models\Options.cs | CrmDtos.cs:405, :446 |
| 13 BI DTOs: BiSummary, BiReportPreview, BiKpi, BiGraphs, BiMonthSplit, BiLabelCount, BiOutcomeRow, BiMonthAverage, BiBandRow, BiGraphNote, BiRiskPoint, BiRecordsPage, BiRecord | Core\Api\BiDtos.cs | data models | Models\ | BiDtos.cs |
| Feature, Roles, Features | Core\ | plan and role rules | Services\ (called by controllers, not views) | Features.cs:5, :13, :25-85 |
| ApiClient, ApiException, Session | Core\Api\, Core\ | services (right role, unclear folder) | Services\ | ApiClient.cs:19, :162; Session.cs:7 |
| Lookups | Core\Ui\ | data service plus label mapping | Services\ (labels to Models or controllers) | Lookups.cs:19-35, :63-136, :83-104 |
| AppEvents | Core\Ui\ | application event bus | Services\ | AppEvents.cs:9 |
| GraphPart, GraphParts | Core\Ui\ | view model (hit-testing, labels; no controls) | Models\ | GraphParts.cs:16, :36 |
| Col, UiBinding, Blank | Core\Ui\ | view helpers (grid columns) | Views\Shared\ | UiBinding.cs:10, :27, :126 |
| Offline | Core\Offline\ | sync service holding a WinForms Timer | Services\Offline\ | Offline.cs:24, :32 |
| OfflineStore; OfflineRow, CachedCustomer, CachedItem | Core\Offline\ | SQLite repository; its models | Services\Offline\; Models\Offline\ | OfflineStore.cs:56; :10, :30, :39 |
| UiKit | Core\ | styler plus control factory plus painter | Themes\ and Views\Shared\Components\ | UiKit.cs:92-103, :220, :1680-1700, :2101 |
| IListHost, PickItem, TimelineDot, TimelineEntry, Trend, BigNum | top of Core\UiKit.cs | view contract and data types | Views\Shared\Base, Models\, Components | UiKit.cs:19, :31, :54, :57, :77, :80 |
| 33 Forms classes in 5.1 | Forms\ | view plus controller plus data access | Views\ (calls move to Controllers\) | table 5.1 |
| Row classes nested in views (10): ActionsListView.Row :25, CustomersView.Row :26, FollowUpsView.Row :27, HomeView.NeedRow :29, HomeView.SaleRow :41, InteractionsView.Row :28, RiskListView.Row :23, SalesView.Row :26, StockView.Row :25, UsersView.Row :24 | inside Forms\Views | view models | Models\Rows\ | file:line in this cell |
| Helper classes nested in panels (8): GraphDetailPanel.Row :34, InteractionPanel.Next :25 (status rules :127-148), LogActionPanel.CustomerChoice :29, LogInteractionPanel.SaleChoice :29, RecordSalePanel.Line :25, SalePanel.LineRow :25, SyncIssuesPanel.Row :22, UserPanel.Suggestion :108 | inside Forms\Panels | view models and rules | Models\Rows\; rules to controllers | file:line in this cell |
| MainShellForm.NavItem | MainShellForm.cs:26 | navigation table with view factories | SessionController (feature list), view keeps the factories | MainShellForm.cs:26-50 |

Mapping from DTO to row happens in views at: ActionsListView:67, CustomersView:74, FollowUpsView:94/101/107/115, HomeView:164/171/176/225, InteractionsView:81/86, RiskListView:68, SalesView:84/90, StockView:61, UsersView:57, GraphDetailPanel:116, SalePanel:74, SyncIssuesPanel:72/84 (22 sites).

API:

| Classes | Now in | Problem | Belongs in | Evidence |
|---|---|---|---|---|
| 14 tenant endpoint classes | Endpoints\Tenant\ | routing plus EF queries plus rules in lambdas | Endpoints (thin) plus Services\ | e.g. CustomerEndpoints.cs:72 (query inside a handler) |
| CustomerSummary, MobileMatch, HistoryEntry, RiskRow, SaleSummary and other records | inside endpoint files | contracts mixed with routing | Contracts\ | CustomerEndpoints.cs:15, :31, :35; RiskEndpoints.cs:10; SalesEndpoints.cs:16 |
| PersonStatus, HistoryKinds, CustomerSegments | CustomerEndpoints.cs | business constants | Services\ or domain | CustomerEndpoints.cs:24, :38, :50 |
| WeatherForecastController, WeatherForecast | Controllers\, root | template | delete | WeatherForecastController.cs:5-7 |
| Class1 (domain), Class1 (infrastructure) | project roots | template | delete | Aperture.domain/Class1.cs, Aperture.infrastructure/Class1.cs |

## 6. Target client tree

This follows the decision already written in `prompts/02-revision-prompt.md:56-87` (D1). Two changes from the brief come from this audit: ListEditorMode gets its own file (DES-03), and GraphParts goes to Models.
Each view stays a pair, `X.cs` + `X.Designer.cs`. The designer is File 1.

```
Aperture\
├─ Program.cs, App.config, app.manifest, Aperture.csproj       (paths unchanged)
├─ Assets\  Fonts\  Properties\                                (unchanged)
├─ Controllers\                                                (new)
│  ├─ SessionController.cs                    sign-in, sign-out, change password, allowed features (Features)
│  ├─ HomeController.cs                       home, follow-up queue, sync-issue counts
│  ├─ ManageUsersController.cs                UC-01
│  ├─ ManageCustomersController.cs            UC-02
│  ├─ LogCustomerInteractionController.cs     UC-03
│  ├─ RecordCustomerTransactionController.cs  UC-04
│  ├─ GeneratePdfReportController.cs          UC-05
│  ├─ ViewBiDashboardController.cs            UC-06
│  ├─ ManageRetentionActionsController.cs     UC-07
│  ├─ ConfigureStoreSettingsController.cs     UC-11
│  └─ ManageItemAvailabilityController.cs     UC-12
├─ Models\
│  ├─ AuthDtos.cs (was Core\Api\Dtos.cs), CrmDtos.cs, BiDtos.cs, Options.cs, GraphParts.cs, PickItem.cs
│  ├─ Rows\          one row class per list (from the nested Row classes)
│  └─ Offline\       OfflineRow.cs, CachedCustomer.cs, CachedItem.cs
├─ Services\
│  ├─ ApiClient.cs, Session.cs, Features.cs, AppEvents.cs, Lookups.cs
│  └─ Offline\       Offline.cs, OfflineStore.cs
├─ Themes\
│  ├─ Palette.cs, Tints.cs, Shades.cs, Tones.cs, Tokens.cs, Icons.cs     File 2
│  ├─ UiTheme.cs                              File 3: Apply and role styling only
│  ├─ ChartTheme.cs                           StyleChart, ChartTip
│  └─ BiChartKit.cs                           link to ..\Shared\BiChartKit.cs (change Aperture.csproj:79)
└─ Views\
   ├─ Manage Users\                  ManageUsersView, UserPanel
   ├─ Manage Customers\              ManageCustomersView, CustomerPanel, ContactPanel
   ├─ Log Customer Interaction\      LogCustomerInteractionView, LogInteractionPanel, InteractionPanel
   ├─ Record Customer Transaction\   RecordCustomerTransactionView, RecordSalePanel, SalePanel, VoidSaleDialog
   ├─ Generate PDF Report\           GeneratePdfReportView
   ├─ View BI Dashboard\             ViewBiDashboardView, GraphDetailPanel
   ├─ Manage Retention Actions\      ManageRetentionActionsView, RiskListView, ActionsListView, LogActionPanel, ActionPanel
   ├─ Configure Store Settings\      ConfigureStoreSettingsView, ListEditor, ListEditorMode.cs, ListItemDialog, CustomFieldPanel
   ├─ Manage Item Availability\      ManageItemAvailabilityView, ItemPanel, AddItemPanel, CountStockDialog
   └─ Shared\
      ├─ LoginForm, MainShellForm, HomeView, FollowUpsView, SyncIssuesPanel, PlatformPlaceholderView, UiBinding.cs
      ├─ Base\         ViewBase, SidePanelBase, DialogBase, IListHost.cs
      ├─ Dialogs\      ConfirmDialog, ChangePasswordDialog
      ├─ Components\   NewContactBox; Pager, Picker, Chips, Timeline, BigNums, Stars, Veil, TabStrip (from UiKit)
      └─ Debug\        ComponentGallery, GalleryPanel            (Debug builds only; update Aperture.csproj:20-22)
```

Use cases and their folders:

| Use case | Folder | Main view (was) | Status |
|---|---|---|---|
| UC-01 Manage Users | Views\Manage Users | ManageUsersView (UsersView) | built |
| UC-02 Manage Customers | Views\Manage Customers | ManageCustomersView (CustomersView) | built |
| UC-03 Log Customer Interaction | Views\Log Customer Interaction | LogCustomerInteractionView (InteractionsView) | built |
| UC-04 Record Customer Transaction | Views\Record Customer Transaction | RecordCustomerTransactionView (SalesView) | built |
| UC-05 Generate PDF Report | Views\Generate PDF Report | GeneratePdfReportView (ReportsView) | built |
| UC-06 View BI Dashboard | Views\View BI Dashboard | ViewBiDashboardView (DashboardView) | built |
| UC-07 Manage Retention Actions | Views\Manage Retention Actions | ManageRetentionActionsView (RetentionView) | built |
| UC-08 Manage Branches | (none yet) | PlatformPlaceholderView in Views\Shared | not built |
| UC-09 Manage Tenants and Subscriptions | (none yet) | PlatformPlaceholderView in Views\Shared | not built |
| UC-10 View Master Dashboard | (none yet) | PlatformPlaceholderView in Views\Shared | not built |
| UC-11 Configure Store Settings | Views\Configure Store Settings | ConfigureStoreSettingsView (StoreSettingsView) | built |
| UC-12 Manage Item Availability | Views\Manage Item Availability | ManageItemAvailabilityView (StockView) | built |

How panels and dialogs were placed. Each goes with the use case that owns its action. Shared items are opened from several use cases.
- ActionPanel: opened by CustomerPanel, GraphDetailPanel, ActionsListView, FollowUpsView, RiskListView. Goes to UC-07.
- LogActionPanel: opened by CustomerPanel, GraphDetailPanel, RiskListView. Goes to UC-07.
- CustomerPanel: opened from 9 places (CustomersView, DashboardView, HomeView, RiskListView, ActionPanel, ContactPanel, GraphDetailPanel, InteractionPanel, SalePanel). Goes to UC-02, its home.
- ContactPanel: opened by CustomerPanel, CustomersView, SyncIssuesPanel. Goes to UC-02.
- InteractionPanel: opened by CustomerPanel, GraphDetailPanel, ItemPanel, FollowUpsView, HomeView, InteractionsView. Goes to UC-03.
- LogInteractionPanel: opened by CustomerPanel, HomeView, InteractionsView, SyncIssuesPanel. Goes to UC-03.
- RecordSalePanel: opened by CustomerPanel, InteractionPanel, ItemPanel, FollowUpsView, HomeView, SalesView, SyncIssuesPanel. Goes to UC-04.
- SalePanel: opened by CustomerPanel, GraphDetailPanel, HomeView, SalesView. Goes to UC-04.
- VoidSaleDialog: opened by SalePanel. Goes to UC-04.
- GraphDetailPanel: opened by DashboardView. Goes to UC-06.
- ListItemDialog and CustomFieldPanel: opened by ListEditor. Go to UC-11.
- ItemPanel and AddItemPanel: opened by StockView. CountStockDialog: opened by StockView:111 and ItemPanel:159. All go to UC-12.
- UserPanel: opened by UsersView. Goes to UC-01.
- Shared:
  - NewContactBox (nested in UC-03 and UC-04 panels);
  - SyncIssuesPanel (shell and 3 views);
  - ConfirmDialog (3 panels);
  - ChangePasswordDialog (login and shell);
  - FollowUpsView: a queue across UC-03, UC-04 and UC-07, placed in Shared by D1. UC-03 is the alternative.

### 6.1 Spaces in folder names and namespaces

- Spaces in folder names are legal. The paths already contain spaces (`03 Source Code`, `Aperture CRM`), and the scripts and harnesses already quote them.
- VS builds the default namespace of a new item from RootNamespace plus the folder path, and turns each space into `_`. A class added to `Views\Manage Customers\` gets `namespace Aperture_CRM.Views.Manage_Customers`. The same rule made the RootNamespace `Aperture_CRM` from the assembly name `Aperture CRM` (`Aperture.csproj:8-9`).
- Moving a file in Solution Explorer does not change the namespace inside it. Each moved file needs its namespace line edited, in the code-behind and the designer together (a partial class must match). VS 2022 can do this per folder with Sync Namespaces, which uses the same underscore rule.
- **Recommendation: keep the spaced folder names (they match the use-case list word for word) and use the VS default namespaces with underscores everywhere.** New items then get the right namespace automatically, and the IDE0130 rule (namespace matches folder) stays quiet. If the student dislikes underscores, PascalCase folders (`Views\ManageCustomers\`) are equally valid. Do not mix the two styles.
- Edits the namespace change forces:
  - designers that create nested controls by full type name: `LogInteractionPanel.Designer.cs:16`, `RecordSalePanel.Designer.cs:12`, `RetentionView.Designer.cs:11`, `:13`, `StoreSettingsView.Designer.cs:11-17` (the `new` lines and the field declarations);
  - the `using` lines in all 8 harnesses;
  - `Program.cs:21-28` (gallery);
  - the glob at `Aperture.csproj:20-22`;
  - the SubType paths in `Aperture.csproj.user:5-130`.
- No form has a .resx, so there are no resource names to fix.

## 7. API recommendation

**Would the minimal-API layout read as "not MVC"?** To a reader who expects ASP.NET MVC, partly yes.
- There is no controller class besides the template.
- Handlers are lambdas in `Endpoints\` that also run EF queries (for example the query at `CustomerEndpoints.cs:72`).
- But the MVC criterion grades the desktop application (Third Exam, "Desktop Business Application"). The syllabus topic is "MVC Architecture (Models, Views, and Controllers)", with no rule about API controllers.
- The project docs do not ask for API controllers either. DEVELOPMENT.md §13.1 (`:1019-1047`) describes the client layout, and revision prompt D1 says to keep the minimal APIs unless this audit shows controllers are required. It does not.

**Cost of converting to controllers.**
- Scope: 78 minimal-API routes in 18 files.
  - 71 tenant routes in 14 files: Bi 2, Customer 8, FollowUp 1, Interaction 13, Purchase 3, Report 4, Retention 8, Risk 1, Sales 5, Settings 2, Stock 9, StoreList 9, Sync 1, User 5.
  - Auth: 3 routes.
  - Foundation: 2 routes.
  - Diagnostics: 1 route.
  - /ping: 1 route, in `Program.cs:107`.
- Work:
  - about 16 controller classes;
  - every handler rewritten with route attributes, [FromBody] or [FromQuery] binding and ActionResult return types;
  - the group policy at `TenantApi.cs:60` (`RequireAuthorization(Policies.TenantUser)`) moved to [Authorize] attributes;
  - a full retest of all 71 tenant routes through the client.
- Effort L (2-3 days with testing). No rubric gain.

**Recommendation: keep the minimal APIs. Make the separation visible cheaply:**
1. Delete `Controllers\WeatherForecastController.cs` and `WeatherForecast.cs`, and remove `AddControllers` and `MapControllers` (`Program.cs:84`, `:105`). Effort S.
2. Per area, move the EF queries and rules out of the endpoint lambdas into `Services\<Area>Service.cs`, and the records into `Contracts\<Area>Contracts.cs`. Start with the three largest files: CustomerEndpoints (425 lines), InteractionEndpoints (364), SalesEndpoints (333). Handlers become one to three lines. Effort M.
3. Delete `DiagnosticsEndpoints` (temporary, `Program.cs:108-109`). Drop the unused purchase routes but keep `PurchaseEndpoints.ToDto`, which `CustomerEndpoints.cs:390` still uses. Effort S.
4. Add one paragraph to handoff.md: Endpoints = controllers (routes and auth), Services = business logic, Contracts = DTOs, Aperture.infrastructure = data access, Aperture.domain = entities. Effort S.

## 8. Designer blueprint

### 8(a) What each designer declares and what is added at runtime

Column meanings:
- "Declared" counts the controls in the form's own designer. Inherited base controls are not counted.
- "Code-behind adds" and "UiKit adds" are controls created at runtime.
- "Painted" items are drawn, with no control behind them.
- "Grid cols" are DataGridView columns created in code through `UiBinding.ShowRows` (`Core/Ui/UiBinding.cs:34-65`) or local code.

Repeated items:
- Pager = 6 controls (info label, rows label, size combo, spacer, Prev, Next; `UiKit.cs:1680-1700`) plus up to 7 page buttons or "…" labels (`:1805-1835`).
- Filter chips = 1 button per active filter plus "Clear all" (`UiKit.cs:2173`, called at `ViewBase.cs:139`).
- Chips = 1 RadioButton per option (`UiKit.cs:2101`).

GraphParts creates 0 controls on every form. It only does hit-testing and labels for charts (`Core/Ui/GraphParts.cs:36`).

| Form | Base | Written by | Declared | Code-behind adds | UiKit adds | Painted | Grid cols | IC readable | Design-time guard | Opens in VS? (why) |
|---|---|---|---|---|---|---|---|---|---|---|
| ViewBase | UserControl | hand-written | 4 | 0 | 0 | - | - | Yes | IsRuntime `ViewBase.cs:63` on OnLoad `:65-74` | Yes. Plain UserControl base. |
| SidePanelBase | UserControl | p2 (+protected) | 15 | Back button (`:122-133`) | veil and slide-in when shown (`UiKit.cs:3740`, `:3755`) | avatar | - | Yes | IsRuntime `:31`; UiKit only in ShowIn at runtime (`:68`) | Yes. |
| DialogBase | Form | hand-written | 8 | 0 | 0 | - | - | Yes | IsRuntime `DialogBase.cs:21` on OnLoad `:23-30` | Yes. |
| ComponentGallery | Form | p2 | 30 | pill labels (loop) | chips, picker list, KPI and card styling | timeline, big numbers | 5 | Yes | not needed (base is Form) | Yes, in Debug only. It is excluded from Release builds (`Aperture.csproj:20-22`). |
| GalleryPanel | SidePanelBase | p2 | 14 | 0 | chips (2 groups), picker list | timeline | - | Yes | via SidePanelBase | Yes, in Debug only. |
| ChangePasswordDialog | DialogBase | p3 | 10 | 0 | 0 | - | - | Yes | via DialogBase | Yes. |
| ConfirmDialog | DialogBase | p4 | 1 | 0 | 0 | - | - | Yes | via DialogBase | Yes. |
| CountStockDialog | DialogBase | p7 | 9 | 0 | picker list | - | - | Yes | via DialogBase | Yes. |
| ListItemDialog | DialogBase | p8 | 6 | 0 | 2 chips | - | - | Yes | via DialogBase | Yes. |
| VoidSaleDialog | DialogBase | p5 | 4 | 0 | 0 | - | - | Yes | via DialogBase | Yes. |
| LoginForm | Form | p3 (+headline fix) | 18 | 0 | password reveal behavior | brand ring, mark, wordmark | - | Yes | not needed (base is Form) | Yes. |
| MainShellForm | Form | p3 | 30 | ContextMenuStrip, items and separator (`:73-83`); nav buttons, up to 12 (`:171-188`); tile styles rebuilt (`:191-245`) | nav and tile styling | avatar, bell, mark, wordmark, plan bar, nav icons | - | Yes | not needed (base is Form) | Yes, but the sidebar shows no nav buttons, because they are built in code. |
| ActionPanel | SidePanelBase | p12 | 13 | 0 | 3 chips | key values | - | Yes | via SidePanelBase | Yes. |
| AddItemPanel | SidePanelBase | p7 | 12 | 0 | 0 | - | - | Yes | via SidePanelBase | Yes. |
| ContactPanel | SidePanelBase | p4 | 15 | per custom field: label, editor (chips, combo, date or textbox) and error label (6 creation sites) | chips for custom fields (data-driven) | - | - | Yes | via SidePanelBase | Yes. The custom-field area is empty. |
| CustomFieldPanel | SidePanelBase | p8 | 14 | 0 | 4 chips | - | - | Yes | via SidePanelBase | Yes. |
| CustomerPanel | SidePanelBase | p4 | 16 | 0 | 6-7 chips | 2 key-value blocks, summary, timeline | - | Yes | via SidePanelBase | Yes. |
| GraphDetailPanel | SidePanelBase | r3 | 11 | 0 | pager | - | 29 | Yes | via SidePanelBase | Yes. |
| InteractionPanel | SidePanelBase | p6 | 13 | 0 | 0 | key values, timeline | - | Yes | via SidePanelBase | Yes. |
| ItemPanel | SidePanelBase | p7 | 9 | 0 | 0 | summary, 2 timelines | - | Yes | via SidePanelBase | Yes. |
| LogActionPanel | SidePanelBase | p12 | 23 | 0 | 13 chips | - | - | Yes | via SidePanelBase | Yes. |
| LogInteractionPanel | SidePanelBase | p6 | 39 (includes NewContactBox) | 0 | 4 + 3 chips, 2 picker lists, segmented styling | stars | - | Yes | via SidePanelBase; nested NewContactBox constructor only calls InitializeComponent | Yes. |
| NewContactBox | UserControl | p6 | 8 | 0 | 0 | - | - | Yes | not needed (constructor only calls InitializeComponent) | Yes. |
| RecordSalePanel | SidePanelBase | p5 | 25 (includes NewContactBox) | per sale line: Panel, ComboBox, 2 TextBox, Button (5 creation sites) | 4 chips, picker list | - | - | Yes | via SidePanelBase | Yes. The lines area is empty. |
| SalePanel | SidePanelBase | p5 | 11 | 0 | 0 | key values | 3 (`SalePanel.cs:44-52`) | Yes | via SidePanelBase | Yes. |
| SyncIssuesPanel | SidePanelBase | r1 | 5 | 0 | 0 | - | 4 (2 grids) | Yes | via SidePanelBase | Yes. |
| UserPanel | SidePanelBase | p8 | 20 | 0 | 2 chips | key values | - | Yes | via SidePanelBase | Yes. |
| ActionsListView | ViewBase | p12 | 13 | 0 | pager, filter chips, search and segmented styling | - | 7 | Yes | via ViewBase; constructor subscribes AppEvents (`:37-42`) | Yes. |
| CustomersView | ViewBase | p4 | 14 | 0 | pager, filter chips, search styling | - | 6 | Yes | via ViewBase | Yes. |
| DashboardView | ViewBase | p13 | 82 (includes 6 FormsPlot) | ToolTip on every load (`:159`) | 5 chips, chart tip, 7 KPI and 6 card styling, chart styling (`UiKit.cs:3893`) | KPI trends | - | Yes | via ViewBase | Likely yes. The 6 FormsPlot surfaces may render blank or show an error, because ScottPlot 5 draws through SkiaSharp native code inside devenv. Uncertain; verify. |
| FollowUpsView | ViewBase | p6 | 30 | 0 | segmented styling | - | 7 per grid, 4 grids (`:77-84`) | Yes | via ViewBase | Yes. |
| HomeView | ViewBase | p4 | 22 | 0 | 0 | big numbers | 5 + about 3 (2 grids, `:94-106`) | Yes | via ViewBase | Yes. |
| InteractionsView | ViewBase | p6 | 14 | 0 | pager, filter chips | - | 6 | Yes | via ViewBase | Yes. |
| ListEditor | ViewBase | p8 | 11 | 0 | pager, filter chips | - | 12 across 4 modes | Yes | via ViewBase; constructor subscribes AppEvents (`:25-30`) | Likely no. `enum ListEditorMode` (`:16`) comes before the class (`:23`), so VS reports that the class is not the first in the file. |
| PlatformPlaceholderView | ViewBase | hand-written | 2 | 0 | 0 | - | - | Yes | via ViewBase | Yes. |
| ReportsView | ViewBase | p8 | 19 | 0 | 1-2 + 4 chips | - | - | Yes | via ViewBase | Yes. |
| RetentionView | ViewBase | p12 | 5 (includes RiskListView, ActionsListView) | 0 | 0 | - | - | Yes | via ViewBase; nested constructors subscribe AppEvents | Yes. Nested lists show their own designers. |
| RiskListView | ViewBase | p12 | 10 | 0 | pager, filter chips | - | 5 | Yes | via ViewBase; constructor subscribes AppEvents (`:36-41`) | Yes. |
| SalesView | ViewBase | p5 | 15 | 0 | pager, filter chips | - | 7 | Yes | via ViewBase | Yes. |
| StockView | ViewBase | p7 | 12 | 0 | pager, filter chips | - | 5 | Yes | via ViewBase | Yes. |
| StoreSettingsView | ViewBase | p8 | 53 (includes 4 ListEditor) | 0 | 0 | - | - | Yes | via ViewBase | Yes. Nested ListEditor instances come from the compiled type, so the enum issue does not block this screen. |
| UsersView | ViewBase | p8 | 11 | 0 | pager, filter chips | - | 5 | Yes | via ViewBase | Yes. |

**Answer to (a): no.**
- 696 controls are declared across the 42 designers.
- Not declared:
  - every list's grid columns: 13 product forms;
  - every pager: 9 forms;
  - all chips: 11 product forms;
  - filter chips: 8 views;
  - the nav buttons;
  - the custom-field editors;
  - the sale lines;
  - the Back button.
- Painted, with no control: timeline, big numbers, stars, key values, summary, plan bar and brand marks.
- Of these, only the custom-field editors and the sale lines really depend on data. The rest are fixed and could be declared.

### 8(b) Is InitializeComponent designer-readable?

Yes, for all 42.
- The generator emits only statements the designer's code parser reads: `this.x = new T()`, property sets, `Controls.Add`, event `+=`, `SuspendLayout`/`ResumeLayout`, `ColumnStyles`/`RowStyles.Add`, and `SetColumnSpan`/`SetRowSpan` (`tools/designer/gen_designer.py:23-102`). There are no loops, helper calls or lambdas.
- Types are System.Windows.Forms types, `ScottPlot.WinForms.FormsPlot`, or project types written with their full name (`gen_designer.py`: a name without a dot gets the System.Windows.Forms prefix).
- The two post-processes change only a string literal (`p3_designer.py:113-117`) and field modifiers (`p2_designer.py:40-42`).
- The three hand-written designers (ViewBase, DialogBase, PlatformPlaceholderView) are plain too.
- One expected effect: styling is applied only at runtime by role strings in `Tag`, so the canvas shows default gray controls. That is by design (revision prompt D2: no design-time styling).

### 8(c) Do custom bases and controls guard design time?

Mostly yes.
- All three bases are concrete and partial, with parameterless constructors. That matters because the designer instantiates the base class, not the designed class.
- All three bases guard runtime work with `IsRuntime => !DesignMode && LicenseManager.UsageMode != LicenseUsageMode.Designtime` (`ViewBase.cs:63`, `SidePanelBase.cs:31`, `DialogBase.cs:21`). OnLoad applies UiKit and does the first load only at runtime (`ViewBase.cs:65-74`, `DialogBase.cs:23-30`). SidePanelBase applies UiKit only in ShowIn (`:68`). The SidePanelBase constructor holds only lambdas (`:23-29`).
- Every Forms class has a parameterless constructor (for example `CustomerPanel.cs:35`, `RecordSalePanel.cs:42`, `CountStockDialog.cs:22`), so none fails for lack of a default constructor.
- The custom controls that sit inside other designers are NewContactBox, ListEditor, RiskListView and ActionsListView. Their own constructors do run at design time.
  - NewContactBox only calls InitializeComponent.
  - The three list views also subscribe to `AppEvents.Changed` without a guard (DES-06). This is harmless but untidy.
- UiKit is never called at design time. Its runtime-only ChartTip control (`UiKit.cs:3972`) is never placed in a designer.

### 8(d) Prediction summary

- 40 of 42 designers should open cleanly, once the project has been built in the Debug configuration. ComponentGallery and GalleryPanel are compiled only in Debug.
- ListEditor will likely fail (DES-03).
- DashboardView will likely open, but its 6 charts may not render at design time (DES-05).
- Every screen will look unstyled and partly empty for the reasons in 8(a).

### 8(e) Which script writes which designer file

| Script | Designer files it overwrites |
|---|---|
| `p2_designer.py` | SidePanelBase (`:36`, then fields set to protected `:40-42`), ComponentGallery (`:77`), GalleryPanel (`:101`) |
| `p3_designer.py` | LoginForm (`:39`, headline fix `:113-117`), MainShellForm (`:86`), ChangePasswordDialog (`:108`) |
| `p4_designer.py` | CustomerPanel (`:40`), ContactPanel (`:63`), ConfirmDialog (`:68`), CustomersView (`:88`), HomeView (`:129`) |
| `p5_designer.py` | RecordSalePanel (`:54`), SalePanel (`:75`), VoidSaleDialog (`:85`), SalesView (`:111`) |
| `p6_designer.py` | NewContactBox (`:31`), LogInteractionPanel (`:79`), InteractionPanel (`:100`), InteractionsView (`:119`), FollowUpsView (`:144`) |
| `p7_designer.py` | StockView (`:32`), ItemPanel (`:50`), CountStockDialog (`:68`), AddItemPanel (`:90`) |
| `p8_designer.py` | UsersView (`:42`), UserPanel (`:73`), ListEditor (`:90`), ListItemDialog (`:102`), CustomFieldPanel (`:123`), StoreSettingsView (`:191`), ReportsView (`:220`) |
| `p12_designer.py` | RiskListView (`:45`), ActionsListView (`:57`), RetentionView (`:73`), LogActionPanel (`:107`), ActionPanel (`:126`) |
| `p13_designer.py` | DashboardView (`:90`) |
| `r1_designer.py` | SyncIssuesPanel (`:18`) |
| `r3_designer.py` | GraphDetailPanel (`:28`) |
| none (hand-written) | ViewBase, DialogBase, PlatformPlaceholderView |

That is 39 generated files plus 3 hand-written ones.

What this means for drag-and-drop editing:
- Each script rewrites the whole file (`gen_designer.py:100-102`). Anything the student changes in the designer is lost on the next run of that script. Today the student cannot safely use both.
- When the VS designer saves, it re-serializes the file in its own order and format. Script output and designer output will never match again after the first save, so the scripts cannot be "kept in sync".
- The scripts hard-code the old `Forms\...` paths, the old namespaces and an absolute ROOT (`gen_designer.py:4`). After the move they write into the wrong place (DES-04). They also only work on this PC.
- All 39 generated files match the scripts today (in-memory run). Retiring the scripts now loses no work.
- **Direction:** retire the scripts before the move, then treat the designer as the blueprint (`prompts/02-revision-prompt.md:89-96`, D2).

### 8(f) Why the student could not find the blueprint

1. The blueprint is Python. 11 scripts in `tools\designer` produce 39 designer files, and `handoff.md:40-41` says to edit the script, not the designer.
2. The UI Guide says the opposite. It names File 1 as the designer and says "You drag and drop the screen in the designer", and its mock shows grid columns in the designer (`01 Documentation\Aperture CRM UI Guide.html`, lines ~551-654). The student followed the guide and looked in the designer.
3. The designer canvas looks unfinished.
   - Grid columns, pagers, chips, filter chips, nav buttons, custom-field editors and sale lines are created in code.
   - Timeline, big numbers, stars, key values, summary, plan bar and brand marks are painted.
   - Colors arrive only at runtime.
4. The missing parts live in `Core\UiKit.cs` (4031 lines). The docs call it the "styler" and say it never holds layout, so nobody would look there for layout.
5. The docs also disagree on File 2. `handoff.md:42` names Palette, Tokens and Icons; the UI Guide names Palette, Tints, Tones and Shades. That adds to the confusion about which three files make a screen.
6. In Solution Explorer each `X.Designer.cs` is collapsed under `X.cs`, and double-clicking `X.cs` opens the canvas, not the code. This is normal VS behavior, but with points 1-4 it hides where the screen is really defined.

## 9. Stray, duplicate, template and unused files

| Item | Kind | Evidence | Action |
|---|---|---|---|
| `Aperture\CustomersView.cs`, `InteractionsView.cs`, `SalesView.cs` | stubs (55 bytes, 2 using lines, no type), same names as real views | `Aperture/CustomersView.cs:1-2` | delete |
| `Aperture.api\Controllers\WeatherForecastController.cs`, `Aperture.api\WeatherForecast.cs` | template, still mapped | `WeatherForecastController.cs:5-7`; `Program.cs:84`, `:105` | delete; remove AddControllers and MapControllers |
| `Aperture.domain\Class1.cs`, `Aperture.infrastructure\Class1.cs` | template | file names | delete |
| `Aperture.api\Endpoints\DiagnosticsEndpoints.cs` (diag/chart-check) | temporary | `Program.cs:108-109` ("temporary") | delete once the R5 chart check is done |
| PurchaseEndpoints routes (3), tenant/products, auth/me, companies, company-databases | routes the client never calls | `PurchaseEndpoints.cs:20-23`; client grep finds no caller | drop the purchase routes (keep `ToDto`, used at `CustomerEndpoints.cs:390`); keep the platform routes only if UC-09 is planned, and say so in a comment |
| `PurchasePage`, `ProductItem`, `PurchaseResult`; `CustomerDetail.Purchases` | unused DTOs and property | `CrmDtos.cs:16`, `:75`, `:220`, `:138` | delete |
| `Aperture.api\Aperture.api.http` | stale requests (old routes, companyCode logins); password fields at lines 18 and 30; hosted database server names at lines 88 and 103 (values not printed) | file lines | rewrite with current routes and placeholder values |
| `03 Source Code\Core\BrandTheme.cs`; `03 Source Code\Models\Palette.cs`, `Shades.cs`, `Tints.cs`, `Tones.cs` | October drafts outside the solution, namespace `ApertureCRM.*`, dated 2026-10-26; duplicate the theme classes | file headers | move to `_archive` |
| `Aperture CRM - First Lab Guide.docx`, `FIRST-LAB-RUNBOOK.md` (APP root) | documents inside the source folder | APP root listing | move to `01 Documentation` |
| `Aperture CRM.slnLaunch.user`, `Aperture\Aperture.csproj.user`, `Aperture.api\Aperture.api.csproj.user` | per-user VS files; the client one lists old `Forms\` paths | `Aperture.csproj.user:5-130` | leave out of the submission; delete stale entries after the move |
| `publish\api-r5-chartcheck.zip` (71 MB) and `publish\` | build output | APP root listing | delete or move out of the source folder |
| `ui-check\`, `audit\` (APP root) | working folders | APP root listing | move out of the source folder |
| `dotnet-tools.json` (APP root) | local tool manifest | APP root listing | keep only if it pins dotnet-ef for migrations |
| `tools\behtest`, `tools\p13beh`, `tools\p14beh` | broken harnesses (output folders missing) | `BehTest.csproj:10`, `P13Beh.csproj:10`, `P14Beh.csproj:10` | archive, or repoint to `$(AppBin)` like `P15Shot.csproj:10` |
| `tools\designer\*.py` (12 files) | generators that overwrite designers | `gen_designer.py:4`, `:100-102` | retire to `tools\_retired\designer\` before the move |
| `Aperture\Forms\Debug\*` | Debug-only gallery; legitimate | `Aperture.csproj:20-22`; `Program.cs:21-28` | keep; move to `Views\Shared\Debug` and update the glob |
| Duplicate rules: mobile (ContactPanel:228, NewContactBox:49), FirstName (ItemPanel:169, UserPanel:184), receipt title (CustomerPanel:108, Lookups:104) | duplicated code | file:line | one copy each (STR-05) |
| Client DTO copies of API records | duplicated contracts | `CrmDtos.cs:85`, `:346`, `:475`, `:485`, `:498` against `CustomerEndpoints.cs:15`, `:31`, `:35`, `RiskEndpoints.cs:10`, `SalesEndpoints.cs:16` | optional shared contracts (STR-14) |
| Stale comment naming ControlStyler | dead reference | `UiBinding.cs:25` | fix |
| ToolTip created per load | small leak | `DashboardView.cs:159` | one ToolTip in the designer |

## 10. Remediation order (tech-debt scoring)

Priority = (Impact + Risk) x (6 - Effort), with Effort S=2, M=3, L=4. Phases are ordered so that no step breaks the next one.

| Phase | Items | Score | Why this order |
|---|---|---|---|
| 0. Same day | DES-04 retire generators (28), STR-09 MessageBox (28), DES-03 enum (24), STR-07 templates and stubs (24), STR-12 unused code and .http (16), STR-17 (12) | 12-28 | All S. Retiring the generators first makes the move safe. |
| 1. Folder move | STR-03 use-case folders (24), STR-02 Models and Themes (24), STR-04 split Core (18), STR-08 harness updates (18), STR-15 and STR-16 clutter | 18-24 | Apply `B-path-table.csv` in one commit; build Debug and Release; fix the 5 live harnesses. |
| 2. Controllers | STR-01 (20), STR-05 (18), STR-10 (12) | 12-20 | One controller per use case. Views keep handlers and binding only. Start with UC-02, the most-used screen. |
| 3. Designer as blueprint | DES-01 (24), DES-02 (14), STR-06 (12), DES-07 (9), DES-05 and DES-06 | 9-24 | Turn the pager, chips and timeline into UserControls; declare grid columns and nav buttons; update handoff.md and the UI Guide. |
| 4. Optional | STR-11 API services (12), STR-14 shared contracts (9), STR-13 (8) | 8-12 | Only if time remains; no rubric gain. |

Impact/Risk used for the scores:
- STR-01: 5/5. STR-02 and STR-03: 4/4. STR-04, STR-05 and STR-08: 3/3. STR-06: 3/3. STR-07: 3/3. STR-09: 3/4.
- STR-10, STR-11 and STR-12: 2/2. STR-13: 1/1. STR-14 and STR-17: 1/2.
- DES-01: 4/4. DES-02: 4/3. DES-03: 3/3. DES-04: 3/4. DES-07: 2/1.
- STR-01 scores lower than the S items only because of its effort. It is still the only Blocker, and phase 2 exists for it.

## 11. About B-path-table.csv

- One row per file under `Aperture\Forms`, `Aperture\Core` and `Aperture\Models` (103 rows). Also covered: the 3 root stubs, Program.cs, Aperture.csproj, Aperture.csproj.user, the BiChartKit link, App.config, app.manifest, Assets (3), Fonts (7) and Properties (5). 127 rows in all. The column check passed: 6 fields per row.
- "new class name (if renamed)" is filled in only for the 9 main views and for UiKit (its styler part becomes UiTheme). Every other class keeps its name.
- How to read the "harnesses or scripts that break" column:
  - `class:` lists the tools that use the class by name.
  - `ns <namespace>:` lists the harnesses that import the file's current namespace. Each of those `using` lines fails once the last type leaves that namespace.
  - `script:` gives the generator line that writes the designer file.
  - The 4 SQL .ps1 scripts and the helper .py and .ps1 files in `tools\p14beh`, `tools\p15shot` and `tools\r4shot` reference no client class or path, so they do not break.
- Control and handler names that the harnesses look up by string stay unchanged in this plan. Keep them.
