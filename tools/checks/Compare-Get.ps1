# Compares GET answers between the new API (-New, default 7199) and a reference API on an earlier build (-Ref, default 7198),
# both on the same databases, and prints each request's statement count and time from both API logs.
# -Cases: "user|path" strings (demo users from SeedUsers). Every user signs in on both APIs first, so sign-in times match.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Compare-Get.ps1 -Cases 'admin|tenant/users','manager2|tenant/retention/assignees' [-Out <file>]
param([Parameter(Mandatory)][string[]]$Cases, [string]$New = 'https://localhost:7199/', [string]$Ref = 'https://localhost:7198/', [string]$Out = '')
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'compare-get.txt' }
$Cases = @($Cases | ForEach-Object { $_ -split "," } | Where-Object { $_ })   # -File passes a list as one string
$lines = New-Object System.Collections.Generic.List[string]
function Say([string]$s) { $lines.Add($s); Write-Host $s }
$fails = 0
$logs = @{ $New = Join-Path $Scratch ("api-{0}.log" -f ([Uri]$New).Port); $Ref = Join-Path $Scratch ("api-{0}.log" -f ([Uri]$Ref).Port) }
$tokens = @{}
foreach ($c in $Cases) { $user = ($c -split '\|', 2)[0]; if (-not $tokens[$user]) { $tokens[$user] = @{ $New = (Connect-Api -User $user -Api $New); $Ref = (Connect-Api -User $user -Api $Ref) } } }
function LastLine([string]$api, [string]$path) {
    Start-Sleep -Milliseconds 150
    $p = '/' + ($path -split '\?')[0]
    $m = Get-Content $logs[$api] | Select-String ("GET {0} \d+ (\d+) ms (\d+) stmts" -f [regex]::Escape($p)) | Select-Object -Last 1
    if ($m) { "{0} stmts, {1} ms" -f $m.Matches[0].Groups[2].Value, $m.Matches[0].Groups[1].Value } else { '? stmts' }
}
foreach ($c in $Cases) {
    $user, $path = $c -split '\|', 2
    $a = Invoke-Api -Path $path -Token $tokens[$user][$New] -Api $New; $sa = LastLine $New $path
    $b = Invoke-Api -Path $path -Token $tokens[$user][$Ref] -Api $Ref; $sb = LastLine $Ref $path
    $ok = $a.Status -eq $b.Status -and $a.Text -eq $b.Text
    if (-not $ok) { $fails++ }
    Say ("{0}  {1} {2}: {3}, {4} bytes; new {5}; reference {6}" -f $(if ($ok) { 'PASS' } else { 'FAIL' }), $user, $path, $a.Status, $a.Text.Length, $sa, $sb)
    if (-not $ok) {
        $i = 0; while ($i -lt [math]::Min($a.Text.Length, $b.Text.Length) -and $a.Text[$i] -eq $b.Text[$i]) { $i++ }
        $from = [math]::Max(0, $i - 60)
        Say ("      new:       ...{0}" -f $a.Text.Substring($from, [math]::Min(160, $a.Text.Length - $from)))
        Say ("      reference: ...{0}" -f $b.Text.Substring($from, [math]::Min(160, $b.Text.Length - $from)))
    }
}
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($fails) { "$fails FAILED (written to $Out)"; exit 1 } else { "all equal (written to $Out)" }
