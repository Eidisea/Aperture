# Frontend pass F3: branches (2026-12-12)

FRONTEND-HANDOFF §6.1 item 1 and acceptance rows 1–3 (UC-08 on the client). Checked against the test API on 7199:
tenant C (Premium, 3 branches) as aperture.admin and manager.itpark, tenant A (Basic) as admin.

## What changed

- **Users & Branches** (Admin Client, Premium): one screen, two tabs. The header button follows the tab (Add user / Add branch).
  - **Users tab:** a Branch column (sortable), a Branch filter, and a Branch picker on Add user (it starts on the branch the top bar shows, else Main Branch).
  - **User panel:** a Branch picker that moves the user at once (`PUT /tenant/users/{id}`). An arrow key or a letter on the closed picker opens the list instead of moving them at every press.
  - **Branches tab:** Branch, Address, Users, Status, inactive branches included, searchable.
  - **Branch panel:** Branch name, Address, Open. Main Branch can't be closed. An empty or taken name shows under Branch name (409 `errors.branchName`). "See its users" opens the Users tab filtered to that branch.
  - **A saved branch** reloads the branch list, so the switcher and every picker have it at once.
- **Top bar:**
  - Admin Client on Premium: an `All branches` / branch drop-down, left of the bell. A pick reloads the open screen and marks the others stale (F1 plumbing).
  - Manager and Staff on Premium: a quiet pill with their branch.
  - Basic and Standard: neither.
- **Home's date line** names the branch its numbers are for: the top-bar pick for the Admin Client ("All branches" by default), the user's own branch for the others. It read "Branch 2" for a Manager before the branch names had loaded.
- **Basic and Standard:** plain Users as before. No tab bar, Branch column, filter or picker; same position as the F2 shot.

## Evidence

- `f3beh.txt`: 48/48. It writes only what it puts back: the IT Park address (edited, then restored) and staff.seaside's branch (moved to IT Park and back), both checked after. No branch or user is added.
- 18 shots, `f3-<name>-100.png` / `-150.png`: Admin home with the switcher, the Users and Branches tabs, a user's Branch picker, Add user, Main Branch and Add branch panels, the Manager's pill, Basic Users.
- `f1beh.txt` 74/74: its "no control" error key changed from `branchId` to `storeCode`, because `branchId` now has a field on Add user. `r3beh.txt` 44/44, `r5beh.txt` 33/33, `regression.txt` 18 of 19 (the known "This month" failure).

## Not done here

- **A real "Add branch" save:** not exercised against the live data. The API can't delete a branch, so the test would leave one behind. The client and 409 paths are checked; the backend's `Check-Branches.ps1` covers the POST.
- **The Users list doesn't follow the top-bar branch.** It has its own Branch filter, and the handoff's list of screens that follow the switcher doesn't include Users.
