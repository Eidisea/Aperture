# Revision task 4.4 (PERF-12): how long a 2-line sale takes to save, and how many SQL statements it sends.
# Records -Runs sales as manager2 (tenant B) for customer 1, each with two service lines (no stock moves), under receipt numbers
# PERF44-<time>-<n>, checks each comes back with its two lines in order, then removes them with
# Aperture.infrastructure\Database\Maintenance\Cleanup_TenantB_Phase4SaleTiming.sql (which prints the rows first). Only for a test API on localhost.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Time-Sale.ps1 [-Api https://localhost:7199/] [-Runs 3] [-ApiLog <api log>] [-Out <file>]
param([string]$Api = 'https://localhost:7199/', [int]$Runs = 3, [string]$ApiLog = '', [string]$Out = '')
. "$PSScriptRoot\Common.ps1"
$port = ([Uri]$Api).Port
if (-not $ApiLog) { $ApiLog = Join-Path $Scratch "api-$port.log" }
if (-not $Out) { $Out = Join-Path $Scratch "time-sale-$port.txt" }
$lines = New-Object System.Collections.Generic.List[string]
function Say([string]$s) { $lines.Add($s); Write-Host $s }

$t = Connect-Api -User 'manager2' -Api $Api
$stamp = (Get-Date).ToString('HHmmss')
$ms = @()
try {
    foreach ($i in 1..$Runs) {
        $receipt = "PERF44-$stamp-$i"
        $before = if (Test-Path $ApiLog) { @(Get-Content $ApiLog).Count } else { 0 }
        $body = @{ customerId = 1; receiptNo = $receipt; paymentMethod = 'Cash'
            lines = @(@{ productId = 34; quantity = 1; amount = 1500 }, @{ productId = 35; quantity = 1; amount = 1800 }) }
        $r = Invoke-Api -Method POST -Path 'tenant/sales' -Body $body -Token $t -Api $Api
        if ($r.Status -ne 201) { throw "POST tenant/sales answered $($r.Status)$(if ($r.Json.title) { ': ' + $r.Json.title })" }
        Start-Sleep -Milliseconds 600   # the console logger writes on a background thread
        $line = (Get-Content $ApiLog | Select-Object -Skip $before | Select-String -Pattern 'POST /tenant/sales 201' | Select-Object -Last 1).Line
        $d = (Invoke-Api -Path "tenant/sales/$receipt" -Token $t -Api $Api).Json
        $order = (@($d.lines) | ForEach-Object { $_.productId }) -join ','
        Say ("{0}: {1} ms client; {2}; lines {3}" -f $receipt, $r.Ms, $(if ($line) { $line.Trim() } else { 'no request line' }), $order)
        if ($order -ne '34,35') { throw "$receipt came back with lines $order, expected 34,35" }
        $ms += $r.Ms
    }
}
finally {
    Say '--- removing the timing sales'
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $App 'tools\Invoke-AppSql.ps1') -Database TenantB_Aperture -Table `
        -File (Join-Path $App 'Aperture.infrastructure\Database\Maintenance\Cleanup_TenantB_Phase4SaleTiming.sql') | ForEach-Object { Say "  $_" }
}
$s = @($ms | Sort-Object)
Say ("2-line sale, manager2, on {0}: median {1} ms of {2}" -f $Api, $s[[int][math]::Floor($s.Count / 2)], ($ms -join ', '))
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
