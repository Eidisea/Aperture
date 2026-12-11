-- Backup of dbo.RetentionActionTypes (TenantC_Aperture) WHERE 1=1, 2026-12-11 10:36: 7 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[RetentionActionTypes] ON;
INSERT dbo.[RetentionActionTypes] ([ActionTypeId], [Name], [SortOrder], [IsActive], [Code]) VALUES (1, N'Maintenance voucher', 1, 1, NULL);
INSERT dbo.[RetentionActionTypes] ([ActionTypeId], [Name], [SortOrder], [IsActive], [Code]) VALUES (2, N'Sensor cleaning reminder', 2, 1, NULL);
INSERT dbo.[RetentionActionTypes] ([ActionTypeId], [Name], [SortOrder], [IsActive], [Code]) VALUES (3, N'Personal offer', 3, 1, NULL);
INSERT dbo.[RetentionActionTypes] ([ActionTypeId], [Name], [SortOrder], [IsActive], [Code]) VALUES (4, N'Follow-up call', 4, 1, NULL);
INSERT dbo.[RetentionActionTypes] ([ActionTypeId], [Name], [SortOrder], [IsActive], [Code]) VALUES (5, N'Priority service', 5, 1, NULL);
INSERT dbo.[RetentionActionTypes] ([ActionTypeId], [Name], [SortOrder], [IsActive], [Code]) VALUES (6, N'Loyalty discount', 6, 1, NULL);
INSERT dbo.[RetentionActionTypes] ([ActionTypeId], [Name], [SortOrder], [IsActive], [Code]) VALUES (7, N'Email offer', 7, 1, N'EMAIL_OFFER');
SET IDENTITY_INSERT dbo.[RetentionActionTypes] OFF;
COMMIT TRANSACTION;
