# R1 Plan — MVC Layers & Database Design Revision

- **Date:** 2026-12-12
- **Baseline:** `mvcdb-r0` (`2b1496a`), see [BASELINE.md](BASELINE.md)
- **Status:** **Plan only — awaiting user approval.** Nothing in the database or product code is changed in R1.
- **Already approved (runs next in R1b):** `D15` — deferred customer-fields contract (`Customers.Address` drop, `NOT NULL` + max lengths + unique indexes on `CustomerCode` and `ContactNumber`). All 3 tenants already pass 100% of R1b preconditions (0 null/bad mobiles, 0 duplicates).

---

## 1. Move Map (Every `.cs` File Across All Three Projects)

Root namespaces are standardized via `<RootNamespace>` in each `.csproj` (project names, `.csproj` file names, assembly names, and `.sln` remain unchanged):
- `Aperture.domain.csproj` → `<RootNamespace>Aperture.Domain</RootNamespace>` (references nothing)
- `Aperture.infrastructure.csproj` → `<RootNamespace>Aperture.Infrastructure</RootNamespace>` (references `Aperture.domain` only)
- `Aperture.api.csproj` → `<RootNamespace>Aperture.Api</RootNamespace>` (references `Aperture.domain` and `Aperture.infrastructure`)

### 1.1 `Aperture.domain` — MODEL Layer

| Current Path | New Path | Layer | New Namespace | Phase |
|---|---|---|---|---|
| `Aperture.domain\entities\Branch.cs` | `Aperture.domain\Entities\Branch.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\Company.cs` | `Aperture.domain\Entities\Company.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\CompanyDatabase.cs` | `Aperture.domain\Entities\CompanyDatabase.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\Complaint.cs` | `Aperture.domain\Entities\Complaint.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\ComplaintType.cs` | `Aperture.domain\Entities\ComplaintType.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\Customer.cs` | `Aperture.domain\Entities\Customer.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\CustomerRisk.cs` | `Aperture.domain\Entities\CustomerRisk.cs` | Model (Entity / View) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\CustomField.cs` | `Aperture.domain\Entities\CustomField.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\Feedback.cs` | `Aperture.domain\Entities\Feedback.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\Inquiry.cs` | `Aperture.domain\Entities\Inquiry.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\Inventory.cs` | `Aperture.domain\Entities\Inventory.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\Plan.cs` | `Aperture.domain\Entities\Plan.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\Product.cs` | `Aperture.domain\Entities\Product.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\ProductCategory.cs` | `Aperture.domain\Entities\ProductCategory.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\Purchase.cs` | `Aperture.domain\Entities\Purchase.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\Retention.cs` | `Aperture.domain\Entities\Retention.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\RetentionEmail.cs` | `Aperture.domain\Entities\RetentionEmail.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\StatusChange.cs` | `Aperture.domain\Entities\StatusChange.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\StockCountLog.cs` | `Aperture.domain\Entities\StockCountLog.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\SyncTracked.cs` | `Aperture.domain\Entities\SyncTracked.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| `Aperture.domain\entities\TenantSetting.cs` | `Aperture.domain\Entities\TenantSetting.cs` | Model (Entity) | `Aperture.Domain.Entities` | R2 |
| *(new in R3)* | `Aperture.domain\Models\Common\*.cs` (`Paged<T>`, `ListQuery`, `SortRequest`, `Actor`, `SyncStamp`) | Model (DTO) | `Aperture.Domain.Models.Common` | R3 |
| *(new in R3)* | `Aperture.domain\Models\{Auth,Customers,Interactions,Sales,Stock,Retention,Bi,Reports,Settings,StoreLists,Users,Branches,FollowUps,Home,Sync,Email,Master}\*.cs` (126 request/response models moved out of `Aperture.api`) | Model (DTO) | `Aperture.Domain.Models.<Feature>` | R3 |
| *(moved in R3 from `Aperture.api`)* | `Aperture.domain\Rules\{MobileNumber,UsernameRules,PlanRules,AppRoles,StatusRules,CustomFieldRules}.cs` | Model (Rules) | `Aperture.Domain.Rules` | R3 |
| *(new in R5)* | `Aperture.domain\Interfaces\I{Auth,Branch,Customer,Sales,Interaction,Stock,Retention,Email,Bi,Report,Risk,FollowUp,Home,Settings,StoreList,Sync,User,MasterTenant,MasterDashboard,Onboarding,TenantStatus}Repository.cs` | Model (Interfaces) | `Aperture.Domain.Interfaces` | R5 |

### 1.2 `Aperture.infrastructure` — DATABASE Layer

| Current Path | New Path | Layer | New Namespace | Phase |
|---|---|---|---|---|
| `Aperture.infrastructure\data\MasterCrmDbContext.cs` | `Aperture.infrastructure\Data\MasterCrmDbContext.cs` | Database (DbContext) | `Aperture.Infrastructure.Data` | R2 |
| `Aperture.infrastructure\data\TenantCrmDbContext.cs` | `Aperture.infrastructure\Data\TenantCrmDbContext.cs` | Database (DbContext) | `Aperture.Infrastructure.Data` | R2 |
| *(extracted in R2 from `MasterCrmDbContext`)* | `Aperture.infrastructure\Data\Configurations\Master\{Plan,Company,CompanyDatabase,ApplicationUser}Configuration.cs` | Database (EF Config) | `Aperture.Infrastructure.Data.Configurations.Master` | R2 |
| *(extracted in R2 from `TenantCrmDbContext`)* | `Aperture.infrastructure\Data\Configurations\Tenant\{Branch,Customer,CustomField,CustomerFieldValue,ProductCategory,Product,Inventory,Purchase,Inquiry,ComplaintType,Complaint,Feedback,StatusChange,StockCountLog,RetentionActionType,RetentionAction,EmailTemplate,EmailSend,GmailConnection,TenantSetting,CustomerRisk}Configuration.cs` | Database (EF Config) | `Aperture.Infrastructure.Data.Configurations.Tenant` | R2 |
| `Aperture.infrastructure\identity\ApplicationUser.cs` | `Aperture.infrastructure\Identity\ApplicationUser.cs` | Database (Identity) | `Aperture.Infrastructure.Identity` | R2 |
| `Aperture.infrastructure\services\ITenantDatabaseResolver.cs` | `Aperture.infrastructure\Tenancy\ITenantDatabaseResolver.cs` | Database (Tenancy) | `Aperture.Infrastructure.Tenancy` | R2 |
| `Aperture.infrastructure\services\ITenantDbContextFactory.cs` | `Aperture.infrastructure\Tenancy\ITenantDbContextFactory.cs` | Database (Tenancy) | `Aperture.Infrastructure.Tenancy` | R2 |
| `Aperture.infrastructure\services\TenantDatabaseInfo.cs` | `Aperture.infrastructure\Tenancy\TenantDatabaseInfo.cs` | Database (Tenancy) | `Aperture.Infrastructure.Tenancy` | R2 |
| `Aperture.infrastructure\services\TenantDatabaseResolver.cs` | `Aperture.infrastructure\Tenancy\TenantDatabaseResolver.cs` | Database (Tenancy) | `Aperture.Infrastructure.Tenancy` | R2 |
| `Aperture.infrastructure\services\TenantDbContextFactory.cs` | `Aperture.infrastructure\Tenancy\TenantDbContextFactory.cs` | Database (Tenancy) | `Aperture.Infrastructure.Tenancy` | R2 |
| `Aperture.infrastructure\services\SecretProtector.cs` | `Aperture.infrastructure\Security\SecretProtector.cs` | Database (Security) | `Aperture.Infrastructure.Security` | R2 |
| `Aperture.infrastructure\services\StoreClock.cs` | `Aperture.infrastructure\Time\StoreClock.cs` | Database (Time) | `Aperture.Infrastructure.Time` | R2 |
| `Aperture.infrastructure\Migrations\*.cs` (10 Master migrations + Designer + Snapshot = 21 files) | *(unchanged path)* | Database (Migrations) | `Aperture.Infrastructure.Migrations` | R2 |
| `Aperture.infrastructure\Migrations\TenantCrmDb\*.cs` (22 Tenant migrations + Designer + Snapshot = 45 files) | *(unchanged path)* | Database (Migrations) | `Aperture.Infrastructure.Migrations.TenantCrmDb` | R2 |
| *(new in R5)* | `Aperture.infrastructure\Repositories\{PagingExtensions,StockProcedures,*Repository}.cs` | Database (Repositories) | `Aperture.Infrastructure.Repositories` | R5 |

### 1.3 `Aperture.api` — CONTROLLER Layer

| Current Path | New Path | Layer | New Namespace | Phase |
|---|---|---|---|---|
| `Aperture.api\Program.cs` | `Aperture.api\Program.cs` (unchanged path; adds `AddControllers()` + `MapControllers()` in R4) | Startup | *(top-level)* | R2–R5 |
| `Aperture.api\Auth\AppClaims.cs` | `Aperture.api\Auth\AppClaims.cs` (`AppRoles` moves to `Aperture.Domain.Rules`; claims/policies/plan extension stay here) | Auth | `Aperture.Api.Auth` | R2–R3 |
| `Aperture.api\Auth\AuthEndpoints.cs` | Replaced by `Aperture.api\Controllers\Auth\AuthController.cs` + `Aperture.api\Services\AuthService.cs` | Controller / Service | `Aperture.Api.Controllers.Auth` / `Aperture.Api.Services` | R4 |
| `Aperture.api\Auth\BearerSecurityTransformer.cs` | `Aperture.api\Auth\BearerSecurityTransformer.cs` | Auth (OpenAPI) | `Aperture.Api.Auth` | R2 |
| `Aperture.api\Auth\IdentitySeeder.cs` | `Aperture.infrastructure\Identity\IdentitySeeder.cs` (DB seeding moves to infrastructure in R5) | Database (Seed) | `Aperture.Infrastructure.Identity` | R5 |
| `Aperture.api\Auth\PasswordGenerator.cs` | `Aperture.api\Auth\PasswordGenerator.cs` | Auth | `Aperture.Api.Auth` | R2 |
| `Aperture.api\Auth\TokenService.cs` | `Aperture.api\Auth\TokenService.cs` | Auth | `Aperture.Api.Auth` | R2 |
| `Aperture.api\Auth\UsernameRules.cs` | Split: pure formatting to `Aperture.domain\Rules\UsernameRules.cs`; async uniqueness check into `IUserRepository` | Model (Rules) / Repo | `Aperture.Domain.Rules` | R3, R5 |
| `Aperture.api\Diagnostics\RequestTimingMiddleware.cs` | `Aperture.api\Diagnostics\RequestTimingMiddleware.cs` | Diagnostics | `Aperture.Api.Diagnostics` | R2 |
| `Aperture.api\Diagnostics\SqlCommandCounter.cs` | `Aperture.api\Diagnostics\SqlCommandCounter.cs` (stays `DbCommandInterceptor` in Diagnostics or moves to Infrastructure if desired; no `DbContext` ref) | Diagnostics | `Aperture.Api.Diagnostics` | R2 |
| `Aperture.api\Endpoints\FoundationEndpoints.cs` | Replaced by `Aperture.api\Controllers\Master\FoundationController.cs` + `MasterTenantService` | Controller | `Aperture.Api.Controllers.Master` | R4 |
| `Aperture.api\Endpoints\MasterEndpoints.cs` | Replaced by `Aperture.api\Controllers\Master\{MasterTenants,MasterPlans,MasterDashboard}Controller.cs` | Controller | `Aperture.Api.Controllers.Master` | R4 |
| `Aperture.api\Endpoints\Tenant\BiEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\BiController.cs`; DTOs → `Domain\Models\Bi`; queries → `BiRepository` | Controller / Model / Repo | `Aperture.Api.Controllers.Tenant` | R3–R5 |
| `Aperture.api\Endpoints\Tenant\BiInsights.cs` | `Aperture.api\Services\BiInsights.cs` (pure insight text rules; or `Domain\Rules\BiInsights.cs` if no API deps) | Service / Rules | `Aperture.Api.Services` | R4 |
| `Aperture.api\Endpoints\Tenant\BiRecords.cs` | DTOs → `Domain\Models\Bi`; queries → `BiRepository` | Model / Repo | `Aperture.Infrastructure.Repositories` | R3, R5 |
| `Aperture.api\Endpoints\Tenant\BranchEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\BranchesController.cs` | Controller | `Aperture.Api.Controllers.Tenant` | R4 |
| `Aperture.api\Endpoints\Tenant\CustomerEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\CustomersController.cs`; DTOs → `Domain\Models\Customers` | Controller / Model | `Aperture.Api.Controllers.Tenant` | R3–R4 |
| `Aperture.api\Endpoints\Tenant\EmailEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\EmailController.cs` + `Aperture.api\Controllers\UnsubscribeController.cs` + `Aperture.api\Services\EmailService.cs`; DTOs → `Domain\Models\Email` | Controller / Service | `Aperture.Api.Controllers.Tenant` | R3–R5 |
| `Aperture.api\Endpoints\Tenant\FollowUpEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\FollowUpsController.cs`; DTOs → `Domain\Models\FollowUps` | Controller / Model | `Aperture.Api.Controllers.Tenant` | R3–R4 |
| `Aperture.api\Endpoints\Tenant\InteractionEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\{Inquiries,Complaints,Feedback,Interactions}Controller.cs`; DTOs → `Domain\Models\Interactions` | Controller / Model | `Aperture.Api.Controllers.Tenant` | R3–R4 |
| `Aperture.api\Endpoints\Tenant\ReportEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\ReportsController.cs` + `Aperture.api\Services\ReportService.cs` | Controller / Service | `Aperture.Api.Controllers.Tenant` | R4–R5 |
| `Aperture.api\Endpoints\Tenant\RetentionEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\RetentionController.cs`; DTOs → `Domain\Models\Retention` | Controller / Model | `Aperture.Api.Controllers.Tenant` | R3–R4 |
| `Aperture.api\Endpoints\Tenant\RiskEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\RiskController.cs` + `Aperture.api\Services\RiskService.cs`; DTOs → `Domain\Models\Retention` | Controller / Service | `Aperture.Api.Controllers.Tenant` | R3–R5 |
| `Aperture.api\Endpoints\Tenant\SalesEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\SalesController.cs`; DTOs → `Domain\Models\Sales` | Controller / Model | `Aperture.Api.Controllers.Tenant` | R3–R4 |
| `Aperture.api\Endpoints\Tenant\SettingsEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\SettingsController.cs` + `Aperture.api\Services\SettingsService.cs`; DTOs → `Domain\Models\Settings` | Controller / Service | `Aperture.Api.Controllers.Tenant` | R3–R5 |
| `Aperture.api\Endpoints\Tenant\StockEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\StockController.cs`; DTOs → `Domain\Models\Stock` | Controller / Model | `Aperture.Api.Controllers.Tenant` | R3–R4 |
| `Aperture.api\Endpoints\Tenant\StockProcedures.cs` | `Aperture.infrastructure\Repositories\StockProcedures.cs` | Database (SPs) | `Aperture.Infrastructure.Repositories` | R5 |
| `Aperture.api\Endpoints\Tenant\StoreListEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\StoreListsController.cs` + `Aperture.api\Services\StoreListService.cs`; DTOs → `Domain\Models\StoreLists` | Controller / Service | `Aperture.Api.Controllers.Tenant` | R3–R5 |
| `Aperture.api\Endpoints\Tenant\SyncEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\SyncController.cs` + `Aperture.api\Services\SyncService.cs`; DTOs → `Domain\Models\Sync` | Controller / Service | `Aperture.Api.Controllers.Tenant` | R3–R5 |
| `Aperture.api\Endpoints\Tenant\SyncStamp.cs` | `Aperture.domain\Models\Common\SyncStamp.cs` | Model (DTO) | `Aperture.Domain.Models.Common` | R3 |
| `Aperture.api\Endpoints\Tenant\TenantApi.cs` | Split: `Paged<T>`/`ListQuery`/`SortRequest`/`Actor` → `Domain\Models\Common`; `ToPagedAsync`/`ToPageItemsAsync` → `Infrastructure\Repositories\PagingExtensions.cs`; helpers → `Controllers\Tenant\TenantControllerBase.cs` + `Services\ServiceResult.cs` | Split across layers | Various | R3–R5 |
| `Aperture.api\Endpoints\Tenant\UserEndpoints.cs` | Replaced by `Aperture.api\Controllers\Tenant\UsersController.cs` + `Aperture.api\Services\UserService.cs`; DTOs → `Domain\Models\Users` | Controller / Service | `Aperture.Api.Controllers.Tenant` | R3–R5 |
| `Aperture.api\Reports\BiCharts.cs` | `Aperture.api\Reports\BiCharts.cs` | Reports | `Aperture.Api.Reports` | R2 |
| `Aperture.api\Reports\BiReport.cs` | `Aperture.api\Reports\BiReport.cs` (DB queries `AtRiskAsync`/`ActionsIn` moved to `ReportRepository` in R5) | Reports | `Aperture.Api.Reports` | R2, R5 |
| `Aperture.api\Reports\OperationalReport.cs` | `Aperture.api\Reports\OperationalReport.cs` (takes model data from `ReportService`, no `DbContext`) | Reports | `Aperture.Api.Reports` | R2, R5 |
| `Aperture.api\Reports\WindowsFontResolver.cs` | `Aperture.api\Reports\WindowsFontResolver.cs` | Reports | `Aperture.Api.Reports` | R2 |
| `Aperture.api\Services\BiService.cs` | `Aperture.api\Services\BiService.cs` (DB queries → `BiRepository` in R5) | Service | `Aperture.Api.Services` | R2, R5 |
| `Aperture.api\Services\BranchService.cs` | `Aperture.api\Services\BranchService.cs` (DTOs → `Domain\Models\Branches`; DB → `BranchRepository`) | Service | `Aperture.Api.Services` | R2–R5 |
| `Aperture.api\Services\CustomerService.cs` | `Aperture.api\Services\CustomerService.cs` (DB → `CustomerRepository`) | Service | `Aperture.Api.Services` | R2, R5 |
| `Aperture.api\Services\Email\EmailComposer.cs` | `Aperture.api\Services\Email\EmailComposer.cs` | Service | `Aperture.Api.Services.Email` | R2 |
| `Aperture.api\Services\Email\GmailClient.cs` | `Aperture.api\Services\Email\GmailClient.cs` | Service | `Aperture.Api.Services.Email` | R2 |
| `Aperture.api\Services\FollowUpService.cs` | `Aperture.api\Services\FollowUpService.cs` (DB → `FollowUpRepository`) | Service | `Aperture.Api.Services` | R2, R5 |
| `Aperture.api\Services\HomeService.cs` | `Aperture.api\Services\HomeService.cs` (route → `HomeController`; DB → `HomeRepository`) | Service | `Aperture.Api.Services` | R2–R5 |
| `Aperture.api\Services\InteractionService.cs` | `Aperture.api\Services\InteractionService.cs` (DB → `InteractionRepository`) | Service | `Aperture.Api.Services` | R2, R5 |
| `Aperture.api\Services\MasterDashboardService.cs` | `Aperture.api\Services\MasterDashboardService.cs` (DTOs → `Domain\Models\Master`; DB → `MasterDashboardRepository`) | Service | `Aperture.Api.Services` | R2–R5 |
| `Aperture.api\Services\MasterTenantService.cs` | `Aperture.api\Services\MasterTenantService.cs` (DTOs → `Domain\Models\Master`; DB → `MasterTenantRepository`) | Service | `Aperture.Api.Services` | R2–R5 |
| `Aperture.api\Services\MobileNumber.cs` | `Aperture.domain\Rules\MobileNumber.cs` | Model (Rules) | `Aperture.Domain.Rules` | R3 |
| `Aperture.api\Services\OnboardingService.cs` | `Aperture.api\Services\OnboardingService.cs` (DTOs → `Domain\Models\Master`; DB/SQL → `OnboardingRepository`) | Service | `Aperture.Api.Services` | R2–R5 |
| `Aperture.api\Services\RetentionService.cs` | `Aperture.api\Services\RetentionService.cs` (DB → `RetentionRepository`) | Service | `Aperture.Api.Services` | R2, R5 |
| `Aperture.api\Services\SalesService.cs` | `Aperture.api\Services\SalesService.cs` (DB/SPs → `SalesRepository`) | Service | `Aperture.Api.Services` | R2, R5 |
| `Aperture.api\Services\StockService.cs` | `Aperture.api\Services\StockService.cs` (DB/SPs → `StockRepository`) | Service | `Aperture.Api.Services` | R2, R5 |
| `Aperture.api\Services\TenantStatusGuard.cs` | `Aperture.api\Auth\TenantStatusActionFilter.cs` (MVC `IAsyncActionFilter` calling `ITenantStatusRepository`) | Auth (Filter) | `Aperture.Api.Auth` | R4–R5 |
| `Aperture.api\Services\TenantWarmUp.cs` | `Aperture.infrastructure\Tenancy\TenantWarmUp.cs` (DB pool warm-up belongs in infrastructure) | Database (Tenancy) | `Aperture.Infrastructure.Tenancy` | R5 |
| *(new in R4)* | `Aperture.api\Controllers\PingController.cs` | Controller | `Aperture.Api.Controllers` | R4 |
| *(new in R4)* | `Aperture.api\Controllers\UnsubscribeController.cs` | Controller | `Aperture.Api.Controllers` | R4 |
| *(new in R4)* | `Aperture.api\Controllers\Tenant\TenantControllerBase.cs` | Controller (Base) | `Aperture.Api.Controllers.Tenant` | R4 |

---

## 2. Controller Map (All 104 Registered Routes)

Every route from `r0\routes.txt` is accounted for below (103 controller actions + `GET openapi/{documentName}.json` kept in `Program.cs` under `IsDevelopment()`).
All controllers under `Controllers\Tenant\` inherit from `TenantControllerBase` (`[ApiController]`, `[Authorize(Policy = Policies.TenantUser)]`, `[ServiceFilter(typeof(TenantStatusActionFilter))]`).

### 2.1 Public & Auth Controllers

- **`PingController`** — Health check for client offline detection (infrastructure support).
- **`UnsubscribeController`** — Public promo-email opt-out page (UC-07 / RET-04).
- **`AuthController`** — User sign-in, current-user identity, and password change (UC-01, LF-R6, LF-R7).

| Method | Route | Controller.Action | Policy | Filters / Metadata | Current `file:line` |
|---|---|---|---|---|---|
| GET | `openapi/{documentName}.json` | *(Program.cs `MapOpenApi`)* | `anonymous` | `IsDevelopment()`, `AllowAnonymous` | `Program.cs:164` |
| GET | `ping` | `PingController.Ping` | `anonymous` | `[AllowAnonymous]` | `Program.cs:181` |
| GET | `unsubscribe` | `UnsubscribeController.UnsubscribeGet` | `anonymous` | `[AllowAnonymous]`, returns `text/html` | `Endpoints\Tenant\EmailEndpoints.cs:369` |
| POST | `unsubscribe` | `UnsubscribeController.UnsubscribePost` | `anonymous` | `[AllowAnonymous]`, `[IgnoreAntiforgeryToken]`, returns `text/html` | `Endpoints\Tenant\EmailEndpoints.cs:370` |
| POST | `auth/login` | `AuthController.Login` | `anonymous` | `[AllowAnonymous]`, uncompressed (`/auth` path rule), Tag `Auth` | `Auth\AuthEndpoints.cs:37` |
| POST | `auth/change-password` | `AuthController.ChangePassword` | `authenticated` | `[Authorize]`, Tag `Auth` | `Auth\AuthEndpoints.cs:114` |
| GET | `auth/me` | `AuthController.Me` | `authenticated` | `[Authorize]` (fallback), Tag `Auth` | `Auth\AuthEndpoints.cs:139` |

### 2.2 Master Controllers (`Controllers\Master\`)

- **`FoundationController`** — Legacy Super Admin direct creation of company & tenant database records (UC-09).
- **`MasterPlansController`** — Lists subscription plans for Super Admin (UC-09, LF-R6).
- **`MasterTenantsController`** — Super Admin tenant list, detail, onboarding, plan/subscription updates, suspend & reactivate (UC-09, LF-R4, LF-R6, LF-R7).
- **`MasterDashboardController`** — Super Admin platform-wide BI metrics from Master DB only (UC-10, LF-R5).

| Method | Route | Controller.Action | Policy | Filters / Metadata | Current `file:line` |
|---|---|---|---|---|---|
| POST | `companies` | `FoundationController.CreateCompany` | `SuperAdmin` | Tag `Master` | `Endpoints\FoundationEndpoints.cs:45` |
| POST | `company-databases` | `FoundationController.CreateCompanyDatabase` | `SuperAdmin` | Tag `Master` | `Endpoints\FoundationEndpoints.cs:82` |
| GET | `master/plans` | `MasterPlansController.List` | `SuperAdmin` | Tag `Master` | `Endpoints\MasterEndpoints.cs:16` |
| GET | `master/tenants` | `MasterTenantsController.List` | `SuperAdmin` | Tag `Master` | `Endpoints\MasterEndpoints.cs:19` |
| GET | `master/tenants/{id:int}` | `MasterTenantsController.Get` | `SuperAdmin` | Tag `Master` | `Endpoints\MasterEndpoints.cs:23` |
| POST | `master/tenants` | `MasterTenantsController.Onboard` | `SuperAdmin` | Tag `Master` | `Endpoints\MasterEndpoints.cs:30` |
| PUT | `master/tenants/{id:int}/plan` | `MasterTenantsController.ChangePlan` | `SuperAdmin` | Tag `Master` | `Endpoints\MasterEndpoints.cs:33` |
| PUT | `master/tenants/{id:int}/subscription` | `MasterTenantsController.ChangeSubscription` | `SuperAdmin` | Tag `Master` | `Endpoints\MasterEndpoints.cs:36` |
| POST | `master/tenants/{id:int}/suspend` | `MasterTenantsController.Suspend` | `SuperAdmin` | Tag `Master` | `Endpoints\MasterEndpoints.cs:39` |
| POST | `master/tenants/{id:int}/reactivate` | `MasterTenantsController.Reactivate` | `SuperAdmin` | Tag `Master` | `Endpoints\MasterEndpoints.cs:42` |
| GET | `master/dashboard` | `MasterDashboardController.Get` | `SuperAdmin` | Tag `Master` | `Endpoints\MasterEndpoints.cs:45` |

### 2.3 Tenant Controllers (`Controllers\Tenant\`)

All routes below carry `TenantStatusActionFilter` (replacing `TenantStatusGuard.Filter`) and `Policies.TenantUser` via `TenantControllerBase`.

- **`HomeController`** — Role-aware Home workspace payload in one request (UC-02, UC-03, UC-04, UC-07).
- **`FollowUpsController`** — Daily follow-ups queue and badge counts (UC-02, UC-07, UC-12).
- **`CustomersController`** — Customer profiles, picker list, mobile lookup, timeline history, create/edit/deactivate/reactivate (UC-03).
- **`SalesController`** — Sales by receipt, next receipt number, detail, record, and void (UC-04, UC-12).
- **`StockController`** — Item availability, waitlists, stock counts, item detail/history/create (UC-12).
- **`InquiriesController`** — Customer inquiries list, Kanban board, detail, create, and status transitions (UC-02, UC-12).
- **`ComplaintsController`** — Customer complaints list, detail, create, and role-gated status/resolution updates (UC-02).
- **`FeedbackController`** — Customer ratings/feedback list, detail, and create (UC-02).
- **`InteractionsController`** — Unified interaction log and status-change audit trail (UC-02).
- **`RetentionController`** — Retention action types, assignees, actions list/detail/create, and outcome recording (UC-07, UC-11).
- **`RiskController`** — At-risk and lost customer list from `vw_CustomerRisk` (UC-07).
- **`EmailController`** — Gmail OAuth connection, promo settings/templates, eligibility, preview, send, retry, and send history (UC-07).
- **`BiController`** — Strategic BI summary (7 KPIs + 6 graphs) and graph drill-down records (UC-06).
- **`ReportsController`** — Locked PDF operational and BI reports plus preview counts (UC-05).
- **`BranchesController`** — Multi-branch CRUD for Premium stores (UC-08, LF-R1).
- **`StoreListsController`** — Store-defined product/service categories, complaint types, and custom customer fields (UC-11).
- **`SettingsController`** — Store operational, risk-model, and promo thresholds (UC-11, UC-07).
- **`UsersController`** — Store user directory, create, edit, username suggestion, disable/enable (UC-01, UC-08).
- **`SyncController`** — Offline queue batch upload with idempotent `ClientRowId` handling (UC-02, UC-03, UC-04).

| Method | Route | Controller.Action | Policy | Filters / Metadata | Current `file:line` |
|---|---|---|---|---|---|
| GET | `tenant/home` | `HomeController.Get` | `TenantUser` | `TenantStatusFilter` | `Services\HomeService.cs:95` |
| GET | `tenant/follow-ups` | `FollowUpsController.Get` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\FollowUpEndpoints.cs:33` |
| GET | `tenant/customers` | `CustomersController.List` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\CustomerEndpoints.cs:57` |
| GET | `tenant/customers/picks` | `CustomersController.Picks` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\CustomerEndpoints.cs:64` |
| GET | `tenant/customers/by-mobile/{n}` | `CustomersController.ByMobile` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\CustomerEndpoints.cs:67` |
| GET | `tenant/customers/{id:int}/history` | `CustomersController.History` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\CustomerEndpoints.cs:70` |
| GET | `tenant/customers/{id:int}` | `CustomersController.Get` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\CustomerEndpoints.cs:74` |
| POST | `tenant/customers` | `CustomersController.Create` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\CustomerEndpoints.cs:77` |
| PUT | `tenant/customers/{id:int}` | `CustomersController.Update` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\CustomerEndpoints.cs:80` |
| POST | `tenant/customers/{id:int}/deactivate` | `CustomersController.Deactivate` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\CustomerEndpoints.cs:83` |
| POST | `tenant/customers/{id:int}/reactivate` | `CustomersController.Reactivate` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\CustomerEndpoints.cs:86` |
| POST | `tenant/sales` | `SalesController.Create` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\SalesEndpoints.cs:64` |
| GET | `tenant/sales` | `SalesController.List` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\SalesEndpoints.cs:67` |
| GET | `tenant/sales/next-receipt` | `SalesController.NextReceipt` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\SalesEndpoints.cs:72` |
| GET | `tenant/sales/{receiptNo}` | `SalesController.Get` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\SalesEndpoints.cs:75` |
| POST | `tenant/sales/{receiptNo}/void` | `SalesController.Void` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\SalesEndpoints.cs:78` |
| GET | `tenant/availability` | `StockController.Availability` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StockEndpoints.cs:32` |
| GET | `tenant/items/{id:int}/waitlist` | `StockController.Waitlist` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StockEndpoints.cs:37` |
| POST | `tenant/waitlist/{inquiryId:int}/status` | `StockController.UpdateWaitlistStatus` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StockEndpoints.cs:41` |
| POST | `tenant/stock-count` | `StockController.RecordStockCount` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StockEndpoints.cs:44` |
| GET | `tenant/items/{id:int}` | `StockController.GetItem` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StockEndpoints.cs:47` |
| GET | `tenant/items/{id:int}/history` | `StockController.ItemHistory` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StockEndpoints.cs:50` |
| POST | `tenant/items` | `StockController.CreateItem` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StockEndpoints.cs:53` |
| GET | `tenant/inquiries` | `InquiriesController.List` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:43` |
| GET | `tenant/inquiries/board` | `InquiriesController.Board` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:48` |
| GET | `tenant/inquiries/{id:int}` | `InquiriesController.Get` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:71` |
| POST | `tenant/inquiries` | `InquiriesController.Create` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:57` |
| PUT | `tenant/inquiries/{id:int}/status` | `InquiriesController.UpdateStatus` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:60` |
| GET | `tenant/complaints` | `ComplaintsController.List` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:63` |
| GET | `tenant/complaints/{id:int}` | `ComplaintsController.Get` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:68` |
| POST | `tenant/complaints` | `ComplaintsController.Create` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:74` |
| PUT | `tenant/complaints/{id:int}/status` | `ComplaintsController.UpdateStatus` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:77` |
| GET | `tenant/feedback` | `FeedbackController.List` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:80` |
| GET | `tenant/feedback/{id:int}` | `FeedbackController.Get` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:85` |
| POST | `tenant/feedback` | `FeedbackController.Create` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:91` |
| GET | `tenant/interactions` | `InteractionsController.List` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:52` |
| GET | `tenant/interactions/{kind}/{id:int}/changes` | `InteractionsController.StatusChanges` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\InteractionEndpoints.cs:88` |
| GET | `tenant/retention/action-types` | `RetentionController.ListActionTypes` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\RetentionEndpoints.cs:27` |
| POST | `tenant/retention/action-types` | `RetentionController.CreateActionType` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\RetentionEndpoints.cs:30` |
| PUT | `tenant/retention/action-types/{id:int}` | `RetentionController.UpdateActionType` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\RetentionEndpoints.cs:33` |
| GET | `tenant/retention/assignees` | `RetentionController.Assignees` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\RetentionEndpoints.cs:36` |
| GET | `tenant/retention/actions` | `RetentionController.ListActions` | `TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\RetentionEndpoints.cs:39` |
| GET | `tenant/retention/actions/{id:int}` | `RetentionController.GetAction` | `TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\RetentionEndpoints.cs:44` |
| POST | `tenant/retention/actions` | `RetentionController.CreateAction` | `TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\RetentionEndpoints.cs:47` |
| POST | `tenant/retention/actions/{id:int}/outcome` | `RetentionController.RecordOutcome` | `TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\RetentionEndpoints.cs:50` |
| GET | `tenant/risk` | `RiskController.List` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\RiskEndpoints.cs:28` |
| GET | `tenant/email/status` | `EmailController.Status` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\EmailEndpoints.cs:60` |
| POST | `tenant/email/connect/start` | `EmailController.ConnectStart` | `AdminClient+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\EmailEndpoints.cs:70` |
| POST | `tenant/email/connect/finish` | `EmailController.ConnectFinish` | `AdminClient+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\EmailEndpoints.cs:81` |
| DELETE | `tenant/email/connect` | `EmailController.Disconnect` | `AdminClient+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\EmailEndpoints.cs:107` |
| PUT | `tenant/email/settings` | `EmailController.UpdateSettings` | `AdminClient+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\EmailEndpoints.cs:126` |
| GET | `tenant/email/templates` | `EmailController.ListTemplates` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\EmailEndpoints.cs:141` |
| POST | `tenant/email/templates` | `EmailController.CreateTemplate` | `AdminClient+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\EmailEndpoints.cs:151` |
| PUT | `tenant/email/templates/{id:int}` | `EmailController.UpdateTemplate` | `AdminClient+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\EmailEndpoints.cs:164` |
| GET | `tenant/email/recipients` | `EmailController.Recipients` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\EmailEndpoints.cs:179` |
| POST | `tenant/email/preview` | `EmailController.Preview` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\EmailEndpoints.cs:190` |
| POST | `tenant/email/send` | `EmailController.Send` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\EmailEndpoints.cs:209` |
| POST | `tenant/email/sends/{id:int}/retry` | `EmailController.RetrySend` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\EmailEndpoints.cs:301` |
| GET | `tenant/email/sends` | `EmailController.ListSends` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\EmailEndpoints.cs:328` |
| GET | `tenant/bi/summary` | `BiController.Summary` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\BiEndpoints.cs:93` |
| GET | `tenant/bi/graphs/{n:int}/records` | `BiController.GraphRecords` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\BiEndpoints.cs:121` |
| GET | `tenant/reports/operational` | `ReportsController.OperationalPdf` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, returns `application/pdf` | `Endpoints\Tenant\ReportEndpoints.cs:16` |
| GET | `tenant/reports/operational/preview` | `ReportsController.OperationalPreview` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\ReportEndpoints.cs:34` |
| GET | `tenant/reports/bi` | `ReportsController.BiPdf` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, Standard+ gate, `application/pdf` | `Endpoints\Tenant\ReportEndpoints.cs:73` |
| GET | `tenant/reports/bi/preview` | `ReportsController.BiPreview` | `ManagerOrAdmin+TenantUser` | `TenantStatusFilter`, Standard+ gate | `Endpoints\Tenant\ReportEndpoints.cs:91` |
| GET | `tenant/branches` | `BranchesController.List` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\BranchEndpoints.cs:13` |
| POST | `tenant/branches` | `BranchesController.Create` | `AdminClient+TenantUser` | `TenantStatusFilter`, Premium gate | `Endpoints\Tenant\BranchEndpoints.cs:18` |
| PUT | `tenant/branches/{id:int}` | `BranchesController.Update` | `AdminClient+TenantUser` | `TenantStatusFilter`, Premium gate | `Endpoints\Tenant\BranchEndpoints.cs:22` |
| GET | `tenant/categories` | `StoreListsController.ListCategories` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StoreListEndpoints.cs:27` |
| POST | `tenant/categories` | `StoreListsController.CreateCategory` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StoreListEndpoints.cs:37` |
| PUT | `tenant/categories/{id:int}` | `StoreListsController.UpdateCategory` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StoreListEndpoints.cs:50` |
| GET | `tenant/complaint-types` | `StoreListsController.ListComplaintTypes` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StoreListEndpoints.cs:65` |
| POST | `tenant/complaint-types` | `StoreListsController.CreateComplaintType` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StoreListEndpoints.cs:75` |
| PUT | `tenant/complaint-types/{id:int}` | `StoreListsController.UpdateComplaintType` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StoreListEndpoints.cs:89` |
| GET | `tenant/custom-fields` | `StoreListsController.ListCustomFields` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StoreListEndpoints.cs:105` |
| POST | `tenant/custom-fields` | `StoreListsController.CreateCustomField` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StoreListEndpoints.cs:115` |
| PUT | `tenant/custom-fields/{id:int}` | `StoreListsController.UpdateCustomField` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\StoreListEndpoints.cs:134` |
| GET | `tenant/settings` | `SettingsController.Get` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\SettingsEndpoints.cs:72` |
| PUT | `tenant/settings` | `SettingsController.Update` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\SettingsEndpoints.cs:78` |
| GET | `tenant/users` | `UsersController.List` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\UserEndpoints.cs:53` |
| POST | `tenant/users` | `UsersController.Create` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\UserEndpoints.cs:89` |
| PUT | `tenant/users/{id}` | `UsersController.Update` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\UserEndpoints.cs:131` |
| GET | `tenant/users/suggest-username` | `UsersController.SuggestUsername` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\UserEndpoints.cs:180` |
| POST | `tenant/users/{id}/disable` | `UsersController.Disable` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\UserEndpoints.cs:183` |
| POST | `tenant/users/{id}/enable` | `UsersController.Enable` | `AdminClient+TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\UserEndpoints.cs:186` |
| POST | `tenant/sync` | `SyncController.Sync` | `TenantUser` | `TenantStatusFilter` | `Endpoints\Tenant\SyncEndpoints.cs:46` |

*(Count check: 7 Public/Auth + 11 Master + 86 Tenant = **104 routes**, matching `r0\routes.txt` 1:1.)*

---

## 3. Repository Map (All DB-Touching Code Out of `Aperture.api`)

Rules enforced in R5:
- Repository interfaces live in `Aperture.domain\Interfaces\` and **never return `IQueryable`**.
- Every repository receives `ITenantDbContextFactory` (for tenant repos) or `MasterCrmDbContext` / `UserManager<ApplicationUser>` (for master/identity repos) and keeps the **exact same number of DbContexts, SQL statements, and transactions** as R0.
- A transaction **never spans two repositories**; multi-table transactional use cases live in a single repository method.

| Group (R5 commit) | Current Source & Methods | Target Interface & Repository | Methods & Preserved Transactions / Contexts |
|---|---|---|---|
| **R5a — Store lists, settings, branches, users** | `StoreListEndpoints` (categories, complaint-types, custom-fields GET/POST/PUT) | `IStoreListRepository` / `StoreListRepository` | `ListCategoriesAsync`, `SaveCategoryAsync`, `ListComplaintTypesAsync`, `SaveComplaintTypeAsync`, `ListCustomFieldsAsync`, `SaveCustomFieldAsync` (1 context each, no explicit tx) |
| **R5a** | `SettingsEndpoints` (`GetAsync`, GET/PUT `/settings`) | `ISettingsRepository` / `SettingsRepository` | `GetAsync` (with `IMemoryCache`), `UpdateAsync` (1 context, invalidates `settings:{companyId}` cache) |
| **R5a** | `BranchService` (`ListAsync`, `CreateAsync`, `UpdateAsync`), `TenantApi.ResolveBranchScopeAsync` / `ResolveBranchNameAsync` | `IBranchRepository` / `BranchRepository` | `ListAsync` (tenant + master user counts), `CreateAsync`, `UpdateAsync`, `ExistsAsync`, `GetNameAsync` |
| **R5a** | `UserEndpoints` (GET/POST/PUT/disable/enable/suggest-username, `WithRole`), `UsernameRules.FirstFreeAsync`, `AuthEndpoints` (login, change-password) | `IUserRepository` / `UserRepository`, `IAuthRepository` / `AuthRepository` | `ListUsersAsync` (master + tenant branch names), `CreateUserAsync`, `UpdateUserAsync`, `SetActiveAsync`, `SuggestUsernameAsync`; `FindForLoginAsync`, `CheckPasswordAndStampSignInAsync`, `ChangePasswordAsync` |
| **R5b — Customers, interactions, follow-ups, home** | `CustomerService` (`ListAsync`, `PicksAsync`, `ByMobileAsync`, `HistoryAsync`, `GetDetailAsync`, `UpdateAsync`, `SetActiveAsync`, `SaveCustomerAsync`, `DetailAsync`, `BuildDetailAsync`, `CodeSeries.ReadAsync`) | `ICustomerRepository` / `CustomerRepository` | `ListAsync` (2 parallel contexts for COUNT+page, matching R0), `PicksAsync`, `FindByMobileAsync`, `GetHistoryAsync`, `GetDetailAsync` (parallel contexts for detail+history+pending action), `CreateWithFieldsAsync` (explicit tx: `BeginTransactionAsync`), `UpdateWithFieldsAsync` (explicit tx: `BeginTransactionAsync`), `SetActiveAsync` |
| **R5b** | `InteractionService` (`SaveInquiryAsync`, `SaveComplaintAsync`, `SaveFeedbackAsync`, `ListInquiriesAsync`, `BoardAsync`, `ListInteractionsAsync`, `UpdateInquiryStatusAsync`, `ListComplaintsAsync`, `GetComplaintAsync`, `GetInquiryAsync`, `UpdateComplaintStatusAsync`, `ListFeedbackAsync`, `GetFeedbackAsync`, `StatusChangesAsync`) | `IInteractionRepository` / `InteractionRepository` | 1:1 methods for inquiry/complaint/feedback/interaction list, board, detail, create, status-change update (writes entity + `StatusChanges` in one `SaveChangesAsync`), and `ListStatusChangesAsync` |
| **R5b** | `FollowUpService` (`CountsAsync`, `PageAsync`, `ComplaintPageAsync`, `ReadyPageAsync`, `InquiryPageAsync`, `DuePageAsync`) | `IFollowUpRepository` / `FollowUpRepository` | `GetCountsAsync`, `GetPageAsync` (keeps 2-context parallel pattern for full page) |
| **R5b** | `HomeService.BuildAsync` | `IHomeRepository` / `HomeRepository` | `BuildHomeDataAsync` (keeps **3 parallel DbContexts** — PERF-06 — for counts, needs-today lists, and today/month sales) |
| **R5c — Sales, stock, sync** | `SalesService` (`ListAsync`, `GetNextReceiptAsync`, `GetDetailAsync`, `VoidAsync`, `SaveSaleAsync`, `MonthSalesAsync`, `NextReceiptNoAsync` raw SQL) + `StockProcedures` | `ISalesRepository` / `SalesRepository` (+ `StockProcedures` in Infrastructure) | `ListAsync` (2 contexts for totals+page), `NextReceiptNoAsync` (raw `SqlQuery<int>`), `GetDetailAsync`, `RecordSaleAsync` (**`IsolationLevel.Serializable` tx** + `usp_RecordPurchase` + optional inquiry `ConvertedReceiptNo` update), `VoidReceiptAsync` (**`IsolationLevel.ReadCommitted` tx** + `usp_VoidPurchase` per line) |
| **R5c** | `StockService` (`AvailabilityAsync`, `WaitlistAsync`, `UpdateWaitlistStatusAsync`, `RecordStockCountAsync`, `GetItemAsync`, `ItemHistoryAsync`, `CreateItemAsync`) | `IStockRepository` / `StockRepository` | `ListAvailabilityAsync`, `ListWaitlistAsync`, `UpdateWaitlistStatusAsync`, `RecordStockCountAsync` (`usp_SetStockCount` + `StockCountLogs`), `GetItemAsync`, `GetItemHistoryAsync`, `CreateItemAsync` (`Products` + `usp_SetStockCount` + `StockCountLogs`) |
| **R5c** | `SyncEndpoints` (`Batch.ReadAsync`, `SaveOneAsync`, `FindAsync` across customers/inquiries/complaints/feedback/sales) | `ISyncRepository` / `SyncRepository` | `PrefetchBatchAsync`, `SyncBatchAsync` (keeps lane ordering, deadlock retry, and per-item reuse of the same transactional DB writes for customers/interactions/sales without crossing repo tx boundaries) |
| **R5d — BI, risk, reports, retention, email** | `BiService` (`BuildAsync`, `KpisAsync`, `GraphsAsync`, `RiskAsync`, `MostAskedAsync`, `OpenInCategoryAsync`, `PeopleAsync`), `BiEndpoints` (`InquiryTopicsAsync`, `ReceiptsAsync`), `BiRecords.GetAsync` | `IBiRepository` / `BiRepository` | `LoadBiFactsAsync` (keeps exact parallel DbContext batching & 18/20 stmt count), `GetGraphRecordsAsync` |
| **R5d** | `RiskEndpoints` (GET `/risk` querying `vw_CustomerRisk`) | `IRiskRepository` / `RiskRepository` | `ListAtRiskAsync` (keeps 2 parallel contexts for counts + paged rows) |
| **R5d** | `ReportEndpoints` + `BiReport` (`AtRiskAsync`, `ActionsIn`) + `OperationalReport` queries | `IReportRepository` / `ReportRepository` | `GetOperationalPreviewAsync`, `LoadOperationalDataAsync`, `GetBiPreviewAsync`, `LoadBiReportDataAsync` (PDF builders receive pure models only) |
| **R5d** | `RetentionService` (action-types CRUD, assignees from Master, actions list/detail/create/outcome) | `IRetentionRepository` / `RetentionRepository` | `ListActionTypesAsync`, `CreateActionTypeAsync`, `UpdateActionTypeAsync`, `ListAssigneesAsync` (Master), `ListActionsAsync`, `GetActionAsync`, `CreateActionAsync`, `RecordOutcomeAsync` |
| **R5d** | `EmailEndpoints` (status, connect/finish, disconnect, settings, templates, recipients, preview, send, retry, sends, unsubscribe) | `IEmailRepository` / `EmailRepository` | `GetStatusDataAsync`, `SaveConnectionAsync`, `DeleteConnectionAsync`, `UpdatePromoSettingsAsync`, `ListTemplatesAsync`, `SaveTemplateAsync`, `LoadEligibilityAsync`, `ReserveSendBatchAsync` (**tx + `EXEC sp_getapplock @Resource = N'email-send'`**), `UpdateSendOutcomeAsync`, `MarkConnectionExpiredAsync`, `ListSendsAsync`, `UnsubscribeByTokenAsync` |
| **R5e — Master, onboarding, status guard, seeding** | `MasterTenantService`, `FoundationEndpoints`, `MasterDashboardService`, `OnboardingService` (`SqlConnection` + `MigrateAsync` + `EnsureTenantDefaultsAsync`), `TenantStatusGuard`, `IdentitySeeder`, `TenantWarmUp` | `IMasterTenantRepository`, `IMasterDashboardRepository`, `IOnboardingRepository`, `ITenantStatusRepository` (plus `IdentitySeeder` & `TenantWarmUp` in Infrastructure) | All Master queries, `OnboardingRepository.ProvisionModeBAsync` (`SqlConnection` connectivity test + `TenantCrmDbContext.Database.MigrateAsync()` + default seed + Master registration), `TenantStatusRepository.IsAllowedAsync` (cached 60s), `Program.cs` `protect-tenant-credentials` via repository/infrastructure helper |

---

## 4. Database Review (D1–D14 + New Findings D16–D17; D15 Already Approved for R1b)

*(Evidence collected read-only from live `MasterCrm`, `TenantA_Aperture`, `TenantB_Aperture`, and `TenantC_Aperture` on 2026-12-12. Zero personal data included.)*

### D1 — Split `Receipts` header from `Purchases` lines
- **Tables & columns:** `Purchases` (`ReceiptNo`, `CustomerId`, `BranchId`, `PurchaseDate`, `PaymentMethod`, `CreatedBy`, `CreatedByName`, `CreatedAt`) repeated on every line of a multi-item receipt.
- **Rule broken:** **2NF / 3NF** — receipt-level attributes depend on the receipt (`ReceiptNo`), not on the line item (`PurchaseId`). `Purchases.ReceiptNo` is also nullable (`nvarchar(30) NULL`).
- **Evidence:**
  - Tenant A: 221 lines (214 active, 7 voided), 221 receipts, 0 multi-line, **0 conflicts, 0 partial voids**.
  - Tenant B: 1,676 lines (1,665 active, 11 voided), 1,104 receipts, **459 multi-line receipts** (up to 4 lines/receipt), **0 conflicts, 0 partial voids**.
  - Tenant C: 682 lines (671 active, 11 voided), 425 receipts, **195 multi-line receipts** (up to 4 lines/receipt), **0 conflicts, 0 partial voids**.
  - Total: **654 multi-line receipts** duplicating header attributes; **0 data conflicts** anywhere.
  - Current timings (R0 baseline): Customer list warm median **496 ms** (`Check-TenantCache`); Customer panel median **970 ms** (`Check-CustomerPanel`).
- **Fix:** Add a **`Receipts`** header table (`ReceiptId PK`, `BranchId FK`, `CustomerId FK`, `ReceiptNo NOT NULL UNIQUE`, `PurchaseDate date NOT NULL`, `PaymentMethod NOT NULL`, `CreatedAt`, `CreatedBy`, `ClientRowId`, `SyncedAt`). Keep **`Purchases`** as the line table with `ReceiptId FK NOT NULL` so `SELECT COUNT(*) FROM dbo.Purchases WHERE IsVoided = 0` remains **214 / 1,665 / 671** (200+ proof intact). Voids stay per line (`IsVoided`, `VoidReason`, `VoidNote`, `VoidedAt`, `VoidedBy` on `Purchases`), matching today's behavior and `usp_VoidPurchase`. Keep `Purchases.CustomerId`/`BranchId` only if needed for `vw_CustomerRisk` perf? Better: remove redundant `CustomerId`/`BranchId`/`ReceiptNo`/`PurchaseDate`/`PaymentMethod` from `Purchases` in R7 contract and index `Receipts(CustomerId, PurchaseDate)` + `Purchases(ReceiptId, IsVoided) INCLUDE (Amount)` so customer list and panel timings stay within R0 baseline (measured in R6 & R7).
- **Steps:**
  - *Expand (R6):* Create `Receipts`, add nullable `Purchases.ReceiptId` FK -> `Receipts`, add `IX_Receipts_CustomerId_PurchaseDate` and `UQ_Receipts_ReceiptNo`.
  - *Backfill (R6):* Insert one `Receipts` row per distinct `ReceiptNo` (asserting 0 conflicts on `CustomerId`, `BranchId`, `PurchaseDate`, `PaymentMethod`, `CreatedBy`), set `Purchases.ReceiptId`, reconcile total line counts and `SUM(Amount)` per receipt = 0 diff. Update `usp_RecordPurchase`, `usp_VoidPurchase`, `vw_CustomerRisk`, and repositories (dual-writing old `Purchases` columns until R7).
  - *Contract (R7):* Make `Purchases.ReceiptId NOT NULL`; drop redundant header columns (`ReceiptNo`, `CustomerId`, `BranchId`, `PurchaseDate`, `PaymentMethod`, `CreatedBy`, `CreatedByName`) from `Purchases` (keeping `ItemName` as deliberate point-in-time snapshot); update views/procs to join `Receipts`.
- **API effect:** **None** (exact same JSON shape for `/tenant/sales`, `/tenant/sales/{receiptNo}`, `/tenant/customers/{id}`, `/tenant/bi/summary`).
- **Seed effect:** Update `make_seed_tenant{A,B,C}.py` to emit `Receipts` before `Purchases`; prove by reseeding Tenant C.
- **Risk & size:** **Medium risk, Large size** (touches `SalesRepository`, `CustomerRepository`, `BiRepository`, `ReportRepository`, `HomeRepository`, `SyncRepository`, `vw_CustomerRisk`, `usp_RecordPurchase`, `usp_VoidPurchase`, and 3 seed scripts).
- **Recommendation: `Do`** — *Defense line:* "Separating `Receipts` (sale header) from `Purchases` (line items) eliminates 2NF/3NF header repetition across 654 multi-line receipts while preserving per-line voiding and the 200+ `Purchases` count."

---

### D2 — Tenant `Users` table with FKs; remove duplicated staff name columns
- **Tables & columns:** Staff IDs (`CreatedBy`, `VoidedBy`, `ResolvedBy`, `ChangedBy`, `CountedBy`, `AssignedToUserId`, `CreatedByUserId`, `SentByUserId`, `EmailOptInBy`) across 9 tables (`Customers`, `Purchases`/`Receipts`, `Inquiries`, `Complaints`, `Feedback`, `StatusChanges`, `StockCountLogs`, `RetentionActions`, `EmailSends`) + 12 copied `*Name` columns (`CreatedByName`, `ResolvedByName`, `ChangedByName`, `CountedByName`, `AssignedToName`, `OutcomeByName`, `SentByName`, `ConnectedByName`, `EmailOptInBy`).
- **Rule broken:** **Referential integrity & 3NF** — staff user IDs reference `MasterCrm.AspNetUsers` across databases with no FK, and every row transitively duplicates the user's display name (`UserId -> FullName`). `LAB-REQUIREMENTS.md` §6 also specifies a tenant `Users` table with `BranchId`.
- **Evidence:**
  - Tenant A: 2 distinct IDs (`staff`, `manager`) — 100% match `MasterCrm.AspNetUsers` for COMP001.
  - Tenant B: 3 active IDs match `MasterCrm.AspNetUsers` for COMP002, plus **`demo-seed` (74 rows)** and **`Paolo Lim` (4 rows in `Customers.EmailOptInBy`, which stored a display name instead of a GUID)**.
  - Tenant C: 7 distinct IDs — 100% match all 7 `MasterCrm.AspNetUsers` for COMP003.
- **Fix:** Add tenant **`Users`** table (`UserId nvarchar(450) PK`, `Username nvarchar(256) NOT NULL UNIQUE`, `FullName nvarchar(100) NOT NULL`, `Role nvarchar(30) NOT NULL`, `BranchId int NOT NULL FK -> Branches`, `IsActive bit NOT NULL`). Sync it from `UsersController` (create/update/disable/enable), `OnboardingService`, and `IdentitySeeder`. Also add `OutcomeByUserId` (nullable FK -> `Users`) on `RetentionActions` and `ConnectedByUserId` (nullable FK -> `Users`) on `GmailConnections`. For `Customers.EmailOptInBy`, map the 4 `Paolo Lim` rows in Tenant B to `manager2`'s GUID (`ceb572d4-...`) during backfill (and change `CustomerService.ApplyConsent` to store `actor.UserId` while returning the joined name!).
- **Steps:**
  - *Expand (R6):* Create `Users` table in tenant DBs; add `RetentionActions.OutcomeByUserId`, `GmailConnections.ConnectedByUserId`, and `Customers.EmailOptInByUserId`; add FKs from all staff user-id columns to `Users(UserId)` with `ON DELETE NO ACTION`.
  - *Backfill (R6):* Populate `Users` from `MasterCrm.AspNetUsers` for that company; insert one inactive system/former row (`UserId = 'demo-seed'`, `FullName = 'Demo Seed'`, `IsActive = 0`) in Tenant B for the 74 seeded rows; map `EmailOptInBy = 'Paolo Lim'` -> `manager2`'s `UserId`; map `OutcomeByName` -> matching `UserId`. Assert 0 orphans on every FK. Dual-write `*Name` columns in R6.
  - *Contract (R7):* Drop the 12 duplicated `*Name` columns (and old `EmailOptInBy` name column); repositories join `Users` for every `*Name` field returned in JSON.
- **API effect:** **None** (API still returns `createdByName`, `assignedToName`, `resolvedByName`, `outcomeByName`, etc. via `JOIN Users`).
- **Seed effect:** Update `make_seed_tenant{A,B,C}.py` to seed `Users` first and emit real user IDs without `*Name` copies; prove on Tenant C.
- **Risk & size:** **Medium risk, Large size** (touches all tenant repositories, `UsersController`, `IdentitySeeder`, `OnboardingService`, `usp_RecordPurchase`, `usp_VoidPurchase`, and seed scripts).
- **Recommendation: `Do`** — *Defense line:* "A tenant `Users` table with `BranchId` restores true foreign-key referential integrity within each tenant database (without breaking cross-database isolation), removes 12 transitive `*Name` copies (3NF), and aligns with `LAB-REQUIREMENTS.md` §6."

---

### D3 — Lookup (reference) tables for status, priority, channel, and type values
- **Tables & columns:**
  - Tenant (12 columns): `Purchases`/`Receipts.PaymentMethod`, `Inquiries.Channel`, `Inquiries.Status`, `Inquiries.WaitlistStatus`, `Complaints.Priority`, `Complaints.Status`, `RetentionActions.Status`, `RetentionActions.InsightSource` *(currently unconstrained!)*, `EmailSends.Status`, `CustomFields.FieldType`, `ProductCategories.Kind`, `GmailConnections.Status` (plus `StatusChanges.FromStatus`/`ToStatus` if kept).
  - Master (1 column): `Companies.Status` (`Active`, `Suspended`).
- **Rule broken:** **Domain integrity** — allowed values live only in CHECK lists (or have no constraint at all for `RetentionActions.InsightSource` and `StatusChanges.FromStatus`/`ToStatus`), leaving no reference tables in the ERD.
- **Evidence:** All live values in A, B, and C match the exact allowed sets (e.g., 4 payment methods, 4 channels, 4 inquiry statuses, 4 waitlist statuses, 3 complaint priorities, 3 complaint statuses, 4 retention statuses, 11 insight sources, 2 category kinds, 4 custom field types).
- **Fix:** Create code-keyed lookup tables whose primary keys are the **exact existing string codes** (`nvarchar` PK + `DisplayName` + `SortOrder`), seeded in the migration, with FKs from each transaction table:
  - Tenant: `PaymentMethods`, `InquiryChannels`, `InquiryStatuses`, `WaitlistStatuses`, `ComplaintPriorities`, `ComplaintStatuses`, `RetentionStatuses`, `InsightSources`, `EmailSendStatuses`, `CustomFieldTypes`, `CategoryKinds`, `GmailConnectionStatuses` (12 lookup tables — or consolidate small static lookups if preferred, though 1 table per domain is textbook relational design and crystal clear on an ERD).
  - Master: `CompanyStatuses` (`StatusCode PK`: `Active`, `Suspended`).
- **Steps:**
  - *Expand (R6):* Create & seed lookup tables; add FKs from existing columns (keeping existing CHECKs until R7 or leaving them alongside FKs). Note: `RetentionActions.InsightSource` also allows free/legacy values? Check UI: UI uses a fixed dropdown of the 11 KPI/Graph labels (`Graph 1`..`Graph 6`, `At-risk customers`, `Average rating`, `Complaint resolution`, `Inquiry conversion`, `Repeat customer rate`, plus `Repeat rate`/`Inquiry conversion rate` if ever sent — verify exact UI dropdown strings before R6!).
  - *Backfill (R6):* Verify 0 rows outside lookup keys (already 0 in A, B, C).
  - *Contract (R7):* Drop redundant value-list CHECK constraints now enforced by FKs (keep domain range/business CHECKs like `Rating BETWEEN 1 AND 5`, `Amount > 0`, `Quantity > 0`, `Justification >= 15`, `TenantSettings` ranges).
- **API effect:** **None** (string codes stay identical in every request and response).
- **Seed effect:** Lookup tables are seeded by EF migrations (so `Reset_Tenant*_Seed.sql` must NOT truncate lookup tables!).
- **Risk & size:** **Low risk, Medium size** (additive tables + FKs; zero query rewrites needed since FKs use the same code strings!).
- **Recommendation: `Do`** — *Defense line:* "Code-keyed reference tables enforce domain integrity through real foreign keys visible in the ERD instead of hardcoded CHECK strings, including previously unconstrained `InsightSource`, with zero API breakage."

---

### D4 — Replace polymorphic `StatusChanges` (`RecordKind` + `RecordId`)
- **Tables & columns:** `StatusChanges` (`StatusChangeId`, `RecordKind`, `RecordId`, `FromStatus`, `ToStatus`, ...).
- **Rule broken:** **Referential integrity** — polymorphic association has no foreign key to `Inquiries` or `Complaints`, allowing orphan history rows, and `FromStatus`/`ToStatus` have no constraint.
- **Evidence:** **0 rows** in `TenantA_Aperture`, `TenantB_Aperture`, and `TenantC_Aperture`.
- **Fix (weighing 2 options):**
  - *Option A (Recommended):* Split into two dedicated child tables — **`InquiryStatusChanges`** (`InquiryStatusChangeId PK`, `InquiryId FK NOT NULL -> Inquiries`, `FromStatus FK -> InquiryStatuses`, `ToStatus FK -> InquiryStatuses`, ...) and **`ComplaintStatusChanges`** (`ComplaintStatusChangeId PK`, `ComplaintId FK NOT NULL -> Complaints`, `FromStatus FK -> ComplaintStatuses`, `ToStatus FK -> ComplaintStatuses`, ...). Zero nullable FKs, strict status FKs per parent type, crystal-clear ERD.
  - *Option B:* Keep `StatusChanges` with two nullable FKs (`InquiryId`, `ComplaintId`) + `CHECK ((InquiryId IS NOT NULL AND ComplaintId IS NULL) OR (InquiryId IS NULL AND ComplaintId IS NOT NULL))`. Simpler code, but still allows mixing inquiry/complaint status strings unless extra CHECKs are added.
- **Steps (Option A):**
  - *Expand (R6):* Create `InquiryStatusChanges` and `ComplaintStatusChanges` with real FKs (including `FromStatus`/`ToStatus` FKs to `InquiryStatuses`/`ComplaintStatuses` if D3 is approved, and `ChangedBy` FK to `Users` if D2 is approved). Dual-write to `StatusChanges` in R6.
  - *Backfill (R6):* Migrate any existing `StatusChanges` rows by `RecordKind` (currently 0 rows in A, B, C).
  - *Contract (R7):* Drop `StatusChanges`.
- **API effect:** **None** (`GET /tenant/interactions/{kind}/{id}/changes` reads from `InquiryStatusChanges` or `ComplaintStatusChanges` and returns the exact same `StatusChangeView`).
- **Seed effect:** None (seeds do not insert status changes).
- **Risk & size:** **Low risk, Small size** (0 existing rows; only `InteractionRepository` touches it).
- **Recommendation: `Do` (Option A: two dedicated tables)** — *Defense line:* "Splitting polymorphic `StatusChanges` into `InquiryStatusChanges` and `ComplaintStatusChanges` gives every audit row a real non-null foreign key to its parent record and valid status codes."

---

### D5 — Replace text receipt references on `Inquiries` and `Complaints` with FKs
- **Tables & columns:** `Inquiries.ConvertedReceiptNo` (`nvarchar(20) NULL`) and `Complaints.ReceiptNo` (`nvarchar(30) NULL`).
- **Rule broken:** **Referential integrity** — typed text instead of a foreign key; length mismatch (`nvarchar(20)` vs `nvarchar(30)`).
- **Evidence:** **0 populated rows** (0 orphans) in A, B, and C.
- **Fix:** Depends on **D1 (`Receipts`)**. Add nullable `Inquiries.ConvertedReceiptId` (FK -> `Receipts.ReceiptId`) and `Complaints.ReceiptId` (FK -> `Receipts.ReceiptId`). On save, look up the `Receipts` row by `ReceiptNo` (returning 400 if a typed receipt does not exist when linked, or keeping graceful lookup — wait: check if Complaints allows an arbitrary receipt text in existing tests! In `InteractionService.cs`, verify whether `Complaints.ReceiptNo` is free-typed or validated; if tests pass arbitrary text, keep `ReceiptReference` or only link when matched — we will verify in R6!).
- **Steps:**
  - *Expand (R6):* Add `Inquiries.ConvertedReceiptId` and `Complaints.ReceiptId` nullable FKs -> `Receipts(ReceiptId)`.
  - *Backfill (R6):* Resolve any non-null `ConvertedReceiptNo`/`ReceiptNo` to `Receipts.ReceiptId` (0 rows currently; stop if any orphan is found).
  - *Contract (R7):* Drop `Inquiries.ConvertedReceiptNo` and `Complaints.ReceiptNo`; API joins `Receipts.ReceiptNo` for JSON output.
- **API effect:** **None** (API still accepts and returns `convertedReceiptNo` and `receiptNo` strings).
- **Seed effect:** None (currently NULL in seeds).
- **Risk & size:** **Low risk, Small size** (depends on D1).
- **Recommendation: `Do` (with D1)** — *Defense line:* "Linking inquiries and complaints to `Receipts` via `ReceiptId` replaces fragile free-text receipt strings with enforced foreign keys."

---

### D6 — Normalize `CustomFields.Choices` (pipe-delimited list → child table)
- **Tables & columns:** `CustomFields.Choices` (`nvarchar(400) NULL`, pipe-separated string like `Canon|Nikon|Sony|Fujifilm|Other`).
- **Rule broken:** **1NF (atomic values)** — repeating group packed into one delimited string column. *(Note: `CustomerFieldValues` is intentionally EAV to meet UC-11's no-schema-change custom field requirement; it stays and is documented in `NORMALIZATION.md`.)*
- **Evidence:** 1 `Choice` field per tenant (Tenant A: 3 choices; Tenant B: 5 choices; Tenant C: 5 choices).
- **Fix:** Add child table **`CustomFieldOptions`** (`CustomFieldOptionId PK`, `FieldId` / `CustomFieldId FK NOT NULL -> CustomFields`, `OptionValue nvarchar(80) NOT NULL`, `SortOrder smallint NOT NULL`, `UQ (CustomFieldId, OptionValue)`).
- **Steps:**
  - *Expand (R6):* Create `CustomFieldOptions`.
  - *Backfill (R6):* Split `CustomFields.Choices` on `|` into ordered `CustomFieldOptions` rows; verify exact round-trip reconstruction matches original string. Dual-write `Choices` in R6.
  - *Contract (R7):* Drop `CustomFields.Choices` and `CK_CustomFields_Choices`; API joins `CustomFieldOptions` ordered by `SortOrder` and formats/parses `string.Join("|", ...)` at the boundary so the JSON contract is unchanged.
- **API effect:** **None** (`CustomFieldDto.Choices` still returns the exact same `|`-joined string; `CustomFieldSave.Choices` still accepts it).
- **Seed effect:** Update `make_seed_tenant{A,B,C}.py` to insert `CustomFieldOptions` rows.
- **Risk & size:** **Low risk, Small size** (touches only `StoreListRepository` and `CustomerRepository`).
- **Recommendation: `Do`** — *Defense line:* "Moving pipe-delimited choices into `CustomFieldOptions` satisfies First Normal Form (atomic attributes) while keeping `CustomerFieldValues` as a justified EAV table for UC-11."

---

### D7 — Add missing unique constraints (candidate keys)
- **Tables & columns:**
  - Already unique in live DB: `Companies.CompanyCode`, `Products.ProductCode`, `ProductCategories.Name`, `ComplaintTypes.Name`, `CustomFields.Label`, `EmailTemplates.Name`, `Inventories(ProductId, BranchId)`, `EmailSends.ActionId`.
  - Handled in **R1b**: `Customers.CustomerCode`, `Customers.ContactNumber`.
  - **Still missing:** `Branches.BranchName`, `RetentionActionTypes.Name`, `RetentionActionTypes.Code` (filtered `WHERE Code IS NOT NULL`), and `Receipts.ReceiptNo` (added in D1).
- **Rule broken:** **Entity integrity (candidate keys)** — natural unique identifiers lack database-enforced uniqueness.
- **Evidence:** **0 duplicates** across all 3 tenants for `Branches.BranchName`, `RetentionActionTypes.Name`, `RetentionActionTypes.Code`, and `Receipts.ReceiptNo`.
- **Fix:** Add `UQ_Branches_BranchName`, `UQ_RetentionActionTypes_Name`, and filtered `UQ_RetentionActionTypes_Code` (`WHERE Code IS NOT NULL`).
- **Steps:** Expand (R6): add unique indexes after asserting 0 duplicates. Contract (R7): none needed (additive).
- **API effect:** **None**.
- **Seed effect:** None (seeds already produce unique values).
- **Risk & size:** **Low risk, Small size**.
- **Recommendation: `Do`** — *Defense line:* "Every natural candidate key (`CustomerCode`, `ContactNumber`, `BranchName`, `ReceiptNo`, `RetentionActionTypes.Name/Code`, `ProductCode`, `CompanyCode`) is now enforced by a unique constraint in SQL Server."

---

### D8 — Fix inventory/product data types & unused columns
- **Tables & columns:**
  - `Inventories.QuantityOnHand`: `decimal(18,2)` (counts whole items, while `StockCountLogs` uses `int` and `Purchases.Quantity` uses `smallint`).
  - `Inventories.ReorderLevel`: `decimal(18,2)` (0 non-zero rows; unused on every screen — `TenantSettings.LowStockThreshold` is used instead).
  - `Products.UnitPrice`: `decimal(18,2)` (1 non-zero row per tenant; unused on every screen — sales record `Purchases.Amount` at the counter).
- **Rule broken:** **Data type consistency & dead columns**.
- **Evidence:**
  - `Inventories`: 162 rows across A (30), B (33), C (99); **0 fractional values**, min `0.00`, max `40.00`, **0 non-zero `ReorderLevel`**.
  - `Products`: 106 rows across A (30), B (38), C (38); only **1 row per tenant** has `UnitPrice <> 0`; `UnitPrice` is never read by any API endpoint or client screen.
- **Fix:**
  - Change `Inventories.QuantityOnHand` from `decimal(18,2)` to **`int`** (matching `StockCountLogs.CountedQty`/`PreviousQty` and `usp_AddToStock`/`usp_SetStockCount` `@Quantity int`). Keep `Purchases.Quantity` as `smallint` (appropriate for per-line item counts up to 32,767; matches `usp_RecordPurchase` / `usp_VoidPurchase` — or widen to `int` if desired, though `smallint` is intentionally compact).
  - Drop dead column `Inventories.ReorderLevel` in R7 (replaced by `TenantSettings.LowStockThreshold`).
  - Drop dead column `Products.UnitPrice` in R7 (after backing up the 1 non-zero row per tenant) — OR keep it as Optional if you want a catalog reference price.
- **Steps:**
  - *Expand (R6):* No schema break needed; verify 0 fractional values.
  - *Contract (R7):* Back up `Inventories` & `Products`; alter `Inventories.QuantityOnHand` to `int` (drop/recreate `CK_Inventories_Qty`), update `usp_AddToStock` / `usp_SetStockCount` (remove `0` ReorderLevel insert), drop `Inventories.ReorderLevel` (and `Products.UnitPrice` if approved).
- **API effect:** **None** (API already casts `QuantityOnHand` to `int` everywhere and never exposes `ReorderLevel` or `UnitPrice`).
- **Seed effect:** Remove `ReorderLevel` (and `UnitPrice` if dropped) from `make_seed_tenant{A,B,C}.py`; prove on Tenant C.
- **Risk & size:** **Low risk, Small size**.
- **Recommendation: `Do` (QuantityOnHand → `int` + drop `ReorderLevel`; `Products.UnitPrice` drop is `Optional`)** — *Defense line:* "Whole-unit inventory counts belong in `int` (consistent with `StockCountLogs` and the stock procedures), and `ReorderLevel` is dropped because low-stock alerts are driven by `TenantSettings.LowStockThreshold`."

---

### D9 — Remove dead or doubled columns (`IsSynced`, `Companies.IsActive`)
- **Tables & columns:**
  - `IsSynced` (`bit NOT NULL DEFAULT 1`) on 9 `ISyncTracked` tenant tables (`Customers`, `CustomerFieldValues`, `Purchases`, `Inquiries`, `Complaints`, `Feedback`, `StatusChanges`, `StockCountLogs`, `RetentionActions`).
  - `Companies.IsActive` (`bit NOT NULL`) beside `Companies.Status` (`'Active'` / `'Suspended'`) in `MasterCrm`.
  - `CompanyDatabases.IsActive` (`bit NOT NULL`) in `MasterCrm`.
- **Rule broken:** **Redundancy / dead schema**.
- **Evidence:**
  - `IsSynced`: always `1` in SQL Server across all 9 tables; **zero API reads** (sync state belongs to the client's local SQLite `offline.db`). `ClientRowId` (idempotency) and `SyncedAt` (audit) ARE actively used and stay.
  - `Companies.IsActive`: redundant with `Companies.Status` (`Active` ↔ `IsActive = 1`, `Suspended` ↔ `IsActive = 0`); checked alongside `Status` in `MasterTenantService`, `MasterDashboardService`, `TenantStatusGuard`, `AuthEndpoints`.
  - `CompanyDatabases.IsActive`: **actively used** by `TenantDatabaseResolver` and `protect-tenant-credentials` to select the current active database while allowing historical DB records — **KEEP** (and pair with D16 filtered unique index).
- **Fix:** Drop `IsSynced` from the 9 server tables (keeping `ClientRowId` and `SyncedAt`). Drop `Companies.IsActive` (Optional: derive `IsActive => Status == CompanyStatus.Active` in domain/API so JSON still returns `"isActive": true/false`!). Keep `CompanyDatabases.IsActive`.
- **Steps:**
  - *Expand (R6):* Stop writing `IsSynced` in code/keep DB default `1`; switch master queries to read `Status == "Active"`.
  - *Contract (R7):* Drop `DF_*_IsSynced` defaults and `IsSynced` columns from the 9 tenant tables (and `Companies.IsActive` if approved).
- **API effect:** **None** (`IsSynced` is never returned by the API; `Companies` JSON still returns `isActive` computed from `Status == "Active"`).
- **Seed effect:** Remove `IsSynced` from seed scripts if referenced (currently relies on default).
- **Risk & size:** **Low risk, Small size**.
- **Recommendation: `Do` (drop `IsSynced`; drop `Companies.IsActive` is `Do` or `Optional`; keep `CompanyDatabases.IsActive`)** — *Defense line:* "Sync state is a client-side SQLite concern—every row on the server is already synced—so `ClientRowId` + `SyncedAt` suffice; `Companies.Status` is the single source of truth for tenant state, while `CompanyDatabases.IsActive` supports safe database rotation."

---

### D10 — Consistent naming convention (tables, keys, FKs, constraints)
- **Tables & columns:**
  - Table name: `Feedback` (singular — note: "feedback" is an uncountable English mass noun, unlike `Customers`/`Inquiries`/`Complaints`; renaming to `Feedbacks` is unidiomatic English, so we weigh keeping `Feedback` vs renaming!).
  - Primary keys not following `<Singular>Id` (8 tables):
    1. `CustomFields.FieldId` → `CustomFieldId` (and `CustomerFieldValues.FieldId` → `CustomFieldId`)
    2. `RetentionActions.ActionId` → `RetentionActionId` (and `EmailSends.ActionId` → `RetentionActionId`)
    3. `RetentionActionTypes.ActionTypeId` → `RetentionActionTypeId` (and `RetentionActions.ActionTypeId` → `RetentionActionTypeId`)
    4. `EmailSends.SendId` → `EmailSendId`
    5. `EmailTemplates.TemplateId` → `EmailTemplateId`
    6. `TenantSettings.SettingsId` → `TenantSettingId`
    7. `GmailConnections.ConnectionId` → `GmailConnectionId`
    8. `ProductCategories.CategoryId` → `ProductCategoryId` (and `Products.CategoryId`, `Inquiries.CategoryId`, `Purchases.CategoryId` → `ProductCategoryId`)
  - Foreign keys not matching target PK: `Inquiries.ConvertedReceiptNo`/`Complaints.ReceiptNo` (fixed by D5), plus all 8 above.
  - Constraint names: **38 unnamed SQL Server random-hash default constraints** (`DF__Complaint__Branc__6C190EBB`, etc.) and mixed unique index prefixes (`IX_*` vs `UX_*` instead of `UQ_*`).
- **Rule broken:** **Naming consistency**.
- **Evidence:** All 3 tenant databases have 38 auto-generated `DF__*` names, 8 shortened PK names, and mixed `IX_`/`UX_` unique index names; `MasterCrm` has 11 auto-generated `DF__*` names.
- **Fix:** Standardize convention in `Database\README.md`:
  - Tables: PascalCase plural (`Feedback` kept as standard English mass noun, documented explicitly).
  - Primary keys: `<SingularTableName>Id` (or keep existing 8 short PKs if you want lower migration churn — split into **D10a: constraint/index naming** and **D10b: PK/FK column renames** so you can approve either or both!).
  - Constraints & indexes: `PK_<Table>`, `FK_<Child>_<Parent>_<Col>`, `UQ_<Table>_<Col>`, `CK_<Table>_<Rule>`, `IX_<Table>_<Cols>`, `DF_<Table>_<Col>`.
- **Steps:**
  - *Expand/Contract:* For **D10a** (named `DF_`/`UQ_` constraints), safe DDL rename/recreate in R6/R7 with zero API impact. For **D10b** (8 PK + 6 FK column renames), rename via `sp_rename` in R7 (breaking pre-R7 builds) and update `vw_CustomerRisk`, `usp_RecordPurchase`, EF configs, and seed scripts.
- **API effect:** **None** (DTO property names like `actionId`, `fieldId`, `categoryId`, `templateId`, `sendId` stay identical in JSON!).
- **Seed effect:** Update column lists in `make_seed_tenant{A,B,C}.py` if D10b is approved.
- **Risk & size:** **D10a:** Low risk, Small size. **D10b:** Medium risk, Medium size (column renames across migrations, view, SP, seeds).
- **Recommendation:** **D10a: `Do`**, **D10b: `Optional`** (nice polish if time permits, especially `CustomFieldId`/`RetentionActionId`/`ProductCategoryId`; keeping `Feedback` singular as an English mass noun) — *Defense line:* "All constraints follow a single `PK_`/`FK_`/`UQ_`/`CK_`/`IX_`/`DF_` standard, and `Feedback` is an uncountable noun in English."

---

### D11 — Standardize time defaults (store time UTC+08:00 vs UTC)
- **Tables & columns:**
  - Tenant C# entity defaults mix `DateTime.UtcNow` (`Customer`, `Inventory`, `Product`) and `DateTime.Now` (`Complaint`, `Feedback`, `Inquiry`, `Purchase`, `RetentionAction`, `StatusChange`, `StockCountLog`).
  - Tenant SQL defaults use `SYSDATETIME()` (MonsterASP server clock = UTC+01:00) on 5 tables (`Complaints`, `Feedback`, `Inquiries`, `Purchases`, `RetentionActions`), while `usp_AddToStock`/`usp_RecordPurchase`/`usp_SetStockCount` write `SYSUTCDATETIME()` to `Inventories.LastUpdatedAt`, and the API writes store time (`UTC+08:00`) via `StoreClock.Now`.
  - Master SQL defaults have EF sentinel `'0001-01-01T00:00:00.0000000'` on `AspNetUsers.CreatedAt`, `Companies.SubscriptionStart`, and `Companies.SubscriptionEnd`.
- **Rule broken:** **Temporal consistency**.
- **Evidence:** Verified directly in `r0\schema-MasterCrm.txt`, `r0\schema-TenantB_Aperture.txt`, and entity source files.
- **Fix:**
  - Establish one clear documented time policy: **Tenant business timestamps** = Philippine store time (`UTC+08:00`, via `StoreClock.Now` in C# and `DATEADD(HOUR, 8, SYSUTCDATETIME())` in SQL defaults & stored procedures); **Master/Identity security timestamps** (`AspNetUsers.CreatedAt`, `LastSignInAt`, `Companies.CreatedAt`, JWT `exp`) = UTC (`DateTime.UtcNow` in C# and `SYSUTCDATETIME()` in SQL).
  - Replace all `SYSDATETIME()` defaults, all `DateTime.Now` / mixed entity defaults, and all `'0001-01-01'` Master defaults.
- **Steps:** Expand (R6): update C# entity defaults, SQL defaults, and stored procedures (`usp_AddToStock`, `usp_RecordPurchase`, `usp_SetStockCount`, `usp_VoidPurchase`). No destructive contract needed.
- **API effect:** **None** (existing rows untouched; API already writes `StoreClock.Now` for tenant timestamps and `DateTime.UtcNow` for auth).
- **Seed effect:** Seeds already write explicit relative timestamps.
- **Risk & size:** **Low risk, Small size**.
- **Recommendation: `Do`** — *Defense line:* "All tenant business events use store time (`UTC+08:00`, matching `StoreClock` and `vw_CustomerRisk`), while platform authentication/audit timestamps in `MasterCrm` use UTC (`SYSUTCDATETIME()`), eliminating server-timezone drift."

---

### D12 — Reconcile `LAB-REQUIREMENTS.md` names vs built database
- **Tables & columns:** See **Section 6** below for the full object-by-object crosswalk.
- **Rule broken:** **Design vs implementation alignment**.
- **Recommendation: `Do` (update doc wording in `LAB-DOC-CHANGES.md` in R8 + align tenant `Users` via D2 + add `TenantSchema.sql` via D13 + optionally add `vw_ItemAvailability` view)** — *Defense line:* "Every name in the lab manual now maps 1:1 to SSMS and the generated `TenantSchema.sql` / `MasterSchema.sql`."

---

### D13 — Add `Aperture.infrastructure\Database\` documentation & standalone SQL scripts
- **Rule broken:** **Database documentation & reproducibility** (no ERD, no data dictionary, no normalization notes; views & SPs buried inside EF migration C# strings).
- **Fix (R8):** Create `Aperture.infrastructure\Database\` with `README.md`, `ERD.md`, `DATA-DICTIONARY.md`, `NORMALIZATION.md`, `Scripts\MasterSchema.sql`, `Scripts\TenantSchema.sql`, `Scripts\Views\*.sql`, and `Scripts\StoredProcedures\*.sql`.
- **Recommendation: `Do` (R8)** — *Defense line:* "The entire database design—ERD, data dictionary, 1NF–3NF proofs, schema scripts, views, and procedures—lives alongside the EF migrations in `Aperture.infrastructure\Database\`."

---

### D14 — Clean up `database\` folder leftovers
- **Evidence:** `database\cleanup\` has 32 files (16 one-off backup scripts + 14 session cleanup scripts like `Cleanup_TenantB_Phase14Bianca.sql` + 2 maintenance scripts); `database\seed\` has 11 files (~2.9 MB).
- **Fix (R8):** Move `database\seed\` → `Aperture.infrastructure\Database\Seed\` (updating `tools\Seed-*.ps1`) and reusable scripts (`Normalize_CustomerMobiles.sql`, reset scripts) → `Aperture.infrastructure\Database\Maintenance\`. List the 30 one-off test cleanup/backup files and ask user before archiving outside the repo.
- **Recommendation: `Do` (R8)** — *Defense line:* "Seed generators and maintenance scripts live cleanly inside the infrastructure database layer, with test-session leftovers removed from the submission."

---

### D16 *(New finding from R1 audit)* — Stray duplicate active row in `MasterCrm.CompanyDatabases`
- **Tables & columns:** `MasterCrm.CompanyDatabases` (`CompanyDatabaseId`, `CompanyId`, `DatabaseName`, `CredentialKey`, `IsActive`, `SqlPasswordEnc`).
- **Rule broken:** **Entity & multi-tenant isolation integrity** — no uniqueness constraint prevents a company from having multiple active database mappings.
- **Evidence:** Live `MasterCrm.CompanyDatabases` currently has **4 active rows for 3 companies**:
  - Row 1: `CompanyId=1`, `db79618`, `CredentialKey='TenantA'`, `IsActive=1`, `ENC`
  - Row 2: `CompanyId=2`, `db79622`, `CredentialKey='TenantB'`, `IsActive=1`, `ENC`
  - **Row 3 (STRAY):** `CompanyId=1`, **`db79622` (Tenant B's DB!)**, `CredentialKey=''`, `IsActive=1`, `NONE`
  - Row 4: `CompanyId=3`, `db79624`, `CredentialKey='TenantC'`, `IsActive=1`, `ENC`
  Only `OrderBy(CompanyDatabaseId).FirstOrDefaultAsync()` prevents Tenant A from ever seeing row 3.
- **Fix:** Back up `CompanyDatabases`, deactivate or delete stray row 3 (with user's yes), add filtered unique index `UQ_CompanyDatabases_ActiveCompany` on `(CompanyId) WHERE IsActive = 1`, narrow `CredentialKey` from `nvarchar(MAX)` to `nvarchar(60)`, and add `CK_CompanyDatabases_Encrypted` (`SqlPasswordEnc IS NULL OR SqlPasswordEnc LIKE N'v1:%'`).
- **Steps:** Expand (R6): back up `CompanyDatabases`; with user's approval clean up row 3 and add `UQ_CompanyDatabases_ActiveCompany` + `CK_CompanyDatabases_Encrypted`. Contract (R7): narrow `CredentialKey` to `nvarchar(60)`.
- **API effect:** **None**.
- **Seed effect:** None.
- **Risk & size:** **Low risk, Small size** (high impact if a grader inspects `MasterCrm.CompanyDatabases` in SSMS!).
- **Recommendation: `Do`** — *Defense line:* "A filtered unique index guarantees each tenant has at most one active database mapping in `MasterCrm`, preventing cross-tenant routing misconfiguration."

---

### D17 *(New finding from R1 audit)* — Master subscription date check constraint & `vw_ItemAvailability` view
- **Tables & columns:** `MasterCrm.Companies` (`SubscriptionStart`, `SubscriptionEnd`) and Tenant view `dbo.vw_ItemAvailability` (named in `LAB-REQUIREMENTS.md` §3.1).
- **Rule broken:** **Domain integrity** (`Companies` has no CHECK enforcing `SubscriptionEnd >= SubscriptionStart`) and **Lab doc alignment** (`vw_ItemAvailability` is listed in `LAB-REQUIREMENTS.md` §3.1 but not created in SQL).
- **Evidence:** All 3 companies satisfy `SubscriptionEnd >= SubscriptionStart` (`2027-11-19 >= 2026-11-19`). Adding `vw_ItemAvailability` (joining `Products`, `ProductCategories`, `Inventories`, `Branches`, `TenantSettings`, and waitlist counts) also gives the database a second real analytical view alongside `vw_CustomerRisk`!
- **Fix:** Add `CK_Companies_SubscriptionDates` (`[SubscriptionEnd] >= [SubscriptionStart]`) in Master, and optionally create `dbo.vw_ItemAvailability` in Tenant DBs.
- **API effect:** **None**.
- **Risk & size:** **Low risk, Small size**.
- **Recommendation: `Do` (CK_Companies_SubscriptionDates) / `Optional` (`vw_ItemAvailability`)** — *Defense line:* "Subscription validity intervals are enforced at the database layer, and `vw_ItemAvailability` matches the lab specification directly in SSMS."

---

### Summary Table of Database Findings (for quick approval)

| ID | Summary | Rule Fixed | Risk / Size | Recommendation |
|---|---|---|---|---|
| **D15** | Drop `Customers.Address`, NOT NULL/lengths, unique `CustomerCode` & `ContactNumber` | Dead col, entity integrity | Low / Small | **Already approved → R1b** |
| **D1** | `Receipts` header table + `Purchases` lines (`ReceiptId` FK) | 2NF / 3NF | Medium / Large | **Do** |
| **D2** | Tenant `Users` table + staff FKs; drop 12 copied `*Name` columns | Ref. integrity, 3NF | Medium / Large | **Do** |
| **D3** | Code-keyed lookup tables (12 tenant + 1 master) replacing free-text CHECKs | Domain integrity | Low / Medium | **Do** |
| **D4** | Replace polymorphic `StatusChanges` with `InquiryStatusChanges` + `ComplaintStatusChanges` | Ref. integrity | Low / Small | **Do** |
| **D5** | Replace text `Inquiries.ConvertedReceiptNo` & `Complaints.ReceiptNo` with `ReceiptId` FKs | Ref. integrity | Low / Small | **Do** *(with D1)* |
| **D6** | Normalize `CustomFields.Choices` into `CustomFieldOptions` | 1NF | Low / Small | **Do** |
| **D7** | Add missing unique keys (`Branches.BranchName`, `RetentionActionTypes.Name/Code`, `Receipts.ReceiptNo`) | Entity integrity | Low / Small | **Do** |
| **D8** | `Inventories.QuantityOnHand` → `int`, drop `ReorderLevel` (`UnitPrice` optional) | Data types, dead cols | Low / Small | **Do** *(UnitPrice Optional)* |
| **D9** | Drop server `IsSynced` (9 tables); drop `Companies.IsActive` (optional); keep `CompanyDatabases.IsActive` | Redundancy | Low / Small | **Do** |
| **D10a** | Standardize constraint & index names (`PK_`/`FK_`/`UQ_`/`CK_`/`IX_`/`DF_`) | Naming convention | Low / Small | **Do** |
| **D10b** | Rename 8 shortened PKs (`FieldId` → `CustomFieldId`, etc.) & matching FKs | Naming convention | Medium / Medium | **Optional** |
| **D11** | Standardize time defaults (Tenant = store time UTC+8; Master = UTC; drop `SYSDATETIME()` / `0001-01-01`) | Consistency | Low / Small | **Do** |
| **D12** | Align `LAB-REQUIREMENTS.md` wording with built DB (`LAB-DOC-CHANGES.md`) | Doc alignment | Low / Small | **Do** *(R8)* |
| **D13** | Create `Aperture.infrastructure\Database\` (ERD, dictionary, normalization, scripts, views, SPs) | Documentation | Low / Medium | **Do** *(R8)* |
| **D14** | Organize `database\seed` & maintenance into infrastructure; propose archiving test leftovers | Presentation | Low / Small | **Do** *(R8)* |
| **D16** | Clean stray row 3 in `MasterCrm.CompanyDatabases` + filtered `UQ_CompanyDatabases_ActiveCompany` | Isolation & entity integrity | Low / Small | **Do** |
| **D17** | Add `CK_Companies_SubscriptionDates` (and optional `dbo.vw_ItemAvailability` view) | Domain integrity / Lab alignment | Low / Small | **Do** *(view Optional)* |

---

## 5. Before and After ERDs

### 5.1 Master Database — Before (Current)

```mermaid
erDiagram
    Plans ||--o{ Companies : "PlanCode"
    Companies ||--o{ CompanyDatabases : "CompanyId (no unique active)"
    Companies ||--o{ AspNetUsers : "CompanyId (nullable)"
    AspNetUsers ||--o{ AspNetUserRoles : "UserId"
    AspNetRoles ||--o{ AspNetUserRoles : "RoleId"

    Plans {
        nvarchar PlanCode PK
        nvarchar PlanName
        decimal MonthlyFee
    }
    Companies {
        int CompanyId PK
        nvarchar CompanyCode UK
        nvarchar CompanyName
        nvarchar PlanCode FK
        nvarchar Status "CHECK only"
        bit IsActive "redundant"
        datetime2 SubscriptionStart
        datetime2 SubscriptionEnd
    }
    CompanyDatabases {
        int CompanyDatabaseId PK
        int CompanyId FK
        nvarchar ServerName
        nvarchar DatabaseName
        nvarchar CredentialKey "nvarchar(MAX)"
        nvarchar SqlUserId
        nvarchar SqlPasswordEnc
        bit IsActive
    }
    AspNetUsers {
        nvarchar Id PK
        nvarchar UserName UK
        nvarchar FullName
        int CompanyId FK
        int BranchId "unconstrained"
        bit IsActive
        datetime2 LastSignInAt
    }
```

### 5.2 Master Database — After (Proposed: D3, D9, D11, D16, D17)

```mermaid
erDiagram
    Plans ||--o{ Companies : "PlanCode"
    CompanyStatuses ||--o{ Companies : "Status"
    Companies ||--o| CompanyDatabases : "CompanyId (UQ WHERE IsActive=1)"
    Companies ||--o{ AspNetUsers : "CompanyId (nullable)"
    AspNetUsers ||--o{ AspNetUserRoles : "UserId"
    AspNetRoles ||--o{ AspNetUserRoles : "RoleId"

    Plans {
        nvarchar PlanCode PK
        nvarchar PlanName
        decimal MonthlyFee
    }
    CompanyStatuses {
        nvarchar StatusCode PK
        nvarchar DisplayName
    }
    Companies {
        int CompanyId PK
        nvarchar CompanyCode UK
        nvarchar CompanyName
        nvarchar PlanCode FK
        nvarchar Status FK
        datetime2 SubscriptionStart
        datetime2 SubscriptionEnd "CK >= Start"
        datetime2 CreatedAt "UTC"
    }
    CompanyDatabases {
        int CompanyDatabaseId PK
        int CompanyId FK
        nvarchar ServerName
        nvarchar DatabaseName
        nvarchar CredentialKey "nvarchar(60)"
        nvarchar SqlUserId
        nvarchar SqlPasswordEnc "CK LIKE v1:%"
        bit IsActive
    }
    AspNetUsers {
        nvarchar Id PK
        nvarchar UserName UK
        nvarchar FullName
        int CompanyId FK
        int BranchId
        bit IsActive
        datetime2 CreatedAt "UTC"
        datetime2 LastSignInAt "UTC"
    }
```

### 5.3 Tenant Database — Before (Current)

```mermaid
erDiagram
    Branches ||--o{ Customers : "BranchId"
    Branches ||--o{ Inventories : "BranchId"
    Branches ||--o{ Purchases : "BranchId"
    Branches ||--o{ Inquiries : "BranchId"
    Branches ||--o{ Complaints : "BranchId"
    Branches ||--o{ Feedback : "BranchId"
    Branches ||--o{ StockCountLogs : "BranchId"
    Branches ||--o{ RetentionActions : "BranchId"

    ProductCategories ||--o{ Products : "CategoryId"
    ProductCategories ||--o{ Purchases : "CategoryId"
    ProductCategories ||--o{ Inquiries : "CategoryId"
    Products ||--o{ Inventories : "ProductId"
    Products ||--o{ Purchases : "ProductId"
    Products ||--o{ Inquiries : "ProductId"
    Products ||--o{ StockCountLogs : "ProductId"

    Customers ||--o{ CustomerFieldValues : "CustomerId"
    CustomFields ||--o{ CustomerFieldValues : "FieldId"
    Customers ||--o{ Purchases : "CustomerId (header repeated)"
    Customers ||--o{ Inquiries : "CustomerId"
    Customers ||--o{ Complaints : "CustomerId"
    Customers ||--o{ Feedback : "CustomerId"
    Customers ||--o{ RetentionActions : "CustomerId"
    Customers ||--o{ EmailSends : "CustomerId"

    ComplaintTypes ||--o{ Complaints : "ComplaintTypeId"
    RetentionActionTypes ||--o{ RetentionActions : "ActionTypeId"
    RetentionActions ||--o| EmailSends : "ActionId"

    StatusChanges {
        int StatusChangeId PK
        nvarchar RecordKind "polymorphic, no FK"
        int RecordId "no FK"
        nvarchar FromStatus
        nvarchar ToStatus
        nvarchar ChangedBy "no FK"
        nvarchar ChangedByName "copied"
    }
    TenantSettings {
        int SettingsId PK
    }
    EmailTemplates {
        int TemplateId PK
    }
    GmailConnections {
        int ConnectionId PK
    }
```

### 5.4 Tenant Database — After (Proposed: R1b + D1–D9, D11, D17)

```mermaid
erDiagram
    Branches ||--o{ Users : "BranchId"
    Branches ||--o{ Customers : "BranchId"
    Branches ||--o{ Inventories : "BranchId"
    Branches ||--o{ Receipts : "BranchId"
    Branches ||--o{ Inquiries : "BranchId"
    Branches ||--o{ Complaints : "BranchId"
    Branches ||--o{ Feedback : "BranchId"
    Branches ||--o{ StockCountLogs : "BranchId"
    Branches ||--o{ RetentionActions : "BranchId"

    Users ||--o{ Receipts : "CreatedBy"
    Users ||--o{ Purchases : "VoidedBy"
    Users ||--o{ Inquiries : "CreatedBy"
    Users ||--o{ Complaints : "CreatedBy / ResolvedBy"
    Users ||--o{ Feedback : "CreatedBy"
    Users ||--o{ InquiryStatusChanges : "ChangedBy"
    Users ||--o{ ComplaintStatusChanges : "ChangedBy"
    Users ||--o{ StockCountLogs : "CountedBy"
    Users ||--o{ RetentionActions : "AssignedTo / CreatedBy / OutcomeBy"
    Users ||--o{ EmailSends : "SentByUserId"
    Users ||--o{ GmailConnections : "ConnectedByUserId"

    CategoryKinds ||--o{ ProductCategories : "Kind"
    ProductCategories ||--o{ Products : "CategoryId"
    ProductCategories ||--o{ Purchases : "CategoryId"
    ProductCategories ||--o{ Inquiries : "CategoryId"
    Products ||--o{ Inventories : "ProductId (Qty int)"
    Products ||--o{ Purchases : "ProductId"
    Products ||--o{ Inquiries : "ProductId"
    Products ||--o{ StockCountLogs : "ProductId"

    CustomFieldTypes ||--o{ CustomFields : "FieldType"
    CustomFields ||--o{ CustomFieldOptions : "FieldId (1NF)"
    CustomFields ||--o{ CustomerFieldValues : "FieldId"
    Customers ||--o{ CustomerFieldValues : "CustomerId"

    PaymentMethods ||--o{ Receipts : "PaymentMethod"
    Customers ||--o{ Receipts : "CustomerId"
    Receipts ||--|{ Purchases : "ReceiptId (lines)"

    InquiryChannels ||--o{ Inquiries : "Channel"
    InquiryStatuses ||--o{ Inquiries : "Status"
    WaitlistStatuses ||--o{ Inquiries : "WaitlistStatus"
    Receipts ||--o{ Inquiries : "ConvertedReceiptId"
    Customers ||--o{ Inquiries : "CustomerId"
    Inquiries ||--o{ InquiryStatusChanges : "InquiryId"

    ComplaintTypes ||--o{ Complaints : "ComplaintTypeId"
    ComplaintPriorities ||--o{ Complaints : "Priority"
    ComplaintStatuses ||--o{ Complaints : "Status"
    Receipts ||--o{ Complaints : "ReceiptId"
    Customers ||--o{ Complaints : "CustomerId"
    Complaints ||--o{ ComplaintStatusChanges : "ComplaintId"

    Customers ||--o{ Feedback : "CustomerId"

    RetentionActionTypes ||--o{ RetentionActions : "ActionTypeId"
    RetentionStatuses ||--o{ RetentionActions : "Status"
    InsightSources ||--o{ RetentionActions : "InsightSource"
    Customers ||--o{ RetentionActions : "CustomerId"

    EmailSendStatuses ||--o{ EmailSends : "Status"
    RetentionActions ||--o| EmailSends : "ActionId"
    Customers ||--o{ EmailSends : "CustomerId"

    GmailConnectionStatuses ||--o{ GmailConnections : "Status"
    TenantSettings {
        int SettingsId PK
    }
    EmailTemplates {
        int TemplateId PK
    }
```

*(Views shown in R8's `ERD.md`: `vw_CustomerRisk` — and `vw_ItemAvailability` if approved under D17.)*

---

## 6. Documented vs Built (`LAB-REQUIREMENTS.md` Crosswalk — D12)

One row per database/architecture name in `01 Documentation\LAB-REQUIREMENTS.md`. Final doc wording changes will be drafted in `docs\revision-mvc-db\LAB-DOC-CHANGES.md` in R8 (we never edit `01 Documentation\` directly).

| Name in `LAB-REQUIREMENTS.md` | What Is Built Today | Recommendation | Reason |
|---|---|---|---|
| `ApertureCRM_Master` | `MasterCrm` (`db79602` on MonsterASP) | **Update doc wording** | Hosted DB name is assigned by MonsterASP; document logical name `MasterCrm`. |
| `Tenants` | `Companies` + `CompanyDatabases` | **Update doc wording** | Separating tenant business metadata (`Companies`) from DB connection routing (`CompanyDatabases`) is better 3NF design. |
| `TenantLogins` / `SuperAdmins` | ASP.NET Core Identity (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`) | **Update doc wording** | ASP.NET Core Identity provides PBKDF2 hashing, lockout, and role management cleanly in one unified user store. |
| `Tenants.TenantSqlUser`, `TenantSqlPassword`, `ENCRYPTBYKEY` | `CompanyDatabases.SqlUserId`, `SqlPasswordEnc` encrypted with AES-256-GCM (`SecretProtector`, `v1:`) | **Update doc wording** | Application-layer AES-256-GCM with an out-of-database key is stronger than DB-resident `ENCRYPTBYKEY` keys on shared hosting. |
| `usp_TenantLogin`, `aperture_gateway` | `POST /auth/login` (`AuthController` + `TokenService` + `TenantDatabaseResolver`) | **Update doc wording** | WinForms client talks to the REST API over HTTPS/JWT, never directly to SQL Server; the API holds the master connection. |
| `aperture_t_shuttercorner` | MonsterASP per-tenant SQL login (`db79618` for Tenant A, `db79622` for B, `db79624` for C) | **Update doc wording** | Same per-tenant SQL login isolation (proven by SQL Msg 916 in `Check-Isolation.ps1`), using host-issued login names. |
| Tenant `Users` table with `BranchId` (§6) | Currently missing (users live only in Master `AspNetUsers`) | **Change database (D2)** | Adding tenant `Users` fixes D2 referential integrity and aligns with §6! |
| `Items`, `ItemStock` | `Products`, `Inventories` | **Update doc wording** | `Products` (including services via `ProductCategories.Kind`) and `Inventories` are already established across all APIs, migrations, and seeds. |
| `vw_ItemAvailability` | Not created (computed in `StockService` LINQ) | **Change database (D17 optional) OR update doc** | Creating `vw_ItemAvailability` in SQL is low-risk and gives graders the exact view named in §3.1! |
| `TenantSchema.sql` | EF Core migrations only (no standalone `.sql` file in repo) | **Change repo (D13 / R8)** | Generate `Aperture.infrastructure\Database\Scripts\TenantSchema.sql` & `MasterSchema.sql` from migrations. |
| `PDFsharp` | QuestPDF (and MigraDoc/PDFsharp? Let's verify in R8: `OperationalReport`/`BiReport` use `MigraDoc` + `PdfSharp`!) | **Verify & keep/update wording** | Already uses `PdfSharp` (`PermitModifyDocument = false`), matching the doc! |
| `ComplaintSlaDays` | `TenantSettings.ComplaintTimeLimitDays` | **Update doc wording** | Clearer domain name already used across UI, API, and DB. |
| `RetentionActions.AssignedTo` | `RetentionActions.AssignedToUserId` | **Update doc wording** | Explicitly identifies it as a FK to `Users.UserId` (with D2). |
| `Session`, `Db`, `Features`, repositories | WinForms client (`Session` + API client) + API (`Controllers` → `Services` → `Repositories` in R2–R5) | **Change code (R2–R5) + update doc wording** | After R5, repositories exist in `Aperture.infrastructure\Repositories` and match the doc! |

---

## 7. Considered, Not Changed (Defense Lines for the Student)

| Item | Why Kept As-Is | Oral Defense Line |
|---|---|---|
| **`CustomerFieldValues` (EAV)** | Required by UC-11 (store admins add up to 10 custom customer fields with no schema change). | "We normalized fixed `Choices` into `CustomFieldOptions` (1NF), and kept `CustomerFieldValues` as an intentional EAV extension table specifically so stores can define custom fields at runtime without `ALTER TABLE` (UC-11)." |
| **`Purchases.ItemName` (snapshot text)** | Product names can be edited later, or a sale line may be an ad-hoc service; receipts must preserve what the customer bought that day. | "`Purchases.ItemName` is a deliberate historical snapshot of the item name at the time of sale, just like an invoice line description, so renaming a product never rewrites past receipts." |
| **`Purchases.CategoryId` alongside `Products.CategoryId`** | Service/custom lines can have `ProductId = NULL` (or a product can be recategorized later); BI graphs aggregate historical category sales. | "Keeping `CategoryId` on `Purchases` allows non-catalog service lines (`ProductId NULL`) and preserves historical BI category breakdowns if a product is moved to another category." |
| **Lifetime value calculated, never stored** | Professor requirement & 3NF derived-attribute rule. | "Lifetime value is a derived aggregate (`SUM(Amount) WHERE IsVoided = 0`) computed dynamically in queries and `vw_CustomerRisk`, never stored on `Customers`, so voids and edits can never leave stale totals." |
| **Per-line voiding on `Purchases`** | Existing API/UI (`usp_VoidPurchase`) voids lines with reason/note and restores stock atomically per line. | "With `Receipts` as the header and `Purchases` as the lines, voiding stays per line inside a transaction so stock restoration and audit reasons remain exact." |
| **`Feedback` table name (singular)** | "Feedback" is an uncountable English mass noun (`Feedbacks` is ungrammatical). | "Every countable entity table uses plural PascalCase; `Feedback` stays singular because it is an uncountable English noun." |
| **`TenantSettings` & `GmailConnections` single-row tables** | Enforced by `CHECK (SettingsId = 1)` and `CHECK (ConnectionId = 1)` — one store per tenant database. | "Because each tenant has its own isolated database, store-wide configuration and Gmail OAuth state are single-row tables guarded by explicit `CHECK (Id = 1)` constraints." |
| **No ERP tables (Suppliers, POs, Invoices, GL, Tax)** | Professor requirement: CRM track, not ERP. | "Suppliers were deliberately removed in an earlier migration, and we have no PO, ledger, or tax tables—`Receipts`/`Purchases` capture counter customer purchase history purely for CRM and BI." |
| **WinForms client `Aperture\Controllers\` (M9)** | Out of backend revision scope; acts as view-side use-case controllers calling the API. | "The WinForms client's `Controllers` orchestrate desktop views and call the REST API's MVC controllers (`Aperture.api`), forming one clean end-to-end MVC chain documented in `ARCHITECTURE.md`." |
| **Multi-context parallelism (`Home`, `Customers`, `Bi`)** | Intentional performance design (PERF-06 / PERF-04) for remote MonsterASP latency. | "EF Core `DbContext` is not thread-safe, so `HomeRepository` and `BiRepository` open scoped parallel contexts through `ITenantDbContextFactory` to cut remote SQL round-trips while keeping every query inside the infrastructure layer." |

---

## 8. Phase Sizes & Decisions Needed From You

| Phase | Scope | Size | Needs User? |
|---|---|---|---|
| **R1b** | Apply `D15` (`Customers.Address` drop, NOT NULL, unique `CustomerCode` & `ContactNumber`) | Small | **Already approved**; will pause once after Tenant C to confirm dropping `Address` on A & B (with backups). |
| **R2** | PascalCase folders/namespaces (`Entities`, `Data`, `Identity`, `Tenancy`, `Security`, `Time`), split `OnModelCreating` into `IEntityTypeConfiguration<T>`, `Check-Layers.ps1` | Medium | "go" only |
| **R3** | Move ~126 request/response models into `Aperture.domain\Models\<Feature>\` and pure rules into `Aperture.domain\Rules\` | Medium | "go" only |
| **R4** | Replace all 23 minimal API endpoint files with MVC Controllers (`Controllers\Auth`, `Master`, `Tenant`, `Ping`, `Unsubscribe`), delete `Endpoints\` | Large | "go" only |
| **R5** | Move all EF queries, raw SQL, and SP calls into `Aperture.infrastructure\Repositories\` + `Aperture.domain\Interfaces\` (5 feature commits, `Check-Layers.ps1` 100% PASS) | Large | "go" only |
| **R6** | Database **expand + backfill** for the IDs you approve below (C → Master → A → B; dual-write old columns; update views/SPs/seeds; reseed C) | Medium–Large (depends on IDs) | Only approved IDs; stops if any backfill finds a conflict; asks before deleting/deactivating `CompanyDatabases` row 3 (D16). |
| **R7** | Database **contract** (drops, renames, narrowing, NOT NULL) with backups | Medium | **Explicit "yes" per database** (C first, then Master, A, B). |
| **R8** | `Aperture.infrastructure\Database\` (README, ERD, Data Dictionary, Normalization, SQL scripts, Seed), `docs\ARCHITECTURE.md`, `LAB-DOC-CHANGES.md` | Medium | **Yes/no before archiving** the 30 one-off test cleanup/backup scripts in `database\cleanup\`. |
| **R9** | Full safe stop, `mvcdb-done` tag, `REPORT.md`, `HANDOFF-TO-CLAUDE.md` | Small | "go" only |

### What to reply with now
1. Type **"go"** to run **R1b** (already approved) and **list which database IDs you approve for R6/R7** (e.g., *"go — approve all Do items: D1, D2, D3, D4, D5, D6, D7, D8 (keep UnitPrice), D9, D10a, D11, D12, D13, D14, D16, D17"*, or pick any subset!).
2. Specifically confirm the 4 optional choices:
   - **D8 (`Products.UnitPrice`):** drop unused column, or keep as catalog reference price?
   - **D9 (`Companies.IsActive`):** drop (derive from `Status`), or keep?
   - **D10b (8 shortened PK renames like `FieldId` → `CustomFieldId`):** do, or skip (keeping D10a constraint naming)?
   - **D17 (`vw_ItemAvailability`):** create the SQL view to match `LAB-REQUIREMENTS.md`, or update the doc instead?
