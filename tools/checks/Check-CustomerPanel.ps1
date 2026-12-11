# Revision task 4.6 (PERF-09): the customer panel in one request. Compares the new API (-New, default 7199) with a reference API on
# the build before (-Ref, default 7198), both on the same databases, for manager2 and ana.lenslight (tenant B, Standard) and
# staff (tenant A, Basic), on a sample of customers (the first of the list, the inactive ones, the ones with a pending action):
# - GET tenant/customers/{id} on -New without pendingActionId and history equals the reference's answer;
# - its history equals the reference's GET .../history?page=1&size=50; its pendingActionId equals the first row of the reference's
#   GET tenant/retention/actions?customerId=&status=Pending&page=1&size=1 (null on Basic);
# - GET .../history for every chip and a search: the same on both;
# - the panel's time: -New one call against the reference's detail and history at once, then the action call (median).
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-CustomerPanel.ps1 [-New ...] [-Ref ...] [-Out <file>]
param([string]$New = 'https://localhost:7199/', [string]$Ref = 'https://localhost:7198/', [string]$Out = '')
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'check-customer-panel.txt' }
$lines = New-Object System.Collections.Generic.List[string]
function Say([string]$s) { $lines.Add($s); Write-Host $s }
$fails = 0
function Check([bool]$ok, [string]$what) { if ($ok) { Say "PASS  $what" } else { Say "FAIL  $what"; $script:fails++ } }
function J($o) { $o | ConvertTo-Json -Depth 30 -Compress }
function Get([string]$path, [string]$token, [string]$api) {
    $r = Invoke-Api -Path $path -Token $token -Api $api
    if ($r.Status -ne 200) { throw "GET $path on $api answered $($r.Status)$(if ($r.Json.title) { ': ' + $r.Json.title })" }
    $r
}
function Median([int[]]$ms) { $s = @($ms | Sort-Object); $s[[int][math]::Floor($s.Count / 2)] }
$newMs = @(); $oldMs = @()
foreach ($user in 'manager2', 'ana.lenslight', 'staff') {
    $tn = Connect-Api -User $user -Api $New; $tr = Connect-Api -User $user -Api $Ref
    $list = (Get 'tenant/customers?page=1&size=100&includeInactive=true' $tr $Ref).Json.items
    $ids = @($list | Select-Object -First 6 | ForEach-Object { $_.customerId })
    $ids += @($list | Where-Object { -not $_.isActive } | Select-Object -First 2 | ForEach-Object { $_.customerId })
    $standard = $user -ne 'staff'
    if ($standard) { $ids += @((Get 'tenant/retention/actions?status=Pending&page=1&size=4' $tr $Ref).Json.items | ForEach-Object { $_.customerId }) }
    $ids = @($ids | Select-Object -Unique)
    Say "--- $user ($($ids.Count) customers)"
    foreach ($id in $ids) {
        $n = Get "tenant/customers/$id" $tn $New
        $sw = [Diagnostics.Stopwatch]::StartNew()
        $r = Get "tenant/customers/$id" $tr $Ref
        $h = Get "tenant/customers/$id/history?page=1&size=50" $tr $Ref
        $pending = $null
        if ($standard) { $pending = (Get "tenant/retention/actions?customerId=$id&status=Pending&page=1&size=1" $tr $Ref).Json.items | Select-Object -First 1 | ForEach-Object { $_.actionId } }
        $sw.Stop()
        $newMs += $n.Ms; $oldMs += [math]::Max($r.Ms, $h.Ms) + $(if ($standard) { $sw.ElapsedMilliseconds - $r.Ms - $h.Ms } else { 0 })
        $hist = J $n.Json.history; $pa = $n.Json.pendingActionId
        $rec = $n.Json | Select-Object * -ExcludeProperty pendingActionId, history
        $refRec = $r.Json | Select-Object * -ExcludeProperty pendingActionId, history
        Check ((J $rec) -eq (J $refRec)) "customer $id record ($($n.Json.status), $(@($n.Json.purchases).Count) purchase lines)"
        Check ($hist -eq (J $h.Json)) "customer $id history ($($n.Json.history.total) entries)"
        Check ("$pa" -eq "$pending") "customer $id pending action: '$pa'"
    }
    $id = $ids[0]
    foreach ($kind in 'Sale', 'Inquiry', 'Waitlist', 'Complaint', 'Feedback', 'Retention') {
        $a = Invoke-Api -Path "tenant/customers/$id/history?kind=$kind&page=1&size=50" -Token $tn -Api $New
        $b = Invoke-Api -Path "tenant/customers/$id/history?kind=$kind&page=1&size=50" -Token $tr -Api $Ref
        Check ($a.Status -eq $b.Status -and $a.Text -eq $b.Text) "customer $id history kind=$kind ($($a.Status), $($a.Json.total) entries)"
    }
    $a = Invoke-Api -Path "tenant/customers/$id/history?q=or&page=1&size=5" -Token $tn -Api $New
    $b = Invoke-Api -Path "tenant/customers/$id/history?q=or&page=1&size=5" -Token $tr -Api $Ref
    Check ($a.Text -eq $b.Text) "customer $id history q=or size 5 ($($a.Json.total) entries)"
    $a = Invoke-Api -Path 'tenant/customers/999999' -Token $tn -Api $New; $b = Invoke-Api -Path 'tenant/customers/999999' -Token $tr -Api $Ref
    Check ($a.Status -eq 404 -and $b.Status -eq 404 -and $a.Json.detail -eq $b.Json.detail) "no such customer: 404 '$($a.Json.detail)'"
}
$mn = Median $newMs; $mo = Median $oldMs
Check ($mn -le 1500) ("panel median: new {0} ms (one call), before {1} ms (detail and history at once, then the action call); target 1.5 s" -f $mn, $mo)
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($fails) { "$fails FAILED (written to $Out)"; exit 1 } else { "the panel's answers match (written to $Out)" }
