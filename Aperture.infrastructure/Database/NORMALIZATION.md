# Aperture CRM — Normalization & Design Justification (`NORMALIZATION.md`)

This document verifies **First Normal Form (1NF)**, **Second Normal Form (2NF)**, and **Third Normal Form (3NF)** across every table in `MasterCrm` and the tenant databases after Phase R7 (`mvcdb-r7`), and records every intentional denormalization or design trade-off with its defense rationale.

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
| `CustomerFieldValues` | `ValueId` | Pass | Pass | Pass | `UQ (CustomerId, FieldId)`; intentional EAV extension for UC-11 (see §3). |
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
| `RetentionActions` | `ActionId` | Pass | Pass | Pass | BI-justified retention actions (`Status` & `InsightSource` FKs, `AssignedToUserId`/`CreatedByUserId`/`OutcomeByUserId` FKs, `RiskReasons` point-in-time snapshot — see §3). |
| `EmailTemplates` | `TemplateId` | Pass | Pass | Pass | Reusable promotional/retention email templates. |
| `EmailSends` | `SendId` | Pass | Pass | Pass | Audit log of sent emails (`Status` FK to `EmailSendStatuses`, `SentByUserId` FK to `Users`; `ToEmail`/`Subject`/`BodyPreview` are immutable sent-message snapshots). |
| `GmailConnections` | `ConnectionId` | Pass | Pass | Pass | Single-row (`CK_GmailConnections_SingleRow`) OAuth state (`Status` FK, `ConnectedByUserId` FK). |
| `TenantSettings` | `SettingsId` | Pass | Pass | Pass | Single-row (`CK_TenantSettings_SingleRow`) relative-recency & email-throttling thresholds with 7 range `CHECK` constraints. |

### Tenant Database — Code-Keyed Lookup Tables (12 Tables — D3)

`CategoryKinds`, `ComplaintPriorities`, `ComplaintStatuses`, `CustomFieldTypes`, `EmailSendStatuses`, `GmailConnectionStatuses`, `InquiryChannels`, `InquiryStatuses`, `InsightSources`, `PaymentMethods`, `RetentionStatuses`, `WaitlistStatuses` — each has a natural code primary key (`*Code`), `DisplayName`, and `SortOrder`. Every non-key column depends solely on the code PK: **1NF, 2NF, and 3NF satisfied**.

---

## 3. Deliberate Denormalizations & Design Trade-Offs (Defense Lines)

| Item | Classification | Why It Is Kept (Oral Defense Line) |
|---|---|---|
| **`Purchases.ItemName`** | Point-in-time snapshot | Products can be renamed later or sold as ad-hoc services (`ProductId IS NULL`). Storing the item name at the moment of sale preserves historical receipt integrity, just like an invoice line description. |
| **`Purchases.CategoryId`** alongside `Products.CategoryId` | Point-in-time snapshot + non-catalog support | Service/custom lines may have `ProductId = NULL`, and catalog items can be recategorized later. Keeping `CategoryId` on `Purchases` ensures historical BI category graphs never retroactively change. |
| **`RetentionActions.RiskReasons`** | Point-in-time audit snapshot | A customer's risk status changes as soon as they buy again or their complaint resolves. Copying the human-readable risk reasons when the action is created preserves *why* the manager acted on that day (L2-R4). |
| **`EmailSends.ToAddress`, `IntendedAddress`, `Subject`, `BodyPreview`** | Immutable communication log | Customers can update their email address and admins can edit templates later. Storing the exact recipient and content sent preserves an accurate consent and communication audit trail. |
| **`CustomerFieldValues` (EAV)** | Controlled EAV extension | Explicitly required by UC-11 so store admins can define up to 10 custom customer fields at runtime with zero `ALTER TABLE`. Fixed choice lists were normalized to `CustomFieldOptions` (1NF), while dynamic values stay in `CustomerFieldValues` with `UQ (CustomerId, FieldId)`. |
| **Lifetime value & risk segment (NOT stored)** | Derived attributes → SQL Views | Lifetime value (`SUM(Amount) WHERE IsVoided = 0`) and risk segments are computed dynamically in `vw_CustomerRisk` and repository aggregates, never stored on `Customers`, so voids and new purchases can never leave stale totals. |
| **`vw_ItemAvailability` (NOT stored)** | Derived status → SQL View | Stock status (`In stock` / `Low stock` / `Out of stock` / `Service`) and `WaitingCount` are computed live from `Inventories`, `Inquiries`, and `TenantSettings.LowStockThreshold`, so changing the threshold immediately updates availability everywhere. |
| **Tenant `Users` mirroring `MasterCrm.AspNetUsers`** | Bounded cross-DB projection | Required by multi-tenant database isolation (LF-R7): tenant SQL logins cannot query `MasterCrm` (`Msg 916`). Maintaining a synchronized `Users` table in each tenant DB restores full intra-database FK integrity (D2) without breaking isolation. |
| **`Products.UnitPrice` (kept, D8)** | Catalog reference price | Kept as an optional suggested counter price while `Purchases.Amount` records the actual negotiated line total on each receipt. |
| **No ERP tables** | Domain boundary (CRM track) | `Suppliers` was removed in an earlier migration, and there are no PO, invoice, ledger, or tax tables — `Receipts`/`Purchases` exist strictly for counter CRM history and BI analytics. |
