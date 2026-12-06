# Revision start: baseline (phase 0)

This is the state before any revision, taken on 2026-12-06 at commit `13880dd` ("Baseline before revisions"). Later phases compare their results with these files.

## Build (08:09)

Each project was rebuilt with `dotnet build --no-incremental -c Debug -p:OutDir=<scratchpad>`. Nothing was built into the projects' own `bin` folders.

| Project | Errors | Warnings | File |
|---|---|---|---|
| Aperture.domain | 0 | 0 | `build-domain.txt` |
| Aperture.infrastructure | 0 | 0 | `build-infra.txt` |
| Aperture.api | 0 | 1: CS8604 at `CustomerEndpoints.cs:113` | `build-api.txt` |
| Aperture (client) | 0 | 1: CS0618 at `UiKit.cs:3927` (obsolete `Interaction`) | `build-client.txt` |

These are the same warnings the audit found.

## Regression (08:12)

`tools\behtest` ran against a test API on `https://localhost:7199` (the scratchpad build, `ASPNETCORE_ENVIRONMENT=Development`), signed in as `staff`.

- Result: **18 of 19** (`regression-behtest.txt`). The one failure is "date filter (This month)" with total 0. The audit had the same failure (see UI-03).
- The first run had 7 failures (`regression-behtest-run1-harness-bin-incomplete.txt`). The cause was the harness, not the app: `dotnet build` of `BehTest.csproj` copies only the managed DLLs from `tools\clientbuild`, so the SQLite provider (`SQLitePCLRaw.batteries_v2.dll`, `SQLitePCLRaw.provider.dynamic_cdecl.dll`, `e_sqlite3.dll`) was missing and the offline store threw "You need to call SQLitePCL.raw.SetProvider()". After the whole client build was copied into `tools\behtest\bin\Debug\net472\`, as `tools\r4shot\run.ps1` does, the run matched the audit.

To run it again:
1. Build the client to a scratch folder and copy it to `tools\clientbuild\` (git-ignored).
2. `dotnet build tools\behtest`, then copy `tools\clientbuild\*` into `tools\behtest\bin\Debug\net472\`.
3. Start the API on `https://localhost:7199` and run `tools\behtest\bin\Debug\net472\BehTest.exe`.

## API timings (08:17)

`audit\timings\Measure-Api.ps1 -Api https://localhost:7199/ -User manager2 -Runs 5 -ApiLog <API console log> -Out <this folder>`. The API was restarted just before, so run 1 is cold. Files: `api-timings-summary.txt`, `api-timings-raw.csv`, `api-timings-console.txt`, `api-run-timings.log` (the API's console log for the run, checked for passwords and keys before it was saved).

| Request | Audit median (ms) | Now median (ms) |
|---|---|---|
| Sign in | 1,495 | 1,599 |
| Home's 10 requests together (wall time), warm | 4,473 | 4,468 |
| Home's 10 requests together, cold | 8,245 | 8,324 |
| Follow-ups counts (everyone, size 1) | 3,193 | 3,147 |
| Needs you today (everyone, size 8) | 3,191 | 3,091 |
| Customers list page 1 (25) | 1,000 | 979 |
| Dashboard: bi/summary, last 12 months | 11,524 | 11,385 |

## bi/summary compared with the audit's answer

`bi-summary-baseline.json` (this run) against `audit\timings\bi-summary-baseline.json` (the audit's run at 01:29): the same code and the same dates (2025-12-07 to 2026-12-06), but 105 values differ (`bi-summary-vs-audit.txt`):

- `daysSinceLast` is exactly 1 higher for every customer on graph 6.
- Active customers went from 162 to 161, and at-risk customers from 34 to 35. Graph 6's insight and the at-risk suggestion follow from that.

The cause is the database server's clock. `vw_CustomerRisk` takes today from `CAST(GETDATE() AS date)` (migration `20261123152940_Retention.cs`, line 158). The tenant server runs on UTC+01:00: at 12:04 Philippine time it answered `2026-12-06 05:04 +01:00`. So "today" in the view changes at 07:00 Philippine time. The audit ran at 01:29 (server date Dec 5), this run at 08:17 (server date Dec 6). Between midnight and 07:00 the view is a day behind the API, which uses the laptop's `DateTime.Today`. This answers the audit's Appendix E2. The view counts days with `DATEDIFF(day, ...)`, which counts calendar days, so the rules do compare dates; the date itself comes from the wrong clock. Phase 4 should give the view the store's date instead of reading the server's clock.

The as-of-today values (days since the last purchase, segments, at-risk counts) move with the date. For phase 4's comparison, run the old and the new API on the same day after 07:00, or name these values as expected differences.
