-- Synthetic customers for Check-RetentionRules.ps1 (throwaway LocalDB only). 600 customers with mixed purchase rhythms,
-- ratings, open and resolved complaints and inquiries, so every default retention rule fires for some of them.
SET NOCOUNT ON; SET QUOTED_IDENTIFIER ON;
DECLARE @T date = CAST(DATEADD(HOUR, 8, SYSUTCDATETIME()) AS date);
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = N'p6-proof')
    INSERT dbo.Users (UserId, Username, FullName, Role) VALUES (N'p6-proof', N'p6proof', N'P6 Proof', N'AdminClient');
IF NOT EXISTS (SELECT 1 FROM dbo.ProductCategories)
    INSERT dbo.ProductCategories (Name, SortOrder, IsActive) VALUES (N'Cameras',1,1),(N'Lenses',2,1),(N'Accessories',3,1),(N'Film',4,1);
IF NOT EXISTS (SELECT 1 FROM dbo.ComplaintTypes)
    INSERT dbo.ComplaintTypes (Name, SortOrder, IsActive) VALUES (N'Product issue',1,1);
DECLARE @cat1 int = (SELECT MIN(CategoryId) FROM dbo.ProductCategories), @ct int = (SELECT MIN(ComplaintTypeId) FROM dbo.ComplaintTypes);
DECLARE @i int = 1, @k int, @j int, @last int, @gap int, @cid int, @rid int, @d date;
WHILE @i <= 600
BEGIN
    INSERT dbo.Customers (CustomerCode, CustomerName, ContactNumber, IsActive) VALUES (CONCAT(N'P6-', @i), CONCAT(N'Proof ', @i), CONCAT(N'0917', RIGHT(CONCAT(N'0000000', @i), 7)), 1);
    SET @cid = SCOPE_IDENTITY();
    SET @k = @i % 7; SET @last = (@i * 37) % 900; SET @gap = 20 + (@i * 13) % 200; SET @j = 0;
    WHILE @j < @k
    BEGIN
        SET @d = DATEADD(day, -(@last + @j * (@gap + (@i + @j) % 30)), @T);
        INSERT dbo.Receipts (CustomerId, ReceiptNo, PurchaseDate, CreatedBy, PaymentMethod) VALUES (@cid, CONCAT(N'R', @i, N'-', @j), @d, N'p6-proof', N'Cash');
        SET @rid = SCOPE_IDENTITY();
        INSERT dbo.Purchases (ItemName, CategoryId, Quantity, Amount, IsVoided, ReceiptId)
        VALUES (N'Item', @cat1 + (@i + @j) % 4, 1, 500 + (@i * 97 + @j * 31) % 40000, CASE WHEN (@i + @j) % 23 = 0 THEN 1 ELSE 0 END, @rid);
        SET @j += 1;
    END
    IF @i % 3 = 0
    BEGIN
        SET @j = 0;
        WHILE @j <= @i % 4
        BEGIN
            INSERT dbo.Feedback (CustomerId, Rating, CreatedBy, CreatedAt) VALUES (@cid, ((@i * 7 + @j) % 5) + 1, N'p6-proof', DATEADD(day, -((@i % 100) + @j * 3), CAST(@T AS datetime2)));
            SET @j += 1;
        END
    END
    IF @i % 5 = 0
        INSERT dbo.Complaints (CustomerId, ComplaintTypeId, Priority, Details, CreatedBy, Status, CreatedAt)
        VALUES (@cid, @ct, N'Medium', N'Proof complaint', N'p6-proof', CASE WHEN @i % 10 = 0 THEN N'Open' WHEN @i % 15 = 0 THEN N'In Progress' ELSE N'Resolved' END,
                DATEADD(day, -(@i % 40), CAST(@T AS datetime2)));
    IF @i % 4 = 1
        INSERT dbo.Inquiries (CustomerId, Subject, Channel, CreatedBy, CreatedAt) VALUES (@cid, N'Proof inquiry', N'Walk-in', N'p6-proof', DATEADD(day, -((@i * 11) % 120), CAST(@T AS datetime2)));
    SET @i += 1;
END
