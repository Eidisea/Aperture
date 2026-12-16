-- Promotion conversion cases for Check-Evidence.ps1 (throwaway LocalDB only), loaded BEFORE the P7 migration so its
-- backfill can be checked. Expected after P7: exactly E1's send and E4's LATER send are converted.
--   E1 sent, bought 10 days later           -> converted
--   E2 test-mode email, bought later        -> not (test mode never counts)
--   E3 sent, bought 40 days later           -> not (outside the 30-day window)
--   E4 two emails, one purchase after both  -> only the later email (last touch)
--   E5 failed send, bought later            -> not
--   E6 sent, the only purchase line voided  -> not
-- E7 and E8 have an email but no purchase yet: the harness records a sale for them after P7
-- (E7 email 5 days ago -> converted once; E8 email 40 days ago -> not).
SET NOCOUNT ON; SET QUOTED_IDENTIFIER ON;
DECLARE @T date = CAST(DATEADD(HOUR, 8, SYSUTCDATETIME()) AS date);
DECLARE @cat int = (SELECT MIN(CategoryId) FROM dbo.ProductCategories);
DECLARE @n int = 1, @cid int, @aid int, @rid int;
WHILE @n <= 8
BEGIN
    INSERT dbo.Customers (CustomerCode, CustomerName, ContactNumber, IsActive, EmailAddress)
    VALUES (CONCAT(N'E', @n), CONCAT(N'Evidence ', @n), CONCAT(N'0918000000', @n), 1, CONCAT(N'e', @n, N'@example.test'));
    SET @n += 1;
END
-- an older purchase for everyone, so all eight are in vw_CustomerRisk
INSERT dbo.Receipts (CustomerId, ReceiptNo, PurchaseDate, CreatedBy, PaymentMethod)
SELECT CustomerId, CONCAT(CustomerCode, N'-0'), DATEADD(day, -200, @T), N'p6-proof', N'Cash' FROM dbo.Customers WHERE CustomerCode LIKE N'E_';
INSERT dbo.Purchases (ItemName, CategoryId, Quantity, Amount, IsVoided, ReceiptId)
SELECT N'Old item', @cat, 1, 1000, 0, r.ReceiptId FROM dbo.Receipts r WHERE r.ReceiptNo LIKE N'E_-0';

DECLARE @cases TABLE (Code nvarchar(5), SentDaysAgo int, Status nvarchar(10), TestMode bit, BuyDaysAgo int NULL, Voided bit);
INSERT @cases VALUES (N'E1', 20, N'Sent', 0, 10, 0), (N'E2', 20, N'Sent', 1, 10, 0), (N'E3', 60, N'Sent', 0, 20, 0),
                     (N'E4', 30, N'Sent', 0, NULL, 0), (N'E4', 15, N'Sent', 0, 5, 0), (N'E5', 20, N'Failed', 0, 10, 0),
                     (N'E6', 20, N'Sent', 0, 10, 1), (N'E7', 5, N'Sent', 0, NULL, 0), (N'E8', 40, N'Sent', 0, NULL, 0);
DECLARE @code nvarchar(5), @sent int, @st nvarchar(10), @tm bit, @buy int, @void bit;
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT Code, SentDaysAgo, Status, TestMode, BuyDaysAgo, Voided FROM @cases;
OPEN c; FETCH NEXT FROM c INTO @code, @sent, @st, @tm, @buy, @void;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @cid = (SELECT CustomerId FROM dbo.Customers WHERE CustomerCode = @code);
    INSERT dbo.RetentionActions (CustomerId, ActionTypeId, InsightSource, Justification, AssignedToUserId, DueDate, Status, OutcomeNotes, CreatedByUserId, CreatedAt)
    VALUES (@cid, (SELECT ActionTypeId FROM dbo.RetentionActionTypes WHERE Code = N'EMAIL_OFFER'), N'At-risk customers', N'Evidence check email offer',
            N'p6-proof', DATEADD(day, -@sent + 7, @T), N'No response', NULL, N'p6-proof', DATEADD(day, -@sent, CAST(@T AS datetime2)));
    SET @aid = SCOPE_IDENTITY();
    INSERT dbo.EmailSends (ActionId, CustomerId, ToAddress, IntendedAddress, Subject, Body, Status, TestMode, SentAt, SentByUserId, Attempts)
    VALUES (@aid, @cid, CONCAT(LOWER(@code), N'@example.test'), CONCAT(LOWER(@code), N'@example.test'), N'Offer', N'Body', @st, @tm,
            DATEADD(hour, 10, CAST(DATEADD(day, -@sent, @T) AS datetime2)), N'p6-proof', 1);
    IF @buy IS NOT NULL
    BEGIN
        INSERT dbo.Receipts (CustomerId, ReceiptNo, PurchaseDate, CreatedBy, PaymentMethod) VALUES (@cid, CONCAT(@code, N'-B'), DATEADD(day, -@buy, @T), N'p6-proof', N'Cash');
        SET @rid = SCOPE_IDENTITY();
        INSERT dbo.Purchases (ItemName, CategoryId, Quantity, Amount, IsVoided, ReceiptId) VALUES (N'Promo item', @cat, 1, 2500, @void, @rid);
    END
    FETCH NEXT FROM c INTO @code, @sent, @st, @tm, @buy, @void;
END
CLOSE c; DEALLOCATE c;
