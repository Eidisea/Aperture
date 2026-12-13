# V-build: builds domain, infrastructure, API and client (Debug) to <scratch>\build\<name>\, never into a project's bin.
# Prints each project's errors and warnings and fails on an error or on a warning not in $Allowed. -Release adds a Release client build.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Build-All.ps1 [-Release]
# Read its whole output: piping it into Select-Object -First N stops the script once N lines are out, so later projects never
# build. Each project's output is checked to be newer than the run's start, and the last line is BUILD OK only when all are.
param([switch]$Release)
. "$PSScriptRoot\Common.ps1"

# The warnings the baseline already had (audit\baseline\revision-start\README.md): code and file, not line.
# R4: CS8604 CustomerEndpoints.cs removed (CustomerEndpoints.cs deleted; Controllers\Tenant\CustomersController.cs has 0 warnings).
$Allowed = @('CS0618 ChartTheme.cs')

$projects = [ordered]@{
    domain = @('Aperture.domain\Aperture.domain.csproj', 'Debug')
    infra  = @('Aperture.infrastructure\Aperture.infrastructure.csproj', 'Debug')
    api    = @('Aperture.api\Aperture.api.csproj', 'Debug')
    client = @('Aperture\Aperture.csproj', 'Debug')
}
if ($Release) { $projects['client-release'] = @('Aperture\Aperture.csproj', 'Release') }

$failed = $false
$runStart = Get-Date
$outputs = @{ domain = 'Aperture.domain.dll'; infra = 'Aperture.infrastructure.dll'; api = 'Aperture.api.dll'; client = 'Aperture CRM.exe'; 'client-release' = 'Aperture CRM.exe' }
foreach ($name in $projects.Keys) {
    $proj, $cfg = $projects[$name]
    $outDir = Join-Path $Scratch "build\$name"
    $log = Join-Path $Scratch "build-$name.txt"
    $sw = [Diagnostics.Stopwatch]::StartNew()
    & dotnet build (Join-Path $App $proj) --no-incremental -c $cfg "-p:OutDir=$outDir" -nologo 2>&1 | Out-File $log -Encoding utf8
    $code = $LASTEXITCODE
    $lines = Get-Content $log
    $errors = @($lines | Where-Object { $_ -match ': error ' } | Sort-Object -Unique)
    $warnings = @($lines | ForEach-Object { if ($_ -match '([^\\/]+\.cs)\((\d+),\d+\): warning (\w+): ([^\[]*)') { "$($Matches[3]) $($Matches[1]):$($Matches[2]) $($Matches[4].Trim())" } } | Sort-Object -Unique)
    $new = @($warnings | Where-Object { $w = $_; -not ($Allowed | Where-Object { $w.StartsWith("${_}:") }) })
    "{0,-15} {1} errors, {2} warnings ({3} new), exit {4}, {5:N0} s, log {6}" -f $name, $errors.Count, $warnings.Count, $new.Count, $code, $sw.Elapsed.TotalSeconds, $log
    $errors | Select-Object -First 20 | ForEach-Object { "    ERROR $_" }
    $warnings | ForEach-Object { if ($new -contains $_) { "    NEW WARNING $_" } else { "    baseline warning $_" } }
    $built = Get-Item (Join-Path $outDir $outputs[$name]) -ErrorAction SilentlyContinue
    if (-not $built -or $built.LastWriteTime -lt $runStart) { "    STALE $name output $($outputs[$name]) was not rewritten by this build"; $failed = $true }
    if ($code -ne 0 -or $errors.Count -or $new.Count) { $failed = $true }
}
if ($failed) { "BUILD FAILED"; exit 1 } else { "BUILD OK" }
