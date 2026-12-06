# Retention emails through the Gmail API: design (phase 8a)

Status: draft for the user's review. Nothing here is built yet.

Sources: D7 in `prompts\02-revision-prompt.md`, phase 8 in `audit\REVISION-PLAN.md`, the audit's RET-01 to RET-04 and Appendix G. On 2026-12-07 the user moved phase 8 ahead of phases 5 to 7. Two pieces planned for phase 6 come with it, because the emails need them: the consent fields (task 6.2, FLD-02) and `SecretProtector` (from SEC-06).

## 1. What it is

A Manager or Admin Client, in Retention › At risk, picks a few at-risk customers who agreed to promo emails and sends each one an offer from a store template. Each email is one logged retention action of type "Email offer" (UC-07), with the same fields as a hand-logged action. It is one offer per at-risk customer inside UC-07, not a campaign tool.

The kind of component:
- **The API's routes:** HTTP endpoints, called only by the WinForms client, plus one public unsubscribe page.
- **Gmail:** an outbound call from the API to Google (the token exchange, then the send).
- **No background job.** A send runs inside the request that asked for it. The batches are small: a few customers, and a cap under 500 emails a day.

Load: very low. One store sends tens of emails on a busy day, so the database and Gmail's limits set the design, not speed.

## 2. Data (tenant migrations on A, B and C)

### 2.1 Consent on `Customers` (migration `EmailConsent`, task 6.2 moved here)

| Column | Type | Rule |
|---|---|---|
| `EmailOptIn` | `bit NOT NULL DEFAULT 0` | Never pre-ticked. Can be ticked only when the email is filled in |
| `EmailOptInAt` | `datetime2 NULL` | Store time when it was ticked |
| `EmailOptInSource` | `nvarchar(20) NULL` | `Counter` (asked in person) or `Edit` (changed later) |
| `EmailOptInBy` | `nvarchar(100) NULL` | Who ticked it |
| `EmailOptOutAt` | `datetime2 NULL` | Set by the unsubscribe link, or by unticking. Once set, the customer can't be selected |
| `UnsubscribeToken` | `uniqueidentifier NULL`, unique where not null | Set when consent is first given; never shown on a screen |

The existing 260 customers keep `EmailOptIn = 0`. Nobody is emailed until a person ticks the box. The checks tick it for a few test customers in tenant B, then untick it afterwards. Offline contact payloads carry the consent fields; an older payload without them means "not given".

### 2.2 New tenant tables (migration `RetentionEmail`)

**`EmailTemplates`**: a store list, edited in Store settings.

| Column | Type |
|---|---|
| `TemplateId` | `int` identity |
| `Name` | `nvarchar(60)`, unique |
| `Subject` | `nvarchar(150)` |
| `Body` | `nvarchar(4000)`, plain text with `{FirstName}`, `{StoreName}`, `{LastCategory}`, `{VoucherCode}` and `{ValidUntil}` |
| `IsActive`, `SortOrder` | as the other store lists |

**`EmailSends`**: one row per email.

| Column | Type | Rule |
|---|---|---|
| `SendId` | `int` identity | |
| `ActionId` | `int`, FK to `RetentionActions`, **unique** | One email per action, so no double send |
| `CustomerId` | `int`, FK, indexed with `SentAt` | Used for the cooldown |
| `ToAddress` | `nvarchar(256)` | Where it actually went. In test mode that is the allow-listed address |
| `IntendedAddress` | `nvarchar(256)` | The customer's own address |
| `Subject`, `Body` | as sent | |
| `GmailMessageId` | `nvarchar(64) NULL` | |
| `Status` | `nvarchar(12)` | `Sending`, `Sent` or `Failed` |
| `Error` | `nvarchar(300) NULL` | Google's error code and short reason. Never a token |
| `TestMode` | `bit` | |
| `SentAt`, `SentByUserId`, `SentByName`, `Attempts` | | |

**`GmailConnection`**: one row per tenant (`ConnectionId = 1`, like `TenantSetting`).

| Column | Type |
|---|---|
| `RefreshTokenEnc` | `nvarchar(1024)`, encrypted by `SecretProtector` |
| `ConnectedAt`, `ConnectedByName` | |
| `Status` | `Connected` or `Expired` |
| `LastError`, `LastErrorAt` | |

There is no row before the first connection. "Disconnect" deletes the row.

**Additions to existing tables:**
- `TenantSettings`: `PromoCooldownDays int NOT NULL DEFAULT 30` (from 7 to 365) and `PromoDailyCap int NOT NULL DEFAULT 100` (from 1 to 400, under Gmail's limit of about 500 a day for a personal account).
- `RetentionActionTypes`: `Code nvarchar(20) NULL`, unique where not null. The migration adds the type "Email offer" with `Code = 'EMAIL_OFFER'` to A, B and C. The code finds it, not the display name. The Admin can rename it but can't deactivate it.

### 2.3 Rules that always hold

1. **Who can be selected:** active, at risk (in `vw_CustomerRisk`'s at-risk segments), `EmailOptIn = 1`, `EmailOptOutAt IS NULL`, a valid email, no Pending action, and no `Sent` email within `PromoCooldownDays`. Every other row shows why it can't be selected: "No consent", "Unsubscribed", "No email", "Has a pending action", or "Emailed 12 days ago (wait 30)".
2. **One email, one action:** each email is exactly one `RetentionActions` row (Pending, type `EMAIL_OFFER`) and one `EmailSends` row. The existing index that allows one Pending action per customer still holds.
3. **Test mode:** with test mode on, no email goes to a customer's address (section 5).
4. **Tokens stay on the server:** the refresh token exists only encrypted in the tenant database, and the access token only in the API's memory. Neither one ever reaches a laptop or a log.

### 2.4 SecretProtector (moved here from SEC-06)

- **File:** `Aperture.infrastructure\services\SecretProtector.cs`, with `string Protect(string plain)` and `string Unprotect(string cipher)`.
- **Format:** AES-256-GCM, written as `v1:` + Base64(12-byte nonce, ciphertext, 16-byte tag).
- **Key:** `Secrets:MasterKey`, 32 random bytes in Base64, kept in the API's user secrets locally and in the host's configuration once hosted. `Aperture.api.csproj` gets a `UserSecretsId`.
- **Missing key:** the API still starts. Email shows "Not set up" and every email route answers 503 "Email isn't set up on the server."
- **Later:** phase 6 reuses the same class for the tenant SQL passwords.

## 3. Routes

All routes go under `tenant/email/` and go through the existing `Gate(u)`: Basic plan gets 403 "Retention comes with the Standard and Premium plans." All are online only.

| Route | Who | Does |
|---|---|---|
| `GET status` | Manager, Admin Client | Set up or not; connected, expired or not connected; connected at and by; test mode on/off; today's sent count and the cap; cooldown days |
| `POST connect/start` | Admin Client | Takes `{ redirectUri, codeChallenge, state }` and returns Google's authorization URL (client ID, `gmail.send` scope, `access_type=offline`, `prompt=consent`, PKCE S256) |
| `POST connect/finish` | Admin Client | Takes `{ code, codeVerifier, redirectUri }`, exchanges them at Google's token endpoint with the client secret, encrypts and stores the refresh token, then answers with the status |
| `DELETE connect` | Admin Client | Revokes the token at Google (best effort) and deletes the row |
| `GET/POST/PUT templates` | read: Manager, Admin Client; write: Admin Client | The store list, with the same paging and validation as the other lists |
| `GET recipients?customerIds=` | Manager, Admin Client | For each customer: can it be selected, and if not, why |
| `POST preview` | Manager, Admin Client | Takes `{ templateId, customerIds, voucherCode, validUntil }` and returns each customer's subject and body, and where the email would go in test mode |
| `POST send` | Manager, Admin Client | See 3.1 |
| `POST sends/{id}/retry` | Manager, Admin Client | Sends a `Failed` row again with the same subject and body, updates that row, and adds 1 to `Attempts` |
| `GET sends?actionId=` or `?customerId=` | Manager, Admin Client | The send rows (shown in the action panel and the customer's history) |
| `GET /unsubscribe?t=…` and `POST /unsubscribe?t=…` | anyone (no sign-in) | See 3.2 |

### 3.1 `POST tenant/email/send`

The body is `{ templateId, customerIds (1 to 20), voucherCode?, validUntil?, insightSource, justification (15+ characters, as today), assignedToUserId, dueDate }`. Steps:

1. Check the plan, the role, the connection (`Connected`), the key and the fields, all with the same messages as the action form.
2. Take `sp_getapplock 'email-send'` inside a transaction. Re-check every customer against rule 2.3.1 and check today's count plus this batch against `PromoDailyCap`. If any customer fails a check, refuse the whole request and name each one with the reason. Nothing is half-sent.
3. In the same transaction, insert one `RetentionActions` row and one `EmailSends` row (`Sending`) per customer, then commit. The risk reasons are copied from the view, as the action form does now.
4. For each row, outside the transaction: route the recipient (section 5), build the message, call Gmail's `users.messages.send`, then update the row to `Sent` with the message ID, or to `Failed` with the error.
5. Answer with one result per customer.

A failed email leaves its action Pending and its row `Failed`, with a Retry button. The action is still a real retention action, and the manager records its outcome as usual.

**The message itself:**
- Plain text in UTF-8, with no `From` header, so Gmail uses the connected account.
- The API adds a footer the template can't remove: "You received this because you agreed to offers from {StoreName}. Unsubscribe: {link}".
- It sets `List-Unsubscribe: <link>` and `List-Unsubscribe-Post: List-Unsubscribe=One-Click`, which Gmail's sender guidelines ask for.

### 3.2 Unsubscribe

- **The token:** `t` is Base64url of `{companyId}:{UnsubscribeToken}`. The API finds the store's database with `TenantDbContextFactory.CreateAsync(companyId)` and sets `EmailOptOutAt` if it's empty.
- **The page:** it always answers "You're unsubscribed from {StoreName}'s offers.", even for an unknown token, so nobody can use it to test which tokens exist. It runs no script and sets no cookie.
- **The link's address:** it comes from `Email:PublicBaseUrl`. With the API on localhost, the link opens only on the laptop. D7 accepts this; it works for every recipient once the API is hosted.

## 4. The Gmail connection (OAuth, Desktop app client)

1. The Admin Client clicks **Connect Gmail** in Store settings.
2. The client makes a PKCE verifier (32 random bytes, Base64url), the S256 challenge and a random `state`. It listens with a `TcpListener` on `127.0.0.1` on a port the system picks, which needs no admin rights. It calls `connect/start` with `http://127.0.0.1:<port>/`.
3. The client opens the returned URL in the system browser, not an embedded browser, as Google requires. The user signs in with the sending account and allows "Send email on your behalf".
4. Google redirects to the loopback address. The client checks that `state` matches and answers the browser with a short "You can close this tab" page. It then sends the code, the verifier and the redirect URI to `connect/finish`. The listener closes after one request or 3 minutes.
5. The API exchanges the code with `Google:ClientId` and `Google:ClientSecret` from its user secrets, keeps the refresh token encrypted, and keeps the access token in `IMemoryCache` under `gmail:{companyId}` until a minute before it expires.

The scope is `https://www.googleapis.com/auth/gmail.send` only. Because of that, the API can't read the account's address, so the status shows when and by whom the store connected, not the address. Gmail fills in the From address itself.

**When the connection expires:** Google answers `invalid_grant` when the refresh token expires (after 7 days for apps in Testing) or is revoked. The API then sets `Status = Expired` and stops sending. Store settings shows "Expired · Reconnect" and the send step says "Gmail needs reconnecting in Store settings." Reconnect right before the demo.

The API calls Google with a plain `HttpClient` (one typed client, a 30 s timeout), not the Google SDK. Two endpoints and a MIME string don't justify a new package.

## 5. Test mode and the recipient router (RET-03)

`EmailRouter.Route(string customerEmail, out string subjectPrefix)` returns the address to use. Every send path calls it: send and retry.

- **Configuration:** `Email:TestMode` comes from the API's configuration and defaults to `true`. A store setting can't turn it off; only the person running the API can.
- **The allow-list:** the signed-in user's own email (if their account has one), plus `Email:TestRecipients` (semicolon-separated, from user secrets).
- **Allow-listed address:** the email goes to it unchanged.
- **Any other address:** the email goes to the signed-in user's email, or to the first test recipient if the user has none. The subject starts with `[TEST for <customer address>]`.
- **Empty allow-list:** the send is refused with "Add a test recipient (see docs\GMAIL-SETUP.md) before sending in test mode."
- **Every seeded customer** uses `example.com` (audit H4), so in test mode none of them gets mail.

## 6. Screens

The new screens are built in the Visual Studio designer, in the use-case folders.

**Configure Store Settings › Email**, a new section for the Admin Client:
- **Status line:** "Not set up on the server", "Not connected", "Connected 7 Dec 2026 by Liza Dela Cruz" or "Expired · Reconnect".
- **Buttons:** Connect Gmail / Disconnect.
- **Templates:** the list editor, plus a template panel with a multi-line body and the placeholders listed under it.
- **Settings:** the cooldown days and the daily cap.

**Manage Retention Actions › At risk** (`RiskListView`):
- A check column, plus a "Can't email" column that gives the reason on rows that can't be selected.
- **Email offer…** opens `EmailOfferPanel`, a side panel like `LogActionPanel`. It is enabled when at least one row is ticked, the client is online, and the user is a Manager or Admin Client on Standard or Premium. On Basic the button isn't there.

**`EmailOfferPanel`:**
- **Banner:** "Test mode: emails go to you and the test recipients" while test mode is on.
- **Fields:** the template, the voucher code, valid until, Based on, the justification (15+ characters), the assignee and the due date (default today + 14 days).
- **Preview:** a customer list; picking one shows its subject and body.
- **Counter:** "12 of 100 sent today".
- **Send:** disabled while sending. The panel then lists each customer as Sent or Failed, with **Retry** on failed rows.

**Action panel and customer history:** an Email offer action shows its email (where it went, when, Sent or Failed).

**Contact panel** (task 6.2): an "OK to send promos by email" checkbox, never pre-ticked and enabled only when Email is filled in. The consent date and source show read-only.

## 7. Failure modes

| What happens | What the user sees | What the system does |
|---|---|---|
| Server key or Google credentials not set | "Email isn't set up on the server." | 503. Nothing is stored |
| Google says `invalid_grant` | "Gmail needs reconnecting in Store settings." | Marks the connection Expired. Rows stay `Sending` until marked Failed, then can be retried after reconnecting |
| Gmail 429 or 5xx, or a network error to Google | That customer shows Failed with "Gmail is busy, try again" | Row `Failed` with the code. Retry sends it again. No automatic retry loop |
| Gmail's daily limit | Failed, "Gmail's daily limit reached" | Row `Failed`. Our cap of 400 or less normally prevents it |
| API stops between the commit and Gmail's answer | The row shows "Not confirmed: check the Sent folder before retrying" | A `Sending` row older than 5 minutes is shown that way. Retry is allowed, with that warning |
| Two managers send to the same customer | The second gets "Bea Villanueva already has a pending action." | The applock and the one-pending index refuse the second |
| Cooldown or cap reached | Refused, naming the customers and the reason, or "Today's limit is 100; 95 sent, 8 selected." | 409. Nothing is sent |
| Customer unsubscribes, then someone sends | The row can't be selected; the API refuses too | Rule 2.3.1 is checked again inside the lock |
| Unknown or repeated unsubscribe token | The same "You're unsubscribed" page | Does nothing, or sets the date once |
| Key changed, so the token can't be decrypted | "Gmail needs reconnecting in Store settings." | Treated like `invalid_grant` |
| Client offline | Email offer is disabled: "Needs a connection" | No offline queue for emails |

## 8. Who can do what

| Action | Super Admin | Admin Client | Manager | Staff | Basic plan |
|---|---|---|---|---|---|
| Connect, disconnect, templates, cooldown, cap | no | yes | no | no | 403 |
| See status, preview, send, retry | no | yes | yes | no | 403 |
| Tick consent on a contact | no | yes | yes | yes | yes (the field exists on every plan) |

Enforcement:
- **In the API:** the role policies (`AdminClient`, `ManagerOrAdmin`), with `Gate(u)` for the plan.
- **In the client:** it hides what the API would refuse.
- **The store's database:** always comes from the token's company. The only route without sign-in is unsubscribe, which can only set one customer's opt-out date.

The assignee rule stays as it is: Staff or Manager of the same company.

## 9. Repeated and simultaneous requests

- **Double-clicking Send:** the button is disabled while sending. A second request for the same customers is refused by the one-pending rule.
- **Retry:** only for `Failed` rows, or `Sending` rows older than 5 minutes. It updates the same row, so a customer never gets two rows for one action.
- **Two senders at once:** `sp_getapplock` makes the cap and cooldown checks happen one at a time per store.
- **Connect twice:** the second `connect/finish` replaces the row.
- **Disconnect while sending:** the remaining rows of that batch fail with "Gmail was disconnected."

## 10. What gets logged

- **The request line:** method, path without the query, status, milliseconds and statement count. It stays as it is, so the unsubscribe token isn't logged.
- **One line per email:** `email send action={id} status={Sent|Failed} gmail={code} test={bool} ms={n}`. No address, subject, body, code or token.
- **Connection events:** connect, disconnect and expiry, with the user's name and the time.
- **Health:** `GET status` doubles as the check: set up, connected, today's count, last error.

## 11. Build order (phase 8b)

| Task | What | Checks |
|---|---|---|
| 8.0 | `SecretProtector` and `UserSecretsId`; migration `EmailConsent` and the contact checkbox (task 6.2) | Round-trip tests; a tampered cipher fails; consent shows date and source; old offline payloads sync as "not given" |
| 8.1 | Migration `RetentionEmail` (templates, sends, connection, settings, type code, the Email offer type) on A, B and C | Reviewed with `backend-design:review-migration`; V-numbers |
| 8.2 | Connection: routes, loopback client, Store settings section | Connect and disconnect work; the database holds only `v1:…`; `invalid_grant` shows Expired |
| 8.3 | Templates, recipients, preview, send, retry, `EmailOfferPanel` | Done-when list below |
| 8.4 | `EmailRouter` and `tools\checks\Check-EmailRouter.ps1` | Non-allow-listed address, empty allow-list, retry |
| 8.5 | Unsubscribe page and headers | The link sets `EmailOptOutAt`; the customer can't be selected again |
| 8.6 | `docs\GMAIL-SETUP.md` | You do the Google Cloud Console steps and set the secrets |
| 8.7 | Defense notes in `handoff.md` | Ask before editing `01 Documentation` |

**Done when** (test mode, tenant B):
- A send to 2 at-risk customers makes 2 actions and 2 `EmailSends` rows with Gmail message IDs, and reaches only allow-listed addresses.
- A second send within the cooldown is refused with the reason.
- The unsubscribe link sets `EmailOptOutAt`, and that customer can't be selected again.
- Connect and disconnect work, and the token can't be read in the database.
- Shutter Corner (Basic) sees no send option, and the API answers 403.
- V-regress stays at the baseline.
- The test actions, sends and consent ticks are backed up and removed afterwards.

**Your part:** before 8.2 can be checked end to end, you do these, following `docs\GMAIL-SETUP.md`:
- create the Google Cloud project and the Desktop app client;
- set `Google:ClientId`, `Google:ClientSecret`, `Email:TestRecipients` and `Secrets:MasterKey` in the API's user secrets;
- go through Google's consent screen with the sending account.

I never see these values. Until they are set, everything except the real send can be built and checked. The send itself is checked with a stand-in for Gmail's endpoint, then once more for real after you connect.
