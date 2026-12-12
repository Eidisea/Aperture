# 05 Backend: messaging, email blocks, report layout (B1 to B3)

**Status: APPROVED by the user on 2026-12-12, to start after `mvcdb-done`.** Start only after the database
revision is finished (tag `mvcdb-done`) and the user types **"go"**.

**For:** the backend agent (Gemini).
**From:** Claude (Opus 5.5), who wrote `03-backend-handoff.md` and `04-mvc-database-revision.md` and is building the
client redesign (U1 to U11) in `Aperture\`.
**Written:** 2026-12-12, against commit `e307c25` (R5c). Section 1's facts must be checked again at `mvcdb-done`:
R6 to R9 may move things.

**Why this exists.** The client redesign (private spec "Aperture redesign spec", sections 5 and 6) adds three things the
API can't serve yet:

| Step | What | Client screen waiting on it |
|---|---|---|
| B1 | Staff messages and notifications | U9 Messages, the full bell panel, Windows notifications |
| B2 | Email templates built from blocks, with images | U8 email builder and the Email offer preview |
| B3 | A standard business-report layout for both PDFs | none (the Reports preview already shows whatever PDF the API builds) |

The user may drop any of the three. Do them in order, each with its own safe stop.

---

## 1. Starting points (verify each one first)

- Layers as graded: controllers in `Aperture.api\Controllers\Tenant\`, services in `Aperture.api\Services\`, entities and
  models in `Aperture.domain\`, EF configuration and repositories in `Aperture.infrastructure\`. Follow what
  `04` made of them; don't add a second pattern.
- Email today: `Controllers\Tenant\EmailController.cs` (`[Route("tenant/email")]`: status, connect, settings,
  templates GET/POST/PUT, recipients, preview, send, retry, sends), `Services\EmailService.cs`, `Services\Email\`.
  Templates send as plain-text MIME.
- Reports: `Aperture.api\Reports\BiReport.cs`, `OperationalReport.cs`, `BiCharts.cs` (PDFsharp-MigraDoc).
  Chart colors come from `Shared\BiChartKit.cs`, which the client also uses.
- User ids across the master and store databases: use whatever `04` (R1/R6) settled. Don't invent another.

## 2. Your lane

Same as `04` section 2, with the same "must not change" list (the client `Aperture\`, `Shared\BiChartKit.cs`, the
harnesses, `ui-check\`, `prompts\`, packages without asking, secrets). Outputs go in `docs\backend-05\`.
If something needs the client to change, write it in `docs\backend-05\HANDOFF-TO-CLAUDE.md`.

## 3. Rules

- **Add, never change.** No existing route, verb, query parameter, JSON field, status string, status code or PDF file
  name changes. New tables and routes only. The one existing table that changes is `EmailTemplates` (one nullable
  column, B2). The one existing answer that grows is `POST /tenant/email/preview` (one field, B2).
- **Database design is graded.** Lookup tables instead of status strings; real foreign keys (one per kind of linked
  record) instead of a polymorphic link; CHECK constraints for the rules below; indexes for the questions the screens
  ask (named below). Every migration has a working `Down()`. Store databases in the order C, then A and B.
- **Seed:** the tenant seed generators produce a few conversations, messages and notifications for tenant C (reseed C
  only; A or B needs the user's yes), and one template with blocks.
- `04` sections 4.2 (one transaction never spans two repositories; no `IQueryable` from repositories) and 4.4
  (secrets, ports 7199/7198 only, demo users, nothing outward, `Build-All.ps1`, one commit per phase) apply.
- **Nothing outward:** B2 test sends go only through the existing test mode (test recipient). Never send to a seeded
  customer address.

## 4. B1: messaging and notifications

### Tables (store database)

| Table | Columns | Rules and indexes |
|---|---|---|
| ConversationKinds | KindId (key), Name (unique) | Seed: Branch team, Direct |
| Conversations | ConversationId (key), KindId, BranchId (null unless Branch team), CreatedAt | CHECK: a Branch team has a BranchId; a Direct has none. One Branch team per branch (filtered unique index) |
| ConversationMembers | ConversationId + UserId (key), LastReadMessageId (null), JoinedAt | Index on UserId |
| StaffMessages | MessageId (key), ConversationId, SenderUserId, Body (nvarchar 2000), CustomerId, ComplaintId, InquiryId, ItemId (each null, each a real FK), SentAt | CHECK: at most one of the four links is set; Body not blank. Index (ConversationId, MessageId) |
| MessageMentions | MessageId + UserId (key) | |
| NotificationKinds | KindId (key), Name (unique) | Seed: Mention, Direct message, Back in stock, Complaint near limit, Complaint past limit, Retention action due, Assigned to you |
| Notifications | NotificationId (key), UserId, KindId, Title (nvarchar 200), MessageId, CustomerId, ComplaintId, InquiryId, ItemId, ActionId (each null, real FKs), CreatedAt, ReadAt (null), NoticeDay (date, null) | Index (UserId, NotificationId DESC); filtered index on unread (ReadAt IS NULL); unique filtered index (UserId, KindId, ComplaintId/ActionId/ItemId, NoticeDay) stops duplicate daily notices |

Every user of a branch belongs to its Branch team conversation (keep membership in step when users are added, moved
or disabled). A Direct conversation has exactly two members; finding one for the same pair returns the existing one.

### Events

- Saving a message with mentions creates one **Mention** per mentioned member (not the sender). A message in a Direct
  conversation creates one **Direct message** for the other member. Same transaction as the message.
- A stock change that takes an item with open waitlist entries from 0 to above 0 creates **Back in stock** for the
  branch's Managers and Staff (one per user per item per day).
- A hosted background job every 15 minutes adds **Complaint near limit** (one day left), **Complaint past limit** and
  **Retention action due** (due today or overdue, for the assignee), at most one per record, kind and day.
- Assigning a retention action to someone else creates **Assigned to you**.

### Endpoints (all signed-in store staff; a user only ever sees their own conversations and notifications)

| Route | Does |
|---|---|
| `GET /tenant/staff` | People the user can message: `[{ userId, fullName, role, branchName }]`, active users of the store, self excluded |
| `GET /tenant/conversations` | `[{ conversationId, kind, title, branchId, otherUserId, lastMessage, lastSentAt, unread }]`, newest activity first. `title` is the branch name or the other person's name |
| `POST /tenant/conversations/direct` | Body `{ userId }`; returns the conversation (found or new) in the same shape |
| `GET /tenant/conversations/{id}/messages?after=&before=&size=` | `{ items: [{ messageId, senderUserId, senderName, body, sentAt, link }], total }`, oldest first within the page; `link` is null or `{ kind: "Customer" or "Complaint" or "Inquiry" or "Item", id, label }` |
| `POST /tenant/conversations/{id}/messages` | Body `{ body, link: { kind, id } or null, mentions: [userId] }`; returns the saved message. 403 if not a member; 400 with `errors.body` when blank or over 2,000 |
| `POST /tenant/conversations/{id}/read` | Body `{ messageId }`; moves LastReadMessageId forward only |
| `GET /tenant/notifications?after=&size=` | `{ items: [{ notificationId, kind, title, createdAt, read, link }], total, unread }`, newest first; `after` returns only newer ones (the client polls every 15 s) |
| `POST /tenant/notifications/read` | Body `{ ids: [..] }` or `{ all: true }` |

Polls must be cheap: `GET /tenant/notifications?after=` with nothing new runs one indexed query.

## 5. B2: email blocks and images

### Tables

| Table | Columns | Rules |
|---|---|---|
| EmailBlockTypes | BlockTypeId (key), Name (unique) | Seed: Header image, Heading, Text, Image, Button, Divider |
| EmailImages | ImageId (key), FileName, ContentType, Width, Height, SizeBytes, Bytes (varbinary(max)), UploadedAt, UploadedByUserId | CHECK ContentType in (image/jpeg, image/png); SizeBytes <= 409600 |
| EmailTemplateBlocks | BlockId (key), TemplateId (FK, cascade delete), BlockTypeId, SortOrder, Text (nvarchar 2000), ImageId, AltText, LinkUrl (each null) | Unique (TemplateId, SortOrder). CHECK: Header image and Image need ImageId and AltText; Button needs Text and a LinkUrl starting `https://` |
| EmailTemplates | + PreviewText (nvarchar 150, null) | The only change to an existing table |

### Endpoints

| Route | Does |
|---|---|
| `GET /tenant/email/templates/{id}/blocks` | `{ previewText, blocks: [{ blockId, type, sortOrder, text, imageId, altText, linkUrl }] }` in order |
| `PUT /tenant/email/templates/{id}/blocks` | Same shape (without blockId); replaces all blocks in one transaction and rewrites the template's plain-text Body from them |
| `POST /tenant/email/images` | multipart, one file; checks the bytes really are JPEG or PNG (magic numbers, not the name) and the size; returns `{ imageId, width, height, sizeBytes }` |
| `GET /tenant/email/images/{id}` | The image bytes with its content type; signed-in store staff only |
| `POST /tenant/email/preview` | Unchanged request; the answer gains `html` (null for a template without blocks) beside what it returns now |

### Sending and HTML

- A template with blocks sends multipart/alternative: the plain-text part (Body) and an HTML part, with images as
  inline parts referenced by `cid:`. The preview's `html` uses `data:` or `GET /tenant/email/images/{id}` URLs instead,
  so the client can show it. A template without blocks sends exactly as today.
- The HTML: 600 px single column built from tables with inline styles; alt text on every image; the button is HTML,
  not an image; the store's name and the Unsubscribe link in the footer; placeholders (`{FirstName}` …) filled as now.
- Send, retry, limits, test mode and the List-Unsubscribe headers keep working as today.

## 6. B3: report layout

Only `Aperture.api\Reports\` changes: `BiReport.cs`, `OperationalReport.cs`, and one shared part for the cover,
header, footer and tables. No endpoint, query or number changes.

- Cover with the store, period and contents; an executive summary with a KPI scorecard; numbered figures ("Figure 1")
  that keep today's R3 text; tables with totals; an appendix of KPI definitions.
- PDF charts use the app's chart colors from U1 (the defaults already in `Shared\BiChartKit.cs`: amber main series,
  graphite where espresso was, cool greys for bands). The Graph 1 caption in `BiInsights.cs` keeps naming the colors the
  chart actually draws.
- Check: the same numbers as today's PDF, page by page (`Compare-BiSummary.ps1` plus a text extract of both PDFs).

## 7. Safe stop (each of B1, B2, B3)

As `04` section 5: `Build-All.ps1` (no new warning), migrations in order, test API on 7199, `Compare-BiSummary`
(0 differences), routes diff shows **only the new routes**, GET answers identical for every existing case, client
regression unchanged, layer check passes, stop the test APIs, commit and tag `b1-done` / `b2-done` / `b3-done`, report in
12 lines, wait for "go". Add a `Check-Messaging.ps1` (B1: two demo users message and mention each other, then the
script deletes only the rows it made) and `Check-EmailBlocks.ps1` (B2: save blocks on a test template, preview, no send).

## 8. Stop and ask when

- a change would alter an existing route, field, status code, number or the SQL statement count of an existing request
- something needs the client to change, or a package is needed
- reseeding A or B, or any delete outside rows a check script made itself
- a check that passed before fails twice
