# Aperture CRM — MVC & Layered Architecture (`ARCHITECTURE.md`)

Aperture CRM is organized around a strict **Model–View–Controller (MVC)** separation across four .NET projects, with enforced compile-time and script-verified dependency boundaries (`tools\checks\Check-Layers.ps1`). The solution has **one** `Controllers\` folder: `Aperture.api\Controllers\`.

---

## 1. Layer Map

| Project | MVC Layer | Owns | Dependencies | Forbidden |
|---|---|---|---|---|
| `Aperture` | **View** (WinForms desktop client) | Forms, user controls, `Themes\`, one use-case client per view folder (`Aperture\Views\<Use Case>\<UseCase>Client.cs`), `ApiClient`, SQLite offline queue (`Aperture\Services\Offline\`) | HTTP/JSON to `Aperture.api` (never SQL Server) | `Aperture\Controllers\` folder; direct `ApiClient`/`OfflineStore`/`Lookups` calls from forms/panels outside `*Client.cs`; direct `SqlConnection`, EF Core, or database credentials (`Check-Layers.ps1` Rule 7) |
| `Aperture.api` | **Controller** (ASP.NET Core REST API) | `Controllers\` (thin HTTP route handlers), `Services\` (application rules & orchestration), `Reports\` (PDFsharp-MigraDoc builders), `Auth\` (JWT & role/plan policies), `Filters\` (`TenantStatusFilter`) | `Aperture.domain`, `Aperture.infrastructure` (registered in `Program.cs` DI only) | `DbContext`, EF Core queries, `SqlConnection`, raw SQL, or public request/response DTO declarations (`Check-Layers.ps1` Rules 4–6) |
| `Aperture.domain` | **Model** (pure domain & contracts) | `Entities\` (domain entities), `Models\<Feature>\` (request/response DTOs across 18 feature folders), `Interfaces\` (21 repository contracts), `Rules\` (pure business rules: `MobileNumber`, `UsernameRules`, `CustomFieldRules`, `PlanRules`, `StatusTransitions`) | **Zero** NuGet packages, **zero** project references | `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore`, `System.Data` (`Check-Layers.ps1` Rule 1) |
| `Aperture.infrastructure` | **Database** (persistence & tenancy) | `Data\` (`MasterCrmDbContext`, `TenantCrmDbContext`, 45 `IEntityTypeConfiguration<T>` classes), `Repositories\` (21 repositories + `StockProcedures`), `Migrations\`, `Tenancy\` (`TenantDatabaseResolver`, `TenantDbContextFactory`), `Security\` (`SecretProtector` AES-256-GCM), `Time\` (`StoreClock` UTC+08:00), `Identity\`, `Database\` (ERD, Data Dictionary, Normalization, SQL scripts, Seed, Maintenance) | `Aperture.domain`, EF Core, ASP.NET Core Identity, SQL Server | Referencing `Aperture.api` (`Check-Layers.ps1` Rule 2) |

```mermaid
flowchart LR
    View["Aperture (View)<br/>WinForms Views (use-case folders)"]
    Ctrl["Aperture.api (Controller)<br/>Controllers -> Services -> Reports"]
    Model["Aperture.domain (Model)<br/>Entities, Models, Rules, Interfaces"]
    Infra["Aperture.infrastructure (Database)<br/>Repositories, DbContexts, Tenancy, SQL"]
    DB[("SQL Server<br/>MasterCrm + Tenant*_Aperture")]

    View -- "HTTPS + JWT JSON" --> Ctrl
    Ctrl --> Model
    Ctrl -- "DI via Interfaces" --> Infra
    Infra --> Model
    Infra -- "Per-tenant SQL login" --> DB
```

---

## 2. Use-Case Traceability (UC-01 to UC-12)

Every use case in `LAB-REQUIREMENTS.md` maps cleanly through View (client folder) → API Controller → Service → Repository → Database tables:

| UC | Feature | Client View Folder (`Aperture\Views\`) | Client Class | API Controller (`Aperture.api\Controllers\`) | Service (`Aperture.api\Services\`) | Repository (`Aperture.infrastructure\Repositories\`) | Primary Tables / Views / Procs |
|---|---|---|---|---|---|---|---|
| **UC-01** | Manage Users | `Manage Users\` (`Shared\` for sign-in/password) | `ManageUsersClient` (`SessionClient`) | `Tenant\UsersController` (`Auth\AuthController`) | `UserService` (`AuthService`) | `UserRepository` (`AuthRepository`) | Master `AspNetUsers`, `AspNetUserRoles`; Tenant `Users`, `Branches` |
| **UC-02** | Manage Customers | `Manage Customers\` | `ManageCustomersClient` | `Tenant\CustomersController` | `CustomerService` | `CustomerRepository` | `Customers`, `CustomerFieldValues`, `CustomFields`, `CustomFieldOptions`, `Branches`, `Users`, `vw_CustomerRisk` |
| **UC-03** | Log Customer Interaction | `Log Customer Interaction\` (`Shared\FollowUpsView`) | `LogCustomerInteractionClient` (`HomeClient`) | `Tenant\InquiriesController`, `ComplaintsController`, `FeedbackController`, `InteractionsController`, `FollowUpsController` | `InteractionService`, `FollowUpService` | `InteractionRepository`, `FollowUpRepository` | `Inquiries`, `InquiryStatusChanges`, `Complaints`, `ComplaintStatusChanges`, `ComplaintTypes`, `Feedback`, `Receipts`, `Users`, lookup tables |
| **UC-04** | Record Customer Transaction | `Record Customer Transaction\` (`Shared\` for sync) | `RecordCustomerTransactionClient` (`SyncClient`) | `Tenant\SalesController` (`Tenant\SyncController`) | `SalesService` (`SyncService`) | `SalesRepository` (`SyncRepository`, `StockProcedures`) | `Receipts`, `Purchases`, `Products`, `ProductCategories`, `Inventories`, `Inquiries`, `PaymentMethods`, `Users`, `usp_RecordPurchase`, `usp_VoidPurchase` |
| **UC-05** | Generate PDF Report (Operational & BI) | `Generate PDF Report\` | `GeneratePdfReportClient` | `Tenant\ReportsController` | `ReportService` (`Reports\OperationalReport`, `BiReport`) | `ReportRepository` (`BiRepository`) | `Receipts`, `Purchases`, `Inquiries`, `Complaints`, `Feedback`, `RetentionActions`, `vw_CustomerRisk` |
| **UC-06** | View BI Dashboard (7 KPIs, 6 Graphs) | `View BI Dashboard\` (`Shared\` for Home) | `ViewBiDashboardClient` (`HomeClient`) | `Tenant\BiController`, `Tenant\RiskController`, `Tenant\HomeController` | `BiService` (`BiInsights`), `RiskService`, `HomeService` | `BiRepository`, `RiskRepository`, `HomeRepository` | `Customers`, `Receipts`, `Purchases`, `Inquiries`, `Complaints`, `Feedback`, `RetentionActions`, `ProductCategories`, `ComplaintTypes`, `vw_CustomerRisk` |
| **UC-07** | Manage Retention Actions (& Email) | `Manage Retention Actions\` | `ManageRetentionActionsClient`, `RetentionEmailClient` | `Tenant\RetentionController`, `Tenant\EmailController`, `UnsubscribeController` | `RetentionService`, `EmailService` (`EmailComposer`, `GmailClient`) | `RetentionRepository`, `EmailRepository` | `RetentionActions`, `RetentionActionTypes`, `InsightSources`, `RetentionStatuses`, `EmailTemplates`, `EmailSends`, `GmailConnections`, `Customers`, `vw_CustomerRisk` |
| **UC-08** | Manage Branches | `Manage Users\` (Branches tab: `BranchesListView`, `BranchPanel`) | `ManageUsersClient` | `Tenant\BranchesController` | `BranchService` | `BranchRepository` | `Branches`, Master `AspNetUsers`, Tenant `Users` |
| **UC-09** | Manage Tenants & Subscriptions | `Manage Tenants\` | `ManageTenantsClient` | `Master\MasterTenantsController`, `MasterPlansController`, `FoundationController` | `MasterTenantService`, `OnboardingService` | `MasterTenantRepository`, `OnboardingRepository`, `TenantStatusRepository` | Master `Companies`, `CompanyDatabases`, `Plans`, `CompanyStatuses`, `AspNetUsers`; provisions new Tenant DB via `MigrateAsync()` |
| **UC-10** | View Master Dashboard (Platform BI) | `Manage Tenants\` (Master Dashboard) | `ManageTenantsClient` | `Master\MasterDashboardController` | `MasterDashboardService` | `MasterDashboardRepository` | Master `Companies`, `Plans`, `CompanyStatuses` (zero tenant DB connections) |
| **UC-11** | Configure Store Settings & Lists | `Configure Store Settings\` | `ConfigureStoreSettingsClient`, `EmailBuilderClient` | `Tenant\StoreListsController`, `Tenant\SettingsController` | `StoreListService`, `SettingsService` | `StoreListRepository`, `SettingsRepository` | `TenantSettings`, `ProductCategories`, `CategoryKinds`, `ComplaintTypes`, `RetentionActionTypes`, `CustomFields`, `CustomFieldTypes`, `CustomFieldOptions` |
| **UC-12** | Manage Item Availability & Waitlist | `Manage Item Availability\` | `ManageItemAvailabilityClient` | `Tenant\StockController` | `StockService` | `StockRepository`, `StockProcedures` | `Products`, `Inventories`, `StockCountLogs`, `Inquiries`, `Branches`, `TenantSettings`, `vw_ItemAvailability`, `usp_SetStockCount`, `usp_AddToStock` |

*(Additional client-side view folder: `Message Staff\` with `MessageStaffClient.cs`.)*

---

## 3. End-to-End Request Walkthrough: Record a Sale (UC-04)

Tracing a counter sale from the WinForms button click all the way to SQL Server and back:

1. **View (`Aperture\Views\Record Customer Transaction\RecordSalePanel.cs`)**
   - Staff selects a customer, adds one or more product/service lines (`SaleLine.cs`), picks `PaymentMethod`, and clicks **Record sale**.
   - The panel handles layout, events, and drawing, and calls only its folder's use-case client.

2. **Use-case client (`Aperture\Views\Record Customer Transaction\RecordCustomerTransactionClient.cs` → `SaveSaleAsync`)**
   - Checks required input before sending (throwing `InputException` on missing required fields), calls `Offline.PostOrQueueAsync<SaleSaved>("tenant/sales", "sale", json, ...)`, which sends the sale through `ApiClient` with the user's JWT bearer token, or queues it in the SQLite offline store (`Aperture\Services\Offline\`) when the API cannot be reached (later replayed to `POST /tenant/sync`).

3. **API Controller (`Aperture.api\Controllers\Tenant\SalesController.cs` → `Create`)**
   - Protected by `[Authorize(Policy = "TenantUser")]` and `TenantStatusFilter` (verifying the store is `Active` and subscription has not expired via `TenantStatusRepository`).
   - Binds `[FromBody] SaleSave` (defined in `Aperture.domain\Models\Sales\SalesModels.cs`), resolves `CompanyId` and `Actor` via `TenantControllerBase`, and forwards directly to `_sales.SaveSaleAsync(body, User)`. Zero DB code in the controller.

4. **Application Service (`Aperture.api\Services\SalesService.cs` → `SaveSaleAsync`)**
   - Validates authoritative business rules: sale date within 1 year, payment method allowed, line count ≥ 1, quantity `1..999`, line amount `> 0` and `≤ 1,000,000`, `serialNo` ≤ 40 chars, and branch scope. Returns structured `ProblemDetails` (`errors.<field>`) on invalid input before touching SQL Server.
   - Calls `_repo.RecordSaleAsync(companyId, actor, body, sync)` via the domain interface `ISalesRepository` (`Aperture.domain\Interfaces\ISalesRepository.cs`).

5. **Repository (`Aperture.infrastructure\Repositories\SalesRepository.cs` → `RecordSaleAsync` / `SaveSaleCoreAsync`)**
   - Obtains a scoped `TenantCrmDbContext` from `ITenantDbContextFactory` (`Aperture.infrastructure\Tenancy\TenantDbContextFactory.cs`), which resolves the tenant's per-store SQL login from `TenantDatabaseResolver` (decrypted via `SecretProtector`).
   - Opens an explicit **`IsolationLevel.Serializable`** transaction, generates the next sequential `ReceiptNo` if omitted (`NextReceiptNoAsync`), and creates the `Receipts` header (`Aperture.domain\Entities\Receipt.cs`) plus each `Purchases` line (`Aperture.domain\Entities\Purchase.cs`).
   - For stocked product lines, calls `StockProcedures.RecordPurchaseAsync` (`Aperture.infrastructure\Repositories\StockProcedures.cs`), which invokes `dbo.usp_RecordPurchase` to decrement `Inventories.QuantityOnHand` atomically (refusing overselling with `THROW 50010`), insert `Receipts`/`Purchases`, and auto-convert matching waitlist rows in `Inquiries` (`WaitlistStatus = 'Sold'`, `Status = 'Converted'`, `ConvertedReceiptId`).
   - Commits once and returns `RepoResult<SaleSaved>` (`Aperture.domain\Models\Sales\SalesModels.cs`) to the service, which maps it to HTTP `201 Created` with a `Location` header.

6. **View Refresh (`RecordCustomerTransactionView.cs` & `SalePanel.cs`)**
   - Displays the saved receipt number, updated customer lifetime value (recomputed from `Purchases WHERE IsVoided = 0`), and any auto-converted waitlist notice.

---

## 4. How the WinForms Client Fits

The WinForms desktop project (`Aperture`) is the **View layer only**, organized by use case under `Aperture\Views\<Use Case>\`. Each use-case folder holds its forms and panels plus one use-case client (`*Client.cs`), and the **only** controllers in the solution live in `Aperture.api\Controllers\`.

**What a use-case client does.** It is the one class in its folder that talks to the API. It builds the request, checks required input before sending (it throws `InputException`), calls `ApiClient`, and queues the work in the offline store (`Aperture\Services\Offline\`) when the API can't be reached. It has no routes, no SQL, and no business rules the server doesn't check again: the API is the authority. The forms and panels in the same folder handle layout, events, and drawing, and call only their client.

This boundary is enforced automatically by `tools\checks\Check-Layers.ps1` (Rule 7 confirms `Aperture\Controllers\` does not exist and no view/panel outside `*Client.cs` calls `ApiClient`, `OfflineStore`, or `Lookups`), giving one clean end-to-end chain:

**View (`Aperture\Views\<Use Case>\`) → API Controller (`Aperture.api\Controllers\`) → Service (`Aperture.api\Services\`) → Repository (`Aperture.infrastructure\Repositories\`) → Tables (`MasterCrm` / `Tenant*_Aperture`)**
