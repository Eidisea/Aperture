# Phase 5 (LF-R4, LF-R5, LF-R6): Verifies /master/* routes, Master BI dashboard against MasterCrm SQL ground truth,
# SuperAdmin-only authorization (403 for AdminClient & Manager), input validation & mass-assignment hardening.
# Never suspends Tenants A, B, or C. Pass -TestTenantId / -TestTenantUser / -TestTenantPassword (used in Phase 6)
# to exercise live suspend -> 401 sign-in & /tenant guard -> reactivate -> 200 on a disposable test tenant.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-Master.ps1 [-Api https://localhost:7199/] [-Out <file>]
param(
    [string]$Api = 'https://localhost:7199/',
    [string]$Out = '',
    [int]$TestTenantId = 0,
    [string]$TestTenantUser = '',
    [string]$TestTenantPassword = ''
)
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'check-master.txt' }
$lines = New-Object System.Collections.Generic.List[string]
function Say([string]$s) { $lines.Add($s); Write-Host $s }
$fails = 0
function Check([bool]$ok, [string]$what) { if ($ok) { Say "PASS  $what" } else { Say "FAIL  $what"; $script:fails++ } }

function MasterSql([string]$q) {
    $res = & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $App 'tools\Invoke-AppSql.ps1') -Database 'MasterCrm' -Query "SET NOCOUNT ON; $q"
    if ($LASTEXITCODE -ne 0) { throw "MasterCrm SQL query failed" }
    ($res | Where-Object { $_ -and $_.Trim() -ne '' } | Select-Object -First 1).Trim()
}

$tokSuper = Connect-Api -User 'superadmin' -Api $Api
$tokAdminA = Connect-Api -User 'admin' -Api $Api
$tokAdminC = Connect-Api -User 'aperture.admin' -Api $Api
$tokMgrC = Connect-Api -User 'manager.main' -Api $Api

# 1. Non-SuperAdmin callers get 403 on all /master/* endpoints
$masterRoutes = @(
    @{ M = 'GET';  P = 'master/plans'; B = $null },
    @{ M = 'GET';  P = 'master/tenants'; B = $null },
    @{ M = 'GET';  P = 'master/tenants/1'; B = $null },
    @{ M = 'GET';  P = 'master/dashboard'; B = $null },
    @{ M = 'PUT';  P = 'master/tenants/1/plan'; B = @{ planCode = 'BASIC' } },
    @{ M = 'PUT';  P = 'master/tenants/1/subscription'; B = @{ subscriptionStart = '2026-11-19'; subscriptionEnd = '2027-11-19' } },
    @{ M = 'POST'; P = 'master/tenants/1/suspend'; B = $null },
    @{ M = 'POST'; P = 'master/tenants/1/reactivate'; B = $null }
)
$bad403 = @()
foreach ($tokEntry in @(@{ N = 'admin'; T = $tokAdminA }, @{ N = 'aperture.admin'; T = $tokAdminC }, @{ N = 'manager.main'; T = $tokMgrC })) {
    foreach ($rt in $masterRoutes) {
        $r = Invoke-Api -Method $rt.M -Path $rt.P -Body $rt.B -Token $tokEntry.T -Api $Api
        if ($r.Status -ne 403) { $bad403 += "$($tokEntry.N) $($rt.M) $($rt.P)=$($r.Status)" }
    }
}
Check ($bad403.Count -eq 0) ("Non-SuperAdmin users get 403 on all $($masterRoutes.Count) /master/* routes (24 checks)" + $(if ($bad403) { " failed: $($bad403 -join ', ')" } else { '' }))

# 2. Ground truth from MasterCrm SQL
$sqlPlans = [int](MasterSql "SELECT COUNT(*) FROM dbo.Plans")
$sqlTotal = [int](MasterSql "SELECT COUNT(*) FROM dbo.Companies")
$sqlActive = [int](MasterSql "DECLARE @T date = CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'Singapore Standard Time' AS date); SELECT COUNT(*) FROM dbo.Companies WHERE IsActive = 1 AND Status = 'Active' AND CAST(SubscriptionEnd AS date) >= @T")
$sqlExpiring = [int](MasterSql "DECLARE @T date = CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'Singapore Standard Time' AS date); SELECT COUNT(*) FROM dbo.Companies WHERE IsActive = 1 AND Status = 'Active' AND CAST(SubscriptionEnd AS date) >= @T AND CAST(SubscriptionEnd AS date) <= DATEADD(day, 30, @T)")
$sqlRev = [decimal](MasterSql "DECLARE @T date = CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'Singapore Standard Time' AS date); SELECT ISNULL(SUM(p.MonthlyFee), 0) FROM dbo.Companies c JOIN dbo.Plans p ON p.PlanCode = c.PlanCode WHERE c.IsActive = 1 AND c.Status = 'Active' AND CAST(c.SubscriptionEnd AS date) >= @T")
$sqlUsersC = [int](MasterSql "SELECT COUNT(*) FROM dbo.AspNetUsers WHERE CompanyId = 3 AND IsActive = 1")
$sqlDbC = MasterSql "SELECT TOP (1) DatabaseName FROM dbo.CompanyDatabases WHERE CompanyId = 3 ORDER BY IsActive DESC, CompanyDatabaseId"

# 3. GET /master/plans
$rPlans = Invoke-Api -Path 'master/plans' -Token $tokSuper -Api $Api
Check ($rPlans.Status -eq 200 -and @($rPlans.Json).Count -eq $sqlPlans) "GET /master/plans returns $sqlPlans plans"

# 4. GET /master/tenants (list, filters, sort, 400 on bad sortBy)
$rTenants = Invoke-Api -Path 'master/tenants' -Token $tokSuper -Api $Api
Check ($rTenants.Status -eq 200 -and $rTenants.Json.total -eq $sqlTotal) "GET /master/tenants total matches MasterCrm SQL ($($rTenants.Json.total) == $sqlTotal)"

$rPrem = Invoke-Api -Path 'master/tenants?plan=PREMIUM' -Token $tokSuper -Api $Api
Check ($rPrem.Status -eq 200 -and $rPrem.Json.total -ge 1 -and $rPrem.Json.items[0].companyCode -eq 'COMP003') "GET /master/tenants?plan=PREMIUM filters to COMP003"

$rQ = Invoke-Api -Path 'master/tenants?q=Shutter' -Token $tokSuper -Api $Api
Check ($rQ.Status -eq 200 -and $rQ.Json.total -eq 1 -and $rQ.Json.items[0].companyCode -eq 'COMP001') "GET /master/tenants?q=Shutter filters to COMP001"

$rSort = Invoke-Api -Path 'master/tenants?sortBy=companyCode&sortDir=desc' -Token $tokSuper -Api $Api
Check ($rSort.Status -eq 200 -and $rSort.Json.items[0].companyCode -ge $rSort.Json.items[$rSort.Json.items.Count - 1].companyCode) "GET /master/tenants?sortBy=companyCode&sortDir=desc ordered descending"

$rBadSort = Invoke-Api -Path 'master/tenants?sortBy=bogus' -Token $tokSuper -Api $Api
Check ($rBadSort.Status -eq 400 -and $rBadSort.Json.errors.sortBy) "GET /master/tenants?sortBy=bogus returns 400 with errors.sortBy"

# 5. GET /master/tenants/{id}
$rDetail3 = Invoke-Api -Path 'master/tenants/3' -Token $tokSuper -Api $Api
Check ($rDetail3.Status -eq 200 -and $rDetail3.Json.tenant.companyCode -eq 'COMP003' -and $rDetail3.Json.database.databaseName -eq $sqlDbC -and $rDetail3.Json.database.credentialKey -eq 'TenantC' -and $rDetail3.Json.activeUsers -eq $sqlUsersC) `
    "GET /master/tenants/3 returns COMP003, db=$sqlDbC (TenantC), activeUsers=$sqlUsersC"

$rDetail404 = Invoke-Api -Path 'master/tenants/99999' -Token $tokSuper -Api $Api
Check ($rDetail404.Status -eq 404) "GET /master/tenants/99999 returns 404"

# 6. GET /master/dashboard matches MasterCrm SQL ground truth (zero tenant DB connections)
$rDash = Invoke-Api -Path 'master/dashboard' -Token $tokSuper -Api $Api
$d = $rDash.Json
Check ($rDash.Status -eq 200 -and $d.totalTenants -eq $sqlTotal -and $d.activeTenants -eq $sqlActive -and $d.expiringWithin30Days -eq $sqlExpiring -and $d.expiredOrSuspended -eq ($sqlTotal - $sqlActive)) `
    "GET /master/dashboard tenant counts match MasterCrm SQL (total=$($d.totalTenants), active=$($d.activeTenants), expiring=$($d.expiringWithin30Days), expiredOrSuspended=$($d.expiredOrSuspended))"
Check ([decimal]$d.monthlySubscriptionRevenue -eq $sqlRev) `
    "GET /master/dashboard monthlySubscriptionRevenue matches MasterCrm SQL ($($d.monthlySubscriptionRevenue) == $sqlRev)"
Check (@($d.byPlan).Count -eq $sqlPlans -and @($d.revenueLast12Months).Count -eq 12) `
    "GET /master/dashboard has $($d.byPlan.Count) plan rows and $($d.revenueLast12Months.Count) monthly revenue points"

# 7. Validation & mass-assignment hardening checks (no mutations to A, B, or C)
$rBadPlan = Invoke-Api -Method PUT -Path 'master/tenants/1/plan' -Body @{ planCode = 'INVALID_PLAN' } -Token $tokSuper -Api $Api
Check ($rBadPlan.Status -eq 400 -and $rBadPlan.Json.errors.planCode) "PUT /master/tenants/1/plan rejects unknown plan with 400 errors.planCode"

$rBadDates = Invoke-Api -Method PUT -Path 'master/tenants/1/subscription' -Body @{ subscriptionStart = '2027-01-01'; subscriptionEnd = '2026-01-01' } -Token $tokSuper -Api $Api
Check ($rBadDates.Status -eq 400 -and $rBadDates.Json.errors.subscriptionEnd) "PUT /master/tenants/1/subscription rejects end < start with 400 errors.subscriptionEnd"

$rSusp404 = Invoke-Api -Method POST -Path 'master/tenants/99999/suspend' -Token $tokSuper -Api $Api
Check ($rSusp404.Status -eq 404) "POST /master/tenants/99999/suspend returns 404"

$rFndBadPlan = Invoke-Api -Method POST -Path 'companies' -Body @{ companyCode = 'BAD99'; companyName = 'Bad Plan Co'; planCode = 'NOPE' } -Token $tokSuper -Api $Api
Check ($rFndBadPlan.Status -eq 400 -and $rFndBadPlan.Json.errors.planCode) "POST /companies validates DTO and rejects invalid planCode (400)"

$rFndBadDb = Invoke-Api -Method POST -Path 'company-databases' -Body @{ companyId = 99999; serverName = 's'; databaseName = 'd'; credentialKey = 'k' } -Token $tokSuper -Api $Api
Check ($rFndBadDb.Status -eq 404 -and $rFndBadDb.Json.errors.companyId) "POST /company-databases validates CompanyId exists (404)"

# 8. Optional live suspend / 401 guard / reactivate test (ONLY on a disposable test tenant, never A/B/C)
if ($TestTenantId -gt 3 -and $TestTenantUser -and $TestTenantPassword) {
    $loginBefore = Invoke-Api -Method POST -Path 'auth/login' -Body @{ username = $TestTenantUser; password = $TestTenantPassword } -Api $Api
    Check ($loginBefore.Status -eq 200) "Test tenant $TestTenantId signs in before suspend (200)"
    $tokTest = $loginBefore.Json.token

    $rSusp = Invoke-Api -Method POST -Path "master/tenants/$TestTenantId/suspend" -Token $tokSuper -Api $Api
    Check ($rSusp.Status -eq 200 -and $rSusp.Json.tenant.status -eq 'Suspended') "Suspend test tenant $TestTenantId -> Suspended"

    $loginBlocked = Invoke-Api -Method POST -Path 'auth/login' -Body @{ username = $TestTenantUser; password = $TestTenantPassword } -Api $Api
    Check ($loginBlocked.Status -eq 401) "Suspended test tenant sign-in blocked (401)"

    $tokenBlocked = Invoke-Api -Path 'tenant/home' -Token $tokTest -Api $Api
    Check ($tokenBlocked.Status -eq 401) "Suspended test tenant existing JWT blocked on /tenant/home (401)"

    $rReact = Invoke-Api -Method POST -Path "master/tenants/$TestTenantId/reactivate" -Token $tokSuper -Api $Api
    Check ($rReact.Status -eq 200 -and $rReact.Json.tenant.status -eq 'Active') "Reactivate test tenant $TestTenantId -> Active"

    $loginAfter = Invoke-Api -Method POST -Path 'auth/login' -Body @{ username = $TestTenantUser; password = $TestTenantPassword } -Api $Api
    $homeAfter = Invoke-Api -Path 'tenant/home' -Token $loginAfter.Json.token -Api $Api
    Check ($loginAfter.Status -eq 200 -and $homeAfter.Status -eq 200) "Reactivated test tenant signs in and accesses /tenant/home (200)"
}
else {
    Say "INFO  Live suspend/reactivate skipped (no disposable -TestTenantId passed; never suspends A, B, or C; exercised in Phase 6)."
}

Say $(if ($fails) { "$fails FAILED" } else { 'ALL PASSED' })
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($fails) { exit 1 }
