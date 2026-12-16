# Aperture CRM — MVC & Layered Architecture (`ARCHITECTURE.md`)

Aperture CRM is organized around a strict **Model–View–Controller (MVC)** separation across four .NET projects, with enforced compile-time and script-verified dependency boundaries (`tools\checks\Check-Layers.ps1`). The solution has **one** `Controllers\` folder: `Aperture.api\Controllers\`, structured by **actor and use-case package** (`AdminClient\`, `Manager\`, `Shared\`, `SuperAdmin\`).

---

## 1. Layer Map

| Project | MVC Layer | Owns | Dependencies | Forbidden |
|---|---|---|---|---|
| `Aperture` | **View** (WinForms desktop client, `net472`) | Forms, user controls, `Themes\`, one use-case client per view folder (`Aperture\Views\<Use Case>\<UseCase>Client.cs`), `ApiClient`, SQLite offline queue (`Aperture\Services\Offline\`) | HTTP/JSON to `Aperture.api` (never SQL Server) | `Aperture\Controllers\` folder; direct `ApiClient`/`OfflineStore`/`Lookups` calls from forms/panels outside `*Client.cs`; direct `SqlConnection`, EF Core, or database credentials (`Check-Layers.ps1` Rule 7) |
| `Aperture.api` | **Controller** (ASP.NET Core REST API, `net10.0`) | 30 MVC controllers under `Controllers\<Actor>\<Package>\`, 23 application services under `Services\` (including `Email\GmailClient` backed by `Google.Apis.Auth` + `Google.Apis.Gmail.v1`), `Reports\` (PDFsharp-MigraDoc + ScottPlot), `Auth\` (JWT & role/plan policies), `Filters\` (`TenantStatusFilter`) | `Aperture.domain`, `Aperture.infrastructure` (registered in `Program.cs` DI only) | `DbContext`, EF Core queries, `SqlConnection`, raw SQL, or public request/response DTO declarations (`Check-Layers.ps1` Rules 4–6) |
| `Aperture.domain` | **Model** (pure domain & contracts, `net10.0`) | `Entities\` (grouped by actor/package), `Models\<Feature>\` (DTOs across 19 feature folders), `Interfaces\` (23 repository contracts), `Rules\` (pure business rules: `BiMetricCatalog`, `ValueBands`, `RiskReasonParser`, `MobileNumber`, `UsernameRules`, `CustomFieldRules`, `PlanRules`, `StatusTransitions`) | **Zero** NuGet packages, **zero** project references | `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore`, `System.Data` (`Check-Layers.ps1` Rule 1) |
| `Aperture.infrastructure` | **Database** (persistence & tenancy, `net10.0`) | `Data\` (`MasterCrmDbContext`, `TenantCrmDbContext`, 40 `IEntityTypeConfiguration<T>` classes), `Repositories\` (23 repositories + `StockProcedures` + `PromotionEvidence`), `Migrations\`, `Tenancy\` (`TenantDatabaseResolver`, `TenantDbContextFactory`), `Security\` (`SecretProtector` AES-256-GCM), `Time\` (`StoreClock` UTC+08:00), `Identity\`, `Database\` (ERD, Data Dictionary, Normalization, SQL scripts, Seed, Maintenance) | `Aperture.domain`, EF Core, ASP.NET Core Identity, SQL Server | Referencing `Aperture.api` (`Check-Layers.ps1` Rule 2) |

```mermaid
flowchart LR
    View["Aperture (View)<br/>WinForms Views (use-case folders)"]
    Ctrl["Aperture.api (Controller)<br/>Controllers/<Actor>/<Package> -> Services -> Reports"]
    Model["Aperture.domain (Model)<br/>Entities, Models, Rules (BiMetricCatalog), Interfaces"]
    Infra["Aperture.infrastructure (Database)<br/>Repositories, DbContexts, Tenancy, SQL"]
    DB[("SQL Server<br/>MasterCrm (11 tables) + Tenant*_Aperture (59 domain tables, 114 FKs, 2 views, 4 procs)")]

    View -- "HTTPS + JWT JSON" --> Ctrl
    Ctrl --> Model
    Ctrl -- "DI via Interfaces" --> Infra
    Infra --> Model
    Infra -- "Per-tenant SQL login" --> DB
```

---

## 2. Use-Case Traceability (UC-01 to UC-12 + Messaging)

Every use case in `LAB-REQUIREMENTS.md` maps cleanly through **View (client folder) → API Controller (`<Actor>\<Package>\`) → Service → Repository → Database tables/views/procs**:

| UC | Feature | Client View Folder (`Aperture\Views\`) | Client Class | API Controller (`Aperture.api\Controllers\`) | Service (`Aperture.api\Services\`) | Repository (`Aperture.infrastructure\Repositories\`) | Primary Tables / Views / Procs |
|---|---|---|---|---|---|---|---|
| **UC-01** | Manage Users | `Manage Users\` (`Shared\` for sign-in/password) | `ManageUsersClient` (`SessionClient`) | `AdminClient\StoreAdministration\UsersController`, `Shared\Auth\AuthController` | `UserService`, `AuthService` | `UserRepository`, `AuthRepository` | Master `AspNetUsers`, `AspNetUserRoles`, `AspNetRoles`; Tenant `Users`, `Branches` |
| **UC-02** | Manage Customers | `Manage Customers\` | `ManageCustomersClient` | `Shared\CustomerManagement\CustomersController` | `CustomerService` | `CustomerRepository` | `Customers`, `CustomerFieldValues`, `CustomFields`, `CustomFieldOptions`, `Branches`, `Users`, `vw_CustomerRisk` |
| **UC-03** | Log Customer Interaction | `Log Customer Interaction\` (`Shared\FollowUpsView`) | `LogCustomerInteractionClient` (`HomeClient`) | `Shared\CustomerManagement\InquiriesController`, `ComplaintsController`, `FeedbackController`, `InteractionsController`; `Shared\FollowUps\FollowUpsController` | `InteractionService`, `FollowUpService` | `InteractionRepository`, `FollowUpRepository` | `Inquiries`, `InquiryStatusChanges`, `Complaints`, `ComplaintStatusChanges`, `ComplaintTypes`, `Feedback`, `Receipts`, `Users`, lookup tables |
| **UC-04** | Record Customer Transaction | `Record Customer Transaction\` (`Shared\` for sync) | `RecordCustomerTransactionClient` (`SyncClient`) | `Shared\CustomerManagement\SalesController`, `Shared\Sync\SyncController` | `SalesService`, `SyncService` | `SalesRepository`, `SyncRepository`, `StockProcedures`, `PromotionEvidence` | `Receipts`, `Purchases`, `Products`, `ProductCategories`, `Suppliers`, `ProductSuppliers`, `Inventories`, `Inquiries`, `PaymentMethods`, `EmailSends` (conversion stamp), `PromotionHoldouts` (control conversion stamp), `usp_RecordPurchase`, `usp_VoidPurchase` |
| **UC-05** | Generate PDF Report (Operational & BI) | `Generate PDF Report\` | `GeneratePdfReportClient` | `Shared\ReportsAndAnalytics\ReportsController` | `ReportService` (`Reports\OperationalReport`, `BiReport`, `ReportLayout`) | `ReportRepository`, `BiRepository` | `Receipts`, `Purchases`, `Inquiries`, `Complaints`, `Feedback`, `RetentionActions`, `vw_CustomerRisk`, `BiMetricCatalog` ("Data sources and definitions" section) |
| **UC-06** | View BI Dashboard (7 KPIs, 6 Graphs + Evidence) | `View BI Dashboard\` (`Shared\` for Home) | `ViewBiDashboardClient` (`HomeClient`) | `Shared\ReportsAndAnalytics\BiController`, `Manager\ReportsAndAnalytics\RiskController`, `Shared\Home\HomeController` | `BiService` (`BiInsights`, `BiMetricCatalog`, `ValueBands`), `RiskService`, `HomeService` | `BiRepository`, `RiskRepository`, `HomeRepository` | `Customers`, `Receipts`, `Purchases`, `Inquiries`, `Complaints`, `Feedback`, `RetentionActions`, `RetentionRules`, `RetentionRuleConditions`, `EmailSends`, `PromotionHoldouts`, `ProductCategories`, `ComplaintTypes`, `vw_CustomerRisk` |
| **UC-07** | Manage Retention Actions, Evidence & Promo Email | `Manage Retention Actions\` | `ManageRetentionActionsClient`, `RetentionEmailClient` | `Manager\ReportsAndAnalytics\RetentionController`, `Shared\ReportsAndAnalytics\EmailController`, `Shared\System\UnsubscribeController` | `RetentionService`, `EmailService` (`EmailComposer`, `EmailRouter`, `GmailClient` via `Google.Apis.Auth` + `Google.Apis.Gmail.v1`) | `RetentionRepository`, `EmailRepository`, `PromotionEvidence` | `RetentionActions`, `RetentionActionTypes`, `InsightSources`, `RetentionStatuses`, `RiskReasons`, `RetentionActionReasons`, `RetentionActionEvidence`, `RetentionRules`, `EmailTemplates`, `EmailTemplateCategories`, `EmailSends`, `EmailSendEvidence`, `PromotionHoldouts`, `GmailConnections`, `Customers`, `vw_CustomerRisk` |
| **UC-08** | Manage Branches | `Manage Users\` (Branches tab: `BranchesListView`, `BranchPanel`) | `ManageUsersClient` | `Shared\StoreAdministration\BranchesController` | `BranchService` | `BranchRepository` | `Branches`, Master `AspNetUsers`, Tenant `Users` |
| **UC-09** | Manage Tenants & Subscriptions | `Manage Tenants\` | `ManageTenantsClient` | `SuperAdmin\PlatformAdministration\MasterTenantsController`, `MasterPlansController`, `FoundationController` | `MasterTenantService`, `OnboardingService` | `MasterTenantRepository`, `OnboardingRepository`, `TenantStatusRepository` | Master `Companies`, `CompanyDatabases`, `Plans`, `CompanyStatuses`, `AspNetUsers`; provisions new Tenant DB via `MigrateAsync()` |
| **UC-10** | View Master Dashboard (Platform BI) | `Manage Tenants\` (Master Dashboard) | `ManageTenantsClient` | `SuperAdmin\PlatformAdministration\MasterDashboardController` | `MasterDashboardService` | `MasterDashboardRepository` | Master `Companies`, `Plans`, `CompanyStatuses` (zero tenant DB connections) |
| **UC-11** | Configure Store Settings, Lists & Retention Rules | `Configure Store Settings\` | `ConfigureStoreSettingsClient`, `EmailBuilderClient` | `AdminClient\StoreAdministration\RetentionRulesController`, `Shared\StoreAdministration\StoreListsController`, `Shared\StoreAdministration\SettingsController` | `RetentionRuleService`, `StoreListService`, `SettingsService` | `RetentionRuleRepository`, `StoreListRepository`, `SettingsRepository` | `TenantSettings`, `RetentionRules`, `RetentionRuleConditions`, `RetentionRuleAudits`, `ProductCategories`, `CategoryKinds`, `ComplaintTypes`, `RetentionActionTypes`, `CustomFields`, `CustomFieldTypes`, `CustomFieldOptions`, `EmailTemplateCategories` |
| **UC-12** | Manage Item Availability, Suppliers & Waitlist | `Manage Item Availability\` | `ManageItemAvailabilityClient` | `Shared\CustomerManagement\StockController` | `StockService` | `StockRepository`, `StockProcedures` | `Products`, `Suppliers`, `ProductSuppliers`, `Inventories`, `StockCountLogs`, `RestockRequests`, `RestockStatuses`, `Inquiries`, `Branches`, `TenantSettings`, `vw_ItemAvailability`, `usp_SetStockCount`, `usp_AddToStock` |
| **Messaging** | Staff Conversations & Notifications | `Message Staff\` | `MessageStaffClient` | `Shared\MessageStaff\ConversationsController`, `NotificationsController`, `StaffController` | `MessagingService`, `NotificationBackgroundService` | `MessagingRepository`, `NotificationRepository` | `Conversations`, `ConversationParticipants`, `Messages`, `Notifications`, `Users` |

---

## 3. Final-Round Additions Mapped to Use Cases (P5–P8)

| Note / Phase | Capability | Routes Added / Extended | Owning Layer Files |
|---|---|---|---|
| **Note 1 (P5)** | Proper M:N junction tables & lookup normalization (`RiskReasons` + `RetentionActionReasons`, `EmailTemplateCategories`, `Suppliers` + `ProductSuppliers`, `RestockStatuses`) | `GET/PUT /tenant/email/templates/{id}/categories` | `EmailController`, `EmailService`, `EmailRepository`, `RetentionRepository`, `RiskReasonParser` |
| **Note 2 (P6)** | Dynamic retention rules as data (`RetentionRules`, `RetentionRuleConditions`, `RetentionRuleAudits`) evaluated dynamically by `vw_CustomerRisk` | `GET /tenant/retention-rules`, `GET /tenant/retention-rules/{id}`, `POST /tenant/retention-rules`, `PUT /tenant/retention-rules/{id}`, `PATCH /tenant/retention-rules/{id}/active`, `PUT /tenant/retention-rules/reorder`, `GET /tenant/retention-rules/audit` | `AdminClient\StoreAdministration\RetentionRulesController`, `RetentionRuleService`, `RetentionRuleRepository`, `Entities\AdminClient\StoreAdministration\RetentionRule.cs` |
| **Note 4 (P7)** | Metric semantic catalog (`BiMetricCatalog`), additive `Evidence` on every KPI & graph, KPI drill-through, PDF "Data sources and definitions" | `GET /tenant/bi/summary` (additive `evidence`), `GET /tenant/bi/kpis/{key}/records`, `GET /tenant/reports/bi` & `/operational` | `BiController`, `BiService`, `BiRepository`, `BiMetricCatalog`, `ValueBands`, `BiReport`, `OperationalReport`, `ReportLayout` |
| **Note 6 (P7)** | Immutable promotion & action evidence, 30-day conversion attribution, optional holdout control group (`RetentionActionEvidence`, `EmailSendEvidence`, `PromotionHoldouts`) | `GET /tenant/retention/actions/{id}/evidence`, `GET /tenant/email/sends/{id}/evidence`, `POST /tenant/email/preview` (additive `evidence`), `GET /tenant/email/holdouts` | `RetentionController`, `EmailController`, `RetentionService`, `EmailService`, `SalesRepository`, `PromotionEvidence` |
| **Note 5 (P8)** | Official Google .NET SDKs (`Google.Apis.Auth 1.80.0`, `Google.Apis.Gmail.v1 1.79.0.4352`) replacing hand-written HTTP in `GmailClient.cs`, verified offline via fake `HttpMessageHandler` (`Check-GmailSdk.ps1`) | Unchanged external routes (`POST /tenant/email/connect/*`, `DELETE /tenant/email/connect`, `POST /tenant/email/send`) | `Services\Email\GmailClient.cs`, `Program.cs`, `docs\DEPENDENCIES.md` |

---

## 4. End-to-End Request Walkthrough: Record a Sale (UC-04)

Tracing a counter sale from the WinForms button click all the way to SQL Server and back:

1. **View (`Aperture\Views\Record Customer Transaction\RecordSalePanel.cs`)**
   - Staff selects a customer, adds one or more product/service lines (`SaleLine.cs`), picks `PaymentMethod`, and clicks **Record sale**.
   - The panel handles layout, events, and drawing, and calls only its folder's use-case client.

2. **Use-case client (`Aperture\Views\Record Customer Transaction\RecordCustomerTransactionClient.cs` → `SaveSaleAsync`)**
   - Checks required input before sending (throwing `InputException` on missing required fields), calls `Offline.PostOrQueueAsync<SaleSaved>("tenant/sales", "sale", json, ...)`, which sends the sale through `ApiClient` with the user's JWT bearer token, or queues it in the SQLite offline store (`Aperture\Services\Offline\`) when the API cannot be reached (later replayed to `POST /tenant/sync`).

3. **API Controller (`Aperture.api\Controllers\Shared\CustomerManagement\SalesController.cs` → `Create`)**
   - Protected by `[Authorize(Policy = "TenantUser")]` and `TenantStatusFilter` (verifying the store is `Active` and subscription has not expired via `TenantStatusRepository`).
   - Binds `[FromBody] SaleSave` (`Aperture.domain\Models\Sales\SalesModels.cs`), resolves `CompanyId` and `Actor` via `TenantControllerBase`, and forwards directly to `_sales.SaveSaleAsync(body, User)`. Zero DB code in the controller.

4. **Application Service (`Aperture.api\Services\SalesService.cs` → `SaveSaleAsync`)**
   - Validates authoritative business rules: sale date within 1 year, payment method allowed, line count ≥ 1, quantity `1..999`, line amount `> 0` and `≤ 1,000,000`, `serialNo` ≤ 40 chars, and branch scope. Returns structured `ProblemDetails` (`errors.<field>`) on invalid input before touching SQL Server.
   - Calls `_repo.RecordSaleAsync(companyId, actor, body, sync)` via `ISalesRepository`.

5. **Repository (`Aperture.infrastructure\Repositories\SalesRepository.cs` → `RecordSaleAsync` / `SaveSaleCoreAsync`)**
   - Obtains a scoped `TenantCrmDbContext` from `ITenantDbContextFactory`, which resolves the tenant's per-store SQL login from `TenantDatabaseResolver` (decrypted via `SecretProtector`).
   - Opens an explicit **`IsolationLevel.Serializable`** transaction, generates the next sequential `ReceiptNo` if omitted (`NextReceiptNoAsync`), and creates the `Receipts` header plus each `Purchases` line.
   - For stocked product lines, calls `StockProcedures.RecordPurchaseAsync` → `dbo.usp_RecordPurchase` to decrement `Inventories.QuantityOnHand` atomically (refusing overselling with `THROW 50010`), insert `Receipts`/`Purchases`, and auto-convert matching waitlist rows in `Inquiries`.
   - Calls `PromotionEvidence.MarkConvertedAsync` to stamp any eligible sent promotion (`EmailSends.ConvertedSaleId`) or holdout control (`PromotionHoldouts.ConvertedSaleId`) within `TenantSettings.ConversionWindowDays` (default 30 days) with this receipt as attribution evidence.
   - Commits once and returns `RepoResult<SaleSaved>` to the service, which maps it to HTTP `201 Created` with a `Location` header.

6. **View Refresh (`RecordCustomerTransactionView.cs` & `SalePanel.cs`)**
   - Displays the saved receipt number, updated customer lifetime value (recomputed from `Purchases WHERE IsVoided = 0`), and any auto-converted waitlist notice.

---

## 5. How the WinForms Client Fits

The WinForms desktop project (`Aperture`) is the **View layer only**, organized by use case under `Aperture\Views\<Use Case>\`. Each use-case folder holds its forms and panels plus one use-case client (`*Client.cs`), and the **only** controllers in the solution live in `Aperture.api\Controllers\`.

**What a use-case client does.** It is the one class in its folder that talks to the API. It builds the request, checks required input before sending (it throws `InputException`), calls `ApiClient`, and queues the work in the offline store (`Aperture\Services\Offline\`) when the API can't be reached. It has no routes, no SQL, and no business rules the server doesn't check again: the API is the authority. The forms and panels in the same folder handle layout, events, and drawing, and call only their client.

This boundary is enforced automatically by `tools\checks\Check-Layers.ps1` (Rule 7 confirms `Aperture\Controllers\` does not exist and no view/panel outside `*Client.cs` calls `ApiClient`, `OfflineStore`, or `Lookups`), giving one clean end-to-end chain:

**View (`Aperture\Views\<Use Case>\`) → API Controller (`Aperture.api\Controllers\<Actor>\<Package>\`) → Service (`Aperture.api\Services\`) → Repository (`Aperture.infrastructure\Repositories\`) → Tables (`MasterCrm` / `Tenant*_Aperture`)**
