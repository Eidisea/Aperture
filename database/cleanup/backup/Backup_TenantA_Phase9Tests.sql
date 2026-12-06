-- Backup of the Phase 9 test records (tenant A) before Cleanup_TenantA_Phase9Tests.sql. Restore: run against tenant A.
SET NOCOUNT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.Customers ON;
INSERT dbo.Customers ([CustomerId], [CustomerCode], [CustomerName], [ContactNumber], [EmailAddress], [Address], [IsActive], [CreatedAt], [BranchId]) VALUES (69, N'CUST046', N'P9 Short Form Test 095114', N'0917 9095111', NULL, NULL, 0, N'2026-11-23T09:51:16.3417438', 1);
INSERT dbo.Customers ([CustomerId], [CustomerCode], [CustomerName], [ContactNumber], [EmailAddress], [Address], [IsActive], [CreatedAt], [BranchId]) VALUES (70, N'CUST047', N'P9 Short Form Test 095205', N'0917 9095201', NULL, NULL, 0, N'2026-11-23T09:52:07.4141392', 1);
INSERT dbo.Customers ([CustomerId], [CustomerCode], [CustomerName], [ContactNumber], [EmailAddress], [Address], [IsActive], [CreatedAt], [BranchId]) VALUES (71, N'CUST048', N'P9 Short Form Test 095818', N'0917 9095811', NULL, NULL, 0, N'2026-11-23T09:58:24.9392274', 1);
SET IDENTITY_INSERT dbo.Customers OFF;
SET IDENTITY_INSERT dbo.CustomFields ON;
INSERT dbo.CustomFields ([FieldId], [Label], [FieldType], [Choices], [SortOrder], [IsActive], [IsRequired]) VALUES (9, N'Camera system (P9 test 095048)', N'Choice', N'Canon|Nikon|Sony|Fujifilm|Other', 1, 0, 0);
INSERT dbo.CustomFields ([FieldId], [Label], [FieldType], [Choices], [SortOrder], [IsActive], [IsRequired]) VALUES (10, N'Camera system (P9 test 095114)', N'Choice', N'Canon|Nikon|Sony|Fujifilm|Other', 1, 0, 0);
INSERT dbo.CustomFields ([FieldId], [Label], [FieldType], [Choices], [SortOrder], [IsActive], [IsRequired]) VALUES (11, N'Camera system (P9 test 095205)', N'Choice', N'Canon|Nikon|Sony|Fujifilm|Other', 1, 0, 0);
INSERT dbo.CustomFields ([FieldId], [Label], [FieldType], [Choices], [SortOrder], [IsActive], [IsRequired]) VALUES (12, N'Camera system (P9 test 095818)', N'Choice', N'Canon|Nikon|Sony|Fujifilm|Other', 1, 0, 0);
SET IDENTITY_INSERT dbo.CustomFields OFF;
INSERT dbo.CustomerFieldValues ([CustomerId], [FieldId], [Value]) VALUES (69, 10, N'Sony');
INSERT dbo.CustomerFieldValues ([CustomerId], [FieldId], [Value]) VALUES (70, 11, N'Sony');
INSERT dbo.CustomerFieldValues ([CustomerId], [FieldId], [Value]) VALUES (71, 12, N'Sony');
COMMIT TRANSACTION;
