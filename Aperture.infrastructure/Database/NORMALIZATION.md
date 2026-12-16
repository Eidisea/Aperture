# Aperture CRM — Normalization & Design Justification (`NORMALIZATION.md`)

This document verifies **First Normal Form (1NF)**, **Second Normal Form (2NF)**, and **Third Normal Form (3NF)** across every table in `MasterCrm` (11 domain tables) and the tenant databases (59 domain tables) after **Final Round P5–P7 (`final-p9` sync)**, including Backend 05 (B1–B3), Note 1 junction tables, Note 2 dynamic retention rules, and Note 6 immutable promotion evidence & holdouts, and records every intentional denormalization or rejected junction candidate with its defense rationale.

---

## 1. Normal Form Summary

| Normal Form | Rule | How Aperture CRM Satisfies It |
|---|---|---|
| **1NF** | Atomic values, no repeating groups, primary key on every table | Every table has a primary key; `CustomFields.Choices` (previously pipe-delimited `Canon\|Nikon\|Sony`) was normalized into `CustomFieldOptions` (D6); multi-line sales store one row per item in `Purchases` under `Receipts` (D1). |
| **2NF** | In 1NF, and every non-key attribute depends on the **whole** primary key | Surrogate single-column PKs on operational tables prevent partial dependencies; composite keys (`AspNetUserRoles`, `AspNetUserLogins`, `AspNetUserTokens`) carry only attributes depending on the full key; receipt-level attributes (`ReceiptNo`, `CustomerId`, `BranchId`, `PurchaseDate`, `PaymentMethod`, `CreatedBy`) were moved out of `Purchases` into `Receipts` (D1). |
| **3NF** | In 2NF, and no non-key attribute depends transitively on another non-key attribute | All 12 copied `*Name` columns (`CreatedByName`, `ResolvedByName`, `ChangedByName`, `CountedByName`, `AssignedToName`, `OutcomeByName`, `SentByName`, `ConnectedByName`, `EmailOptInBy`) were dropped and replaced by real FKs to tenant `Users` (D2); `Companies.IsActive` was dropped because it was functionally determined by `Companies.Status` (D9); lifetime value and risk segments are computed dynamically in `vw_CustomerRisk`, never stored. |

---

## 2. Table-by-Table Verification

### Master Database (`MasterCrm` — 11 Tables)

| Table | PK | 1NF | 2NF | 3NF | Notes |
|---|---|---|---|---|---|
| `Plans` | `PlanCode` | Pass | Pass | Pass | Code-keyed reference table (`BASIC`, `STANDARD`, `PREMIUM`). |
| `CompanyStatuses` | `StatusCode` | Pass | Pass | Pass | Code-keyed lookup table (`Active`, `Suspended`) enforcing `Companies.Status` (D3). |
| `Companies` | `CompanyId` | Pass | Pass | Pass | Subscription/plan metadata only; `IsActive` dropped (D9 — derived from `Status = 'Active'`); connection routing separated into `CompanyDatabases`. |
| `CompanyDatabases` | `CompanyDatabaseId` | Pass | Pass | Pass | Per-tenant DB routing & encrypted SQL credentials (`CredentialKey` narrowed to `nvarchar(60)`, D16). |
| `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims` | Identity PKs | Pass | Pass | Pass | Standard ASP.NET Core Identity schema (`NormalizedUserName`/`NormalizedEmail` are Identity's canonical case-insensitive lookup columns). |

### Tenant Database — Core & Configuration Tables (24 Tables)

| Table | PK | 1NF | 2NF | 3NF | Notes |
|---|---|---|---|---|---|
| `Branches` | `BranchId` | Pass | Pass | Pass | Store locations (UC-08); referenced by all core operational tables. |
| `Users` | `UserId` | Pass | Pass | Pass | Tenant-local copy of store staff (`AspNetUsers.Id` PK, `BranchId` FK) enabling intra-DB FKs and removing 12 `*Name` columns (D2). |
| `Customers` | `CustomerId` | Pass | Pass | Pass | Atomic contact profile; `Address` dropped (D15), `ContactNumber` normalized (`09XXXXXXXXX`, unique), `EmailOptInByUserId` FK to `Users` (D2); lifetime value never stored. |
| `CustomFields` | `FieldId` | Pass | Pass | Pass | Store-defined field definitions (UC-11); `FieldType` FK to `CustomFieldTypes` (D3); pipe-delimited `Choices` removed (D6). |
| `CustomFieldOptions` | `CustomFieldOptionId` | Pass | Pass | Pass | 1NF child table for `Choice` field options (`UQ (FieldId, OptionValue)`) replacing `CustomFields.Choices` (D6). |
| `CustomerFieldValues` | `(CustomerId, FieldId)` | Pass | Pass | Pass | Composite PK junction (`CustomerId, FieldId`); intentional EAV extension for UC-11 (see §3). |
| `ProductCategories` | `CategoryId` | Pass | Pass | Pass | Store-defined categories (UC-11); `Kind` FK to `CategoryKinds` (`Product` / `Service`, D3). |
| `Products` | `ProductId` | Pass | Pass | Pass | Catalog items/services (`CategoryId` FK); `UnitPrice` kept as optional catalog reference price (D8). |
| `Inventories` | `InventoryId` | Pass | Pass | Pass | `UQ (ProductId, BranchId)`; `QuantityOnHand` narrowed to `int` (`CK >= 0`) and unused `ReorderLevel` dropped (D8). |
| `StockCountLogs` | `StockCountLogId` | Pass | Pass | Pass | Point-in-time audit trail of stock count adjustments (`CountedBy` FK to `Users`, D2). |
| `Receipts` | `ReceiptId` | Pass | Pass | Pass | Sale header (`ReceiptNo` unique, `CustomerId`, `BranchId`, `PurchaseDate`, `PaymentMethod` FK, `CreatedBy` FK); eliminates 2NF/3NF header repetition (D1). |
| `Purchases` | `PurchaseId` | Pass | Pass | Pass | Sale line items (`ReceiptId` FK `NOT NULL`, `ProductId`, `Quantity`, `Amount`, per-line void fields); `ItemName` & `CategoryId` are intentional historical snapshots (see §3). |
| `Inquiries` | `InquiryId` | Pass | Pass | Pass | Customer inquiries & waitlist (`Channel`, `Status`, `WaitlistStatus` FKs, `ConvertedReceiptId` FK to `Receipts` replacing text `ConvertedReceiptNo`, D3/D5). |
| `InquiryStatusChanges` | `InquiryStatusChangeId` | Pass | Pass | Pass | Dedicated audit child of `Inquiries` (`InquiryId` NOT NULL FK, `ChangedBy` FK to `Users`), replacing polymorphic `StatusChanges` (D4). |
| `ComplaintTypes` | `ComplaintTypeId` | Pass | Pass | Pass | Store-defined complaint categories (UC-11). |
| `Complaints` | `ComplaintId` | Pass | Pass | Pass | Customer complaints (`ComplaintTypeId`, `Priority`, `Status`, `ReceiptId` FK replacing text `ReceiptNo`, `CreatedBy`/`ResolvedBy` FKs, D2/D3/D5). |
| `ComplaintStatusChanges` | `ComplaintStatusChangeId` | Pass | Pass | Pass | Dedicated audit child of `Complaints` (`ComplaintId` NOT NULL FK, `FromStatus`/`ToStatus` FKs to `ComplaintStatuses`, `ChangedBy` FK, D4). |
| `Feedback` | `FeedbackId` | Pass | Pass | Pass | 1–5 customer rating (`CK_Feedback_Rating`) and comment; `CreatedBy` FK to `Users`. |
| `RetentionActionTypes` | `ActionTypeId` | Pass | Pass | Pass | Store-defined retention action types (UC-11). |
| `RetentionActions` | `ActionId` | Pass | Pass | Pass | BI-justified retention actions (`Status` & `InsightSource` FKs, `AssignedToUserId`/`CreatedByUserId`/`OutcomeByUserId` FKs; `RiskReasons` normalized into `RetentionActionReasons` junction in P5, with text column kept in dual-write for backward compatibility). |
| `EmailTemplates` | `TemplateId` | Pass | Pass | Pass | Reusable promotional/retention email templates; linked to promoted categories via `EmailTemplateCategories` junction (P5). |
| `EmailSends` | `SendId` | Pass | Pass | Pass | Audit log of sent emails (`Status` FK to `EmailSendStatuses`, `SentByUserId` FK to `Users`; `ToAddress`/`IntendedAddress`/`Subject`/`Body` are immutable sent-message snapshots). |
| `GmailConnections` | `ConnectionId` | Pass | Pass | Pass | Single-row (`CK_GmailConnections_SingleRow`) OAuth state (`Status` FK, `ConnectedByUserId` FK). |
| `TenantSettings` | `SettingsId` | Pass | Pass | Pass | Single-row (`CK_TenantSettings_SingleRow`) relative-recency & email-throttling thresholds with 7 range `CHECK` constraints. |

### Tenant Database — Messaging, Rich Email, Restock, Suppliers & Note 1 Junction Tables (17 Tables — B1–B3 & P5)

| Table | PK | 1NF | 2NF | 3NF | Notes |
|---|---|---|---|---|---|
| `Conversations` | `ConversationId` | Pass | Pass | Pass | Staff team/direct chat channels (`KindId` FK, `BranchId` FK, `CK_Conversations_KindBranch`). |
| `ConversationMembers` | `(ConversationId, UserId)` | Pass | Pass | Pass | Composite PK M:N junction assigning staff to conversations with read markers. |
| `StaffMessages` | `MessageId` | Pass | Pass | Pass | Staff chat messages with at-most-one optional CRM record link (`CK_StaffMessages_AtMostOneLink`). |
| `MessageMentions` | `(MessageId, UserId)` | Pass | Pass | Pass | Composite PK M:N junction tracking `@mentioned` users per message. |
| `Notifications` | `NotificationId` | Pass | Pass | Pass | In-app alerts (`KindId` FK, 3 filtered unique daily-dedupe indexes). |
| `EmailImages` | `ImageId` | Pass | Pass | Pass | Uploaded PNG/JPEG assets (`CK_EmailImages_ContentType`, `Dimensions`, `SizeBytes`). |
| `EmailTemplateBlocks` | `BlockId` | Pass | Pass | Pass | Ordered rich-email blocks (`TemplateId` FK, `BlockTypeId` FK, `ImageId` FK). |
| `RestockRequests` | `RestockRequestId` | Pass | Pass | Pass | Supplier restock tracking per product & branch (`Status` FK → `RestockStatuses`, `DF_RestockRequests_RequestedAt`). |
| `Suppliers` | `SupplierId` | Pass | Pass | Pass | Camera gear and accessory distributors (`UQ_Suppliers_SupplierCode`, bounded lengths; Decision D1=B). |
| `ProductSuppliers` | `(ProductId, SupplierId)` | Pass | Pass | Pass | Composite PK M:N junction linking products to suppliers (`IsPreferred`, `SupplierProductCode`, `LastCost >= 0`; Note 1). |
| `RetentionActionReasons` | `(ActionId, ReasonId)` | Pass | Pass | Pass | Composite PK M:N junction normalizing `RetentionActions.RiskReasons` into atomic rows (backfilled 213/213 Tenant B, 90/90 Tenant C; Note 1). |
| `EmailTemplateCategories` | `(TemplateId, CategoryId)` | Pass | Pass | Pass | Composite PK M:N junction linking email templates to the product categories they promote (Note 1 & Note 6). |
| `RiskReasons` | `ReasonId` | Pass | Pass | Pass | Canonical lookup of risk-reason codes (`OVERDUE_CYCLE`, `LOST_CYCLE`, `OPEN_COMPLAINT_PAST_LIMIT`, `LOW_RECENT_RATING`, `RULE_CUSTOM`). |
| `ConversationKinds`, `NotificationKinds`, `EmailBlockTypes` | `*Id` | Pass | Pass | Pass | Smallint/tinyint lookup tables seeded by B1/B2 migrations. |
| `RestockStatuses` | `Code` | Pass | Pass | Pass | Code-keyed lookup (`On order`, `Received`, `Cancelled`) enforcing `RestockRequests.Status` (P5). |

### Tenant Database — Dynamic Retention Rules, Promotion Evidence & Holdouts (6 Tables — P6 & P7)

| Table | PK | 1NF | 2NF | 3NF | Notes |
|---|---|---|---|---|---|
| `RetentionRules` | `RuleId` | Pass | Pass | Pass | Store-configurable retention rules (`UQ_RetentionRules_Name`, `Priority`, `TargetSegment`, `ReasonKind`, `IsSystemDefault`; Note 2). |
| `RetentionRuleConditions` | `ConditionId` | Pass | Pass | Pass | Atomic rule predicates (`RuleId` FK `CASCADE`, `LogicalGroup`, `Metric`, `Operator`, `ThresholdValue` / `CompareToSetting`; Note 2). |
| `RetentionRuleAudits` | `AuditId` | Pass | Pass | Pass | Immutable audit trail of every rule create/update/reorder/toggle (`BeforeJson`/`AfterJson` snapshots, `ChangedByUserId` FK; Note 2). |
| `RetentionActionEvidence` | `EvidenceId` | Pass | Pass | Pass | Immutable evidence rows written once when a retention action is created (metric, observed value, threshold, `RuleId` FK, source table/id; Note 6). |
| `EmailSendEvidence` | `SendId` | Pass | Pass | Pass | Immutable 1:1 send-time snapshot (`PK,FK` → `EmailSends.SendId`) recording template selection reason, `ValueBand`, and RA 10173 eligibility gates (Note 6). |
| `PromotionHoldouts` | `HoldoutId` | Pass | Pass | Pass | Randomized holdout control records (`CustomerId` FK, `ActionId` FK, `TemplateId` FK, `ConvertedSaleId` FK) for causal promotion lift measurement (Decision D3=A, Note 6). |

### Tenant Database — Code-Keyed Lookup Tables (12 Original + `RestockStatuses` = 13 Tables)

`CategoryKinds`, `ComplaintPriorities`, `ComplaintStatuses`, `CustomFieldTypes`, `EmailSendStatuses`, `GmailConnectionStatuses`, `InquiryChannels`, `InquiryStatuses`, `InsightSources`, `PaymentMethods`, `RestockStatuses`, `RetentionStatuses`, `WaitlistStatuses` — each has a natural code primary key (`Code`), `DisplayName`, and `SortOrder`. Every non-key column depends solely on the code PK: **1NF, 2NF, and 3NF satisfied**.

### Junction Candidate Decisions (P5)
- **Added:** `RetentionActionReasons` (`ActionId`, `ReasonId`), `EmailTemplateCategories` (`TemplateId`, `CategoryId`), `ProductSuppliers` (`ProductId`, `SupplierId` per Decision D1=B). All existing junctions retained: `AspNetUserRoles`, `ConversationMembers`, `MessageMentions`, `CustomerFieldValues`, and associative `Purchases`.
- **Rejected:** `UserBranches` (Decision D2=A: each store staff member/manager is assigned to exactly one branch via `Users.BranchId` FK, keeping JWT claims, branch-scoping 403 guards, and `Check-Branches` simple and unambiguous).

---

## 3. Deliberate Denormalizations & Design Trade-Offs (Defense Lines)

| Item | Classification | Why It Is Kept (Oral Defense Line) |
|---|---|---|
| **`Purchases.ItemName`** | Point-in-time snapshot | Products can be renamed later or sold as ad-hoc services (`ProductId IS NULL`). Storing the item name at the moment of sale preserves historical receipt integrity, just like an invoice line description. |
| **`Purchases.CategoryId`** alongside `Products.CategoryId` | Point-in-time snapshot + non-catalog support | Service/custom lines may have `ProductId = NULL`, and catalog items can be recategorized later. Keeping `CategoryId` on `Purchases` ensures historical BI category graphs never retroactively change. |
| **`RetentionActions.RiskReasons` (dual-write)** | Backward-compatible snapshot | Normalized into `RetentionActionReasons` (`PK(ActionId, ReasonId)`) in P5 (Note 1). The text column stays populated in dual-write (Decision D6=A) so existing WinForms clients and `Compare-Get` remain 100% compatible without a breaking contract drop. |
| **`EmailSends.ToAddress`, `IntendedAddress`, `Subject`, `Body`** | Immutable communication log | Customers can update their email address and admins can edit templates later. Storing the exact recipient and content sent preserves an accurate consent and communication audit trail. |
| **`RetentionActionEvidence` & `EmailSendEvidence` snapshots** | Immutable audit snapshot (P7) | Rules, settings, consent flags, and customer LTV change over time. Freezing observed metrics, eligibility checks, and template reasons at action/send time ensures past marketing decisions remain auditable and unalterable (Note 6). |
| **`CustomerFieldValues` (EAV)** | Controlled EAV extension | Explicitly required by UC-11 so store admins can define up to 10 custom customer fields at runtime with zero `ALTER TABLE`. Fixed choice lists were normalized to `CustomFieldOptions` (1NF), while dynamic values stay in `CustomerFieldValues` with `UQ (CustomerId, FieldId)`. |
| **Lifetime value & risk segment (NOT stored)** | Derived attributes → SQL Views | Lifetime value (`SUM(Amount) WHERE IsVoided = 0`) and risk segments are computed dynamically in `vw_CustomerRisk` and repository aggregates, never stored on `Customers`, so voids and new purchases can never leave stale totals. |
| **`vw_ItemAvailability` (NOT stored)** | Derived status → SQL View | Stock status (`In stock` / `Low stock` / `Out of stock` / `Service`) and `WaitingCount` are computed live from `Inventories`, `Inquiries`, and `TenantSettings.LowStockThreshold`, so changing the threshold immediately updates availability everywhere. |
| **Tenant `Users` mirroring `MasterCrm.AspNetUsers`** | Bounded cross-DB projection | Required by multi-tenant database isolation (LF-R7): tenant SQL logins cannot query `MasterCrm` (`Msg 916`). Maintaining a synchronized `Users` table in each tenant DB restores full intra-database FK integrity (D2) without breaking isolation. |
| **`Products.UnitPrice` (kept, D8)** | Catalog reference price | Kept as an optional suggested counter price while `Purchases.Amount` records the actual negotiated line total on each receipt. |
| **Scoped Suppliers (CRM boundary)** | Lightweight sourcing link (D1=B) | `Suppliers` + `ProductSuppliers` were added in P5 so SSMS shows product-supplier M:N relationships and restock sourcing, while keeping full ERP purchase orders, ledgers, and tax tables outside CRM scope. |
