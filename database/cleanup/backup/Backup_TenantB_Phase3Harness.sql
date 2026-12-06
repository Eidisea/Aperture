-- Tenant B: the rows database\cleanup\Cleanup_TenantB_Phase3Harness.sql deletes (revision phase 3, r1beh full run, 2026-12-06).
-- Restore: run this file against TenantB_Aperture. The parts run in order, parents first.
-- Backup of dbo.Customers (TenantB_Aperture) WHERE CustomerId = 225, 2026-12-06 18:16: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[Customers] ON;
INSERT dbo.[Customers] ([CustomerId], [CustomerCode], [CustomerName], [ContactNumber], [EmailAddress], [Address], [IsActive], [CreatedAt], [BranchId], [ClientRowId], [IsSynced], [SyncedAt]) VALUES (225, N'CUST215', N'R1 Offline Test 181507', N'09177899676', NULL, NULL, 1, N'2026-12-06T18:15:13.2060000', 1, N'3B696F93-5BB3-41B1-9B86-D64BDF1C4BF8', 1, N'2026-12-06T18:15:53.2873289');
SET IDENTITY_INSERT dbo.[Customers] OFF;
COMMIT TRANSACTION;

-- Backup of dbo.CustomerFieldValues (TenantB_Aperture) WHERE CustomerId = 225, 2026-12-06 18:17: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT dbo.[CustomerFieldValues] ([CustomerId], [FieldId], [Value], [ClientRowId], [IsSynced], [SyncedAt]) VALUES (225, 1, N'Canon', NULL, 1, N'2026-12-06T18:15:53.2873289');
COMMIT TRANSACTION;

-- Backup of dbo.Inquiries (TenantB_Aperture) WHERE InquiryId = 241, 2026-12-06 18:17: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[Inquiries] ON;
INSERT dbo.[Inquiries] ([InquiryId], [BranchId], [CustomerId], [CategoryId], [ProductId], [Subject], [Channel], [Status], [CreatedAt], [CreatedBy], [CreatedByName], [WaitlistStatus], [WaitlistUpdatedAt], [ClientRowId], [IsSynced], [SyncedAt]) VALUES (241, 1, 225, NULL, NULL, N'R1 offline test: does the 50mm come with a hood?', N'Walk-in', N'Open', N'2026-12-06T18:15:23.1380000', N'ceb572d4-387d-420c-b414-58fbca95c14f', N'Paolo Lim', NULL, NULL, N'AE7C20CE-127F-4A07-808A-937AB64FCD94', 1, N'2026-12-06T18:16:01.8892077');
SET IDENTITY_INSERT dbo.[Inquiries] OFF;
COMMIT TRANSACTION;

-- Backup of dbo.StatusChanges (TenantB_Aperture) WHERE RecordKind = N'Inquiry' AND RecordId = 241, 2026-12-06 18:17: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[StatusChanges] ON;
INSERT dbo.[StatusChanges] ([StatusChangeId], [RecordKind], [RecordId], [FromStatus], [ToStatus], [Notes], [ChangedAt], [ChangedBy], [ChangedByName], [ClientRowId], [IsSynced], [SyncedAt]) VALUES (3, N'Inquiry', 241, NULL, N'Open', NULL, N'2026-12-06T18:15:23.1380000', N'ceb572d4-387d-420c-b414-58fbca95c14f', N'Paolo Lim', NULL, 1, N'2026-12-06T18:16:01.8892077');
SET IDENTITY_INSERT dbo.[StatusChanges] OFF;
COMMIT TRANSACTION;

-- Backup of dbo.Purchases (TenantB_Aperture) WHERE PurchaseId = 1631, 2026-12-06 18:17: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[Purchases] ON;
INSERT dbo.[Purchases] ([PurchaseId], [BranchId], [CustomerId], [ReceiptNo], [ProductId], [ItemName], [CategoryId], [Quantity], [Amount], [PaymentMethod], [PurchaseDate], [IsVoided], [VoidReason], [VoidedAt], [VoidedBy], [CreatedAt], [CreatedBy], [CreatedByName], [ClientRowId], [IsSynced], [SyncedAt]) VALUES (1631, 1, 225, N'S-2026-0001', 38, N'General camera service', 7, 1, 1500.0, N'Cash', N'2026-12-06', 0, NULL, NULL, NULL, N'2026-12-06T18:15:28.9240000', N'ceb572d4-387d-420c-b414-58fbca95c14f', N'Paolo Lim', N'58AD33A2-9A12-469D-A9AC-424DCBB6977F', 1, N'2026-12-06T18:16:05.5673495');
SET IDENTITY_INSERT dbo.[Purchases] OFF;
COMMIT TRANSACTION;
