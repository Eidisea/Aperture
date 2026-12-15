CREATE   PROCEDURE dbo.usp_VoidPurchase
    @PurchaseId int, @VoidReason nvarchar(200), @VoidedBy nvarchar(450), @Now datetime2 = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @At datetime2 = ISNULL(@Now, DATEADD(HOUR, 8, SYSUTCDATETIME()));
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @ProductId int, @BranchId int, @Quantity smallint, @ReceiptId int;
        UPDATE dbo.Purchases
        SET IsVoided = 1, VoidReason = @VoidReason, VoidedAt = @At, VoidedBy = @VoidedBy,
            @ProductId = ProductId, @Quantity = Quantity, @ReceiptId = ReceiptId
        WHERE PurchaseId = @PurchaseId AND IsVoided = 0;
        IF @@ROWCOUNT = 0
            THROW 50011, N'This purchase does not exist or is already voided.', 1;

        SELECT @BranchId = BranchId FROM dbo.Receipts WHERE ReceiptId = @ReceiptId;
        IF @ProductId IS NOT NULL AND NOT EXISTS (
            SELECT 1 FROM dbo.Products p JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
            WHERE p.ProductId = @ProductId AND c.Kind = N'Service')
            EXEC dbo.usp_AddToStock @ProductId, @BranchId, @Quantity;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
