<#
  Runs a query or a .sql file against one of the databases named in Aperture.api\appsettings.json
  (MasterCrm, TenantA_Aperture, TenantB_Aperture, TenantC_Aperture). The password never reaches the console.
  Examples (from the "Aperture CRM" folder):
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantA_Aperture -Query "SELECT COUNT(*) FROM dbo.Purchases"
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database TenantA_Aperture -File database\cleanup\Cleanup_TenantA_TestData.sql
#>
param(
    [Parameter(Mandatory = $true)][string]$Database,
    [string]$Query,
    [string]$File,
    [switch]$Table,  # column headers and padding, for reading results
    [switch]$Raw     # one long value per row, never cut (FOR JSON exports)
)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$settings = Get-Content 'Aperture.api\appsettings.json' -Raw | ConvertFrom-Json
$cs = [string]$settings.ConnectionStrings.$Database
if ([string]::IsNullOrWhiteSpace($cs)) {
    # Phase 6 (SEC-06): fall back to dotnet user-secrets when appsettings.json has blanked secrets
    $prefix = "ConnectionStrings:$Database = "
    $secretLine = (& dotnet user-secrets list --project 'Aperture.api\Aperture.api.csproj' 2>$null | Where-Object { $_.StartsWith($prefix) } | Select-Object -First 1)
    if ($secretLine) { $cs = $secretLine.Substring($prefix.Length).Trim() }
}
if ([string]::IsNullOrWhiteSpace($cs)) { throw "No connection string named '$Database' in Aperture.api\appsettings.json or user-secrets." }
$map = @{}
foreach ($part in $cs -split ';') { $kv = $part -split '=', 2; if ($kv.Count -eq 2) { $map[$kv[0].Trim()] = $kv[1].Trim() } }
$env:SQLCMDPASSWORD = $map['Password']
$args = @('-S', $map['Server'], '-d', $map['Database'], '-U', $map['User Id'], '-C', '-N', '-l', '60', '-b', '-I', '-f', '65001')   # -I: QUOTED_IDENTIFIER ON (filtered indexes)
if ($Raw) { $args += @('-y', '0') } elseif (-not $Table) { $args += @('-h', '-1', '-W') } else { $args += @('-W', '-s', ' | ') }
if ($Query) { $args += @('-Q', $Query) }
if ($File) { $args += @('-i', $File) }
& sqlcmd @args
$code = $LASTEXITCODE
Remove-Item Env:\SQLCMDPASSWORD -ErrorAction SilentlyContinue
exit $code
