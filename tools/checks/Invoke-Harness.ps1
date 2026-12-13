# V-harness: builds tools\<Name> with -p:AppBin=<scratch>\build\client into <scratch>\harness\<Name>, copies the whole client build in
# and runs it with -HarnessArgs. Output goes to -Out (default <scratch>\harness-<Name>.txt). Exits 1 when a line starts with FAIL or CRASH.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Invoke-Harness.ps1 -Name r3beh [-HarnessArgs 150,<folder>] [-Out <file>]
param([Parameter(Mandatory)][string]$Name, [string[]]$HarnessArgs = @(), [string]$Out = '')
. "$PSScriptRoot\Common.ps1"
$proj = Get-ChildItem (Join-Path $App "tools\$Name") -Filter *.csproj | Select-Object -First 1
if (-not $proj) { throw "No project in tools\$Name" }
if (-not (Test-Path (Join-Path $ClientBuild 'Aperture CRM.exe'))) { throw "No client build in $ClientBuild (run Build-All.ps1 first)" }
# refuse a client build older than the newest client source: the harness would test old code
$clientExe = Get-Item (Join-Path $ClientBuild 'Aperture CRM.exe')
$newest = Get-ChildItem (Join-Path $App 'Aperture') -Recurse -Include *.cs, *.resx, *.csproj | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($newest -and $newest.LastWriteTime -gt $clientExe.LastWriteTime) { throw "Client build ($($clientExe.LastWriteTime)) is older than $($newest.Name) ($($newest.LastWriteTime)): run Build-All.ps1 first" }
if (-not $Out) { $Out = Join-Path $Scratch "harness-$Name.txt" }

$bin = Join-Path $Scratch "harness\$Name"
& dotnet build $proj.FullName -nologo -v q "-p:AppBin=$ClientBuild" -o $bin 2>&1 | Select-String ' error |Build succeeded|FAILED'
if ($LASTEXITCODE -ne 0) { throw "$Name did not build" }
Copy-Item (Join-Path $ClientBuild '*') $bin -Recurse -Force

$exe = Join-Path $bin ($proj.BaseName + '.exe')
# powershell -File passes "-HarnessArgs 150,<folder>" as one string: split it
if ($HarnessArgs.Count -eq 1 -and $HarnessArgs[0].Contains(',')) { $HarnessArgs = $HarnessArgs[0] -split ',' }
$argLine = ($HarnessArgs | ForEach-Object { '"' + $_ + '"' }) -join ' '
$sw = [Diagnostics.Stopwatch]::StartNew()
$start = @{ FilePath = $exe; WorkingDirectory = $bin; RedirectStandardOutput = $Out; NoNewWindow = $true; PassThru = $true; Wait = $true }
if ($argLine) { $start.ArgumentList = $argLine }
$p = Start-Process @start
Add-Content $Out ("exit {0} in {1:N0}s" -f $p.ExitCode, $sw.Elapsed.TotalSeconds) -Encoding utf8
$lines = Get-Content $Out -Encoding utf8
$bad = @($lines | Where-Object { $_ -match '^(FAIL|CRASH)' })
$lines | Select-Object -Last 40
"$Name : $(@($lines | Where-Object { $_ -match '^PASS' }).Count) PASS, $($bad.Count) FAIL (log $Out)"
if ($bad.Count) { exit 1 }
