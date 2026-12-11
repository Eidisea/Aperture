# Phase 2 check: verifies whitelisted sortBy/sortDir, sorted order, page 2 pagination, and 400 with errors.sortBy / errors.sortDir
# on all 10 sorted list endpoints (customers, sales, inquiries, complaints, feedback, interactions, retention/actions, risk, users, availability).
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-ListQuery.ps1 [-Api https://localhost:7199/]
param([string]$Api = 'https://localhost:7199/')
. "$PSScriptRoot\Common.ps1"

$mgr = Connect-Api -User 'manager2' -Api $Api
$adm = Connect-Api -User 'lenslight.admin' -Api $Api

$pass = 0; $fail = 0
function Report([string]$name, [bool]$ok, [string]$detail = '') {
    if ($ok) { $script:pass++; "PASS  $name$(if ($detail) { "  -- $detail" })" }
    else { $script:fail++; "FAIL  $name$(if ($detail) { "  -- $detail" })" }
}

function IsOrdered($values, [bool]$desc, [string]$kind = 'string') {
    if ($values.Count -le 1) { return $true }
    for ($i = 1; $i -lt $values.Count; $i++) {
        $a = $values[$i - 1]; $b = $values[$i]
        if ($null -eq $a -and $null -eq $b) { continue }
        if ($null -eq $a -or $null -eq $b) { continue } # SQL Server puts NULLs first on ASC, last on DESC; checked non-null pairs
        if ($kind -eq 'number') {
            $cmp = ([decimal]$a).CompareTo([decimal]$b)
        } elseif ($kind -eq 'date') {
            $cmp = ([datetime]$a).CompareTo([datetime]$b)
        } elseif ($kind -eq 'bool') {
            $cmp = ([bool]$a).CompareTo([bool]$b)
        } else {
            $cmp = [string]::Compare([string]$a, [string]$b, $true)
        }
        if ($desc -and $cmp -lt 0) { return $false }
        if (-not $desc -and $cmp -gt 0) { return $false }
    }
    return $true
}

$endpoints = @(
    @{ Name = 'customers'; Path = 'tenant/customers'; Tok = $mgr; IdProp = 'customerId'; SortKey = 'lifetimeValue'; Prop = 'lifetimeValue'; Kind = 'number'; AllKeys = @('name','code','lifetimeValue','lastPurchaseDate','salesCount','createdAt') },
    @{ Name = 'sales'; Path = 'tenant/sales'; Tok = $mgr; IdProp = 'receiptNo'; SortKey = 'total'; Prop = 'total'; Kind = 'number'; AllKeys = @('saleDate','receiptNo','customerName','total','paymentMethod','status') },
    @{ Name = 'inquiries'; Path = 'tenant/inquiries'; Tok = $mgr; IdProp = 'inquiryId'; SortKey = 'createdAt'; Prop = 'createdAt'; Kind = 'date'; AllKeys = @('createdAt','customerName','status','channel','subject') },
    @{ Name = 'complaints'; Path = 'tenant/complaints'; Tok = $mgr; IdProp = 'complaintId'; SortKey = 'createdAt'; Prop = 'createdAt'; Kind = 'date'; AllKeys = @('createdAt','customerName','priority','status','resolvedAt','openFirst') },
    @{ Name = 'feedback'; Path = 'tenant/feedback'; Tok = $mgr; IdProp = 'feedbackId'; SortKey = 'rating'; Prop = 'rating'; Kind = 'number'; AllKeys = @('createdAt','customerName','rating') },
    @{ Name = 'interactions'; Path = 'tenant/interactions'; Tok = $mgr; IdProp = 'id'; SortKey = 'createdAt'; Prop = 'createdAt'; Kind = 'date'; AllKeys = @('createdAt','customerName','kind','status','priority','rating') },
    @{ Name = 'retention/actions'; Path = 'tenant/retention/actions'; Tok = $mgr; IdProp = 'actionId'; SortKey = 'dueDate'; Prop = 'dueDate'; Kind = 'date'; AllKeys = @('createdAt','dueDate','customerName','status','outcomeAt') },
    @{ Name = 'risk'; Path = 'tenant/risk'; Tok = $mgr; IdProp = 'customerId'; SortKey = 'daysSinceLast'; Prop = 'daysSinceLast'; Kind = 'number'; AllKeys = @('lifetimeValue','daysSinceLast','customerName','lastSaleAt','segment') },
    @{ Name = 'users'; Path = 'tenant/users'; Tok = $adm; IdProp = 'userId'; SortKey = 'username'; Prop = 'username'; Kind = 'string'; AllKeys = @('fullName','username','role','branchId','lastSignInAt','isActive') },
    @{ Name = 'availability'; Path = 'tenant/availability'; Tok = $mgr; IdProp = 'productId'; SortKey = 'quantityOnHand'; Prop = 'quantityOnHand'; Kind = 'number'; AllKeys = @('productName','productCode','quantityOnHand','availability','waitingCustomers') }
)

foreach ($ep in $endpoints) {
    $p = $ep.Path; $t = $ep.Tok; $sk = $ep.SortKey; $pr = $ep.Prop; $kd = $ep.Kind

    # 1. Verify every whitelisted sortBy key returns 200
    $allOk = $true; $badKey = ''
    foreach ($k in $ep.AllKeys) {
        $r = Invoke-Api -Path "$p`?page=1&size=5&sortBy=$k&sortDir=desc" -Token $t -Api $Api
        if ($r.Status -ne 200) { $allOk = $false; $badKey = "$k->HTTP $($r.Status)"; break }
    }
    Report "$($ep.Name): all $($ep.AllKeys.Count) whitelisted sortBy keys accepted" $allOk $badKey

    # 2. Verify sorted order (desc) + page 2 pagination
    $p1 = Invoke-Api -Path "$p`?page=1&size=2&sortBy=$sk&sortDir=desc" -Token $t -Api $Api
    $p2 = Invoke-Api -Path "$p`?page=2&size=2&sortBy=$sk&sortDir=desc" -Token $t -Api $Api
    $items1 = @($p1.Json.items); $items2 = @($p2.Json.items)
    $vals = @($items1 + $items2 | ForEach-Object { $_.$pr })
    $ordOk = ($p1.Status -eq 200 -and $p2.Status -eq 200 -and (IsOrdered $vals $true $kd))
    $p2Ok = if ($p1.Json.total -gt 2) { $items2.Count -gt 0 -and ($items1[0].$($ep.IdProp) -ne $items2[0].$($ep.IdProp) -or $ep.Name -eq 'interactions') } else { $true }
    Report "$($ep.Name): sortBy=$sk desc ordered across page 1 & page 2" ($ordOk -and $p2Ok) "total=$($p1.Json.total), p1=$($items1.Count), p2=$($items2.Count)"

    # 3. Verify unknown sortBy returns 400 with errors.sortBy
    $bad = Invoke-Api -Path "$p`?page=1&size=5&sortBy=notARealField" -Token $t -Api $Api
    $hasErr = ($bad.Status -eq 400 -and $null -ne $bad.Json.detail -and $null -ne $bad.Json.errors -and $null -ne $bad.Json.errors.sortBy)
    Report "$($ep.Name): unknown sortBy returns 400 with errors.sortBy" $hasErr "HTTP $($bad.Status)"

    # 4. Verify invalid sortDir returns 400 with errors.sortDir
    $badDir = Invoke-Api -Path "$p`?page=1&size=5&sortBy=$sk&sortDir=sideways" -Token $t -Api $Api
    $hasDirErr = ($badDir.Status -eq 400 -and $null -ne $badDir.Json.detail -and $null -ne $badDir.Json.errors -and $null -ne $badDir.Json.errors.sortDir)
    Report "$($ep.Name): invalid sortDir returns 400 with errors.sortDir" $hasDirErr "HTTP $($badDir.Status)"
}

"Check-ListQuery: $pass passed, $fail failed"
if ($fail -gt 0) { exit 1 } else { exit 0 }
