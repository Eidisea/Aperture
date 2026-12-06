using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Aperture.infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class Retention : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RetentionActionTypes",
                columns: table => new
                {
                    ActionTypeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetentionActionTypes", x => x.ActionTypeId);
                });

            migrationBuilder.CreateTable(
                name: "RetentionActions",
                columns: table => new
                {
                    ActionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    ActionTypeId = table.Column<int>(type: "int", nullable: false),
                    InsightSource = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    RiskReasons = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Justification = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    AssignedToUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AssignedToName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DueDate = table.Column<DateTime>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    OutcomeNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedByName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    OutcomeAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OutcomeByName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BranchId = table.Column<int>(type: "int", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetentionActions", x => x.ActionId);
                    table.CheckConstraint("CK_RetentionActions_Justification", "LEN([Justification]) >= 15");
                    table.CheckConstraint("CK_RetentionActions_LostNotes", "[Status] <> N'Lost' OR LEN(ISNULL([OutcomeNotes], N'')) > 0");
                    table.CheckConstraint("CK_RetentionActions_Status", "[Status] IN (N'Pending', N'Retained', N'No response', N'Lost')");
                    table.ForeignKey(
                        name: "FK_RetentionActions_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "BranchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RetentionActions_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "CustomerId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RetentionActions_RetentionActionTypes_ActionTypeId",
                        column: x => x.ActionTypeId,
                        principalTable: "RetentionActionTypes",
                        principalColumn: "ActionTypeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "RetentionActionTypes",
                columns: new[] { "ActionTypeId", "IsActive", "Name", "SortOrder" },
                values: new object[,]
                {
                    { 1, true, "Maintenance voucher", (short)1 },
                    { 2, true, "Sensor cleaning reminder", (short)2 },
                    { 3, true, "Personal offer", (short)3 },
                    { 4, true, "Follow-up call", (short)4 },
                    { 5, true, "Priority service", (short)5 },
                    { 6, true, "Loyalty discount", (short)6 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActions_ActionTypeId",
                table: "RetentionActions",
                column: "ActionTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActions_BranchId",
                table: "RetentionActions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActions_Status_AssignedToUserId_DueDate",
                table: "RetentionActions",
                columns: new[] { "Status", "AssignedToUserId", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "UX_RetentionActions_OnePending",
                table: "RetentionActions",
                column: "CustomerId",
                unique: true,
                filter: "[Status] = N'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActionTypes_Name",
                table: "RetentionActionTypes",
                column: "Name",
                unique: true);

            // the risk view: a retention action within EngagementWindowDays now counts as engagement too
            migrationBuilder.Sql(CustomerRiskView);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // back to the Phase 11 view before the table it reads is dropped
            migrationBuilder.Sql(RiskSettings.CustomerRiskView);

            migrationBuilder.DropTable(
                name: "RetentionActions");

            migrationBuilder.DropTable(
                name: "RetentionActionTypes");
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
                                feedback or retention action within EngagementWindowDays; or a complaint open past ComplaintTimeLimitDays;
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
engagement AS (   -- the latest interaction of any kind, or retention action (Phase 12)
    SELECT x.CustomerId, MAX(x.At) AS LastAt
    FROM (SELECT CustomerId, CreatedAt AS At FROM dbo.Inquiries
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Complaints
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Feedback
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.RetentionActions) x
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
    }
}
