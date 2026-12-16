# Database Diagrams (`docs\final\ssms\`)

Per **Decision D10 = A**, these four high-resolution schema diagram PNGs were rendered directly from the live **P5–P7** SQL Server `sys.tables`, `sys.columns`, `sys.key_constraints`, and `sys.foreign_keys` catalogs (refreshed in P9 to include all P6 dynamic retention rule tables and P7 evidence/holdout tables):

- `MasterCrm.png` — **11 domain tables, 10 FKs** (`AspNetUserRoles` highlighted in amber as junction)
- `TenantA_Aperture.png` — **59 domain tables, 114 FKs** (all 7 tenant junction/associative tables highlighted in amber; all 6 P6/P7 rules & evidence tables highlighted in teal)
- `TenantB_Aperture.png` — **59 domain tables, 114 FKs** (with live Tenant B row counts, including 213 backfilled `RetentionActionReasons`, 4 seeded `RetentionRules`, and live evidence tables)
- `TenantC_Aperture.png` — **59 domain tables, 114 FKs** (with live Tenant C row counts, including 90 backfilled `RetentionActionReasons`, 4 seeded `RetentionRules`, and live evidence tables)

## Optional: 2-Minute SSMS GUI Screenshot Checklist (Literal SSMS Diagrams)
All 10 Master FKs and 114 Tenant FKs are enabled, trusted, indexed, and documented with `MS_Description` extended properties (11/11 Master, 59/59 Tenant), so SSMS Database Diagrams renders them cleanly out of the box:
1. Open **SQL Server Management Studio (SSMS 22)** and connect to the MonsterASP SQL Server for each database (`db79602`, `db79618`, `db79622`, `db79624`).
2. Expand the database → right-click **Database Diagrams** → **New Database Diagram** (click **Yes** if prompted to create `sysdiagrams`).
3. Select all domain tables (or focus on key clusters: `RetentionActions` ↔ `RetentionActionReasons` ↔ `RiskReasons`, `RetentionRules` ↔ `RetentionRuleConditions` ↔ `RetentionRuleAudits`, `RetentionActions` ↔ `RetentionActionEvidence` / `EmailSends` ↔ `EmailSendEvidence` / `PromotionHoldouts`, `EmailTemplates` ↔ `EmailTemplateCategories` ↔ `ProductCategories`, `Products` ↔ `ProductSuppliers` ↔ `Suppliers`) → click **Add**.
4. Right-click canvas → **Arrange Tables** → **Copy Diagram to Clipboard** (or save directly into `docs\final\ssms\`).
