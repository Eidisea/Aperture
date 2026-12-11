# Frontend pass F6: dashboard tiles open their lists

FRONTEND-HANDOFF §6.2 item 6 (backend Phase 7, Tasks 7.1 and 7.2). Each of the dashboard's seven tiles opens the list behind its number, for the period on screen. Every filter shows as a chip that can be removed.

| Tile | Opens | Request | List total = |
|---|---|---|---|
| Active customers | Customers | `segment=New,Active` (chip "Segment: New or Active") | the value |
| Repeat customer rate | Customers | `repeatFrom`, `repeatTo` (chip "Repeat buyers: …") | the numerator (repeat buyers) |
| Inquiry conversion | Interactions | `type=Inquiry&status=Converted&from&to` | the numerator (converted) |
| Complaint resolution | Interactions | `type=Complaint&from&to`, sorted by status ascending: In progress, Open, then Resolved | the denominator (the period's complaints) |
| Average rating | Interactions | `type=Feedback&from&to`, `sortBy=rating&sortDir=asc` | the denominator (the period's feedback) |
| At-risk customers | Retention › At risk | `risk?segment=At risk` | the value |
| Retention success | Retention › Actions | `outcomeFrom`, `outcomeTo`, everyone's actions | the denominator (actions given an outcome) |

- Opening a tile starts the list over: an earlier chip, search or sort is dropped, and the dropdowns are reset (`ViewBase.ResetFilters`, `SetSort`).
- **Small earlier base (Task 7.2):** when a period KPI's earlier denominator is under 30 (`changeShown: false`), the tile reads "n = 23" in grey with no arrow, and its tooltip says there were too few earlier records to compare.
- A tile shows a hand, and its tooltip ends "Click to see …", only where the signed-in role has the list. **An Admin Client has the dashboard but no Customers, Interactions or Retention screens**, so for that role the tiles stay plain and a click does nothing.
- The Interactions screen uses `tenant/interactions` (the screen's own endpoint), not the per-kind `inquiries`/`complaints`/`feedback` endpoints the handoff names. It filters the same rows by the same dates, so the totals match the count pairs (checked). The complaints' "open first" is the Status column sorted ascending, which puts In progress and Open before Resolved.
- Fixed in passing: the Retention tabs' chip row is docked to the top and was drawn 6 px high, so a chip there (the existing Status filter too) showed as a thin orange line. `FilterChips` now gives a docked row its chips' height.

## Checks (test API on 7199, read-only)

- `f6beh.txt` 82/82: as aperture.admin (Admin Client: plain tiles, no lists), manager.itpark (Aperture Digital Cameras, IT Park branch) and manager2 (Lens & Light, Standard). For each manager, all seven tiles: the request's filters, the list total against the tile's count, the chips, the sort order on screen (open complaints first, lowest rating first), a real tile click, and starting over after a search. Also "n = …" on every small-base tile, and `Change()` in its four cases.
- `f4beh.txt` 67/67, `f3beh.txt` 48/48, `f1beh.txt` 74/74, `r3beh.txt` 44/44, `r5beh.txt` 33/33, `regression.txt` 18 of 19 (the known "This month" failure).
- f5beh was not rerun, because each run records and voids a real sale and F6 doesn't touch those screens.
- Shots: `f6-<name>-100.png` (96 DPI thread) and `-150.png` (native), as manager2: dashboard-tiles (Retention success shows "n = 23"), then the list each tile opens: active-customers, repeat-buyers, converted-inquiries, complaints-open-first, feedback-lowest-first, at-risk, outcomes.

## Not covered

- The dashboard's graph clicks (Graph detail → Open full list) still keep the target list's earlier filters; only the tiles start the list over.
