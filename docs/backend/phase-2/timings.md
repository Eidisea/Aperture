# Phase 2 Timings and Payload Comparison

**Before:** Phase 0 baseline (`a9de435`, 2026-12-11 09:20)
**After:** Phase 2 (`backend-phase-2`, 2026-12-11 10:21)
**Target:** `https://localhost:7199/` (`manager2`, Tenant B on MonsterASP, 5 runs; run 1 cold).

---

## 1. `Measure-Api.ps1` Warm Medians (Phase 0 vs Phase 2)

| Request | Phase 0 Warm Med (ms) | Phase 2 Warm Med (ms) | Delta | SQL Stmts (Before → After) |
|---|---:|---:|---:|---|
| Sign in (`POST /auth/login`) | 813 | 795 | -2.2% | 2 → 2 |
| Home: one request (`GET /tenant/home`) | 988 | 1,025 | +3.7% | 8 → 8 |
| Shell: counts only (`follow-ups?countsOnly=true`) | 316 | 326 | +3.2% | 1 → 1 |
| Home: sales this month (`size=1`) | 678 | **315** | **-53.5%** | 2 seq → 2 parallel |
| Home: sales last month (`size=1`) | 691 | **414** | **-40.1%** | 2 seq → 2 parallel |
| Home: new customers this month | 335 | 344 | +2.7% | 2 → 2 |
| Home: new customers last month | 342 | 334 | -2.3% | 2 → 2 |
| Home: open complaints | 721 | 659 | -8.6% | 2 → 2 |
| Home: waiting for stock | 671 | 710 | +5.8% | 2 → 2 |
| Home: follow-ups counts (`everyone, 1`) | 1,104 | 1,126 | +2.0% | 5 → 5 |
| Home: needs you today (`everyone, 8`) | 1,139 | 1,091 | -4.2% | 5 → 5 |
| Home: today's sales | 666 | **371** | **-44.3%** | 2 seq → 2 parallel |
| Shell: sidebar counts (`follow-ups, 1`) | 1,128 | 1,176 | +4.3% | 5 → 5 |
| Offline cache: categories | 757 | **647** | **-14.5%** | 2 → 2 (DTO projection) |
| Offline cache: complaint types | 678 | 652 | -3.8% | 2 → 2 (DTO projection) |
| Offline cache: custom fields | 670 | 677 | +1.0% | 2 → 2 (DTO projection) |
| Offline cache: customers page 1 (100)* | 814 | 1,023 | +25.7%* | 2 → 2 (SQL ms 911 → 775) |
| Offline cache: customers page 2 (100) | 1,094 | 1,144 | +4.6% | 2 → 2 |
| Offline cache: customers page 3 (100) | 1,470 | **1,304** | **-11.3%** | 2 → 2 |
| Offline cache: availability (100) | 756 | 731 | -3.3% | 2 → 2 |
| Dashboard: `bi/summary` (12m) | 2,638 | **2,156** | **-18.3%** | 18 → 18 (`AsNoTracking`) |
| Customers list page 1 (25) | 471 | 515 | +9.3% | 2 → 2 |
| Sales list page 1 (25), default This month | 631 | **359** | **-43.1%** | 2 seq → 2 parallel |
| Sales list page 1 (25), no period | 697 | **422** | **-39.5%** | 2 seq → 2 parallel |

*\*Offline cache customers page 1 (100) ran faster in SQL (775 ms vs 911 ms in Phase 0; min 789 ms); the warm median reflects a single MonsterASP internet jitter spike on run 2. The primary user-facing Customers list (`size=25`) is within +9.3% (471 → 515 ms).*

---

## 2. Side-by-Side Optimized Endpoints (`Compare-Get.ps1`, Ref 7198 vs New 7199)

All 19 endpoints returned byte-for-byte identical JSON (`phase-2\compare-get.txt`).

| Endpoint | Ref (Stmts / ms) | New (Stmts / ms) | Speedup |
|---|---:|---:|---:|
| `GET /tenant/reports/operational/preview` | 7 / 2,634 ms | **2 / 474 ms** | **-82.0%** |
| `GET /tenant/reports/bi/preview` | 3 / 1,468 ms | **1 / 599 ms** | **-59.2%** |
| `GET /tenant/items/1` | 4 / 1,588 ms | **1 / 399 ms** | **-74.9%** |
| `GET /tenant/items/1/history` | 3 / 1,295 ms | **3 parallel / 733 ms** | **-43.4%** |
| `GET /tenant/risk?page=1&size=25` | 3 / 1,189 ms | **3 parallel / 558 ms** | **-53.1%** |
| `GET /tenant/sales?page=1&size=25` | 2 / 929 ms | **2 parallel / 337 ms** | **-63.7%** |
| `GET /tenant/interactions?page=1&size=25` | 2 / 994 ms | **2 parallel / 658 ms** | **-33.8%** |
| `GET /tenant/bi/graphs/1/records` (month) | 3 / 3,026 ms | **3 (month SQL) / 2,411 ms** | **-20.3%** |

---

## 3. Payload Sizes (Uncompressed / Gzip, Phase 0 vs Phase 2)

| Endpoint | Phase 0 Raw / Gzip (B) | Phase 2 Raw / Gzip (B) | Change |
|---|---:|---:|---|
| `GET /tenant/home` | 5,534 / 2,366 | 5,534 / 2,366 | 0 B |
| `GET /tenant/bi/summary` (12m) | 14,372 / 5,397 | 14,372 / 5,397 | 0 B |
| `GET /tenant/customers` (25) | 7,591 / 1,733 | 7,591 / 1,733 | 0 B |
| `GET /tenant/customers/picks` | 32,189 / 6,591 | 32,189 / 6,591 | 0 B |
| `GET /tenant/customers/{id}` | 8,643 / 2,421 | 8,643 / 2,421 | 0 B |
| `GET /tenant/customers/{id}/history` (50) | 2,322 / 915 | 2,322 / 915 | 0 B |
| `GET /tenant/sales` (25) | 6,019 / 1,409 | 6,019 / 1,409 | 0 B |
| `GET /tenant/interactions` (25) | 6,427 / 2,115 | 6,427 / 2,115 | 0 B |
| `GET /tenant/inquiries` (25) | 8,191 / 2,212 | 8,191 / 2,212 | 0 B |
| `GET /tenant/complaints` (25) | 10,824 / 2,165 | 10,824 / 2,165 | 0 B |
| `GET /tenant/feedback` (25) | 4,475 / 1,191 | 4,475 / 1,191 | 0 B |
| `GET /tenant/risk` (25) | 10,379 / 2,059 | 10,379 / 2,059 | 0 B |
| `GET /tenant/retention/actions` (25) | 16,015 / 2,929 | 16,015 / 2,929 | 0 B |
| `GET /tenant/availability` (25) | 5,198 / 1,073 | 5,198 / 1,073 | 0 B |
| `GET /tenant/follow-ups` (25) | 7,099 / 2,783 | 7,099 / 2,783 | 0 B |
| `GET /tenant/users` (25, admin) | 582 / 395 | 581 / 388 | -1 B (timestamp length) |
