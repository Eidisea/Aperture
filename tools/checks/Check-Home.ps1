# Revision task 4.4 (PERF-02, PERF-05, PERF-13): Home in one request, the follow-ups badge and the sales totals.
# Compares the new API (-New, default 7199) with a reference API on the build before the change (-Ref, default 7198),
# both on the same databases, so any difference is the change and not the data:
# - GET tenant/home on -New against the ten calls Home made before, on -Ref: the four numbers' inputs, Needs you today
#   (follow-ups, size 8, the default scope), today's sales (size 8) and the badge's counts.
# - GET tenant/follow-ups, both scopes, sizes 1, 8 and 50, with and without a search: the same answer on both APIs;
#   countsOnly=true: the same counts with empty item lists.
# - GET tenant/sales, a few filters: the same answer on both APIs.
# - Times on -New: Home warm (median of 5) and its first call (cold), follow-ups countsOnly and size 8 (median of 5).
# Users: staff, manager, admin (tenant A, Basic) and ana.lenslight, manager2, lenslight.admin (tenant B, Standard).
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-Home.ps1 [-New https://localhost:7199/] [-Ref https://localhost:7198/] [-Out <file>]
param([string]$New = 'https://localhost:7199/', [string]$Ref = 'https://localhost:7198/', [string]$Out = '')
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'check-home.txt' }
$lines = New-Object System.Collections.Generic.List[string]
function Say([string]$s) { $lines.Add($s); Write-Host $s }
$fails = 0
function Check([bool]$ok, [string]$what) { if ($ok) { Say "PASS  $what" } else { Say "FAIL  $what"; $script:fails++ } }
function J($o) {
    if ($null -eq $o) { return 'null' }
    if ($o -is [hashtable]) { $sorted = [ordered]@{}; foreach ($k in ($o.Keys | Sort-Object)) { $sorted[$k] = $o[$k] }; $o = $sorted }
    $o | ConvertTo-Json -Depth 20 -Compress
}
function Median([int[]]$ms) { $s = @($ms | Sort-Object); $s[[int][math]::Floor($s.Count / 2)] }
function Get-Ok([string]$path, [string]$token, [string]$api) {
    $r = Invoke-Api -Path $path -Token $token -Api $api
    # the status and the problem's title only: a developer error page repeats the request's headers (the token)
    if ($r.Status -ne 200) { throw "GET $path on $api answered $($r.Status)$(if ($r.Json.title) { ': ' + $r.Json.title })" }
    $r
}

$today = (Get-Date).Date
$monthStart = Get-Date -Year $today.Year -Month $today.Month -Day 1
$monthStart = $monthStart.Date
$lastStart = $monthStart.AddMonths(-1)
$lastEnd = $monthStart.AddDays(-1)
function D([datetime]$d) { $d.ToString('yyyy-MM-dd') }

$users = 'staff', 'manager', 'admin', 'ana.lenslight', 'manager2', 'lenslight.admin'
$coldDone = $false
foreach ($user in $users) {
    $tn = Connect-Api -User $user -Api $New
    $tr = Connect-Api -User $user -Api $Ref
    Say "--- $user"

    $hr = Get-Ok 'tenant/home' $tn $New
    if (-not $coldDone) { Say ("Home, first call after the API started (cold): {0} ms" -f $hr.Ms); $script:cold = $hr.Ms; $coldDone = $true }
    $h = $hr.Json
    $scope = $h.counts.scope

    # the badge's counts against follow-ups?size=1 on the reference (the call the shell made)
    $old = (Get-Ok 'tenant/follow-ups?size=1' $tr $Ref).Json
    $want = J @{ s = $old.scope; t = $old.total; c = $old.complaints.total; o = $old.complaints.overdue; r = $old.readyToCall.total; i = $old.inquiries.total; d = $old.retentionDue.total }
    $got = J @{ s = $h.counts.scope; t = $h.counts.total; c = $h.counts.complaints.total; o = $h.counts.complaints.overdue; r = $h.counts.readyToCall.total; i = $h.counts.inquiries.total; d = $h.counts.retentionDue.total }
    Check ($want -eq $got) "counts ($scope): $got"
    if ($want -ne $got) { Say "      reference: $want" }

    if ($user -in 'manager', 'admin', 'manager2', 'lenslight.admin') {
        $now = (Get-Ok "tenant/sales?page=1&size=1&from=$(D $monthStart)&status=Recorded" $tr $Ref).Json.totalAmount
        $before = (Get-Ok "tenant/sales?page=1&size=1&from=$(D $lastStart)&to=$(D $lastEnd)&status=Recorded" $tr $Ref).Json.totalAmount
        $n1 = (Get-Ok "tenant/customers?page=1&size=1&addedFrom=$(D $monthStart)&includeInactive=true" $tr $Ref).Json.total
        $n0 = (Get-Ok "tenant/customers?page=1&size=1&addedFrom=$(D $lastStart)&addedTo=$(D $lastEnd)&includeInactive=true" $tr $Ref).Json.total
        $open = (Get-Ok 'tenant/complaints?page=1&size=1&openOnly=true' $tr $Ref).Json.total
        $waiting = (Get-Ok 'tenant/inquiries?page=1&size=1&status=Waiting%20for%20Stock' $tr $Ref).Json.total
        $every = (Get-Ok 'tenant/follow-ups?scope=everyone&size=1' $tr $Ref).Json
        $want = J @{ s1 = ([decimal]$now).ToString('0.00'); s0 = ([decimal]$before).ToString('0.00'); n1 = $n1; n0 = $n0; open = $open; waiting = $waiting; overdue = $every.complaints.overdue; ready = $every.readyToCall.total }
        $got = J @{ s1 = ([decimal]$h.numbers.salesThisMonth).ToString('0.00'); s0 = ([decimal]$h.numbers.salesLastMonth).ToString('0.00'); n1 = $h.numbers.newThisMonth; n0 = $h.numbers.newLastMonth
            open = $h.numbers.openComplaints; waiting = $h.numbers.waitingForStock; overdue = $h.counts.complaints.overdue; ready = $h.counts.readyToCall.total }
        Check ($want -eq $got) "numbers: $got"
        if ($want -ne $got) { Say "      reference: $want" }
    }
    else { Check ($null -eq $h.numbers) 'no numbers for Staff' }

    if ($user -notin 'admin', 'lenslight.admin') {
        $old = (Get-Ok "tenant/follow-ups?scope=$scope&size=8" $tr $Ref).Json
        Check ((J $old) -eq (J $h.needs)) ("Needs you today = follow-ups?scope={0}&size=8 ({1} total, {2} complaint rows, {3} ready, {4} inquiries, {5} retention)" -f `
            $scope, $h.needs.total, @($h.needs.complaints.items).Count, @($h.needs.readyToCall.items).Count, @($h.needs.inquiries.items).Count, @($h.needs.retentionDue.items).Count)
        $old = (Get-Ok "tenant/sales?page=1&size=8&from=$(D $today)&to=$(D $today)&status=Recorded" $tr $Ref).Json
        Check ((J $old) -eq (J $h.todaySales)) ("today's sales = sales?from=today&to=today&status=Recorded&size=8 ({0} sales, {1})" -f $h.todaySales.total, $h.todaySales.totalAmount)
    }
    else { Check ($null -eq $h.needs -and $null -eq $h.todaySales) 'no Needs or today''s sales for the Admin Client' }

    # follow-ups: the same answer on both APIs
    $bad = @()
    foreach ($sc in 'mine', 'everyone') {
        foreach ($size in 1, 8, 50) {
            foreach ($q in '', 'a') {
                $path = "tenant/follow-ups?scope=$sc&size=$size" + $(if ($q) { "&q=$q" } else { '' })
                if ((Get-Ok $path $tn $New).Text -ne (Get-Ok $path $tr $Ref).Text) { $bad += $path }
            }
        }
        $c = (Get-Ok "tenant/follow-ups?scope=$sc&countsOnly=true" $tn $New).Json
        $o = (Get-Ok "tenant/follow-ups?scope=$sc&size=1" $tr $Ref).Json
        $empty = @($c.complaints.items).Count + @($c.readyToCall.items).Count + @($c.inquiries.items).Count + @($c.retentionDue.items).Count
        if ($empty -ne 0 -or $c.total -ne $o.total -or $c.complaints.total -ne $o.complaints.total -or $c.complaints.overdue -ne $o.complaints.overdue `
            -or $c.readyToCall.total -ne $o.readyToCall.total -or $c.inquiries.total -ne $o.inquiries.total -or $c.retentionDue.total -ne $o.retentionDue.total) { $bad += "countsOnly scope=$sc" }
    }
    Check ($bad.Count -eq 0) ("follow-ups: 12 pages and 2 counts-only answers the same as the reference" + $(if ($bad) { "; differ: " + ($bad -join ', ') } else { '' }))

    # sales list: the same answer on both APIs
    $bad = @()
    foreach ($path in "tenant/sales?page=1&size=25", "tenant/sales?page=2&size=10", "tenant/sales?page=1&size=25&status=Voided",
        "tenant/sales?page=1&size=25&from=$(D $lastStart)&to=$(D $today)", "tenant/sales?page=1&size=5&q=a&payment=Cash") {
        if ((Get-Ok $path $tn $New).Text -ne (Get-Ok $path $tr $Ref).Text) { $bad += $path }
    }
    Check ($bad.Count -eq 0) ("sales list: 5 queries the same as the reference" + $(if ($bad) { "; differ: " + ($bad -join ', ') } else { '' }))
}

# times on the new API (manager2: the larger store)
$t = Connect-Api -User 'manager2' -Api $New
$homeMs = Median @(1..5 | ForEach-Object { (Get-Ok 'tenant/home' $t $New).Ms })
$countsMs = Median @(1..5 | ForEach-Object { (Get-Ok 'tenant/follow-ups?countsOnly=true' $t $New).Ms })
$size8Ms = Median @(1..5 | ForEach-Object { (Get-Ok 'tenant/follow-ups?scope=everyone&size=8' $t $New).Ms })
Check ($homeMs -le 2000) "Home warm, manager2: median $homeMs ms (target 2 s)"
Check ($script:cold -le 4000) "Home cold (first call after start): $($script:cold) ms (target 4 s)"
Check ($countsMs -le 700) "follow-ups counts only, manager2: median $countsMs ms (target 0.7 s)"
Check ($size8Ms -le 1500) "follow-ups size 8, manager2: median $size8Ms ms (target 1.5 s)"

Say $(if ($fails) { "$fails FAILED" } else { 'ALL PASSED' })
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($fails) { exit 1 }
