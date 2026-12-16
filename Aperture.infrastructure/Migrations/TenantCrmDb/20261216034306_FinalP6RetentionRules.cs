using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aperture.Infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class FinalP6RetentionRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TriggeredRuleId",
                table: "RetentionActions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RetentionRules",
                columns: table => new
                {
                    RuleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    BusinessReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Priority = table.Column<short>(type: "smallint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    TargetSegment = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ReasonKind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    RecommendedActionTypeId = table.Column<int>(type: "int", nullable: true),
                    DefaultTemplateId = table.Column<int>(type: "int", nullable: true),
                    CooldownDays = table.Column<int>(type: "int", nullable: true),
                    IsSystemDefault = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_RetentionRules_CreatedAt"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetentionRules", x => x.RuleId);
                    table.CheckConstraint("CK_RetentionRules_CooldownDays", "[CooldownDays] IS NULL OR [CooldownDays] BETWEEN 0 AND 365");
                    table.CheckConstraint("CK_RetentionRules_Priority", "[Priority] BETWEEN 1 AND 9999");
                    table.CheckConstraint("CK_RetentionRules_ReasonKind", "[ReasonKind] IS NULL OR [ReasonKind] IN (N'Recency', N'Complaint', N'Rating')");
                    table.CheckConstraint("CK_RetentionRules_TargetSegment", "[TargetSegment] IN (N'At risk', N'Lost')");
                    table.ForeignKey(
                        name: "FK_RetentionRules_EmailTemplates_DefaultTemplateId",
                        column: x => x.DefaultTemplateId,
                        principalTable: "EmailTemplates",
                        principalColumn: "TemplateId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RetentionRules_RetentionActionTypes_RecommendedActionTypeId",
                        column: x => x.RecommendedActionTypeId,
                        principalTable: "RetentionActionTypes",
                        principalColumn: "ActionTypeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RetentionRules_Users_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RetentionRuleAudits",
                columns: table => new
                {
                    AuditId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RuleId = table.Column<int>(type: "int", nullable: true),
                    Action = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ChangedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "DATEADD(HOUR, 8, SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_RetentionRuleAudits_ChangedAt"),
                    BeforeJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AfterJson = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetentionRuleAudits", x => x.AuditId);
                    table.CheckConstraint("CK_RetentionRuleAudits_Action", "[Action] IN (N'Created', N'Updated', N'Reordered', N'Toggled')");
                    table.ForeignKey(
                        name: "FK_RetentionRuleAudits_RetentionRules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "RetentionRules",
                        principalColumn: "RuleId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_RetentionRuleAudits_Users_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RetentionRuleConditions",
                columns: table => new
                {
                    ConditionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RuleId = table.Column<int>(type: "int", nullable: false),
                    LogicalGroup = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    Metric = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Operator = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    ThresholdValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    CompareToSetting = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetentionRuleConditions", x => x.ConditionId);
                    table.CheckConstraint("CK_RetentionRuleConditions_LogicalGroup", "[LogicalGroup] BETWEEN 1 AND 9");
                    table.CheckConstraint("CK_RetentionRuleConditions_Metric", "[Metric] IN (N'CycleRatio', N'DaysSinceLastPurchase', N'EngagedInWindow', N'OpenComplaintDays', N'RecentAvgRating', N'LifetimeValue', N'ReceiptsCount')");
                    table.CheckConstraint("CK_RetentionRuleConditions_Operator", "[Operator] IN (N'GT', N'GTE', N'LT', N'LTE', N'EQ', N'NEQ')");
                    table.CheckConstraint("CK_RetentionRuleConditions_Setting", "[CompareToSetting] IS NULL OR [CompareToSetting] IN (N'RecencyMultiplier', N'LostMultiplier', N'ComplaintTimeLimitDays', N'LowRatingThreshold', N'EngagementWindowDays', N'NewCustomerDays')");
                    table.CheckConstraint("CK_RetentionRuleConditions_Threshold", "[ThresholdValue] IS NOT NULL OR [CompareToSetting] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_RetentionRuleConditions_RetentionRules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "RetentionRules",
                        principalColumn: "RuleId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActions_TriggeredRuleId",
                table: "RetentionActions",
                column: "TriggeredRuleId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionRuleAudits_ChangedByUserId",
                table: "RetentionRuleAudits",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionRuleAudits_RuleId_ChangedAt",
                table: "RetentionRuleAudits",
                columns: new[] { "RuleId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_RetentionRuleConditions_RuleId",
                table: "RetentionRuleConditions",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionRules_DefaultTemplateId",
                table: "RetentionRules",
                column: "DefaultTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionRules_IsActive_Priority",
                table: "RetentionRules",
                columns: new[] { "IsActive", "Priority" });

            migrationBuilder.CreateIndex(
                name: "IX_RetentionRules_RecommendedActionTypeId",
                table: "RetentionRules",
                column: "RecommendedActionTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionRules_UpdatedByUserId",
                table: "RetentionRules",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "UQ_RetentionRules_Name",
                table: "RetentionRules",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_RetentionActions_RetentionRules_TriggeredRuleId",
                table: "RetentionActions",
                column: "TriggeredRuleId",
                principalTable: "RetentionRules",
                principalColumn: "RuleId",
                onDelete: ReferentialAction.SetNull);

            // Final round P6 (note 2): the four system rules. Together they give exactly the R6 segments and reasons,
            // and each threshold reads the Store settings value, so the existing sliders keep working.
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM dbo.RetentionRules)
BEGIN
    DECLARE @r int;
    INSERT dbo.RetentionRules (Name, Description, BusinessReason, Priority, IsActive, TargetSegment, ReasonKind, CooldownDays, IsSystemDefault)
    VALUES (N'Gone past the lost point', N'No purchase for longer than LostMultiplier times the customer''s usual gap between purchases.',
            N'A customer this far past their own buying rhythm has most likely moved to another store; the store treats them as lost and uses win-back offers, not reminders.',
            10, 1, N'Lost', N'Recency', NULL, 1);
    SET @r = SCOPE_IDENTITY();
    INSERT dbo.RetentionRuleConditions (RuleId, LogicalGroup, Metric, Operator, ThresholdValue, CompareToSetting)
    VALUES (@r, 1, N'CycleRatio', N'GT', NULL, N'LostMultiplier');

    INSERT dbo.RetentionRules (Name, Description, BusinessReason, Priority, IsActive, TargetSegment, ReasonKind, CooldownDays, IsSystemDefault)
    VALUES (N'Overdue and quiet', N'No purchase for longer than RecencyMultiplier times the usual gap, and no inquiry, complaint, rating or action within the engagement window.',
            N'Camera buyers come back for lenses, accessories and upgrades on a rhythm; missing that rhythm with no other contact is the earliest sign they are drifting away.',
            20, 1, N'At risk', N'Recency', NULL, 1);
    SET @r = SCOPE_IDENTITY();
    INSERT dbo.RetentionRuleConditions (RuleId, LogicalGroup, Metric, Operator, ThresholdValue, CompareToSetting)
    VALUES (@r, 1, N'CycleRatio', N'GT', NULL, N'RecencyMultiplier'),
           (@r, 1, N'EngagedInWindow', N'EQ', 0, NULL);

    INSERT dbo.RetentionRules (Name, Description, BusinessReason, Priority, IsActive, TargetSegment, ReasonKind, CooldownDays, IsSystemDefault)
    VALUES (N'Complaint open too long', N'An unresolved complaint has been open longer than ComplaintTimeLimitDays.',
            N'An unresolved complaint is the most direct reason a customer leaves; the store follows up before the customer gives up waiting.',
            30, 1, N'At risk', N'Complaint', NULL, 1);
    SET @r = SCOPE_IDENTITY();
    INSERT dbo.RetentionRuleConditions (RuleId, LogicalGroup, Metric, Operator, ThresholdValue, CompareToSetting)
    VALUES (@r, 1, N'OpenComplaintDays', N'GT', NULL, N'ComplaintTimeLimitDays');

    INSERT dbo.RetentionRules (Name, Description, BusinessReason, Priority, IsActive, TargetSegment, ReasonKind, CooldownDays, IsSystemDefault)
    VALUES (N'Low recent rating', N'The average of the customer''s last ratings (RatingWindow) is below LowRatingThreshold.',
            N'Low feedback means the last experience went badly; reaching out while it is recent can repair the relationship.',
            40, 1, N'At risk', N'Rating', NULL, 1);
    SET @r = SCOPE_IDENTITY();
    INSERT dbo.RetentionRuleConditions (RuleId, LogicalGroup, Metric, Operator, ThresholdValue, CompareToSetting)
    VALUES (@r, 1, N'RecentAvgRating', N'LT', NULL, N'LowRatingThreshold');
END");

            migrationBuilder.Sql(@"
DECLARE @d TABLE (t sysname, v nvarchar(400));
INSERT @d VALUES
 (N'RetentionRules', N'Store retention rules (final round note 2): when a rule''s conditions hold, vw_CustomerRisk puts the customer in its TargetSegment. Lowest Priority wins.'),
 (N'RetentionRuleConditions', N'Conditions of a retention rule: Metric Operator threshold. AND within a LogicalGroup, OR across groups. CompareToSetting reads TenantSettings.'),
 (N'RetentionRuleAudits', N'Who changed a retention rule, when, and its JSON before and after.');
DECLARE @t sysname, @v nvarchar(400);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT t, v FROM @d;
OPEN c; FETCH NEXT FROM c INTO @t, @v;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 1 AND major_id = OBJECT_ID(N'dbo.' + @t) AND minor_id = 0 AND name = N'MS_Description')
        EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
    ELSE
        EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@v, @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@t;
    FETCH NEXT FROM c INTO @t, @v;
END
CLOSE c; DEALLOCATE c;");

            ExecSql(migrationBuilder, CustomerRiskViewP6);
        }

        private static void ExecSql(MigrationBuilder migrationBuilder, string sql) =>
            migrationBuilder.Sql($"EXEC(N'{sql.Replace("'", "''")}');");

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ExecSql(migrationBuilder, CustomerRiskViewR6);

            migrationBuilder.DropForeignKey(
                name: "FK_RetentionActions_RetentionRules_TriggeredRuleId",
                table: "RetentionActions");

            migrationBuilder.DropTable(
                name: "RetentionRuleAudits");

            migrationBuilder.DropTable(
                name: "RetentionRuleConditions");

            migrationBuilder.DropTable(
                name: "RetentionRules");

            migrationBuilder.DropIndex(
                name: "IX_RetentionActions_TriggeredRuleId",
                table: "RetentionActions");

            migrationBuilder.DropColumn(
                name: "TriggeredRuleId",
                table: "RetentionActions");
        }

        // The view after P6: segments from dbo.RetentionRules. Same text as Database\Scripts\Views\vw_CustomerRisk.sql.
        private const string CustomerRiskViewP6 = @"
CREATE OR ALTER VIEW dbo.vw_CustomerRisk
AS
/*
  R6 (D1 + D11): reads normalized Receipts + Purchases lines and uses store time (UTC+08:00).
  Final round P6 (note 2): the At risk and Lost segments come from the store's active dbo.RetentionRules, evaluated
  here so every list, count, report and graph agrees. A rule matches when all conditions in any one LogicalGroup hold;
  the matching rule with the lowest Priority sets the segment. The four system rules reproduce the R6 logic exactly.
*/
WITH cfg AS (
    SELECT TOP (1) * FROM dbo.TenantSettings WHERE SettingsId = 1
),
today AS (
    SELECT CAST(DATEADD(HOUR, 8, SYSUTCDATETIME()) AS date) AS T
),
receipts AS (
    SELECT r.CustomerId, r.ReceiptNo AS Receipt,
           r.PurchaseDate AS SaleDate, SUM(p.Amount) AS Amount
    FROM dbo.Receipts r
    JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
    WHERE p.IsVoided = 0
    GROUP BY r.CustomerId, r.ReceiptNo, r.PurchaseDate
),
receiptGaps AS (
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
categoryDays AS (
    SELECT DISTINCT r.CustomerId, p.CategoryId, r.PurchaseDate
    FROM dbo.Receipts r
    JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
    WHERE p.IsVoided = 0
),
categoryGaps AS (
    SELECT d.CategoryId,
           DATEDIFF(day, LAG(d.PurchaseDate) OVER (PARTITION BY d.CustomerId, d.CategoryId ORDER BY d.PurchaseDate), d.PurchaseDate) AS Gap
    FROM categoryDays d
),
categoryCycle AS (
    SELECT g.CategoryId, AVG(CAST(g.Gap AS decimal(9, 1))) AS Gap
    FROM categoryGaps g
    WHERE g.Gap IS NOT NULL
    GROUP BY g.CategoryId
),
lastCategory AS (
    SELECT x.CustomerId, x.CategoryId
    FROM (SELECT r.CustomerId, p.CategoryId,
                 ROW_NUMBER() OVER (PARTITION BY r.CustomerId ORDER BY r.PurchaseDate DESC, p.PurchaseId DESC) AS n
          FROM dbo.Receipts r
          JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
          WHERE p.IsVoided = 0) x
    WHERE x.n = 1
),
ratings AS (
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
engagement AS (
    SELECT x.CustomerId, MAX(x.At) AS LastAt
    FROM (SELECT CustomerId, CreatedAt AS At FROM dbo.Inquiries
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Complaints
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Feedback
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.RetentionActions) x
    GROUP BY x.CustomerId
),
openComplaints AS (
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
rules AS (
    SELECT r.RuleId, r.Priority, r.TargetSegment, r.ReasonKind, r.Name
    FROM dbo.RetentionRules r
    WHERE r.IsActive = 1
),
conds AS (
    SELECT c.RuleId, c.LogicalGroup, c.Metric, c.Operator,
           CAST(COALESCE(CASE c.CompareToSetting
                             WHEN N'RecencyMultiplier' THEN CAST(s.RecencyMultiplier AS decimal(18, 4))
                             WHEN N'LostMultiplier' THEN CAST(s.LostMultiplier AS decimal(18, 4))
                             WHEN N'ComplaintTimeLimitDays' THEN CAST(s.ComplaintTimeLimitDays AS decimal(18, 4))
                             WHEN N'LowRatingThreshold' THEN CAST(s.LowRatingThreshold AS decimal(18, 4))
                             WHEN N'EngagementWindowDays' THEN CAST(s.EngagementWindowDays AS decimal(18, 4))
                             WHEN N'NewCustomerDays' THEN CAST(s.NewCustomerDays AS decimal(18, 4))
                         END, c.ThresholdValue) AS decimal(18, 4)) AS Threshold
    FROM dbo.RetentionRuleConditions c
    JOIN rules r ON r.RuleId = c.RuleId
    CROSS JOIN cfg s
),
flagged AS (
    SELECT m.*,
           CAST(CASE WHEN m.DaysSinceLast > m.RecencyMultiplier * m.ExpectedCycleDays AND m.Engaged = 0 THEN 1 ELSE 0 END AS bit) AS Overdue,
           CAST(CASE WHEN m.OpenDays > m.ComplaintTimeLimitDays THEN 1 ELSE 0 END AS bit) AS OpenComplaintPastLimit
    FROM measured m
),
groupHits AS (
    SELECT f.CustomerId, k.RuleId
    FROM flagged f
    CROSS JOIN conds k
    CROSS APPLY (SELECT CAST(CASE k.Metric
                                 WHEN N'CycleRatio' THEN f.DaysSinceLast
                                 WHEN N'DaysSinceLastPurchase' THEN f.DaysSinceLast
                                 WHEN N'EngagedInWindow' THEN f.Engaged
                                 WHEN N'OpenComplaintDays' THEN f.OpenDays
                                 WHEN N'RecentAvgRating' THEN f.RecentAvgRating
                                 WHEN N'LifetimeValue' THEN f.LifetimeValue
                                 WHEN N'ReceiptsCount' THEN f.Receipts
                             END AS decimal(38, 6)) AS Lhs,
                        CASE WHEN k.Metric = N'CycleRatio' THEN f.ExpectedCycleDays ELSE CAST(1 AS decimal(9, 1)) END AS Scale) v
    GROUP BY f.CustomerId, k.RuleId, k.LogicalGroup
    HAVING MIN(CASE WHEN v.Lhs IS NULL OR k.Threshold IS NULL THEN 0
                    WHEN k.Operator = N'GT'  AND v.Lhs >  k.Threshold * v.Scale THEN 1
                    WHEN k.Operator = N'GTE' AND v.Lhs >= k.Threshold * v.Scale THEN 1
                    WHEN k.Operator = N'LT'  AND v.Lhs <  k.Threshold * v.Scale THEN 1
                    WHEN k.Operator = N'LTE' AND v.Lhs <= k.Threshold * v.Scale THEN 1
                    WHEN k.Operator = N'EQ'  AND v.Lhs =  k.Threshold * v.Scale THEN 1
                    WHEN k.Operator = N'NEQ' AND v.Lhs <> k.Threshold * v.Scale THEN 1
                    ELSE 0 END) = 1
),
hits AS (
    SELECT h.CustomerId, r.RuleId, r.TargetSegment, r.ReasonKind, r.Name,
           ROW_NUMBER() OVER (PARTITION BY h.CustomerId ORDER BY r.Priority, r.RuleId) AS n
    FROM (SELECT DISTINCT CustomerId, RuleId FROM groupHits) h
    JOIN rules r ON r.RuleId = h.RuleId
),
ruleAgg AS (
    SELECT h.CustomerId,
           MAX(CASE WHEN h.n = 1 THEN h.RuleId END) AS MatchedRuleId,
           MAX(CASE WHEN h.n = 1 THEN h.TargetSegment END) AS RuleSegment,
           MAX(CASE WHEN h.ReasonKind = N'Recency' THEN 1 ELSE 0 END) AS RecencyReason,
           MAX(CASE WHEN h.ReasonKind = N'Complaint' THEN 1 ELSE 0 END) AS ComplaintReason,
           MAX(CASE WHEN h.ReasonKind = N'Rating' THEN 1 ELSE 0 END) AS RatingReason,
           STRING_AGG(CASE WHEN h.ReasonKind IS NULL THEN h.Name END, N' · ') WITHIN GROUP (ORDER BY h.n) AS CustomReasons
    FROM hits h
    GROUP BY h.CustomerId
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
       CASE WHEN ra.RuleSegment IS NOT NULL THEN ra.RuleSegment
            WHEN f.FirstSaleAt >= DATEADD(day, -f.NewCustomerDays, f.T) THEN N'New'
            ELSE N'Active' END AS Segment,
       NULLIF(CONCAT_WS(N' · ',
           CASE WHEN ra.RecencyReason = 1 THEN
               CONCAT(N'No purchase in ', f.DaysSinceLast, N' days (usually every ', CAST(ROUND(f.ExpectedCycleDays, 0) AS int), N')') END,
           CASE WHEN ra.ComplaintReason = 1 THEN
               CONCAT(N'Complaint open ', f.OpenDays, N' days (limit ', f.ComplaintTimeLimitDays, N')') END,
           CASE WHEN ra.RatingReason = 1 THEN
               CASE WHEN f.Ratings = 1 THEN CONCAT(N'Last rating ', FORMAT(f.RecentAvgRating, N'0.0', N'en-US'))
                    ELSE CONCAT(N'Last ', f.Ratings, N' ratings average ', FORMAT(f.RecentAvgRating, N'0.0', N'en-US')) END END,
           ra.CustomReasons), N'') AS Reasons,
       ra.MatchedRuleId
FROM flagged f
LEFT JOIN ruleAgg ra ON ra.CustomerId = f.CustomerId;
";

        // The view before P6 (R6), restored by Down.
        private const string CustomerRiskViewR6 = @"
CREATE OR ALTER VIEW dbo.vw_CustomerRisk
AS
/*
  R6 (D1 + D11): reads normalized Receipts + Purchases lines and uses store time (UTC+08:00).
*/
WITH cfg AS (
    SELECT TOP (1) * FROM dbo.TenantSettings WHERE SettingsId = 1
),
today AS (
    SELECT CAST(DATEADD(HOUR, 8, SYSUTCDATETIME()) AS date) AS T
),
receipts AS (
    SELECT r.CustomerId, r.ReceiptNo AS Receipt,
           r.PurchaseDate AS SaleDate, SUM(p.Amount) AS Amount
    FROM dbo.Receipts r
    JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
    WHERE p.IsVoided = 0
    GROUP BY r.CustomerId, r.ReceiptNo, r.PurchaseDate
),
receiptGaps AS (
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
categoryDays AS (
    SELECT DISTINCT r.CustomerId, p.CategoryId, r.PurchaseDate
    FROM dbo.Receipts r
    JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
    WHERE p.IsVoided = 0
),
categoryGaps AS (
    SELECT d.CategoryId,
           DATEDIFF(day, LAG(d.PurchaseDate) OVER (PARTITION BY d.CustomerId, d.CategoryId ORDER BY d.PurchaseDate), d.PurchaseDate) AS Gap
    FROM categoryDays d
),
categoryCycle AS (
    SELECT g.CategoryId, AVG(CAST(g.Gap AS decimal(9, 1))) AS Gap
    FROM categoryGaps g
    WHERE g.Gap IS NOT NULL
    GROUP BY g.CategoryId
),
lastCategory AS (
    SELECT x.CustomerId, x.CategoryId
    FROM (SELECT r.CustomerId, p.CategoryId,
                 ROW_NUMBER() OVER (PARTITION BY r.CustomerId ORDER BY r.PurchaseDate DESC, p.PurchaseId DESC) AS n
          FROM dbo.Receipts r
          JOIN dbo.Purchases p ON p.ReceiptId = r.ReceiptId
          WHERE p.IsVoided = 0) x
    WHERE x.n = 1
),
ratings AS (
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
engagement AS (
    SELECT x.CustomerId, MAX(x.At) AS LastAt
    FROM (SELECT CustomerId, CreatedAt AS At FROM dbo.Inquiries
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Complaints
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.Feedback
          UNION ALL SELECT CustomerId, CreatedAt FROM dbo.RetentionActions) x
    GROUP BY x.CustomerId
),
openComplaints AS (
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
