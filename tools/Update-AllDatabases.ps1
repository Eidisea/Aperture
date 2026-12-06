<#
  Applies pending EF Core migrations to the master database and to EVERY tenant database
  (Tenant A, B and C), using the connection strings in Aperture.api/appsettings.json.
  Run from the "Aperture CRM" folder:   powershell -ExecutionPolicy Bypass -File tools\Update-AllDatabases.ps1
#>
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
dotnet tool restore | Out-Null

$settings = Get-Content 'Aperture.api\appsettings.json' -Raw | ConvertFrom-Json
$common = @('--project', 'Aperture.infrastructure', '--startup-project', 'Aperture.api')

Write-Host '== Master (MasterCrmDbContext)' -ForegroundColor Cyan
dotnet ef database update --context MasterCrmDbContext @common
if ($LASTEXITCODE -ne 0) { throw 'Master update failed' }

foreach ($name in 'TenantA_Aperture', 'TenantB_Aperture', 'TenantC_Aperture') {
    Write-Host "== $name (TenantCrmDbContext)" -ForegroundColor Cyan
    dotnet ef database update --context TenantCrmDbContext @common --no-build `
        --connection $settings.ConnectionStrings.$name
    if ($LASTEXITCODE -ne 0) { throw "$name update failed" }
}
Write-Host 'All databases are up to date.' -ForegroundColor Green
