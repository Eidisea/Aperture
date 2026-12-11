# Phase 4 Summary — Branches (`LF-R1`, `LF-R2`)

**Date:** 2026-12-11
**Tag:** `backend-phase-4`
**Schema changes:** None (0 migrations; proves LF-R1 acceptance criterion "adds a branch and assigns a user without any schema change").

## What Changed

1. **Premium Plan Gate (`Aperture.api\Auth\AppClaims.cs`):** Added `AppClaims.IsPremium(u)`.
2. **Branch CRUD (`Aperture.api\Services\BranchService.cs`, `Aperture.api\Endpoints\Tenant\BranchEndpoints.cs`):**
   - `GET /tenant/branches?q=&includeInactive=false&page=1&size=25` (`TenantUser`; `includeInactive=true` honored for `AdminClient` only) → `Paged<BranchView>` with active `UserCount` and `IsMain`.
   - `POST /tenant/branches` & `PUT /tenant/branches/{id}` (`AdminClient` + `IsPremium`, `403` otherwise); unique trimmed `BranchName` (≤80 chars, `409` on duplicate), `Address` ≤200 chars, Main Branch (`BranchId = 1`) cannot be deactivated (`400` `errors.isActive`).
3. **Users Branch Assignment & Edit (`Aperture.api\Endpoints\Tenant\UserEndpoints.cs`):**
   - Added optional `branchId` (defaults to `1`, validates active branch) to `POST /tenant/users`, optional `branchId` filter and `BranchName` on `GET /tenant/users` (`UserView`), and new `PUT /tenant/users/{id}` (`UserUpdate`) updating `FullName`, `Role`, and active `BranchId`.
4. **Branch Scope & Filtering (`TenantApi.ResolveBranchScopeAsync`):**
   - `AdminClient`: sees all branches by default (`branchId = null`) and may pass `?branchId=X` (`400` `errors.branchId` if unknown).
   - `Manager` & `Staff`: locked to own `BranchId` across lists (`customers`, `sales`, `inquiries`, `inquiries/board`, `complaints`, `feedback`, `interactions`, `availability`, `items/{id}/waitlist`, `risk`, `retention/actions`), `home`, `follow-ups`, `bi/summary`, `bi/graphs/{n}/records`, and all 4 report routes; passing another branch's `branchId` returns `403 Forbidden`.
   - Store-wide lookups (`customers/picks`, `customers/by-mobile/{n}`, `customers/{id}`) remain store-wide. `customers/{id}/history` supports optional `?branchId=`.
   - Store-wide LTV & risk invariant preserved: `vw_CustomerRisk` `LifetimeValue`, `Segment`, `DaysSinceLast` stay store-wide under every branch filter; customer-level risk/BI filters by customer home `BranchId`, while Graph 1 new-vs-returning still checks store-wide first-ever receipt.
   - Both PDFs (`OperationalReport`, `BiReport`) filter by branch and print the branch label (`All branches` or branch name) in their header/cover.
   - Bonus read optimization in `FollowUpService`/`HomeService`: skip `ComplaintPageAsync`/`ReadyPageAsync` when `CountsAsync` reports 0, cutting `follow-ups?size=8` median from 1,543 ms to **733 ms** and `Home warm` to **1,178 ms**.
5. **Optional Pipeline Route (`InteractionEndpoints.cs`):** Added `GET /tenant/inquiries/board?branchId=&from=&to=&q=&limit=15`.

## Safe Stop Verification

| Step | Result | Evidence |
|---|---|---|
| Build (`Build-All.ps1`) | **BUILD OK** — 0 errors, 0 API warnings, 1 baseline client warning (`CS0618`) | `phase-4\build.txt` |
| Branch checks (`Check-Branches.ps1`) | **ALL PASSED** (30/30: plan gating, Main Branch guard, 4th branch add/edit + user assign/reassign, 14-endpoint 403 check, distinct BI per branch, slow Branch 3 on G5 `11.92d` vs `3.46d`/`5.85d`, constant `CUST001` LTV `144150.00`, `inquiries/board`, PDFs) | `phase-4\check-branches.txt` |
| List sorting (`Check-ListQuery.ps1`) | **ALL PASSED** (40/40) | `phase-4\check-listquery.txt` |
| V-numbers (`Compare-BiSummary.ps1 -Ref backend-phase-3`) | **0 differences** on Tenant B | `phase-4\numbers\diff.txt` |
| Sign-in (`Check-SignIn.ps1`) | **ALL PASSED** (15/15 users + errors + `LastSignInAt`) | `phase-4\check-signin.txt` |
| Home (`Check-Home.ps1`) | **ALL PASSED** (warm 1,178 ms, cold 2,059 ms, countsOnly 386 ms, size 8 733 ms) | `phase-4\check-home.txt` |
| Customer panel (`Check-CustomerPanel.ps1`) | **ALL PASSED** (1,137 ms median vs 2,038 ms before) | `phase-4\check-customer-panel.txt` |
| Picks (`Check-Picks.ps1`) | **ALL PASSED** (`staff` 45 in 644 ms, `manager2` 224 in 876 ms) | `phase-4\check-picks.txt` |
| Regression (`Invoke-Regression.ps1`) | **18 of 19 passed** (only baseline Tenant A `date filter (This month)`) | `phase-4\regression.txt` |
