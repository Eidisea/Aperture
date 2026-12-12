<#
  Seeds Tenant B (COMP002, Lens & Light, the Lab 2 demo store) once: store lists, items with stock, 214 customers,
  about 1,000 receipts, 240 inquiries, 210 complaints, 240 feedback and 210 retention actions (Revisions R3: 200+ rows in
  every table the KPIs and graphs read). Dates are relative to today, so the SQL is regenerated each run. Skips itself if
  Tenant B already has purchases. To redo it (for example on the demo morning), run Aperture.infrastructure\Database\Maintenance\Reset_TenantB_Seed.sql first.
  Run from the "Aperture CRM" folder:   powershell -ExecutionPolicy Bypass -File tools\Seed-TenantB.ps1
  Needs sqlcmd, and the Lens & Light users (start Aperture.api once in Development so it seeds them).
#>
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$settings = Get-Content 'Aperture.api\appsettings.json' -Raw | ConvertFrom-Json

function Parse($cs) {
    $map = @{}
    foreach ($part in $cs -split ';') { $kv = $part -split '=', 2; if ($kv.Count -eq 2) { $map[$kv[0].Trim()] = $kv[1].Trim() } }
    $map
}
function Run-Sql($cs, $query, $file, $vars) {
    $p = Parse $cs
    $env:SQLCMDPASSWORD = $p['Password']
    $a = @('-S', $p['Server'], '-d', $p['Database'], '-U', $p['User Id'], '-C', '-N', '-l', '60', '-b', '-W')
    if ($query) { $a += @('-h', '-1', '-Q', $query) }
    if ($file) { $a += @('-i', $file, '-f', '65001') }
    foreach ($k in $vars.Keys) { $a += @('-v', "$k=$($vars[$k])") }
    & sqlcmd @a
    $code = $LASTEXITCODE
    Remove-Item Env:\SQLCMDPASSWORD -ErrorAction SilentlyContinue
    if ($code -ne 0) { throw "sqlcmd failed ($code)" }
}

$ids = Run-Sql $settings.ConnectionStrings.MasterCrm `
    "SET NOCOUNT ON; SELECT UserName + '|' + Id FROM dbo.AspNetUsers WHERE UserName IN ('ana.lenslight', 'jun.lenslight', 'manager2')" $null @{}
$map = @{}; foreach ($line in $ids) { $kv = $line.Trim() -split '\|'; if ($kv.Count -eq 2) { $map[$kv[0]] = $kv[1] } }
foreach ($u in 'ana.lenslight', 'jun.lenslight', 'manager2') {
    if (-not $map[$u]) { throw "User $u not found. Start Aperture.api once (Development) so it seeds the Lens & Light users." }
}

python -I 'Aperture.infrastructure\Database\Seed\make_seed_tenantB.py'
Run-Sql $settings.ConnectionStrings.TenantB_Aperture $null 'Aperture.infrastructure\Database\Seed\Seed_TenantB_LensLight.sql' `
    @{ Staff1Id = $map['ana.lenslight']; Staff2Id = $map['jun.lenslight']; ManagerId = $map['manager2'] }
# retention actions (Phase 12 tables): skipped when the store already has some
Run-Sql $settings.ConnectionStrings.TenantB_Aperture $null 'Aperture.infrastructure\Database\Seed\Seed_TenantB_Retention.sql' `
    @{ Staff1Id = $map['ana.lenslight']; Staff2Id = $map['jun.lenslight']; ManagerId = $map['manager2'] }
Write-Host 'Tenant B seed finished.' -ForegroundColor Green
