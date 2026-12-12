# Compares error responses (status, detail, and errors keys) between the new API (-New, default 7199)
# and a reference API (-Ref, default 7198) across bad requests that never write data.
# Usage:
#   powershell -ExecutionPolicy Bypass -File tools\checks\Compare-Errors.ps1 [-New https://localhost:7199/] [-Ref https://localhost:7198/] [-Out <file>] [-SuspendedUser <u> -SuspendedPassword <p>]
param(
    [string]$New = 'https://localhost:7199/',
    [string]$Ref = 'https://localhost:7198/',
    [string]$Out = '',
    [string]$SuspendedUser = '',
    [string]$SuspendedPassword = ''
)
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'compare-errors.txt' }

$cases = @(
    @{ Name = 'unauthenticated-401';       User = 'anonymous';       Method = 'GET';  Path = 'tenant/customers';                                              Body = $null; ExpectStatus = 401 }
    @{ Name = 'login-unknown-user-401';    User = 'anonymous';       Method = 'POST'; Path = 'auth/login';                                                    Body = @{ username = '__no_such_user__'; password = 'wrong-password' }; ExpectStatus = 401 }
    @{ Name = 'bad-page-nonint-400';       User = 'manager2';        Method = 'GET';  Path = 'tenant/customers?page=abc';                                     Body = $null; ExpectStatus = 400 }
    @{ Name = 'bad-sortBy-400';            User = 'manager2';        Method = 'GET';  Path = 'tenant/customers?sortBy=nonexistent';                           Body = $null; ExpectStatus = 400 }
    @{ Name = 'bad-sortDir-400';           User = 'manager2';        Method = 'GET';  Path = 'tenant/sales?sortDir=sideways';                                 Body = $null; ExpectStatus = 400 }
    @{ Name = 'bad-date-range-400';        User = 'manager2';        Method = 'GET';  Path = 'tenant/bi/summary?from=2026-12-01&to=2026-01-01';               Body = $null; ExpectStatus = 400 }
    @{ Name = 'unknown-customer-404';      User = 'manager2';        Method = 'GET';  Path = 'tenant/customers/999999';                                       Body = $null; ExpectStatus = 404 }
    @{ Name = 'unknown-inquiry-404';       User = 'manager2';        Method = 'GET';  Path = 'tenant/inquiries/999999';                                       Body = $null; ExpectStatus = 404 }
    @{ Name = 'unknown-sale-404';          User = 'manager2';        Method = 'GET';  Path = 'tenant/sales/NO-SUCH-RECEIPT-99999';                            Body = $null; ExpectStatus = 404 }
    @{ Name = 'unknown-tenant-404';        User = 'superadmin';      Method = 'GET';  Path = 'master/tenants/99999';                                          Body = $null; ExpectStatus = 404 }
    @{ Name = 'other-branch-403';          User = 'manager.main';    Method = 'GET';  Path = 'tenant/customers?branchId=2';                                   Body = $null; ExpectStatus = 403 }
    @{ Name = 'staff-on-manager-bi-403';   User = 'ana.lenslight';   Method = 'GET';  Path = 'tenant/bi/summary';                                             Body = $null; ExpectStatus = 403 }
    @{ Name = 'staff-on-manager-risk-403'; User = 'ana.lenslight';   Method = 'GET';  Path = 'tenant/risk';                                                   Body = $null; ExpectStatus = 403 }
    @{ Name = 'manager-on-admin-403';      User = 'manager2';        Method = 'GET';  Path = 'tenant/users';                                                  Body = $null; ExpectStatus = 403 }
    @{ Name = 'admin-on-superadmin-403';   User = 'lenslight.admin'; Method = 'GET';  Path = 'master/tenants';                                                Body = $null; ExpectStatus = 403 }
    @{ Name = 'basic-plan-on-bi-403';      User = 'manager';         Method = 'GET';  Path = 'tenant/bi/summary';                                             Body = $null; ExpectStatus = 403 }
    @{ Name = 'invalid-customer-body-400'; User = 'manager2';        Method = 'POST'; Path = 'tenant/customers';                                              Body = @{}; ExpectStatus = 400 }
    @{ Name = 'invalid-sale-body-400';     User = 'manager2';        Method = 'POST'; Path = 'tenant/sales';                                                  Body = @{}; ExpectStatus = 400 }
    @{ Name = 'invalid-plan-body-400';     User = 'superadmin';      Method = 'PUT';  Path = 'master/tenants/1/plan';                                         Body = @{ planCode = 'INVALID_PLAN' }; ExpectStatus = 400 }
    @{ Name = 'invalid-sub-dates-400';     User = 'superadmin';      Method = 'PUT';  Path = 'master/tenants/1/subscription';                                 Body = @{ subscriptionStart = '2026-12-01'; subscriptionEnd = '2026-01-01' }; ExpectStatus = 400 }
)
if ($SuspendedUser -and $SuspendedPassword) {
    $cases += @{ Name = 'suspended-store-401'; User = 'anonymous'; Method = 'POST'; Path = 'auth/login'; Body = @{ username = $SuspendedUser; password = $SuspendedPassword }; ExpectStatus = 401 }
}

$tokens = @{}
foreach ($c in $cases) {
    $u = $c.User
    if ($u -eq 'anonymous') { continue }
    if (-not $tokens[$u]) {
        $tokens[$u] = @{ $New = (Connect-Api -User $u -Api $New); $Ref = (Connect-Api -User $u -Api $Ref) }
    }
}

function Extract-ErrorShape($resp) {
    $detail = ''
    $errKeys = ''
    if ($null -ne $resp.Json) {
        if ($resp.Json.PSObject.Properties['detail'] -and $null -ne $resp.Json.detail) { $detail = [string]$resp.Json.detail }
        if ($resp.Json.PSObject.Properties['errors'] -and $null -ne $resp.Json.errors) {
            $errKeys = (@($resp.Json.errors.PSObject.Properties.Name | Sort-Object) -join ',')
        }
    }
    return @{ Status = $resp.Status; Detail = $detail; ErrorKeys = $errKeys }
}

$lines = New-Object System.Collections.Generic.List[string]
function Say([string]$s) { $lines.Add($s); Write-Host $s }
$fails = 0

foreach ($c in $cases) {
    $tokNew = if ($c.User -eq 'anonymous') { '' } else { $tokens[$c.User][$New] }
    $tokRef = if ($c.User -eq 'anonymous') { '' } else { $tokens[$c.User][$Ref] }
    $a = Invoke-Api -Method $c.Method -Path $c.Path -Body $c.Body -Token $tokNew -Api $New
    $b = Invoke-Api -Method $c.Method -Path $c.Path -Body $c.Body -Token $tokRef -Api $Ref
    $sa = Extract-ErrorShape $a
    $sb = Extract-ErrorShape $b

    $same = ($sa.Status -eq $sb.Status) -and ($sa.Detail -ceq $sb.Detail) -and ($sa.ErrorKeys -ceq $sb.ErrorKeys)
    $expectOk = ($sa.Status -eq $c.ExpectStatus)
    $ok = $same -and $expectOk
    if (-not $ok) { $fails++ }
    $detailShow = if ($sa.Detail.Length -gt 80) { $sa.Detail.Substring(0, 80) + '...' } else { $sa.Detail }
    Say ("{0}  {1,-26} status={2} (exp {3}) errors=[{4}] detail='{5}'" -f $(if ($ok) { 'PASS' } else { 'FAIL' }), $c.Name, $sa.Status, $c.ExpectStatus, $sa.ErrorKeys, $detailShow)
    if (-not $same) {
        Say ("      new: status={0} errors=[{1}] detail='{2}'" -f $sa.Status, $sa.ErrorKeys, $sa.Detail)
        Say ("      ref: status={0} errors=[{1}] detail='{2}'" -f $sb.Status, $sb.ErrorKeys, $sb.Detail)
    }
}

if (-not ($SuspendedUser -and $SuspendedPassword)) {
    Say "NOTE  suspended-store-401 skipped (no disposable suspended tenant passed; Tenants A/B/C are active and untouched)."
}
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($fails) { "$fails FAILED (written to $Out)"; exit 1 } else { "all $($cases.Count) error cases equal (written to $Out)" }
