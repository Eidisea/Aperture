-- Backup of master dbo.Devices before the RemoveDevices migration (Lab 2 Phase 9). Restore: recreate the table, then run this.
SET IDENTITY_INSERT dbo.Devices ON;
INSERT dbo.Devices ([DeviceId], [CompanyId], [DeviceCode], [DeviceName], [IsActive], [CreatedAt]) VALUES (1, 1, N'DEV001', N'Main PC', 1, N'2026-09-03T09:50:00');
SET IDENTITY_INSERT dbo.Devices OFF;
