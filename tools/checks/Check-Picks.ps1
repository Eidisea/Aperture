# Revision task 4.5 (PERF-03): GET tenant/customers/picks returns the same people, contact details and status as the default customer list
# (all pages of 100) on the same API, for tenant A (staff) and tenant B (manager2).
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-Picks.ps1
. "$PSScriptRoot\Common.ps1"
$fails = 0
foreach ($user in 'staff', 'manager2') {
    $t = Connect-Api -User $user
    $p = Invoke-Api -Path 'tenant/customers/picks' -Token $t
    $old = @(); $page = 1
    do { $r = (Invoke-Api -Path "tenant/customers?page=$page&size=100" -Token $t).Json; $old += $r.items; $page++ } while ($old.Count -lt $r.total -and $r.items.Count -gt 0)
    $a = @($p.Json.items | Sort-Object customerId | ForEach-Object { "$($_.customerId)|$($_.customerName)|$($_.contactNumber)|$($_.emailAddress)|$($_.status)" }) -join "`n"
    $b = @($old | Sort-Object customerId | ForEach-Object { "$($_.customerId)|$($_.customerName)|$($_.contactNumber)|$($_.emailAddress)|$($_.status)" }) -join "`n"
    $ok = $a -eq $b
    if (-not $ok) { $fails++ }
    "{0}  {1}: picks {2} people in {3} ms, one call; the list {4} people in {5} page(s)" -f $(if ($ok) { 'PASS' } else { 'FAIL' }), $user, $p.Json.total, $p.Ms, $old.Count, ($page - 1)
}
if ($fails) { "$fails FAILED"; exit 1 } else { 'picks match the customer list' }
