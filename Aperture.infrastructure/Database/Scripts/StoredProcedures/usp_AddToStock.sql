CREATE   PROCEDURE dbo.usp_AddToStock
    @ProductId int, @BranchId int, @Quantity int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @TranStarted bit = 0;
    BEGIN TRY
        IF @@TRANCOUNT = 0
        BEGIN
            BEGIN TRANSACTION;
            SET @TranStarted = 1;
        END;
        DECLARE @At datetime2 = DATEADD(HOUR, 8, SYSUTCDATETIME());
        UPDATE dbo.Inventories WITH (UPDLOCK, HOLDLOCK)
        SET QuantityOnHand += @Quantity, LastUpdatedAt = @At
        WHERE ProductId = @ProductId AND BranchId = @BranchId;
        IF @@ROWCOUNT = 0
            INSERT INTO dbo.Inventories (ProductId, BranchId, QuantityOnHand, LastUpdatedAt)
            VALUES (@ProductId, @BranchId, @Quantity, @At);
        IF @TranStarted = 1
            COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @TranStarted = 1 AND @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
