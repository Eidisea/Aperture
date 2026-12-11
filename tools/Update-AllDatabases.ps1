<#
  Applies pending EF Core migrations to the master database and to EVERY tenant database
  (Tenant A, B and C), using the connection strings in Aperture.api/appsettings.json.
  Pass -Only <DatabaseName> (MasterCrm, TenantA_Aperture, TenantB_Aperture, TenantC_Aperture) to update just one.
  Run from the "Aperture CRM" folder:   powershell -ExecutionPolicy Bypass -File tools\Update-AllDatabases.ps1 [-Only TenantC_Aperture]
#>
param(
    [ValidateSet('', 'MasterCrm', 'TenantA_Aperture', 'TenantB_Aperture', 'TenantC_Aperture')]
    [string]$Only = ''
)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
dotnet tool restore | Out-Null

$settings = Get-Content 'Aperture.api\appsettings.json' -Raw | ConvertFrom-Json
$common = @('--project', 'Aperture.infrastructure', '--startup-project', 'Aperture.api')
$built = $false

if (-not $Only -or $Only -eq 'MasterCrm') {
    Write-Host '== Master (MasterCrmDbContext)' -ForegroundColor Cyan
    dotnet ef database update --context MasterCrmDbContext @common
    if ($LASTEXITCODE -ne 0) { throw 'Master update failed' }
    $built = $true
}

$tenants = if ($Only -and $Only -ne 'MasterCrm') { @($Only) } elseif (-not $Only) { @('TenantA_Aperture', 'TenantB_Aperture', 'TenantC_Aperture') } else { @() }
foreach ($name in $tenants) {
    Write-Host "== $name (TenantCrmDbContext)" -ForegroundColor Cyan
    $extra = if ($built) { @('--no-build') } else { @() }
    dotnet ef database update --context TenantCrmDbContext @common @extra `
        --connection $settings.ConnectionStrings.$name
    if ($LASTEXITCODE -ne 0) { throw "$name update failed" }
    $built = $true
}
Write-Host $(if ($Only) { "$Only is up to date." } else { 'All databases are up to date.' }) -ForegroundColor Green
