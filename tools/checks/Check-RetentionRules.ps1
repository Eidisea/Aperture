# Final round P6 (professor's note 2): proves the retention rules engine on a THROWAWAY LocalDB database, never a store's.
#  1. builds a tenant database up to the migration before P6 and loads retention-rules-seed.sql (600 synthetic customers);
#  2. snapshots vw_CustomerRisk (every column) under the default settings and under changed settings;
#  3. applies P6 and snapshots again: the four default rules must give IDENTICAL rows in both cases;
#  4. runs retention-rules-custom.sql: AND within a group, OR across groups, priority, reasons, switching a rule off, cascade;
#  5. times the view, reverts P6 (Down) and checks the old view comes back unchanged; drops the database.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-RetentionRules.ps1 [-Out <file>] [-Keep]
param([string]$Out = '', [switch]$Keep)
$ErrorActionPreference = 'Stop'
$App = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
Set-Location $App
$Before = '20261215121727_FinalP5JunctionsAndFixes'
$Instance = '(localdb)\MSSQLLocalDB'
$Db = 'ApertureRulesCheck_' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
$Cs = "Server=$Instance;Database=$Db;Trusted_Connection=True;TrustServerCertificate=True"
$Work = Join-Path ([IO.Path]::GetTempPath()) $Db
New-Item -ItemType Directory -Force $Work | Out-Null
$log = New-Object System.Collections.Generic.List[string]
$fails = 0
function Say([string]$s) { $log.Add($s); Write-Host $s }
function Check([bool]$ok, [string]$what) { if ($ok) { Say "  PASS  $what" } else { $script:fails++; Say "  FAIL  $what" } }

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
$Defaults = "SET NOCOUNT ON; UPDATE dbo.TenantSettings SET RecencyMultiplier = 1.5, LostMultiplier = 3.0, ComplaintTimeLimitDays = 7, LowRatingThreshold = 2.5, EngagementWindowDays = 60, RatingWindow = 3"
$Changed = "SET NOCOUNT ON; UPDATE dbo.TenantSettings SET RecencyMultiplier = 1.2, LostMultiplier = 2.0, ComplaintTimeLimitDays = 3, LowRatingThreshold = 3.5, EngagementWindowDays = 30, RatingWindow = 2"
function Snap([string]$name) { $f = Join-Path $Work "$name.txt"; Invoke-Sql -Query $SnapQuery -OutFile $f | Out-Null; return [IO.File]::ReadAllLines($f) }
function Same($a, $b) { return ($a.Count -eq $b.Count) -and (-not (Compare-Object $a $b -SyncWindow 0)) }
function Segments($rows) { ($rows | ForEach-Object { ($_ -split '\|')[1] } | Group-Object | Sort-Object Name | ForEach-Object { "$($_.Name) $($_.Count)" }) -join ', ' }

try {
    Say "== Check-RetentionRules  $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz')  database $Db on $Instance (throwaway)"
    Say '1) create the database up to the migration before P6 (dotnet ef builds the solution once)'
    Update-Db $Before
    Invoke-Sql -File (Join-Path $PSScriptRoot 'retention-rules-seed.sql') | Out-Null
    Invoke-Sql -Query $Defaults | Out-Null
    $oldDefault = Snap 'old-default'
    Invoke-Sql -Query $Changed | Out-Null
    $oldChanged = Snap 'old-changed'
    Invoke-Sql -Query $Defaults | Out-Null
    Say "   before P6, default settings: $($oldDefault.Count) customers ($(Segments $oldDefault))"
    Say "   before P6, changed settings: $($oldChanged.Count) customers ($(Segments $oldChanged))"

    Say '2) apply P6 (RetentionRules + rule-driven vw_CustomerRisk) and compare every column'
    Update-Db ''
    $newDefault = Snap 'new-default'
    Invoke-Sql -Query $Changed | Out-Null
    $newChanged = Snap 'new-changed'
    Invoke-Sql -Query $Defaults | Out-Null
    Check (Same $oldDefault $newDefault) "default settings: $($newDefault.Count) rows identical to the pre-P6 view"
    Check (Same $oldChanged $newChanged) "changed settings (rules read TenantSettings): $($newChanged.Count) rows identical"
    $rules = Invoke-Sql -Query "SET NOCOUNT ON; SELECT CONCAT(Priority,' ',Name,' -> ',TargetSegment) FROM dbo.RetentionRules ORDER BY Priority"
    Check (@($rules).Count -eq 4) "4 default rules seeded: $(@($rules) -join '; ')"
    $byRule = Invoke-Sql -Query "SET NOCOUNT ON; SELECT CONCAT(ISNULL(CAST(MatchedRuleId AS varchar(10)),'none'),' ',Segment,' ',COUNT(*)) FROM dbo.vw_CustomerRisk GROUP BY MatchedRuleId, Segment ORDER BY MatchedRuleId, Segment"
    Say "   winning rule per customer: $(@($byRule) -join '; ')"

    Say '3) custom rule behaviour'
    $kv = @{}
    foreach ($line in (Invoke-Sql -File (Join-Path $PSScriptRoot 'retention-rules-custom.sql'))) {
        if ($line -match '^(\w+)\|(-?\d+)$') { $kv[$Matches[1]] = [int]$Matches[2] }
    }
    Say "   $(($kv.GetEnumerator() | Sort-Object Name | ForEach-Object { "$($_.Name)=$($_.Value)" }) -join ', ')"
    Check ($kv.expected -gt 0 -and $kv.reasonHasName -eq $kv.expected) 'a custom rule (two OR groups of AND conditions) matches exactly the customers it describes, and its name joins their reasons'
    Check ($kv.winnerCustom + $kv.winnerHigherPriority -eq $kv.expected) 'the lowest Priority decides the segment when several rules match'
    Check ($kv.customSegmentWrong -eq 0) 'customers decided by the custom rule get its TargetSegment'
    Check ($kv.lostWithLostRuleOff -eq 0) 'switching the Lost rule off leaves no Lost customers'
    Check ($kv.reasonWhenOff -eq 0) 'a switched-off rule adds no reasons'
    Check ($kv.conditionsLeft -eq 0) 'deleting a rule deletes its conditions (cascade)'
    $back = Snap 'after-custom'
    Check (Same $oldDefault $back) 'after the custom rule is removed the view is back to the default result'

    Say '4) speed: three warm runs'
    $t = Invoke-Sql -Query "SET NOCOUNT ON; DECLARE @s datetime2, @i int = 0, @n int; DECLARE @ms TABLE (ms int); WHILE @i < 4 BEGIN SET @s = SYSDATETIME(); SELECT @n = COUNT(*) FROM dbo.vw_CustomerRisk WHERE Segment IN (N'At risk', N'Lost'); IF @i > 0 INSERT @ms VALUES (DATEDIFF(ms, @s, SYSDATETIME())); SET @i += 1; END; SELECT STRING_AGG(CAST(ms AS varchar(10)), ' ') FROM @ms"
    Say "   vw_CustomerRisk with rules (At risk + Lost count): $(@($t | Where-Object { $_ -notlike 'Warning:*' }) -join ' ') ms"

    Say '5) revert P6 (Down) and compare'
    Update-Db $Before
    $down = Snap 'down'
    Check (Same $oldDefault $down) 'Down restores the pre-P6 view: rows identical'
    $left = Invoke-Sql -Query "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.tables WHERE name LIKE N'RetentionRule%'"
    Check ([int]"$left".Trim() -eq 0) 'Down removes the rule tables'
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
