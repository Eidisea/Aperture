# Final round P7 (professor's notes 6 and 7): proves the promotion and retention evidence on a THROWAWAY LocalDB database, never a store's.
#  1. builds a tenant database up to P6 and loads retention-rules-seed.sql (600 customers) and evidence-seed.sql (8 conversion cases);
#  2. applies P7: vw_CustomerRisk must not change; the backfill must convert exactly the expected past emails (last touch,
#     30-day window, no test mode, no failed sends, no voided purchases); constraint names, descriptions and triggers in place;
#  3. EvidenceHarness writes actions with the same evidence writer the repositories use: every rule condition is recorded with
#     the value seen and the threshold, and the value seen really passes the rule; every action has its context rows;
#  4. EvidenceHarness records sales for E7/E8 and stamps conversions twice: E7 converts once, E8 (outside the window) never;
#  5. evidence cannot be edited (trigger), deleting an action removes its evidence (cascade);
#  6. reverts P7 (Down) and re-applies it; drops the database.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-Evidence.ps1 [-Out <file>] [-Keep]
param([string]$Out = '', [switch]$Keep)
$ErrorActionPreference = 'Stop'
$App = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
Set-Location $App
$Before = '20261216034306_FinalP6RetentionRules'
$Instance = '(localdb)\MSSQLLocalDB'
$Db = 'ApertureEvidenceCheck_' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
$Cs = "Server=$Instance;Database=$Db;Trusted_Connection=True;TrustServerCertificate=True"
$Work = Join-Path ([IO.Path]::GetTempPath()) $Db
New-Item -ItemType Directory -Force $Work | Out-Null
$log = New-Object System.Collections.Generic.List[string]
$fails = 0
function Say([string]$s) { $log.Add($s); Write-Host $s }
function Check([bool]$ok, [string]$what) { if ($ok) { Say "  PASS  $what" } else { $script:fails++; Say "  FAIL  $what" } }
function One([string]$q) { return "$(Invoke-Sql -Query ("SET NOCOUNT ON; " + $q))".Trim() }
function Harness([string]$mode) {
    $prev = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
    $r = & dotnet (Join-Path $Work 'harness\EvidenceHarness.dll') $mode $Cs 2>&1
    $ErrorActionPreference = $prev
    if ($LASTEXITCODE -ne 0) { throw "EvidenceHarness $mode failed: $($r | Out-String)" }
    $kv = @{}; foreach ($l in $r) { if ("$l" -match '^(\w+)\|(.+)$') { $kv[$Matches[1]] = $Matches[2] } }; return $kv
}
function Invoke-Sql([string]$File, [string]$Query, [string]$OutFile) {
    $a = @('-S', $Instance, '-d', $Db, '-E', '-I', '-b', '-h', '-1', '-W', '-f', '65001')
    if ($File) { $a += @('-i', $File) } else { $a += @('-Q', $Query) }
    if ($OutFile) { $a += @('-o', $OutFile) }
    $r = & sqlcmd @a
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $r" }
    return $r
}
$script:Built = $false
function Update-Db([string]$Target) {
    $a = @('ef', 'database', 'update')
    if ($Target) { $a += $Target }
    $a += @('--context', 'TenantCrmDbContext', '--project', 'Aperture.infrastructure', '--startup-project', 'Aperture.api', '--connection', $Cs)
    if ($script:Built) { $a += '--no-build' }
    $r = & dotnet @a 2>&1
    $script:Built = $true
    if ($LASTEXITCODE -ne 0) { throw "dotnet ef database update $Target failed:`n$($r | Select-Object -Last 15 | Out-String)" }
}
$SnapQuery = "SET NOCOUNT ON; SELECT CONCAT(CustomerId,'|',Segment,'|',Reasons,'|',ExpectedCycleDays,'|',CycleSource,'|',DaysSinceLast,'|',CAST(Overdue AS int),'|',CAST(OpenComplaintPastLimit AS int),'|',RecentAvgRating,'|',LifetimeValue,'|',Receipts,'|',FirstSaleAt,'|',LastSaleAt) FROM dbo.vw_CustomerRisk ORDER BY CustomerId"
function Snap([string]$name) { $f = Join-Path $Work "$name.txt"; Invoke-Sql -Query $SnapQuery -OutFile $f | Out-Null; return [IO.File]::ReadAllLines($f) }
function Same($a, $b) { return ($a.Count -eq $b.Count) -and (-not (Compare-Object $a $b -SyncWindow 0)) }

$ConvQuery = "SELECT ISNULL(STRING_AGG(CONCAT(c.CustomerCode,'@',DATEDIFF(day, CAST(s.SentAt AS date), CAST(DATEADD(HOUR, 8, SYSUTCDATETIME()) AS date)),'->',r.ReceiptNo), ', ') WITHIN GROUP (ORDER BY c.CustomerCode, s.SentAt), '') FROM dbo.EmailSends s JOIN dbo.Customers c ON c.CustomerId = s.CustomerId LEFT JOIN dbo.Receipts r ON r.ReceiptId = s.ConvertedReceiptId WHERE s.ConvertedReceiptId IS NOT NULL"

try {
    Say "== Check-Evidence  $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz')  database $Db on $Instance (throwaway)"
    Say '0) build the harness'
    $b = & dotnet build (Join-Path $PSScriptRoot 'EvidenceHarness\EvidenceHarness.csproj') -nologo -v q "-p:OutDir=$(Join-Path $Work 'harness')\" 2>&1
    if ($LASTEXITCODE -ne 0) { throw "harness build failed: $($b | Select-Object -Last 10 | Out-String)" }
    $script:Built = $true

    Say '1) create the database up to P6 and load the synthetic data'
    Update-Db $Before
    Invoke-Sql -File (Join-Path $PSScriptRoot 'retention-rules-seed.sql') | Out-Null
    Invoke-Sql -File (Join-Path $PSScriptRoot 'evidence-seed.sql') | Out-Null
    $riskBefore = Snap 'risk-before'
    Say "   $($riskBefore.Count) customers in vw_CustomerRisk; $(One 'SELECT COUNT(*) FROM dbo.EmailSends') emails"

    Say '2) apply P7'
    Update-Db ''
    $riskAfter = Snap 'risk-after'
    Check (Same $riskBefore $riskAfter) "vw_CustomerRisk unchanged by P7 ($($riskAfter.Count) rows, every column)"
    $conv = One $ConvQuery
    Say "   converted by the backfill: $conv"
    Check ($conv -eq 'E1@20->E1-B, E4@15->E4-B') 'backfill: only E1 and the later of E4''s two emails (last touch); test mode, failed, voided and out-of-window left out'
    Check ((One "SELECT COUNT(*) FROM dbo.EmailSends WHERE ConvertedReceiptId IS NOT NULL AND (ConversionWindowDays <> 30 OR ConvertedAt IS NULL)") -eq '0') 'backfilled rows carry the 30-day window and a ConvertedAt'
    Check ((One "SELECT PromoConversionWindowDays FROM dbo.TenantSettings") -eq '30') 'TenantSettings.PromoConversionWindowDays defaults to 30'
    Check ((One "SELECT COUNT(*) FROM sys.default_constraints WHERE is_system_named = 1") -eq '0') 'no system-named default constraints left (all DF_<Table>_<Column>)'
    Check ((One "SELECT COUNT(*) FROM sys.triggers WHERE name IN (N'TR_RetentionActionEvidence_Frozen', N'TR_EmailSendEvidence_Frozen')") -eq '2') 'both frozen-evidence triggers exist'
    Check ((One "SELECT COUNT(*) FROM sys.extended_properties WHERE class = 1 AND minor_id = 0 AND name = N'MS_Description' AND major_id IN (OBJECT_ID(N'dbo.RetentionActionEvidence'), OBJECT_ID(N'dbo.EmailSendEvidence'))") -eq '2') 'both evidence tables have an MS_Description'

    Say '3) write actions through the evidence writer'
    $h = Harness 'actions'
    Say "   harness: $($h.actions) actions, $($h.evidenceRows) evidence rows"
    $byRule = Invoke-Sql -Query "SET NOCOUNT ON; SELECT CONCAT(ISNULL(CAST(a.TriggeredRuleId AS varchar(10)),'none'),': ',COUNT(DISTINCT a.ActionId),' actions, ',COUNT(e.EvidenceId),' rows') FROM dbo.RetentionActions a LEFT JOIN dbo.RetentionActionEvidence e ON e.ActionId = a.ActionId WHERE a.Justification = N'Evidence check action' GROUP BY a.TriggeredRuleId ORDER BY a.TriggeredRuleId"
    Say "   by rule: $(@($byRule) -join '; ')"
    Check ((One "SELECT COUNT(*) FROM dbo.RetentionActions a WHERE a.Justification = N'Evidence check action' AND a.TriggeredRuleId IS NOT NULL AND (SELECT COUNT(*) FROM dbo.RetentionActionEvidence e WHERE e.ActionId = a.ActionId AND e.EvidenceType = N'RuleCondition') <> (SELECT COUNT(*) FROM dbo.RetentionRuleConditions c WHERE c.RuleId = a.TriggeredRuleId)") -eq '0') 'every rule-matched action records one row per condition of its rule'
    $bad = One "SELECT COUNT(*) FROM dbo.RetentionActionEvidence e WHERE e.EvidenceType = N'RuleCondition' AND NOT (e.ObservedValue IS NOT NULL AND e.Threshold IS NOT NULL AND CASE e.Operator WHEN N'GT' THEN IIF(e.ObservedValue > e.Threshold, 1, 0) WHEN N'GTE' THEN IIF(e.ObservedValue >= e.Threshold, 1, 0) WHEN N'LT' THEN IIF(e.ObservedValue < e.Threshold, 1, 0) WHEN N'LTE' THEN IIF(e.ObservedValue <= e.Threshold, 1, 0) WHEN N'EQ' THEN IIF(e.ObservedValue = e.Threshold, 1, 0) WHEN N'NEQ' THEN IIF(e.ObservedValue <> e.Threshold, 1, 0) END = 1)"
    Check ($bad -eq '0') "every recorded condition: the value seen passes the rule's threshold ($bad failing)"
    Check ((One "SELECT COUNT(*) FROM dbo.RetentionActions a WHERE a.Justification = N'Evidence check action' AND (SELECT COUNT(*) FROM dbo.RetentionActionEvidence e WHERE e.ActionId = a.ActionId AND e.EvidenceType = N'Context' AND e.Metric = N'LifetimeValue') <> 1") -eq '0') 'every action records its lifetime value and band once'
    Check ((One "SELECT COUNT(*) FROM dbo.RetentionActions a WHERE a.Justification = N'Evidence check action' AND a.TriggeredRuleId IS NULL AND (EXISTS (SELECT 1 FROM dbo.RetentionActionEvidence e WHERE e.ActionId = a.ActionId AND e.EvidenceType = N'RuleCondition') OR NOT EXISTS (SELECT 1 FROM dbo.RetentionActionEvidence e WHERE e.ActionId = a.ActionId AND e.Metric = N'DaysSinceLastPurchase'))") -eq '0') 'actions no rule matched: no rule rows, but the days since the last purchase are recorded'
    Check ((One "SELECT COUNT(*) FROM dbo.RetentionActionEvidence e WHERE (e.SourceTable = N'Receipts' AND NOT EXISTS (SELECT 1 FROM dbo.Receipts r WHERE r.ReceiptId = e.SourceId)) OR (e.SourceTable = N'Complaints' AND NOT EXISTS (SELECT 1 FROM dbo.Complaints c WHERE c.ComplaintId = e.SourceId)) OR (e.SourceTable = N'Feedback' AND NOT EXISTS (SELECT 1 FROM dbo.Feedback f WHERE f.FeedbackId = e.SourceId)) OR LEN(e.Summary) = 0") -eq '0') 'every source row the evidence points to exists, and every row has a summary'
    $sample = Invoke-Sql -Query "SET NOCOUNT ON; SELECT TOP (3) CONCAT(e.EvidenceType,' ',e.Metric,': ',e.Summary) FROM dbo.RetentionActionEvidence e WHERE e.ActionId = (SELECT MIN(ActionId) FROM dbo.RetentionActionEvidence WHERE EvidenceType = N'RuleCondition' AND Metric = N'CycleRatio') ORDER BY e.EvidenceId"
    foreach ($s in @($sample)) { Say "   e.g. $s" }

    Say '4) conversions from new sales (stamped twice)'
    Harness 'stamp' | Out-Null
    $conv2 = One $ConvQuery
    Say "   converted now: $conv2"
    Check ($conv2 -eq 'E1@20->E1-B, E4@15->E4-B, E7@5->E7-T') 'E7 (email 5 days before the sale) converted once; E8 (40 days) not; stamping twice changed nothing'

    Say '5) evidence is frozen; cascade on delete'
    $blocked = $false
    try { Invoke-Sql -Query "UPDATE TOP (1) dbo.RetentionActionEvidence SET Summary = N'edited'" | Out-Null } catch { $blocked = "$_" -match 'cannot be edited' }
    Check $blocked 'editing a recorded fact is refused by TR_RetentionActionEvidence_Frozen'
    Invoke-Sql -Query "SET NOCOUNT ON; UPDATE TOP (1) dbo.RetentionActionEvidence SET RuleId = NULL WHERE RuleId IS NOT NULL" | Out-Null
    Say '   clearing RuleId (what a rule delete would do through SET NULL) is still allowed'
    $victim = One "SELECT MIN(ActionId) FROM dbo.RetentionActionEvidence"
    Invoke-Sql -Query "SET NOCOUNT ON; DELETE dbo.RetentionActions WHERE ActionId = $victim" | Out-Null
    Check ((One "SELECT COUNT(*) FROM dbo.RetentionActionEvidence WHERE ActionId = $victim") -eq '0') 'deleting an action deletes its evidence (cascade)'

    Say '6) revert P7 (Down), then apply it again'
    $riskPreDown = Snap 'risk-predown'
    Update-Db $Before
    Check ((One "SELECT COUNT(*) FROM sys.tables WHERE name IN (N'RetentionActionEvidence', N'EmailSendEvidence')") -eq '0') 'Down removes the evidence tables'
    Check ((One "SELECT COUNT(*) FROM sys.columns WHERE (object_id = OBJECT_ID(N'dbo.EmailSends') AND name LIKE N'Conver%') OR (object_id = OBJECT_ID(N'dbo.TenantSettings') AND name = N'PromoConversionWindowDays')") -eq '0') 'Down removes the conversion columns and the setting'
    $riskDown = Snap 'risk-down'
    Check (Same $riskPreDown $riskDown) 'vw_CustomerRisk unchanged after Down'
    Update-Db ''
    Check ((One $ConvQuery) -eq 'E1@20->E1-B, E4@15->E4-B, E7@5->E7-T') 're-applying P7 backfills the same conversions (E7 now counts, its sale exists)'
}
catch { $fails++; Say "  FAIL  $($_.Exception.Message)" }
finally {
    if (-not $Keep) {
        & sqlcmd -S $Instance -E -b -Q "IF DB_ID(N'$Db') IS NOT NULL BEGIN ALTER DATABASE [$Db] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$Db]; END" | Out-Null
        Say "   cleanup: dropped $Db"
        Remove-Item -Recurse -Force $Work -ErrorAction SilentlyContinue
    } else { Say "   kept $Db and $Work" }
}
Say $(if ($fails -eq 0) { 'RESULT: PASS' } else { "RESULT: FAIL ($fails)" })
if ($Out) { [IO.File]::WriteAllLines($Out, $log, (New-Object System.Text.UTF8Encoding($false))) }
exit $fails
