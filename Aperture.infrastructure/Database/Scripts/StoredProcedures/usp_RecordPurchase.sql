CREATE   PROCEDURE dbo.usp_RecordPurchase
    @BranchId int, @CustomerId int, @ReceiptNo nvarchar(30), @ProductId int,
    @Quantity smallint, @Amount decimal(12,2), @PaymentMethod nvarchar(15), @PurchaseDate date,
    @CreatedBy nvarchar(450), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, DATEADD(HOUR, 8, SYSUTCDATETIME()));
    BEGIN TRANSACTION;
    DECLARE @ItemName nvarchar(100), @CategoryId int;
    SELECT @ItemName = LEFT(ProductName, 100), @CategoryId = CategoryId FROM dbo.Products WHERE ProductId = @ProductId;
    IF @CategoryId IS NULL
    BEGIN
        ROLLBACK;
        THROW 50013, N'This item has no category.', 1;
    END;
    UPDATE dbo.Inventories
    SET QuantityOnHand -= @Quantity, LastUpdatedAt = @At
    WHERE ProductId = @ProductId AND BranchId = @BranchId AND QuantityOnHand >= @Quantity;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50010, N'Not enough stock for this item at this branch.', 1;
    END;
    DECLARE @ReceiptId int;
    SELECT @ReceiptId = ReceiptId FROM dbo.Receipts WHERE ReceiptNo = @ReceiptNo;
    IF @ReceiptId IS NULL
    BEGIN
        INSERT dbo.Receipts (BranchId, CustomerId, ReceiptNo, PurchaseDate, PaymentMethod, CreatedAt, CreatedBy)
        VALUES (@BranchId, @CustomerId, @ReceiptNo, @PurchaseDate, @PaymentMethod, @At, @CreatedBy);
        SET @ReceiptId = SCOPE_IDENTITY();
    END;
    INSERT dbo.Purchases (ReceiptId, ProductId, ItemName, CategoryId, Quantity, Amount, IsVoided, CreatedAt)
    VALUES (@ReceiptId, @ProductId, @ItemName, @CategoryId, @Quantity, @Amount, 0, @At);
    DECLARE @PurchaseId int = SCOPE_IDENTITY();
    UPDATE dbo.Inquiries
    SET WaitlistStatus = N'Sold', WaitlistUpdatedAt = @At, Status = N'Converted',
        ConvertedReceiptId = @ReceiptId
    WHERE CustomerId = @CustomerId AND ProductId = @ProductId AND WaitlistStatus IN (N'Waiting', N'Contacted');
    DECLARE @WaitlistClosed int = @@ROWCOUNT;
    COMMIT;
    SELECT @PurchaseId AS PurchaseId, @WaitlistClosed AS WaitlistClosed;
END;
