# Revision task 4.6 (PERF-06, PERF-18, PERF-21): start-up, sign-in and the first Home after a restart.
# Restarts the test API on -Port (only a test API that Start-TestApi.ps1 started; never 7117), then:
# - the time from the process start to "Now listening" in the API log (target 2 s, PERF-18), and to its first HTTPS answer;
# - sign-in as manager2: the first one after the start (-Wait s after the API answers, default 0; the sign-in screen's typing time), then the median of 5, and the statements per sign-in from the API log (target 0.9 s, PERF-21);
# - Home: the first GET tenant/home after that first sign-in (cold; -Pause ms later, default 0, the worst case) against the median of 5 later
#   ones (warm); target within about 1 s (PERF-06).
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-Startup.ps1 [-Port 7199] [-Source <build folder>] [-Wait <s>] [-Pause <ms>] [-Out <file>]
param([int]$Port = 7199, [string]$Source = '', [int]$Wait = 0, [int]$Pause = 0, [string]$Out = '')
. "$PSScriptRoot\Common.ps1"
if ($Port -eq 7117) { throw "7117 is the user's own API port" }
if (-not $Out) { $Out = Join-Path $Scratch "check-startup-$Port.txt" }
$api = "https://localhost:$Port/"
$lines = New-Object System.Collections.Generic.List[string]
function Say([string]$s) { $lines.Add($s); Write-Host $s }
$fails = 0
function Check([bool]$ok, [string]$what) { if ($ok) { Say "PASS  $what" } else { Say "FAIL  $what"; $script:fails++ } }
function Median([int[]]$ms) { $s = @($ms | Sort-Object); $s[[int][math]::Floor($s.Count / 2)] }
function SignIn {
    $settings = Join-Path $App 'Aperture.api\appsettings.Development.json'
    $seed = (Get-Content $settings -Raw | ConvertFrom-Json).SeedUsers | Where-Object { $_.Username -eq 'manager2' } | Select-Object -First 1
    $r = Invoke-Api -Method POST -Path 'auth/login' -Body @{ username = $seed.Username; password = $seed.Password } -Api $api
    if ($r.Status -ne 200) { throw "Sign-in answered $($r.Status)" }
    @{ Token = $r.Json.token; Ms = $r.Ms }
}
function Home([string]$token) {
    $r = Invoke-Api -Path 'tenant/home' -Token $token -Api $api
    if ($r.Status -ne 200) { throw "GET tenant/home answered $($r.Status)$(if ($r.Json.title) { ': ' + $r.Json.title })" }
    $r.Ms
}

& "$PSScriptRoot\Stop-TestApi.ps1" -Port $Port | Out-Null
$startArgs = @{ Port = $Port }; if ($Source) { $startArgs.Source = $Source }
& "$PSScriptRoot\Start-TestApi.ps1" @startArgs | Out-Null
$ready = [int](Get-Content (Join-Path $Scratch "api-$Port.ready-ms") -Raw).Trim()
$log = Join-Path $Scratch "api-$Port.log"
$started = [datetime]::Parse((Get-Content (Join-Path $Scratch "api-$Port.started") -Raw).Trim(), $null, 'RoundtripKind')
$stamp = Get-Content $log | Select-String '^(\d\d:\d\d:\d\d\.\d{3}) info: Microsoft\.Hosting\.Lifetime\[14\]' | Select-Object -First 1
$at = $started.Date + [datetime]::ParseExact($stamp.Matches[0].Groups[1].Value, 'HH:mm:ss.fff', $null).TimeOfDay
if ($at -lt $started.AddSeconds(-1)) { $at = $at.AddDays(1) }
$listening = [math]::Round(($at - $started).TotalMilliseconds)

if ($Wait) { Start-Sleep -Seconds $Wait }
$first = SignIn
if ($Pause) { Start-Sleep -Milliseconds $Pause }
$cold = Home $first.Token
$signIns = @(1..5 | ForEach-Object { (SignIn).Ms })
$t = (SignIn).Token
$warm = @(1..5 | ForEach-Object { Home $t })
Start-Sleep -Milliseconds 300
$stmts = @(Get-Content $log | Select-String 'POST /auth/login 200 \d+ ms (\d+) stmts' | ForEach-Object { [int]$_.Matches[0].Groups[1].Value })

Say ("API on {0}, {1}" -f $api, (Get-Date -Format 'yyyy-MM-dd HH:mm'))
Check ($listening -le 2000) ("listening {0} ms after start (target 2 s); first HTTPS answer {1} ms after start" -f $listening, $ready)
Say ("first sign-in, {1} s after the API answered: {0} ms" -f $first.Ms, $Wait)
$m = Median $signIns
Check ($m -le 900) ("sign-in median of 5: {0} ms ({1}) (target 0.9 s)" -f $m, ($signIns -join ', '))
Say ("statements per sign-in (API log): {0}" -f (($stmts | Select-Object -Unique) -join ', '))
$w = Median $warm
Check (($cold - $w) -le 1000) ("Home {4} ms after the first sign-in: {0} ms; warm median {1} ms ({2}); difference {3} ms (target about 1 s)" -f $cold, $w, ($warm -join ', '), ($cold - $w), $Pause)
Check ($cold -le 4000) ("Home cold {0} ms (target 4 s)" -f $cold)
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($fails) { "$fails FAILED (written to $Out)" } else { "all passed (written to $Out)" }
