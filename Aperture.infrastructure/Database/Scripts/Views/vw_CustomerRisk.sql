CREATE   VIEW dbo.vw_CustomerRisk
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
