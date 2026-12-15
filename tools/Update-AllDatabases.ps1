<#
  Applies pending EF Core migrations to the master database and to EVERY tenant database
  (Tenant A, B and C), using the connection strings in Aperture.api/appsettings.json.
  Pass -Only <DatabaseName> (MasterCrm, TenantA_Aperture, TenantB_Aperture, TenantC_Aperture) to update just one.
  Run from the "Aperture CRM" folder:   powershell -ExecutionPolicy Bypass -File tools\Update-AllDatabases.ps1 [-Only TenantC_Aperture]
#>
param(
    [ValidateSet('', 'MasterCrm', 'TenantA_Aperture', 'TenantB_Aperture', 'TenantC_Aperture')]
    [string]$Only = '',
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug'
)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
dotnet tool restore | Out-Null

$settings = Get-Content 'Aperture.api\appsettings.json' -Raw | ConvertFrom-Json
$userSecrets = $null
function Get-ConnStr([string]$name) {
    $val = [string]$settings.ConnectionStrings.$name
    if (-not [string]::IsNullOrWhiteSpace($val)) { return $val }
    if ($null -eq $script:userSecrets) {
        $script:userSecrets = @{}
        foreach ($line in (& dotnet user-secrets list --project 'Aperture.api\Aperture.api.csproj' 2>$null)) {
            $idx = $line.IndexOf(' = ')
            if ($idx -gt 0) { $script:userSecrets[$line.Substring(0, $idx).Trim()] = $line.Substring($idx + 3).Trim() }
        }
    }
    $k = "ConnectionStrings:$name"
    if ($script:userSecrets.ContainsKey($k) -and -not [string]::IsNullOrWhiteSpace($script:userSecrets[$k])) { return $script:userSecrets[$k] }
    throw "No connection string named '$name' in Aperture.api\appsettings.json or user-secrets."
}

$common = @('--project', 'Aperture.infrastructure', '--startup-project', 'Aperture.api', '--configuration', $Configuration)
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
    $efArgs = @('ef', 'database', 'update', '--context', 'TenantCrmDbContext') + $common
    if ($built) { $efArgs += '--no-build' }
    $efArgs += @('--connection', (Get-ConnStr $name))
    & dotnet @efArgs
    if ($LASTEXITCODE -ne 0) { throw "$name update failed" }
    $built = $true
}
Write-Host $(if ($Only) { "$Only is up to date." } else { 'All databases are up to date.' }) -ForegroundColor Green
