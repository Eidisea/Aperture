# Final Round — P0 Summary (Baseline & Inventory)

**Date:** 2026-12-15  
**Base commit:** `570d24d` (tags end at `b3-done`)  
**Mode:** Read-only baseline, inventory, toolchain check, and Section 2 verification.

## 1. Deliverables Written
- `docs\final\p0\git.txt` — git status breakdown, last 10 commits, all tags.
- `docs\final\p0\inventory.csv` — 78 rows covering all top-level items plus one level under `tools\`, `docs\`, and `audit\` (sizes, file counts with/without build caches, tracked counts, cross-references).
- `docs\final\p0\machine.txt` — .NET SDK, local/global tools, `dotnet-ef`, `sqlcmd`, Visual Studio & SSMS MSBuild checks.
- `docs\final\p0\today-check.md` — line-by-line confirmation of Brief Section 2 against live SQL Server schemas and source files.

## 2. Uncommitted Work Left Untouched
`git status --porcelain` has **259 pre-existing entries** (from the 2026-12-15 actor/package/use-case folder move and harness updates):
- `59 R ` (staged renames across `Aperture.api\Controllers`, `Aperture.domain\Entities`, etc.)
- `135 RM` (staged renames + namespace edits under `Aperture\Views` and `Aperture\Models`)
- `62  M` (unstaged modifications across `Aperture\Services`, `Aperture\Themes`, `Aperture\Views\Shared`, and `tools\*\Program.cs`)
- `3 ??` untracked items (`SESSION_HANDOFF.md`, `prompts/07-master-audit.md`, `ui-check/redesign/`)

None of these were staged, unstaged, modified, or committed. P0 commits only `docs\final\` via pathspec.

## 3. Key Discrepancies vs. Brief Section 2
1. **`Suppliers` table does not exist.** It was already dropped in migration `20261206052349_DropSuppliers.cs`. All three tenant databases (`TenantA_Aperture`, `TenantB_Aperture`, `TenantC_Aperture`) have the exact same 48 tables; `MasterCrm` has 12 tables. (Impacts P4/P5: `ProductSuppliers` is only relevant if the user wants `Suppliers` re-introduced.)
2. **`RetentionActions.InsightSource` is already a foreign key.** `FK_RetentionActions_InsightSources_InsightSource` already references `InsightSources(Code)`.
3. **Risk rules live in SQL view `dbo.vw_CustomerRisk`, not C#.** `RiskRepository` and `BiRepository` read `vw_CustomerRisk` (which computes cycles, `Overdue`, `IsLost`, `OpenComplaintPastLimit`, `LowRating`, `Segment`, and `Reasons` from `TenantSettings`). (Impacts P6 design.)
4. **Backend namespaces do not yet match the staged folders.** Client `Aperture\Views` (147/147) and `Aperture\Models` (40/40) match `Aperture_CRM.*` 100%, but all 30 controllers in `Aperture.api\Controllers` and all 29 entities in `Aperture.domain\Entities` still declare their pre-move namespaces (`Aperture.Api.Controllers.Tenant`/`.Master`/`.Auth` and `Aperture.Domain.Entities`). `docs\ARCHITECTURE.md` also still lists pre-move paths.
5. **PDF reports already have a basic `Appendix A`.** `BiReport.cs` and `OperationalReport.cs` include basic KPI/term definition tables, though neither includes structured source tables, filters, grain, row counts, freshness, or rationale.

## 4. Inventory Highlights (Input to P11)
- Largest build-cache / generated footprint: `Aperture.api` (410.4 MB total, 82 non-build files), `Aperture` (231.8 MB total, 232 non-build files), `tools\clientbuild` (111.7 MB, 61 files, git-ignored).
- Largest non-code / candidate archive folders: `ui-check` (79.5 MB, 1,017 files, 500 tracked), `audit` (12.2 MB, 260 tracked files — note `audit\baseline\revision-start\README.md` is cited by `tools\checks\Build-All.ps1`), `docs\revision-mvc-db` (1.0 MB, 212 files), `docs\backend` (0.44 MB, 107 files), `docs\backend-05` (0.11 MB, 34 files).

## 5. Machine Notes
- **.NET SDK:** `11.0.101` (`C:\Program Files\dotnet\sdk`)
- **`dotnet-ef`:** `10.0.14` (local tool via root `dotnet-tools.json`; note `.config\dotnet-tools.json` does not exist)
- **`sqlcmd`:** `15.0.1300.359 NT`
- **Visual Studio MSBuild:** Visual Studio Community 2026 (`18.13.12503.80`) MSBuild `18.13.1.56102` and SSMS 22 MSBuild `18.11.0.47511` both ran `-version -nologo` with **exit code 0** — the 2026-12-12 `System.Collections.Immutable` crash did **not** recur.
