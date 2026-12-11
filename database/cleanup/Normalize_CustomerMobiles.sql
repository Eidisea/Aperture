/*
  Revision task 6.1 (DATA-02 / DATA-03): Normalizes stored Customers.ContactNumber values to canonical 11-digit "09XXXXXXXXX".
  Accepts spaced/dashed/parenthesized numbers and +63/63 prefixes. Idempotent: only updates rows that differ.
  ALWAYS back up affected rows with tools\export_table_backup.py first, and run tools\checks\customer-data.sql to check counts.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

WITH Norm AS (
    SELECT
        CustomerId,
        ContactNumber,
        Digits = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(ISNULL(ContactNumber, N''), N' ', N''), N'-', N''), N'(', N''), N')', N''), N'+', N''), N'.', N'')
    FROM dbo.Customers
),
Mapped AS (
    SELECT
        CustomerId,
        ContactNumber,
        Normalized = CASE
            WHEN LEN(Digits) = 11 AND LEFT(Digits, 2) = '09' AND Digits NOT LIKE '%[^0-9]%' THEN Digits
            WHEN LEN(Digits) = 12 AND LEFT(Digits, 3) = '639' AND Digits NOT LIKE '%[^0-9]%' THEN '0' + SUBSTRING(Digits, 3, 10)
            WHEN LEN(Digits) = 10 AND LEFT(Digits, 1) = '9' AND Digits NOT LIKE '%[^0-9]%' THEN '0' + Digits
            ELSE NULL
        END
    FROM Norm
)
UPDATE c
SET c.ContactNumber = m.Normalized
FROM dbo.Customers c
JOIN Mapped m ON m.CustomerId = c.CustomerId
WHERE m.Normalized IS NOT NULL
  AND c.ContactNumber <> m.Normalized;

SELECT @@ROWCOUNT AS NormalizedRows;

COMMIT TRANSACTION;
