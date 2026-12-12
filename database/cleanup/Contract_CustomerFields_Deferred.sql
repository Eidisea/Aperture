/*
  DEFERRED CONTRACT STEP ("Needs the frontend first" — DO NOT APPLY UNTIL CLAUDE'S FRONTEND REMOVES Customers.Address):
  Revision task 6.1 (DATA-02, DATA-03, FLD-04, DATA-08, PERF-15 CustomerName index):
  1. Ensure tools\checks\customer-data.sql reports 0 NullOrEmptyMobile, 0 NonNormalizableMobile, 0 DuplicateMobileGroups, 0 DuplicateCodeGroups.
  2. Ensure WinForms client no longer binds Customers.Address.
  3. Apply as an EF Core migration (CustomerFieldsContract) to Tenant C first, then A and B.

  Planned DDL:
    ALTER TABLE dbo.Customers ALTER COLUMN CustomerName nvarchar(200) NOT NULL;
    ALTER TABLE dbo.Customers ALTER COLUMN CustomerCode nvarchar(20) NOT NULL;
    ALTER TABLE dbo.Customers ALTER COLUMN ContactNumber nvarchar(11) NOT NULL;
    ALTER TABLE dbo.Customers ALTER COLUMN EmailAddress nvarchar(256) NULL;
    ALTER TABLE dbo.Customers DROP COLUMN Address;
    CREATE UNIQUE INDEX IX_Customers_ContactNumber ON dbo.Customers (ContactNumber);
    CREATE UNIQUE INDEX IX_Customers_CustomerCode ON dbo.Customers (CustomerCode);
    CREATE INDEX IX_Customers_CustomerName ON dbo.Customers (CustomerName);
*/
SELECT 'Applied as EF Core migration 20261212020059_CustomerFieldsContract on 2026-12-12 (Tenant C, Tenant A, Tenant B).' AS Notice;
