# Phase 4: speed (2026-12-06 to 2026-12-07)

Commits `0dea776` to `8cb6583` on `main` (13 commits), starting from the end of phase 3 at `a9e0f28`. The checks ran against the scratch builds (`tools\checks\Build-All.ps1`), a test API on `https://localhost:7199` and, for comparisons, the build of `acb8171` (end of task 4.5) on `https://localhost:7198`, signed in as demo users. The user's own app, API and `bin` folders were not touched.

The API still runs on the laptop, so every SQL statement crosses the internet to MonsterASP. Tonight one round trip took 277-450 ms. That is the floor every number below sits on: a request can't be faster than its longest chain of statements times about 277 ms. Hosting the API next to the databases (`docs\HOSTING.md`) removes most of it; publishing is the user's decision.

## Timings: before and after

`api-timings-summary.txt` (after, 2026-12-07 06:24) against `..\phase-4-before\api-timings-summary.txt` (before, 2026-12-06 19:12). Both are `audit\timings\Measure-Api.ps1`, manager2, 5 runs, run 1 cold after an API restart. Medians unless the row says otherwise.

| Request | Before | After | Statements after | Target | Met? |
|---|---|---|---|---|---|
| Sign-in | 1674 ms | 791 ms | 2 | 0.9 s | yes |
| Home (one request; was 10 calls) | 4795 ms for the 10 together | 1135 ms warm, 3109 ms cold | 8 | 2 s warm, 4 s cold | yes |
| Shell badge (follow-up counts only) | 3280 ms (size=1) | 389 ms | 1 | 0.7 s | yes |
| Follow-ups, size=1 (old callers) | 3280 ms | 1102 ms | 5 | 0.7 s | no: see below |
| Needs you today (size 8) | 3209 ms | 1064 ms | 5 | 1.5 s | yes |
| bi/summary, last 12 months | 12274 ms (14458 cold) | 2215 ms | 18 on 3 contexts | 3 s | yes |
| Customers list page 1 | 1022 ms | 548 ms | 2, read together | 0.75 s | yes |
| Sales list page 1, This month | 1243 ms | 694 ms | 2 | none | |
| Offline customers pages 1 / 2 / 3 | 1300 / 1668 / 1715 ms | 1126 / 1146 / 1993 ms | 2 each | none (the refresh is the target) | |

Other done-when checks, from the task evidence folders:

| Check | Before | After | Target | Met? | File |
|---|---|---|---|---|---|
| Offline refresh after Home | ran during Home | 0.79 s, after Home finishes | 2.5 s | yes | `task-4.5\` |
| Customer side panel | 3.37 s | 0.94 s (one request) | 1.5 s | yes | `task-4.6\customer-panel-vs-acb8171.txt` |
| Users list | 4-5 statements | 1 statement | 1 statement | yes | `task-4.6\users-assignees-vs-acb8171.txt` |
| API listening after start | 12.5-21 s | 0.87-1.07 s | 2 s | yes | `task-4.6\listening-same-copy-3-starts.txt` |
| First Home after a restart | 5.1 s against 0.92 s warm | 1.48 s against 1.13 s warm (pools open) | within about 1 s of warm | yes, with a condition: see below | `task-4.6\startup-after-*.txt` |
| 20-item offline upload | 76.3 s, 172 statements | 9.8 / 10.2 / 11.1 s, 54 statements | 10 s | at the edge: see below | `task-4.6\sync-vs-acb8171.txt` |
| 2-line sale | 2.38-3.17 s, 6 statements (`task-4.4\time-sale-7198.txt`) | 1.41-1.81 s, 3 statements | 1.5 s | at the edge: see below | `task-4.4\time-sale-7199.txt` |
| Answers gzip-compressed | no | Home 43%, customers 23%, bi/summary 38% of the JSON; sign-in left plain | compressed | yes | `task-4.8\compression.txt` |

### The targets not met, from the network floor

- **Follow-ups, size=1: 1102 ms against 0.7 s.** The client no longer calls it: the shell badge and Home use `countsOnly=true` (389 ms, 1 statement). The size=1 form stays for old callers and still reads its one-row pages: 5 statements, at least 3 in a row, so about 0.85 s is the floor.
- **First Home right after a restart: 3109 ms cold against 1135 ms warm.** Opening a new connection to the hosted database takes 1.3-2.1 s. The API now opens each store's pool as soon as it starts listening, so a sign-in that comes 10-15 s after the start finds them open (1.48 s against 1.13 s warm). V-time signs in at once, before the pools are open, so its cold run still pays for the connections.
- **20-item upload: 9.8-11.1 s against 10 s.** It went from 172 statements to 54, run in up to 4 lanes at once. The longest lane is about 27 round trips, which is 7.5 s at 277 ms; tonight's 330-450 ms statements put it at the edge. Sales take turns from the receipt check to the commit, because in parallel the serializable receipt checks deadlocked.
- **2-line sale: 1.41-1.81 s against 1.5 s.** 3 statements plus the transaction's begin and commit is 5 round trips, which is 1.39 s at 277 ms. On a 300 ms night it passes; on a 350 ms night it doesn't.

Every one of these drops to tens of milliseconds once the API runs on MonsterASP next to the databases.

## What changed

| Task | Commit(s) | Change |
|---|---|---|
| 4.1 PERF-16 | `0dea776` | One log line per request with its time and SQL statement count |
| 4.2 PERF-04 | `c6e6c81` | Each store's database location and settings cached 10 minutes |
| 4.3 PERF-01, PERF-07 | `25d41d6` | bi/summary from 39 statements to 18, on three contexts at once |
| 4.4 PERF-02, 05, 12, 13, 14, 20 | `61ea28d` | Home in one request; follow-up counts in one statement; a sale's lines saved together |
| 4.5 PERF-03, PERF-19 | `acb8171` | Offline copy refreshes after the first screen, in one parallel pass, with a new `customers/picks` route |
| 4.6 PERF-06, 18, 21 | `4f4b140` | Sign-in in 2 statements; the seed check after listening; pools opened ahead of the first screen |
| 4.6 PERF-09, PERF-10 | `e8a5b02` | Users list in 1 statement; customer panel in one request |
| 4.6 PERF-11 | `3cda1d1` | Offline upload in parallel lanes, fewer statements per item |
| 4.6 PERF-15 | `37d0ea3` | Migration `PerfIndexes` (dates and per-customer purchases), applied to tenants A, B and C |
| 4.6 PERF-17 | `0d1b68d` | Each view styled once; offline counts in one SQLite statement, off the UI thread |
| 4.7 Appendix E2 | `755fd45` | `StoreClock` for "today" in the API; migration `StoreDateInRiskView`, applied to A, B and C |
| 4.8 PERF-08 | `7839828` | Compressed answers, client HTTP settings, `docs\HOSTING.md`, `App.Release.config` |
| 4.6 PERF-04 follow-up | `8cb6583` | Customers list count and page read at the same time |

## Checks at phase close

| Check | Result | File |
|---|---|---|
| Build, Debug and Release | 0 errors, the baseline CS0618 warning only; the Release `.exe.config` comes from `App.Release.config` | `build-debug-api.txt`, `build-debug-client.txt`, `build-release.txt` |
| bi/summary and lists vs `acb8171` (V-numbers) | 0 differences. Every task group also had 0 against the build before it | `v-numbers-vs-acb8171.txt`, `task-4.*\v-numbers-*.txt` |
| Regression | 18 of 19, the baseline "date filter (This month)" failure only (same as phase 0) | `regression-phase4.txt` |
| r1beh, full offline flow | 20/20 | `task-4.5\harness-r1beh.txt` |
| navbeh | passes; no follow-ups call when a screen opens | `task-4.4\harness-navbeh.txt`, `task-4.5\harness-navbeh.txt` |
| Index plans on tenants A and B | Index Seek for every query except the Feedback average (reads Rating); tenant C has no rows | `task-4.6\plans-perfindexes-*.txt` |
| Days since the last sale, store date | 74 days became 75 at 06:06 Philippine time (the database's own clock was still on 6 December) | `task-4.7\days-since-last.txt` |

V-numbers can't show the risk view's change against `acb8171`, because the view lives in the database and both builds read the same one. `days-since-last.txt` shows it instead.

Test rows the checks added to tenant B (the sync timing contacts, the timing sales, Check-Fld01's contacts) were backed up and removed with the scripts in `database\cleanup\`.

## Still open

- Taking the `daysSinceLast` reading after 07:00 Philippine time. The view now counts from the store's date, so it should stay at 75.
- Publishing the API to MonsterASP is the user's decision. After it, the hosted address goes in `Aperture\App.Release.config`, and the user runs `Measure-Api.ps1 -Api https://<site>/` themselves.
- `history` for a customer is still paged in memory, not in SQL (a timeline is tens of rows; ruling in the ledger).
- The `CustomerName` index waits for task 6.1, when phase 6 limits the name's length.
- Carried from phase 3: the designer round trip, STR-16 and the UI Guide's paths, and deleting the old `.http` backup.
