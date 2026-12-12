# Aperture CRM — Data Dictionary (`DATA-DICTIONARY.md`)

Generated directly from the live **Phase R7 (`mvcdb-r7`)** schema metadata of `MasterCrm` (**11 tables, 66 columns, 10 FKs, 2 CHECKs**) and `TenantC_Aperture` (**36 tables, 256 columns, 62 FKs, 20 CHECKs, 2 views, 4 stored procedures**). Every default constraint uses an explicit `DF_<Table>_<Column>` name (0 system-generated `DF__*` defaults).

---

## 1. Master Database (`MasterCrm` — 11 Tables)

### `dbo.AspNetRoleClaims`
**Purpose:** Standard ASP.NET Core Identity role claims table.

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Id` | `int IDENTITY` | NOT NULL | — | **PK** | ASP.NET Core Identity GUID string primary key. |
| `RoleId` | `nvarchar(450)` | NOT NULL | — | FK → `AspNetRoles(Id)` [CASCADE] | Role key (`AspNetRoles.Id`). |
| `ClaimType` | `nvarchar(max)` | NULL | — | — | ASP.NET Core Identity claim type. |
| `ClaimValue` | `nvarchar(max)` | NULL | — | — | ASP.NET Core Identity claim value. |

### `dbo.AspNetRoles`
**Purpose:** Application roles (`SuperAdmin`, `AdminClient`, `Manager`, `Staff`) managed by ASP.NET Core Identity.

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Id` | `nvarchar(450)` | NOT NULL | — | **PK** | ASP.NET Core Identity GUID string primary key. |
| `Name` | `nvarchar(256)` | NULL | — | — | Display name. |
| `NormalizedName` | `nvarchar(256)` | NULL | — | UQ (`RoleNameIndex`) `([NormalizedName] IS NOT NULL)` | Uppercase canonical role name. |
| `ConcurrencyStamp` | `nvarchar(max)` | NULL | — | — | Optimistic concurrency token managed by Identity. |

### `dbo.AspNetUserClaims`
**Purpose:** Standard ASP.NET Core Identity user claims table.

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Id` | `int IDENTITY` | NOT NULL | — | **PK** | ASP.NET Core Identity GUID string primary key. |
| `UserId` | `nvarchar(450)` | NOT NULL | — | FK → `AspNetUsers(Id)` [CASCADE] | Staff user key (`AspNetUsers.Id` GUID string). |
| `ClaimType` | `nvarchar(max)` | NULL | — | — | ASP.NET Core Identity claim type. |
| `ClaimValue` | `nvarchar(max)` | NULL | — | — | ASP.NET Core Identity claim value. |

### `dbo.AspNetUserLogins`
**Purpose:** Standard ASP.NET Core Identity external login provider mappings.

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `LoginProvider` | `nvarchar(450)` | NOT NULL | — | **PK** | External login provider identifier. |
| `ProviderKey` | `nvarchar(450)` | NOT NULL | — | **PK** | External login provider user key. |
| `ProviderDisplayName` | `nvarchar(max)` | NULL | — | — | Human-readable external provider name. |
| `UserId` | `nvarchar(450)` | NOT NULL | — | FK → `AspNetUsers(Id)` [CASCADE] | Staff user key (`AspNetUsers.Id` GUID string). |

### `dbo.AspNetUserRoles`
**Purpose:** Many-to-many join mapping each `AspNetUsers` account to its role in `AspNetRoles`.

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `UserId` | `nvarchar(450)` | NOT NULL | — | **PK**; FK → `AspNetUsers(Id)` [CASCADE] | Staff user key (`AspNetUsers.Id` GUID string). |
| `RoleId` | `nvarchar(450)` | NOT NULL | — | **PK**; FK → `AspNetRoles(Id)` [CASCADE] | Role key (`AspNetRoles.Id`). |

### `dbo.AspNetUsers`
**Purpose:** Platform and store user accounts (ASP.NET Core Identity) with company/branch assignment, active flag, and UTC sign-in audit (UC-01, UC-09, Login).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Id` | `nvarchar(450)` | NOT NULL | — | **PK** | ASP.NET Core Identity GUID string primary key. |
| `UserName` | `nvarchar(256)` | NULL | — | — | Login username (ASCII-normalized). |
| `NormalizedUserName` | `nvarchar(256)` | NULL | — | UQ (`UserNameIndex`) `([NormalizedUserName] IS NOT NULL)` | Uppercase canonical username for Identity lookups. |
| `Email` | `nvarchar(256)` | NULL | — | — | Optional user email address. |
| `NormalizedEmail` | `nvarchar(256)` | NULL | — | — | Uppercase canonical email for Identity lookups. |
| `EmailConfirmed` | `bit` | NOT NULL | — | — | ASP.NET Core Identity email verification flag. |
| `PasswordHash` | `nvarchar(max)` | NULL | — | — | PBKDF2 password hash managed by ASP.NET Core Identity. |
| `SecurityStamp` | `nvarchar(max)` | NULL | — | — | Identity token invalidation stamp rotated on credential changes. |
| `ConcurrencyStamp` | `nvarchar(max)` | NULL | — | — | Optimistic concurrency token managed by Identity. |
| `PhoneNumber` | `nvarchar(max)` | NULL | — | — | Optional Identity phone number. |
| `PhoneNumberConfirmed` | `bit` | NOT NULL | — | — | Identity phone verification flag. |
| `TwoFactorEnabled` | `bit` | NOT NULL | — | — | Identity two-factor auth toggle. |
| `LockoutEnd` | `datetimeoffset` | NULL | — | — | UTC timestamp until which failed-login lockout applies. |
| `LockoutEnabled` | `bit` | NOT NULL | — | — | Whether failed-login lockout is enabled for this account. |
| `AccessFailedCount` | `int` | NOT NULL | — | — | Consecutive failed login counter. |
| `BranchId` | `int` | NOT NULL | `((1))` (`DF_AspNetUsers_BranchId`) | — | Assigned or transaction branch foreign key (`Branches.BranchId`). |
| `CompanyId` | `int` | NULL | — | FK → `Companies(CompanyId)` | Surrogate key identifying a tenant company. |
| `CreatedAt` | `datetime2` | NOT NULL | `(sysutcdatetime())` (`DF_AspNetUsers_CreatedAt`) | — | Creation timestamp (UTC in Master; Philippine Time UTC+08:00 in Tenant). |
| `FullName` | `nvarchar(100)` | NOT NULL | `(N'')` (`DF_AspNetUsers_FullName`) | — | Staff member display name shown in UI and audit joins. |
| `IsActive` | `bit` | NOT NULL | `(CONVERT([bit],(1)))` (`DF_AspNetUsers_IsActive`) | — | Active/soft-delete toggle (1 = active, 0 = deactivated). |
| `LastSignInAt` | `datetime2` | NULL | — | — | Most recent successful login timestamp (UTC). |
| `MustChangePassword` | `bit` | NOT NULL | `(CONVERT([bit],(0)))` (`DF_AspNetUsers_MustChangePassword`) | — | If 1, user must change their temporary password after sign-in. |

### `dbo.AspNetUserTokens`
**Purpose:** Standard ASP.NET Core Identity user authentication tokens.

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `UserId` | `nvarchar(450)` | NOT NULL | — | **PK**; FK → `AspNetUsers(Id)` [CASCADE] | Staff user key (`AspNetUsers.Id` GUID string). |
| `LoginProvider` | `nvarchar(450)` | NOT NULL | — | **PK** | External login provider identifier. |
| `Name` | `nvarchar(450)` | NOT NULL | — | **PK** | Display name. |
| `Value` | `nvarchar(max)` | NULL | — | — | Stored text value. |

### `dbo.Companies`
**Purpose:** Registered tenant stores, plan assignment, subscription window, and active/suspended status (UC-09, UC-10, LF-R4–LF-R6).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `CompanyId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate key identifying a tenant company. |
| `CompanyCode` | `nvarchar(50)` | NOT NULL | — | UQ (`IX_Companies_CompanyCode`) | Unique tenant login code (e.g., `COMP001`, `COMP002`, `COMP003`). |
| `CompanyName` | `nvarchar(200)` | NOT NULL | — | — | Store business name. |
| `CreatedAt` | `datetime2` | NOT NULL | `(sysutcdatetime())` (`DF_Companies_CreatedAt`) | — | Creation timestamp (UTC in Master; Philippine Time UTC+08:00 in Tenant). |
| `PlanCode` | `nvarchar(10)` | NOT NULL | `(N'BASIC')` (`DF_Companies_PlanCode`) | FK → `Plans(PlanCode)` | Unique subscription tier code (`BASIC`, `STANDARD`, `PREMIUM`). |
| `Status` | `nvarchar(10)` | NOT NULL | `(N'Active')` (`DF_Companies_Status`) | FK → `CompanyStatuses(StatusCode)` | Current workflow or lifecycle status code. |
| `SubscriptionEnd` | `datetime2` | NOT NULL | — | — | Subscription expiry date/time (UTC); logins blocked once past end. |
| `SubscriptionStart` | `datetime2` | NOT NULL | — | — | Subscription start date/time (UTC). |

**CHECK constraints:** `CK_Companies_SubscriptionDates`: `([SubscriptionEnd]>=[SubscriptionStart])`

### `dbo.CompanyDatabases`
**Purpose:** Per-tenant SQL Server routing metadata and AES-256-GCM encrypted SQL login credentials (`v1:`) for database isolation (UC-09, LF-R7).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `CompanyDatabaseId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate key for a tenant database routing entry. |
| `CompanyId` | `int` | NOT NULL | — | FK → `Companies(CompanyId)`; UQ (`UQ_CompanyDatabases_ActiveCompany`) `([IsActive]=(1))` | Surrogate key identifying a tenant company. |
| `ServerName` | `nvarchar(200)` | NOT NULL | — | — | SQL Server host/instance address. |
| `DatabaseName` | `nvarchar(200)` | NOT NULL | — | — | Physical SQL Server database name (e.g., `db79624`). |
| `IsActive` | `bit` | NOT NULL | — | — | Active/soft-delete toggle (1 = active, 0 = deactivated). |
| `CredentialKey` | `nvarchar(60)` | NOT NULL | `(N'')` (`DF_CompanyDatabases_CredentialKey`) | — | Optional fallback credential configuration key (max 60 chars, D16). |
| `SqlPasswordEnc` | `nvarchar(512)` | NULL | — | — | AES-256-GCM encrypted SQL password (`v1:` prefix, `SecretProtector`). |
| `SqlUserId` | `nvarchar(128)` | NULL | — | — | Per-tenant SQL Server login name. |

**CHECK constraints:** `CK_CompanyDatabases_Encrypted`: `([SqlPasswordEnc] IS NULL OR [SqlPasswordEnc] like N'v1:%')`

### `dbo.CompanyStatuses`
**Purpose:** Code-keyed lookup table (`Active`, `Suspended`) enforcing valid tenant subscription states (D3, LF-R6).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `StatusCode` | `nvarchar(10)` | NOT NULL | — | **PK** | Natural code primary key for status lookup. |
| `DisplayName` | `nvarchar(40)` | NOT NULL | — | — | Human-readable label for the code. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

### `dbo.Plans`
**Purpose:** Subscription plan tiers (`BASIC`, `STANDARD`, `PREMIUM`) and monthly fees powering feature gating and Master BI revenue (UC-09, UC-10, LF-R2, LF-R3, LF-R5).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `PlanCode` | `nvarchar(10)` | NOT NULL | — | **PK** | Unique subscription tier code (`BASIC`, `STANDARD`, `PREMIUM`). |
| `PlanName` | `nvarchar(50)` | NOT NULL | — | — | Human-readable tier display name. |
| `MonthlyFee` | `decimal(10,2)` | NOT NULL | — | — | Monthly subscription fee in PHP used by Master BI revenue. |

---

## 2. Tenant Database (`Tenant*_Aperture` — 36 Tables)

### `dbo.Branches`
**Purpose:** Store branches (Main Branch + additional locations on Premium plans); scopes branch-level operations (UC-08, LF-R1).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `BranchId` | `int IDENTITY` | NOT NULL | — | **PK** | Assigned or transaction branch foreign key (`Branches.BranchId`). |
| `BranchName` | `nvarchar(80)` | NOT NULL | — | UQ (`UQ_Branches_BranchName`) | Unique branch name within the store. |
| `Address` | `nvarchar(200)` | NULL | — | — | Physical street address of the branch. |
| `IsActive` | `bit` | NOT NULL | — | — | Active/soft-delete toggle (1 = active, 0 = deactivated). |

### `dbo.CategoryKinds`
**Purpose:** Lookup table (`Product`, `Service`) enforcing `ProductCategories.Kind` (D3).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Code` | `nvarchar(8)` | NOT NULL | — | **PK** | Natural code primary key (or optional short code on `RetentionActionTypes`). |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — | Human-readable label for the code. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

### `dbo.ComplaintPriorities`
**Purpose:** Lookup table (`Low`, `Medium`, `High`) enforcing `Complaints.Priority` (D3).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Code` | `nvarchar(6)` | NOT NULL | — | **PK** | Natural code primary key (or optional short code on `RetentionActionTypes`). |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — | Human-readable label for the code. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

### `dbo.Complaints`
**Purpose:** Customer complaints with type, priority, status, optional receipt FK, and resolution audit (Staff: Low/Medium; Manager: High) (UC-03, L1-R3).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `ComplaintId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a complaint. |
| `BranchId` | `int` | NOT NULL | `((1))` (`DF_Complaints_BranchId`) | FK → `Branches(BranchId)` | Assigned or transaction branch foreign key (`Branches.BranchId`). |
| `CustomerId` | `int` | NOT NULL | — | FK → `Customers(CustomerId)` | Surrogate primary key for a customer. |
| `ComplaintTypeId` | `int` | NOT NULL | — | FK → `ComplaintTypes(ComplaintTypeId)` | Surrogate primary key for a store-defined complaint type. |
| `Priority` | `nvarchar(6)` | NOT NULL | — | FK → `ComplaintPriorities(Code)` | FK to `ComplaintPriorities(PriorityCode)` (`Low`, `Medium`, `High`). |
| `Details` | `nvarchar(500)` | NOT NULL | — | — | Customer question or inquiry summary. |
| `Status` | `nvarchar(12)` | NOT NULL | `(N'Open')` (`DF_Complaints_Status`) | FK → `ComplaintStatuses(Code)` | Current workflow or lifecycle status code. |
| `ResolutionNotes` | `nvarchar(500)` | NULL | — | — | Required notes explaining how the complaint was resolved. |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime()))` (`DF_Complaints_CreatedAt`) | — | Creation timestamp (UTC in Master; Philippine Time UTC+08:00 in Tenant). |
| `ResolvedAt` | `datetime2` | NULL | — | — | Timestamp when the complaint reached `Resolved` (PH time). |
| `CreatedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording which staff member created the row. |
| `ResolvedBy` | `nvarchar(450)` | NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording who resolved the complaint. |
| `ClientRowId` | `uniqueidentifier` | NULL | — | UQ (`UX_Complaints_ClientRowId`) `([ClientRowId] IS NOT NULL)` | Client-generated GUID for offline queue idempotency and duplicate detection. |
| `SyncedAt` | `datetime2` | NULL | — | — | Server timestamp when an offline-queued row was accepted via `/tenant/sync`. |
| `ReceiptId` | `int` | NULL | — | FK → `Receipts(ReceiptId)` | Optional FK to `Receipts(ReceiptId)` when the complaint relates to a specific receipt (D5). |

### `dbo.ComplaintStatusChanges`
**Purpose:** Append-only audit trail of status transitions on `Complaints` (UC-03, D4).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `ComplaintStatusChangeId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a complaint status history row. |
| `ComplaintId` | `int` | NOT NULL | — | FK → `Complaints(ComplaintId)` | Surrogate primary key for a complaint. |
| `FromStatus` | `nvarchar(12)` | NULL | — | FK → `ComplaintStatuses(Code)` | Previous status before the transition (NULL on initial creation). |
| `ToStatus` | `nvarchar(12)` | NOT NULL | — | FK → `ComplaintStatuses(Code)` | New status after the transition. |
| `Notes` | `nvarchar(500)` | NULL | — | — | Optional free-text staff notes. |
| `ChangedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime()))` (`DF_ComplaintStatusChanges_ChangedAt`) | — | Timestamp of the status change (PH time). |
| `ChangedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording who made the status change. |
| `ClientRowId` | `uniqueidentifier` | NULL | — | UQ (`UQ_ComplaintStatusChanges_ClientRowId`) `([ClientRowId] IS NOT NULL)` | Client-generated GUID for offline queue idempotency and duplicate detection. |
| `SyncedAt` | `datetime2` | NULL | — | — | Server timestamp when an offline-queued row was accepted via `/tenant/sync`. |

### `dbo.ComplaintStatuses`
**Purpose:** Lookup table (`Open`, `In Progress`, `Resolved`) enforcing `Complaints.Status` and `ComplaintStatusChanges` (D3).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Code` | `nvarchar(12)` | NOT NULL | — | **PK** | Natural code primary key (or optional short code on `RetentionActionTypes`). |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — | Human-readable label for the code. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

### `dbo.ComplaintTypes`
**Purpose:** Store-defined complaint categories powering complaint logging and BI Graph 3 (UC-11, L1-R3, L1-R7).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `ComplaintTypeId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a store-defined complaint type. |
| `Name` | `nvarchar(60)` | NOT NULL | — | UQ (`IX_ComplaintTypes_Name`) | Unique store-defined complaint type name. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |
| `IsActive` | `bit` | NOT NULL | — | — | Active/soft-delete toggle (1 = active, 0 = deactivated). |

### `dbo.CustomerFieldValues`
**Purpose:** EAV values storing each customer's answer to each store-defined custom field (UC-11, L1-R7).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `CustomerId` | `int` | NOT NULL | — | **PK**; FK → `Customers(CustomerId)` | Surrogate primary key for a customer. |
| `FieldId` | `int` | NOT NULL | — | **PK**; FK → `CustomFields(FieldId)` | Surrogate primary key for a store-defined custom field. |
| `Value` | `nvarchar(200)` | NOT NULL | — | — | Customer's value for this custom field (stored as text; validated by `CustomFields.FieldType`). |
| `ClientRowId` | `uniqueidentifier` | NULL | — | UQ (`UX_CustomerFieldValues_ClientRowId`) `([ClientRowId] IS NOT NULL)` | Client-generated GUID for offline queue idempotency and duplicate detection. |
| `SyncedAt` | `datetime2` | NULL | — | — | Server timestamp when an offline-queued row was accepted via `/tenant/sync`. |

### `dbo.Customers`
**Purpose:** Customer profiles, normalized mobile numbers, promo-email consent audit, and home branch assignment (UC-02, L1-R1, FLD-02).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `CustomerId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a customer. |
| `CustomerCode` | `nvarchar(20)` | NOT NULL | — | UQ (`IX_Customers_CustomerCode`) | Unique store customer code (e.g., `CUST001`). |
| `CustomerName` | `nvarchar(200)` | NOT NULL | — | — | Customer full name. |
| `ContactNumber` | `nvarchar(11)` | NOT NULL | — | UQ (`IX_Customers_ContactNumber`) | Unique normalized Philippine mobile number (`09XXXXXXXXX`, 11 digits). |
| `EmailAddress` | `nvarchar(256)` | NULL | — | — | Optional customer email address (or connected store Gmail address). |
| `IsActive` | `bit` | NOT NULL | — | — | Active/soft-delete toggle (1 = active, 0 = deactivated). |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime()))` (`DF_Customers_CreatedAt`) | — | Creation timestamp (UTC in Master; Philippine Time UTC+08:00 in Tenant). |
| `BranchId` | `int` | NOT NULL | `((1))` (`DF_Customers_BranchId`) | FK → `Branches(BranchId)` | Assigned or transaction branch foreign key (`Branches.BranchId`). |
| `ClientRowId` | `uniqueidentifier` | NULL | — | UQ (`UX_Customers_ClientRowId`) `([ClientRowId] IS NOT NULL)` | Client-generated GUID for offline queue idempotency and duplicate detection. |
| `SyncedAt` | `datetime2` | NULL | — | — | Server timestamp when an offline-queued row was accepted via `/tenant/sync`. |
| `EmailOptIn` | `bit` | NOT NULL | `(CONVERT([bit],(0)))` (`DF_Customers_EmailOptIn`) | — | Whether the customer gave explicit consent to receive promotional/retention emails. |
| `EmailOptInAt` | `datetime2` | NULL | — | — | Timestamp when promotional email consent was recorded (PH time). |
| `EmailOptInSource` | `nvarchar(20)` | NULL | — | — | Where consent was captured (`Counter`, `Edit`, etc.). |
| `EmailOptOutAt` | `datetime2` | NULL | — | — | Timestamp when the customer opted out or unsubscribed (PH time). |
| `UnsubscribeToken` | `uniqueidentifier` | NULL | — | UQ (`IX_Customers_UnsubscribeToken`) `([UnsubscribeToken] IS NOT NULL)` | Random URL-safe token used for one-click `/unsubscribe` links. |
| `EmailOptInByUserId` | `nvarchar(450)` | NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording which staff member captured consent. |

### `dbo.CustomFieldOptions`
**Purpose:** 1NF child table storing allowed option values and display order for `Choice`-type custom fields (UC-11, D6).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `CustomFieldOptionId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a custom field choice option. |
| `FieldId` | `int` | NOT NULL | — | FK → `CustomFields(FieldId)`; UQ (FieldId, OptionValue) | Surrogate primary key for a store-defined custom field. |
| `OptionValue` | `nvarchar(80)` | NOT NULL | — | UQ (FieldId, OptionValue) | Single atomic choice label (1NF, replaces pipe-delimited `Choices`). |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

### `dbo.CustomFields`
**Purpose:** Store-defined extra customer fields (up to 10 active: Text, Number, Date, Choice) requiring no schema change (UC-11, L1-R7).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `FieldId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a store-defined custom field. |
| `Label` | `nvarchar(60)` | NOT NULL | — | UQ (`IX_CustomFields_Label`) | Unique display label shown in the customer form for this custom field. |
| `FieldType` | `nvarchar(8)` | NOT NULL | `(N'Text')` (`DF_CustomFields_FieldType`) | FK → `CustomFieldTypes(Code)` | FK to `CustomFieldTypes(TypeCode)` (`Text`, `Number`, `Date`, `Choice`). |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |
| `IsActive` | `bit` | NOT NULL | — | — | Active/soft-delete toggle (1 = active, 0 = deactivated). |
| `IsRequired` | `bit` | NOT NULL | `(CONVERT([bit],(0)))` (`DF_CustomFields_IsRequired`) | — | Whether the field must be filled when saving a customer. |

### `dbo.CustomFieldTypes`
**Purpose:** Lookup table (`Text`, `Number`, `Date`, `Choice`) enforcing `CustomFields.FieldType` (D3).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Code` | `nvarchar(8)` | NOT NULL | — | **PK** | Natural code primary key (or optional short code on `RetentionActionTypes`). |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — | Human-readable label for the code. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

### `dbo.EmailSends`
**Purpose:** Audit log of every retention/promotional email attempt, delivery outcome, and optional link to `RetentionActions` (UC-07 / Email).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `SendId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for an email send log entry. |
| `ActionId` | `int` | NOT NULL | — | FK → `RetentionActions(ActionId)`; UQ (`IX_EmailSends_ActionId`) | Optional FK to `RetentionActions(ActionId)` when sent as part of a retention action. |
| `CustomerId` | `int` | NOT NULL | — | FK → `Customers(CustomerId)` | Surrogate primary key for a customer. |
| `ToAddress` | `nvarchar(256)` | NOT NULL | — | — | Actual delivery email address (rerouted to store inbox when `TestMode = 1`). |
| `IntendedAddress` | `nvarchar(256)` | NOT NULL | — | — | Original customer email address targeted by the send. |
| `Subject` | `nvarchar(200)` | NOT NULL | — | — | Email subject line (supports safe merge tokens). |
| `Body` | `nvarchar(max)` | NOT NULL | — | — | Email body text/template. |
| `GmailMessageId` | `nvarchar(64)` | NULL | — | — | Gmail API message ID returned when delivery succeeded. |
| `Status` | `nvarchar(12)` | NOT NULL | — | FK → `EmailSendStatuses(Code)` | Current workflow or lifecycle status code. |
| `Error` | `nvarchar(300)` | NULL | — | — | Diagnostic message stored when `Status = Failed` (redacted of secrets). |
| `TestMode` | `bit` | NOT NULL | — | — | 1 if sent in test mode (redirected to the store inbox instead of the customer). |
| `SentAt` | `datetime2` | NOT NULL | — | — | Timestamp when Gmail accepted the message (PH time). |
| `SentByUserId` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording which staff member initiated the send. |
| `Attempts` | `smallint` | NOT NULL | — | — | Number of send/retry attempts made for this message. |

### `dbo.EmailSendStatuses`
**Purpose:** Lookup table (`Pending`, `Sent`, `Failed`) enforcing `EmailSends.Status` (D3).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Code` | `nvarchar(12)` | NOT NULL | — | **PK** | Natural code primary key (or optional short code on `RetentionActionTypes`). |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — | Human-readable label for the code. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

### `dbo.EmailTemplates`
**Purpose:** Reusable promotional and retention email templates managed by store admins (UC-07 / Email).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `TemplateId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for an email template. |
| `Name` | `nvarchar(60)` | NOT NULL | — | UQ (`IX_EmailTemplates_Name`) | Unique template display name. |
| `Subject` | `nvarchar(150)` | NOT NULL | — | — | Email subject line (supports safe merge tokens). |
| `Body` | `nvarchar(4000)` | NOT NULL | — | — | Email body text/template. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |
| `IsActive` | `bit` | NOT NULL | — | — | Active/soft-delete toggle (1 = active, 0 = deactivated). |

### `dbo.Feedback`
**Purpose:** Customer satisfaction ratings (1–5) and comments powering BI Graph 4 and low-rating risk detection (UC-03, L1-R4).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `FeedbackId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a feedback entry. |
| `BranchId` | `int` | NOT NULL | `((1))` (`DF_Feedback_BranchId`) | FK → `Branches(BranchId)` | Assigned or transaction branch foreign key (`Branches.BranchId`). |
| `CustomerId` | `int` | NOT NULL | — | FK → `Customers(CustomerId)` | Surrogate primary key for a customer. |
| `Rating` | `tinyint` | NOT NULL | — | — | Customer satisfaction score from 1 to 5 (`CK_Feedback_Rating`). |
| `Comment` | `nvarchar(500)` | NULL | — | — | Optional customer feedback comment. |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime()))` (`DF_Feedback_CreatedAt`) | — | Creation timestamp (UTC in Master; Philippine Time UTC+08:00 in Tenant). |
| `CreatedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording which staff member created the row. |
| `ClientRowId` | `uniqueidentifier` | NULL | — | UQ (`UX_Feedback_ClientRowId`) `([ClientRowId] IS NOT NULL)` | Client-generated GUID for offline queue idempotency and duplicate detection. |
| `SyncedAt` | `datetime2` | NULL | — | — | Server timestamp when an offline-queued row was accepted via `/tenant/sync`. |

**CHECK constraints:** `CK_Feedback_Rating`: `([Rating]>=(1) AND [Rating]<=(5))`

### `dbo.GmailConnections`
**Purpose:** Single-row (`ConnectionId = 1`) store Gmail OAuth connection metadata with encrypted refresh token (`v1:`).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `ConnectionId` | `int` | NOT NULL | — | **PK** | Single-row primary key (`CHECK (ConnectionId = 1)`). |
| `RefreshTokenEnc` | `nvarchar(1024)` | NOT NULL | — | — | AES-256-GCM encrypted Gmail OAuth refresh token (`v1:`). |
| `ConnectedAt` | `datetime2` | NOT NULL | — | — | Timestamp when Gmail OAuth was connected (PH time). |
| `Status` | `nvarchar(12)` | NOT NULL | — | FK → `GmailConnectionStatuses(Code)` | Current workflow or lifecycle status code. |
| `LastError` | `nvarchar(300)` | NULL | — | — | Most recent Gmail OAuth or send failure message. |
| `LastErrorAt` | `datetime2` | NULL | — | — | Timestamp of the most recent Gmail connection error (PH time). |
| `ConnectedByUserId` | `nvarchar(450)` | NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording which AdminClient connected Gmail. |

**CHECK constraints:** `CK_GmailConnections_Encrypted`: `([RefreshTokenEnc] like N'v1:%')`; `CK_GmailConnections_SingleRow`: `([ConnectionId]=(1))`

### `dbo.GmailConnectionStatuses`
**Purpose:** Lookup table (`Connected`, `Expired`) enforcing `GmailConnections.Status` (D3).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Code` | `nvarchar(12)` | NOT NULL | — | **PK** | Natural code primary key (or optional short code on `RetentionActionTypes`). |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — | Human-readable label for the code. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

### `dbo.Inquiries`
**Purpose:** Customer inquiries by category/product/channel, conversion tracking (`ConvertedReceiptId`), and out-of-stock waitlist workflow (UC-03, UC-12, L1-R2, L1-R8).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `InquiryId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for an inquiry. |
| `BranchId` | `int` | NOT NULL | `((1))` (`DF_Inquiries_BranchId`) | FK → `Branches(BranchId)` | Assigned or transaction branch foreign key (`Branches.BranchId`). |
| `CustomerId` | `int` | NOT NULL | — | FK → `Customers(CustomerId)` | Surrogate primary key for a customer. |
| `CategoryId` | `int` | NULL | — | FK → `ProductCategories(CategoryId)` | Surrogate primary key for a product/service category. |
| `ProductId` | `int` | NULL | — | FK → `Products(ProductId)` | Surrogate primary key for a catalog product or service. |
| `Subject` | `nvarchar(150)` | NOT NULL | — | — | Email subject line (supports safe merge tokens). |
| `Channel` | `nvarchar(10)` | NOT NULL | — | FK → `InquiryChannels(Code)` | FK to `InquiryChannels(ChannelCode)` (`Walk-in`, `Phone`, `Facebook`, `Email`). |
| `Status` | `nvarchar(17)` | NOT NULL | `(N'Open')` (`DF_Inquiries_Status`) | FK → `InquiryStatuses(Code)` | Current workflow or lifecycle status code. |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime()))` (`DF_Inquiries_CreatedAt`) | — | Creation timestamp (UTC in Master; Philippine Time UTC+08:00 in Tenant). |
| `CreatedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording which staff member created the row. |
| `WaitlistStatus` | `nvarchar(14)` | NULL | — | FK → `WaitlistStatuses(Code)` | Optional FK to `WaitlistStatuses(StatusCode)` (`Waiting`, `Contacted`, `Sold`, `Cancelled`). |
| `WaitlistUpdatedAt` | `datetime2` | NULL | — | — | Timestamp of the last waitlist status update (PH time). |
| `ClientRowId` | `uniqueidentifier` | NULL | — | UQ (`UX_Inquiries_ClientRowId`) `([ClientRowId] IS NOT NULL)` | Client-generated GUID for offline queue idempotency and duplicate detection. |
| `SyncedAt` | `datetime2` | NULL | — | — | Server timestamp when an offline-queued row was accepted via `/tenant/sync`. |
| `ConvertedReceiptId` | `int` | NULL | — | FK → `Receipts(ReceiptId)` | Optional FK to `Receipts(ReceiptId)` linking a converted inquiry to its sale (D5). |

**CHECK constraints:** `CK_Inquiries_Waiting`: `([Status]<>'Waiting for Stock' OR [ProductId] IS NOT NULL)`

### `dbo.InquiryChannels`
**Purpose:** Lookup table (`Walk-in`, `Phone`, `Facebook`, `Email`) enforcing `Inquiries.Channel` (D3).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Code` | `nvarchar(10)` | NOT NULL | — | **PK** | Natural code primary key (or optional short code on `RetentionActionTypes`). |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — | Human-readable label for the code. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

### `dbo.InquiryStatusChanges`
**Purpose:** Append-only audit trail of status and waitlist transitions on `Inquiries` (UC-03, D4).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `InquiryStatusChangeId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for an inquiry status history row. |
| `InquiryId` | `int` | NOT NULL | — | FK → `Inquiries(InquiryId)` | Surrogate primary key for an inquiry. |
| `FromStatus` | `nvarchar(17)` | NULL | — | — | Previous status before the transition (NULL on initial creation). |
| `ToStatus` | `nvarchar(17)` | NOT NULL | — | — | New status after the transition. |
| `Notes` | `nvarchar(500)` | NULL | — | — | Optional free-text staff notes. |
| `ChangedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime()))` (`DF_InquiryStatusChanges_ChangedAt`) | — | Timestamp of the status change (PH time). |
| `ChangedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording who made the status change. |
| `ClientRowId` | `uniqueidentifier` | NULL | — | UQ (`UQ_InquiryStatusChanges_ClientRowId`) `([ClientRowId] IS NOT NULL)` | Client-generated GUID for offline queue idempotency and duplicate detection. |
| `SyncedAt` | `datetime2` | NULL | — | — | Server timestamp when an offline-queued row was accepted via `/tenant/sync`. |

**CHECK constraints:** `CK_InquiryStatusChanges_FromStatus`: `([FromStatus] IS NULL OR ([FromStatus]=N'Not interested' OR [FromStatus]=N'Sold' OR [FromStatus]=N'Contacted' OR [FromStatus]=N'Waiting' OR [FromStatus]=N'Closed' OR [FromStatus]=N'Converted' OR [FromStatus]=N'Waiting for Stock' OR [FromStatus]=N'Open'))`; `CK_InquiryStatusChanges_ToStatus`: `([ToStatus]=N'Not interested' OR [ToStatus]=N'Sold' OR [ToStatus]=N'Contacted' OR [ToStatus]=N'Waiting' OR [ToStatus]=N'Closed' OR [ToStatus]=N'Converted' OR [ToStatus]=N'Waiting for Stock' OR [ToStatus]=N'Open')`

### `dbo.InquiryStatuses`
**Purpose:** Lookup table (`Open`, `Waiting for stock`, `Converted`, `Closed`) enforcing `Inquiries.Status` (D3).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Code` | `nvarchar(17)` | NOT NULL | — | **PK** | Natural code primary key (or optional short code on `RetentionActionTypes`). |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — | Human-readable label for the code. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

### `dbo.InsightSources`
**Purpose:** Lookup table of the 13 BI graph and KPI insight sources enforcing `RetentionActions.InsightSource` (D3, L2-R4).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Code` | `nvarchar(40)` | NOT NULL | — | **PK** | Natural code primary key (or optional short code on `RetentionActionTypes`). |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — | Human-readable label for the code. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

### `dbo.Inventories`
**Purpose:** Per-branch stock quantities on hand for stocked products; updated atomically by `usp_RecordPurchase`, `usp_VoidPurchase`, `usp_SetStockCount`, and `usp_AddToStock` (UC-12, L1-R8).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `InventoryId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a product-at-branch stock row. |
| `ProductId` | `int` | NOT NULL | — | FK → `Products(ProductId)` [CASCADE]; UQ (ProductId, BranchId) | Surrogate primary key for a catalog product or service. |
| `QuantityOnHand` | `int` | NOT NULL | — | — | Current whole-unit stock count at this branch (`int >= 0`, D8). |
| `LastUpdatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime()))` (`DF_Inventories_LastUpdatedAt`) | — | Timestamp of last stock change at this branch (PH time). |
| `BranchId` | `int` | NOT NULL | `((1))` (`DF_Inventories_BranchId`) | FK → `Branches(BranchId)`; UQ (ProductId, BranchId) | Assigned or transaction branch foreign key (`Branches.BranchId`). |

**CHECK constraints:** `CK_Inventories_Qty`: `([QuantityOnHand]>=(0))`

### `dbo.PaymentMethods`
**Purpose:** Lookup table (`Cash`, `Card`, `GCash`, `Bank Transfer`) enforcing `Receipts.PaymentMethod` (D3).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Code` | `nvarchar(15)` | NOT NULL | — | **PK** | Natural code primary key (or optional short code on `RetentionActionTypes`). |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — | Human-readable label for the code. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

### `dbo.ProductCategories`
**Purpose:** Store-defined product and service categories (`Product` vs `Service`) used in catalog, inquiries, sales, and BI Graph 2 (UC-11, L1-R7).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `CategoryId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a product/service category. |
| `Name` | `nvarchar(60)` | NOT NULL | — | UQ (`IX_ProductCategories_Name`) | Unique product/service category name. |
| `Kind` | `nvarchar(8)` | NOT NULL | `(N'Product')` (`DF_ProductCategories_Kind`) | FK → `CategoryKinds(Code)` | FK to `CategoryKinds(KindCode)` (`Product` tracks stock; `Service` does not). |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |
| `IsActive` | `bit` | NOT NULL | — | — | Active/soft-delete toggle (1 = active, 0 = deactivated). |

### `dbo.Products`
**Purpose:** Catalog items and services tracked for counter sales, inquiries, and item availability (UC-04, UC-12, L1-R8).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `ProductId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a catalog product or service. |
| `ProductCode` | `nvarchar(50)` | NOT NULL | — | UQ (`IX_Products_ProductCode`) | Unique SKU / item code. |
| `ProductName` | `nvarchar(200)` | NOT NULL | — | — | Catalog item or service name. |
| `UnitPrice` | `decimal(18,2)` | NOT NULL | — | — | Optional catalog reference price in PHP (actual sale price is recorded on `Purchases.Amount`). |
| `IsActive` | `bit` | NOT NULL | — | — | Active/soft-delete toggle (1 = active, 0 = deactivated). |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime()))` (`DF_Products_CreatedAt`) | — | Creation timestamp (UTC in Master; Philippine Time UTC+08:00 in Tenant). |
| `CategoryId` | `int` | NULL | — | FK → `ProductCategories(CategoryId)` | Surrogate primary key for a product/service category. |

### `dbo.Purchases`
**Purpose:** Append-only sale line items linked to `Receipts(ReceiptId)` with item snapshot, quantity, amount, optional serial number, and per-line void audit (UC-04, L1-R5, 200+ proof, D1).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `PurchaseId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a sale line item. |
| `ProductId` | `int` | NULL | — | FK → `Products(ProductId)` | Surrogate primary key for a catalog product or service. |
| `ItemName` | `nvarchar(200)` | NOT NULL | — | — | Point-in-time snapshot of the item/service name as sold on the receipt. |
| `CategoryId` | `int` | NOT NULL | — | FK → `ProductCategories(CategoryId)` | Surrogate primary key for a product/service category. |
| `Quantity` | `smallint` | NOT NULL | — | — | Units purchased on this line (`> 0`). |
| `Amount` | `decimal(12,2)` | NOT NULL | — | — | Line total amount in PHP (`> 0`). |
| `IsVoided` | `bit` | NOT NULL | — | — | 1 if this line was voided (excluded from LTV and active sales); 0 if active. |
| `VoidReason` | `nvarchar(200)` | NULL | — | — | Controlled void reason selected at void time. |
| `VoidedAt` | `datetime2` | NULL | — | — | Timestamp when the line was voided (PH time). |
| `VoidedBy` | `nvarchar(450)` | NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording who voided the line. |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime()))` (`DF_Purchases_CreatedAt`) | — | Creation timestamp (UTC in Master; Philippine Time UTC+08:00 in Tenant). |
| `ClientRowId` | `uniqueidentifier` | NULL | — | UQ (`UX_Purchases_ClientRowId`) `([ClientRowId] IS NOT NULL)` | Client-generated GUID for offline queue idempotency and duplicate detection. |
| `SyncedAt` | `datetime2` | NULL | — | — | Server timestamp when an offline-queued row was accepted via `/tenant/sync`. |
| `SerialNo` | `nvarchar(40)` | NULL | — | — | Optional camera/lens serial number (up to 40 chars) for warranty/lookup. |
| `VoidNote` | `nvarchar(200)` | NULL | — | — | Optional extra explanation recorded when voiding a line. |
| `ReceiptId` | `int` | NOT NULL | — | FK → `Receipts(ReceiptId)` | Surrogate primary key for a counter sale receipt header. |

**CHECK constraints:** `CK_Purchases_Amount`: `([Amount]>(0))`; `CK_Purchases_Quantity`: `([Quantity]>(0))`

### `dbo.Receipts`
**Purpose:** Sale header (one row per counter receipt: receipt number, customer, branch, purchase date, payment method, staff) split from `Purchases` in 2NF/3NF (UC-04, L1-R5, D1).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `ReceiptId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a counter sale receipt header. |
| `BranchId` | `int` | NOT NULL | `((1))` (`DF_Receipts_BranchId`) | FK → `Branches(BranchId)` | Assigned or transaction branch foreign key (`Branches.BranchId`). |
| `CustomerId` | `int` | NOT NULL | — | FK → `Customers(CustomerId)` | Surrogate primary key for a customer. |
| `ReceiptNo` | `nvarchar(30)` | NOT NULL | — | UQ (`UQ_Receipts_ReceiptNo`) | Unique counter receipt number (e.g., `OR-2026-0001`). |
| `PurchaseDate` | `date` | NOT NULL | — | — | Business date of the sale (PH date). |
| `PaymentMethod` | `nvarchar(15)` | NOT NULL | `(N'Cash')` (`DF_Receipts_PaymentMethod`) | FK → `PaymentMethods(Code)` | FK to `PaymentMethods(PaymentMethodCode)` (`Cash`, `Card`, `GCash`, `Bank Transfer`). |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime()))` (`DF_Receipts_CreatedAt`) | — | Creation timestamp (UTC in Master; Philippine Time UTC+08:00 in Tenant). |
| `CreatedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording which staff member created the row. |
| `ClientRowId` | `uniqueidentifier` | NULL | — | UQ (`UQ_Receipts_ClientRowId`) `([ClientRowId] IS NOT NULL)` | Client-generated GUID for offline queue idempotency and duplicate detection. |
| `SyncedAt` | `datetime2` | NULL | — | — | Server timestamp when an offline-queued row was accepted via `/tenant/sync`. |

### `dbo.RetentionActions`
**Purpose:** BI-justified retention actions with risk-reason snapshot, insight source, justification (>= 15 chars), assignee, and outcome tracking (UC-07, L2-R4, L2-R5).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `ActionId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a retention action. |
| `CustomerId` | `int` | NOT NULL | — | FK → `Customers(CustomerId)`; UQ (`UX_RetentionActions_OnePending`) `([Status]=N'Pending')` | Surrogate primary key for a customer. |
| `ActionTypeId` | `int` | NOT NULL | — | FK → `RetentionActionTypes(ActionTypeId)` | Surrogate primary key for a store-defined retention action type. |
| `InsightSource` | `nvarchar(40)` | NOT NULL | — | FK → `InsightSources(Code)` | FK to `InsightSources(SourceCode)` citing which BI graph or KPI justified the action (L2-R4). |
| `RiskReasons` | `nvarchar(500)` | NULL | — | — | Point-in-time snapshot of why the customer was flagged at-risk when the action was logged. |
| `Justification` | `nvarchar(500)` | NOT NULL | — | — | Manager justification explaining the action (minimum 15 non-whitespace chars). |
| `AssignedToUserId` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` for the staff member assigned to execute the action. |
| `DueDate` | `date` | NOT NULL | — | — | Optional target completion date (PH date). |
| `Status` | `nvarchar(20)` | NOT NULL | `(N'Pending')` (`DF_RetentionActions_Status`) | FK → `RetentionStatuses(Code)` | Current workflow or lifecycle status code. |
| `OutcomeNotes` | `nvarchar(500)` | NULL | — | — | Optional follow-up notes recorded when closing the action. |
| `CreatedByUserId` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording who logged the retention action. |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime()))` (`DF_RetentionActions_CreatedAt`) | — | Timestamp when the retention action was logged (PH time). |
| `OutcomeAt` | `datetime2` | NULL | — | — | Timestamp when the final outcome (`Retained`/`No response`/`Lost`) was recorded. |
| `BranchId` | `int` | NOT NULL | `((1))` (`DF_RetentionActions_BranchId`) | FK → `Branches(BranchId)` | Assigned or transaction branch foreign key (`Branches.BranchId`). |
| `ClientRowId` | `uniqueidentifier` | NULL | — | UQ (`UX_RetentionActions_ClientRowId`) `([ClientRowId] IS NOT NULL)` | Client-generated GUID for offline queue idempotency and duplicate detection. |
| `SyncedAt` | `datetime2` | NULL | — | — | Server timestamp when an offline-queued row was accepted via `/tenant/sync`. |
| `OutcomeByUserId` | `nvarchar(450)` | NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording who recorded the outcome. |

**CHECK constraints:** `CK_RetentionActions_Justification`: `(len([Justification])>=(15))`; `CK_RetentionActions_LostNotes`: `([Status]<>N'Lost' OR len(isnull([OutcomeNotes],N''))>(0))`

### `dbo.RetentionActionTypes`
**Purpose:** Store-defined retention action types (e.g., Maintenance voucher, Priority service) (UC-07, UC-11, L1-R7).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `ActionTypeId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a store-defined retention action type. |
| `Name` | `nvarchar(60)` | NOT NULL | — | UQ (`IX_RetentionActionTypes_Name`) | Unique store-defined retention action type name. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |
| `IsActive` | `bit` | NOT NULL | — | — | Active/soft-delete toggle (1 = active, 0 = deactivated). |
| `Code` | `nvarchar(20)` | NULL | — | UQ (`IX_RetentionActionTypes_Code`) `([Code] IS NOT NULL)` | Natural code primary key (or optional short code on `RetentionActionTypes`). |

### `dbo.RetentionStatuses`
**Purpose:** Lookup table (`Pending`, `Retained`, `No response`, `Lost`) enforcing `RetentionActions.Status` (D3).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Code` | `nvarchar(20)` | NOT NULL | — | **PK** | Natural code primary key (or optional short code on `RetentionActionTypes`). |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — | Human-readable label for the code. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

### `dbo.StockCountLogs`
**Purpose:** Audit log of every physical stock count adjustment (`PreviousQty`, `CountedQty`, `Difference`) per product and branch (UC-12, L1-R8).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `StockCountLogId` | `int IDENTITY` | NOT NULL | — | **PK** | Surrogate primary key for a stock count audit log row. |
| `ProductId` | `int` | NOT NULL | — | FK → `Products(ProductId)` | Surrogate primary key for a catalog product or service. |
| `BranchId` | `int` | NOT NULL | — | FK → `Branches(BranchId)` | Assigned or transaction branch foreign key (`Branches.BranchId`). |
| `CountedQty` | `int` | NOT NULL | — | — | New physical quantity counted at the counter. |
| `PreviousQty` | `int` | NOT NULL | — | — | Quantity on hand recorded immediately before the count. |
| `IsStartingCount` | `bit` | NOT NULL | — | — | 1 if this row recorded the initial opening stock count when creating an item. |
| `CountedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime()))` (`DF_StockCountLogs_CountedAt`) | — | Timestamp when the stock count was saved (PH time). |
| `CountedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId)` | FK to `Users(UserId)` recording who performed the stock count. |
| `ClientRowId` | `uniqueidentifier` | NULL | — | UQ (`UX_StockCountLogs_ClientRowId`) `([ClientRowId] IS NOT NULL)` | Client-generated GUID for offline queue idempotency and duplicate detection. |
| `SyncedAt` | `datetime2` | NULL | — | — | Server timestamp when an offline-queued row was accepted via `/tenant/sync`. |

**CHECK constraints:** `CK_StockCountLogs_Counted`: `([CountedQty]>=(0))`

### `dbo.TenantSettings`
**Purpose:** Single-row (`SettingsId = 1`) store configuration for relative-recency risk thresholds, complaint SLA, low-stock threshold, and email cooldown/cap (UC-11, L2-R5).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `SettingsId` | `int` | NOT NULL | — | **PK** | Single-row primary key (`CHECK (SettingsId = 1)`). |
| `InquiryFollowUpDays` | `int` | NOT NULL | `((3))` (`DF_TenantSettings_InquiryFollowUpDays`) | — | Days after which an open inquiry appears in Follow-ups (default 3). |
| `LowStockThreshold` | `int` | NOT NULL | `((2))` (`DF_TenantSettings_LowStockThreshold`) | — | Stock quantity at or below which `vw_ItemAvailability` reports `Low stock` (default 2). |
| `ComplaintTimeLimitDays` | `int` | NOT NULL | `((7))` (`DF_TenantSettings_ComplaintTimeLimitDays`) | — | Open-complaint SLA in days before triggering at-risk flagging (default 7). |
| `DefaultCycleDays` | `int` | NOT NULL | `((365))` (`DF_TenantSettings_DefaultCycleDays`) | — | Fallback expected purchase cycle in days when neither personal nor category cycle applies (default 365). |
| `EngagementWindowDays` | `int` | NOT NULL | `((60))` (`DF_TenantSettings_EngagementWindowDays`) | — | Recent-interaction grace window in days that suppresses overdue flagging (default 60). |
| `LostMultiplier` | `decimal(4,2)` | NOT NULL | `((3.0))` (`DF_TenantSettings_LostMultiplier`) | — | Multiple of expected cycle after which a customer is classified as Lost (default 3.00). |
| `LowRatingThreshold` | `decimal(3,1)` | NOT NULL | `((2.5))` (`DF_TenantSettings_LowRatingThreshold`) | — | Average rating at or below which a customer is flagged at-risk (default 2.50). |
| `MinCycleDays` | `int` | NOT NULL | `((30))` (`DF_TenantSettings_MinCycleDays`) | — | Floor for expected purchase cycle in days (default 30). |
| `MinPurchasesForPersonalCycle` | `int` | NOT NULL | `((3))` (`DF_TenantSettings_MinPurchasesForPersonalCycle`) | — | Minimum purchases needed before using a customer's personal average gap (default 3). |
| `NewCustomerDays` | `int` | NOT NULL | `((30))` (`DF_TenantSettings_NewCustomerDays`) | — | Days since first purchase during which a customer is classified as `New` (default 30). |
| `RatingWindow` | `int` | NOT NULL | `((3))` (`DF_TenantSettings_RatingWindow`) | — | Number of most recent feedback entries averaged for low-rating detection (default 3). |
| `RecencyMultiplier` | `decimal(4,2)` | NOT NULL | `((1.5))` (`DF_TenantSettings_RecencyMultiplier`) | — | Multiple of expected cycle after which a quiet customer is overdue/at-risk (default 1.50). |
| `PromoCooldownDays` | `int` | NOT NULL | `((30))` (`DF_TenantSettings_PromoCooldownDays`) | — | Minimum days between promotional emails to the same customer (default 30). |
| `PromoDailyCap` | `int` | NOT NULL | `((100))` (`DF_TenantSettings_PromoDailyCap`) | — | Maximum promotional emails the store can send per day (default 100). |

**CHECK constraints:** `CK_TenantSettings_ComplaintLimit`: `([ComplaintTimeLimitDays]>=(1) AND [ComplaintTimeLimitDays]<=(90))`; `CK_TenantSettings_FollowUp`: `([InquiryFollowUpDays]>=(1) AND [InquiryFollowUpDays]<=(60))`; `CK_TenantSettings_LowStock`: `([LowStockThreshold]>=(0) AND [LowStockThreshold]<=(1000))`; `CK_TenantSettings_Promo`: `([PromoCooldownDays]>=(7) AND [PromoCooldownDays]<=(365) AND ([PromoDailyCap]>=(1) AND [PromoDailyCap]<=(400)))`; `CK_TenantSettings_RiskCounts`: `([MinPurchasesForPersonalCycle]>=(2) AND [MinPurchasesForPersonalCycle]<=(50) AND ([RatingWindow]>=(1) AND [RatingWindow]<=(50)) AND ([LowRatingThreshold]>=(1.0) AND [LowRatingThreshold]<=(5.0)))`; `CK_TenantSettings_RiskDays`: `([DefaultCycleDays]>=(1) AND [DefaultCycleDays]<=(3650) AND ([MinCycleDays]>=(1) AND [MinCycleDays]<=(3650)) AND ([EngagementWindowDays]>=(1) AND [EngagementWindowDays]<=(3650)) AND ([NewCustomerDays]>=(1) AND [NewCustomerDays]<=(3650)))`; `CK_TenantSettings_RiskMultipliers`: `([RecencyMultiplier]>=(1.0) AND [RecencyMultiplier]<=(10) AND ([LostMultiplier]>=(1.0) AND [LostMultiplier]<=(10)) AND [LostMultiplier]>[RecencyMultiplier])`; `CK_TenantSettings_SingleRow`: `([SettingsId]=(1))`

### `dbo.Users`
**Purpose:** Tenant-local synchronized copy of store staff (`AspNetUsers.Id` PK) enabling intra-database FKs for all audit columns without cross-DB joins (UC-01, D2, LF-R7).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `UserId` | `nvarchar(450)` | NOT NULL | — | **PK** | Staff user key (`AspNetUsers.Id` GUID string). |
| `Username` | `nvarchar(256)` | NOT NULL | — | UQ (`UQ_Users_Username`) | Unique login username mirrored from Master `AspNetUsers`. |
| `FullName` | `nvarchar(100)` | NOT NULL | — | — | Staff member display name shown in UI and audit joins. |
| `Role` | `nvarchar(30)` | NOT NULL | — | — | Store role (`AdminClient`, `Manager`, `Staff`, or `System` for former/seed rows). |
| `BranchId` | `int` | NOT NULL | `((1))` (`DF_Users_BranchId`) | FK → `Branches(BranchId)` | Assigned or transaction branch foreign key (`Branches.BranchId`). |
| `IsActive` | `bit` | NOT NULL | `(CONVERT([bit],(1)))` (`DF_Users_IsActive`) | — | Active/soft-delete toggle (1 = active, 0 = deactivated). |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime()))` (`DF_Users_CreatedAt`) | — | Creation timestamp (UTC in Master; Philippine Time UTC+08:00 in Tenant). |

### `dbo.WaitlistStatuses`
**Purpose:** Lookup table (`Waiting`, `Contacted`, `Sold`, `Cancelled`) enforcing `Inquiries.WaitlistStatus` (D3).

| Column | Type | Null | Default | Key / Constraints | Meaning |
|---|---|---|---|---|---|
| `Code` | `nvarchar(14)` | NOT NULL | — | **PK** | Natural code primary key (or optional short code on `RetentionActionTypes`). |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — | Human-readable label for the code. |
| `SortOrder` | `smallint` | NOT NULL | — | — | Display ordering sequence. |

---

## 3. Tenant Database Views & Stored Procedures

| Object | Type | Purpose & Tables Read/Written |
|---|---|---|
| `dbo.vw_CustomerRisk` | View | Computes relative-recency `ExpectedCycleDays`, `DaysSinceLastPurchase`, `PurchaseCount`, `LifetimeValue`, `Segment` (`New`/`Active`/`At risk`/`Lost`), and `RiskReasons` from `Customers`, `Receipts`, `Purchases`, `Inquiries`, `Complaints`, `Feedback`, and `TenantSettings` (L2-R1, L2-R5). |
| `dbo.vw_ItemAvailability` | View | Computes live per-branch `QuantityOnHand`, `StockStatus` (`Service`/`Out of stock`/`Low stock`/`In stock`), and `WaitingCount` from `Products`, `Branches`, `ProductCategories`, `Inventories`, `Inquiries`, and `TenantSettings` (UC-12, L1-R8, D17). |
| `dbo.usp_RecordPurchase` | Stored Procedure | Atomically decrements `Inventories.QuantityOnHand` (blocking overselling with `THROW 50010`), inserts `Receipts` (if new) and `Purchases`, and auto-converts matching waitlist `Inquiries` (`WaitlistStatus = 'Sold'`, `Status = 'Converted'`, `ConvertedReceiptId`) (UC-04, UC-12). |
| `dbo.usp_VoidPurchase` | Stored Procedure | Atomically marks a `Purchases` line `IsVoided = 1` with `VoidReason`, `VoidNote`, `VoidedBy`, `VoidedAt` (rejecting double-void with `THROW 50012`) and restores `Inventories.QuantityOnHand` once for stocked items (UC-04, UC-12). |
| `dbo.usp_SetStockCount` | Stored Procedure | Upserts `Inventories(ProductId, BranchId)` with the new physical `QuantityOnHand` (`int`), writes a `StockCountLogs` audit row, and returns open waitlist rows (`Waiting`/`Contacted`) for that item and branch (UC-12). |
| `dbo.usp_AddToStock` | Stored Procedure | Atomically increments `Inventories.QuantityOnHand` (`int`) for a `(ProductId, BranchId)` pair (UC-12). |
