# Frontend pass F4: the Super Admin's Platform workspace

FRONTEND-HANDOFF §6.1 item 2 (UC-09, UC-10). `PlatformPlaceholderView` is gone; the Super Admin opens **Platform**, one screen with two tabs.

- **Overview** (`GET master/dashboard`, master database only): four tiles (Tenants, Active, Expiring ≤ 30 days, Monthly revenue), a Plans table (fee, stores, active, revenue) and a 12-month subscription revenue column chart with a hover card (month, revenue, stores paying). Tenants, Active and Expiring, and every plan row, open the second tab already filtered.
- **Tenants & Subscriptions** (`GET master/tenants`): search by company or code, Plan and Status filters (Active, Expiring soon = `expiringWithinDays=30`, Suspended, Expired), server-side sorting, status pills. A row opens the store's panel.
- **Store panel**: code, plan and fee, subscription dates, days left, users (active · disabled), database, date added. Plan and dates are changed in place and saved with one Save (dates first, so a refused date never leaves half a change); the panel stays open for the next change. Suspend asks first; Reactivate shows on a suspended store. Errors go under the field (`errors.planCode`, `subscriptionStart`, `subscriptionEnd`).
- **Onboard tenant** (Mode B, `POST master/tenants`): store, first Admin Client, and the database and SQL login made beforehand. Every missing field shows under its own field before any request; 409s (taken code or username) show under that field; `errors.database` marks the four database fields. On 201 the form gives way to the temporary password with one Copy button, shown once.
- Shared: `TabStrip` draws "&" as text (no mnemonic), the pill colours learned "Expiring soon" (amber) and "Expired" (red), and `BiChartKit` got `DrawColumns`/`ColumnAt`.

## Checks (test API on 7199)

- `f4beh.txt` 67/67. It writes only what it puts back: Shutter Corner's subscription end (+1 day, then back) and plan (Standard, then back to Basic), verified by a final GET. It sends `reactivate` to Shutter Corner while it is already active (no change). **Nothing is suspended:** the Suspend check stops at the confirmation (Cancel, no request). Onboarding is checked up to the 409s, which the API returns before it touches any database; the 201 view is checked with a made-up reply.
- `f3beh.txt` 48/48, `f1beh.txt` 74/74, `r3beh.txt` 44/44, `r5beh.txt` 33/33, `regression.txt` 18 of 19 (the known "This month" failure).
- Shots: `f4-<name>-100.png` (96 DPI thread) and `-150.png` (native): overview, overview-hover, tenants, tenants-premium (from a plan row), tenant-panel, tenant-panel-error (end before start), onboard, onboard-errors, onboard-taken-code (a real 409), onboard-password (a made-up 201, password "Sample-Only-7Q4").

## Not covered

- **A real onboarding (201)** and **a real suspend**: both need a disposable MonsterASP database and tenant (see handoff §"First live Mode B onboarding run"). Suspending one of the three demo stores would lock its users out, so it isn't done here.
- The revenue chart has data from November 2026 on, so ten of the twelve months show no column.
