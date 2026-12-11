# Frontend pass F2 = revision Phase 5: theme (2026-12-11)

Shots come from `tools\f2shot` against the test API on 7199 (tenant C: manager.main, aperture.admin; superadmin).
The 100% shots render in a 96 DPI window (the display stays at 150%); the 150% shots are the real display scale.

## Task 5.1: tokens and contrast

| Token | Value | Check (`contrast.txt`) |
|---|---|---|
| Page | `#F2EFE9` | text 16.2:1 |
| Surface (cards, inputs, panels, grid rows, sidebar, top bar) | `#FBFAF7` | text 17.8:1 |
| Muted | `#66625E` | 5.27:1 on Page |
| Input border | `#8A857F` | 3.19:1 on Page |
| Amber text | `#8A5A12` | 5.66:1 on Surface |
| Focus ring | `#B07419`, 2 px, with the `#FAEDD8` halo (espresso ring on amber buttons) | 3.75:1 on Surface |

13/13 pairs pass (`tools\checks\contrast.py`; D3's figures are rounded to one decimal).

## Task 5.2: apply everywhere

- Colors outside `Themes\`: two uses, both justified: the Gmail sign-in browser page's own HTML (`GmailSignIn.cs`, not WinForms) and the side panel's shadow (the Espresso token with alpha).
- THEME-03: both logo PNGs are already transparent, and the sidebar and sign-in draw the mark themselves: no white box. PDFs stay white (paper).
- DASH-04: the warm neutrals (espresso, taupe, sand) read as grey to `validate_palette.js` (chroma under 0.10). The doughnut now uses amber, `#1F8A70`, `#6A4CB8` and `#B5532E` in size order, plus the theme grey for Other, at most 3 + Other when there are 5 or more categories. ALL CHECKS PASS, with the ring checked as adjacent pairs including last-to-first (`palette.txt`). Amber is under 3:1 on the surface (WARN): the legend names each slice with its count and share. The colors are defaults in `Shared\BiChartKit.cs`, so the API's BI PDF draws the same hues without an API change.
- Native parts that Windows drew white now take the field color: the drop-down button and the seam before it, an empty picker, a date picker's face (Windows' face comes back while it has focus, so the part being typed stays highlighted).
- The new page/card contrast showed two layout bugs, fixed: the At risk count label's box sat over the Email offer button; the Add user panel's Full name and Username boxes ran past their container, so their frames lost their sides.
- `white-scan.txt`: no pure-white surface. What is left is Windows' own scrollbars (a 1 px light line) and title bar.
- 42 shots: 21 screens and panels × 100% and 150%.

## Checks

f1beh 74/74, r3beh 44/44, r5beh 33/33, regression 18 of 19 (the known "This month" failure).
Locked-PDF check (`tools\p14beh\p14_check.py`, `p14-check.txt`): 9/10. The miss looks for a retention action that the Phase 14 harness (`p14beh`) logs before the check; that harness wasn't run here, so the row isn't in the data. Locking, the sections and the 7 KPIs pass.
