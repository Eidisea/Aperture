-- Tenant B: the rows database\cleanup\Cleanup_TenantB_Phase4Harness.sql deletes (revision task 4.5, r1beh full run, 2026-12-06).
-- Restore: run this file against TenantB_Aperture. The parts run in order, parents first.
-- Backup of dbo.Customers (TenantB_Aperture) WHERE CustomerId = 226, 2026-12-06 22:33: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[Customers] ON;
INSERT dbo.[Customers] ([CustomerId], [CustomerCode], [CustomerName], [ContactNumber], [EmailAddress], [Address], [IsActive], [CreatedAt], [BranchId], [ClientRowId], [IsSynced], [SyncedAt]) VALUES (226, N'CUST215', N'R1 Offline Test 223159', N'09175122794', NULL, NULL, 1, N'2026-12-06T22:32:05.2610000', 1, N'9559BAA2-DF4D-49E3-AF21-8775A67C4171', 1, N'2026-12-06T22:32:54.4030930');
SET IDENTITY_INSERT dbo.[Customers] OFF;
COMMIT TRANSACTION;
-- Backup of dbo.CustomerFieldValues (TenantB_Aperture) WHERE CustomerId = 226, 2026-12-06 22:33: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT dbo.[CustomerFieldValues] ([CustomerId], [FieldId], [Value], [ClientRowId], [IsSynced], [SyncedAt]) VALUES (226, 1, N'Canon', NULL, 1, N'2026-12-06T22:32:54.4030930');
COMMIT TRANSACTION;
-- Backup of dbo.Inquiries (TenantB_Aperture) WHERE InquiryId = 242, 2026-12-06 22:33: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[Inquiries] ON;
INSERT dbo.[Inquiries] ([InquiryId], [BranchId], [CustomerId], [CategoryId], [ProductId], [Subject], [Channel], [Status], [CreatedAt], [CreatedBy], [CreatedByName], [WaitlistStatus], [WaitlistUpdatedAt], [ClientRowId], [IsSynced], [SyncedAt]) VALUES (242, 1, 226, NULL, NULL, N'R1 offline test: does the 50mm come with a hood?', N'Walk-in', N'Open', N'2026-12-06T22:32:11.1020000', N'ceb572d4-387d-420c-b414-58fbca95c14f', N'Paolo Lim', NULL, NULL, N'B45A25BA-09F1-4DA0-868F-810AD5489C6C', 1, N'2026-12-06T22:33:01.1608547');
SET IDENTITY_INSERT dbo.[Inquiries] OFF;
COMMIT TRANSACTION;
-- Backup of dbo.StatusChanges (TenantB_Aperture) WHERE RecordKind = N'Inquiry' AND RecordId = 242, 2026-12-06 22:34: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[StatusChanges] ON;
INSERT dbo.[StatusChanges] ([StatusChangeId], [RecordKind], [RecordId], [FromStatus], [ToStatus], [Notes], [ChangedAt], [ChangedBy], [ChangedByName], [ClientRowId], [IsSynced], [SyncedAt]) VALUES (4, N'Inquiry', 242, NULL, N'Open', NULL, N'2026-12-06T22:32:11.1020000', N'ceb572d4-387d-420c-b414-58fbca95c14f', N'Paolo Lim', NULL, 1, N'2026-12-06T22:33:01.1608547');
SET IDENTITY_INSERT dbo.[StatusChanges] OFF;
COMMIT TRANSACTION;
-- Backup of dbo.Purchases (TenantB_Aperture) WHERE PurchaseId = 1644, 2026-12-06 22:34: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[Purchases] ON;
INSERT dbo.[Purchases] ([PurchaseId], [BranchId], [CustomerId], [ReceiptNo], [ProductId], [ItemName], [CategoryId], [Quantity], [Amount], [PaymentMethod], [PurchaseDate], [IsVoided], [VoidReason], [VoidedAt], [VoidedBy], [CreatedAt], [CreatedBy], [CreatedByName], [ClientRowId], [IsSynced], [SyncedAt]) VALUES (1644, 1, 226, N'S-2026-0001', 38, N'General camera service', 7, 1, 1500.0, N'Cash', N'2026-12-06', 0, NULL, NULL, NULL, N'2026-12-06T22:32:17.0870000', N'ceb572d4-387d-420c-b414-58fbca95c14f', N'Paolo Lim', N'EEE3278A-EBE0-4FE3-8008-92F320E7F190', 1, N'2026-12-06T22:33:03.4517933');
SET IDENTITY_INSERT dbo.[Purchases] OFF;
COMMIT TRANSACTION;
