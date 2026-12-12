# Enforces the MVC layer boundaries across Aperture.domain (Model), Aperture.infrastructure (Database), and Aperture.api (Controller).
# Reports PASS or FAIL for each of the 6 rules. Pass -Phase R2|R3|R4|R5 (default R5) to gate exit code on rules due by that phase.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-Layers.ps1 [-Phase R5] [-Out <file>]
param(
    [ValidateSet('R2', 'R3', 'R4', 'R5')]
    [string]$Phase = 'R5',
    [string]$Out = ''
)
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'check-layers.txt' }

$phaseOrder = @{ R2 = 2; R3 = 3; R4 = 4; R5 = 5 }
$targetOrder = $phaseOrder[$Phase]

$lines = New-Object System.Collections.Generic.List[string]
function Say([string]$s) { $lines.Add($s); Write-Host $s }

$requiredFails = 0
$totalFails = 0
function Report([string]$rulePhase, [string]$name, [bool]$ok, [string]$detail = '') {
    $status = if ($ok) { 'PASS' } else { 'FAIL' }
    $due = $phaseOrder[$rulePhase] -le $targetOrder
    $tag = if ($ok) { "[$rulePhase]" } elseif ($due) { "[$rulePhase REQUIRED]" } else { "[$rulePhase deferred]" }
    if (-not $ok) {
        $script:totalFails++
        if ($due) { $script:requiredFails++ }
    }
    Say ("{0}  {1,-15} {2}{3}" -f $status, $tag, $name, $(if ($detail) { " -- $detail" } else { '' }))
}

function Get-CsFiles([string]$root) {
    if (-not (Test-Path $root)) { return @() }
    return @(Get-ChildItem $root -Recurse -Filter '*.cs' | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
}

# Rule 1 [R2]: Aperture.domain has no package or project reference, and no EF/AspNetCore/System.Data usings
$domainCsproj = [xml](Get-Content (Join-Path $App 'Aperture.domain\Aperture.domain.csproj') -Raw)
$domainRefs = @($domainCsproj.SelectNodes('//PackageReference|//ProjectReference'))
$domainBadUsings = @()
foreach ($f in (Get-CsFiles (Join-Path $App 'Aperture.domain'))) {
    $m = Select-String -Path $f.FullName -Pattern '^\s*using\s+(Microsoft\.EntityFrameworkCore|Microsoft\.AspNetCore|System\.Data)\b'
    foreach ($hit in $m) { $domainBadUsings += "$($f.Name):$($hit.LineNumber)" }
}
$r1Ok = ($domainRefs.Count -eq 0) -and ($domainBadUsings.Count -eq 0)
Report 'R2' 'Aperture.domain has no package/project refs and no EF/AspNetCore/System.Data usings' $r1Ok `
    $(if ($r1Ok) { '0 refs, 0 forbidden usings' } else { "refs=$($domainRefs.Count), badUsings=$($domainBadUsings -join ', ')" })

# Rule 2 [R2]: Aperture.infrastructure does not reference Aperture.api
$infraCsproj = [xml](Get-Content (Join-Path $App 'Aperture.infrastructure\Aperture.infrastructure.csproj') -Raw)
$infraApiRefs = @($infraCsproj.SelectNodes('//ProjectReference') | Where-Object { $_.Include -match 'Aperture\.api' })
$infraApiUsings = @()
foreach ($f in (Get-CsFiles (Join-Path $App 'Aperture.infrastructure'))) {
    $m = Select-String -Path $f.FullName -Pattern '^\s*using\s+Aperture\.[Aa]pi\b'
    foreach ($hit in $m) { $infraApiUsings += "$($f.Name):$($hit.LineNumber)" }
}
$r2Ok = ($infraApiRefs.Count -eq 0) -and ($infraApiUsings.Count -eq 0)
Report 'R2' 'Aperture.infrastructure does not reference Aperture.api' $r2Ok `
    $(if ($r2Ok) { '0 refs, 0 Aperture.Api usings' } else { "refs=$($infraApiRefs.Count), usings=$($infraApiUsings -join ', ')" })

# Rule 3 [R2]: All folder names in the three projects are PascalCase
$badFolders = @()
foreach ($proj in 'Aperture.domain', 'Aperture.infrastructure', 'Aperture.api') {
    $root = Join-Path $App $proj
    foreach ($d in (Get-ChildItem $root -Recurse -Directory | Where-Object { $_.FullName -notmatch '\\(bin|obj)(\\|$)' })) {
        if ($d.Name -cnotmatch '^[A-Z][A-Za-z0-9]*$') {
            $badFolders += $d.FullName.Substring($App.Length + 1)
        }
    }
}
$r3Ok = ($badFolders.Count -eq 0)
Report 'R2' 'All folder names in the three projects are PascalCase' $r3Ok `
    $(if ($r3Ok) { 'all folders PascalCase' } else { "non-PascalCase: $($badFolders -join ', ')" })

# Rule 4 [R3]: No request or response types (public records) declared in Aperture.api
$apiRecords = @()
foreach ($f in (Get-CsFiles (Join-Path $App 'Aperture.api'))) {
    if ($f.Name -eq 'Program.cs') { continue }
    $m = Select-String -Path $f.FullName -Pattern '^\s*public\s+(sealed\s+)?record\s+([A-Za-z0-9_]+)'
    foreach ($hit in $m) { $apiRecords += "$($f.Name):$($hit.Matches[0].Groups[2].Value)" }
}
$r4Ok = ($apiRecords.Count -eq 0)
Report 'R3' 'No request or response record types declared in Aperture.api' $r4Ok `
    $(if ($r4Ok) { '0 public records in Aperture.api' } else { "$($apiRecords.Count) found (e.g. $(($apiRecords | Select-Object -First 6) -join ', '))" })

# Rule 5 [R4]: No Endpoints\ folder (or AuthEndpoints.cs) in Aperture.api
$endpointsDir = Join-Path $App 'Aperture.api\Endpoints'
$authEndpoints = Join-Path $App 'Aperture.api\Auth\AuthEndpoints.cs'
$r5Issues = @()
if (Test-Path $endpointsDir) { $r5Issues += 'Aperture.api\Endpoints exists' }
if (Test-Path $authEndpoints) { $r5Issues += 'Aperture.api\Auth\AuthEndpoints.cs exists' }
$r5Ok = ($r5Issues.Count -eq 0)
Report 'R4' 'No Endpoints\ folder in Aperture.api' $r5Ok `
    $(if ($r5Ok) { 'Endpoints removed; controllers only' } else { $r5Issues -join '; ' })

# Rule 6 [R5]: No DbContext, EF Core, SqlConnection, FromSql, ExecuteSql, or SqlQuery in Aperture.api\Controllers or Aperture.api\Services
$dbHits = @()
$pattern = '\b(DbContext|MasterCrmDbContext|TenantCrmDbContext|ITenantDbContextFactory|SqlConnection|FromSql\w*|ExecuteSql\w*|SqlQuery\w*)\b|Microsoft\.EntityFrameworkCore'
foreach ($sub in 'Aperture.api\Controllers', 'Aperture.api\Services', 'Aperture.api\Reports') {
    foreach ($f in (Get-CsFiles (Join-Path $App $sub))) {
        $m = Select-String -Path $f.FullName -Pattern $pattern
        if ($m) { $dbHits += "$($f.Name)($($m.Count))" }
    }
}
$r6Ok = ($dbHits.Count -eq 0)
Report 'R5' 'No DbContext, EF Core, or SQL in Aperture.api\Controllers, Services, or Reports' $r6Ok `
    $(if ($r6Ok) { '0 DB/EF/SQL references' } else { "$($dbHits.Count) files: $(($dbHits | Select-Object -First 8) -join ', ')" })

# Rule 7 [R5]: Client (Aperture) is View-only — no Aperture\Controllers\ folder, and only *Client.cs under Aperture\Views\ calls ApiClient, OfflineStore, or Lookups
$clientCtrlDir = Join-Path $App 'Aperture\Controllers'
$r7Issues = @()
if (Test-Path $clientCtrlDir) { $r7Issues += 'Aperture\Controllers exists' }
$clientCallPattern = 'ApiClient\.\w+Async|OfflineStore|Lookups\.\w+Async'
foreach ($f in (Get-CsFiles (Join-Path $App 'Aperture\Views'))) {
    if ($f.Name -like '*Client.cs') { continue }
    $m = Select-String -Path $f.FullName -Pattern $clientCallPattern
    if ($m) { $r7Issues += "$($f.Name)($($m.Count))" }
}
$r7Ok = ($r7Issues.Count -eq 0)
Report 'R5' 'Aperture is View-only (no Aperture\Controllers\, only *Client.cs calls ApiClient/OfflineStore/Lookups)' $r7Ok `
    $(if ($r7Ok) { 'no Aperture\Controllers\, 0 direct view calls' } else { ($r7Issues | Select-Object -First 8) -join ', ' })

Say ("Summary (phase {0}): {1} of 7 passed, {2} required failures, {3} deferred failures" -f $Phase, (7 - $totalFails), $requiredFails, ($totalFails - $requiredFails))
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($requiredFails -gt 0) { exit 1 } else { exit 0 }
