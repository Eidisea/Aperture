# Aperture CRM — Entity-Relationship Diagrams (`ERD.md`)

All diagrams below reflect the **Live Commercial Schema (Phases A–E)** verified directly against live `MasterCrm` (13 domain tables, 12 FKs) and `TenantA/B/C_Aperture` (60 domain tables, 115 FKs, 2 views, 4 hardened stored procedures). Rendered high-res PNG diagrams live in `docs\final\ssms\`.

---

## 1. Master Database (`MasterCrm`)

```mermaid
erDiagram
    Plans ||--o{ Companies : "PlanCode"
    CompanyStatuses ||--o{ Companies : "Status"
    Companies ||--o{ CompanyDatabases : "CompanyId"
    Companies ||--o{ AspNetUsers : "CompanyId (nullable for SuperAdmin)"
    AspNetUsers ||--o{ AspNetUserRoles : "UserId"
    AspNetRoles ||--o{ AspNetUserRoles : "RoleId"
    AspNetUsers ||--o{ AspNetUserClaims : "UserId"
    AspNetUsers ||--o{ AspNetUserLogins : "UserId"
    AspNetUsers ||--o{ AspNetUserTokens : "UserId"
    AspNetRoles ||--o{ AspNetRoleClaims : "RoleId"
    AspNetUsers ||--o{ UserTermsAcceptances : "UserId (CASCADE)"
    TermsVersions ||--o{ UserTermsAcceptances : "TermsVersionId"

    Plans {
        nvarchar_20 PlanCode PK
        nvarchar_50 PlanName
        decimal_10_2 MonthlyFee
    }
    CompanyStatuses {
        nvarchar_20 StatusCode PK
        nvarchar_50 DisplayName
        smallint SortOrder
    }
    Companies {
        int CompanyId PK
        nvarchar_20 CompanyCode UK
        nvarchar_100 CompanyName
        nvarchar_20 PlanCode FK
        datetime2 SubscriptionStart
        datetime2 SubscriptionEnd
        nvarchar_20 Status FK
        datetime2 CreatedAt
    }
    CompanyDatabases {
        int CompanyDatabaseId PK
        int CompanyId FK
        nvarchar_150 ServerName
        nvarchar_100 DatabaseName
        nvarchar_60 CredentialKey
        nvarchar_100 SqlUserId
        nvarchar_1000 SqlPasswordEnc
        bit IsActive
    }
    AspNetUsers {
        nvarchar_450 Id PK
        nvarchar_256 UserName UK
        nvarchar_100 FullName
        int CompanyId FK
        int BranchId
        bit IsActive
        datetime2 CreatedAt
        datetime2 LastSignInAt
    }
    AspNetRoles {
        nvarchar_450 Id PK
        nvarchar_256 Name UK
    }
    AspNetUserRoles {
        nvarchar_450 UserId PK_FK
        nvarchar_450 RoleId PK_FK
    }
    TermsVersions {
        int TermsVersionId PK
        nvarchar_20 VersionCode UK
        nvarchar_120 Title
        nvarchar_1000 SummaryBullets
        nvarchar_max ContentMarkdown
        datetime2 EffectiveAt
        bit IsCurrent
        datetime2 CreatedAt
    }
    UserTermsAcceptances {
        bigint AcceptanceId PK
        nvarchar_450 UserId FK
        int TermsVersionId FK
        datetime2 AcceptedAt
        nvarchar_40 AppVersion
        nvarchar_200 UserAgent
    }
```

---

## 2. Tenant Database — Core Operational & Configuration Entities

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

    Users ||--o{ Customers : "EmailOptInByUserId"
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

    ProductCategories ||--o{ Products : "CategoryId"
    ProductCategories ||--o{ Purchases : "CategoryId"
    ProductCategories ||--o{ Inquiries : "CategoryId"
    Products ||--o{ Inventories : "ProductId"
    Products ||--o{ Purchases : "ProductId"
    Products ||--o{ Inquiries : "ProductId"
    Products ||--o{ StockCountLogs : "ProductId"
    Products ||--o{ RestockRequests : "ProductId"
    Branches ||--o{ RestockRequests : "BranchId"
    RestockStatuses ||--o{ RestockRequests : "Status"
    Products ||--o{ ProductSuppliers : "ProductId (M:N)"
    Suppliers ||--o{ ProductSuppliers : "SupplierId (M:N)"
    RetentionActions ||--o{ RetentionActionReasons : "ActionId (M:N)"
    RiskReasons ||--o{ RetentionActionReasons : "ReasonId (M:N)"
    EmailTemplates ||--o{ EmailTemplateCategories : "TemplateId (M:N)"
    ProductCategories ||--o{ EmailTemplateCategories : "CategoryId (M:N)"
    EmailTemplates ||--o{ EmailTemplateBlocks : "TemplateId"
    EmailBlockTypes ||--o{ EmailTemplateBlocks : "BlockTypeId"
    EmailImages ||--o{ EmailTemplateBlocks : "ImageId"
    Conversations ||--o{ ConversationMembers : "ConversationId (M:N)"
    Users ||--o{ ConversationMembers : "UserId (M:N)"
    Conversations ||--o{ StaffMessages : "ConversationId"
    StaffMessages ||--o{ MessageMentions : "MessageId (M:N)"
    Users ||--o{ MessageMentions : "UserId (M:N)"
    Users ||--o{ Notifications : "UserId"
    NotificationKinds ||--o{ Notifications : "KindId"

    Customers ||--o{ CustomerFieldValues : "CustomerId"
    CustomFields ||--o{ CustomerFieldValues : "FieldId"
    CustomFields ||--o{ CustomFieldOptions : "FieldId"

    Customers ||--o{ Receipts : "CustomerId"
    Receipts ||--|{ Purchases : "ReceiptId"

    Customers ||--o{ Inquiries : "CustomerId"
    Receipts ||--o{ Inquiries : "ConvertedReceiptId"
    Inquiries ||--o{ InquiryStatusChanges : "InquiryId"

    Customers ||--o{ Complaints : "CustomerId"
    ComplaintTypes ||--o{ Complaints : "ComplaintTypeId"
    Receipts ||--o{ Complaints : "ReceiptId"
    Complaints ||--o{ ComplaintStatusChanges : "ComplaintId"

    Customers ||--o{ Feedback : "CustomerId"

    Customers ||--o{ RetentionActions : "CustomerId"
    RetentionActionTypes ||--o{ RetentionActions : "ActionTypeId"
    RetentionActions ||--o| EmailSends : "ActionId"
    Customers ||--o{ EmailSends : "CustomerId"

    TenantSettings {
        int SettingsId PK "CHECK = 1"
        int InquiryFollowUpDays
        int LowStockThreshold
        int ComplaintTimeLimitDays
        int DefaultCycleDays
        int EngagementWindowDays
        decimal_4_2 LostMultiplier
        decimal_3_2 LowRatingThreshold
        int MinCycleDays
        int MinPurchasesForPersonalCycle
        int NewCustomerDays
        int RatingWindow
        decimal_4_2 RecencyMultiplier
        int PromoCooldownDays
        int PromoDailyCap
        int PromoConversionWindowDays
        tinyint PromoHoldoutPercent
        bit AutoRetentionEnabled
        tinyint AutoRetentionRunHour
    }
    EmailTemplates {
        int TemplateId PK
        nvarchar_80 Name
        nvarchar_200 Subject
        nvarchar_max Body
        bit IsActive
    }
    GmailConnections {
        int ConnectionId PK "CHECK = 1"
        nvarchar_max RefreshTokenEnc
        datetime2 ConnectedAt
        nvarchar_12 Status FK
        nvarchar_300 LastError
        datetime2 LastErrorAt
        nvarchar_450 ConnectedByUserId FK
    }
```

---

## 3. Tenant Database — Code-Keyed Lookup (Reference) Tables (D3)

Every domain code column on operational tables is enforced by a real foreign key to its reference table:

```mermaid
erDiagram
    CategoryKinds ||--o{ ProductCategories : "Kind"
    CustomFieldTypes ||--o{ CustomFields : "FieldType"
    PaymentMethods ||--o{ Receipts : "PaymentMethod"
    InquiryChannels ||--o{ Inquiries : "Channel"
    InquiryStatuses ||--o{ Inquiries : "Status"
    WaitlistStatuses ||--o{ Inquiries : "WaitlistStatus"
    ComplaintPriorities ||--o{ Complaints : "Priority"
    ComplaintStatuses ||--o{ Complaints : "Status"
    ComplaintStatuses ||--o{ ComplaintStatusChanges : "FromStatus / ToStatus"
    RetentionStatuses ||--o{ RetentionActions : "Status"
    InsightSources ||--o{ RetentionActions : "InsightSource"
    EmailSendStatuses ||--o{ EmailSends : "Status"
    GmailConnectionStatuses ||--o{ GmailConnections : "Status"
```

*(Note: `InquiryStatusChanges.FromStatus` and `ToStatus` hold inquiry statuses as well as waitlist transition markers (`Waiting`, `Contacted`, `Sold`, `Cancelled`), validated via `CK_InquiryStatusChanges_FromStatus` and `CK_InquiryStatusChanges_ToStatus`.)*

---

## 4. Database Views (Read-Only Computed Projections)

Views are marked separately from base tables because they store **no rows** and compute derived metrics on demand:

```mermaid
erDiagram
    vw_CustomerRisk {
        int CustomerId "VIEW — computed from Customers, Receipts, Purchases, Inquiries, Complaints, Feedback, TenantSettings"
        nvarchar_20 CustomerCode
        nvarchar_200 CustomerName
        int BranchId
        int PurchaseCount "Active non-voided purchase lines"
        decimal_18_2 LifetimeValue "Computed SUM(Amount), never stored"
        date LastPurchaseDate
        int ExpectedCycleDays "Relative recency (personal / category / default)"
        int DaysSinceLastPurchase
        nvarchar_10 Segment "New | Active | At risk | Lost"
        bit IsAtRisk
        bit IsOverdue
        bit HasOverdueComplaint
        bit HasLowRating
        nvarchar_500 RiskReasons
        int MatchedRuleId "Winning RetentionRules.RuleId (P6)"
    }
    vw_ItemAvailability {
        int ProductId "VIEW — computed from Products, Branches, ProductCategories, Inventories, Inquiries, TenantSettings"
        nvarchar_30 ProductCode
        nvarchar_100 ProductName
        int CategoryId
        nvarchar_50 CategoryName
        nvarchar_10 CategoryKind "Product | Service"
        int BranchId
        nvarchar_80 BranchName
        int QuantityOnHand
        nvarchar_20 StockStatus "Service | Out of stock | Low stock | In stock"
        int WaitingCount "Open waitlist inquiries (Waiting/Contacted)"
        datetime2 LastUpdatedAt
    }
```

---

## 5. Tenant Database — Dynamic Retention Rules, Promotion Evidence, Holdouts & Automation (P6, P7 & Phases B–D)

```mermaid
erDiagram
    RetentionRules ||--o{ RetentionRuleConditions : "RuleId (CASCADE)"
    RetentionRules ||--o{ RetentionRuleAudits : "RuleId (SET NULL)"
    RetentionRules ||--o{ RetentionActions : "TriggeredRuleId (SET NULL)"
    RetentionRules ||--o{ RetentionActionEvidence : "RuleId (SET NULL)"
    RetentionActionTypes ||--o{ RetentionRules : "RecommendedActionTypeId"
    EmailTemplates ||--o{ RetentionRules : "DefaultTemplateId / AutoSendTemplateId"
    Users ||--o{ RetentionRules : "UpdatedByUserId"
    Users ||--o{ RetentionRuleAudits : "ChangedByUserId"

    RetentionActions ||--o{ RetentionActionEvidence : "ActionId (CASCADE)"
    EmailSends ||--o| EmailSendEvidence : "SendId (CASCADE, 1:1)"
    Receipts ||--o{ EmailSends : "ConvertedReceiptId (SET NULL)"

    Customers ||--o{ PromotionHoldouts : "CustomerId"
    RetentionRules ||--o{ PromotionHoldouts : "RuleId (SET NULL)"
    EmailTemplates ||--o{ PromotionHoldouts : "TemplateId"
    Receipts ||--o{ PromotionHoldouts : "ConvertedReceiptId (SET NULL)"
    Users ||--o{ PromotionHoldouts : "HeldOutByUserId"

    RetentionRules {
        int RuleId PK
        nvarchar_80 Name UK
        smallint Priority
        bit IsActive
        nvarchar_20 TargetSegment
        nvarchar_20 ReasonKind
        int RecommendedActionTypeId FK
        int DefaultTemplateId FK
        int AutoSendTemplateId FK
        int CooldownDays
        decimal_12_2 MinLifetimeValue
        bit BlockIfOpenComplaint
        nvarchar_20 ExecutionMode
        bit IsSystemDefault
    }
    RetentionRuleConditions {
        int ConditionId PK
        int RuleId FK
        tinyint LogicalGroup
        nvarchar_40 Metric
        nvarchar_12 Operator
        decimal_18_4 ThresholdValue
        nvarchar_40 CompareToSetting
    }
    RetentionRuleAudits {
        int AuditId PK
        int RuleId FK
        nvarchar_20 Action
        nvarchar_450 ChangedByUserId FK
        datetime2 ChangedAt
        nvarchar_max BeforeJson
        nvarchar_max AfterJson
    }
    RetentionActionEvidence {
        bigint EvidenceId PK
        int ActionId FK
        nvarchar_20 EvidenceType
        nvarchar_40 Metric
        nvarchar_12 Operator
        decimal_18_4 ObservedValue
        decimal_18_4 Threshold
        nvarchar_40 ThresholdSetting
        int RuleId FK
        nvarchar_40 SourceTable
        int SourceId
        nvarchar_200 Summary
        datetime2 RecordedAt
    }
    EmailSendEvidence {
        int SendId PK_FK
        datetime2 CheckedAt
        bit ConsentOptIn
        datetime2 ConsentAt
        nvarchar_20 ConsentSource
        bit Unsubscribed
        bit AddressValid
        int CooldownDays
        datetime2 LastPromoAt
        bit CooldownPassed
        int SentTodayBefore
        int DailyCap
        nvarchar_20 Segment
        int TemplateId FK
        int RuleId FK
        nvarchar_20 TemplateReason
        nvarchar_50 LastCategory
        nvarchar_50 CategoryMatch
        nvarchar_20 ValueBand
        decimal_12_2 LifetimeValue
    }
    PromotionHoldouts {
        int HoldoutId PK
        int CustomerId FK
        int TemplateId FK
        int RuleId FK
        datetime2 HeldOutAt
        nvarchar_450 HeldOutByUserId FK
        nvarchar_20 Segment
        decimal_12_2 LifetimeValue
        smallint ConversionWindowDays
        int ConvertedReceiptId FK
        datetime2 ConvertedAt
    }
    RetentionAutomationRuns {
        int RunId PK
        datetime2 StartedAt
        datetime2 FinishedAt
        nvarchar_20 TriggerKind
        int RulesEvaluated
        int ActionsQueued
        int EmailsAutoSent
        int HoldoutsAssigned
        int SkippedCount
        nvarchar_20 Status
        nvarchar_500 Summary
    }
```
