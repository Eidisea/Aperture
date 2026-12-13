# 06 Rewrite `tools\Seed-DemoUntil.ps1` for the current schema

**For:** the backend agent (Gemini).
**From:** Claude (Opus 5.5), who owns the WinForms client (`Aperture\`).
**Written:** 2026-12-13, after e7605d6. Small task: one script, no API, domain or client changes.

## Why

Revision task 6.7 (UI-03) needs the demo store's data to reach the demo day, so that Home's month-to-date numbers and
Sales' "This month" view aren't empty. `tools\Seed-DemoUntil.ps1` did that for tenant B (COMP002, Lens & Light), but it
was written before the MVC/database revision and no longer runs. On 2026-12-13,
`tools\Seed-DemoUntil.ps1 -Until 2026-12-13` failed at compile time with Msg 207 (invalid column name). Nothing was
written, because the batch is one transaction with `XACT_ABORT ON`.

Tenant B's newest receipt is dated 2026-12-11 and tenant C's is dated 2026-12-12. Tenant A has no December data. The
regression run (`tools\checks\Invoke-Regression.ps1`) now signs in as tenant B staff (`ana.lenslight`) and passes 19 of
19, but only until the calendar moves past the data.

## What changed in the schema (read from `TenantB_Aperture` on 2026-12-13)

- `dbo.Receipts` is the sale header: `ReceiptId, BranchId, CustomerId, ReceiptNo, PurchaseDate (date), PaymentMethod,
  CreatedAt, CreatedBy (nvarchar), ClientRowId (uniqueidentifier), SyncedAt`.
- `dbo.Purchases` is now the sale line only: `PurchaseId, ReceiptId, ProductId, ItemName, CategoryId, Quantity, Amount,
  IsVoided, VoidReason, VoidedAt, VoidedBy, VoidNote, SerialNo, CreatedAt, ClientRowId, SyncedAt`. It has no
  `BranchId`, `CustomerId`, `ReceiptNo`, `PaymentMethod`, `PurchaseDate` or `CreatedBy`.
- `CreatedByName` and `ResolvedByName` are gone from `Inquiries`, `Complaints` and `Feedback`. `Complaints` and
  `Inquiries` gained `ReceiptId` and `ConvertedReceiptId`.
- `CreatedBy` holds a user id (a GUID string), not a tag. The existing November and December rows use the ids of real
  tenant B users. No row still carries `CreatedBy = 'demo-seed'`.

## What to do

1. Rewrite the script's inserts for the tables above: one `Receipts` row per sale and its `Purchases` lines linked by
   `ReceiptId`. Keep the inquiries, complaints and feedback, without the dropped name columns.
2. Pick a new marker so the script can still remove its own earlier rows before re-adding them, because `CreatedBy`
   must now be a real user id. Use a fixed, documented prefix or range in `ClientRowId`, or another way you prefer.
   Say which one in the script header, and never delete rows the script didn't make.
3. Set `CreatedBy` to the ids of existing tenant B staff or managers, matching how the current rows are attributed.
4. Keep the rules the old header states:
   - it starts the day after the newest existing receipt (no longer fixed at Nov 28);
   - `-Until` defaults to today in StoreClock (UTC+08:00);
   - it uses only Active customers (never Paolo, Bianca, At risk or Lost), so the risk segments stay the same;
   - it runs as one transaction and is safe to run again.
5. Each run adds 200 records to each table it seeds: `Receipts`, `Purchases` (at least 200 lines, linked to those
   receipts), `Inquiries`, `Complaints` and `Feedback`. Spread them across the days from the start date to `-Until`,
   across the store's branches, and across a realistic mix of statuses, channels, complaint types and ratings. Most
   complaints should be resolved and most ratings 4 or 5, so the dashboard trends stay believable. For reference, on
   2026-12-13 tenant B held 1,104 receipts, 1,676 purchase lines, 254 inquiries, 214 complaints, 247 feedback rows and
   224 customers.
6. Keep going through `tools\Invoke-AppSql.ps1 -Database TenantB_Aperture`. Never print connection strings or values
   from `appsettings*.json`.

## Verify

- Run it twice with `-Until <today>`. The second run removes the first run's rows and adds the same number back, and
  every other row in the counts stays the same.
- After a run, each seeded table holds exactly 200 rows with the script's marker (`Purchases`: at least 200).
- `SELECT COUNT(*) FROM dbo.Receipts WHERE PurchaseDate = '<today>'` is above 0 in `TenantB_Aperture`.
- With the test API on 7199 (`tools\checks\Start-TestApi.ps1 -Port 7199`, never port 7117):
  `tools\checks\Invoke-Regression.ps1` passes 19 of 19.
- Customer risk counts (`vw_CustomerRisk`, grouped by segment) are the same before and after.

Commit only `tools\Seed-DemoUntil.ps1`, and say in the message which marker you chose.

## Follow-up (2026-12-13, after 3e3cae5): spread the rows out

3e3cae5 works: 200 marker rows per table (300 purchase lines), and the regression passes 19 of 19. But because the
script starts the day after the newest non-seeded receipt (2026-12-11), all 200 receipts fell on Dec 12 and 13, 100 a
day. Tenant B normally has about 0.5 receipts a day, so December's Sales view, Home and the dashboard trend charts show
a spike. The 200 complaints in two days also nearly match the store's whole history of 214.

Change the date range, and keep everything else (marker, counts, attribution, customer rules, one transaction):

1. Spread the rows over a fixed window of the 30 days ending on `-Until` (with `-Until 2026-12-13`, that's Nov 14 to
   Dec 13). Don't start the day after the newest receipt any more. The seeded rows sit alongside the existing ones in
   that window, and non-seeded rows are never touched. Add a `-Days` parameter (default 30) and document it in the
   header.
2. Vary the daily counts the way real trading does: fewer on weekdays, more on Saturdays and Sundays, and none on any
   date after `-Until`. Every day in the window has at least one receipt, and today (`-Until`) has some.
3. Spread inquiries, complaints and feedback across the same window. Complaints older than 7 days are resolved, and
   `ResolvedAt` falls after `CreatedAt`. No more than about 10 complaints are open at once, so the open-complaint
   numbers on Home stay believable.
4. Per-customer dates stay in order. A customer seeded with an older purchase must not end up looking more recent than
   their real last purchase in a way that moves them between risk segments.

Verify:

- Before the run, write down `SELECT Segment, COUNT(*) FROM dbo.vw_CustomerRisk GROUP BY Segment`. It reads Active
  154, At risk 38, Lost 10, New 4 with the current seed in place. The numbers are the same after the run.
- `SELECT PurchaseDate, COUNT(*) FROM dbo.Receipts WHERE CONVERT(varchar(36), ClientRowId) LIKE 'D3005EED-%'
  GROUP BY PurchaseDate` covers 30 dates, and no date has more than 15.
- Counts are still exactly 200 per table (`Purchases` at least 200), and a second run gives the same counts.
- `tools\checks\Invoke-Regression.ps1` against the test API on 7199 passes 19 of 19.

Commit only `tools\Seed-DemoUntil.ps1`.
