/*
  Tenant B: removes the contacts the revision's checks create (tools\checks\Check-Fld01.ps1 and tools\r1beh in fld01 mode):
  customers named "Revision test ..." created today (Philippine date), and their field values. The checks never give them sales
  or interactions; if one has any, nothing is deleted. Prints the rows before deleting them (the record of what it removed),
  then the counts. One transaction; rolls back if a count differs.
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantB_Aperture -Table -File Aperture.infrastructure\Database\Maintenance\Cleanup_TenantB_RevisionTests.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

-- the API stamps CreatedAt with the laptop's Philippine time; the server's own clock is UTC+01:00
DECLARE @Today date = CONVERT(date, SWITCHOFFSET(SYSDATETIMEOFFSET(), '+08:00'));
DECLARE @Ids TABLE (CustomerId int PRIMARY KEY);
INSERT @Ids SELECT CustomerId FROM dbo.Customers WHERE CustomerName LIKE N'Revision test %' AND CAST(CreatedAt AS date) = @Today;

IF EXISTS (SELECT 1 FROM dbo.Receipts WHERE CustomerId IN (SELECT CustomerId FROM @Ids))
   OR EXISTS (SELECT 1 FROM dbo.Inquiries WHERE CustomerId IN (SELECT CustomerId FROM @Ids))
   OR EXISTS (SELECT 1 FROM dbo.Complaints WHERE CustomerId IN (SELECT CustomerId FROM @Ids))
   OR EXISTS (SELECT 1 FROM dbo.Feedback WHERE CustomerId IN (SELECT CustomerId FROM @Ids))
   OR EXISTS (SELECT 1 FROM dbo.RetentionActions WHERE CustomerId IN (SELECT CustomerId FROM @Ids))
    THROW 50101, 'A "Revision test" contact has sales or interactions. Nothing was deleted.', 1;

PRINT 'Rows to delete:';
SELECT 'Customer' AS [Kind], CustomerId AS [Id], CustomerName + N' · ' + ISNULL(ContactNumber, N'') AS [What], CONVERT(varchar(19), CreatedAt, 120) AS [CreatedAt]
    FROM dbo.Customers WHERE CustomerId IN (SELECT CustomerId FROM @Ids)
UNION ALL SELECT 'CustomerFieldValue', CustomerId, CONVERT(nvarchar(10), FieldId) + N' = ' + ISNULL(Value, N''), NULL
    FROM dbo.CustomerFieldValues WHERE CustomerId IN (SELECT CustomerId FROM @Ids)
ORDER BY [Kind], [Id];

DECLARE @Expected int = (SELECT COUNT(*) FROM @Ids), @FieldValues int, @Customers int;
BEGIN TRANSACTION;
DELETE FROM dbo.CustomerFieldValues WHERE CustomerId IN (SELECT CustomerId FROM @Ids);
SET @FieldValues = @@ROWCOUNT;
DELETE c FROM dbo.Customers c JOIN @Ids i ON i.CustomerId = c.CustomerId;
SET @Customers = @@ROWCOUNT;
IF @Customers <> @Expected
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50100, 'The customer count differs from the list. Everything was rolled back; nothing was deleted.', 1;
END;
COMMIT TRANSACTION;
SELECT @Customers AS CustomersDeleted, @FieldValues AS FieldValuesDeleted,
       (SELECT COUNT(*) FROM dbo.Customers WHERE CustomerName LIKE N'Revision test %') AS RevisionTestLeft;
