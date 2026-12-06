SET NOCOUNT ON;
-- audit (read-only): table list, ERP-like columns, custom fields, email domains (no addresses printed)
SELECT DB_NAME() AS db, COUNT(*) AS table_count FROM sys.tables;
SELECT STRING_AGG(name, ', ') WITHIN GROUP (ORDER BY name) AS tables FROM sys.tables;
SELECT t.name AS tbl, c.name AS col FROM sys.columns c JOIN sys.tables t ON t.object_id = c.object_id
 WHERE c.name IN ('UnitPrice', 'ReorderLevel', 'Cost', 'CostPrice', 'SupplierId') ORDER BY t.name, c.name;
SELECT (SELECT COUNT(*) FROM dbo.Suppliers) AS supplier_rows;
SELECT FieldId, Label, IsRequired, IsActive FROM dbo.CustomFields ORDER BY FieldId;
SELECT COUNT(*) AS customers,
       SUM(CASE WHEN EmailAddress LIKE '%_@_%._%' THEN 1 ELSE 0 END) AS with_email
  FROM dbo.Customers;
SELECT LOWER(SUBSTRING(EmailAddress, CHARINDEX('@', EmailAddress) + 1, 200)) AS email_domain, COUNT(*) AS customers
  FROM dbo.Customers WHERE EmailAddress LIKE '%_@_%._%'
 GROUP BY LOWER(SUBSTRING(EmailAddress, CHARINDEX('@', EmailAddress) + 1, 200))
 ORDER BY COUNT(*) DESC;
