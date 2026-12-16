# Aperture CRM — Database Layer (`Aperture.infrastructure\Database`)

This folder documents and organizes the SQL Server databases owned by `Aperture.infrastructure`: the shared **Master** database (`MasterCrm`) and each store's isolated **Tenant** database (`TenantA_Aperture`, `TenantB_Aperture`, `TenantC_Aperture`, plus any onboarded stores).

---

## 1. Folder Layout

| Path | Contents |
|---|---|
| `README.md` | Build, seed, verification, naming, time rule, multi-tenancy, and lab-doc name mapping |
| `ERD.md` | Mermaid `erDiagram` diagrams for Master and Tenant databases (tables, keys, cardinalities, views) |
| `DATA-DICTIONARY.md` | Every table in Master (11 domain + `__EFMigrationsHistory`) and Tenant (59 domain + `__EFMigrationsHistory`) with purpose (`MS_Description`), columns, types, nullability, defaults, keys, and constraints |
| `NORMALIZATION.md` | 1NF, 2NF, and 3NF verification per table plus every deliberate denormalization and oral defense line |
| `Scripts\MasterSchema.sql` | Idempotent full DDL script for `MasterCrm`, generated from EF Core migrations |
| `Scripts\TenantSchema.sql` | Idempotent full DDL script for a tenant database, generated from EF Core migrations |
| `Scripts\Views\*.sql` | Current SQL definitions of `vw_CustomerRisk` and `vw_ItemAvailability` (read from `TenantC_Aperture`, matching migrations) |
| `Scripts\StoredProcedures\*.sql` | Current SQL definitions of `usp_AddToStock`, `usp_RecordPurchase`, `usp_SetStockCount`, and `usp_VoidPurchase` |
| `Seed\` | Seed generators (`make_seed_tenantA.py`, `make_seed_tenantB.py`, `make_seed_tenantC.py`) and generated SQL seed scripts |
| `Maintenance\` | Reusable reset, normalization, and test-row cleanup scripts (`Reset_TenantB_Seed.sql`, `Reset_TenantC_Seed.sql`, `Normalize_CustomerMobiles.sql`, etc.) |

---

## 2. How the Databases Are Built, Seeded, and Checked

### Build (EF Core Migrations)
Both databases are defined via Fluent API configurations in `Aperture.infrastructure\Data\Configurations\Master\` and `Aperture.infrastructure\Data\Configurations\Tenant\` and evolved strictly through EF Core migrations:

- **Master (`MasterCrmDbContext`):** `Aperture.infrastructure\Migrations\` (latest: `MasterP5Descriptions`)
- **Tenant (`TenantCrmDbContext`):** `Aperture.infrastructure\Migrations\TenantCrmDb\` (latest: `FinalP7Holdouts`)

To apply migrations to a database:
```powershell
$env:DOTNET_ROLL_FORWARD = 'Major'
dotnet ef database update --context MasterCrmDbContext --project Aperture.infrastructure --startup-project Aperture.api
dotnet ef database update --context TenantCrmDbContext --project Aperture.infrastructure --startup-project Aperture.api
```
When a new tenant is onboarded via `POST /master/tenants/onboard` (UC-09), `OnboardingRepository` runs `TenantCrmDbContext.Database.MigrateAsync()` directly against the new tenant database and seeds the default branch (`BranchId = 1`), `TenantSettings` row (`SettingsId = 1`), and default store lists.

To regenerate the standalone idempotent schema scripts:
```powershell
$env:DOTNET_ROLL_FORWARD = 'Major'
dotnet ef migrations script --idempotent --context MasterCrmDbContext --project Aperture.infrastructure --startup-project Aperture.api --output Aperture.infrastructure\Database\Scripts\MasterSchema.sql
dotnet ef migrations script --idempotent --context TenantCrmDbContext --project Aperture.infrastructure --startup-project Aperture.api --output Aperture.infrastructure\Database\Scripts\TenantSchema.sql
```

### Seed
Demo stores are seeded with dates relative to the current Philippine date (`UTC+08:00`) so BI graphs stay current on demo day:

- **Tenant A — Shutter Corner (Basic, 1 branch):** `powershell -ExecutionPolicy Bypass -File tools\Seed-TenantA.ps1`
- **Tenant B — Lens & Light (Standard, 1 branch):** `powershell -ExecutionPolicy Bypass -File tools\Seed-TenantB.ps1` (reset first with `Aperture.infrastructure\Database\Maintenance\Reset_TenantB_Seed.sql`)
- **Tenant C — Aperture Digital Cameras (Premium, 3 branches):** `powershell -ExecutionPolicy Bypass -File tools\Seed-TenantC.ps1` (reset first with `Aperture.infrastructure\Database\Maintenance\Reset_TenantC_Seed.sql`)

Lookup tables (`PaymentMethods`, `InquiryChannels`, `InquiryStatuses`, `WaitlistStatuses`, `ComplaintPriorities`, `ComplaintStatuses`, `RetentionStatuses`, `InsightSources`, `EmailSendStatuses`, `CustomFieldTypes`, `CategoryKinds`, `GmailConnectionStatuses`, `RestockStatuses`, `RiskReasons`, `ConversationKinds`, `NotificationKinds`, `EmailBlockTypes`, and Master's `CompanyStatuses`) are seeded by EF migrations and are **not** truncated by reset scripts.

### Check
- **SQL runner:** `tools\Invoke-AppSql.ps1 -Database <MasterCrm|TenantA_Aperture|TenantB_Aperture|TenantC_Aperture> -Query "..."` (reads connection strings from `appsettings.json` or `dotnet user-secrets`; never prints passwords).
- **Isolation proof:** `tools\checks\Check-Isolation.ps1` connects as Tenant A's SQL login and verifies own-table access plus SQL `Msg 916` denial on Tenant B and Master.
- **Layer & contract checks:** `tools\checks\Check-Layers.ps1`, `Check-Master.ps1`, `Check-TenantCache.ps1`, `Check-Branches.ps1`, `Check-Consent.ps1`, `Check-Sync.ps1`, `Check-RevisionApi.ps1`, `Check-RetentionRules.ps1`, `Check-Evidence.ps1`, `Check-GmailSdk.ps1`, `Compare-BiSummary.ps1`, `Compare-Get.ps1`, and `Compare-Errors.ps1`.
- **200+ transactions proof:** `SELECT COUNT(*) FROM dbo.Purchases WHERE IsVoided = 0;` returns **214** (Tenant A), **1,665** (Tenant B), and **644** (Tenant C).

---

## 3. Naming Convention & Time Rule

### Naming Convention
- **Tables:** Plural PascalCase for countable entities (`Customers`, `Receipts`, `Purchases`, `Inquiries`, `Complaints`, `RetentionActions`, `Users`, `Branches`). `Feedback` stays singular because "feedback" is an uncountable English noun.
- **Keys:** Surrogate integer primary keys (`<Entity>Id`, e.g., `CustomerId`, `ReceiptId`, `PurchaseId`), code-keyed lookup tables (`Code` in tenant lookups, `StatusCode` in `CompanyStatuses`, `PlanCode` in `Plans`), and `nvarchar(450)` for `Users.UserId` (matching ASP.NET Core Identity's `AspNetUsers.Id`).
- **Constraints & Indexes:** Explicit deterministic prefixes across every table — `PK_` (primary key), `FK_` (foreign key), `UQ_` / `IX_` (unique / non-unique indexes), `CK_` (check constraint), and `DF_<Table>_<Column>` (default constraint; **0 system-generated `DF__*` names** in Master or any Tenant DB).
- **Views & Stored Procedures:** `vw_<PascalCase>` (`vw_CustomerRisk`, `vw_ItemAvailability`) and `usp_<VerbNoun>` (`usp_RecordPurchase`, `usp_VoidPurchase`, `usp_SetStockCount`, `usp_AddToStock`).

### Time Rule
- **Master database (`MasterCrm`):** Timestamps (`Companies.CreatedAt`, `CompanyDatabases.CreatedAt`, `AspNetUsers.CreatedAt`, `AspNetUsers.LastSignInAt`) are stored in **UTC** (`SYSUTCDATETIME()` / `DateTime.UtcNow`).
- **Tenant databases (`Tenant*_Aperture`):** Business dates and timestamps (`PurchaseDate`, `CreatedAt`, `ResolvedAt`, `LastUpdatedAt`, `OutcomeAt`, `SentAt`, etc.) are stored in **Philippine Time (`UTC+08:00`, `Asia/Manila` / `Singapore Standard Time`)** via `StoreClock` (`Aperture.infrastructure\Time\StoreClock.cs`) and `DATEADD(HOUR, 8, SYSUTCDATETIME())` inside SQL views/procedures, because the hosted MonsterASP SQL server clock runs in `UTC+01:00`.

---

## 4. Multi-Tenancy & Isolation

- **Database-per-tenant:** Every store has its own SQL Server database (`TenantA_Aperture` → `db79618`, `TenantB_Aperture` → `db79622`, `TenantC_Aperture` → `db79624`). No customer, receipt, interaction, or BI record is ever shared across tenants.
- **Per-tenant SQL login:** Each tenant database has its own SQL Server principal granted access **only** to that tenant database. Cross-database queries from Tenant A's login to Tenant B or `MasterCrm` fail with **SQL Server Msg 916** (verified by `tools\checks\Check-Isolation.ps1`).
- **Encrypted credentials in Master:** `MasterCrm.dbo.CompanyDatabases` stores `SqlUserId` and `SqlPasswordEnc`, encrypted at the application layer with **AES-256-GCM** (`Aperture.infrastructure\Security\SecretProtector.cs`, `v1:` prefix) using an out-of-database key stored in `dotnet user-secrets` / environment configuration.
- **Runtime resolution & status guard:** `TenantDatabaseResolver` caches the decrypted per-tenant connection string per `CompanyId`, and `TenantStatusGuard` verifies the tenant's `Status = 'Active'` and `SubscriptionEnd >= today` on every `/tenant/*` request (60-second cache, invalidated immediately on suspend/reactivate).
- **Tenant `Users` table:** Each tenant database keeps a synchronized `dbo.Users` table (`UserId` = `AspNetUsers.Id`, `BranchId`, `FullName`, `Role`, `IsActive`) so every staff audit column (`CreatedBy`, `VoidedBy`, `ResolvedBy`, `ChangedBy`, `CountedBy`, `AssignedToUserId`, `OutcomeByUserId`, `SentByUserId`, `ConnectedByUserId`, `EmailOptInByUserId`) has a real intra-database foreign key without ever issuing cross-database joins to `MasterCrm`.

---

## 5. Backup, Recovery, and Operations (`P3-09`)

- **Hosting & Recovery Model:** All four databases run on MonsterASP SQL Server (compatibility level `170`, collation `SQL_Latin1_General_CP1_CI_AS`, `PAGE_VERIFY = CHECKSUM`, `RECOVERY = SIMPLE`, `RCSI = OFF`).
- **Backup Cadence & Targets:**
  - **Pre-migration / Pre-contract backups:** Before any destructive or contract migration, export affected tables to `03 Source Code\ApertureCRM-Archive\` and download a `.bak` backup from the MonsterASP control panel (per-database Backup/Restore panel).
  - **Operational RPO / RTO (shared hosting tier):** Daily scheduled `.bak` export retained for 7 days (RPO ≤ 24 hours, RTO ≤ 1 hour via MonsterASP restore + `Update-AllDatabases.ps1`). For a production store requiring point-in-time recovery (RPO ≤ 5 minutes) and non-blocking dashboard reads, migrate to a dedicated SQL Server / Azure SQL tier with `FULL` recovery model, automated log backups, and `READ_COMMITTED_SNAPSHOT ON`.
- **Fresh-DB Provisioning Proof:** Verified cleanly on throwaway SQL Server LocalDB (`MSSQLLocalDB`) via `dotnet ef database update` (`docs\final\p5\fresh-db-proof.txt` — Master: 12 tables, 10 FKs, 0 system defaults, 11 `MS_Description`s; Tenant: 54 tables, 96 FKs, 34 CHECKs, 0 system defaults, 2 views, 4 hardened stored procedures, 56 `MS_Description`s).

---

## 6. Names in the Lab Documents (D12 Crosswalk)

Where `01 Documentation\LAB-REQUIREMENTS.md` uses conceptual names from the initial design, the table below maps each one to the built database object (corresponding paste-ready doc updates live in `docs\revision-mvc-db\LAB-DOC-CHANGES.md`):

| Name in `LAB-REQUIREMENTS.md` | Built Object in Aperture CRM | Why |
|---|---|---|
| `ApertureCRM_Master` | `MasterCrm` (`db79602` on MonsterASP) | MonsterASP assigns physical DB names; logical name is `MasterCrm`. |
| `Tenants` | `Companies` + `CompanyDatabases` | Separates tenant subscription metadata (`Companies`) from DB connection routing (`CompanyDatabases`) in 3NF. |
| `TenantLogins`, `SuperAdmins` | ASP.NET Core Identity (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`) | Unified Identity store with PBKDF2 password hashing, lockout, and role claims (`SuperAdmin`, `AdminClient`, `Manager`, `Staff`). |
| `Tenants.TenantSqlUser`, `TenantSqlPassword`, `ENCRYPTBYKEY` | `CompanyDatabases.SqlUserId`, `SqlPasswordEnc` (AES-256-GCM `SecretProtector`, `v1:`) | Application-layer AES-256-GCM with an out-of-DB key is stronger than DB-resident keys on shared hosting. |
| `usp_TenantLogin`, `aperture_gateway` | `POST /auth/login` (`AuthController` → `AuthService` → `AuthRepository` + `TenantDatabaseResolver`) | WinForms client talks to the REST API over HTTPS/JWT, never directly to SQL Server. |
| `aperture_t_shuttercorner` | Host-issued per-tenant SQL logins (`db79618`, `db79622`, `db79624`) | Identical per-tenant SQL isolation (`Msg 916`), using MonsterASP login names. |
| Tenant `Users` table with `BranchId` | `dbo.Users` (added in R6/R7 under D2) | Matches §6 directly with real FKs from all staff-audit columns. |
| `Items`, `ItemStock` | `Products`, `Inventories` | Covers both stocked products and non-stocked services (`ProductCategories.Kind`). |
| `vw_ItemAvailability` | `dbo.vw_ItemAvailability` (added in R6/R7 under D17) | Matches §3.1 directly; joins `Products`, `Branches`, `ProductCategories`, `Inventories`, `Inquiries` waitlists, and `TenantSettings`. |
| `TenantSchema.sql` | `Aperture.infrastructure\Database\Scripts\TenantSchema.sql` (and `MasterSchema.sql`) | Generated directly from EF Core migrations (`--idempotent`). |
| `ComplaintSlaDays` | `TenantSettings.ComplaintTimeLimitDays` | Domain-clearer column name used consistently across UI, API, and `vw_CustomerRisk`. |
| `RetentionActions.AssignedTo` | `RetentionActions.AssignedToUserId` | Explicitly denotes a foreign key to `Users(UserId)`. |
| `Purchases` (header + lines combined) | `Receipts` (header) + `Purchases` (line items, FK `ReceiptId`) | 2NF/3NF split (D1) while preserving `SELECT COUNT(*) FROM dbo.Purchases WHERE IsVoided = 0` (200+ proof) and per-line voiding. |
