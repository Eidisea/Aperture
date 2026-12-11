# Revision phase 9: regression, screenshots and docs (2026-12-12)

The last phase of `audit\REVISION-PLAN.md`. Phases 5 to 7 were done through the frontend pass (F1 to F7). Its F7 run already holds the screenshots and most of the checks, so phase 9 adds the Lab 2 checklist on the finished program and the docs. Everything below ran against a test API on 7199, never the one on 7117.

## Lab 2 acceptance checklist (LAB-REQUIREMENTS §4.5), tenant B
`tools\p9beh\p9_rehearsal.py` is a copy of Phase 15's rehearsal script. It uses the R2 graph set's keys, and it writes its output here instead of over `ui-check\phase-15\`.

| §4.5 item | Result | Evidence |
|---|---|---|
| 7 KPIs and exactly 6 graphs from 200+ records | PASS: 2,043 records (224 customers, 715 interactions, 1,104 sales) | `lab2-checks.txt`; client: `p13beh-manager2.txt` |
| Each graph titled with its question | PASS: all 6 end in "?" | `lab2-checks.txt`, `p13beh-manager2.txt` |
| At-risk list shows reasons, sorted by lifetime value | PASS: 48 customers (38 at risk, 10 lost), each with a reason, highest first | `lab2-checks.txt` |
| ~700-day buyer not flagged at 200 days; ~40-day buyer flagged at 75 | PASS: Paolo Navarro Active at 211 days (cycle 700); Bianca Reyes At risk at 86 days (cycle 40) | `lab2-checks.txt` |
| An action without a justification is blocked | PASS: empty and "Call her." both 400, with `errors.justification`; nothing saved | `lab2-checks.txt` |
| Outcome updates change Retention success | PASS: #168 → Retained, 41.4% [75/181] → 41.8% [76/182] | `lab2-demo.txt` |
| BI PDF locked against editing | PASS: encrypted, modify not allowed, 23 pages | `lab2-demo.txt`, `rehearsal BI report.pdf` |
| A Basic login (Shutter Corner) doesn't see BI or Retention | PASS: the 4 routes answer 403, the Dashboard and Retention screens don't open, and Reports shows no BI chip | `lab2-checks.txt`, `p13beh-manager.txt`, `p14beh-manager.txt` |
| Optional: Overdue multiplier 2.0 shrinks the list | PASS: at risk 38 → 33 → 38 (put back to 1.5) | `lab2-demo.txt` |

- **The demo days have drifted.** Paolo and Bianca are now at 211 and 86 days, not 200 and 75, because tenant B was seeded 11 days ago. Run `tools\Seed-TenantB.ps1` on the demo morning to get the exact numbers back.
- **Undoing the demo steps.** The demo logged action #257 and gave #168 an outcome. `database\cleanup\Cleanup_TenantB_RevisionPhase9.sql` undid both by exact ID (`lab2-cleanup.txt`), and tenant B is back to its seeded 210 actions.

## Client checks added in phase 9
- **`p13beh` (Phase 13 dashboard):**
  - Basic store: 3/3. Tenant B: 13/13.
  - Two checks were out of date and were updated, not the app:
    - The graph note label is `lblChart{n}Insight` since R3.
    - A click on a mark opens the detail panel since R3, so the three click-through checks now go through its "Open full list".
- **`p14beh` (Reports and the BI PDF):** Basic store 2/2, tenant B 9/9. The chip list now counts only visible chips. Since phase 3 the BI chip is in the designer and is hidden for Basic, so the old count failed on a chip nobody sees.
- **`navbeh`:** all passed (Home sends one request, and the nav clicks send no follow-up calls).

## From the F7 run on the same code (`..\frontend-f7\`)
- **Harnesses:**
  - f7beh 14/14 and f6beh 143/143.
  - f4beh 67/67, f3beh 48/48, f1beh 74/74.
  - r3beh 44/44 and r5beh 33/33.
- **Count pairs:** all 40 equal (each tile or graph mark against its list).
- **Regression:** 18 of 19. The one failure is the known "This month" date filter.
- **Screenshots:** every screen at 100% and 150%, 26 screens × 2.

## Not run, and why
- **f5beh, r1beh and p8beh** each write real records to the cloud: a sale and its void, offline uploads, and email offers. They were run and cleaned up in their own phases, and nothing they cover changed since.
- **clickbeh** puts the shell topmost on the real screen for a minute. r3beh and r5beh cover the posted clicks on the graph marks.

## Docs
- **`handoff.md`:**
  - The state line, and the layout section's stale lines (Branches, tools).
  - A speed table from phase 4.
  - Three defense notes, written in the student's voice:
    - "Why are the client's folders MVC, named after the use cases?"
    - "Where does each KPI's number come from?"
    - "How does an email offer stay safe and legal?"
- **The folder layout and the designer/theme split** were already described in "How the code is laid out" (since phase 3), and still match.
