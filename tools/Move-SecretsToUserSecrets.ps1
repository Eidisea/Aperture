<#
  Phase 6 (SEC-06 / LF-R7): Run by the USER on their development laptop.
  1. Ensures Secrets:MasterKey (32-byte Base64 AES-256-GCM key) exists in dotnet user-secrets for Aperture.api.
  2. Copies ConnectionStrings:*, Jwt:Key, and Reports:OwnerPassword from Aperture.api\appsettings.json into dotnet user-secrets.
  3. Runs 'dotnet run --project Aperture.api -- protect-tenant-credentials' to encrypt TenantCredentials:* into MasterCrm.dbo.CompanyDatabases.
  4. Blanks those secret values in Aperture.api\appsettings.json (keeping key structure intact).
  Prints key NAMES only — NEVER prints any secret value or password!

  Run from the "Aperture CRM" folder:
    powershell -ExecutionPolicy Bypass -File tools\Move-SecretsToUserSecrets.ps1
#>
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)

$apiProj = 'Aperture.api\Aperture.api.csproj'
$appSettingsPath = 'Aperture.api\appsettings.json'
if (-not (Test-Path $appSettingsPath)) { throw "$appSettingsPath not found." }

function Get-UserSecretKeys {
    $keys = @{}
    $lines = & dotnet user-secrets list --project $apiProj 2>$null
    foreach ($line in $lines) {
        if ($line -match '^([^=\s]+)\s*=') { $keys[$matches[1].Trim()] = $true }
    }
    $keys
}

$existingKeys = Get-UserSecretKeys

# 1. Create 32-byte Base64 Secrets:MasterKey if absent
if (-not $existingKeys.ContainsKey('Secrets:MasterKey')) {
    $bytes = New-Object byte[] 32
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $rng.GetBytes($bytes)
    $rng.Dispose()
    $b64 = [Convert]::ToBase64String($bytes)
    & dotnet user-secrets set 'Secrets:MasterKey' $b64 --project $apiProj | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Failed to set Secrets:MasterKey in user-secrets.' }
    Write-Host 'SET   Secrets:MasterKey (generated 32-byte AES-256-GCM key)' -ForegroundColor Green
}
else {
    Write-Host 'KEEP  Secrets:MasterKey (already present in user-secrets)' -ForegroundColor Cyan
}

# 2. Read appsettings.json and move secrets into dotnet user-secrets
$json = Get-Content $appSettingsPath -Raw | ConvertFrom-Json
$moved = New-Object System.Collections.Generic.List[string]

if ($json.ConnectionStrings) {
    foreach ($prop in $json.ConnectionStrings.PSObject.Properties) {
        $val = [string]$prop.Value
        if (-not [string]::IsNullOrWhiteSpace($val)) {
            $k = "ConnectionStrings:$($prop.Name)"
            & dotnet user-secrets set $k $val --project $apiProj | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "Failed to set $k" }
            $moved.Add($k)
        }
    }
}

if ($json.Jwt -and -not [string]::IsNullOrWhiteSpace([string]$json.Jwt.Key)) {
    & dotnet user-secrets set 'Jwt:Key' ([string]$json.Jwt.Key) --project $apiProj | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Failed to set Jwt:Key' }
    $moved.Add('Jwt:Key')
}

if ($json.Reports -and -not [string]::IsNullOrWhiteSpace([string]$json.Reports.OwnerPassword)) {
    & dotnet user-secrets set 'Reports:OwnerPassword' ([string]$json.Reports.OwnerPassword) --project $apiProj | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Failed to set Reports:OwnerPassword' }
    $moved.Add('Reports:OwnerPassword')
}

foreach ($k in $moved) { Write-Host "MOVED $k -> dotnet user-secrets" -ForegroundColor Green }

# 3. Encrypt tenant credentials into MasterCrm.dbo.CompanyDatabases (reads TenantCredentials from appsettings.json before blanking)
Write-Host 'Running protect-tenant-credentials against MasterCrm...' -ForegroundColor Cyan
& dotnet run --project $apiProj -- protect-tenant-credentials
if ($LASTEXITCODE -ne 0) { throw 'protect-tenant-credentials failed; appsettings.json was NOT modified.' }

# 4. Blank moved secrets and TenantCredentials in appsettings.json
if ($json.ConnectionStrings) {
    foreach ($prop in $json.ConnectionStrings.PSObject.Properties) { $prop.Value = '' }
}
if ($json.Jwt) { $json.Jwt.Key = '' }
if ($json.Reports) { $json.Reports.OwnerPassword = '' }
if ($json.TenantCredentials) {
    foreach ($tProp in $json.TenantCredentials.PSObject.Properties) {
        if ($tProp.Value) {
            if ($tProp.Value.PSObject.Properties['UserId']) { $tProp.Value.UserId = '' }
            if ($tProp.Value.PSObject.Properties['Password']) { $tProp.Value.Password = '' }
        }
    }
}

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[IO.File]::WriteAllText((Resolve-Path $appSettingsPath).Path, ($json | ConvertTo-Json -Depth 10), $utf8NoBom)
Write-Host 'BLANKED secrets in Aperture.api\appsettings.json (keys preserved, values emptied).' -ForegroundColor Green
Write-Host 'Done. Zero secret values were printed.' -ForegroundColor Green
