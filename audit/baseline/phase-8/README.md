# Phase 8: Retention offers by email (D7, UC-07)

Run on 2026-12-07, before phases 5 to 7 (the user's request). Design: `docs\RETENTION-EMAIL-DESIGN.md` (a0abddd).

## What changed

| Part | Commit | What |
|---|---|---|
| 8.0 consent and key | 2a7fb95 | "OK to send promos by email" on the contact panel; consent fields on Customers (migration EmailConsent on A, B, C); SecretProtector (AES-256-GCM, Secrets:MasterKey) |
| 8.1 data | 3d7e483 | EmailTemplates, EmailSends, GmailConnections, PromoCooldownDays (30), PromoDailyCap (100); "Email offer" action type (code EMAIL_OFFER) and the starter template "We miss you" on A, B, C |
| 8.2 to 8.5 API | 3afd53f | tenant/email/*: status, Gmail connect (loopback + PKCE, code exchanged by the API), disconnect, limits, templates, recipients with reasons, preview, send (up to 20), retry, sends; public /unsubscribe; test mode on by default |
| 8.2 client | db17db0 | Store settings › Email (Admin Client): status, Connect/Reconnect Gmail, Disconnect, limits, templates |
| 8.3 client, 8.6, 8.7 | 784f564 | Retention › At risk: tick column, "Can't email" reason, Email offer (n); the Email offer panel (template, voucher, valid until, Based on, why, follow-up, due, per-customer preview, results with Send again); the action panel shows its email; Log action no longer offers "Email offer"; `docs\GMAIL-SETUP.md`; defense note in handoff.md |

## Checks

| Check | Result | File |
|---|---|---|
| V-build | BUILD OK, no new warnings | (Build-All) |
| Check-Consent | 7 of 7 (RED first: 7 failed) | `consent-red.txt`, `consent-green.txt`, `consent-close.txt` |
| SecretProtectorCheck | 8 of 8 | `secretprotector.txt` |
| Check-Email (API, stand-in Gmail) | 31 of 31 (RED first: 28 failed) | `email-red.txt`, `email-green.txt`, `email-close.txt` |
| Check-EmailUi (screens, posted clicks, off-screen) | 23 of 23 | `email-ui.txt` |
| V-numbers: bi/summary vs `acb8171` | 0 differences | `v-numbers-vs-acb8171.txt` |
| V-regress | 18 of 19, the baseline (the "This month" filter, UI-03) | `regression.txt` |

Every check that wrote to tenant B printed its rows and then removed them, consent included ("left: sends 0, consent 0").

## Done-when (prompt §D7, test mode, tenant B)

- A send to 2 at-risk customers makes 2 actions and 2 EmailSends rows with message IDs; mail reaches only allow-listed addresses: Check-Email, Check-EmailUi. **Stand-in Gmail only. A real Gmail send waits for the user's Google setup.**
- A second send within the cooldown is refused, with the reason: Check-Email.
- The unsubscribe link sets EmailOptOutAt, and the customer can't be ticked again: Check-Email.
- Connect and disconnect; the token is stored encrypted (`v1:` + ciphertext, never the plain token): Check-Email.
- Shutter Corner (Basic) gets 403 from the API: Check-Email. The client hides the tick column and button below Standard (`RetentionEmailController.ShowsEmail`). **Not run on screen for a Basic user.**
- The regression passes at its baseline: yes.

## Not done or not verified

- No real email has been sent. That needs the user's Google Cloud project, Desktop client and user secrets (`docs\GMAIL-SETUP.md`).
- The Connect Gmail browser round trip was not run on screen; the harness connects the stand-in through the same two API calls.
- No screenshots of the new screens. Phase 5 restyles them; the screenshots come after that.
- "Send again" is only in the Email offer panel right after sending. The action panel shows a failed email and its reason but has no Send again button.
