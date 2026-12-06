# C4 - Speed audit, query path reading (Aperture CRM)

Step C4 of the read-only speed audit. This step is code reading only: nothing under APP was built, run or changed, and no SQL was run. The "measured" numbers come from the other audit steps' files, each cited by line: the C1 API timings (`audit\timings\api-timings-summary.txt`), the C2 network floor (`audit\timings\network-floor-raw.txt`) and the API console logs in the scratchpad (`audit\timings\api-run-1.log`, `audit\timings\api-run-2.log`).

- APP = `C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM`. Paths below are relative to APP.
- SP = `C:\Users\User\AppData\Local\Temp\claude\s\159354276770\scratchpad`.

## How the counts were made

- One awaited EF Core call is one SQL round trip. `ToPagedAsync` is two: a COUNT, then the page (`Aperture.api\Endpoints\Tenant\TenantApi.cs:38-46`, COUNT at :42, page at :43-44).
- Every tenant request opens the tenant database through `OpenAsync` (`TenantApi.cs:18-19`). That calls `TenantDbContextFactory.CreateAsync` (`Aperture.infrastructure\services\TenantDbContextFactory.cs:20-22`), which runs one master-database query for the store's database name (`Aperture.infrastructure\services\TenantDatabaseResolver.cs:17-19`). The counts below include this lookup.
- Cost per statement: the network floor is about 270-285 ms per round trip (`audit\timings\network-floor-raw.txt`, median 277 ms). All 231 commands EF logged in `audit\timings\api-run-2.log` took between 267 and 329 ms. In this report, "floor" means statements x 270 ms. Statements inside one request run one after another, so their times add up.
- **How to read the C1 table:** its "SQL stmts" column shows 1 for every tenant request, but that 1 is only the master lookup. The tenant DbContext is built with `new DbContextOptionsBuilder<TenantCrmDbContext>().UseSqlServer(...)` and no logger (`TenantDbContextFactory.cs:46-48`), so tenant statements never reach the log. The real counts are in section 2. The measured times agree with them: each request takes about statements x 280 ms.

## Short answer

The app is slow after sign-in because each screen is built from many SQL statements that run one after another. Each statement waits about 280 ms for the remote database, and nothing is cached. The biggest costs:

1. **Dashboard (`GET /tenant/bi/summary`):** 39 statements in a row. Measured 11.5 s median and 12.2 s cold (`audit\timings\api-timings-summary.txt:22`).
2. **Home right after a Manager signs in:** 10 requests at once, 57 statements in total. Three of them are the same follow-ups call, at 11 statements and about 3.2 s each. Measured wall time is 4.5 s warm and 8.2 s on the first burst (`api-timings-summary.txt:26`).
3. **The offline cache refresh, started at the same moment:** 7 more requests, one after another (22 statements, about 8.3 s in total, `api-timings-summary.txt:15-21`). They compete with Home for database connections.
4. **The uncached master lookup:** every tenant request spends about 280 ms looking up the store's database name first. It is never cached: 62 of the 92 SQL commands in `audit\timings\api-run-1.log` are this lookup.
5. **The first burst after the API starts** pays for new SQL connections and first-time EF work: +3.8 s on the Home burst (8.2 s against 4.5 s) and +2.0 s on the first tenant request (3,153 ms against 1,130 ms warm, `api-timings-summary.txt:5`).

## 1. Per-request overhead

| Item | What the code does | Evidence | Cost |
|---|---|---|---|
| Tenant lookup | Before any tenant SQL, every tenant request runs a `FirstOrDefault` on `CompanyDatabases` (CompanyId and IsActive, ordered by id) on the master database. There is no cache. | `TenantDatabaseResolver.cs:15-36` (query at :17-19), called from `TenantDbContextFactory.cs:22`. The resolver and factory are Scoped (`Aperture.api\Program.cs:26-27`), so nothing is kept between requests. | +1 round trip, about 280 ms per request (the 282 ms lookup at `audit\timings\api-run-1.log:139-141`). On a 3-statement list request, that is a third of the time. |
| Store settings | Follow-ups, availability, interactions and BI each read the single settings row again. There is no cache. | `Aperture.api\Endpoints\Tenant\SettingsEndpoints.cs:25-27`. Callers: `FollowUpEndpoints.cs:41`, `StockEndpoints.cs:71`, `InteractionEndpoints.cs:174`, `BiEndpoints.cs:130`. | +1 round trip on each of those requests |
| Server caching | None: no `AddMemoryCache`, no output cache, no response caching. | `Program.cs:17-112` (services at :17-82, pipeline at :101-112) | Every repeat call runs all its SQL again |
| Client caching | The client saves the store-list answers only as an offline fallback. Online calls always go to the API. | `Aperture\Core\Api\ApiClient.cs:106-107`; `Aperture\Core\Offline\Offline.cs:277-278` | No saving while online |
| Connection pool reuse | The tenant connection string is rebuilt the same way every time, so SqlClient reuses one pool per tenant database. EF opens and closes the connection around each query, which returns it to the pool between statements. | `TenantDbContextFactory.cs:37-44` (connection string), :46-50 (options and context) | Fine when warm. A burst of parallel requests needs more physical connections than the pool holds. Each new one costs a TCP, TLS and login exchange over the ~280 ms link (see PERF-06). |
| Retry | `EnableRetryOnFailure(3)` is set on the master context only. The tenant options have no retry. | `Program.cs:17-20`; `TenantDbContextFactory.cs:46-48` | No effect on speed while nothing fails; this is a reliability point, not a speed point. A network blip makes a tenant request fail. If retry is later added to the tenant context, the explicit transactions in `SalesEndpoints.cs:113` and `:237` must be wrapped in `CreateExecutionStrategy().ExecuteAsync(...)`, or EF will refuse to run them. |
| MARS | `MultipleActiveResultSets=True` is in the tenant connection string, but no code reads two result sets at once on one connection. | `TenantDbContextFactory.cs:37-44` | Small extra cost per command; it can be removed |
| Authentication | Only the JWT signature is checked; there is no database work per request. Plan, company and branch come from the token's claims. | `Program.cs:47-65`; `Aperture.api\Auth\TokenService.cs:27-56`; `Aperture.api\Auth\AppClaims.cs:36` | Fine |
| DbContext creation | Master uses `AddDbContext` (not pooled). The tenant context is created with `new TenantCrmDbContext(options)` on each request. | `Program.cs:17-20`; `TenantDbContextFactory.cs:50` | Under a millisecond each, because EF caches the model and its internal services. Pooling would not make a noticeable difference. |

## 2. SQL statements per request

The table counts the statements each request runs one after another, including the master lookup. Floor = statements x 270 ms. "Measured" is the C1 median from `audit\timings\api-timings-summary.txt`; the line number is given in brackets.

| Request | Statements in order (file:line) | Total | Floor | Measured median |
|---|---|---|---|---|
| POST /auth/login | find user by name `Aperture.api\Auth\AuthEndpoints.cs:42`; company `:49`; roles `:72`; `UpdateAsync` `:77` (user-name check + UPDATE). The lockout and password checks (`:54`, `:57`) run no SQL. `ResetAccessFailedCount` (`:62`) runs none when the count is already 0, and 2 after a failed attempt. There is no tenant lookup. The 5 logged commands are at `audit\timings\api-run-1.log:114-135`. | 5 (7 after a failed attempt) | 1.35 s + password hash | 1,495 ms (`:4`) |
| GET /tenant/follow-ups (any size; mine or everyone) | lookup `FollowUpEndpoints.cs:40`; settings `:41`; complaints count+page `:50`; ready-to-call count+page `:74`; inquiries count+page `:82`; retention due count+page `:94` (still sent on Basic as `Where(x => false)`, `:92`); overdue count `:106`. Size and scope only change the page size and the filter (`:35`). | 11 | 2.97 s | size 1, everyone: 3,193 ms (`:11`); size 8, everyone: 3,191 ms (`:12`); shell, size 1: 3,178 ms (`:14`) |
| GET /tenant/sales page 1 (with or without from/to/status) | lookup `SalesEndpoints.cs:75`; SUM `:77`; count+page `:78`. The filters only change the WHERE clause (`SaleRows` `:142-166`; status at `:163-164`). | 4 | 1.08 s | This month: 1,127 ms (`:24`); no period: 1,224 ms (`:25`); Home's size 1 with from/status: 1,143 and 1,182 ms (`:5`, `:6`); today, size 8: 1,156 ms (`:13`) |
| GET /tenant/customers page 1 (with or without addedFrom/addedTo/includeInactive) | lookup `CustomerEndpoints.cs:69`; count+page `:111-114` | 3 | 0.81 s | page 1 of 25: 1,000 ms (`:23`); Home's size 1 with addedFrom/addedTo/includeInactive: 884 and 890 ms (`:7`, `:8`); offline pages of 100: 1,252 / 1,617 / 1,661 ms (`:18-20`) |
| GET /tenant/complaints?openOnly=true | lookup `InteractionEndpoints.cs:273`; count+page `:278` (openOnly filter at `:276`) | 3 | 0.81 s | 868 ms (`:9`) |
| GET /tenant/inquiries?status=Waiting for Stock | lookup `InteractionEndpoints.cs:160`; count+page `:164` (status filter at `:162`) | 3 | 0.81 s | 866 ms (`:10`) |
| GET /tenant/categories, /complaint-types, /custom-fields | lookup + count+page: `StoreListEndpoints.cs:26` and `:29`; `:64` and `:67`; `:100-106` | 3 each | 0.81 s each | 854 / 858 / 857 ms (`:15-17`) |
| GET /tenant/availability?includeServices=true | lookup `StockEndpoints.cs:69`; settings `:71`; count+page `:96-99` | 4 | 1.08 s | page of 100: 1,159 ms (`:21`) |
| GET /tenant/bi/summary | 1 lookup (`BiEndpoints.cs:96`) + 25 in `BuildAsync` (`:123-248`) + up to 13 in `BiInsights.NotesAsync` (`BiInsights.cs:20-204`). The full list is below. | 39 (29 when the insight branches find no data) | 10.5 s (7.8 s) | 11,524 ms; cold 12,184 ms (`:22`) |
| GET /tenant/risk | lookup `RiskEndpoints.cs:28`; count+page `:38-44` (reads the view twice); segment counts `:45-46` (reads the view again) | 4 (3 view reads) | 1.08 s | not measured |
| GET /tenant/retention/actions | lookup `RetentionEndpoints.cs:109`; count+page `:118` | 3 | 0.81 s | not measured |

**`GET /tenant/bi/summary`, statement by statement** (each item is 1 statement unless a count is given):

1. Lookup: `BiEndpoints.cs:96`.
2. Settings: `:130`.
3. Segment counts from vw_CustomerRisk: `:133-134`.
4-5. `RepeatAsync` for this period and the previous one: `:145-146` (query at `:141-142`).
6-9. `ConversionAsync` x2, with 2 counts each: `:151-152` (counts at `:149-150`).
10-13. `ResolutionAsync` x2, with 2 counts each: `:157-158` (counts at `:155-156`).
14-15. `RatingAsync` x2. Each loads every rating in the period and adds them up in C#: `:165-166` (query at `:162`).
16-19. `RetentionAsync` x2, with 2 counts each: `:171-172` (counts at `:169-170`).
20-21. `ReceiptsAsync`: the first receipt per customer over all history, then the period's receipts: `:199` (queries at `:275-277` and `:278-279`).
22. Inquiry topics (graph 2): `:203` (query at `:256-258`).
23. Complaints by type (graph 3): `:205-207`.
24. Retention outcomes (graph 4): `:211-213`.
25. Resolved complaints (graph 5): `:221-222`.
26. Flagged customers (graph 6), vw_CustomerRisk joined to Customers: `:230-235`.
27-39. `BiInsights.NotesAsync` (called at `:245`), up to 13 statements:
    - askedNeverBought: `BiInsights.cs:45-47`
    - at-risk count from the view: `:50`
    - asked: `:69-71`
    - open: `:76`
    - pastLimit: `:91`
    - people: `:96-97`
    - duePast: `:113`
    - slowOnes: `:150-151`. This re-reads the complaints already read at `BiEndpoints.cs:221`.
    - pastLimit again: `:163`, the same query as `:91`.
    - lifetime-value sum from the view: `:179`
    - names from the view: `:184-188`
    - pending from the view: `:191-194`
    - lost value from the view: `:197`, which calls `:209`

    When there is no data, only `:91`, `:113` and `:163` run, which gives 29 statements in total.

**Other requests in the same flows**

| Request | Total | Floor | Statements |
|---|---|---|---|
| GET /tenant/customers/{id} (customer panel) | 10 | 2.7 s | lookup `CustomerEndpoints.cs:216`; customer `:217`; then `BuildDetailAsync`: view `:387`, purchases `:388`, field values `:393`, fields `:394`, open complaints `:404`, inquiries `:415`, complaints `:417`, feedback `:419` |
| GET /tenant/customers/{id}/history | 7 | 1.9 s | lookup `:147`; exists check `:148`; purchases `:153`; inquiries `:168`; complaints `:184`; feedback `:190`; retention `:199`. Everything is loaded, then paged in memory at `:210`. |
| GET /tenant/users (Admin Home) | 1 + 1 per user (master only) | 1.35 s with 4 users | `UserEndpoints.cs:33`, then `GetRolesAsync` per user at `:35-37`; paged in memory at `:39` |
| GET /tenant/retention/assignees | 1 + 1 per active user (master only) | grows with users | `RetentionEndpoints.cs:93`, then `:95-99` |
| GET /tenant/reports/operational/preview | 8 | 2.2 s | lookup `ReportEndpoints.cs:36`; counts `:37`, `:38`, `:39`, `:43`, `:44`; sum `:45`; open complaints `:46` |
| GET /tenant/reports/bi/preview | 4 (2 view reads) | 1.08 s | `ReportEndpoints.cs:69-72` |
| POST /tenant/sales, 2 product lines, online | 9 | 2.4 s | lookup `SalesEndpoints.cs:218`; customer check `:219`; products `:221`; waiting inquiries `:232`; BEGIN TRAN (Serializable) `:237`; receipt check or next number `:241` / `:249`; one stored-procedure call per line `:272` (or one `SaveChanges` per service line, `:267`); COMMIT `:297`. Then `:301` plus one `RecordChangeAsync` per closed waitlist entry (`:304-305`). |
| POST /tenant/sync | about 6-10 per item; items run one after another | 1.6-2.7 s per item | The loop is at `SyncEndpoints.cs:52`. Each item can open 3 contexts, each with its own lookup: find by ClientRowId (`:72` -> `:132-134`), the customer lookup (`:79-80`), the save (for example `:89`), and a second find (`:112`). |

**Totals at sign-in, per role** (after the login call itself):

| Role | Requests sent | Statements | What the user waits for |
|---|---|---|---|
| Manager | 10 at once for Home: the 7 number requests (`Aperture\Forms\Views\HomeView.cs:127-133`), the needs list (`:163`), today's sales (`:224`) and the shell counts (`Aperture\Forms\MainShellForm.cs:294` -> `:319`). Then 7 in a row for the offline refresh (`Offline.cs:245-261`). | Home 31 + 11 + 4 + 11 = 57; offline 22; 79 in total, plus 5 for the login | Home's slowest request is a follow-ups call (3.2 s). Measured burst: 4.5 s warm, 8.2 s cold (`api-timings-summary.txt:26`). Run one after another, the same 10 requests would take 16.6 s (sum of lines `:5-14`). |
| Staff | 3 for Home: needs (`HomeView.cs:163`, mine), today's sales (`:224`), shell counts. Then 7 for the offline refresh. | 26 + 22 = 48 | follow-ups, about 3.2 s |
| Admin Client | 9 for Home: the 7 number requests plus setup (categories and users, `HomeView.cs:196-197`). No shell counts (`MainShellForm.cs:316`). Then 7 for the offline refresh. | 31 + 3 + (1 + users) on master + 22 = about 61 with 4 users | the follow-ups count in the numbers row (`HomeView.cs:133`), about 3.2 s |

The number row runs only for Admin and Manager (`HomeView.cs:111`). The setup panel is Admin only (`:112`), and today's sales show for everyone except Admin (`:113`).

For a Manager, three of the Home requests ask the same question:

- the numbers row (`HomeView.cs:133`, everyone, size 1)
- the needs list (`:163`, everyone, size 8)
- the shell (`MainShellForm.cs:319`; the default scope for a Manager is everyone, `FollowUpEndpoints.cs:35`)

Together these three calls are 33 of the 57 Home statements.

## 3. vw_CustomerRisk: how often it is read and what it costs

**What the view does.** The latest definition is in `Aperture.infrastructure\Migrations\TenantCrmDb\20261123152940_Retention.cs:139-286`. It replaces the one in `20261123064525_RiskSettings.cs:110`, and no later migration changes it. It is built from these parts:

- the settings row `cfg` (:154-156) and `GETDATE()` (:158)
- receipts per customer from Purchases (:160-166), the gaps between them with `LAG` (:167-171), and buyers joined to Customers (:172-178)
- days per category with DISTINCT (:179-183), gaps with `LAG` (:184-188), and an average cycle per category across **all** customers (:189-194)
- the last category with `ROW_NUMBER` (:195-201), ratings with `ROW_NUMBER` (:202-206), and the recent rating (:207-212)
- engagement: a UNION ALL of Inquiries, Complaints, Feedback and RetentionActions (:213-220)
- open complaints (:221-226), the measures (:227-253), the flags (:254-261), and `FORMAT()` in the Reasons text (:283-284)

**What one read costs.** One read of the view scans Purchases about three times, Feedback and Complaints twice each, and Inquiries and RetentionActions once.

- It cannot be made an indexed view: SQL Server does not allow CTEs, window functions, outer joins or `GETDATE()` in one.
- The category cycle (:189-194) is computed over every customer's purchases. So even a read for one customer pays for the whole table.
- It is mapped keyless (`Aperture.infrastructure\data\TenantCrmDbContext.cs:353-360`), so EF never tracks it.

| Request | View reads per request | Evidence |
|---|---|---|
| GET /tenant/bi/summary | up to 7 | `BiEndpoints.cs:133`, `:230`; `BiInsights.cs:50`, `:179`, `:184`, `:191`, `:209` |
| GET /tenant/risk (Risk list) | 3 | `RiskEndpoints.cs:38-44` (count and page), `:45-46` (segment counts); client `Aperture\Forms\Views\RiskListView.cs:67` |
| Store settings risk line (`/risk` size 1) | 3 | `Aperture\Forms\Views\StoreSettingsView.cs:106` -> the same endpoint |
| GET /tenant/customers/{id} | 1 | `CustomerEndpoints.cs:387` |
| GET /tenant/customers (Standard and Premium plans) | one correlated lookup per row on the page; with the segment filter, also one per row in the COUNT | `CustomerEndpoints.cs:93`; segment filter `:103-105` |
| POST retention action | 1 | `RetentionEndpoints.cs:156` |
| GET /tenant/reports/bi/preview | 2 | `ReportEndpoints.cs:70-71` |
| GET /tenant/bi/graphs/6/records | 2 (count + page) | `Aperture.api\Endpoints\Tenant\BiRecords.cs:134-141` |
| GET /tenant/follow-ups | 0 | `FollowUpEndpoints.cs:33-122` |

**Cost today: small per read; the round trips are the real cost.** This is inferred from C1, not measured:

- bi/summary takes 11,524 ms for 39 statements, which is about 295 ms each, against a network floor of 270-285 ms (`api-timings-summary.txt:22`). So SQL work averages roughly 10-25 ms per statement, and each of the 7 view reads probably costs well under 0.1 s of server time.
- That cost grows with the Purchases table: at 10 times the purchases, each read costs roughly 10 times more.

**Customers list: the per-row work is visible in C1.** This is also inferred, not measured:

| Page | Time | Line |
|---|---|---|
| Size 1 | 884 ms | `:7` |
| Page 1 of 100 | 1,252 ms | `:18` |
| Page 2 of 100 | 1,617 ms | `:19` |
| Page 3 (14 rows) | 1,661 ms | `:20` |

The extra time follows the number of rows SQL Server has to compute up to the end of the page (100, 200 and 214), at about 3.7 ms per customer. That suggests the 4 Purchases subqueries (`CustomerEndpoints.cs:89-92`) and the view lookup (`:93`) also run for the rows that OFFSET skips.

This is not proven; check it with the actual execution plan. If it holds, the offline refresh, which pages through all customers 100 at a time (`Offline.cs:249-257`), grows with the square of the customer count. At 2,000 customers that is roughly 21,000 row computations, or over a minute of SQL time.

**Fix direction:**

- **BI:** read the view once per request and work out the counts, sums and names in memory (about 214 rows).
- **Customers list:** join the view once, or skip it when the caller does not need segments. Give the offline cache a lean endpoint (PERF-03).
- **Rules:** keep the view's rules unchanged so the numbers stay the same.

## 4. Tracking vs AsNoTracking

This is fine. Every read endpoint uses `AsNoTracking()` or a projection (EF does not track projections), and the keyless view is never tracked.

Tracked queries appear only where the code then changes the row:

| File | Lines |
|---|---|
| `CustomerEndpoints.cs` | `:229`, `:359-360` |
| `InteractionEndpoints.cs` | `:243`, `:303` |
| `RetentionEndpoints.cs` | `:80`, `:145`, `:147`, `:186` |
| `SalesEndpoints.cs` | `:288` |
| `SettingsEndpoints.cs` | `:69` |
| `StockEndpoints.cs` | `:126`, `:234` |
| `StoreListEndpoints.cs` | `:51`, `:89`, `:133` |

There is no lazy loading: `UseLazyLoadingProxies` does not appear anywhere, and the tenant options are only `UseSqlServer` (`TenantDbContextFactory.cs:46-48`). There is one `Include` in the whole API (`StockEndpoints.cs:190`). Changing tracking would make no noticeable difference to speed.

## 5. Indexes, unindexed filters and non-sargable searches

**Data size today (tenant B seed):**

| Table | Rows | Source (counted from the INSERT lines) |
|---|---|---|
| Customers | 214 (213 inserts plus 1 existing) | `database\seed\Seed_TenantB_LensLight.sql` |
| Purchases | 1,630 | `database\seed\Seed_TenantB_LensLight.sql` |
| Inquiries | 240 | `database\seed\Seed_TenantB_LensLight.sql` |
| Complaints | 210 | `database\seed\Seed_TenantB_LensLight.sql` |
| Feedback | 240 | `database\seed\Seed_TenantB_LensLight.sql` |
| Products | 37 | `database\seed\Seed_TenantB_LensLight.sql` |
| RetentionActions | 210 | `database\seed\Seed_TenantB_Retention.sql` |

A full scan of tables this small takes a few milliseconds, far below the 270 ms round trip. **Missing indexes are not why the app is slow today.** They start to matter at 10 to 100 times this data.

Tenant index lines below are from `Aperture.infrastructure\Migrations\TenantCrmDb\TenantCrmDbContextModelSnapshot.cs`.

| Filter or sort | Used at | Index today | Effect |
|---|---|---|---|
| Inquiries.CreatedAt | `BiEndpoints.cs:149-150`, `:256`; `BiInsights.cs:69`; `ReportEndpoints.cs:37`; `BiRecords.cs:62`, `:77` | none. Snapshot `:514-527` has BranchId, CategoryId, ClientRowId, CustomerId, (ProductId, Status) and (ProductId, WaitlistStatus). | scan |
| Inquiries.Status on its own | `InteractionEndpoints.cs:162`; follow-ups lists `FollowUpEndpoints.cs:74-87` | only as the second column of (ProductId, Status), `:525` | cannot seek on Status |
| Complaints.CreatedAt and Complaints.Status | `BiEndpoints.cs:155-156`, `:205`, `:221`; `BiInsights.cs:91`, `:96`, `:150`, `:163`; `InteractionEndpoints.cs:276`; `ReportEndpoints.cs:38`, `:46` | none. Snapshot `:140-149` has BranchId, ClientRowId, ComplaintTypeId and CustomerId. | scan |
| Feedback.CreatedAt | `BiEndpoints.cs:162`; `ReportEndpoints.cs:39` | none (`:426-433`) | scan |
| RetentionActions.OutcomeAt | `BiEndpoints.cs:169-170`, `:211`; `BiRecords.cs:106` | none (`:866-880`) | scan |
| Pending retention actions by status, assignee and due date | `FollowUpEndpoints.cs:92-94`; `BiInsights.cs:113` | (Status, AssignedToUserId, DueDate) `:880`; filtered unique CustomerId for Pending `:875-878` | fine |
| Customers.CreatedAt (addedFrom/addedTo) | `CustomerEndpoints.cs:73`, `:78` | none. Snapshot `:232-287` has only BranchId `:280` and ClientRowId `:282`. | scan |
| ORDER BY Customers.CustomerName | `CustomerEndpoints.cs:111` | cannot be indexed: CustomerName, CustomerCode, ContactNumber and EmailAddress are nvarchar(max) (`:251-263`) | a full sort on every customers page |
| Purchases per customer (list subqueries and the view) | `CustomerEndpoints.cs:89-92` | (CustomerId, IsVoided) `:763`, which does not cover Amount, PurchaseDate or ReceiptNo | a key lookup per purchase row; an INCLUDE would remove them |
| Purchases.PurchaseDate (sales lists, BI) | `SalesEndpoints.cs:142-166` | PurchaseDate `:759` | fine |
| Text search with `Contains`, which becomes `LIKE '%term%'` | customers `CustomerEndpoints.cs:81-84` (which also searches every custom field value); users `UserEndpoints.cs:32`; risk `RiskEndpoints.cs:35-36` | not sargable | a full scan per search; fine at this size |
| Mobile number check (REPLACE chain plus EndsWith) | `CustomerEndpoints.cs:124-126`, `:334-337` | not sargable | a full scan on each customer save |
| Master: CompanyDatabases by CompanyId | `TenantDatabaseResolver.cs:17-19` | CompanyId, `Aperture.infrastructure\Migrations\MasterCrmDbContextModelSnapshot.cs:112` | fine; the cost is the round trip, not the lookup |

**Fix direction (later; Minor):**

- Make the four Customers text columns a bounded nvarchar, then index CustomerName.
- Add indexes on CreatedAt for Inquiries, Complaints, Feedback and Customers, on OutcomeAt for RetentionActions, and on (Status, CreatedAt) for Complaints.
- INCLUDE (Amount, PurchaseDate, ReceiptNo, CategoryId) on the Purchases (CustomerId, IsVoided) index.
- Keep the mobile number's digits in an indexed computed column instead of the REPLACE chain.

## 6. N+1 and over-fetching (hunt-n-plus-one scan)

### N+1 scan: Aperture.api and the Aperture client

#### High confidence (likely N+1)

- **`UserEndpoints.cs:35-37`**: GET /tenant/users asks for each user's role separately.
  - Pattern: the endpoint loads all users (`:33`), then runs `foreach (var x in list) ... await um.GetRolesAsync(x)`. That is 1 + N master round trips at about 280 ms each. The result is then paged in memory (`:39`).
  - Suggested fix: one query that joins the roles. `MasterCrmDbContext` is the Identity context (`Aperture.infrastructure\data\MasterCrmDbContext.cs:8`), so it has `UserRoles` and `Roles`:
    ```csharp
    var rows = await (from x in master.Users.AsNoTracking().Where(x => x.CompanyId == companyId)
                      from ur in master.UserRoles.Where(ur => ur.UserId == x.Id).DefaultIfEmpty()
                      from r in master.Roles.Where(r => r.Id == ur.RoleId).DefaultIfEmpty()
                      orderby x.FullName
                      select new { x, Role = r != null ? r.Name : "" }).ToListAsync();
    // keep the first role per user, as the code does today (:37)
    ```
- **`RetentionEndpoints.cs:95-99`**: GET /tenant/retention/assignees uses the same pattern for every active user (`:93`).
  - Suggested fix: use the join above with `where r.Name == AppRoles.Staff || r.Name == AppRoles.Manager`. That is one statement instead of 1 + N.
- **`SyncEndpoints.cs:52`**: POST /tenant/sync handles queued items one at a time, and each item opens up to 3 tenant contexts, each with its own master lookup.
  - Pattern: `foreach (var item in ordered) results.Add(await SyncOneAsync(item, f, u));`. For each item:
    - `FindAsync` opens a context (`:132-134`);
    - the customer lookup opens another (`:79-80`);
    - the save opens its own (for example `CustomerEndpoints.SaveCustomerAsync(..., f, u, stamp)` at `:89`);
    - `FindAsync` runs again after the save (`:112`).
  - That is about 6-10 round trips, or 1.6-2.7 s, per item. The client sends up to 100 items per batch (`Offline.cs:177`) and gives up after 100 s (`ApiClient.cs:37`). A timeout is treated like being offline and retried 30 s later (`Offline.cs:191-192`; `ApiClient.cs:96-99`, `:179`), while the server keeps working on the first batch. No data is lost, because the ClientRowId indexes are unique (`TenantCrmDbContext.cs:370-371`), but a backlog of about 40 or more items takes several minutes to clear.
  - Suggested fix: keep the per-item writes, because they keep each item idempotent. Cache the tenant lookup (PERF-04), and open one context per batch. Return the saved ids from the save instead of running the second `FindAsync`. The save methods take the factory today, so they need an overload that accepts an open context:
    ```csharp
    await using var db = await f.OpenAsync(u);              // once per batch
    foreach (var item in ordered)
        results.Add(await SyncOneAsync(db, item, u));       // find and save reuse db
    ```

#### Medium confidence (looks like it; verify)

- **`SalesEndpoints.cs:251-283`**: one statement per sale line inside a Serializable transaction (`:237`). Each product line calls the stored procedure (`:272`), and each service line runs its own `SaveChanges` (`:267`).
  - Reason for uncertainty: `usp_RecordPurchase` checks and moves stock line by line, so the per-line calls may be needed. Service lines could be added together and saved once.
  - What it costs: a 2-line sale is 9 round trips (about 2.4 s). The Serializable locks are held across about 5 of them (about 1.4 s), so two tills saving at the same time wait for each other.
  - How to verify: turn on tenant SQL logging (see the verification notes) and save a 3-line sale.
- **`SalesEndpoints.cs:304-305` with `InteractionEndpoints.cs:132-141`**: `RecordChangeAsync` runs `SaveChangesAsync` once per closed waitlist entry. Fix: add all the change rows, then call `SaveChangesAsync` once.
- **`SalesEndpoints.cs:116-124`**: voiding a receipt calls the void procedure once per line. This is usually needed per line, for stock, and N is small.
- **`CustomerEndpoints.cs:89-93`**: five correlated subqueries per customer row (4 on Purchases, 1 on the view). It is one round trip, but the SQL work is done per row (about 3.7 ms per row, inferred in section 3). How to verify: look at the actual execution plan for page 2 of 100.
- **`BiInsights.cs:150-151` and `:163`**: repeated reads. `slowOnes` re-reads the complaints already loaded at `BiEndpoints.cs:221`, and `pastLimit` at `:163` is the same query as `:91`. Fix: pass in the list that is already loaded and the first count.

#### Low confidence (suspicious shape)

- **`Aperture.api\Auth\UsernameRules.cs:14-16`**: `FindByNameAsync` runs in a loop until a free user name is found. It usually takes 1-2 tries.
- **`Offline.cs:249-268`**: the client fetches customers and availability page by page, one after another (3 + 1 pages today).
- **`HomeView.cs:127-133`**: seven parallel requests that each return one number. This is an async fan-out: concurrent N is still N on the server, and each request pays for the lookup, a COUNT and a page.
- **`ReportEndpoints.cs:37-46`**: seven counts one after another. It is not a loop, but the cost has the same shape (8 statements, about 2.2 s).

#### What looks fine

- There is no lazy loading, only one `Include` (`StockEndpoints.cs:190`), and reads are not tracked (section 4).
- JWT auth does no database work per request (`Program.cs:47-65`).
- Panels that need several things load them together with `Task.WhenAll`: `Aperture\Forms\Panels\RecordSalePanel.cs:80`, `LogActionPanel.cs:88-90`, `CustomerPanel.cs:55`, and `HomeView.cs:114` and `:134`.
- The whole client shares one `HttpClient` (`ApiClient.cs:21`, `:37`).

#### Verification notes

Tenant SQL is invisible today, because the tenant options have no logger (`TenantDbContextFactory.cs:46-48`). To confirm the fixes:

1. Pass the app's `ILoggerFactory` into those options, or add a `DbCommandInterceptor` that counts commands per request.
2. Add a small middleware that logs the path, the elapsed ms and the SQL count for each request.
3. Re-run `audit\timings\Measure-Api.ps1` before and after each fix. Each removed statement should save about 270-285 ms on that request.
4. For BI, compare the bi/summary JSON for the same from/to dates with `audit\timings\bi-summary-baseline.json`. It must be identical.

### Over-fetching: rows or columns that are read and then thrown away

| Where | What is read | What is used | Evidence |
|---|---|---|---|
| Home number row | Four list requests with size 1. Each runs a COUNT and a 1-row page; for customers, the page also runs the 5 per-row subqueries. Sales also runs a SUM. | only Total (or TotalAmount) | `HomeView.cs:127-132`; `TenantApi.cs:42-44`; `SalesEndpoints.cs:77-78` |
| Follow-ups with size 1 (number row and shell) | 4 count+page pairs, retention included | only the counts | `HomeView.cs:133`; `MainShellForm.cs:319`; `FollowUpEndpoints.cs:50-106` |
| Offline customer cache | Full customer rows, 100 per page, each with 4 Purchases subqueries and the view lookup | id, name, mobile, email and status | `Offline.cs:251-255`; `CustomerEndpoints.cs:86-101` |
| BI ratings | every rating in the period, for this period and the previous one | sum and count | `BiEndpoints.cs:162` |
| BI receipts | the first receipt of every customer over all history, plus the period's receipts, each with 4 correlated subqueries per receipt | new or returning, per month | `BiEndpoints.cs:275-279`; `SalesEndpoints.cs:158-161` |
| BI graph 1 records | all receipts in the period, filtered in memory | one month's receipts | `BiRecords.cs:39-44` |
| Customer history, item history, users | everything, then paged in memory | one page | `CustomerEndpoints.cs:142-211` (paging at `:210`); `StockEndpoints.cs:205-222`; `UserEndpoints.cs:33-39` |
| Next customer code | every CUST code | the highest one | `CustomerEndpoints.cs:344-349` |

## 7. Client side

**Sign-in order.**

1. After the login call (`Aperture\Forms\LoginForm.cs:67`), the shell's `OnLoad` styles the form (`MainShellForm.cs:97`), opens Home (`:101`) and starts offline mode (`:108`).
2. Opening Home sends the Home requests plus a counts call (`:294`).
3. `Offline.Start` runs its first tick straight away (`Offline.cs:67`). That tick refreshes the cache, because `_cacheAt` starts at `DateTime.MinValue` and is kept only in memory (`Offline.cs:35`, `:108`).

As a result, the Home burst and the offline chain start together on every app start.

**Sequential calls.**

- The offline refresh awaits its 7 requests one by one: store lists (`Offline.cs:245-247`), customer pages (`:249-257`) and availability (`:259-268`).
- `LogInteractionPanel.cs:75` loads the categories, and only then `:80` loads the complaint types.
- `CustomerPanel.cs:55` loads the record and the history together, but waits for both before it makes the retention call (`:69` -> `:186`).

**The same data fetched again.**

- At a Manager's sign-in, follow-ups is fetched three times (section 2).
- The shell's counts call runs on every `Open` (`MainShellForm.cs:294`) and on every data-change event (`:331-337`). Each call is 11 statements.
- Opening Follow-ups sends its own call (`Aperture\Forms\Views\FollowUpsView.cs:91`) plus the shell's.
- The offline refresh runs again every 10 minutes (`Offline.cs:108`).

**Hidden screens reload.** These views reload on data-change events even when they are hidden:

| View | Line |
|---|---|
| `CustomersView.cs` | `:62` |
| `SalesView.cs` | `:60` |
| `StockView.cs` | `:54` |
| `InteractionsView.cs` | `:58` |
| `UsersView.cs` | `:51` |
| `ReportsView.cs` (8-statement preview) | `:60` |
| `FollowUpsView.cs` (11 statements) | `:52` |

Home (`HomeView.cs:63`), Dashboard (`DashboardView.cs:87`), Risk (`RiskListView.cs:54`), Actions (`ActionsListView.cs:59`) and the list editors (`ListEditor.cs:71`) do check `Visible`.

A sync raises 3 events in a row (`Offline.cs:228-230`; discard does the same at `:164-166`). So one listener can reload up to 3 times, and the shell counts run 3 times (33 statements).

**Cancellation.** `ViewBase.RefreshAsync` cancels the old request on the client (`Aperture\Forms\Base\ViewBase.cs:106-143`). No endpoint takes a `CancellationToken`, though. The only hit in the API is an OpenAPI transformer (`Aperture.api\Auth\BearerSecurityTransformer.cs:14`). So the API keeps running the abandoned statements, and quick period changes on the Dashboard (`DashboardView.cs:50`) pile up 39-statement requests.

**UI-thread work.**

- Each new view is styled twice: `MainShellForm.cs:283` and `ViewBase.cs:71` both call `UiKit.Apply`, which walks the whole control tree (`Aperture\Core\UiKit.cs:220-230`).
- Dashboard redraws 6 ScottPlot charts on the UI thread (`DashboardView.cs:268-315`). It also creates a new `ToolTip` on every load and never disposes the old one (`DashboardView.cs:159`).
- The status pill runs SQLite counts on the UI thread every 30 s (`MainShellForm.cs:115-154`, `:340-345`). Each `Count` runs 3 queries, and each query opens a new connection (`Aperture\Core\Offline\OfflineStore.cs:70-112`, `:170-184`).
- Each of these costs tens of milliseconds at most. None of them explains the multi-second waits.

**HttpClient.**

- There is one static instance (`ApiClient.cs:21`). Its base address comes from `Aperture\App.config:7-8` (localhost:7117), and its timeout is 100 s (`ApiClient.cs:37`).
- It uses the default handler, so there is no automatic decompression. Only TLS 1.2 is set (`ApiClient.cs:33`).
- `ServicePointManager.DefaultConnectionLimit`, `Expect100Continue` and `UseNagleAlgorithm` keep their defaults. That is fine for localhost, because .NET Framework does not apply its 2-connection default to loopback addresses.
- If the API is hosted, that default limits the client to 2 requests at a time, so Home's 10 parallel requests would queue (PERF-08).

## 8. API pipeline

| Item | Today | Evidence | Worth doing? |
|---|---|---|---|
| Middleware | `UseHttpsRedirection`, `UseAuthentication`, `UseAuthorization`, then the endpoint maps | `Program.cs:101-112` | nothing to change for speed |
| Response compression | not added (no `AddResponseCompression` anywhere in the API) | `Program.cs:17-112` | Not on localhost. If the API is hosted, yes, for the 100-row pages. The bi/summary JSON is only about 14 KB (`audit\timings\bi-summary-baseline.json`, 13,998 bytes). |
| Output cache or memory cache | none (no `AddOutputCache`, `AddMemoryCache` or `IMemoryCache` in the API) | `Program.cs:17-112` | Yes for the tenant lookup and the settings (PERF-04). Output caching is a poor fit, because the data is per user and per tenant and changes on every save. |
| Request timing | none, apart from EF's own command log | `Program.cs:101-112`; `audit\timings\api-run-1.log` | Yes, and it is cheap (PERF-16) |
| DbContext pooling | not used: master uses `AddDbContext`, tenant uses `new` | `Program.cs:17-20`; `TenantDbContextFactory.cs:46-50` | No. It would save well under 1 ms per request. |
| Compiled queries | not used (no `EF.CompileAsyncQuery` in the API) | grep of `Aperture.api` and `Aperture.infrastructure` | No for warm requests, because EF caches each query after its first run. The first run of each query shape after an API start pays the compile time: bi/summary takes 12,184 ms cold against 11,310 ms warm (`api-timings-summary.txt:22`), so about 0.9 s, once per API start. |
| EF logging cost | In Development, EF logs every master command (`audit\timings\Measure-Api.ps1:5`; 92 "Executed DbCommand" lines in `audit\timings\api-run-1.log`). Tenant commands are not logged at all, because the tenant options have no logger (`TenantDbContextFactory.cs:46-48`). | as cited | The logging cost is negligible next to 280 ms per statement. The real problem is the opposite: tenant SQL is invisible (PERF-16). |
| Start-up | `IdentitySeeder.SeedAsync` runs before `app.Run()` | `Program.cs:114`; about 20 commands at `audit\timings\api-run-1.log` lines 5-101 | The API starts listening only after about 6-8 s of seeding (estimate: about 20 x 280 ms plus connection set-up). Both projects start together (`Aperture CRM.slnLaunch.user`), so a sign-in in those first seconds gets the "Can't reach the server" message (`ApiClient.cs:81-90`) (PERF-18). |
| Cancellation | no endpoint takes a `CancellationToken` | for example `BiEndpoints.cs:91-98`, `CustomerEndpoints.cs:66-67` | Yes, for the heavy endpoints (bi/summary, follow-ups, customers): pass `HttpContext.RequestAborted` to the EF calls. |

## 9. Causes ranked by estimated time

The savings overlap: caching the lookup (rank 5) is also part of ranks 1, 2 and 6. Do not add the savings column up.

| Rank | Cause | Cost now | Fix direction | Expected saving |
|---|---|---|---|---|
| 1 | Dashboard bi/summary runs 39 statements one after another and reads vw_CustomerRisk up to 7 times | 11.5 s median and 12.2 s cold, on every open and every period change (`api-timings-summary.txt:22`) | Merge the 16 KPI statements into about 5 (conditional counts over both periods). Read the view once, drop the 2 repeated reads, and cache settings and the lookup: about 18 statements. Then run the independent groups (KPIs, graphs, insights) in parallel on 3 contexts. | About 5 s with the merges only; about 2 s with the parallel groups. Saves 6.5-9.5 s per Dashboard load. |
| 2 | Home at a Manager's sign-in: 10 parallel requests and 57 statements, with the follow-ups call made 3 times | 4.5 s warm, 8.2 s cold (`:26`). The slowest request takes 3.2 s (`:11`, `:12`, `:14`). | Ask for follow-ups once and share the answer with the numbers row, the needs list and the shell. Add a count-only mode for the size-1 number requests. Then PERF-05 brings the follow-ups call itself down to about 1 s. Later, one `GET /tenant/home` with about 6-8 statements. | Warm 4.5 s -> about 1.5 s; cold 8.2 s -> about 3 s, because fewer parallel connections are needed. Saves about 3 s warm and about 5 s cold. |
| 3 | Cold connections and first-use work after the API starts | +3.8 s on the first Home burst (8.2 s against 4.5 s, `:26`) and +2.0 s on the first tenant request (3,153 ms against 1,130 ms, `:5`). Logged command times stay flat at 267-329 ms (`audit\timings\api-run-2.log`), so the extra time is outside the commands: connection set-up plus first-time EF model and query work. | Send fewer parallel requests (ranks 2 and 4) and cache the lookup (fewer master connections). Warm the tenant pool right after sign-in. Set a small `Min Pool Size` in the tenant connection string. | An estimated 2-4 s off the first load after start-up, or after the pool has gone idle |
| 4 | The offline cache refresh starts together with Home and runs 7 requests in a row | About 8.3 s of requests (`:15-21`), at the same moment as Home's burst. It repeats every 10 minutes. | Start it after Home has loaded (or about 30 s later). Keep `_cacheAt` in SQLite. Fetch the 3 store lists together. Give it a lean customer endpoint (5 columns, no subqueries). | Frees the pools while Home loads (an estimated 1-3 s off the first Home load) and cuts the background work from about 8.3 s to about 2 s |
| 5 | The master lookup on every tenant request is not cached, and settings are read again on 4 endpoints | About 280 ms per request, and about 560 ms on follow-ups, availability, interactions and BI (`TenantDatabaseResolver.cs:17-19`; `SettingsEndpoints.cs:25-27`) | A memory cache for the lookup, keyed by company id with a 10-minute expiry. A per-tenant settings cache, cleared on save (`SettingsEndpoints.cs:69`). | About 280 ms off every tenant request (for example, the customers list goes from 1.0 s to about 0.72 s); about 560 ms off follow-ups and BI |
| 6 | Follow-ups is 11 statements and is called on every navigation and every save | 3.2 s per call (`:11`) | One statement for the five counts. Skip the page queries when only counts are needed, and skip retention on Basic. Refresh the shell counts after saves (debounced), not on every `Open`. | 3.2 s -> about 0.6 s for counts only, about 1.2 s with the lists |
| 7 | Customer panel: the detail (10 statements), then the retention action (3) | About 3.6 s to fill the panel (estimate: 13 x 280 ms; `CustomerEndpoints.cs:214-219`, `:384-423`; `CustomerPanel.cs:55`, `:69`, `:186`) | Merge the 4 Purchases aggregates and the counts into 1-2 statements, and return the pending action together with the detail | About 3.6 s -> about 1.3 s |
| 8 | Every statement crosses the internet, because the API runs on the laptop | About 280 ms per statement (`audit\timings\network-floor-raw.txt`; `Aperture.api\Properties\launchSettings.json:17`; `Aperture\App.config:7-8`) | Host the API next to the database. Then set the client's connection limit, `Expect100Continue = false`, `UseNagleAlgorithm = false` and decompression, and turn on server compression. | Statements drop to a few ms each, so bi/summary would fall below 1 s with no code change. Each HTTP call would then cross the internet once. This is a deployment decision. |

## 10. Findings

Severity:

- **Blocker:** breaks the demo or the rubric, or loses data. None found.
- **Major:** needs a real revision. The main causes of the slow loading are all Major.
- **Minor:** polish.

Effort: S = under an hour, M = about half a day, L = a day or more.

| ID | Severity | Area | Finding | Evidence | Why it matters here | Fix direction | Done when | Effort | Prof requirement touched |
|---|---|---|---|---|---|---|---|---|---|
| PERF-01 | Major | API: BI dashboard | bi/summary runs 39 statements one after another (29 at least): 16 small KPI statements, 7 view reads and 2 repeated queries | `BiEndpoints.cs:96`, `:130-235`, `:245`, `:275-279`; `BiInsights.cs:45-209`; measured 11,524 ms median and 12,184 ms cold (`audit\timings\api-timings-summary.txt:22`) | The Dashboard is the BI screen for Manager and Admin (`Aperture\Core\Features.cs:68-69`). Every open and every period change waits about 11.5 s. | Merge each `ConversionAsync`, `ResolutionAsync`, `RatingAsync`, `RetentionAsync` and `RepeatAsync` pair into one conditional-count statement over both periods. Read vw_CustomerRisk once and work out segments, flagged, the at-risk count, sums, names, pending and lost value in memory. Reuse `resolved` (`:221`) for slowOnes and the first pastLimit (`BiInsights.cs:91`) for `:163`. Then run the KPI, graph and insight groups on 3 contexts in parallel. | bi/summary for the last 12 months takes 3 s or less (median) in `Measure-Api.ps1`, and its JSON is identical to `audit\timings\bi-summary-baseline.json` for the same dates | L | BI numbers must not change (bi-summary baseline). The graph records (R3) must still match the graph totals (`BiRecords.cs:12-15`). |
| PERF-02 | Major | Client and API: Home | At a Manager's sign-in, Home sends 10 requests at once (57 statements). Three of them ask the same follow-ups question (33 statements). The number requests also fetch a page that is thrown away. | `HomeView.cs:111-114`, `:127-134`, `:163`, `:224`; `MainShellForm.cs:294`, `:319`; `FollowUpEndpoints.cs:35`; burst measured at 4,481 ms warm and 8,245 ms cold (`api-timings-summary.txt:26`); slowest request 3.2 s (`:11`, `:12`, `:14`) | This is the "slow after logging in" the student reports: the first screen a Manager sees. | Quick fix: make one follow-ups call (the needs list: everyone, size 8) and pass its counts to the numbers row and the shell. Add a count-only option for size-1 calls (skip the page; for sales, do SUM and COUNT in one statement). Fuller fix: one `GET /tenant/home` that returns the 4 numbers, the needs list, today's sales and the shell counts in about 6-8 statements on one connection. | Home's requests together take 2 s or less warm and 4 s or less cold in `Measure-Api.ps1`; numbers and counts are unchanged | M | None formally (the Home numbers and badges must show the same values) |
| PERF-03 | Major | Client: offline cache | On every app start, the offline cache refresh starts at the same moment as Home and runs 7 requests one after another (22 statements, about 8.3 s). It fetches full customer rows it does not need. | `MainShellForm.cs:108`; `Offline.cs:35`, `:67`, `:108`, `:239-271`, `:251-255`; measured at `api-timings-summary.txt:15-21` | It competes with Home for the cold connection pools exactly when the user is waiting. The customer pages are the heaviest list calls (1.25-1.66 s each). | Start the first refresh after Home's first load finishes (or after about 30 s). Store `_cacheAt` in SQLite. Load the 3 store lists in parallel. Add a lean `tenant/customers/picks` endpoint (id, name, mobile, email, status; no subqueries) that returns all rows in one call. | Home finishes loading with no offline request in flight; the offline refresh takes 2.5 s or less; the offline forms still work with the network off | M | Offline mode R1 (the cached pickers and store lists must still be there offline) |
| PERF-04 | Major | API: tenant resolution | Every tenant request first looks up the store's database in the master database (about 280 ms). Settings are read again on 4 endpoints. Neither is cached. | `TenantDatabaseResolver.cs:15-36`; `TenantDbContextFactory.cs:22`; `Program.cs:26-27`; `SettingsEndpoints.cs:25-27` (callers `FollowUpEndpoints.cs:41`, `StockEndpoints.cs:71`, `InteractionEndpoints.cs:174`, `BiEndpoints.cs:130`); 62 of the 92 logged commands are this lookup (`audit\timings\api-run-1.log`) | It is a third of every simple list request, and in every burst each request also needs a master connection. | Cache the lookup per company id (memory cache, about 10 minutes; drop the entry if the database row changes). Cache settings per tenant and clear the cache on `PUT /settings` (`SettingsEndpoints.cs:69`). | The logs show the CompanyDatabases query once per company per 10 minutes; customers list page 1 takes 0.75 s or less | S | None (the cache key must be the company id, so tenants never mix) |
| PERF-05 | Major | API and client: follow-ups | Follow-ups is 11 statements whatever the size (4 count+page pairs, the overdue count, settings and the lookup). The shell calls it on every `Open` and after every save, and opening Follow-ups calls it twice. | `FollowUpEndpoints.cs:33-122` (statements at `:40-106`; retention still queried on Basic as `Where(x => false)`, `:92`); `MainShellForm.cs:294`, `:331-337`; `FollowUpsView.cs:91`; measured 3,193 ms (`api-timings-summary.txt:11`) | Every navigation starts a 3.2 s background request, and after a save the badge takes 3.2 s to update. | Get the five counts in one statement (scalar subqueries in one SELECT). Skip the page queries when `size` is 1 or a `countsOnly` flag is set, and skip retention on Basic. With PERF-04, counts only = 1-2 statements. In the shell, refresh the counts after saves (debounced, about 0.5 s), not on every `Open`. | `follow-ups?size=1` takes 0.7 s or less and `size=8` 1.5 s or less; opening a screen sends no follow-ups call | M | None (the counts must match the Follow-ups screen) |
| PERF-06 | Major | Infrastructure: SQL connections | The first burst after start-up, or after the pool has gone idle, pays for new SQL connections and first-use EF work | `api-timings-summary.txt:26` (8,245 ms cold against 4,473 ms warm) and `:5` (3,153 ms against 1,130 ms); flat command times of 267-329 ms in `audit\timings\api-run-2.log`; connection string built at `TenantDbContextFactory.cs:37-44`. SqlClient opens new physical connections for a pool one at a time; that is library behaviour, not visible in the logs, so it is an estimate. | The demo usually starts right after the API starts (`Aperture CRM.slnLaunch.user` starts both), which is exactly the cold case. | Cut parallel demand (PERF-02, PERF-03, PERF-04). Warm the tenant pool in the background right after sign-in (in the login endpoint, or with a cheap first call). Add a small `Min Pool Size` to the tenant connection string so the pool keeps a few connections open. | The first Home burst after an API restart is within about 1 s of the warm figure | S | None |
| PERF-07 | Minor | Database: vw_CustomerRisk | The view is recomputed on every read (CTEs, LAG, ROW_NUMBER, a cross-customer category cycle, FORMAT). It is read up to 7 times per bi/summary, 3 times per /risk, and once per row on customers pages. | `20261123152940_Retention.cs:139-286` (`:158`, `:189-194`, `:283-284`); reads at `BiEndpoints.cs:133`, `:230`; `BiInsights.cs:50`, `:179`, `:184`, `:191`, `:209`; `RiskEndpoints.cs:38-46`; `CustomerEndpoints.cs:93`, `:387` | Small today (estimated under 0.1 s per read at 1,630 purchases), but it grows with Purchases, and the per-row lookup may also run for the rows that OFFSET skips (section 3). | Read it once per request (this is part of PERF-01). On /risk, get the segment counts from the same read as the page. On the customers list, join it once, or skip it when segments are not needed. | bi/summary and /risk each read the view once (tenant SQL log) | M | BI numbers must not change (bi-summary baseline); the at-risk rules from Store settings stay the same |
| PERF-08 | Major | Deployment and client HTTP | The API runs on the laptop, so every SQL statement crosses the internet (about 280 ms). The client's HTTP settings are .NET Framework defaults that would hurt once the API is hosted. | `Aperture.api\Properties\launchSettings.json:17`; `Aperture\App.config:7-8`; `audit\timings\network-floor-raw.txt`; `ApiClient.cs:30-39` (only TLS is set, at `:33`) | It multiplies every finding above. With the API next to the database, each statement would take a few ms. | Host the API in the same place as the databases. In the `ApiClient` static constructor, set `ServicePointManager.DefaultConnectionLimit` (for example 16), `Expect100Continue = false` and `UseNagleAlgorithm = false`, and use an `HttpClientHandler` with `AutomaticDecompression`. Add `AddResponseCompression` on the API. | Once hosted, bi/summary and Home each take 1.5 s or less from the client, and Home's 10 requests are all in flight together, not 2 at a time | L | None known (a deployment choice; the comment at `App.config:7-8` already expects a hosted address) |
| PERF-09 | Major | API and client: customer panel | Opening a customer runs 10 statements for the record (in parallel with 7 for the history), then 3 more for the retention action | `CustomerEndpoints.cs:214-219`, `:384-423`, `:142-211`; `CustomerPanel.cs:55`, `:69`, `:186` | Every customer open waits about 3.6 s (13 x 280 ms) before the panel is complete. | Merge the four Purchases aggregates and the complaint count into one statement, read the view row together with the customer, add the pending retention action to the detail response, and page the history in SQL. | The customer panel is complete in 1.5 s or less | M | None |
| PERF-10 | Minor | API: users and assignees | The users list and the retention assignees ask for each user's role separately (1 + N master statements) | `UserEndpoints.cs:33-39`; `RetentionEndpoints.cs:93-99` | Small now (a few users, about 1.4 s), but it grows by about 280 ms per user. The users list is part of Admin Home (`HomeView.cs:197`). | One join query (the snippet is in section 6) | The users list is 1 statement for any number of users | S | None |
| PERF-11 | Minor | API: sync | Sync handles items one at a time, with 6-10 round trips each, and opens up to 3 contexts per item | `SyncEndpoints.cs:52`, `:72`, `:79-80`, `:89`, `:112`, `:132-134`; `Offline.cs:177`, `:191-192`; `ApiClient.cs:37`, `:96-99` | A 5-item demo backlog takes about 10-14 s. About 40 or more items go past the 100 s client timeout, and the client retries while the server is still working. No data is lost, because ClientRowId is unique (`TenantCrmDbContext.cs:370-371`). | Pass one context per batch down to the save methods, use the cached lookup, and return the saved ids instead of running the second find. Or send batches of about 20. | A 20-item sync takes 10 s or less | M | Offline mode R1 (sync must stay idempotent per item) |
| PERF-12 | Minor | API: sales | Saving a 2-line sale runs about 9 statements, one per line inside a Serializable transaction. Closed waitlist entries are saved one by one. | `SalesEndpoints.cs:218-297` (`:237`, `:251-283`, `:297`), `:301-305`; `InteractionEndpoints.cs:132-141` | About 2.4 s per sale. The Serializable locks are held for about 1.4 s, so two tills block each other. | Add the service lines and save them once, and batch `RecordChangeAsync`. Consider ReadCommitted plus the procedure's own locking, if the stock rules allow it. | A 2-line sale takes 1.5 s or less; the tenant SQL log shows one SaveChanges for the service lines | M | Offline mode R1 (the sync stamping at `:284-295` must stay inside the transaction) |
| PERF-13 | Minor | Client: data-change events | Hidden screens reload on every data-change event, and a sync fires 3 events in a row, so one save or sync can start many background requests | `CustomersView.cs:62`, `SalesView.cs:60`, `StockView.cs:54`, `InteractionsView.cs:58`, `UsersView.cs:51`, `ReportsView.cs:60` (8-statement preview, `ReportEndpoints.cs:36-46`), `FollowUpsView.cs:52`; `Offline.cs:164-166`, `:228-230`; `MainShellForm.cs:331-337` | After one sale, the Sales, Stock, Reports and Follow-ups views and the shell counts can all reload (about 38 statements). After a sync, each can reload up to 3 times. | Mark hidden views stale instead of reloading them (the shell already has `_stale`, `MainShellForm.cs:125`, `:286`). Raise one combined event after a sync. Debounce the shell counts. | One save sends requests only for the visible screen, plus one counts call | S | Offline mode R1/R4 (screens must still refresh after a sync and when the connection comes back) |
| PERF-14 | Minor | API: list contract | Size-1 calls that only need a total still run a COUNT and a page (plus a SUM for sales). The operational report preview runs 7 separate counts. | `HomeView.cs:127-132`, `:196`; `TenantApi.cs:38-46`; `SalesEndpoints.cs:77-78`; `ReportEndpoints.cs:37-46` | About 280 ms of SQL wasted per call. These calls run in parallel, so they add server load more than waiting time. | `size=0` or `countOnly=true` returns only the total. Sales returns SUM and COUNT from one statement. Merge the preview counts into 1-2 statements. | Each Home number call is 1 statement plus the lookup; the preview is 2-3 statements | S | None (the report numbers must not change) |
| PERF-15 | Minor | Database: indexes | There is no index on CreatedAt (Inquiries, Complaints, Feedback, Customers), on OutcomeAt (RetentionActions) or on Status alone. CustomerName is nvarchar(max), so it cannot be indexed, yet every customers page sorts by it. Text search is `LIKE '%term%'`. | Section 5 table (`TenantCrmDbContextModelSnapshot.cs:140-149`, `:232-287`, `:426-433`, `:514-527`, `:866-880`; `CustomerEndpoints.cs:81-84`, `:111`, `:124-126`) | Negligible at today's sizes; it matters at 10-100 times the data. | Make the four Customers text columns a bounded nvarchar and index CustomerName. Add CreatedAt and OutcomeAt indexes, INCLUDE columns on Purchases (CustomerId, IsVoided), and an indexed digits column for the mobile check. | On 10 times the seed data, the plans for the BI and list queries show seeks | M | None (needs a migration; BI numbers must not change) |
| PERF-16 | Minor | API: observability | Tenant SQL is never logged (the tenant options have no logger), there is no per-request timing, and endpoints ignore cancellation | `TenantDbContextFactory.cs:46-48`; `Program.cs:101-112`; the C1 "SQL stmts" column shows 1 for each tenant request (`api-timings-summary.txt:5-25`); no `CancellationToken` in any endpoint | The C1 numbers undercount SQL by up to 38 statements per request, which hides the cause, and abandoned requests keep running. | Pass `ILoggerFactory` (or a command-counting interceptor) into the tenant options. Add a timing middleware that logs path, ms and statement count. Pass `RequestAborted` into the EF calls on heavy endpoints. | Each request logs its statement count, and the C1 "SQL stmts" column matches section 2 | S | None |
| PERF-17 | Minor | Client: UI thread | Each new view is styled twice. Six charts are redrawn on the UI thread. A ToolTip is created on every Dashboard load. SQLite counts run on the UI thread every 30 s. | `MainShellForm.cs:283`; `ViewBase.cs:71`; `UiKit.cs:220-230`; `DashboardView.cs:159`, `:268-315`; `MainShellForm.cs:115-154`, `:340-345`; `OfflineStore.cs:70-112`, `:170-184` | Tens of ms each: small hitches, plus a slow handle leak on the Dashboard. | Apply the styling once (drop one of the two calls), create the ToolTip once, and keep the counts off the UI thread, or open one SQLite connection for the 3 counts. | No `ToolTip` growth after 20 period changes; one `UiKit.Apply` per view | S | None |
| PERF-18 | Minor | API: start-up | The identity seeder runs about 20 master statements before the API starts listening | `Program.cs:114`; `audit\timings\api-run-1.log` lines 5-101; `Aperture CRM.slnLaunch.user` | For about 6-8 s after F5, a sign-in fails with "Can't reach the server" (`ApiClient.cs:81-90`). | Check once whether seeding is needed (one query) and skip it otherwise, or seed only from a setup command. | The API is listening within about 2 s of start | S | None (the seeded accounts must still exist) |
| PERF-19 | Minor | Client: Log interaction panel | The panel loads the categories, then the complaint types, one after the other | `LogInteractionPanel.cs:75`, `:80` | About 0.85 s extra every time the panel opens | Use `Task.WhenAll`, as `RecordSalePanel.cs:80` does | The panel loads in the time of one request | S | Offline mode R1 (both lists still come from the offline cache when offline) |
| PERF-20 | Minor | API: over-fetching | Several endpoints load everything and then page or filter in memory, or load rows only to add them up | `CustomerEndpoints.cs:142-211` (`:210`), `:344-349`; `StockEndpoints.cs:205-222`; `UserEndpoints.cs:33-39`; `BiRecords.cs:39-44`; `BiEndpoints.cs:162` | Fine at today's size; the cost grows in step with history. | Page and aggregate in SQL (Skip/Take, SUM/COUNT, and MAX for the next customer code). | Each endpoint returns the same rows, with paging done in SQL | M | BI numbers and graph records must not change (R3) |
| PERF-21 | Minor | API: sign-in | Sign-in runs 5 master statements one after another | `AuthEndpoints.cs:42`, `:49`, `:72`, `:77`; `audit\timings\api-run-1.log:114-135`; measured 1,495 ms (`api-timings-summary.txt:4`) | About 1.5 s before the shell even opens | Update LastSignInAt with one `ExecuteUpdateAsync` instead of `UpdateAsync` (which checks the user name again first), and load the company and roles in one query together with the user. | Sign-in takes 0.9 s or less | S | None (the lockout and password rules stay the same) |

## 11. Notes for the coordinator

- **Statement counts:** the C1 "SQL stmts" column counts only master commands. Use the section 2 counts. The measured times fit them at about 280-295 ms per statement.
- **Estimates:** a few numbers are estimates, not measurements, and are labelled as such:
  - the customer panel time;
  - the seeder delay;
  - the per-row customers cost;
  - how SqlClient opens new connections (one at a time per pool).
- **Verifying fixes:** check every fix with tenant SQL logging (PERF-16) and a re-run of `audit\timings\Measure-Api.ps1`. For anything that touches BI, also compare with `audit\timings\bi-summary-baseline.json`.
- **Scope:** no file under APP was changed. This file is the only output of step C4.
