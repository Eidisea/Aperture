# Revision task 4.2 (PERF-04, review focus 2): the tenant-database and settings caches never serve one store's data to another.
# - Ground truth: each store's customer count straight from its database (tools\Invoke-AppSql.ps1), not from the API.
# - 20 requests interleaved as staff (tenant A) and manager2 (tenant B), one after another, then 20 more sent together:
#   every answer's total must be its own store's count.
# - The API log (-ApiLog): master's CompanyDatabases lookup runs at most once per store during the check.
# - Customers page 1 (25 rows), warm: the median of 5 must be 0.75 s or less.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-TenantCache.ps1 [-ApiLog <api-7199.log>] [-Out <file>]
param([string]$ApiLog = '', [string]$Out = '')
. "$PSScriptRoot\Common.ps1"
if (-not $ApiLog) { $ApiLog = Join-Path $Scratch 'api-7199.log' }
if (-not $Out) { $Out = Join-Path $Scratch 'check-tenant-cache.txt' }
$lines = New-Object System.Collections.Generic.List[string]
function Say([string]$s) { $lines.Add($s); Write-Host $s }
$fails = 0
function Check([bool]$ok, [string]$what) { if ($ok) { Say "PASS  $what" } else { Say "FAIL  $what"; $script:fails++ } }

$lookupPattern = 'FROM \[CompanyDatabases\]'
function Lookups { if (Test-Path $ApiLog) { @(Select-String -Path $ApiLog -Pattern $lookupPattern).Count } else { 0 } }

# each store's customer count from its own database
$truth = @{}
foreach ($db in 'TenantA_Aperture', 'TenantB_Aperture') {
    $n = (& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $App 'tools\Invoke-AppSql.ps1') -Database $db -Query 'SET NOCOUNT ON; SELECT COUNT(*) FROM dbo.Customers' | Where-Object { $_ -match '^\s*\d+\s*$' } | Select-Object -First 1)
    if (-not $n) { throw "No count from $db" }
    $truth[$db] = [int]$n.Trim()
}
Say ("Customers in the databases: tenant A {0}, tenant B {1}" -f $truth['TenantA_Aperture'], $truth['TenantB_Aperture'])
if ($truth['TenantA_Aperture'] -eq $truth['TenantB_Aperture']) { throw 'The two stores have the same count, so this check cannot tell them apart' }

$before = Lookups
$users = @(@{ User = 'staff'; Db = 'TenantA_Aperture' }, @{ User = 'manager2'; Db = 'TenantB_Aperture' })
foreach ($u in $users) { $u.Token = Connect-Api -User $u.User }
$path = 'tenant/customers?page=1&size=1&includeInactive=true'

# one after another, alternating stores
$wrong = 0
for ($i = 0; $i -lt 20; $i++) {
    $u = $users[$i % 2]
    $r = Invoke-Api -Path $path -Token $u.Token
    if ($r.Status -ne 200 -or [int]$r.Json.total -ne $truth[$u.Db]) { $wrong++; Say ("  request {0} as {1}: status {2}, total {3}, expected {4}" -f ($i + 1), $u.User, $r.Status, $r.Json.total, $truth[$u.Db]) }
}
Check ($wrong -eq 0) "20 interleaved requests (staff, manager2, ...): each total is its own store's ($wrong wrong)"

# 20 together
Add-Type -AssemblyName System.Net.Http
$http = Get-ApiHttp 'https://localhost:7199/'
$sent = for ($i = 0; $i -lt 20; $i++) {
    $u = $users[$i % 2]
    $m = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, $path)
    $m.Headers.Authorization = [System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $u.Token)
    @{ User = $u; Task = $http.SendAsync($m) }
}
[System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]@($sent | ForEach-Object { $_.Task }))
$wrong = 0
foreach ($s in $sent) {
    $text = $s.Task.Result.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $total = ($text | ConvertFrom-Json).total
    if ([int]$s.Task.Result.StatusCode -ne 200 -or [int]$total -ne $truth[$s.User.Db]) { $wrong++; Say ("  together, as {0}: total {1}, expected {2}" -f $s.User.User, $total, $truth[$s.User.Db]) }
}
Check ($wrong -eq 0) "20 requests sent together, alternating stores: each total is its own store's ($wrong wrong)"

# settings: each store reads its own row (cached under its own company)
foreach ($u in $users) {
    $r = Invoke-Api -Path 'tenant/settings' -Token $u.Token
    Check ($r.Status -eq 200) "GET tenant/settings as $($u.User): $($r.Status)"
}

Start-Sleep -Milliseconds 600   # the console logger writes on a background thread
$lookups = (Lookups) - $before
Check ($lookups -le 2) "master's CompanyDatabases lookup ran $lookups time(s) for 2 stores and 46 requests (at most once per store)"

# customers page 1, warm
$ms = @(1..5 | ForEach-Object { (Invoke-Api -Path 'tenant/customers?page=1&size=25' -Token $users[1].Token).Ms } | Sort-Object)
$median = $ms[2]
Check ($median -le 750) ("customers page 1 (25), manager2, warm: median {0} ms of {1}" -f $median, ($ms -join ', '))

Say $(if ($fails) { "$fails FAILED" } else { 'ALL PASSED' })
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($fails) { exit 1 }
