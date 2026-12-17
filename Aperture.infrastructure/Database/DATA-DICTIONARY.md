# Aperture CRM — Data Dictionary (`DATA-DICTIONARY.md`)

Generated directly from the live SQL Server system catalogs (`sys.tables`, `sys.columns`, `sys.foreign_keys`, `sys.check_constraints`, `sys.default_constraints`, and `sys.extended_properties`) after **Final Round P5–P7 (`final-p9` sync)**.

- **Master (`MasterCrm`):** 13 domain tables, 12 foreign keys (+ `__EFMigrationsHistory`).
- **Tenant (`TenantA/B/C_Aperture`):** 60 domain tables, 115 foreign keys, 2 views (`vw_CustomerRisk`, `vw_ItemAvailability`), 4 stored procedures (+ `__EFMigrationsHistory`).
- Every domain table carries a SQL Server `MS_Description` extended property (11/11 Master, 59/59 Tenant) and deterministic constraint naming (`PK_`, `FK_`, `UQ_`, `IX_`, `CK_`, `DF_`, 0 system-named defaults).

---

## 1. Master Database (`MasterCrm`)

Shared platform database holding tenants, subscription plans, per-tenant connection routing, and ASP.NET Core Identity logins.

### `dbo.AspNetRoleClaims`
**Purpose:** ASP.NET Core Identity role claims.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Id` | `int IDENTITY` | NOT NULL | — | **PK** |
| `RoleId` | `nvarchar(450)` | NOT NULL | — | FK → `AspNetRoles(Id) [CASCADE]` |
| `ClaimType` | `nvarchar(max)` | NULL | — | — |
| `ClaimValue` | `nvarchar(max)` | NULL | — | — |

### `dbo.AspNetRoles`
**Purpose:** ASP.NET Core Identity role catalog.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Id` | `nvarchar(450)` | NOT NULL | — | **PK** |
| `Name` | `nvarchar(256)` | NULL | — | — |
| `NormalizedName` | `nvarchar(256)` | NULL | — | — |
| `ConcurrencyStamp` | `nvarchar(max)` | NULL | — | — |

### `dbo.AspNetUserClaims`
**Purpose:** ASP.NET Core Identity user claims.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Id` | `int IDENTITY` | NOT NULL | — | **PK** |
| `UserId` | `nvarchar(450)` | NOT NULL | — | FK → `AspNetUsers(Id) [CASCADE]` |
| `ClaimType` | `nvarchar(max)` | NULL | — | — |
| `ClaimValue` | `nvarchar(max)` | NULL | — | — |

### `dbo.AspNetUserLogins`
**Purpose:** ASP.NET Core Identity external login mappings.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `LoginProvider` | `nvarchar(450)` | NOT NULL | — | **PK** |
| `ProviderKey` | `nvarchar(450)` | NOT NULL | — | **PK** |
| `ProviderDisplayName` | `nvarchar(max)` | NULL | — | — |
| `UserId` | `nvarchar(450)` | NOT NULL | — | FK → `AspNetUsers(Id) [CASCADE]` |

### `dbo.AspNetUserRoles`
**Purpose:** Many-to-many junction assigning Identity roles to users.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `UserId` | `nvarchar(450)` | NOT NULL | — | **PK**; FK → `AspNetUsers(Id) [CASCADE]` |
| `RoleId` | `nvarchar(450)` | NOT NULL | — | **PK**; FK → `AspNetRoles(Id) [CASCADE]` |

### `dbo.AspNetUsers`
**Purpose:** Platform-wide Identity accounts (SuperAdmin, AdminClient, Manager, Staff) with CompanyId and BranchId.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Id` | `nvarchar(450)` | NOT NULL | — | **PK** |
| `UserName` | `nvarchar(256)` | NULL | — | — |
| `NormalizedUserName` | `nvarchar(256)` | NULL | — | — |
| `Email` | `nvarchar(256)` | NULL | — | — |
| `NormalizedEmail` | `nvarchar(256)` | NULL | — | — |
| `EmailConfirmed` | `bit` | NOT NULL | — | — |
| `PasswordHash` | `nvarchar(max)` | NULL | — | — |
| `SecurityStamp` | `nvarchar(max)` | NULL | — | — |
| `ConcurrencyStamp` | `nvarchar(max)` | NULL | — | — |
| `PhoneNumber` | `nvarchar(max)` | NULL | — | — |
| `PhoneNumberConfirmed` | `bit` | NOT NULL | — | — |
| `TwoFactorEnabled` | `bit` | NOT NULL | — | — |
| `LockoutEnd` | `datetimeoffset` | NULL | — | — |
| `LockoutEnabled` | `bit` | NOT NULL | — | — |
| `AccessFailedCount` | `int` | NOT NULL | — | — |
| `BranchId` | `int` | NOT NULL | `((1)) (DF_AspNetUsers_BranchId)` | — |
| `CompanyId` | `int` | NULL | — | FK → `Companies(CompanyId) [NO_ACTION]` |
| `CreatedAt` | `datetime2` | NOT NULL | `(sysutcdatetime()) (DF_AspNetUsers_CreatedAt)` | — |
| `FullName` | `nvarchar(100)` | NOT NULL | `(N'') (DF_AspNetUsers_FullName)` | — |
| `IsActive` | `bit` | NOT NULL | `(CONVERT([bit],(1))) (DF_AspNetUsers_IsActive)` | — |
| `LastSignInAt` | `datetime2` | NULL | — | — |
| `MustChangePassword` | `bit` | NOT NULL | `(CONVERT([bit],(0))) (DF_AspNetUsers_MustChangePassword)` | — |

### `dbo.AspNetUserTokens`
**Purpose:** ASP.NET Core Identity authentication tokens.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `UserId` | `nvarchar(450)` | NOT NULL | — | **PK**; FK → `AspNetUsers(Id) [CASCADE]` |
| `LoginProvider` | `nvarchar(450)` | NOT NULL | — | **PK** |
| `Name` | `nvarchar(450)` | NOT NULL | — | **PK** |
| `Value` | `nvarchar(max)` | NULL | — | — |

### `dbo.Companies`
**Purpose:** Registered CRM tenant stores, subscription plans, dates, and status (UC-09/UC-10).
**CHECK constraints:** `CK_Companies_SubscriptionDates`: `([SubscriptionEnd]>=[SubscriptionStart])`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `CompanyId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `CompanyCode` | `nvarchar(50)` | NOT NULL | — | — |
| `CompanyName` | `nvarchar(200)` | NOT NULL | — | — |
| `CreatedAt` | `datetime2` | NOT NULL | `(sysutcdatetime()) (DF_Companies_CreatedAt)` | — |
| `PlanCode` | `nvarchar(10)` | NOT NULL | `(N'BASIC') (DF_Companies_PlanCode)` | FK → `Plans(PlanCode) [NO_ACTION]` |
| `Status` | `nvarchar(10)` | NOT NULL | `(N'Active') (DF_Companies_Status)` | FK → `CompanyStatuses(StatusCode) [NO_ACTION]` |
| `SubscriptionEnd` | `datetime2` | NOT NULL | — | — |
| `SubscriptionStart` | `datetime2` | NOT NULL | — | — |

### `dbo.CompanyDatabases`
**Purpose:** Per-tenant SQL Server routing and AES-256-GCM encrypted SQL logins (LF-R7).
**CHECK constraints:** `CK_CompanyDatabases_Encrypted`: `([SqlPasswordEnc] IS NULL OR [SqlPasswordEnc] like N'v1:%')`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `CompanyDatabaseId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `CompanyId` | `int` | NOT NULL | — | FK → `Companies(CompanyId) [NO_ACTION]` |
| `ServerName` | `nvarchar(200)` | NOT NULL | — | — |
| `DatabaseName` | `nvarchar(200)` | NOT NULL | — | — |
| `IsActive` | `bit` | NOT NULL | — | — |
| `CredentialKey` | `nvarchar(60)` | NOT NULL | `(N'') (DF_CompanyDatabases_CredentialKey)` | — |
| `SqlPasswordEnc` | `nvarchar(512)` | NULL | — | — |
| `SqlUserId` | `nvarchar(128)` | NULL | — | — |

### `dbo.CompanyStatuses`
**Purpose:** Lookup of tenant lifecycle statuses (Active, Suspended) (UC-09).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `StatusCode` | `nvarchar(10)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(40)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.Plans`
**Purpose:** Subscription tier catalog (BASIC, STANDARD, PREMIUM) with monthly fee (UC-09).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `PlanCode` | `nvarchar(10)` | NOT NULL | — | **PK** |
| `PlanName` | `nvarchar(50)` | NOT NULL | — | — |
| `MonthlyFee` | `decimal(10,2)` | NOT NULL | — | — |

### `dbo.TermsVersions`
**Purpose:** Platform-wide Terms of Service and RA 10173 Data Privacy Policy versions (IsCurrent = 1 marks the active clickwrap version).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `TermsVersionId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `VersionCode` | `nvarchar(20)` | NOT NULL | — | — |
| `Title` | `nvarchar(120)` | NOT NULL | — | — |
| `SummaryBullets` | `nvarchar(1000)` | NOT NULL | — | — |
| `ContentMarkdown` | `nvarchar(max)` | NOT NULL | — | — |
| `EffectiveAt` | `datetime2` | NOT NULL | — | — |
| `IsCurrent` | `bit` | NOT NULL | `(CONVERT([bit],(0))) (DF_TermsVersions_IsCurrent)` | — |
| `CreatedAt` | `datetime2` | NOT NULL | `(sysutcdatetime()) (DF_TermsVersions_CreatedAt)` | — |

### `dbo.UserTermsAcceptances`
**Purpose:** Immutable audit record of each user clickwrap acceptance of a TermsVersions policy.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `AcceptanceId` | `bigint IDENTITY` | NOT NULL | — | **PK** |
| `UserId` | `nvarchar(450)` | NOT NULL | — | FK → `AspNetUsers(Id) [CASCADE]` |
| `TermsVersionId` | `int` | NOT NULL | — | FK → `TermsVersions(TermsVersionId) [NO_ACTION]` |
| `AcceptedAt` | `datetime2` | NOT NULL | `(sysutcdatetime()) (DF_UserTermsAcceptances_AcceptedAt)` | — |
| `AppVersion` | `nvarchar(40)` | NULL | — | — |
| `UserAgent` | `nvarchar(200)` | NULL | — | — |

---

## 2. Tenant Database (`TenantA_Aperture`, `TenantB_Aperture`, `TenantC_Aperture`)

Isolated per-store operational, BI, dynamic retention rules (P6), immutable promotion evidence & holdouts (P7), messaging, rich email, supplier, and lookup tables.

### `dbo.Branches`
**Purpose:** Store branch locations (UC-08). BranchId=1 is always Main Branch.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `BranchId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `BranchName` | `nvarchar(80)` | NOT NULL | — | — |
| `Address` | `nvarchar(200)` | NULL | — | — |
| `IsActive` | `bit` | NOT NULL | — | — |

### `dbo.CategoryKinds`
**Purpose:** Lookup: Product vs Service category kinds.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Code` | `nvarchar(8)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.ComplaintPriorities`
**Purpose:** Lookup: Low, Medium, High complaint priorities.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Code` | `nvarchar(6)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.Complaints`
**Purpose:** Customer complaints with priority, SLA tracking, and optional receipt link (UC-03).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ComplaintId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `BranchId` | `int` | NOT NULL | `((1)) (DF_Complaints_BranchId)` | FK → `Branches(BranchId) [NO_ACTION]` |
| `CustomerId` | `int` | NOT NULL | — | FK → `Customers(CustomerId) [NO_ACTION]` |
| `ComplaintTypeId` | `int` | NOT NULL | — | FK → `ComplaintTypes(ComplaintTypeId) [NO_ACTION]` |
| `Priority` | `nvarchar(6)` | NOT NULL | — | FK → `ComplaintPriorities(Code) [NO_ACTION]` |
| `Details` | `nvarchar(500)` | NOT NULL | — | — |
| `Status` | `nvarchar(12)` | NOT NULL | `(N'Open') (DF_Complaints_Status)` | FK → `ComplaintStatuses(Code) [NO_ACTION]` |
| `ResolutionNotes` | `nvarchar(500)` | NULL | — | — |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_Complaints_CreatedAt)` | — |
| `ResolvedAt` | `datetime2` | NULL | — | — |
| `CreatedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `ResolvedBy` | `nvarchar(450)` | NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `ClientRowId` | `uniqueidentifier` | NULL | — | — |
| `SyncedAt` | `datetime2` | NULL | — | — |
| `ReceiptId` | `int` | NULL | — | FK → `Receipts(ReceiptId) [NO_ACTION]` |

### `dbo.ComplaintStatusChanges`
**Purpose:** Immutable status transition audit log for Complaints (UC-03).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ComplaintStatusChangeId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `ComplaintId` | `int` | NOT NULL | — | FK → `Complaints(ComplaintId) [NO_ACTION]` |
| `FromStatus` | `nvarchar(12)` | NULL | — | FK → `ComplaintStatuses(Code) [NO_ACTION]` |
| `ToStatus` | `nvarchar(12)` | NOT NULL | — | FK → `ComplaintStatuses(Code) [NO_ACTION]` |
| `Notes` | `nvarchar(500)` | NULL | — | — |
| `ChangedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_ComplaintStatusChanges_ChangedAt)` | — |
| `ChangedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `ClientRowId` | `uniqueidentifier` | NULL | — | — |
| `SyncedAt` | `datetime2` | NULL | — | — |

### `dbo.ComplaintStatuses`
**Purpose:** Lookup: Open, In Progress, Resolved complaint statuses.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Code` | `nvarchar(12)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.ComplaintTypes`
**Purpose:** Store-defined complaint categories (UC-11).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ComplaintTypeId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `Name` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |
| `IsActive` | `bit` | NOT NULL | — | — |

### `dbo.ConversationKinds`
**Purpose:** Lookup: Branch team vs Direct staff conversation kinds.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `KindId` | `tinyint` | NOT NULL | — | **PK** |
| `Name` | `nvarchar(30)` | NOT NULL | — | — |

### `dbo.ConversationMembers`
**Purpose:** Many-to-many junction assigning staff users to conversations with read markers.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ConversationId` | `int` | NOT NULL | — | **PK**; FK → `Conversations(ConversationId) [CASCADE]` |
| `UserId` | `nvarchar(450)` | NOT NULL | — | **PK**; FK → `Users(UserId) [NO_ACTION]` |
| `LastReadMessageId` | `int` | NULL | — | — |
| `JoinedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_ConversationMembers_JoinedAt)` | — |

### `dbo.Conversations`
**Purpose:** Internal staff messaging channels: branch team chats and direct messages.
**CHECK constraints:** `CK_Conversations_KindBranch`: `([KindId]=(1) AND [BranchId] IS NOT NULL OR [KindId]=(2) AND [BranchId] IS NULL)`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ConversationId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `KindId` | `tinyint` | NOT NULL | — | FK → `ConversationKinds(KindId) [NO_ACTION]` |
| `BranchId` | `int` | NULL | — | FK → `Branches(BranchId) [NO_ACTION]` |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_Conversations_CreatedAt)` | — |

### `dbo.CustomerFieldValues`
**Purpose:** Many-to-many EAV junction storing each customer's value per custom field (UC-02/UC-11).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `CustomerId` | `int` | NOT NULL | — | **PK**; FK → `Customers(CustomerId) [NO_ACTION]` |
| `FieldId` | `int` | NOT NULL | — | **PK**; FK → `CustomFields(FieldId) [NO_ACTION]` |
| `Value` | `nvarchar(200)` | NOT NULL | — | — |
| `ClientRowId` | `uniqueidentifier` | NULL | — | — |
| `SyncedAt` | `datetime2` | NULL | — | — |

### `dbo.Customers`
**Purpose:** Customer profiles, contact numbers, RA 10173 promo-email consent, and opt-out tokens (UC-02).
**CHECK constraints:** `CK_Customers_EmailOptInSource`: `([EmailOptInSource] IS NULL OR ([EmailOptInSource]=N'Edit' OR [EmailOptInSource]=N'Counter'))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `CustomerId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `CustomerCode` | `nvarchar(20)` | NOT NULL | — | — |
| `CustomerName` | `nvarchar(200)` | NOT NULL | — | — |
| `ContactNumber` | `nvarchar(11)` | NOT NULL | — | — |
| `EmailAddress` | `nvarchar(256)` | NULL | — | — |
| `IsActive` | `bit` | NOT NULL | — | — |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_Customers_CreatedAt)` | — |
| `BranchId` | `int` | NOT NULL | `((1)) (DF_Customers_BranchId)` | FK → `Branches(BranchId) [NO_ACTION]` |
| `ClientRowId` | `uniqueidentifier` | NULL | — | — |
| `SyncedAt` | `datetime2` | NULL | — | — |
| `EmailOptIn` | `bit` | NOT NULL | `(CONVERT([bit],(0))) (DF_Customers_EmailOptIn)` | — |
| `EmailOptInAt` | `datetime2` | NULL | — | — |
| `EmailOptInSource` | `nvarchar(20)` | NULL | — | — |
| `EmailOptOutAt` | `datetime2` | NULL | — | — |
| `UnsubscribeToken` | `uniqueidentifier` | NULL | — | — |
| `EmailOptInByUserId` | `nvarchar(450)` | NULL | — | FK → `Users(UserId) [NO_ACTION]` |

### `dbo.CustomFieldOptions`
**Purpose:** Normalized 1NF options for Choice-type custom fields (UC-11).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `CustomFieldOptionId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `FieldId` | `int` | NOT NULL | — | FK → `CustomFields(FieldId) [NO_ACTION]` |
| `OptionValue` | `nvarchar(80)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.CustomFields`
**Purpose:** Admin-configured custom customer profile fields (UC-11).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `FieldId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `Label` | `nvarchar(60)` | NOT NULL | — | — |
| `FieldType` | `nvarchar(8)` | NOT NULL | `(N'Text') (DF_CustomFields_FieldType)` | FK → `CustomFieldTypes(Code) [NO_ACTION]` |
| `SortOrder` | `smallint` | NOT NULL | — | — |
| `IsActive` | `bit` | NOT NULL | — | — |
| `IsRequired` | `bit` | NOT NULL | `(CONVERT([bit],(0))) (DF_CustomFields_IsRequired)` | — |

### `dbo.CustomFieldTypes`
**Purpose:** Lookup: Text, Number, Date, Choice custom field types.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Code` | `nvarchar(8)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.EmailBlockTypes`
**Purpose:** Lookup: Rich email template block types.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `BlockTypeId` | `tinyint` | NOT NULL | — | **PK** |
| `Name` | `nvarchar(30)` | NOT NULL | — | — |

### `dbo.EmailImages`
**Purpose:** Uploaded PNG/JPEG images referenced by EmailTemplateBlocks.
**CHECK constraints:** `CK_EmailImages_ContentType`: `([ContentType]=N'image/png' OR [ContentType]=N'image/jpeg')`; `CK_EmailImages_Dimensions`: `([Width]>(0) AND [Height]>(0))`; `CK_EmailImages_SizeBytes`: `([SizeBytes]>(0) AND [SizeBytes]<=(409600))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ImageId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `FileName` | `nvarchar(120)` | NOT NULL | — | — |
| `ContentType` | `nvarchar(20)` | NOT NULL | — | — |
| `Width` | `int` | NOT NULL | — | — |
| `Height` | `int` | NOT NULL | — | — |
| `SizeBytes` | `int` | NOT NULL | — | — |
| `Bytes` | `varbinary(max)` | NOT NULL | — | — |
| `UploadedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_EmailImages_UploadedAt)` | — |
| `UploadedByUserId` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |

### `dbo.EmailSendEvidence`
**Purpose:** Final round note 6/7: why one promotional email was sent (consent, opt-out, cooldown, daily cap, address, offer reason), frozen at send time. One row per EmailSends row.
**CHECK constraints:** `CK_EmailSendEvidence_DailyCap`: `([SentTodayBefore]>=(0) AND [DailyCap]>=(0))`; `CK_EmailSendEvidence_TemplateReason`: `([TemplateReason]=N'StaffChoice' OR [TemplateReason]=N'CategoryMatch' OR [TemplateReason]=N'RuleDefault')`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `SendId` | `int` | NOT NULL | — | **PK**; FK → `EmailSends(SendId) [CASCADE]` |
| `CheckedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_EmailSendEvidence_CheckedAt)` | — |
| `ConsentOptIn` | `bit` | NOT NULL | — | — |
| `ConsentAt` | `datetime2` | NULL | — | — |
| `ConsentSource` | `nvarchar(20)` | NULL | — | — |
| `Unsubscribed` | `bit` | NOT NULL | — | — |
| `AddressValid` | `bit` | NOT NULL | — | — |
| `CooldownDays` | `int` | NOT NULL | — | — |
| `LastPromoAt` | `datetime2` | NULL | — | — |
| `CooldownPassed` | `bit` | NOT NULL | — | — |
| `SentTodayBefore` | `int` | NOT NULL | — | — |
| `DailyCap` | `int` | NOT NULL | — | — |
| `Segment` | `nvarchar(20)` | NOT NULL | — | — |
| `TemplateId` | `int` | NOT NULL | — | FK → `EmailTemplates(TemplateId) [NO_ACTION]` |
| `RuleId` | `int` | NULL | — | FK → `RetentionRules(RuleId) [SET_NULL]` |
| `TemplateReason` | `nvarchar(20)` | NOT NULL | — | — |
| `LastCategory` | `nvarchar(80)` | NULL | — | — |
| `CategoryMatch` | `nvarchar(80)` | NULL | — | — |
| `ValueBand` | `nvarchar(30)` | NULL | — | — |
| `LifetimeValue` | `decimal(18,2)` | NULL | — | — |

### `dbo.EmailSends`
**Purpose:** Immutable audit log of retention email sends linked 1:1 to Email Offer RetentionActions (UC-07).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `SendId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `ActionId` | `int` | NOT NULL | — | FK → `RetentionActions(ActionId) [NO_ACTION]` |
| `CustomerId` | `int` | NOT NULL | — | FK → `Customers(CustomerId) [NO_ACTION]` |
| `ToAddress` | `nvarchar(256)` | NOT NULL | — | — |
| `IntendedAddress` | `nvarchar(256)` | NOT NULL | — | — |
| `Subject` | `nvarchar(200)` | NOT NULL | — | — |
| `Body` | `nvarchar(max)` | NOT NULL | — | — |
| `GmailMessageId` | `nvarchar(64)` | NULL | — | — |
| `Status` | `nvarchar(12)` | NOT NULL | — | FK → `EmailSendStatuses(Code) [NO_ACTION]` |
| `Error` | `nvarchar(300)` | NULL | — | — |
| `TestMode` | `bit` | NOT NULL | — | — |
| `SentAt` | `datetime2` | NOT NULL | — | — |
| `SentByUserId` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `Attempts` | `smallint` | NOT NULL | — | — |
| `ConversionWindowDays` | `smallint` | NULL | — | — |
| `ConvertedAt` | `datetime2` | NULL | — | — |
| `ConvertedReceiptId` | `int` | NULL | — | FK → `Receipts(ReceiptId) [NO_ACTION]` |

### `dbo.EmailSendStatuses`
**Purpose:** Lookup: Sending, Sent, Failed email send states.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Code` | `nvarchar(12)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.EmailTemplateBlocks`
**Purpose:** Structured rich-email layout blocks (header image, heading, text, image, CTA button, divider).
**CHECK constraints:** `CK_EmailTemplateBlocks_ButtonFields`: `([BlockTypeId]<>(5) OR [Text] IS NOT NULL AND len(ltrim(rtrim([Text])))>(0) AND [LinkUrl] like N'https://%')`; `CK_EmailTemplateBlocks_ImageFields`: `(NOT ([BlockTypeId]=(4) OR [BlockTypeId]=(1)) OR [ImageId] IS NOT NULL AND [AltText] IS NOT NULL AND len(ltrim(rtrim([AltText])))>(0))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `BlockId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `TemplateId` | `int` | NOT NULL | — | FK → `EmailTemplates(TemplateId) [CASCADE]` |
| `BlockTypeId` | `tinyint` | NOT NULL | — | FK → `EmailBlockTypes(BlockTypeId) [NO_ACTION]` |
| `SortOrder` | `smallint` | NOT NULL | — | — |
| `Text` | `nvarchar(2000)` | NULL | — | — |
| `ImageId` | `int` | NULL | — | FK → `EmailImages(ImageId) [NO_ACTION]` |
| `AltText` | `nvarchar(200)` | NULL | — | — |
| `LinkUrl` | `nvarchar(500)` | NULL | — | — |

### `dbo.EmailTemplateCategories`
**Purpose:** Many-to-many junction linking email templates to the product categories they promote (Note 1 & Note 6).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `TemplateId` | `int` | NOT NULL | — | **PK**; FK → `EmailTemplates(TemplateId) [CASCADE]` |
| `CategoryId` | `int` | NOT NULL | — | **PK**; FK → `ProductCategories(CategoryId) [CASCADE]` |

### `dbo.EmailTemplates`
**Purpose:** Reusable promotional and retention email templates (UC-07/UC-11).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `TemplateId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `Name` | `nvarchar(60)` | NOT NULL | — | — |
| `Subject` | `nvarchar(150)` | NOT NULL | — | — |
| `Body` | `nvarchar(4000)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |
| `IsActive` | `bit` | NOT NULL | — | — |
| `PreviewText` | `nvarchar(150)` | NULL | — | — |

### `dbo.Feedback`
**Purpose:** Customer 1-5 star ratings and comments (UC-03).
**CHECK constraints:** `CK_Feedback_Rating`: `([Rating]>=(1) AND [Rating]<=(5))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `FeedbackId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `BranchId` | `int` | NOT NULL | `((1)) (DF_Feedback_BranchId)` | FK → `Branches(BranchId) [NO_ACTION]` |
| `CustomerId` | `int` | NOT NULL | — | FK → `Customers(CustomerId) [NO_ACTION]` |
| `Rating` | `tinyint` | NOT NULL | — | — |
| `Comment` | `nvarchar(500)` | NULL | — | — |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_Feedback_CreatedAt)` | — |
| `CreatedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `ClientRowId` | `uniqueidentifier` | NULL | — | — |
| `SyncedAt` | `datetime2` | NULL | — | — |

### `dbo.GmailConnections`
**Purpose:** Single-row encrypted Gmail OAuth refresh token state (AES-256-GCM v1:).
**CHECK constraints:** `CK_GmailConnections_Encrypted`: `([RefreshTokenEnc] like N'v1:%')`; `CK_GmailConnections_SingleRow`: `([ConnectionId]=(1))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ConnectionId` | `int` | NOT NULL | — | **PK** |
| `RefreshTokenEnc` | `nvarchar(1024)` | NOT NULL | — | — |
| `ConnectedAt` | `datetime2` | NOT NULL | — | — |
| `Status` | `nvarchar(12)` | NOT NULL | — | FK → `GmailConnectionStatuses(Code) [NO_ACTION]` |
| `LastError` | `nvarchar(300)` | NULL | — | — |
| `LastErrorAt` | `datetime2` | NULL | — | — |
| `ConnectedByUserId` | `nvarchar(450)` | NULL | — | FK → `Users(UserId) [NO_ACTION]` |

### `dbo.GmailConnectionStatuses`
**Purpose:** Lookup: Connected vs Expired Gmail OAuth states.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Code` | `nvarchar(12)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.Inquiries`
**Purpose:** Customer product/service inquiries and out-of-stock waitlist entries (UC-03/UC-12).
**CHECK constraints:** `CK_Inquiries_Waiting`: `([Status]<>'Waiting for Stock' OR [ProductId] IS NOT NULL)`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `InquiryId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `BranchId` | `int` | NOT NULL | `((1)) (DF_Inquiries_BranchId)` | FK → `Branches(BranchId) [NO_ACTION]` |
| `CustomerId` | `int` | NOT NULL | — | FK → `Customers(CustomerId) [NO_ACTION]` |
| `CategoryId` | `int` | NULL | — | FK → `ProductCategories(CategoryId) [NO_ACTION]` |
| `ProductId` | `int` | NULL | — | FK → `Products(ProductId) [NO_ACTION]` |
| `Subject` | `nvarchar(150)` | NOT NULL | — | — |
| `Channel` | `nvarchar(10)` | NOT NULL | — | FK → `InquiryChannels(Code) [NO_ACTION]` |
| `Status` | `nvarchar(17)` | NOT NULL | `(N'Open') (DF_Inquiries_Status)` | FK → `InquiryStatuses(Code) [NO_ACTION]` |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_Inquiries_CreatedAt)` | — |
| `CreatedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `WaitlistStatus` | `nvarchar(14)` | NULL | — | FK → `WaitlistStatuses(Code) [NO_ACTION]` |
| `WaitlistUpdatedAt` | `datetime2` | NULL | — | — |
| `ClientRowId` | `uniqueidentifier` | NULL | — | — |
| `SyncedAt` | `datetime2` | NULL | — | — |
| `ConvertedReceiptId` | `int` | NULL | — | FK → `Receipts(ReceiptId) [NO_ACTION]` |

### `dbo.InquiryChannels`
**Purpose:** Lookup: Walk-in, Phone, Chat, Email inquiry channels.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Code` | `nvarchar(10)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.InquiryStatusChanges`
**Purpose:** Immutable status/waitlist transition audit log for Inquiries (UC-03).
**CHECK constraints:** `CK_InquiryStatusChanges_FromStatus`: `([FromStatus] IS NULL OR ([FromStatus]=N'Not interested' OR [FromStatus]=N'Sold' OR [FromStatus]=N'Contacted' OR [FromStatus]=N'Waiting' OR [FromStatus]=N'Closed' OR [FromStatus]=N'Converted' OR [F`; `CK_InquiryStatusChanges_ToStatus`: `([ToStatus]=N'Not interested' OR [ToStatus]=N'Sold' OR [ToStatus]=N'Contacted' OR [ToStatus]=N'Waiting' OR [ToStatus]=N'Closed' OR [ToStatus]=N'Converted' OR [ToStatus]=N'Waiting for Stock' OR [ToSta`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `InquiryStatusChangeId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `InquiryId` | `int` | NOT NULL | — | FK → `Inquiries(InquiryId) [NO_ACTION]` |
| `FromStatus` | `nvarchar(17)` | NULL | — | — |
| `ToStatus` | `nvarchar(17)` | NOT NULL | — | — |
| `Notes` | `nvarchar(500)` | NULL | — | — |
| `ChangedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_InquiryStatusChanges_ChangedAt)` | — |
| `ChangedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `ClientRowId` | `uniqueidentifier` | NULL | — | — |
| `SyncedAt` | `datetime2` | NULL | — | — |

### `dbo.InquiryStatuses`
**Purpose:** Lookup: Open, Waiting for Stock, Converted, Closed inquiry statuses.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Code` | `nvarchar(17)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.InsightSources`
**Purpose:** Lookup: The 7 BI KPIs and 6 BI graphs that justify retention actions.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Code` | `nvarchar(40)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.Inventories`
**Purpose:** Per-branch stocked quantity on hand (UC-12).
**CHECK constraints:** `CK_Inventories_Qty`: `([QuantityOnHand]>=(0))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `InventoryId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `ProductId` | `int` | NOT NULL | — | FK → `Products(ProductId) [CASCADE]` |
| `QuantityOnHand` | `int` | NOT NULL | — | — |
| `LastUpdatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_Inventories_LastUpdatedAt)` | — |
| `BranchId` | `int` | NOT NULL | `((1)) (DF_Inventories_BranchId)` | FK → `Branches(BranchId) [NO_ACTION]` |

### `dbo.MessageMentions`
**Purpose:** Many-to-many junction tracking @mentioned staff users per message.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `MessageId` | `int` | NOT NULL | — | **PK**; FK → `StaffMessages(MessageId) [CASCADE]` |
| `UserId` | `nvarchar(450)` | NOT NULL | — | **PK**; FK → `Users(UserId) [NO_ACTION]` |

### `dbo.NotificationKinds`
**Purpose:** Lookup: In-app staff notification kinds.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `KindId` | `tinyint` | NOT NULL | — | **PK** |
| `Name` | `nvarchar(40)` | NOT NULL | — | — |

### `dbo.Notifications`
**Purpose:** In-app alerts for mentions, assigned actions, overdue complaints, and stock events.
**CHECK constraints:** `CK_Notifications_TitleNotBlank`: `(len(ltrim(rtrim([Title])))>(0))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `NotificationId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `UserId` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `KindId` | `tinyint` | NOT NULL | — | FK → `NotificationKinds(KindId) [NO_ACTION]` |
| `Title` | `nvarchar(200)` | NOT NULL | — | — |
| `MessageId` | `int` | NULL | — | FK → `StaffMessages(MessageId) [NO_ACTION]` |
| `CustomerId` | `int` | NULL | — | FK → `Customers(CustomerId) [NO_ACTION]` |
| `ComplaintId` | `int` | NULL | — | FK → `Complaints(ComplaintId) [NO_ACTION]` |
| `InquiryId` | `int` | NULL | — | FK → `Inquiries(InquiryId) [NO_ACTION]` |
| `ItemId` | `int` | NULL | — | FK → `Products(ProductId) [NO_ACTION]` |
| `ActionId` | `int` | NULL | — | FK → `RetentionActions(ActionId) [NO_ACTION]` |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_Notifications_CreatedAt)` | — |
| `ReadAt` | `datetime2` | NULL | — | — |
| `NoticeDay` | `date` | NULL | — | — |

### `dbo.PaymentMethods`
**Purpose:** Lookup: Cash, Card, E-Wallet, Bank Transfer payment methods.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Code` | `nvarchar(15)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.ProductCategories`
**Purpose:** Store-defined product and service categories (UC-11).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `CategoryId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `Name` | `nvarchar(60)` | NOT NULL | — | — |
| `Kind` | `nvarchar(8)` | NOT NULL | `(N'Product') (DF_ProductCategories_Kind)` | FK → `CategoryKinds(Code) [NO_ACTION]` |
| `SortOrder` | `smallint` | NOT NULL | — | — |
| `IsActive` | `bit` | NOT NULL | — | — |

### `dbo.Products`
**Purpose:** Camera gear, lenses, accessories, and counter services catalog (UC-12).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ProductId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `ProductCode` | `nvarchar(50)` | NOT NULL | — | — |
| `ProductName` | `nvarchar(200)` | NOT NULL | — | — |
| `UnitPrice` | `decimal(18,2)` | NOT NULL | — | — |
| `IsActive` | `bit` | NOT NULL | — | — |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_Products_CreatedAt)` | — |
| `CategoryId` | `int` | NULL | — | FK → `ProductCategories(CategoryId) [NO_ACTION]` |

### `dbo.ProductSuppliers`
**Purpose:** Many-to-many junction linking catalog products to suppliers with preferred flag and last cost (Note 1).
**CHECK constraints:** `CK_ProductSuppliers_LastCost`: `([LastCost] IS NULL OR [LastCost]>=(0))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ProductId` | `int` | NOT NULL | — | **PK**; FK → `Products(ProductId) [CASCADE]` |
| `SupplierId` | `int` | NOT NULL | — | **PK**; FK → `Suppliers(SupplierId) [NO_ACTION]` |
| `IsPreferred` | `bit` | NOT NULL | `(CONVERT([bit],(0))) (DF_ProductSuppliers_IsPreferred)` | — |
| `SupplierProductCode` | `nvarchar(40)` | NULL | — | — |
| `LastCost` | `decimal(12,2)` | NULL | — | — |

### `dbo.PromotionHoldouts`
**Purpose:** Optional control-group holdouts for eligible promotion recipients to measure incremental lift (Note 6, Decision D3=A).
**CHECK constraints:** `CK_PromotionHoldouts_Window`: `([ConversionWindowDays]>=(1) AND [ConversionWindowDays]<=(180))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `HoldoutId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `CustomerId` | `int` | NOT NULL | — | FK → `Customers(CustomerId) [NO_ACTION]` |
| `TemplateId` | `int` | NOT NULL | — | FK → `EmailTemplates(TemplateId) [NO_ACTION]` |
| `RuleId` | `int` | NULL | — | FK → `RetentionRules(RuleId) [SET_NULL]` |
| `HeldOutAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_PromotionHoldouts_HeldOutAt)` | — |
| `HeldOutByUserId` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `Segment` | `nvarchar(20)` | NOT NULL | — | — |
| `LifetimeValue` | `decimal(18,2)` | NULL | — | — |
| `ConversionWindowDays` | `smallint` | NOT NULL | `(CONVERT([smallint],(30))) (DF_PromotionHoldouts_ConversionWindowDays)` | — |
| `ConvertedReceiptId` | `int` | NULL | — | FK → `Receipts(ReceiptId) [SET_NULL]` |
| `ConvertedAt` | `datetime2` | NULL | — | — |

### `dbo.Purchases`
**Purpose:** Associative receipt line items linking Receipts to Products/Categories with per-line voiding (UC-04).
**CHECK constraints:** `CK_Purchases_Amount`: `([Amount]>(0))`; `CK_Purchases_Quantity`: `([Quantity]>(0))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `PurchaseId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `ProductId` | `int` | NULL | — | FK → `Products(ProductId) [NO_ACTION]` |
| `ItemName` | `nvarchar(200)` | NOT NULL | — | — |
| `CategoryId` | `int` | NOT NULL | — | FK → `ProductCategories(CategoryId) [NO_ACTION]` |
| `Quantity` | `smallint` | NOT NULL | — | — |
| `Amount` | `decimal(12,2)` | NOT NULL | — | — |
| `IsVoided` | `bit` | NOT NULL | — | — |
| `VoidReason` | `nvarchar(200)` | NULL | — | — |
| `VoidedAt` | `datetime2` | NULL | — | — |
| `VoidedBy` | `nvarchar(450)` | NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_Purchases_CreatedAt)` | — |
| `ClientRowId` | `uniqueidentifier` | NULL | — | — |
| `SyncedAt` | `datetime2` | NULL | — | — |
| `SerialNo` | `nvarchar(40)` | NULL | — | — |
| `VoidNote` | `nvarchar(200)` | NULL | — | — |
| `ReceiptId` | `int` | NOT NULL | — | FK → `Receipts(ReceiptId) [NO_ACTION]` |

### `dbo.Receipts`
**Purpose:** Counter sale transaction headers normalized in 2NF/3NF from Purchases (UC-04).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ReceiptId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `BranchId` | `int` | NOT NULL | `((1)) (DF_Receipts_BranchId)` | FK → `Branches(BranchId) [NO_ACTION]` |
| `CustomerId` | `int` | NOT NULL | — | FK → `Customers(CustomerId) [NO_ACTION]` |
| `ReceiptNo` | `nvarchar(30)` | NOT NULL | — | — |
| `PurchaseDate` | `date` | NOT NULL | — | — |
| `PaymentMethod` | `nvarchar(15)` | NOT NULL | `(N'Cash') (DF_Receipts_PaymentMethod)` | FK → `PaymentMethods(Code) [NO_ACTION]` |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_Receipts_CreatedAt)` | — |
| `CreatedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `ClientRowId` | `uniqueidentifier` | NULL | — | — |
| `SyncedAt` | `datetime2` | NULL | — | — |

### `dbo.RestockRequests`
**Purpose:** Pending, received, or cancelled supplier restock requests per item and branch (UC-12).
**CHECK constraints:** `CK_RestockRequests_Quantity`: `([Quantity] IS NULL OR [Quantity]>(0))`; `CK_RestockRequests_Status`: `([Status]=N'Cancelled' OR [Status]=N'Received' OR [Status]=N'On order')`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `RestockRequestId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `ProductId` | `int` | NOT NULL | — | FK → `Products(ProductId) [NO_ACTION]` |
| `BranchId` | `int` | NOT NULL | — | FK → `Branches(BranchId) [NO_ACTION]` |
| `Quantity` | `int` | NULL | — | — |
| `ExpectedOn` | `date` | NULL | — | — |
| `Status` | `nvarchar(20)` | NOT NULL | — | FK → `RestockStatuses(Code) [NO_ACTION]` |
| `RequestedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_RestockRequests_RequestedAt)` | — |
| `RequestedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `ClosedAt` | `datetime2` | NULL | — | — |

### `dbo.RestockStatuses`
**Purpose:** Lookup: On order, Received, Cancelled restock request statuses.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Code` | `nvarchar(20)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.RetentionActionEvidence`
**Purpose:** Final round note 6/7: one frozen fact behind a retention action (rule condition with value seen and threshold, or context), written when the action is created and never updated.
**CHECK constraints:** `CK_RetentionActionEvidence_EvidenceType`: `([EvidenceType]=N'Context' OR [EvidenceType]=N'RuleCondition')`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `EvidenceId` | `bigint IDENTITY` | NOT NULL | — | **PK** |
| `ActionId` | `int` | NOT NULL | — | FK → `RetentionActions(ActionId) [CASCADE]` |
| `EvidenceType` | `nvarchar(20)` | NOT NULL | — | — |
| `Metric` | `nvarchar(40)` | NOT NULL | — | — |
| `Operator` | `nvarchar(12)` | NULL | — | — |
| `ObservedValue` | `decimal(18,4)` | NULL | — | — |
| `Threshold` | `decimal(18,4)` | NULL | — | — |
| `ThresholdSetting` | `nvarchar(40)` | NULL | — | — |
| `RuleId` | `int` | NULL | — | FK → `RetentionRules(RuleId) [SET_NULL]` |
| `SourceTable` | `nvarchar(40)` | NULL | — | — |
| `SourceId` | `int` | NULL | — | — |
| `Summary` | `nvarchar(300)` | NOT NULL | — | — |
| `RecordedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_RetentionActionEvidence_RecordedAt)` | — |

### `dbo.RetentionActionReasons`
**Purpose:** Many-to-many junction linking each retention action to the structured risk reasons that triggered it (Note 1).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ActionId` | `int` | NOT NULL | — | **PK**; FK → `RetentionActions(ActionId) [CASCADE]` |
| `ReasonId` | `tinyint` | NOT NULL | — | **PK**; FK → `RiskReasons(ReasonId) [NO_ACTION]` |
| `ObservedSummary` | `nvarchar(200)` | NULL | — | — |

### `dbo.RetentionActions`
**Purpose:** Manager-logged retention actions justified by a BI insight source (UC-07).
**CHECK constraints:** `CK_RetentionActions_Justification`: `(len([Justification])>=(15))`; `CK_RetentionActions_LostNotes`: `([Status]<>N'Lost' OR len(isnull([OutcomeNotes],N''))>(0))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ActionId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `CustomerId` | `int` | NOT NULL | — | FK → `Customers(CustomerId) [NO_ACTION]` |
| `ActionTypeId` | `int` | NOT NULL | — | FK → `RetentionActionTypes(ActionTypeId) [NO_ACTION]` |
| `InsightSource` | `nvarchar(40)` | NOT NULL | — | FK → `InsightSources(Code) [NO_ACTION]` |
| `RiskReasons` | `nvarchar(500)` | NULL | — | — |
| `Justification` | `nvarchar(500)` | NOT NULL | — | — |
| `AssignedToUserId` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `DueDate` | `date` | NOT NULL | — | — |
| `Status` | `nvarchar(20)` | NOT NULL | `(N'Pending') (DF_RetentionActions_Status)` | FK → `RetentionStatuses(Code) [NO_ACTION]` |
| `OutcomeNotes` | `nvarchar(500)` | NULL | — | — |
| `CreatedByUserId` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_RetentionActions_CreatedAt)` | — |
| `OutcomeAt` | `datetime2` | NULL | — | — |
| `BranchId` | `int` | NOT NULL | `((1)) (DF_RetentionActions_BranchId)` | FK → `Branches(BranchId) [NO_ACTION]` |
| `ClientRowId` | `uniqueidentifier` | NULL | — | — |
| `SyncedAt` | `datetime2` | NULL | — | — |
| `OutcomeByUserId` | `nvarchar(450)` | NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `TriggeredRuleId` | `int` | NULL | — | FK → `RetentionRules(RuleId) [SET_NULL]` |

### `dbo.RetentionActionTypes`
**Purpose:** Store-defined retention actions (e.g., Maintenance voucher, Email offer) (UC-07/UC-11).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ActionTypeId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `Name` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |
| `IsActive` | `bit` | NOT NULL | — | — |
| `Code` | `nvarchar(20)` | NULL | — | — |

### `dbo.RetentionAutomationRuns`
**Purpose:** Audit log of scheduled and on-demand autonomous/auto-queue retention engine runs (counts queued, auto-sent, held out, skipped, and halt reason).
**CHECK constraints:** `CK_RetentionAutomationRuns_Status`: `([Status]=N'Failed' OR [Status]=N'Halted' OR [Status]=N'Completed' OR [Status]=N'Running')`; `CK_RetentionAutomationRuns_TriggerKind`: `([TriggerKind]=N'ManualRun' OR [TriggerKind]=N'Scheduled')`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `RunId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `StartedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_RetentionAutomationRuns_StartedAt)` | — |
| `FinishedAt` | `datetime2` | NULL | — | — |
| `TriggerKind` | `nvarchar(20)` | NOT NULL | — | — |
| `RulesEvaluated` | `int` | NOT NULL | `((0)) (DF_RetentionAutomationRuns_RulesEvaluated)` | — |
| `ActionsQueued` | `int` | NOT NULL | `((0)) (DF_RetentionAutomationRuns_ActionsQueued)` | — |
| `EmailsAutoSent` | `int` | NOT NULL | `((0)) (DF_RetentionAutomationRuns_EmailsAutoSent)` | — |
| `HoldoutsAssigned` | `int` | NOT NULL | `((0)) (DF_RetentionAutomationRuns_HoldoutsAssigned)` | — |
| `SkippedCount` | `int` | NOT NULL | `((0)) (DF_RetentionAutomationRuns_SkippedCount)` | — |
| `Status` | `nvarchar(20)` | NOT NULL | — | — |
| `Summary` | `nvarchar(500)` | NULL | — | — |

### `dbo.RetentionRuleAudits`
**Purpose:** Who changed a retention rule, when, and its JSON before and after.
**CHECK constraints:** `CK_RetentionRuleAudits_Action`: `([Action]=N'Toggled' OR [Action]=N'Reordered' OR [Action]=N'Updated' OR [Action]=N'Created')`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `AuditId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `RuleId` | `int` | NULL | — | FK → `RetentionRules(RuleId) [SET_NULL]` |
| `Action` | `nvarchar(20)` | NOT NULL | — | — |
| `ChangedByUserId` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `ChangedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_RetentionRuleAudits_ChangedAt)` | — |
| `BeforeJson` | `nvarchar(max)` | NULL | — | — |
| `AfterJson` | `nvarchar(max)` | NULL | — | — |

### `dbo.RetentionRuleConditions`
**Purpose:** Conditions of a retention rule: Metric Operator threshold. AND within a LogicalGroup, OR across groups. CompareToSetting reads TenantSettings.
**CHECK constraints:** `CK_RetentionRuleConditions_LogicalGroup`: `([LogicalGroup]>=(1) AND [LogicalGroup]<=(9))`; `CK_RetentionRuleConditions_Metric`: `([Metric]=N'ReceiptsCount' OR [Metric]=N'LifetimeValue' OR [Metric]=N'RecentAvgRating' OR [Metric]=N'OpenComplaintDays' OR [Metric]=N'EngagedInWindow' OR [Metric]=N'DaysSinceLastPurchase' OR [Met`; `CK_RetentionRuleConditions_Operator`: `([Operator]=N'NEQ' OR [Operator]=N'EQ' OR [Operator]=N'LTE' OR [Operator]=N'LT' OR [Operator]=N'GTE' OR [Operator]=N'GT')`; `CK_RetentionRuleConditions_Setting`: `([CompareToSetting] IS NULL OR ([CompareToSetting]=N'NewCustomerDays' OR [CompareToSetting]=N'EngagementWindowDays' OR [CompareToSetting]=N'LowRatingThreshold' OR [CompareToSetting]=N'ComplaintT`; `CK_RetentionRuleConditions_Threshold`: `([ThresholdValue] IS NOT NULL OR [CompareToSetting] IS NOT NULL)`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ConditionId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `RuleId` | `int` | NOT NULL | — | FK → `RetentionRules(RuleId) [CASCADE]` |
| `LogicalGroup` | `tinyint` | NOT NULL | `(CONVERT([tinyint],(1))) (DF_RetentionRuleConditions_LogicalGroup)` | — |
| `Metric` | `nvarchar(40)` | NOT NULL | — | — |
| `Operator` | `nvarchar(12)` | NOT NULL | — | — |
| `ThresholdValue` | `decimal(18,4)` | NULL | — | — |
| `CompareToSetting` | `nvarchar(40)` | NULL | — | — |

### `dbo.RetentionRules`
**Purpose:** Store retention rules (final round note 2): when a rule's conditions hold, vw_CustomerRisk puts the customer in its TargetSegment. Lowest Priority wins.
**CHECK constraints:** `CK_RetentionRules_CooldownDays`: `([CooldownDays] IS NULL OR [CooldownDays]>=(0) AND [CooldownDays]<=(365))`; `CK_RetentionRules_ExecutionMode`: `([ExecutionMode]=N'Autonomous' OR [ExecutionMode]=N'AutoQueue' OR [ExecutionMode]=N'Manual')`; `CK_RetentionRules_MinLifetimeValue`: `([MinLifetimeValue] IS NULL OR [MinLifetimeValue]>=(0))`; `CK_RetentionRules_Priority`: `([Priority]>=(1) AND [Priority]<=(9999))`; `CK_RetentionRules_ReasonKind`: `([ReasonKind] IS NULL OR ([ReasonKind]=N'Rating' OR [ReasonKind]=N'Complaint' OR [ReasonKind]=N'Recency'))`; `CK_RetentionRules_TargetSegment`: `([TargetSegment]=N'Lost' OR [TargetSegment]=N'At risk')`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `RuleId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `Name` | `nvarchar(80)` | NOT NULL | — | — |
| `Description` | `nvarchar(300)` | NULL | — | — |
| `BusinessReason` | `nvarchar(500)` | NOT NULL | — | — |
| `Priority` | `smallint` | NOT NULL | — | — |
| `IsActive` | `bit` | NOT NULL | `(CONVERT([bit],(1))) (DF_RetentionRules_IsActive)` | — |
| `TargetSegment` | `nvarchar(20)` | NOT NULL | — | — |
| `ReasonKind` | `nvarchar(20)` | NULL | — | — |
| `RecommendedActionTypeId` | `int` | NULL | — | FK → `RetentionActionTypes(ActionTypeId) [NO_ACTION]` |
| `DefaultTemplateId` | `int` | NULL | — | FK → `EmailTemplates(TemplateId) [NO_ACTION]` |
| `CooldownDays` | `int` | NULL | — | — |
| `IsSystemDefault` | `bit` | NOT NULL | `(CONVERT([bit],(0))) (DF_RetentionRules_IsSystemDefault)` | — |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_RetentionRules_CreatedAt)` | — |
| `UpdatedAt` | `datetime2` | NULL | — | — |
| `UpdatedByUserId` | `nvarchar(450)` | NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `AutoSendTemplateId` | `int` | NULL | — | FK → `EmailTemplates(TemplateId) [NO_ACTION]` |
| `BlockIfOpenComplaint` | `bit` | NOT NULL | `(CONVERT([bit],(1))) (DF_RetentionRules_BlockIfOpenComplaint)` | — |
| `ExecutionMode` | `nvarchar(20)` | NOT NULL | `(N'Manual') (DF_RetentionRules_ExecutionMode)` | — |
| `MinLifetimeValue` | `decimal(12,2)` | NULL | — | — |

### `dbo.RetentionStatuses`
**Purpose:** Lookup: Pending, Retained, No response, Lost retention action outcomes.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Code` | `nvarchar(20)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |

### `dbo.RiskReasons`
**Purpose:** Canonical lookup of risk reasons normalized out of RetentionActions.RiskReasons (Note 1).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `ReasonId` | `tinyint` | NOT NULL | — | **PK** |
| `Code` | `nvarchar(40)` | NOT NULL | — | — |
| `Label` | `nvarchar(120)` | NOT NULL | — | — |
| `Category` | `nvarchar(30)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | `(CONVERT([smallint],(0))) (DF_RiskReasons_SortOrder)` | — |
| `IsActive` | `bit` | NOT NULL | `(CONVERT([bit],(1))) (DF_RiskReasons_IsActive)` | — |

### `dbo.StaffMessages`
**Purpose:** Internal staff chat messages with optional CRM record links.
**CHECK constraints:** `CK_StaffMessages_AtMostOneLink`: `((((case when [CustomerId] IS NOT NULL then (1) else (0) end+case when [ComplaintId] IS NOT NULL then (1) else (0) end)+case when [InquiryId] IS NOT NULL then (1) else (0) end)+case when [ItemId] IS NOT NULL`; `CK_StaffMessages_BodyNotBlank`: `(len(ltrim(rtrim([Body])))>(0))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `MessageId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `ConversationId` | `int` | NOT NULL | — | FK → `Conversations(ConversationId) [CASCADE]` |
| `SenderUserId` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `Body` | `nvarchar(2000)` | NOT NULL | — | — |
| `CustomerId` | `int` | NULL | — | FK → `Customers(CustomerId) [NO_ACTION]` |
| `ComplaintId` | `int` | NULL | — | FK → `Complaints(ComplaintId) [NO_ACTION]` |
| `InquiryId` | `int` | NULL | — | FK → `Inquiries(InquiryId) [NO_ACTION]` |
| `ItemId` | `int` | NULL | — | FK → `Products(ProductId) [NO_ACTION]` |
| `SentAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_StaffMessages_SentAt)` | — |

### `dbo.StockCountLogs`
**Purpose:** Audit trail of physical stock count adjustments per product and branch (UC-12).
**CHECK constraints:** `CK_StockCountLogs_Counted`: `([CountedQty]>=(0))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `StockCountLogId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `ProductId` | `int` | NOT NULL | — | FK → `Products(ProductId) [NO_ACTION]` |
| `BranchId` | `int` | NOT NULL | — | FK → `Branches(BranchId) [NO_ACTION]` |
| `CountedQty` | `int` | NOT NULL | — | — |
| `PreviousQty` | `int` | NOT NULL | — | — |
| `IsStartingCount` | `bit` | NOT NULL | — | — |
| `CountedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_StockCountLogs_CountedAt)` | — |
| `CountedBy` | `nvarchar(450)` | NOT NULL | — | FK → `Users(UserId) [NO_ACTION]` |
| `ClientRowId` | `uniqueidentifier` | NULL | — | — |
| `SyncedAt` | `datetime2` | NULL | — | — |

### `dbo.Suppliers`
**Purpose:** Camera gear and accessory suppliers/distributors (Note 1, Decision D1=B).

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `SupplierId` | `int IDENTITY` | NOT NULL | — | **PK** |
| `SupplierCode` | `nvarchar(20)` | NOT NULL | — | — |
| `SupplierName` | `nvarchar(150)` | NOT NULL | — | — |
| `ContactPerson` | `nvarchar(100)` | NULL | — | — |
| `ContactNumber` | `nvarchar(20)` | NULL | — | — |
| `EmailAddress` | `nvarchar(256)` | NULL | — | — |
| `IsActive` | `bit` | NOT NULL | `(CONVERT([bit],(1))) (DF_Suppliers_IsActive)` | — |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_Suppliers_CreatedAt)` | — |

### `dbo.TenantSettings`
**Purpose:** Single-row store operational, relative-recency risk, and email throttling thresholds (UC-11).
**CHECK constraints:** `CK_TenantSettings_AutoRetentionRunHour`: `([AutoRetentionRunHour]>=(0) AND [AutoRetentionRunHour]<=(23))`; `CK_TenantSettings_ComplaintLimit`: `([ComplaintTimeLimitDays]>=(1) AND [ComplaintTimeLimitDays]<=(90))`; `CK_TenantSettings_FollowUp`: `([InquiryFollowUpDays]>=(1) AND [InquiryFollowUpDays]<=(60))`; `CK_TenantSettings_LowStock`: `([LowStockThreshold]>=(0) AND [LowStockThreshold]<=(1000))`; `CK_TenantSettings_Promo`: `([PromoCooldownDays]>=(7) AND [PromoCooldownDays]<=(365) AND ([PromoDailyCap]>=(1) AND [PromoDailyCap]<=(400)))`; `CK_TenantSettings_PromoConversionWindowDays`: `([PromoConversionWindowDays]>=(1) AND [PromoConversionWindowDays]<=(180))`; `CK_TenantSettings_PromoHoldout`: `([PromoHoldoutPercent]>=(0) AND [PromoHoldoutPercent]<=(50))`; `CK_TenantSettings_RiskCounts`: `([MinPurchasesForPersonalCycle]>=(2) AND [MinPurchasesForPersonalCycle]<=(50) AND ([RatingWindow]>=(1) AND [RatingWindow]<=(50)) AND ([LowRatingThreshold]>=(1.0) AND [LowRatingThreshold]<=(5.0)))`; `CK_TenantSettings_RiskDays`: `([DefaultCycleDays]>=(1) AND [DefaultCycleDays]<=(3650) AND ([MinCycleDays]>=(1) AND [MinCycleDays]<=(3650)) AND ([EngagementWindowDays]>=(1) AND [EngagementWindowDays]<=(3650)) AND ([NewCustomerDays]>=(1) AND [`; `CK_TenantSettings_RiskMultipliers`: `([RecencyMultiplier]>=(1.0) AND [RecencyMultiplier]<=(10) AND ([LostMultiplier]>=(1.0) AND [LostMultiplier]<=(10)) AND [LostMultiplier]>[RecencyMultiplier])`; `CK_TenantSettings_SingleRow`: `([SettingsId]=(1))`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `SettingsId` | `int` | NOT NULL | — | **PK** |
| `InquiryFollowUpDays` | `int` | NOT NULL | `((3)) (DF_TenantSettings_InquiryFollowUpDays)` | — |
| `LowStockThreshold` | `int` | NOT NULL | `((2)) (DF_TenantSettings_LowStockThreshold)` | — |
| `ComplaintTimeLimitDays` | `int` | NOT NULL | `((7)) (DF_TenantSettings_ComplaintTimeLimitDays)` | — |
| `DefaultCycleDays` | `int` | NOT NULL | `((365)) (DF_TenantSettings_DefaultCycleDays)` | — |
| `EngagementWindowDays` | `int` | NOT NULL | `((60)) (DF_TenantSettings_EngagementWindowDays)` | — |
| `LostMultiplier` | `decimal(4,2)` | NOT NULL | `((3.0)) (DF_TenantSettings_LostMultiplier)` | — |
| `LowRatingThreshold` | `decimal(3,1)` | NOT NULL | `((2.5)) (DF_TenantSettings_LowRatingThreshold)` | — |
| `MinCycleDays` | `int` | NOT NULL | `((30)) (DF_TenantSettings_MinCycleDays)` | — |
| `MinPurchasesForPersonalCycle` | `int` | NOT NULL | `((3)) (DF_TenantSettings_MinPurchasesForPersonalCycle)` | — |
| `NewCustomerDays` | `int` | NOT NULL | `((30)) (DF_TenantSettings_NewCustomerDays)` | — |
| `RatingWindow` | `int` | NOT NULL | `((3)) (DF_TenantSettings_RatingWindow)` | — |
| `RecencyMultiplier` | `decimal(4,2)` | NOT NULL | `((1.5)) (DF_TenantSettings_RecencyMultiplier)` | — |
| `PromoCooldownDays` | `int` | NOT NULL | `((30)) (DF_TenantSettings_PromoCooldownDays)` | — |
| `PromoDailyCap` | `int` | NOT NULL | `((100)) (DF_TenantSettings_PromoDailyCap)` | — |
| `PromoConversionWindowDays` | `int` | NOT NULL | `((30)) (DF_TenantSettings_PromoConversionWindowDays)` | — |
| `PromoHoldoutPercent` | `tinyint` | NOT NULL | `(CONVERT([tinyint],(0))) (DF_TenantSettings_PromoHoldoutPercent)` | — |
| `AutoRetentionEnabled` | `bit` | NOT NULL | `(CONVERT([bit],(0))) (DF_TenantSettings_AutoRetentionEnabled)` | — |
| `AutoRetentionRunHour` | `tinyint` | NOT NULL | `(CONVERT([tinyint],(8))) (DF_TenantSettings_AutoRetentionRunHour)` | — |

### `dbo.Users`
**Purpose:** Synchronized tenant staff directory (FK target for all staff audit columns; isolated from MasterCrm).
**CHECK constraints:** `CK_Users_Role`: `([Role]=N'Staff' OR [Role]=N'Manager' OR [Role]=N'AdminClient')`

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `UserId` | `nvarchar(450)` | NOT NULL | — | **PK** |
| `Username` | `nvarchar(256)` | NOT NULL | — | — |
| `FullName` | `nvarchar(100)` | NOT NULL | — | — |
| `Role` | `nvarchar(30)` | NOT NULL | — | — |
| `BranchId` | `int` | NOT NULL | `((1)) (DF_Users_BranchId)` | FK → `Branches(BranchId) [NO_ACTION]` |
| `IsActive` | `bit` | NOT NULL | `(CONVERT([bit],(1))) (DF_Users_IsActive)` | — |
| `CreatedAt` | `datetime2` | NOT NULL | `(dateadd(hour,(8),sysutcdatetime())) (DF_Users_CreatedAt)` | — |

### `dbo.WaitlistStatuses`
**Purpose:** Lookup: Waiting, Contacted, Sold, Not interested waitlist states.

| Column | Type | Null | Default | Keys / Constraints |
|---|---|---|---|---|
| `Code` | `nvarchar(14)` | NOT NULL | — | **PK** |
| `DisplayName` | `nvarchar(60)` | NOT NULL | — | — |
| `SortOrder` | `smallint` | NOT NULL | — | — |
