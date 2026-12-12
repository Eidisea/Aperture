# Frontend pass F7: copy, the items left from F5 and F6, final screenshots

F7 also finishes the parts of the approved F5 and F6 plans that weren't built in those phases.

## Left from F5
- **Sign-in errors under each box.** An empty Username or Password gets its own message under it ("Enter your username." / "Enter your password."). A wrong username or password stays one message for the form, so it doesn't say which one was wrong.
- **Staff don't see Deactivate/Reactivate** on a contact. The API answers 403 for Staff (Decision 11).
- **The contact form stops reading and sending `Address`.** It already required the mobile. This unblocks the backend's deferred `CustomerFields` contract. Until that runs, saving an edited contact clears the old address, which the contract drops anyway.

## Left from F6 (revision tasks 7.1 and 7.3)
- **"View records"** sits on its own row under each graph card's Insight. It opens the whole graph's list for the period on screen:
  - Graph 1: Sales, for the period.
  - Graph 2: the period's inquiries.
  - Graphs 3 and 5: the period's complaints.
  - Graph 4: actions given an outcome.
  - Graph 6: At risk and Lost customers.
  - It is hidden where the role doesn't have that list (Admin Client).
- **Tiles work like buttons.** Tab reaches a tile, Enter or Space opens it, hovering shows a 1 px amber outline, and focus shows the 2 px ring. All of this only on tiles that open something.
- **Month axes:** the first tick and the first tick of a new year carry the year ("Dec 2025, Feb 2026, Apr …").
- **Partial month:** when the period ends before its last month does (today, Dec 12), graphs 1 and 5 shade that month. Its tick reads "Dec 1–12", so a low last point reads as an unfinished month.
- **Starting over:**
  - The graphs' "Open full list" and "View records" start the target list over, as the tiles do. An earlier filter or search is dropped.
  - A Graph 4 list shows everyone's actions.
- **Already in place from R3 and R5, so not rebuilt:**
  - The doughnut is clicked by angle across its whole ring.
  - The line takes the nearest point within 12 px.
  - The heatmap's four headers sit above the first row.
- Graph 6's legend is now stacked in the corner. Side by side, it covered the top band's label.

## Copy (revision task 6.6)
- **Home** is titled with the day ("Saturday, December 12"), with no greeting, and the branch under it.
- **Empty lists** say one short sentence:
  - With a search on: "No one matches "…"."
  - With a filter on: "… match these filters." It no longer says "No interactions yet" when a filter hides them.
  - Otherwise: "No … yet."
  - The second sentence of advice is gone.
- **While a list loads it says "Loading…",** never its empty text. This also covers the moment before its first page.
- Screen titles were already 1 to 3 words, so they didn't change.

## Checks (test API on 7199)
- `f7beh.txt` 14/14:
  - Sign-in: both boxes empty, then the password empty, then an unknown user (one form message).
  - Staff (staff.itpark) see no Deactivate on a contact; a Manager does.
  - A saved contact has no `Address`.
  - Home's title is the day.
  - Loading… while a list loads.
  - The empty texts are one sentence, and a filter or search says nothing matches.
- `f6beh.txt` 143/143. This is F6's set plus:
  - the month labels and partial-month cases;
  - Tab and Enter on a tile, and the hover outline;
  - each card's View records: its request and its place in the footer, hidden for the Admin Client;
  - 2 marks per graph against the detail panel's records.
- `f4beh.txt` 67/67, `f3beh.txt` 48/48, `f1beh.txt` 74/74, `r3beh.txt` 44/44, `r5beh.txt` 33/33.
  - f3beh's three Home checks now read the branch under the day; they expected the old "It's … · branch" line.
- `regression.txt`: 18 of 19 (the known "This month" failure).
- f5beh was not rerun: each run records and voids a real sale.
- **One rerun:** the first f6beh run got 0 for At-risk once. The hosted tenant database timed out on that request (a connection timeout in the API log). The rerun passed.
- `count-pairs.txt`: 40 pairs, each the number on screen against the total of the list it opens, all equal. Per manager (IT Park, Lens & Light): the 7 tiles, then 2 marks per graph (the detail panel's records), then Graph 3's View records.

## Screenshots (`f7-<screen>-100.png` at 96 DPI, `-150.png` native), 26 screens × 2
- **Screens:** login, login-errors, home, follow-ups, customers, customer-panel, contact-panel, sales, record-sale, interactions, log-interaction, stock, dashboard, dashboard-graphs, dashboard-graphs-2, retention, retention-actions, reports.
  - Signed in as manager.main.
- **Admin Client screens:** admin-home, users, branches, user-panel, settings, settings-thresholds.
- **Super Admin screens:** platform, platform-tenants.
- **Pure white:** `log.txt` gives the share of pure white in each shot, at most 0.08% (anti-aliased edges, no surface).
- **One rerun:** the first 150% run stopped at the Admin Client's sign-in, because the hosted master database timed out (a 35 s SQL timeout in the API log). A second run took all 26.

## Not covered
- **A real onboarding and a real suspend:** both need a disposable tenant (see F4).
- **Graph 5's legend** sat over the dashed limit line at narrow widths. Fixed after phase 9: the key is gone, because the graph has one series, the dashed line is labelled, and its text says red is over the limit. The `f7-dashboard-*` shots were retaken with the fix.
- **The optional List | Board toggle** on inquiries wasn't built.
- **Clicks on graph marks and links:** the checks call the handlers and open the detail panels directly. They don't post mouse clicks at 150%; r3beh and r5beh cover the posted clicks on the marks.
