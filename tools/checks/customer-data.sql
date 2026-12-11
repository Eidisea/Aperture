/*
  Phase 7 (Task 6.1, DATA-02 / DATA-03 / FLD-04 / DATA-08): Read-only customer data quality counts per tenant.
  Prints counts ONLY (never names, mobiles, or emails).
  Run via: powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantA_Aperture -Table -File tools\checks\customer-data.sql
*/
SET NOCOUNT ON;

WITH Norm AS (
    SELECT
        CustomerId,
        CustomerCode,
        ContactNumber,
        Address,
        Digits = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(ContactNumber, N''), N' ', N''), N'-', N''), N'(', N''), N')', N''), N'+', N''), N'.', N'')
    FROM dbo.Customers
),
Mapped AS (
    SELECT
        CustomerId,
        CustomerCode,
        ContactNumber,
        Address,
        Normalized = CASE
            WHEN LEN(Digits) = 11 AND LEFT(Digits, 2) = '09' AND Digits NOT LIKE '%[^0-9]%' THEN Digits
            WHEN LEN(Digits) = 12 AND LEFT(Digits, 3) = '639' AND Digits NOT LIKE '%[^0-9]%' THEN '0' + SUBSTRING(Digits, 3, 10)
            WHEN LEN(Digits) = 10 AND LEFT(Digits, 1) = '9' AND Digits NOT LIKE '%[^0-9]%' THEN '0' + Digits
            ELSE NULL
        END
    FROM Norm
)
SELECT
    COUNT(*) AS TotalCustomers,
    SUM(CASE WHEN ContactNumber IS NULL OR LTRIM(RTRIM(ContactNumber)) = N'' THEN 1 ELSE 0 END) AS NullOrEmptyMobile,
    SUM(CASE WHEN ContactNumber IS NOT NULL AND LTRIM(RTRIM(ContactNumber)) <> N'' AND Normalized IS NULL THEN 1 ELSE 0 END) AS NonNormalizableMobile,
    SUM(CASE WHEN Normalized IS NOT NULL AND ContactNumber <> Normalized THEN 1 ELSE 0 END) AS NeedsNormalization,
    SUM(CASE WHEN Address IS NOT NULL AND LTRIM(RTRIM(Address)) <> N'' THEN 1 ELSE 0 END) AS RowsWithAddress,
    (SELECT COUNT(*) FROM (SELECT Normalized FROM Mapped WHERE Normalized IS NOT NULL GROUP BY Normalized HAVING COUNT(*) > 1) d) AS DuplicateMobileGroups,
    (SELECT COUNT(*) FROM (SELECT CustomerCode FROM dbo.Customers GROUP BY CustomerCode HAVING COUNT(*) > 1) c) AS DuplicateCodeGroups
FROM Mapped;
