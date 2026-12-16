-- Custom-rule behaviour for Check-RetentionRules.ps1 (throwaway LocalDB only). Prints "key|value" lines; leaves no rule behind.
SET NOCOUNT ON; SET QUOTED_IDENTIFIER ON;
DECLARE @r int;
INSERT dbo.RetentionRules (Name, BusinessReason, Priority, IsActive, TargetSegment, ReasonKind, IsSystemDefault)
VALUES (N'Big spender gone quiet', N'High lifetime value customers are worth a call early.', 15, 1, N'At risk', NULL, 0);
SET @r = SCOPE_IDENTITY();
-- group 1: LTV >= 30000 AND more than 60 days; group 2: exactly 1 receipt AND more than 400 days (OR across groups)
INSERT dbo.RetentionRuleConditions (RuleId, LogicalGroup, Metric, Operator, ThresholdValue, CompareToSetting)
VALUES (@r, 1, N'LifetimeValue', N'GTE', 30000, NULL), (@r, 1, N'DaysSinceLastPurchase', N'GT', 60, NULL),
       (@r, 2, N'ReceiptsCount', N'EQ', 1, NULL), (@r, 2, N'DaysSinceLastPurchase', N'GT', 400, NULL);
SELECT CONCAT('expected|', COUNT(*)) FROM dbo.vw_CustomerRisk WHERE (LifetimeValue >= 30000 AND DaysSinceLast > 60) OR (Receipts = 1 AND DaysSinceLast > 400);
SELECT CONCAT('reasonHasName|', COUNT(*)) FROM dbo.vw_CustomerRisk WHERE Reasons LIKE N'%Big spender gone quiet%';
SELECT CONCAT('winnerCustom|', COUNT(*)) FROM dbo.vw_CustomerRisk WHERE MatchedRuleId = @r;
SELECT CONCAT('winnerHigherPriority|', COUNT(*)) FROM dbo.vw_CustomerRisk WHERE MatchedRuleId <> @r AND Reasons LIKE N'%Big spender gone quiet%';
SELECT CONCAT('customSegmentWrong|', COUNT(*)) FROM dbo.vw_CustomerRisk WHERE MatchedRuleId = @r AND Segment <> N'At risk';
UPDATE dbo.RetentionRules SET IsActive = 0 WHERE IsSystemDefault = 1 AND TargetSegment = N'Lost';
SELECT CONCAT('lostWithLostRuleOff|', COUNT(*)) FROM dbo.vw_CustomerRisk WHERE Segment = N'Lost';
UPDATE dbo.RetentionRules SET IsActive = 1 WHERE IsSystemDefault = 1 AND TargetSegment = N'Lost';
UPDATE dbo.RetentionRules SET IsActive = 0 WHERE RuleId = @r;
SELECT CONCAT('reasonWhenOff|', COUNT(*)) FROM dbo.vw_CustomerRisk WHERE Reasons LIKE N'%Big spender gone quiet%';
DELETE dbo.RetentionRules WHERE RuleId = @r;
SELECT CONCAT('conditionsLeft|', COUNT(*)) FROM dbo.RetentionRuleConditions WHERE RuleId = @r;
