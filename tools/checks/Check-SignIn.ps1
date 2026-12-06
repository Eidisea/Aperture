# Revision task 4.6 (PERF-21): sign-in answers the same after the change. Compares the new API (-New, default 7199) with a
# reference API on the build before it (-Ref, default 7198), both on the same databases:
# - every demo user in SeedUsers: the sign-in response without the token and its expiry time (user, role, store, plan, branch,
#   subscription dates, must-change-password);
# - an unknown user, an empty password and a wrong password (then the right one, which clears the failed attempt): the same
#   status and message on both;
# - LastSignInAt is still stamped: after staff signs in on -New, the users list (as admin) shows staff signed in just now.
# Never tries five wrong passwords (that would lock a demo user for 15 minutes). Passwords are read, never printed.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-SignIn.ps1 [-New https://localhost:7199/] [-Ref https://localhost:7198/] [-Out <file>]
param([string]$New = 'https://localhost:7199/', [string]$Ref = 'https://localhost:7198/', [string]$Out = '')
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'check-signin.txt' }
$lines = New-Object System.Collections.Generic.List[string]
function Say([string]$s) { $lines.Add($s); Write-Host $s }
$fails = 0
function Check([bool]$ok, [string]$what) { if ($ok) { Say "PASS  $what" } else { Say "FAIL  $what"; $script:fails++ } }
$seeds = (Get-Content (Join-Path $App 'Aperture.api\appsettings.Development.json') -Raw | ConvertFrom-Json).SeedUsers
function Login([string]$api, [string]$user, [string]$password) {
    Invoke-Api -Method POST -Path 'auth/login' -Body @{ username = $user; password = $password } -Api $api
}
# the response without the token and its expiry, keys sorted; a problem's status and detail only
function Shape($r) {
    if ($r.Status -ne 200) { return "$($r.Status) $($r.Json.detail)" }
    $o = [ordered]@{}
    foreach ($p in ($r.Json.PSObject.Properties | Sort-Object Name)) { if ($p.Name -notin 'token', 'expiresAt') { $o[$p.Name] = $p.Value } }
    "$($r.Status) " + ($o | ConvertTo-Json -Compress)
}

foreach ($s in $seeds) {
    $a = Shape (Login $New $s.Username $s.Password)
    $b = Shape (Login $Ref $s.Username $s.Password)
    Check ($a -eq $b) ("{0}: {1}" -f $s.Username, ($a -replace '"userId":"[^"]*"', '"userId":"..."'))
    if ($a -ne $b) { Say "      reference: $b" }
}
$jun = $seeds | Where-Object { $_.Username -eq 'jun.lenslight' }
$cases = @(
    @{ What = 'unknown user'; User = 'no.such.user'; Password = 'x' },
    @{ What = 'empty password'; User = 'staff'; Password = '' },
    @{ What = 'wrong password (jun.lenslight)'; User = 'jun.lenslight'; Password = 'not-the-password' }
)
foreach ($c in $cases) {
    $a = Shape (Login $New $c.User $c.Password)
    $b = Shape (Login $Ref $c.User $c.Password)
    Check ($a -eq $b -and $a -like '401 *') ("{0}: {1}" -f $c.What, $a)
    if ($a -ne $b) { Say "      reference: $b" }
}
# the right password after the wrong one: signs in and clears the failed attempt, on both
Check ((Login $New $jun.Username $jun.Password).Status -eq 200 -and (Login $Ref $jun.Username $jun.Password).Status -eq 200) 'the right password after a wrong one signs in (failed attempt cleared)'

$staff = $seeds | Where-Object { $_.Username -eq 'staff' }
$before = [DateTime]::UtcNow
$null = Login $New $staff.Username $staff.Password
$admin = Connect-Api -User admin -Api $New
$list = (Invoke-Api -Path 'tenant/users' -Token $admin -Api $New).Json
$row = @($list) + @($list.items) | Where-Object { $_.userName -eq 'staff' -or $_.username -eq 'staff' } | Select-Object -First 1
$at = if ($row.lastSignInAt) { [DateTime]::Parse($row.lastSignInAt, $null, 'AssumeUniversal,AdjustToUniversal') } else { [DateTime]::MinValue }
Check ([math]::Abs(($at - $before).TotalSeconds) -le 60) ("LastSignInAt stamped: staff signed in at {0:u} (sign-in sent {1:u})" -f $at, $before)

[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($fails) { "$fails FAILED (written to $Out)"; exit 1 } else { "sign-in answers match (written to $Out)" }
