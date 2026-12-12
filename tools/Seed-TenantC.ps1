<#
  Seeds Tenant C (COMP003, Aperture Digital Cameras, Premium plan, 3 branches):
  3 active branches, store lists, products with per-branch stock, 100 customers, 380+ non-voided purchases,
  240 inquiries, 70 complaints (Branch 3 slower), 150 feedback, and 90 retention actions.
  Dates are relative to StoreClock.Today (UTC+08:00), so the SQL is regenerated each run.
  Skips itself if Tenant C already has purchases (run Aperture.infrastructure\Database\Maintenance\Reset_TenantC_Seed.sql first to redo).
  Run from the "Aperture CRM" folder:   powershell -ExecutionPolicy Bypass -File tools\Seed-TenantC.ps1
  Needs sqlcmd and the 7 Tenant C users in MasterCrm (run tools\Seed-TenantCUsers.ps1, then start Aperture.api once in Development).
#>
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$settings = Get-Content 'Aperture.api\appsettings.json' -Raw | ConvertFrom-Json

function Get-ConnStr($name) {
    $cs = [string]$settings.ConnectionStrings.$name
    if ([string]::IsNullOrWhiteSpace($cs)) {
        $prefix = "ConnectionStrings:$name = "
        $line = (& dotnet user-secrets list --project 'Aperture.api\Aperture.api.csproj' 2>$null | Where-Object { $_.StartsWith($prefix) } | Select-Object -First 1)
        if ($line) { $cs = $line.Substring($prefix.Length).Trim() }
    }
    if ([string]::IsNullOrWhiteSpace($cs)) { throw "No connection string named '$name' in Aperture.api\appsettings.json or user-secrets." }
    $cs
}
function Parse($cs) {
    $map = @{}
    foreach ($part in $cs -split ';') { $kv = $part -split '=', 2; if ($kv.Count -eq 2) { $map[$kv[0].Trim()] = $kv[1].Trim() } }
    $map
}
function Run-Sql($cs, $query, $file, $vars) {
    $p = Parse $cs
    $env:SQLCMDPASSWORD = $p['Password']
    $a = @('-S', $p['Server'], '-d', $p['Database'], '-U', $p['User Id'], '-C', '-N', '-l', '60', '-b', '-I', '-W')
    if ($query) { $a += @('-h', '-1', '-Q', $query) }
    if ($file) { $a += @('-i', $file, '-f', '65001') }
    foreach ($k in $vars.Keys) { $a += @('-v', "$k=$($vars[$k])") }
    & sqlcmd @a
    $code = $LASTEXITCODE
    Remove-Item Env:\SQLCMDPASSWORD -ErrorAction SilentlyContinue
    if ($code -ne 0) { throw "sqlcmd failed ($code)" }
}

$needed = 'manager.main', 'staff.main', 'manager.itpark', 'staff.itpark', 'manager.seaside', 'staff.seaside'
$inList = ($needed | ForEach-Object { "'$_'" }) -join ', '
$ids = Run-Sql (Get-ConnStr 'MasterCrm') `
    "SET NOCOUNT ON; SELECT UserName + '|' + Id FROM dbo.AspNetUsers WHERE UserName IN ($inList)" $null @{}
$map = @{}
foreach ($line in $ids) {
    $kv = $line.Trim() -split '\|'
    if ($kv.Count -eq 2) { $map[$kv[0]] = $kv[1] }
}
foreach ($u in $needed) {
    if (-not $map[$u]) { throw "User $u not found in MasterCrm. Run tools\Seed-TenantCUsers.ps1 and start Aperture.api once in Development." }
}

python -I 'Aperture.infrastructure\Database\Seed\make_seed_tenantC.py'
if ($LASTEXITCODE -ne 0) { throw 'make_seed_tenantC.py failed' }

$vars = @{
    MgrMainId      = $map['manager.main']
    StaffMainId    = $map['staff.main']
    MgrItParkId    = $map['manager.itpark']
    StaffItParkId  = $map['staff.itpark']
    MgrSeasideId   = $map['manager.seaside']
    StaffSeasideId = $map['staff.seaside']
}

$tenantCs = Get-ConnStr 'TenantC_Aperture'
Run-Sql $tenantCs $null 'Aperture.infrastructure\Database\Seed\Seed_TenantC_ApertureDigital.sql' $vars
Run-Sql $tenantCs $null 'Aperture.infrastructure\Database\Seed\Seed_TenantC_Retention.sql' $vars
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Sync-TenantUsersFromMaster.ps1 -Databases TenantC_Aperture
Write-Host 'Tenant C seed finished.' -ForegroundColor Green
