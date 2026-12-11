# Frontend pass F5: the counter screens

FRONTEND-HANDOFF §6.2 items 7 and 8 (backend Phase 7). Record sale, the sale panel, Void sale and an inquiry's Mark converted.

- **Record sale**: a product line gets an optional **Serial no.** box under its item (≤ 40, sent as `lines[].serialNo`); a service line or an empty line has none, and the row is only as tall as it needs. The form checks the API's limits before any request: quantity 1–999, amount over ₱0 and at most ₱1,000,000 a line, a date no more than a year back (the date picker stops there). The server's line errors (`errors.qty`, `errors.amount`, `errors.serialNo` with `line`) go under that line's control.
- **Sale panel**: a product line reads "Item · SN …" and wraps instead of cutting a long serial; a voided sale's callout reads "Voided Dec 12, 2026 · Duplicate entry · note" and grows to fit the note.
- **Void sale**: the free-text reason is replaced by the API's five reasons as chips (Wrong item, Wrong amount, Customer returned it, Duplicate entry, Other), none picked at first, plus an optional one-line note (≤ 200). No reason or a long note shows under its field without a request; `errors.reason` / `errors.voidNote` from the server do the same. Body `{ reason, voidNote }`.
- **Mark converted** (an Open inquiry): "The sale it became (optional)" lists "No receipt", then the customer's recorded receipts, newest first (`GET tenant/sales?customerId=…&status=Recorded`), as "OR … · Oct 9 · ₱15,990". The PUT carries `convertedReceiptNo` (null for No receipt); `errors.convertedReceiptNo` goes under the picker. A customer with no sales gets a line saying so and a disabled picker. An inquiry that already became a sale lists "The sale it became" in its details.
- Shared: a side panel's Save button widens to the left for a long action ("Mark converted", "Send again") instead of cutting its text.

## Checks (test API on 7199)

- `f5beh.txt` 43/43, as aperture.admin (Aperture Digital Cameras). **Live writes:** each run records one sale (1 × Aputure Amaran 100d, ₱100, serial `F5-CHECK-…`) for Miguel Cabrera and then voids it ("Duplicate entry", note "F5 check: harness sale"); the stock comes back (checked). The voided receipt stays in the history, as every void does. Three runs left S-2026-0001 to S-2026-0003, all voided. Inquiry status changes get made-up replies: **no inquiry changes** (checked: still Open).
- `f4beh.txt` 67/67 (its writes put back as before), `f3beh.txt` 48/48, `f1beh.txt` 74/74, `r3beh.txt` 44/44, `r5beh.txt` 33/33, `regression.txt` 18 of 19 (the known "This month" failure).
- Shots: `f5-<name>-100.png` (96 DPI thread) and `-150.png` (native): record-sale-serial, record-sale-qty-error, sale-voided-serial (the sale f5beh voided), void-dialog, void-dialog-no-reason, void-dialog-picked (never saved), inquiry-converted-picker, inquiry-converted-error (a made-up 400).

## Not covered

- An inquiry that already has a converted receipt: none exists in this store, so that line is only built, not seen.
- The sales list's search by serial is the server's (`q`); the offline rows saved on this computer are not searched by serial.
