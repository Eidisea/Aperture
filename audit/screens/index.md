# Screenshot index (audit step G1)

Taken 2026-12-06 07:20 to 07:30 by the harness `SP\h\shot\Program.cs` (scratchpad, not in the product), against the API on `https://localhost:7199` (Development settings) and tenant B (Lens & Light, Standard plan) unless noted.

## How the shots were made

- **`scale-100\`**: the harness sets `SetThreadDpiAwarenessContext(-1)` (DPI unaware, 96 DPI) before any window or font loads, then captures each window with `PrintWindow` (flag 2) cropped to the DWM frame. Windows draws a DPI-unaware window at 96 DPI, so the PNG is a true 100% render while the display stays at 150%. Window: 1121 × 712.
- **`scale-150\`**: the same harness without the DPI call, so the app runs PerMonitorV2 at the display's own 150%. Window: 1684 × 1067.
- **Hover shot (23)**: the plots' input is disabled (as the app does), and `DashboardView.plot_MouseMove` is invoked by reflection at the "Delay" bar of graph 3. It shows the R3 hover card the app draws.
- **Detail panel (24)**: opened by raising `MouseClick` on the `FormsPlot`. A real mouse click does **not** do this (DASH-01, `audit\dashboard\wiring-run1.txt`).
- **Error shots**: Save or Sign in is clicked on an empty form, where the form's own checks stop before any request. Nothing was saved.
- **Offline shots (30 to 33)**: the API address is pointed at a closed port (`localhost:7998`) while nothing waits to upload (WaitingCount 0). Only screens were opened.
- Logs: `scale-100\log.txt`, `scale-150\log.txt`. One "(wait timed out)" in each, on the first try at "All time" in Sales (see the note on 11).

## Shots (each exists in both folders)

| # | File | User (role) | Screen and state |
|---|---|---|---|
| 1 | `01-sign-in.png` | none | Sign-in form, empty |
| 2 | `01-sign-in-error-empty.png` | none | Sign-in after clicking Sign in with both fields empty (error state) |
| 3 | `01-change-password-dialog.png` | none | Change password dialog, empty |
| 4 | `02-home-loading.png` | manager2 (Manager) | Home ~0.5 s after the shell opens: loading state |
| 5 | `03-home.png` | manager2 | Home with data |
| 6 | `04-follow-ups.png`, `04-follow-ups-bottom.png` | manager2 | Follow-ups, top and scrolled to the bottom |
| 7 | `05-customers.png` | manager2 | Customers list, page 1 |
| 8 | `06-customer-panel.png` | manager2 | Customer panel (Abby Abella) |
| 9 | `07-customers-empty-search.png` | manager2 | Customers, search "zzqx" (empty state) |
| 10 | `08-add-contact.png`, `08-add-contact-errors.png` | manager2 | Add contact panel, empty and after Save (error state) |
| 11 | `09-record-sale.png`, `09-record-sale-errors.png` | manager2 | Record sale panel, empty and after Save (error state) |
| 12 | `10-sales-default-this-month.png` | manager2 | Sales on its default period "This month": 0 sales on Dec 6 (empty state, see UI-03) |
| 13 | `11-sales-all-time.png` | manager2 | Sales, period "All time" |
| 14 | `12-sale-panel.png` | manager2 | Sale panel (OR 2072) |
| 15 | `13-log-interaction-inquiry.png`, `-complaint.png`, `-feedback.png`, `-errors.png` | manager2 | Log interaction, each type, and the error state |
| 16 | `14-interactions.png` | manager2 | Interactions list |
| 17 | `15-interaction-panel.png` | manager2 | Interaction panel |
| 18 | `16-stock.png` | manager2 | Stock list |
| 19 | `17-item-panel.png` | manager2 | Item panel |
| 20 | `18-reports.png` | manager2 | Reports |
| 21 | `19-dashboard-loading.png` | manager2 | Dashboard while `bi/summary` loads (loading state) |
| 22 | `20-dashboard-top.png`, `21-dashboard-middle.png`, `22-dashboard-bottom.png` | manager2 | Dashboard, Last 12 months. 22 equals 21 because the page ends there |
| 23 | `23-dashboard-hover-card.png` | manager2 | Hover card on graph 3, "Delay" bar |
| 24 | `24-graph-detail-panel.png` | manager2 | Graph detail panel for "Delay" (44 records) |
| 25 | `25-retention-at-risk.png` | manager2 | Retention, At risk tab |
| 26 | `26-log-action.png` | manager2 | Log action panel. The harness took the first row of `GET /tenant/risk` without a segment filter, which is an Active customer, so the panel says "Not flagged by the at-risk rules today". This is the harness's pick, not an app error |
| 27 | `27-retention-actions.png` | manager2 | Retention, Actions tab |
| 28 | `28-action-panel.png` | manager2 | Action panel |
| 29 | `29-count-stock-dialog.png`, `29-void-sale-dialog.png`, `29-list-item-dialog.png` | manager2 | Dialogs, empty |
| 30 | `30-offline-home.png` | manager2 | Home, offline (cached data, "Offline · 0 waiting to sync") |
| 31 | `31-offline-customers.png` | manager2 | Customers, offline |
| 32 | `32-offline-dashboard.png` | manager2 | Dashboard, offline (cached summary) |
| 33 | `33-offline-reports.png` | manager2 | Reports, offline |
| 34 | `35-home-admin.png` | lenslight.admin (Admin Client) | Home for the Admin Client |
| 35 | `36-users.png` | lenslight.admin | Users list |
| 36 | `37-user-panel.png`, `37-add-user.png` | lenslight.admin | User panel and Add user |
| 37 | `38-settings-categories.png` | lenslight.admin | Store settings, Categories tab |
| 38 | `39-settings-complaint-types.png` | lenslight.admin | Store settings, Complaint types tab |
| 39 | `40-settings-custom-fields.png` | lenslight.admin | Store settings, Custom fields tab |
| 40 | `41-settings-retention-actions.png` | lenslight.admin | Store settings, Retention actions tab |
| 41 | `42-settings-thresholds.png`, `42-settings-thresholds-bottom.png` | lenslight.admin | Store settings, Thresholds tab, top and bottom |
| 42 | `40-platform-placeholder.png` | superadmin (Super Admin) | Platform placeholder (UC-08 to UC-10 not built yet) |
| 43 | `45-home-staff.png` | ana.lenslight (Staff) | Home for Staff |

## Retakes

- `02-home-loading`, `03-home`, `10-sales-default-this-month`, `11-sales-all-time` and `12-sale-panel` were retaken at 07:29 (100%) and 07:30 (150%). In the first run the harness set the period combo's `SelectedItem`, which does not raise `SelectionChangeCommitted`, so the list stayed on "This month" and no sale panel opened. The retake calls the view's own handler. This was a harness error, not an app error. The Home shots were retaken because the harness always passes through Home; the API was warm by then.
