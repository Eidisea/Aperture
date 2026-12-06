# Aperture CRM — First Lab runbook (Tenant A, COMP001 Shutter Corner, Basic plan)

> **Note on the interface.** The screens shown in this lab run in a *shell* version of the UI: the layout,
> navigation and behaviors are in place, but the visual design (UiKit styling) is still being refined and
> does not yet meet the final standard. The finished design will be applied in a later build without
> changing the screens' code, because every color, font and shape lives in `Models/Tokens.cs` and
> `Core/UiKit.cs`. **What this lab demonstrates is that every required First Lab transaction works end to
> end:** WinForms client → Web API (JWT) → the company's own tenant database.

## Start the app
1. Open `Aperture CRM.slnx` in Visual Studio.
2. Right-click the solution → **Configure Startup Projects…** → **Multiple startup projects**:
   `Aperture.api` = **Start**, `Aperture` = **Start** (the others: None). Put `Aperture.api` first.
3. Press **F5**. The API listens on `https://localhost:7117`; the WinForms client signs in through it.
4. Before presenting: open **Item availability** and check that *Sony FE 50mm f/1.8* is still **Out of Stock**
   (pick another out-of-stock item if a rehearsal changed it). Have SSMS open on the master DB and Tenant A.

## Accounts (company code `COMP001`)
| Username | Role | Sees in the sidebar |
|---|---|---|
| `staff` (Joy Santos) | Staff | Home, Customers, Interaction log, Transactions, Item availability |
| `manager` (Marco Reyes) | Manager | the same + Reports |
| `admin` (Liza Dela Cruz) | Admin Client | Home, Reports, Users, Store settings |
| `superadmin` (leave company code empty) | Super Admin | Platform (Final Lab) |

Passwords: `Aperture.api/appsettings.Development.json` → `SeedUsers`. Do not show or share that file
(or `appsettings.json`) on the projector.

## Part 1 — Architecture (≈3 min)
1. **SSMS, master DB:** `Companies` and `CompanyDatabases`. Point at `CredentialKey`: the master DB stores
   *where* each store's data lives, never the password.
2. **Code:** `TenantDatabaseResolver` (finds the company's active database) → `TenantDbContextFactory`
   (reads that key's login from the API config and opens the tenant DB).
3. **Isolation proof:** in `Aperture.api.http`, call a Company 2 route (`/tenant/2/...`) with a Company 1 token
   → **403 Forbidden** (`CompanyRouteFilter`).
4. The WinForms client has **no connection string**; it only calls the API with a JWT.

## Part 2 — Demo story (≈8 min, say each requirement aloud)
| # | Do this | Requirement |
|---|---|---|
| 1 | Sign in as `admin`. **Store settings** → *Categories* tab → **Add category** *Sensor cleaning* (Service). *Custom fields* tab → **Add field** *Camera system* (Text). | **L1-R7** store-owned lists and custom fields |
| 2 | Sign out, sign in as `staff`. Point out the sidebar shows only Staff screens (hidden, not disabled). | Role + plan access |
| 3 | **Customers** → type a few letters (live search, pager) → **Add customer**, fill *Camera system* under *Additional details* → **Save**. | **L1-R1** customer profiles |
| 4 | **Interaction log** → pick the customer → **Inquiry** → Item *Sony FE 50mm f/1.8* shows *0 on hand · Out of Stock* → status offers **Waiting for Stock** → **Save inquiry**. | **L1-R2**, **L1-R8** inquiry linked to stock |
| 5 | **Complaint** → type *Delay*, priority **High** → **Save**. Double-click it in the history → **Update status**: Staff may only choose *In Progress*. Sign in as `manager` → resolve it with *Resolution notes*. | **L1-R3** complaints, priority and role rules |
| 6 | **Feedback** → rating **4**, comment → **Save**. | **L1-R4** feedback |
| 7 | **Item availability** → **Stock count** → *Sony FE 50mm f/1.8*, *Counted on the shelf* **2** → **Save count**. **Who is waiting** → the customer from step 4 is listed. | **L1-R8** availability and waiting list |
| 8 | **Transactions** → same customer, *Listed item* Sony FE 50mm f/1.8, quantity, amount, payment, receipt → **Record purchase**. The message shows the new lifetime value and that the inquiry is now **Converted**; stock drops. | **L1-R5** purchases |
| 9 | *(Optional)* Buy more than on hand → refused, nothing saved. Select a purchase → **Void purchase** with a reason → stays in history as *Voided*; voiding again is refused. | Data integrity |
| 10 | As `manager`: **Reports** → **Export PDF** → in the PDF reader, Document Properties → Security: *Changing the document: Not allowed*. | **L1-R6** locked report |

## Part 3 — Close (≈1 min)
Open **Home**: the KPI cards and recent activity now include the customer, complaint and purchase just made.
Recap: separate database per company, JWT with roles and plans, eight First Lab requirements — each one
enforced by the API, not only by the screen. Repeat that the visual design is a shell and will be finalised
later; the transactions are complete.

## If something fails live
Run the same endpoint from `Aperture.api.http` to show the API side works.

## Useful scripts (run from this folder)
- `powershell -ExecutionPolicy Bypass -File tools\Update-AllDatabases.ps1` — migrate master + all three tenants
- `powershell -ExecutionPolicy Bypass -File tools\Seed-TenantA.ps1` — seed Tenant A (skips if already seeded)
