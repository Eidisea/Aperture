CREATE   PROCEDURE dbo.usp_RecordPurchase
    @BranchId int, @CustomerId int, @ReceiptNo nvarchar(30), @ProductId int,
    @Quantity smallint, @Amount decimal(12,2), @PaymentMethod nvarchar(15), @PurchaseDate date,
    @CreatedBy nvarchar(450), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, DATEADD(HOUR, 8, SYSUTCDATETIME()));
    DECLARE @PurchaseId int, @WaitlistClosed int;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @ItemName nvarchar(100), @CategoryId int;
        SELECT @ItemName = LEFT(ProductName, 100), @CategoryId = CategoryId FROM dbo.Products WHERE ProductId = @ProductId;
        IF @CategoryId IS NULL
            THROW 50013, N'This item has no category.', 1;

        UPDATE dbo.Inventories
        SET QuantityOnHand -= @Quantity, LastUpdatedAt = @At
        WHERE ProductId = @ProductId AND BranchId = @BranchId AND QuantityOnHand >= @Quantity;
        IF @@ROWCOUNT = 0
            THROW 50010, N'Not enough stock for this item at this branch.', 1;

        DECLARE @ReceiptId int;
        SELECT @ReceiptId = ReceiptId FROM dbo.Receipts WHERE ReceiptNo = @ReceiptNo;
        IF @ReceiptId IS NULL
        BEGIN
            INSERT INTO dbo.Receipts (BranchId, CustomerId, ReceiptNo, PurchaseDate, PaymentMethod, CreatedAt, CreatedBy)
            VALUES (@BranchId, @CustomerId, @ReceiptNo, @PurchaseDate, @PaymentMethod, @At, @CreatedBy);
            SET @ReceiptId = SCOPE_IDENTITY();
        END;

        INSERT INTO dbo.Purchases (ReceiptId, ProductId, ItemName, CategoryId, Quantity, Amount, IsVoided, CreatedAt)
        VALUES (@ReceiptId, @ProductId, @ItemName, @CategoryId, @Quantity, @Amount, 0, @At);
        SET @PurchaseId = SCOPE_IDENTITY();

        UPDATE dbo.Inquiries
        SET WaitlistStatus = N'Sold', WaitlistUpdatedAt = @At, Status = N'Converted',
            ConvertedReceiptId = @ReceiptId
        WHERE CustomerId = @CustomerId AND ProductId = @ProductId AND WaitlistStatus IN (N'Waiting', N'Contacted');
        SET @WaitlistClosed = @@ROWCOUNT;

        COMMIT TRANSACTION;
        SELECT @PurchaseId AS PurchaseId, @WaitlistClosed AS WaitlistClosed;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
