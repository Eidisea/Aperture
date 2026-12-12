CREATE   VIEW dbo.vw_ItemAvailability
AS
/*
  D17 / R7 (LAB-REQUIREMENTS.md Â§3.1): live stock status and waitlist count per active product and branch.
*/
WITH cfg AS (
    SELECT TOP (1) LowStockThreshold FROM dbo.TenantSettings WHERE SettingsId = 1
),
waitlists AS (
    SELECT ProductId, BranchId, COUNT(*) AS WaitingCount
    FROM dbo.Inquiries
    WHERE ProductId IS NOT NULL AND WaitlistStatus IN (N'Waiting', N'Contacted')
    GROUP BY ProductId, BranchId
)
SELECT p.ProductId,
       p.ProductCode,
       p.ProductName,
       p.CategoryId,
       c.Name AS CategoryName,
       c.Kind AS CategoryKind,
       b.BranchId,
       b.BranchName,
       ISNULL(i.QuantityOnHand, 0) AS QuantityOnHand,
       CASE WHEN c.Kind = N'Service' THEN N'Service'
            WHEN ISNULL(i.QuantityOnHand, 0) <= 0 THEN N'Out of stock'
            WHEN ISNULL(i.QuantityOnHand, 0) <= ISNULL(cfg.LowStockThreshold, 2) THEN N'Low stock'
            ELSE N'In stock' END AS StockStatus,
       ISNULL(w.WaitingCount, 0) AS WaitingCount,
       i.LastUpdatedAt
FROM dbo.Products p
CROSS JOIN dbo.Branches b
LEFT JOIN dbo.ProductCategories c ON c.CategoryId = p.CategoryId
LEFT JOIN dbo.Inventories i ON i.ProductId = p.ProductId AND i.BranchId = b.BranchId
LEFT JOIN waitlists w ON w.ProductId = p.ProductId AND w.BranchId = b.BranchId
LEFT JOIN cfg ON 1 = 1
WHERE p.IsActive = 1 AND b.IsActive = 1;
