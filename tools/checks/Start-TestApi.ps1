# V-api: starts a built API (default <scratch>\build\api) with ASPNETCORE_ENVIRONMENT=Development on https://localhost:<port>.
# Logs to <scratch>\api-<port>.log (stderr to api-<port>.err.log) and writes <scratch>\api-<port>.pid. Stop it with Stop-TestApi.ps1.
# Never use 7117: that is the user's own launch profile.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Start-TestApi.ps1 [-Port 7199] [-Source <build folder>]
param([int]$Port = 7199, [string]$Source = '')
. "$PSScriptRoot\Common.ps1"
if ($Port -eq 7117) { throw "7117 is the user's own API port; use 7199 or 7198" }
if (-not $Source) { $Source = Join-Path $Scratch 'build\api' }
if (-not (Test-Path (Join-Path $Source 'Aperture.api.exe'))) { throw "No API build in $Source (run Build-All.ps1 first)" }
if (Test-Port $Port) { throw "Something already listens on port $Port (Stop-TestApi.ps1 -Port $Port stops a test API)" }
# run from a copy, so Build-All can rebuild while this API runs
$run = Join-Path $Scratch "run-$Port"
Copy-Build $Source $run
$Source = $run
$exe = Join-Path $run 'Aperture.api.exe'

$log = Join-Path $Scratch "api-$Port.log"
$err = Join-Path $Scratch "api-$Port.err.log"
$keep = @{ ASPNETCORE_ENVIRONMENT = $env:ASPNETCORE_ENVIRONMENT; ASPNETCORE_URLS = $env:ASPNETCORE_URLS; Stamp = $env:Logging__Console__FormatterOptions__TimestampFormat; Formatter = $env:Logging__Console__FormatterName }
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = "https://localhost:$Port"
$env:Logging__Console__FormatterName = 'simple'   # with the line below: log lines carry the time (Check-Startup.ps1 reads "Now listening")
$env:Logging__Console__FormatterOptions__TimestampFormat = 'HH:mm:ss.fff '
try { $p = Start-Process $exe -WorkingDirectory $Source -RedirectStandardOutput $log -RedirectStandardError $err -WindowStyle Hidden -PassThru }
finally { $env:ASPNETCORE_ENVIRONMENT = $keep.ASPNETCORE_ENVIRONMENT; $env:ASPNETCORE_URLS = $keep.ASPNETCORE_URLS; $env:Logging__Console__FormatterOptions__TimestampFormat = $keep.Stamp; $env:Logging__Console__FormatterName = $keep.Formatter }
Set-Content (Join-Path $Scratch "api-$Port.pid") "$($p.Id)|$exe" -Encoding utf8
Set-Content (Join-Path $Scratch "api-$Port.started") $p.StartTime.ToString('o') -Encoding ascii

# Ready when it answers anything over HTTPS. The time from the process start to that first answer goes to api-<port>.ready-ms (PERF-18).
$started = [Diagnostics.Stopwatch]::StartNew()
$until = (Get-Date).AddSeconds(120)
while ((Get-Date) -lt $until) {
    if ($p.HasExited) { Get-Content $err -Tail 20; throw "The API exited with code $($p.ExitCode) (log $log)" }
    try {
        $null = Invoke-Api -Path '/' -Api "https://localhost:$Port/"
        $ms = [math]::Round($started.Elapsed.TotalMilliseconds)
        Set-Content (Join-Path $Scratch "api-$Port.ready-ms") $ms -Encoding ascii
        "API on https://localhost:$Port (pid $($p.Id)), answering $ms ms after start, log $log"; exit 0
    }
    catch { Start-Sleep -Milliseconds 100 }
}
throw "The API did not answer on port $Port within 120 s (log $log)"
