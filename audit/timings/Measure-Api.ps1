<#
  Audit step C1: API timings on localhost (the API still talks to the remote MonsterASP databases).
  Read-only: GET requests plus sign-in (sign-in itself updates AspNetUsers.LastSignInAt, as every sign-in does).
  - Signs in as a demo user (password read from Aperture.api\appsettings.Development.json, never printed).
  - Runs every request $Runs times, one at a time. Run 1 is cold when the API was restarted just before.
  - If -ApiLog points at the API's console log, it reads each request's statement count from the API's request line
    ("GET /tenant/... 200 1234 ms 5 stmts", RequestTimingMiddleware, revision task 4.1; master and tenant statements both count)
    and adds up the durations EF Core logs for those statements ("Executed DbCommand (Nms)").
  - Then runs Home's ten former requests together, as the client did before revision task 4.4, $Runs times (wall time only).
  - Saves GET /tenant/bi/summary for the last 12 months as bi-summary-baseline.json (the last run's answer).
  Usage: powershell -ExecutionPolicy Bypass -File audit\timings\Measure-Api.ps1 [-Api https://localhost:7199/] [-User manager2] [-Runs 5] [-ApiLog <path>]
#>
param([string]$Api = 'https://localhost:7199/', [string]$User = 'manager2', [int]$Runs = 5, [string]$ApiLog = '', [string]$Out = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$app = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$seed = (Get-Content (Join-Path $app 'Aperture.api\appsettings.Development.json') -Raw | ConvertFrom-Json).SeedUsers | Where-Object { $_.Username -eq $User } | Select-Object -First 1
if (-not $seed) { throw "No seed user $User" }
$http = New-Object System.Net.Http.HttpClient
$http.BaseAddress = [Uri]$Api
$http.Timeout = [TimeSpan]::FromSeconds(300)
$utf8 = New-Object System.Text.UTF8Encoding($false)

# the dates the client uses (HomeView.LoadNumbersAsync, SalesView's default "This month", DashboardView's "Last 12 months")
$today = (Get-Date).Date
$monthStart = Get-Date -Year $today.Year -Month $today.Month -Day 1
$lastStart = $monthStart.AddMonths(-1)
$lastEnd = $monthStart.AddDays(-1)
$biFrom = $today.AddMonths(-12).AddDays(1)
function D($d) { $d.ToString('yyyy-MM-dd') }

$requests = @(
    # since revision task 4.4 the client sends these two instead of Home's ten and the shell's counts (first: run 1 is Home's cold load)
    @{ Name = 'Home: one request (tenant/home)';       Path = "tenant/home" },
    @{ Name = 'Shell: counts only (follow-ups)';       Path = "tenant/follow-ups?countsOnly=true" },
    @{ Name = 'Home: sales this month (total)';        Path = "tenant/sales?page=1&size=1&from=$(D $monthStart)&status=Recorded" },
    @{ Name = 'Home: sales last month (total)';        Path = "tenant/sales?page=1&size=1&from=$(D $lastStart)&to=$(D $lastEnd)&status=Recorded" },
    @{ Name = 'Home: new customers this month';        Path = "tenant/customers?page=1&size=1&addedFrom=$(D $monthStart)&includeInactive=true" },
    @{ Name = 'Home: new customers last month';        Path = "tenant/customers?page=1&size=1&addedFrom=$(D $lastStart)&addedTo=$(D $lastEnd)&includeInactive=true" },
    @{ Name = 'Home: open complaints';                 Path = "tenant/complaints?page=1&size=1&openOnly=true" },
    @{ Name = 'Home: waiting for stock';               Path = "tenant/inquiries?page=1&size=1&status=Waiting%20for%20Stock" },
    @{ Name = 'Home: follow-ups counts (everyone, 1)'; Path = "tenant/follow-ups?scope=everyone&size=1" },
    @{ Name = 'Home: needs you today (everyone, 8)';   Path = "tenant/follow-ups?scope=everyone&size=8" },
    @{ Name = "Home: today's sales";                   Path = "tenant/sales?page=1&size=8&from=$(D $today)&to=$(D $today)&status=Recorded" },
    @{ Name = 'Shell: sidebar counts (follow-ups, 1)'; Path = "tenant/follow-ups?size=1" },
    @{ Name = 'Offline cache: categories';             Path = "tenant/categories?page=1&size=100&includeInactive=false" },
    @{ Name = 'Offline cache: complaint types';        Path = "tenant/complaint-types?page=1&size=100&includeInactive=false" },
    @{ Name = 'Offline cache: custom fields';          Path = "tenant/custom-fields?page=1&size=100&includeInactive=false" },
    @{ Name = 'Offline cache: customers page 1 (100)'; Path = "tenant/customers?page=1&size=100" },
    @{ Name = 'Offline cache: customers page 2 (100)'; Path = "tenant/customers?page=2&size=100" },
    @{ Name = 'Offline cache: customers page 3 (100)'; Path = "tenant/customers?page=3&size=100" },
    @{ Name = 'Offline cache: availability (100)';     Path = "tenant/availability?page=1&size=100&includeServices=true" },
    @{ Name = 'Dashboard: bi/summary, last 12 months'; Path = "tenant/bi/summary?from=$(D $biFrom)&to=$(D $today)"; Save = 'bi-summary-baseline.json' },
    @{ Name = 'Customers list page 1 (25)';            Path = "tenant/customers?page=1&size=25" },
    @{ Name = 'Sales list page 1 (25), default This month'; Path = "tenant/sales?page=1&size=25&from=$(D $monthStart)&to=$(D $today)" },
    @{ Name = 'Sales list page 1 (25), no period';     Path = "tenant/sales?page=1&size=25" }
)
$homeBurst = $requests[2..11]   # the ten calls Home made before task 4.4, still answered by the API

# the statements each request ran (the API's request line) and the durations EF logged for each statement
function LogValues([string]$pattern, [int]$group) { if ($ApiLog -and (Test-Path $ApiLog)) { return @(Select-String -Path $ApiLog -Pattern $pattern | ForEach-Object { [int]$_.Matches[0].Groups[$group].Value }) } return @() }
$requestLine = '^\s*(GET|POST|PUT|PATCH|DELETE) \S+ \d+ \d+ ms (\d+) stmts'
$commandLine = 'Executed DbCommand \((\d+)ms\)'
$seenRequests = (LogValues $requestLine 2).Count
$seenCommands = (LogValues $commandLine 1).Count

function NewSince([string]$pattern, [int]$group, [string]$seenName) {
    $all = LogValues $pattern $group
    $seenNow = Get-Variable -Name $seenName -Scope Script -ValueOnly
    $new = if ($all.Count -gt $seenNow) { $all[$seenNow..($all.Count - 1)] } else { @() }
    Set-Variable -Name $seenName -Scope Script -Value $all.Count
    return ,$new
}

function SqlSince {
    if (-not $ApiLog) { return @{ N = ''; Ms = '' } }
    Start-Sleep -Milliseconds 400   # the console logger writes on a background thread
    $statements = NewSince $requestLine 2 'seenRequests'
    $durations = NewSince $commandLine 1 'seenCommands'
    return @{ N = ($statements | Measure-Object -Sum).Sum; Ms = ($durations | Measure-Object -Sum).Sum }
}

function Send([string]$method, [string]$path, $body, [string]$token) {
    $req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::new($method), $path)
    $req.Headers.Accept.Add([System.Net.Http.Headers.MediaTypeWithQualityHeaderValue]::new('application/json'))
    if ($token) { $req.Headers.Authorization = [System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $token) }
    if ($body) { $req.Content = New-Object System.Net.Http.StringContent($body, $utf8, 'application/json') }
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $resp = $http.SendAsync($req).GetAwaiter().GetResult()
    $text = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $sw.Stop()
    return @{ Ms = $sw.Elapsed.TotalMilliseconds; Status = [int]$resp.StatusCode; Bytes = $utf8.GetByteCount($text); Text = $text }
}

$rows = New-Object System.Collections.Generic.List[object]
$loginBody = (@{ username = $seed.Username; password = $seed.Password } | ConvertTo-Json -Compress)
for ($run = 1; $run -le $Runs; $run++) {
    $null = SqlSince
    $r = Send 'POST' 'auth/login' $loginBody $null
    $sql = SqlSince
    if ($r.Status -ne 200) { throw "sign-in failed: $($r.Status)" }
    $token = ($r.Text | ConvertFrom-Json).token
    $rows.Add([pscustomobject]@{ Run = $run; Name = 'Sign in (POST auth/login)'; Path = 'auth/login'; Ms = [math]::Round($r.Ms); Status = $r.Status; Bytes = $r.Bytes; SqlStatements = $sql.N; SqlMsLogged = $sql.Ms })
    foreach ($q in $requests) {
        $r = Send 'GET' $q.Path $null $token
        $sql = SqlSince
        $rows.Add([pscustomobject]@{ Run = $run; Name = $q.Name; Path = $q.Path; Ms = [math]::Round($r.Ms); Status = $r.Status; Bytes = $r.Bytes; SqlStatements = $sql.N; SqlMsLogged = $sql.Ms })
        if ($q.Save -and $run -eq $Runs -and $r.Status -eq 200) { [IO.File]::WriteAllText((Join-Path $Out $q.Save), $r.Text, $utf8) }
    }
    # Home's ten requests together, as HomeView and the shell send them
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $tasks = foreach ($q in $homeBurst) {
        $m = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, $q.Path)
        $m.Headers.Authorization = [System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $token)
        $http.SendAsync($m)
    }
    [System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]$tasks)
    $sw.Stop()
    $sql = SqlSince
    $rows.Add([pscustomobject]@{ Run = $run; Name = "Home's 10 requests together (wall time)"; Path = '(parallel)'; Ms = [math]::Round($sw.Elapsed.TotalMilliseconds); Status = ($tasks | ForEach-Object { [int]$_.Result.StatusCode } | Sort-Object -Unique) -join '/'; Bytes = ''; SqlStatements = $sql.N; SqlMsLogged = $sql.Ms })
    Write-Host "run $run done"
}

$stamp = Get-Date -Format 'yyyy-MM-dd HH:mm'
$rows | Export-Csv -Path (Join-Path $Out 'api-timings-raw.csv') -NoTypeInformation -Encoding UTF8
$lines = @("API timings, $stamp, $Api, user $User (tenant from the token), $Runs runs; run 1 cold after an API restart", '',
    ('{0,-46} {1,7} {2,7} {3,7} {4,7} {5,9} {6,9} {7,9}' -f 'request', 'cold', 'min', 'median', 'max', 'warm med', 'SQL stmts', 'SQL ms'))
foreach ($g in ($rows | Group-Object Name)) {
    $ms = @($g.Group | Sort-Object Run | ForEach-Object { [double]$_.Ms })
    $s = @($ms | Sort-Object)
    $warm = @($ms[1..($ms.Count - 1)] | Sort-Object)
    $med = $s[[int][math]::Floor(($s.Count - 1) / 2)]
    $wmed = if ($warm.Count) { $warm[[int][math]::Floor(($warm.Count - 1) / 2)] } else { '' }
    $sqlN = ($g.Group | Select-Object -Last 1).SqlStatements
    $sqlMs = ($g.Group | Select-Object -Last 1).SqlMsLogged
    $lines += ('{0,-46} {1,7} {2,7} {3,7} {4,7} {5,9} {6,9} {7,9}' -f $g.Name, $ms[0], $s[0], $med, $s[-1], $wmed, $sqlN, $sqlMs)
}
$lines += ''
$lines += 'cold = run 1; min/median/max over all runs; warm med = median of runs 2..N; SQL stmts = statements the API counted for that request in the last run (master and tenant); SQL ms = the sum of their logged durations.'
$lines | Set-Content -Path (Join-Path $Out 'api-timings-summary.txt') -Encoding UTF8
$lines
