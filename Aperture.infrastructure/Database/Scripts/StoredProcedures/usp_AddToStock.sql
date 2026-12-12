CREATE   PROCEDURE dbo.usp_AddToStock
    @ProductId int, @BranchId int, @Quantity int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @At datetime2 = DATEADD(HOUR, 8, SYSUTCDATETIME());
    UPDATE dbo.Inventories
    SET QuantityOnHand += @Quantity, LastUpdatedAt = @At
    WHERE ProductId = @ProductId AND BranchId = @BranchId;
    IF @@ROWCOUNT = 0
        INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, LastUpdatedAt)
        VALUES (@ProductId, @BranchId, @Quantity, @At);
END;
