# Phase 2: the three Blockers, and the check scripts (2026-12-06)

Commits `dd33ada` to `f18b62a` on `main`, starting from the plan at `fdda75f`. Each check below ran against a test API on `https://localhost:7199` (the scratch build, `tools\checks\Start-TestApi.ps1`), signed in as a demo user.

## Check scripts (task 2.1)

`tools\checks\`: `Build-All.ps1` (V-build), `Start-TestApi.ps1` / `Stop-TestApi.ps1` (V-api), `Invoke-Regression.ps1` (V-regress), `Invoke-Harness.ps1` (V-harness), `Compare-BiSummary.ps1` (V-numbers), plus `Check-Fld01.ps1`. Build output, logs and test APIs go to `%LOCALAPPDATA%\Temp\aperture-work\revision\` (`APERTURE_SCRATCH` moves it), never into a project's `bin`.

`tools\clickbeh`: posts `WM_LBUTTONDOWN` and `WM_LBUTTONUP` to each graph's chart window (the SKControl inside the FormsPlot), on the real screen, at 150% (the display's own 144 DPI) or 100% (a DPI-unaware window).

## DASH-01: graph clicks (task 2.2)

Done when: a posted (not reflected) click on a mark opens the detail panel for graphs 1 to 5 and the customer for graph 6.

| Run | Result | File |
|---|---|---|
| Before the fix, 150% | 6 FAILED, each "nothing opened" (the SKControl was under every point) | `clickbeh-150-red.txt` |
| After, 150% (DPI 144) | ALL PASSED: GraphDetailPanel for graphs 1 to 5, CustomerPanel "Yna Lagman" for the graph 6 dot | `clickbeh-150-green.txt` |
| After, 100% (DPI 96) | ALL PASSED, same panels | `clickbeh-100-green.txt` |
| r3beh, r5beh (they call the handler by reflection) | 45/45, 33/33 | `harness-r3beh.txt`, `harness-r5beh.txt` |

## FLD-01: + Add contact on tenant B (task 2.3)

Done when: on tenant B, + Add contact inside Record sale saves online and offline, sync accepts it, the customer panel shows "Missing: Camera system", and Details missing lists the contact.

| Check | Before | After |
|---|---|---|
| `Check-Fld01.ps1`: `POST tenant/customers` with `fieldValues: {}` | HTTP 400 "Enter Camera system." | HTTP 201 |
| `Check-Fld01.ps1`: `POST tenant/sync`, a queued contact with `fieldValues: {}` (what the old client queued) | Rejected "Enter Camera system." | Accepted |
| r1beh fld01: + Add contact in Record sale, online | "Enter Camera system." | saved, picked |
| r1beh fld01: the same offline, then the upload | Sync issue "Enter Camera system." | uploaded (IsSynced = 1, server ID) |
| r1beh fld01: "Missing: Camera system" in the panel, listed by Details missing | no contact to check | both |

Files: `r1beh-fld01-red.txt`, `r1beh-fld01-green.txt`. The checks made 6 contacts named "Revision test …" (#219 to #224); `database\cleanup\Cleanup_TenantB_RevisionTests.sql` deleted exactly those 6 (0 field values). The refused offline item from the red run was discarded on this computer and never reached the server.

## DATA-01: Suppliers (task 2.4)

Done when: the tenant table list and the model snapshot have no Suppliers.

- Backed up first: one row per tenant, `database\cleanup\backup\Backup_Tenant{A,B,C}_Suppliers.sql` (`tools\export_table_backup.py`).
- Migration `20261206052349_DropSuppliers` applied to A, B and C with `tools\Update-AllDatabases.ps1` (master had nothing pending). `SELECT name FROM sys.tables WHERE name = 'Suppliers'` returns nothing on all three; each tenant's last migration is `DropSuppliers`; the snapshot has no `Supplier`.

## Phase close

- V-build: 0 errors; the 2 baseline warnings only (CS8604 `CustomerEndpoints.cs`, CS0618 `UiKit.cs`).
- V-regress: 18 of 19, the same "date filter (This month)" failure as phase 0 (UI-03). `regression-phase2.txt`.
- V-numbers: `bi/summary` (manager2, last 12 months) from `fdda75f` on port 7198 and from this build on 7199: 0 differences, the two answers are byte-identical (run at 13:30, after the 07:00 server date change). `v-numbers-vs-fdda75f.txt`.
