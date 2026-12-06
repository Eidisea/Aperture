<#
  Audit step C2: the network floor to the tenant database (read-only, SELECT 1 only).
  Runs through tools\Invoke-AppSql.ps1, so no password is printed.
  - floor-1.sql:  one batch  (process start + connect + TLS + login + 1 round trip)
  - floor-21.sql: 21 batches (the same + 20 more round trips; each GO is its own round trip)
  (21-batch time - 1-batch time) / 20 = one round trip on an open connection.
  Usage: powershell -ExecutionPolicy Bypass -File audit\timings\Measure-NetworkFloor.ps1 [-Database TenantB_Aperture] [-Runs 5]
#>
param([string]$Database = 'TenantB_Aperture', [int]$Runs = 5)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$app = Split-Path (Split-Path $here -Parent) -Parent
$sql = Join-Path $app 'tools\Invoke-AppSql.ps1'
$one = Join-Path $env:TEMP 'aperture-audit-floor-1.sql'
$many = Join-Path $env:TEMP 'aperture-audit-floor-21.sql'
Set-Content -Path $one -Value "SELECT 1;" -Encoding ascii
Set-Content -Path $many -Value ((1..21 | ForEach-Object { "SELECT 1;`r`nGO" }) -join "`r`n") -Encoding ascii

function Measure-File([string]$file) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $null = & powershell -NoProfile -ExecutionPolicy Bypass -File $sql -Database $Database -File $file
    $sw.Stop()
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed ($LASTEXITCODE)" }
    return $sw.Elapsed.TotalMilliseconds
}

$rows = @()
for ($i = 1; $i -le $Runs; $i++) {
    $a = Measure-File $one
    $b = Measure-File $many
    $rows += [pscustomobject]@{ Run = $i; OneBatchMs = [math]::Round($a); TwentyOneBatchesMs = [math]::Round($b); PerRoundTripMs = [math]::Round(($b - $a) / 20, 1) }
}
Remove-Item $one, $many -ErrorAction SilentlyContinue
$rows | Format-Table -AutoSize | Out-String -Width 200
function Stat($values) { $s = $values | Sort-Object; "min {0}, median {1}, max {2}" -f $s[0], $s[[int][math]::Floor(($s.Count - 1) / 2)], $s[-1] }
"database: $Database, runs: $Runs, $(Get-Date -Format 'yyyy-MM-dd HH:mm')"
"one batch (connect + login + 1 round trip): " + (Stat ($rows | ForEach-Object OneBatchMs))
"one round trip on an open connection:       " + (Stat ($rows | ForEach-Object PerRoundTripMs))
