using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class RiskSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DefaultCycleDays",
                table: "TenantSettings",
                type: "int",
                nullable: false,
                defaultValue: 365);

            migrationBuilder.AddColumn<int>(
                name: "EngagementWindowDays",
                table: "TenantSettings",
                type: "int",
                nullable: false,
                defaultValue: 60);

            migrationBuilder.AddColumn<decimal>(
                name: "LostMultiplier",
                table: "TenantSettings",
                type: "decimal(4,2)",
                precision: 4,
                scale: 2,
                nullable: false,
                defaultValue: 3.0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LowRatingThreshold",
                table: "TenantSettings",
                type: "decimal(3,1)",
                precision: 3,
                scale: 1,
                nullable: false,
                defaultValue: 2.5m);

            migrationBuilder.AddColumn<int>(
                name: "MinCycleDays",
                table: "TenantSettings",
                type: "int",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<int>(
                name: "MinPurchasesForPersonalCycle",
                table: "TenantSettings",
                type: "int",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<int>(
                name: "NewCustomerDays",
                table: "TenantSettings",
                type: "int",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<int>(
                name: "RatingWindow",
                table: "TenantSettings",
                type: "int",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<decimal>(
                name: "RecencyMultiplier",
                table: "TenantSettings",
                type: "decimal(4,2)",
                precision: 4,
                scale: 2,
                nullable: false,
                defaultValue: 1.5m);

            migrationBuilder.UpdateData(
                table: "TenantSettings",
                keyColumn: "SettingsId",
                keyValue: 1,
                columns: new[] { "DefaultCycleDays", "EngagementWindowDays", "LostMultiplier", "LowRatingThreshold", "MinCycleDays", "MinPurchasesForPersonalCycle", "NewCustomerDays", "RatingWindow", "RecencyMultiplier" },
                values: new object[] { 365, 60, 3.0m, 2.5m, 30, 3, 30, 3, 1.5m });

            migrationBuilder.AddCheckConstraint(
                name: "CK_TenantSettings_RiskCounts",
                table: "TenantSettings",
                sql: "[MinPurchasesForPersonalCycle] BETWEEN 2 AND 50 AND [RatingWindow] BETWEEN 1 AND 50 AND [LowRatingThreshold] BETWEEN 1.0 AND 5.0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TenantSettings_RiskDays",
                table: "TenantSettings",
                sql: "[DefaultCycleDays] BETWEEN 1 AND 3650 AND [MinCycleDays] BETWEEN 1 AND 3650 AND [EngagementWindowDays] BETWEEN 1 AND 3650 AND [NewCustomerDays] BETWEEN 1 AND 3650");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TenantSettings_RiskMultipliers",
                table: "TenantSettings",
                sql: "[RecencyMultiplier] BETWEEN 1.0 AND 10 AND [LostMultiplier] BETWEEN 1.0 AND 10 AND [LostMultiplier] > [RecencyMultiplier]");

            // the risk view: every limit comes from the settings above (Lab 2, Phase 11)
            migrationBuilder.Sql(CustomerRiskView);
        }

        /// <summary>dbo.vw_CustomerRisk as of this migration.</summary>
        internal const string CustomerRiskView = @"
CREATE OR ALTER VIEW dbo.vw_CustomerRisk
AS
/*
  Lab 2, Phase 11: one row per active customer with at least one non-voided sale, and the segment the store's
  At-risk rules (dbo.TenantSettings) give them today. No day limit is written here: every limit is a setting.
    Expected cycle: the customer's own average gap between receipts (with MinPurchasesForPersonalCycle receipts or more),
                    else the average repeat gap of the category of their last purchase, else DefaultCycleDays;
                    never below MinCycleDays.
    Segment, in order: Lost (DaysSinceLast > LostMultiplier x cycle);
                       At risk (Overdue: DaysSinceLast > RecencyMultiplier x cycle with no inquiry, complaint or
                                feedback within EngagementWindowDays; or a complaint open past ComplaintTimeLimitDays;
                                or the average of the last RatingWindow ratings below LowRatingThreshold);
                       New (first sale within NewCustomerDays); otherwise Active.
*/
WITH cfg AS (
    SELECT TOP (1) * FROM dbo.TenantSettings WHERE SettingsId = 1
),
today AS (
    SELECT CAST(GETDATE() AS date) AS T
),
receipts AS (   -- one row per non-voided receipt
    SELECT p.CustomerId, COALESCE(p.ReceiptNo, N'#' + CAST(p.PurchaseId AS nvarchar(20))) AS Receipt,
           MIN(p.PurchaseDate) AS SaleDate, SUM(p.Amount) AS Amount
    FROM dbo.Purchases p
    WHERE p.IsVoided = 0
    GROUP BY p.CustomerId, COALESCE(p.ReceiptNo, N'#' + CAST(p.PurchaseId AS nvarchar(20)))
),
receiptGaps AS (   -- days since the customer's previous receipt
    SELECT r.CustomerId, r.SaleDate, r.Amount,
           DATEDIFF(day, LAG(r.SaleDate) OVER (PARTITION BY r.CustomerId ORDER BY r.SaleDate, r.Receipt), r.SaleDate) AS Gap
    FROM receipts r
),
buyers AS (
    SELECT g.CustomerId, MIN(g.SaleDate) AS FirstSaleAt, MAX(g.SaleDate) AS LastSaleAt, COUNT(*) AS Receipts,
           SUM(g.Amount) AS LifetimeValue, AVG(CAST(g.Gap AS decimal(9, 1))) AS PersonalGap
    FROM receiptGaps g
    JOIN dbo.Customers c ON c.CustomerId = g.CustomerId AND c.IsActive = 1
    GROUP BY g.CustomerId
),
categoryDays AS (   -- the days a customer bought in a category
    SELECT DISTINCT p.CustomerId, p.CategoryId, p.PurchaseDate
    FROM dbo.Purchases p
    WHERE p.IsVoided = 0
),
categoryGaps AS (
    SELECT d.CategoryId,
           DATEDIFF(day, LAG(d.PurchaseDate) OVER (PARTITION BY d.CustomerId, d.CategoryId ORDER BY d.PurchaseDate), d.PurchaseDate) AS Gap
    FROM categoryDays d
),
categoryCycle AS (   -- the average repeat gap per category, across customers
    SELECT g.CategoryId, AVG(CAST(g.Gap AS decimal(9, 1))) AS Gap
    FROM categoryGaps g
    WHERE g.Gap IS NOT NULL
    GROUP BY g.CategoryId
),
lastCategory AS (   -- the category of each customer's latest purchase line
    SELECT x.CustomerId, x.CategoryId
    FROM (SELECT p.CustomerId, p.CategoryId,
                 ROW_NUMBER() OVER (PARTITION BY p.CustomerId ORDER BY p.PurchaseDate DESC, p.PurchaseId DESC) AS n
          FROM dbo.Purchases p WHERE p.IsVoided = 0) x
    WHERE x.n = 1
),
ratings AS (   -- the latest RatingWindow ratings per customer
    SELECT f.CustomerId, CAST(f.Rating AS decimal(4, 2)) AS Rating,
           ROW_NUMBER() OVER (PARTITION BY f.CustomerId ORDER BY f.CreatedAt DESC, f.FeedbackId DESC) AS n
    FROM dbo.Feedback f
),
recentRating AS (
    SELECT r.CustomerId, AVG(r.Rating) AS AvgRating, COUNT(*) AS Ratings
    FROM ratings r CROSS JOIN cfg
    WHERE r.n <= cfg.RatingWindow
    GROUP BY r.CustomerId
),
engagement AS (   -- the latest interaction of any kind
    SELECT x.CustomerId, MAX(x.At) AS LastAt
    FROM (SELECT CustomerId, CreatedAt AS At FROM dbo.Inquiries
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Complaints
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Feedback) x
    GROUP BY x.CustomerId
),
openComplaints AS (   -- the oldest complaint still open, in days
    SELECT c.CustomerId, MAX(DATEDIFF(day, c.CreatedAt, t.T)) AS OpenDays
    FROM dbo.Complaints c CROSS JOIN today t
    WHERE c.Status <> N'Resolved'
    GROUP BY c.CustomerId
),
measured AS (
    SELECT b.CustomerId, b.FirstSaleAt, b.LastSaleAt, b.Receipts, b.LifetimeValue,
           CAST(CASE
                    WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN
                        CASE WHEN b.PersonalGap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE b.PersonalGap END
                    WHEN cc.Gap IS NOT NULL THEN
                        CASE WHEN cc.Gap < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cc.Gap END
                    ELSE CASE WHEN cfg.DefaultCycleDays < cfg.MinCycleDays THEN cfg.MinCycleDays ELSE cfg.DefaultCycleDays END
                END AS decimal(9, 1)) AS ExpectedCycleDays,
           CASE WHEN b.Receipts >= cfg.MinPurchasesForPersonalCycle AND b.PersonalGap IS NOT NULL THEN N'Personal'
                WHEN cc.Gap IS NOT NULL THEN N'Category'
                ELSE N'Default' END AS CycleSource,
           DATEDIFF(day, b.LastSaleAt, t.T) AS DaysSinceLast,
           CASE WHEN e.LastAt >= DATEADD(day, -cfg.EngagementWindowDays, CAST(t.T AS datetime2)) THEN 1 ELSE 0 END AS Engaged,
           oc.OpenDays,
           rr.AvgRating AS RecentAvgRating, rr.Ratings,
           cfg.RecencyMultiplier, cfg.LostMultiplier, cfg.ComplaintTimeLimitDays, cfg.LowRatingThreshold, cfg.NewCustomerDays,
           t.T
    FROM buyers b
    CROSS JOIN cfg
    CROSS JOIN today t
    LEFT JOIN lastCategory lc ON lc.CustomerId = b.CustomerId
    LEFT JOIN categoryCycle cc ON cc.CategoryId = lc.CategoryId
    LEFT JOIN engagement e ON e.CustomerId = b.CustomerId
    LEFT JOIN openComplaints oc ON oc.CustomerId = b.CustomerId
    LEFT JOIN recentRating rr ON rr.CustomerId = b.CustomerId
),
flagged AS (
    SELECT m.*,
           CAST(CASE WHEN m.DaysSinceLast > m.LostMultiplier * m.ExpectedCycleDays THEN 1 ELSE 0 END AS bit) AS IsLost,
           CAST(CASE WHEN m.DaysSinceLast > m.RecencyMultiplier * m.ExpectedCycleDays AND m.Engaged = 0 THEN 1 ELSE 0 END AS bit) AS Overdue,
           CAST(CASE WHEN m.OpenDays > m.ComplaintTimeLimitDays THEN 1 ELSE 0 END AS bit) AS OpenComplaintPastLimit,
           CAST(CASE WHEN m.RecentAvgRating < m.LowRatingThreshold THEN 1 ELSE 0 END AS bit) AS LowRating
    FROM measured m
)
SELECT f.CustomerId,
       CAST(f.FirstSaleAt AS datetime2) AS FirstSaleAt,
       CAST(f.LastSaleAt AS datetime2) AS LastSaleAt,
       f.Receipts,
       CAST(f.LifetimeValue AS decimal(18, 2)) AS LifetimeValue,
       f.ExpectedCycleDays,
       f.CycleSource,
       f.DaysSinceLast,
       f.Overdue,
       f.OpenComplaintPastLimit,
       f.RecentAvgRating,
       CASE WHEN f.IsLost = 1 THEN N'Lost'
            WHEN f.Overdue = 1 OR f.OpenComplaintPastLimit = 1 OR f.LowRating = 1 THEN N'At risk'
            WHEN f.FirstSaleAt >= DATEADD(day, -f.NewCustomerDays, f.T) THEN N'New'
            ELSE N'Active' END AS Segment,
       NULLIF(CONCAT_WS(N' · ',
           CASE WHEN f.IsLost = 1 OR f.Overdue = 1 THEN
               CONCAT(N'No purchase in ', f.DaysSinceLast, N' days (usually every ', CAST(ROUND(f.ExpectedCycleDays, 0) AS int), N')') END,
           CASE WHEN f.OpenComplaintPastLimit = 1 THEN
               CONCAT(N'Complaint open ', f.OpenDays, N' days (limit ', f.ComplaintTimeLimitDays, N')') END,
           CASE WHEN f.LowRating = 1 THEN
               CASE WHEN f.Ratings = 1 THEN CONCAT(N'Last rating ', FORMAT(f.RecentAvgRating, N'0.0', N'en-US'))
                    ELSE CONCAT(N'Last ', f.Ratings, N' ratings average ', FORMAT(f.RecentAvgRating, N'0.0', N'en-US')) END END), N'') AS Reasons
FROM flagged f;
";

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.vw_CustomerRisk;");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TenantSettings_RiskCounts",
                table: "TenantSettings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TenantSettings_RiskDays",
                table: "TenantSettings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TenantSettings_RiskMultipliers",
                table: "TenantSettings");

            migrationBuilder.DropColumn(
                name: "DefaultCycleDays",
                table: "TenantSettings");

            migrationBuilder.DropColumn(
                name: "EngagementWindowDays",
                table: "TenantSettings");

            migrationBuilder.DropColumn(
                name: "LostMultiplier",
                table: "TenantSettings");

            migrationBuilder.DropColumn(
                name: "LowRatingThreshold",
                table: "TenantSettings");

            migrationBuilder.DropColumn(
                name: "MinCycleDays",
                table: "TenantSettings");

            migrationBuilder.DropColumn(
                name: "MinPurchasesForPersonalCycle",
                table: "TenantSettings");

            migrationBuilder.DropColumn(
                name: "NewCustomerDays",
                table: "TenantSettings");

            migrationBuilder.DropColumn(
                name: "RatingWindow",
                table: "TenantSettings");

            migrationBuilder.DropColumn(
                name: "RecencyMultiplier",
                table: "TenantSettings");
        }
    }
}
