-- Backup of dbo.Feedback (TenantB_Aperture) WHERE Comment LIKE N'%jhsagdiljas%', 2026-12-11 13:00: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.[Feedback] ON;
INSERT dbo.[Feedback] ([FeedbackId], [BranchId], [CustomerId], [Rating], [Comment], [CreatedAt], [CreatedBy], [CreatedByName], [ClientRowId], [IsSynced], [SyncedAt]) VALUES (241, 1, 106, 5, N'jhsagdiljas', N'2026-12-02T14:49:10.9701428', N'ceb572d4-387d-420c-b414-58fbca95c14f', N'Paolo Lim', NULL, 1, NULL);
SET IDENTITY_INSERT dbo.[Feedback] OFF;
COMMIT TRANSACTION;
