SET NOCOUNT ON;
PRINT '== 1. The three columns on each of the 9 tables (IsSyncedColumns)';
SELECT c.TABLE_NAME AS [Table], c.COLUMN_NAME AS [Column], c.DATA_TYPE AS [Type], c.IS_NULLABLE AS [Null], ISNULL(c.COLUMN_DEFAULT, '') AS [Default]
FROM INFORMATION_SCHEMA.COLUMNS c
WHERE c.COLUMN_NAME IN ('IsSynced', 'SyncedAt', 'ClientRowId')
ORDER BY c.TABLE_NAME, c.ORDINAL_POSITION;
SELECT t.name AS [Table], i.name AS [Index], i.is_unique AS [Unique], i.filter_definition AS [Filter]
FROM sys.indexes i JOIN sys.tables t ON t.object_id = i.object_id WHERE i.name LIKE 'UX[_]%[_]ClientRowId' ORDER BY t.name;
PRINT '== 2. Existing rows: IsSynced = 1, SyncedAt NULL (saved online)';
SELECT 'Customers' AS [Table], COUNT(*) AS [Rows], SUM(CASE WHEN IsSynced = 1 THEN 1 ELSE 0 END) AS [IsSynced1], SUM(CASE WHEN SyncedAt IS NOT NULL THEN 1 ELSE 0 END) AS [ArrivedBySync] FROM dbo.Customers
UNION ALL SELECT 'Purchases', COUNT(*), SUM(CASE WHEN IsSynced = 1 THEN 1 ELSE 0 END), SUM(CASE WHEN SyncedAt IS NOT NULL THEN 1 ELSE 0 END) FROM dbo.Purchases
UNION ALL SELECT 'Inquiries', COUNT(*), SUM(CASE WHEN IsSynced = 1 THEN 1 ELSE 0 END), SUM(CASE WHEN SyncedAt IS NOT NULL THEN 1 ELSE 0 END) FROM dbo.Inquiries
UNION ALL SELECT 'CustomerFieldValues', COUNT(*), SUM(CASE WHEN IsSynced = 1 THEN 1 ELSE 0 END), SUM(CASE WHEN SyncedAt IS NOT NULL THEN 1 ELSE 0 END) FROM dbo.CustomerFieldValues
UNION ALL SELECT 'StatusChanges', COUNT(*), SUM(CASE WHEN IsSynced = 1 THEN 1 ELSE 0 END), SUM(CASE WHEN SyncedAt IS NOT NULL THEN 1 ELSE 0 END) FROM dbo.StatusChanges;
PRINT '== 3. The rows that arrived through sync';
SELECT 'Customer' AS [Kind], CustomerId AS [Id], CustomerName AS [What], IsSynced, CONVERT(varchar(19), SyncedAt, 120) AS SyncedAt, ClientRowId, CONVERT(varchar(19), CreatedAt, 120) AS CreatedAt
FROM dbo.Customers WHERE SyncedAt IS NOT NULL
UNION ALL SELECT 'CustomerFieldValue', v.CustomerId, f.Label + ' = ' + v.Value, v.IsSynced, CONVERT(varchar(19), v.SyncedAt, 120), v.ClientRowId, NULL
FROM dbo.CustomerFieldValues v JOIN dbo.CustomFields f ON f.FieldId = v.FieldId WHERE v.SyncedAt IS NOT NULL
UNION ALL SELECT 'Inquiry', InquiryId, Subject, IsSynced, CONVERT(varchar(19), SyncedAt, 120), ClientRowId, CONVERT(varchar(19), CreatedAt, 120)
FROM dbo.Inquiries WHERE SyncedAt IS NOT NULL
UNION ALL SELECT 'StatusChange', RecordId, RecordKind + ' -> ' + ToStatus, IsSynced, CONVERT(varchar(19), SyncedAt, 120), ClientRowId, CONVERT(varchar(19), ChangedAt, 120)
FROM dbo.StatusChanges WHERE SyncedAt IS NOT NULL
UNION ALL SELECT 'Purchase', PurchaseId, ReceiptNo + ' · ' + ItemName, IsSynced, CONVERT(varchar(19), SyncedAt, 120), ClientRowId, CONVERT(varchar(19), CreatedAt, 120)
FROM dbo.Purchases WHERE SyncedAt IS NOT NULL;
PRINT '== 4. No duplicates: rows per ClientRowId of the test (each must be 1), and test-named contacts';
SELECT 'contact 50df7dd9' AS [Item], (SELECT COUNT(*) FROM dbo.Customers WHERE ClientRowId = '50df7dd9-1c8c-4461-b7a9-0f7bf176d030') AS [Rows]
UNION ALL SELECT 'inquiry 083997b3', (SELECT COUNT(*) FROM dbo.Inquiries WHERE ClientRowId = '083997b3-819d-49ee-bc97-dea5456554ac')
UNION ALL SELECT 'sale dbf8dd58 (first line)', (SELECT COUNT(*) FROM dbo.Purchases WHERE ClientRowId = 'dbf8dd58-9407-4d39-bda5-f95637d8fdf1')
UNION ALL SELECT 'receipts S-2026-0001 (lines)', (SELECT COUNT(*) FROM dbo.Purchases WHERE ReceiptNo = 'S-2026-0001')
UNION ALL SELECT 'contacts named R1 Offline Test%', (SELECT COUNT(*) FROM dbo.Customers WHERE CustomerName LIKE 'R1 Offline Test%')
UNION ALL SELECT 'inquiries R1 offline test%', (SELECT COUNT(*) FROM dbo.Inquiries WHERE Subject LIKE 'R1 offline test%');
PRINT '== 5. The oversell: nothing in the cloud, stock unchanged';
SELECT (SELECT COUNT(*) FROM dbo.Purchases WHERE ClientRowId = '00db99a3-a531-4819-be9e-0210c69e2897') AS [OversellRows],
       (SELECT COUNT(*) FROM dbo.Purchases WHERE CustomerId = (SELECT CustomerId FROM dbo.Customers WHERE CustomerName = 'Abby Mercado') AND CAST(CreatedAt AS date) = CAST(GETDATE() AS date)) AS [AbbySalesToday],
       (SELECT QuantityOnHand FROM dbo.Inventories WHERE ProductId = 6 AND BranchId = 1) AS [NikonZ6IIIOnHand];
