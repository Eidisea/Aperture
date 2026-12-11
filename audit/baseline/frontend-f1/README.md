# Frontend pass F1: shared plumbing (2026-12-11)

Client only (`Aperture\`, `tools\f1beh`). No API, domain, infrastructure or database change.

| Change | Where |
|---|---|
| `ProblemDetails.errors`: every key kept (`ApiException.Errors`); side panels put each message under its control (map, `fieldValues.{id}` → `fld{id}`, or by control name), keys without a control go to the footer | `Services\ApiClient.cs`, `Views\Shared\Base\SidePanelBase.cs` |
| 401 on a `/tenant` or `/master` call (expired token, suspended store, ended subscription): the shell signs out and the sign-in window shows the API's message | `ApiClient.SessionEnded`, `MainShellForm`, `Program.cs`, `LoginForm.Notice` |
| Branches in the session (`GET /tenant/branches` after sign-in): real branch names, `CanSwitchBranch` (Admin Client on Premium), `ActiveBranchId` added to branch-scoped GETs only, `BranchChanged` reloads the open screen and marks the rest stale | `Services\Session.cs`, `ApiClient.WithBranch`, `Models\AuthDtos.cs` (`BranchView`) |
| Header-click sorting (`sortBy`/`sortDir`, glyph, page 1) on Customers, Sales, Interactions, Users, At risk, Actions; columns without an API key stay plain. Item availability has no API sort keys, so it stays as it is | `ViewBase.SortKeys`/`SortBy`, the six views and their controllers, `UiTheme.Grids` (keeps Programmatic columns) |
| Mobiles read `0917 555 0142` (lists, customer panel, waitlist, Home, pickers) | `Formats.Mobile`, `PickItem` |

## Checks

- `Build-All.ps1`: BUILD OK, no new warnings.
- `f1beh` (test API on 7199, tenant C): **74/74** (`f1beh.txt`).
- `Invoke-Regression.ps1`: 18 of 19, the known "This month" failure (`regression.txt`).
- `r3beh` 44/44, `r5beh` 33/33.

Not checked here: the sort glyph's header width at 100% and 150% (the F2 screenshot stop covers it); a real suspended store (the 401 check uses an invalid token, the same code path).
