# Revision task 4.6 (PERF-11): how long a 20-item offline upload (POST tenant/sync) takes, and that it still behaves the same.
# As manager2 (tenant B): 4 contacts made offline, then 4 inquiries, 4 complaints, 4 feedback and 4 service sales (no stock moves)
# that point at those contacts by CustomerClientRowId. Then: the same batch again (every item a Duplicate with the same server id);
# a batch with one ClientRowId twice (the second a Duplicate of the first) and an item for a contact the server never got (Rejected).
# Contacts are named 'PERF46 ...'; Aperture.infrastructure\Database\Maintenance\Cleanup_TenantB_Phase4SyncTiming.sql removes them and what points at them
# (it prints the rows first). Only for a test API on localhost.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-Sync.ps1 [-Api https://localhost:7199/] [-ApiLog <api log>] [-Out <file>]
param([string]$Api = 'https://localhost:7199/', [string]$ApiLog = '', [string]$Out = '')
. "$PSScriptRoot\Common.ps1"
$port = ([Uri]$Api).Port
if (-not $ApiLog) { $ApiLog = Join-Path $Scratch "api-$port.log" }
if (-not $Out) { $Out = Join-Path $Scratch "check-sync-$port.txt" }
$lines = New-Object System.Collections.Generic.List[string]
$fails = 0
function Say([string]$s) { $lines.Add($s); Write-Host $s }
function Report([string]$what, [bool]$ok, [string]$detail = '') {
    if (-not $ok) { $script:fails++ }
    Say ("{0}  {1}{2}" -f $(if ($ok) { 'PASS' } else { 'FAIL' }), $what, $(if ($detail) { " ($detail)" }))
}
function Item([string]$kind, $payload, $contact = $null, [string]$id = '') {
    if (-not $id) { $id = [guid]::NewGuid().ToString() }
    $script:clock = $script:clock.AddSeconds(1)
    @{ clientRowId = $id; kind = $kind; createdAt = $script:clock.ToString('yyyy-MM-ddTHH:mm:ss'); customerClientRowId = $contact; payload = $payload }
}
function Send($items, [string]$label) {
    $before = if (Test-Path $ApiLog) { @(Get-Content $ApiLog).Count } else { 0 }
    $r = Invoke-Api -Method POST -Path 'tenant/sync' -Body @{ items = @($items) } -Token $script:t -Api $Api
    Start-Sleep -Milliseconds 600   # the console logger writes on a background thread
    $new = if (Test-Path $ApiLog) { @(Get-Content $ApiLog | Select-Object -Skip $before) } else { @() }
    $sql = @($new | Select-String -Pattern 'Executed DbCommand').Count
    Say ("{0}: HTTP {1}, {2} ms, {3} SQL statements (API log)" -f $label, $r.Status, $r.Ms, $sql)
    return @{ R = $r; Sql = $sql }
}
function New-UnusedMobile {
    for ($i = 0; $i -lt 10; $i++) {
        $m = '0999' + (Get-Random -Minimum 1000000 -Maximum 9999999)
        $r = Invoke-Api -Path "tenant/customers?page=1&size=1&search=$m&includeInactive=true" -Token $script:t -Api $Api
        if ($r.Status -eq 200 -and $r.Json.total -eq 0) { return $m }
    }
    throw 'No unused 0999 number found'
}
# kind|status|reason per item, in the order sent: what the reference and the new API must agree on
function Shape($results) { @($results | ForEach-Object { "$($_.kind)|$($_.status)|$($_.reason)" }) -join "`n" }

$t = Connect-Api -User 'manager2' -Api $Api
$stamp = (Get-Date).ToString('HHmmss')
$clock = (Get-Date).AddMinutes(-30)
$type = @((Invoke-Api -Path 'tenant/complaint-types' -Token $t -Api $Api).Json.items | Where-Object { $_.isActive -ne $false })[0].complaintTypeId
try {
    # 1. 20 items: 4 contacts, then what points at them
    $contacts = 1..4 | ForEach-Object { [guid]::NewGuid().ToString() }
    $items = @()
    foreach ($i in 0..3) { $items += Item 'contact' @{ customerName = "PERF46 $stamp $($i + 1)"; contactNumber = (New-UnusedMobile); fieldValues = @{} } $null $contacts[$i] }
    foreach ($i in 0..3) {
        $c = $contacts[$i]
        $items += Item 'inquiry' @{ customerId = 0; subject = "PERF46 question $($i + 1)"; channel = 'Walk-in' } $c
        $items += Item 'complaint' @{ customerId = 0; complaintTypeId = $type; priority = 'Medium'; details = "PERF46 complaint $($i + 1)" } $c
        $items += Item 'feedback' @{ customerId = 0; rating = 4; comment = "PERF46 feedback $($i + 1)" } $c
        $items += Item 'sale' @{ customerId = 0; receiptNo = "PERF46-$stamp-$($i + 1)"; paymentMethod = 'Cash'; lines = @(@{ productId = 34; quantity = 1; amount = 1500 }) } $c
    }
    $first = Send $items '20-item upload'
    $res = @($first.R.Json.results)
    Report '20-item upload within 10 s' ($first.R.Status -eq 200 -and $first.R.Ms -le 10000) "$($first.R.Ms) ms"
    Report 'all 20 accepted' ($first.R.Json.accepted -eq 20) "accepted $($first.R.Json.accepted), rejected $($first.R.Json.rejected)$(if ($first.R.Json.rejected) { ': ' + (($res | Where-Object status -eq 'Rejected' | ForEach-Object { $_.reason }) -join '; ') })"
    $ids = @{}; foreach ($x in $res) { $ids[$x.clientRowId] = $x.serverId }
    Report 'every accepted item has a server id' (@($res | Where-Object { -not $_.serverId }).Count -eq 0)
    $sales = @($res | Where-Object kind -eq 'sale')
    Report 'each sale keeps its receipt number' (@($sales | Where-Object { $_.receiptNo -notlike "PERF46-$stamp-*" }).Count -eq 0) (($sales | ForEach-Object { $_.receiptNo }) -join ', ')
    # the rows point at the contacts saved in the same batch
    $cust = @($res | Where-Object kind -eq 'contact')
    $d = (Invoke-Api -Path "tenant/customers/$($cust[0].serverId)" -Token $t -Api $Api).Json
    $hist = @($d.history.items)
    Report 'the first contact has its inquiry, complaint, feedback and sale' (@($hist | Where-Object { $_.kind -in 'Inquiry', 'Complaint', 'Feedback' }).Count -ge 3 -and $d.salesCount -eq 1) "history $($hist.Count) entries, sales $($d.salesCount)"

    # 2. the same batch again: nothing new, the same rows
    $again = Send $items 'same 20 again'
    $res2 = @($again.R.Json.results)
    Report 'resent: 20 duplicates' ($again.R.Json.duplicates -eq 20) "duplicates $($again.R.Json.duplicates)"
    Report 'resent: the same server ids' (@($res2 | Where-Object { $ids[$_.clientRowId] -ne $_.serverId }).Count -eq 0)

    # 3. one ClientRowId twice in a batch; an item for a contact the server never got
    $c5 = [guid]::NewGuid().ToString(); $twice = [guid]::NewGuid().ToString()
    $odd = @(
        (Item 'contact' @{ customerName = "PERF46 $stamp 5"; contactNumber = (New-UnusedMobile); fieldValues = @{} } $null $c5),
        (Item 'feedback' @{ customerId = 0; rating = 5; comment = 'PERF46 twice' } $c5 $twice),
        (Item 'feedback' @{ customerId = 0; rating = 5; comment = 'PERF46 twice' } $c5 $twice),
        (Item 'inquiry' @{ customerId = 0; subject = 'PERF46 nobody'; channel = 'Phone' } ([guid]::NewGuid().ToString())))
    $third = Send $odd 'duplicate in one batch + unknown contact'
    $res3 = @($third.R.Json.results)
    Report 'same batch: the second copy is a Duplicate of the first' ($res3[1].status -eq 'Accepted' -and $res3[2].status -eq 'Duplicate' -and $res3[1].serverId -eq $res3[2].serverId) "$($res3[1].status) $($res3[1].serverId), $($res3[2].status) $($res3[2].serverId)"
    Report 'unknown contact: rejected' ($res3[3].status -eq 'Rejected') "$($res3[3].status): $($res3[3].reason)"

    Say '--- what each item came back as (compare with the reference API)'
    Shape $res | ForEach-Object { Say "  $_" }
    Shape $res2 | ForEach-Object { Say "  $_" }
    Shape $res3 | ForEach-Object { Say "  $_" }
}
finally {
    Say '--- removing the PERF46 rows'
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $App 'tools\Invoke-AppSql.ps1') -Database TenantB_Aperture -Table `
        -File (Join-Path $App 'Aperture.infrastructure\Database\Maintenance\Cleanup_TenantB_Phase4SyncTiming.sql') | ForEach-Object { Say "  $_" }
}
if ($fails) { Say "$fails FAILED" } else { Say 'sync checks passed' }
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($fails) { exit 1 }
