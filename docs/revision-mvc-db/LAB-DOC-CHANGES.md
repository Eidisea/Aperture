# Paste-Ready Wording Updates for `01 Documentation\LAB-REQUIREMENTS.md` (D12)

> **Note:** Per project rules, `01 Documentation\` is never edited directly by the backend revision. The snippets below are ready for you to paste into `01 Documentation\LAB-REQUIREMENTS.md` so every table, view, procedure, and architectural name matches the built **Phase R7/R8 (`mvcdb-r8`)** system 1:1.

---

## 1. Section 3.1 — First Lab Exam Requirements (Lines 86–89)

Replace the `L1-R5`, `L1-R6`, `L1-R8`, and `L1-R7` rows in the table with:

```markdown
| L1-R5 | Customer purchase history | Each purchase logged at the counter with receipt number, item, quantity, amount, payment method and date; lifetime value calculated, never stored; append-only with per-line voiding | `Receipts`, `Purchases`, `PaymentMethods` |
| L1-R6 | Locked PDF operational report | Interactions and transactions for a date range; modification disabled through PDF security settings | PDFsharp-MigraDoc report (`OperationalReport`) |
| L1-R8 | Item availability | Item list with quantity per branch; inquiries link to an item and can be *Waiting for Stock*; a stock count lists waiting customers; linked purchases reduce the quantity and voids restore it; overselling is refused | `Products`, `Inventories`, `StockCountLogs`, `vw_ItemAvailability`, `usp_RecordPurchase`, `usp_VoidPurchase`, `usp_SetStockCount`, `usp_AddToStock` |
| L1-R7 | Store-defined lists and custom fields | The Admin Client adds, renames and deactivates the store's product and service categories, complaint types and retention action types, and up to 10 custom customer fields (Text, Number, Date or Choice); the forms load them from the database | `ProductCategories`, `ComplaintTypes`, `RetentionActionTypes`, `CustomFields`, `CustomFieldOptions`, `CustomerFieldValues`, `TenantSettings` |
```

---

## 2. Section 3.2 — Build (Lines 93–97)

Replace the bullet list with:

```markdown
- Master database (`MasterCrm`): `Plans`, `CompanyStatuses`, `Companies`, `CompanyDatabases` (AES-256-GCM encrypted credentials via `SecretProtector`), ASP.NET Core Identity (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`)
- Tenant database from `Aperture.infrastructure\Database\Scripts\TenantSchema.sql` (generated from EF Core migrations), **including `BranchId` on every core table, tenant `Users`, `TenantSettings`, and code-keyed lookup tables**
- Login via `POST /auth/login` (`AuthController` → `AuthService` → `AuthRepository` + `TenantDatabaseResolver` with per-tenant SQL logins), UC-01 Manage Users, UC-02, UC-03, UC-04, UC-05 (operational report), UC-11 Configure Store Settings, UC-12 Manage Item Availability
- MVC layers: `Aperture` (WinForms views organized by use case with `*Client.cs`, `Session`, `Features`), `Aperture.api` (REST controllers, services, PDF reports), `Aperture.domain` (entities, DTO models, rules, repository interfaces), `Aperture.infrastructure` (repositories, DbContexts, migrations, tenancy)
- Seed data for Shutter Corner (`tools\Seed-TenantA.ps1`)
```

---

## 3. Section 3.3 — Technical Rules Active From This Lab (Line 103)

Replace the first row of the table with:

```markdown
| Per-tenant SQL logins | Shutter Corner connects using its dedicated SQL login (`db79618`, mapped in `MasterCrm.dbo.CompanyDatabases`) |
```

---

## 4. Section 4.1 & 4.3 — Second Lab Exam (Lines 148–149, 169)

Replace the `L2-R3`, `L2-R4` rows (lines 148–149) with:

```markdown
| L2-R3 | Reports | Locked PDF BI report: KPIs, the 6 graphs, at-risk list with reasons, actions and outcomes | PDFsharp-MigraDoc report (`BiReport`) |
| L2-R4 | Actions based on BI, documented with reason | Each action stores `RiskReasons` (copied from the data), `InsightSource` (FK to `InsightSources`), `Justification`, `AssignedToUserId` (FK to `Users`) | `RetentionActions`, `InsightSources`, `RetentionStatuses` |
```

And in Section 4.3 (line 169), update `ComplaintSlaDays` to `ComplaintTimeLimitDays`:

```markdown
| At-Risk | Overdue, **or** unresolved complaint past SLA, **or** low recent average rating | `ComplaintTimeLimitDays` (7), `RatingWindow` (3), `LowRatingThreshold` (2.5) |
```

---

## 5. Section 5.2 & 5.5 — Final Lab Exam (Lines 236–239, 268–272)

Replace rows `LF-R4` through `LF-R7` in Section 5.2 with:

```markdown
| LF-R4 | Master admin panel | Super Admin screens for tenants and subscriptions | `MasterCrm` (`Companies`, `CompanyDatabases`, `Plans`, `CompanyStatuses`) |
| LF-R5 | Master business intelligence | Tenants per plan, active vs expiring subscriptions, subscription revenue, from the master database only | `Companies`, `Plans`, `CompanyStatuses` |
| LF-R6 | Subscriptions | Plan, start, expiry, *Active / Suspended*; expired or suspended stores cannot log in or call `/tenant/*` | `Companies`, `CompanyStatuses`, `AuthController`, `TenantStatusFilter` |
| LF-R7 | Multi-tenant isolation | One database and one SQL login per tenant; credentials encrypted in master (`SecretProtector`, AES-256-GCM `v1:`); no cross-database queries | `CompanyDatabases.SqlUserId`, `SqlPasswordEnc`, `OnboardingRepository` |
```

And in Section 5.5 step 6 (lines 268–272), replace the SSMS snippet with the hosted database names (or run `tools\checks\Check-Isolation.ps1`):

```markdown
6. **Isolation proof** (automated by `tools\checks\Check-Isolation.ps1` or in SSMS, connected as Tenant A's SQL login `db79618`): (LF-R7)
   ```sql
   SELECT TOP (1) * FROM [db79622].dbo.Customers;  -- Tenant B -> Msg 916
   SELECT TOP (1) * FROM [db79602].dbo.Companies;  -- MasterCrm -> Msg 916
   ```
```

---

## 6. Section 6 — Technical Rules Traceability (Lines 280–287)

Replace the `Per-tenant SQL logins`, `BranchId day one`, and `Availability, not inventory management` rows with:

```markdown
| **Per-tenant SQL logins** | Lab 1 | `CompanyDatabases.SqlUserId`, `SqlPasswordEnc` (encrypted with AES-256-GCM via `SecretProtector`); `POST /auth/login` (`AuthController`) + `TenantDatabaseResolver` builds each tenant's connection with its own SQL login | Final Lab demo step 6 / `tools\checks\Check-Isolation.ps1` (SQL error 916 on cross-tenant and master queries) |
| **`BranchId` day one** | Lab 1 | `BranchId NOT NULL` on `Users`, `Customers`, `Inventories`, `StockCountLogs`, `Receipts`, `Inquiries`, `Complaints`, `Feedback`, `RetentionActions`; branch scope filter in every tenant repository query | Final Lab: branches added with no `ALTER TABLE` and no repository changes |
| **Availability, not inventory management** | Lab 1 | `Products`, `Inventories`, `StockCountLogs`, `vw_ItemAvailability`; UC-12 | Lab 1 demo steps 3 and 6 |
```
