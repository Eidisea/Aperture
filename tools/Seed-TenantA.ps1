<#
  Seeds Tenant A (COMP001, Shutter Corner) once: store lists, products with stock, 45 customers,
  200+ purchases, inquiries, complaints and feedback.
  Run from the "Aperture CRM" folder:   powershell -ExecutionPolicy Bypass -File tools\Seed-TenantA.ps1
  Needs sqlcmd. Skips itself if Tenant A already has purchases.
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
    $args = @('-S', $p['Server'], '-d', $p['Database'], '-U', $p['User Id'], '-C', '-N', '-l', '60', '-b', '-h', '-1', '-W')
    if ($query) { $args += @('-Q', $query) }
    if ($file) { $args += @('-i', $file, '-f', '65001') }
    foreach ($k in $vars.Keys) { $args += @('-v', "$k=$($vars[$k])") }
    & sqlcmd @args
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed ($LASTEXITCODE)" }
}

$ids = Run-Sql $settings.ConnectionStrings.MasterCrm `
    "SET NOCOUNT ON; SELECT UserName + '|' + Id FROM dbo.AspNetUsers WHERE UserName IN ('staff@comp001', 'manager@comp001')" $null @{}
$map = @{}; foreach ($line in $ids) { $kv = $line.Trim() -split '\|'; if ($kv.Count -eq 2) { $map[$kv[0]] = $kv[1] } }
if (-not $map['staff@comp001'] -or -not $map['manager@comp001']) { throw 'Start Aperture.api once first so the COMP001 users are seeded.' }

python -I 'Aperture.infrastructure\Database\Seed\make_seed_tenantA.py'
Run-Sql $settings.ConnectionStrings.TenantA_Aperture $null 'Aperture.infrastructure\Database\Seed\Seed_TenantA_ShutterCorner.sql' `
    @{ StaffId = $map['staff@comp001']; ManagerId = $map['manager@comp001'] }
Write-Host 'Tenant A seed finished.' -ForegroundColor Green
