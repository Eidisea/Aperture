CREATE   PROCEDURE dbo.usp_SetStockCount
    @ProductId int, @BranchId int, @QtyOnHand int
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    IF @QtyOnHand < 0
        THROW 50012, N'A stock count cannot be negative.', 1;
    DECLARE @At datetime2 = DATEADD(HOUR, 8, SYSUTCDATETIME());
    BEGIN TRANSACTION;
    UPDATE dbo.Inventories
    SET QuantityOnHand = @QtyOnHand, LastUpdatedAt = @At
    WHERE ProductId = @ProductId AND BranchId = @BranchId;
    IF @@ROWCOUNT = 0
        INSERT dbo.Inventories (ProductId, BranchId, QuantityOnHand, LastUpdatedAt)
        VALUES (@ProductId, @BranchId, @QtyOnHand, @At);
    COMMIT;
    SELECT q.InquiryId, q.CustomerId, c.CustomerName, c.ContactNumber, c.EmailAddress, q.Subject, q.CreatedAt, q.WaitlistStatus
    FROM dbo.Inquiries q
    JOIN dbo.Customers c ON c.CustomerId = q.CustomerId
    WHERE @QtyOnHand > 0 AND q.ProductId = @ProductId AND q.BranchId = @BranchId
      AND q.WaitlistStatus IN (N'Waiting', N'Contacted')
    ORDER BY q.CreatedAt;
END;
