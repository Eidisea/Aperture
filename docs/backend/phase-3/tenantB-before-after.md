# Tenant B (`Lens & Light`) `GET /tenant/bi/summary` — Before vs After `Seed-DemoUntil.ps1 -Until 2026-12-11`

- **Window:** `2025-12-12` to `2026-12-11`
- **Demo-seed additions (`CreatedBy = 'demo-seed'`, 2026-11-28 to 2026-12-11):** 32 receipts (46 non-voided purchase lines), 14 inquiries, 4 complaints (3 resolved, 1 open), 7 feedback entries (ratings 4–5). Applied only to already-Active customers (excluding CUST001, Paolo Navarro, Bianca Reyes, At risk, and Lost).

## KPI Changes

| KPI | Before | After | Before (Num/Den) | After (Num/Den) | Changed? |
|---|---:|---:|---|---|---|
| Active customers | 159 count | 159 count | 159/None | 159/None | No |
| Repeat customer rate | 96.6 percent | 96.6 percent | 199/206 | 199/206 | No |
| Inquiry conversion | 29.5 percent | 30.9 percent | 36/122 | 42/136 | Yes |
| Complaint resolution | 95.7 percent | 95 percent | 111/116 | 114/120 | Yes |
| Average rating | 3.9 rating | 3.9 rating | 707/183 | 739/190 | Yes |
| At-risk customers | 37 count | 37 count | 37/None | 37/None | No |
| Retention success | 41.4 percent | 41.4 percent | 75/181 | 75/181 | No |

## Graph Totals & Highlight Changes (No Customer PII)

### Graph 1 — Returning vs New Receipts
- `2026-11`: before `(new=7, ret=39)` -> after `(new=7, ret=45)`
- `2026-12`: before `(new=0, ret=0)` -> after `(new=0, ret=26)`

### Graph 2 — Inquiry Topics
- `Accessories`: 18 -> 20
- `Cameras`: 25 -> 27
- `Lenses`: 37 -> 43
- `Lighting`: 14 -> 16
- `Sensor cleaning`: 9 -> 11

### Graph 3 — Complaint Types
- `Delay`: 44 -> 45
- `Pricing`: 17 -> 18
- `Product defect`: 18 -> 19
- `Staff service`: 18 -> 19

### Graph 4 — Retention Outcomes
- Unchanged: Yes

### Graph 5 — Complaint Resolution Speed
- `2026-11`: `(resolved, avgDays)` `(4, 5.3)` -> `(5, 4.4)`
- `2026-12`: `(resolved, avgDays)` `(0, None)` -> `(2, 1.1)`

### Graph 6 — Value at Risk (At-Risk & Lost Totals)
- `valueAtRisk` bands unchanged: True
- `valuePoints` count: 47 -> 47 (At-risk/Lost customer pool untouched)
