# Stops a test API that Start-TestApi.ps1 started on the port, and nothing else: the process must still be the exe the pid file names.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Stop-TestApi.ps1 -Port 7199
param([Parameter(Mandatory)][int]$Port)
. "$PSScriptRoot\Common.ps1"
$pidFile = Join-Path $Scratch "api-$Port.pid"
if (-not (Test-Path $pidFile)) { "No test API recorded on port $Port"; exit 0 }
$id, $exe = (Get-Content $pidFile -Raw).Trim() -split '\|', 2
$p = Get-Process -Id ([int]$id) -ErrorAction SilentlyContinue
if ($p -and $p.Path -eq $exe) { Stop-Process -Id $p.Id -Force; $p.WaitForExit(10000) | Out-Null; "Stopped the test API on port $Port (pid $id)" }
elseif ($p) { "pid $id is now another program ($($p.Path)); left alone" }
else { "The test API on port $Port had already stopped" }
Remove-Item $pidFile -Force
