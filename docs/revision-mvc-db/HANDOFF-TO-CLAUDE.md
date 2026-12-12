# Handoff to Frontend / Client Agent (`HANDOFF-TO-CLAUDE.md`)

**From:** Backend & Database Revision (`04-mvc-database-revision.md`, Phases R0–R9, tag `mvcdb-done`)
**To:** Claude (WinForms client owner) & Project Owner
**Date:** 2026-12-12

---

## 1. What the Client Needs to Change

**Nothing.**

- **API contract unchanged:** All **104 routes**, HTTP methods, query parameters, status codes, `ProblemDetails` error keys, and JSON payload shapes are identical to `mvcdb-start` (except the approved R1b removal of `Customers.Address`, already absorbed by the client).
- **04b Addendum already integrated:** Your client-side refactor (removing `Aperture\Controllers\` and moving the 16 use-case clients into `Aperture\Views\<Use Case>\*Client.cs`) is fully documented in `docs\ARCHITECTURE.md`, reflected in `docs\revision-mvc-db\REPORT.md` and `LAB-DOC-CHANGES.md`, and enforced by **Rule 7** of `tools\checks\Check-Layers.ps1` (**7/7 PASS**).
- **Client build verified:** `tools\checks\Build-All.ps1` builds `Aperture` cleanly to the scratch `OutDir` with 0 errors and only the 1 pre-existing baseline warning (`CS0618 ChartTheme.cs:110`).
- **One note on `Invoke-Regression.ps1`:** `BehTest.exe` currently reports **16 of 18** (matching R6/R7/R8) because of the known baseline `date filter (This month)` and the `LogInteractionPanel` crash at `tools\behtest\Program.cs:120` caused by parallel UI redesign work in `Aperture\`.

---

## 2. Docs That Are Now Stale (Historical Snapshots)

The backend revision did not rewrite historical phase logs. The following documents predate the R2–R9 MVC & Database revision (and the 04b client `*Client.cs` move) and should be read as historical context only:

| File | What Is Stale | Current Source of Truth |
|---|---|---|
| `handoff.md` (root) | Layout section (lines 25–45) still describes `.NET 10 minimal APIs`, `Aperture.domain: entities`, `Aperture\Controllers\`, and old `database\` paths. | `docs\ARCHITECTURE.md` & `Aperture.infrastructure\Database\README.md` |
| `docs\backend\CRM_ARCHITECTURE_PLAN.md` | Predates MVC controllers, repositories, and R6/R7 normalized schema. | `docs\ARCHITECTURE.md` & `docs\revision-mvc-db\REPORT.md` |
| `docs\backend\BASELINE.md` | Records pre-revision Phase 0 paths (now has a header note pointing to `Aperture\Views\<Use Case>\*Client.cs`). | `docs\ARCHITECTURE.md` & `docs\revision-mvc-db\REPORT.md` |
| `docs\backend\FRONTEND-HANDOFF.md` | Route contract is still accurate, but internal file-path citations still mention `Endpoints\*.cs` instead of `Controllers\*.cs`. | `docs\ARCHITECTURE.md` & `Aperture.api\Controllers\` |
| `docs\revision-mvc-db\PLAN.md` (§7 M9 row) | Written in R1 before the 04b Addendum removed `Aperture\Controllers\`. | `docs\ARCHITECTURE.md` (§4) & `docs\revision-mvc-db\REPORT.md` |
| `01 Documentation\LAB-REQUIREMENTS.md` | Conceptual names (`ApertureCRM_Master`, `Tenants`, `Items`, `ItemStock`, `ComplaintSlaDays`, `AssignedTo`, etc.) not edited directly per rules. | Paste-ready updates in `docs\revision-mvc-db\LAB-DOC-CHANGES.md` |
| `FIRST-LAB-RUNBOOK.md` | Mentions legacy `database\seed\` paths (now moved to `Aperture.infrastructure\Database\Seed\`). | `Aperture.infrastructure\Database\README.md` & `tools\Seed-Tenant*.ps1` |

---

## 3. Suggested Submission Zip Exclusion List (User Decides)

All one-off database cleanup scripts (12) and table backups (62, including the 41 R7 rollback backups) were already archived outside the repository to `..\99 Archive\database-cleanup-and-backups\`, and the root `database\` folder has been removed.

Before zipping the `Aperture CRM` source folder for final lab submission, consider leaving out these **working/agent/build-output** folders and files (currently present at the repo root — you decide what to keep or omit):

| Path | What It Is | Recommendation |
|---|---|---|
| `prompts\` | AI revision prompt files (`03-backend-handoff.md`, `04-mvc-database-revision.md`, etc.) | **Exclude** from submission zip |
| `audit\` | Working audit scratch/output folder | **Exclude** from submission zip |
| `ui-check\` | Large screenshot captures from UI verification passes | **Exclude** from submission zip |
| `.superpowers\` | Local agent tooling state | **Exclude** from submission zip |
| `scratch\` | Local scratch files | **Exclude** from submission zip |
| `publish\` | Local compiled publish artifacts | **Exclude** from submission zip |
| `.vs\` | Visual Studio local user cache | **Exclude** from submission zip |
| `SESSION_HANDOFF.md` | Working cross-session agent handoff notes | **Exclude** from submission zip |
| `handoff.md` | Historical build-session handoff (superseded by `docs\ARCHITECTURE.md` & `REPORT.md`) | **Optional** — exclude or archive |
| `Aperture CRM.slnLaunch.user` | Local Visual Studio launch profile | **Optional** — exclude |

**Keep in the submission zip:**
- `Aperture CRM.slnx`, `Aperture\`, `Aperture.api\`, `Aperture.domain\`, `Aperture.infrastructure\` (including `Database\` with `README.md`, `ERD.md`, `DATA-DICTIONARY.md`, `NORMALIZATION.md`, `Scripts\`, `Seed\`, `Maintenance\`), `Shared\`, `docs\ARCHITECTURE.md`, `docs\revision-mvc-db\REPORT.md` & `LAB-DOC-CHANGES.md`, and `tools\` (excluding `tools\clientbuild\` if populated).
