# V-regress: copies the client build to tools\clientbuild\ (BehTest references it), builds tools\behtest to <scratch>\harness\behtest,
# copies the whole client build in (the SQLite provider DLLs are not copied by the build), runs it against the test API on 7199
# and writes the result to -Out. It signs in as tenant B staff (the demo store, which has sales up to the current month):
# the baseline is 19 of 19. With -User staff (tenant A, no December sales) "This month" fails, 18 of 19.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Invoke-Regression.ps1 [-Out <file>] [-User ana.lenslight]
param([string]$Out = '', [string]$User = 'ana.lenslight')
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'regression.txt' }
if (-not (Test-Path (Join-Path $ClientBuild 'Aperture CRM.exe'))) { throw "No client build in $ClientBuild (run Build-All.ps1 first)" }
if (-not (Test-Port 7199)) { throw "No test API on 7199 (run Start-TestApi.ps1 first)" }

Copy-Build $ClientBuild (Join-Path $App 'tools\clientbuild')
$bin = Join-Path $Scratch 'harness\behtest'
& dotnet build (Join-Path $App 'tools\behtest\BehTest.csproj') -nologo -v q -o $bin 2>&1 | Select-String ' error |Build succeeded|FAILED'
if ($LASTEXITCODE -ne 0) { throw "BehTest did not build" }
Copy-Item (Join-Path $ClientBuild '*') $bin -Recurse -Force

$sw = [Diagnostics.Stopwatch]::StartNew()
$p = Start-Process (Join-Path $bin 'BehTest.exe') -ArgumentList $User -WorkingDirectory $bin -RedirectStandardOutput $Out -NoNewWindow -PassThru -Wait
Add-Content $Out ("exit {0} in {1:N0}s" -f $p.ExitCode, $sw.Elapsed.TotalSeconds) -Encoding utf8
$lines = Get-Content $Out -Encoding utf8
$pass = @($lines | Where-Object { $_ -like 'PASS*' }).Count
$fail = @($lines | Where-Object { $_ -like 'FAIL*' -or $_ -like 'CRASH*' })
$fail | ForEach-Object { "  $_" }
"Regression: $pass of $($pass + $fail.Count) passed (log $Out)"
