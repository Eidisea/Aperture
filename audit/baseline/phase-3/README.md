# Phase 3: folders by use case, controllers, the designer as the blueprint (2026-12-06)

Commits `305c785` to `c55002c` on `main`, starting from the end of phase 2 at `6af1de2`. The checks ran against the scratch builds (`tools\checks\Build-All.ps1`) and a test API on `https://localhost:7199`, signed in as demo users. The user's own app, API and `bin` folders were not touched.

## What moved

| | Before (`6af1de2`) | After (`c55002c`) |
|---|---|---|
| Client `.cs` files | 107 in 12 folders | 164 in 22 folders |
| Designer files | 42 | 42 (same files, moved; hashes in `designer-hashes-3.7.txt`) |
| Controllers | 0 | 12 in `Aperture\Controllers\` |
| Screen files that call `ApiClient`, `OfflineStore` or a `Lookups` route | 34 of 42 (109 call sites) | 0 of 55 |
| `MessageBox` in client code | 1 (`ViewBase.ShowError`) | 0 (errors show inline on the top bar) |
| `new <Control>` in screen code (not designer) | 28 | 23 (composite components and mode-dependent grid columns) |
| API, domain and infrastructure `.cs` files (no migrations) | 64 | 58 |
| API routes (`Map…` calls) | 78 | 72 |

Git counts 107 files as moved or renamed, 72 as added, 17 as deleted and 25 as modified. Some of the "added" files are moved files that git does not pair with their old path because their content changed a lot (for example `Forms\Views\UsersView.cs` became `Views\Manage Users\ManageUsersView.cs`, and `Core\UiKit.cs` was split into `Themes\UiTheme*.cs` and `Views\Shared\Components\`).

Removed for good: the API template (`WeatherForecastController`, `WeatherForecast`), the two `Class1.cs` stubs, `DiagnosticsEndpoints.cs`, the unused `/tenant/purchases` and `/tenant/products` routes, the client DTOs only they used, and three 2-line stub files in the client's root folder.

## Checks at phase close

| Check | Result | File |
|---|---|---|
| Build, Debug and Release | 0 errors, the baseline CS0618 warning only | `build-debug.txt`, `build-release.txt` |
| Regression | 18 of 19, the baseline "date filter (This month)" failure only (same as phase 0) | `regression-phase3.txt` |
| r3beh | 45/45 (also checks that the side panel's Back button is visible) | `harness-r3beh.txt` |
| r5beh | 33/33 | `harness-r5beh.txt` |
| clickbeh, 150% (DPI 144), posted clicks | 6/6: graphs 1 to 5 open their detail panel, graph 6 opens the customer | `harness-clickbeh.txt` |
| r1beh, full offline flow | 20/20 | `harness-r1beh.txt` |
| r4shot, p15shot at 150% | captured, 0 crash or exception lines | `harness-r4shot.txt`, `harness-p15shot.txt` |
| bi/summary vs `6af1de2` (manager2, last 12 months) | 0 differences | `v-numbers-vs-6af1de2.txt` |
| No screen calls the API, the offline store or a `Lookups` route | none found | (grep in task 3.4) |

## r1beh and tenant B

r1beh's full run uploads a contact, an inquiry and a service sale to tenant B. Before the run, tenant B's bi/summary, list totals, stock and next receipt number were saved (`tenantb-before-r1beh.txt`). After it, the five rows were backed up (`database\cleanup\backup\Backup_TenantB_Phase3Harness.sql`) and `database\cleanup\Cleanup_TenantB_Phase3Harness.sql` removed exactly those IDs. The snapshot taken afterwards (`tenantb-after-r1beh.txt`) is byte-identical to the one before.

## Still open

- The user opens and saves ViewBiDashboardView, ManageCustomersView and one view of their choice in the Visual Studio designer; the saved files are then compared with `designer-hashes-3.7.txt` and git.
- STR-16 (moving the First Lab guide and runbook to `01 Documentation`, deleting `publish\`) and the UI Guide's file paths wait for the user's answer.
