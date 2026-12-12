# Phase R8 — Proposal to Archive One-Off Cleanup Scripts & Backups Outside Repository

Per Phase R8, **none of the files below have been moved or deleted yet.** All reusable seed and maintenance scripts have been moved into `Aperture.infrastructure\Database\Seed\` and `Aperture.infrastructure\Database\Maintenance\`.

The remaining files in `database\cleanup\` and `database\cleanup\backup\` are one-off historical test-cleanup scripts and table-backup dumps that do not need to live inside the source repository. Moving them to an external archive folder (for example, `C:\Users\User\Desktop\IT13 Visual Programming\99 Archive\database-cleanup-and-backups\`) keeps the repo clean while preserving all R7 rollback backups safely.

---

## 1. One-Off Cleanup & Applied Deferred Scripts (`database\cleanup\` — 12 files)

| File | Size | Why Archive |
|---|---|---|
| `database\cleanup\Cleanup_Master_OnboardingTest.sql` | 1,276 B | One-off Phase 6 onboarding test cleanup |
| `database\cleanup\Cleanup_Master_TestUsers.sql` | 2,091 B | One-off historical master test user cleanup |
| `database\cleanup\Cleanup_TenantA_Phase9Tests.sql` | 2,626 B | One-off Phase 9 test cleanup |
| `database\cleanup\Cleanup_TenantA_TestData.sql` | 6,644 B | One-off early Tenant A test data cleanup |
| `database\cleanup\Cleanup_TenantB_Phase14Bianca.sql` | 1,568 B | One-off Phase 14 test row cleanup |
| `database\cleanup\Cleanup_TenantB_Phase15Rehearsal.sql` | 2,338 B | One-off Phase 15 demo rehearsal cleanup |
| `database\cleanup\Cleanup_TenantB_Phase3Harness.sql` | 4,633 B | One-off Phase 3 harness cleanup |
| `database\cleanup\Cleanup_TenantB_Phase4Harness.sql` | 4,646 B | One-off Phase 4 harness cleanup |
| `database\cleanup\Cleanup_TenantB_R1Tests.sql` | 5,158 B | One-off R1 test cleanup |
| `database\cleanup\Cleanup_TenantB_RevisionPhase9.sql` | 2,419 B | One-off Revision Phase 9 cleanup |
| `database\cleanup\Cleanup_TenantB_TestFeedback.sql` | 562 B | One-off feedback test cleanup |
| `database\cleanup\Contract_CustomerFields_Deferred.sql` | 1,273 B | Already applied via EF migration `CustomerFieldsContract` in Phase R1b |

---

## 2. Table Backups (`database\cleanup\backup\` — 62 files)

| Group | Count | Notes |
|---|---|---|
| **R7 Contract rollback backups** (`Backup_*_R7.sql`) | 41 | **Keep safely in external archive** — required to roll back any DB prior to `mvcdb-r7` |
| **R6 Expand backups** (`Backup_MasterCrm_*_R6.sql`) | 2 | Pre-R6 snapshots of `Companies` & `CompanyDatabases` |
| **R1b Customer-fields backups** (`Backup_Tenant*_Customers_R1b.sql`) | 3 | Pre-R1b snapshots preserving dropped `Customers.Address` values |
| **Older pre-revision backups** (`Backup_Master_Devices.sql`, `Backup_Master_TestUsers.sql`, `Backup_Tenant*_Suppliers.sql`, `Backup_Tenant*_Phase*.sql`, `Backup_Tenant*_Test*.sql`, `Backup_TenantC_Branches.sql`, `Backup_TenantC_Customers.sql`, etc.) | 16 | Historical pre-revision snapshots |

---

## Decision Requested

Reply **"yes, archive"** (or specify a preferred external folder path) if you want these 12 scripts and 62 backup files moved outside the repository (and the then-empty `database\` folder removed), or **"keep"** to leave them in `database\cleanup\`.
