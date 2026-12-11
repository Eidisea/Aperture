-- Backup of dbo.EmailTemplates (TenantC_Aperture) WHERE 1=1, 2026-12-11 10:37: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[EmailTemplates] ON;
INSERT dbo.[EmailTemplates] ([TemplateId], [Name], [Subject], [Body], [SortOrder], [IsActive]) VALUES (1, N'We miss you', N'{FirstName}, a little something from {StoreName}', N'Hi {FirstName},

It has been a while since your last visit. As thanks for choosing us for your {LastCategory}, here is an offer for your next one: show voucher {VoucherCode} at the counter until {ValidUntil}.

See you soon,
{StoreName}', 1, 1);
SET IDENTITY_INSERT dbo.[EmailTemplates] OFF;
COMMIT TRANSACTION;
