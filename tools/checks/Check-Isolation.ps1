# Phase 6 (LF-R7): Read-only multi-tenant SQL isolation proof.
# Connects to MonsterASP as Tenant A's per-tenant SQL login (resolved from MasterCrm encrypted credentials first,
# falling back to appsettings.json / user-secrets; password NEVER printed), and proves:
#   1. Tenant A's own Customers table IS readable (sanity check that the login works).
#   2. Cross-tenant query to Tenant B's Customers table is denied with SQL Msg 916 (or 229).
#   3. Cross-database query to MasterCrm's Companies table is denied with SQL Msg 916 or 229.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-Isolation.ps1 [-Out <file>]
param([string]$Out = '')
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'check-isolation.txt' }
$lines = New-Object System.Collections.Generic.List[string]
function Say([string]$s) { $lines.Add($s); Write-Host $s }
$fails = 0
function Check([bool]$ok, [string]$what) { if ($ok) { Say "PASS  $what" } else { Say "FAIL  $what"; $script:fails++ } }

$apiProj = Join-Path $App 'Aperture.api\Aperture.api.csproj'
$settings = Get-Content (Join-Path $App 'Aperture.api\appsettings.json') -Raw | ConvertFrom-Json

$secretMap = @{}
foreach ($line in (& dotnet user-secrets list --project $apiProj 2>$null)) {
    $idx = $line.IndexOf(' = ')
    if ($idx -gt 0) { $secretMap[$line.Substring(0, $idx).Trim()] = $line.Substring($idx + 3).Trim() }
}

function Parse-Cs([string]$cs) {
    $m = @{}
    foreach ($part in $cs -split ';') {
        $kv = $part -split '=', 2
        if ($kv.Count -eq 2) { $m[$kv[0].Trim()] = $kv[1].Trim() }
    }
    $m
}

function Get-ConnStr([string]$name) {
    $v = [string]$settings.ConnectionStrings.$name
    if (-not [string]::IsNullOrWhiteSpace($v)) { return $v }
    $k = "ConnectionStrings:$name"
    if ($secretMap.ContainsKey($k)) { return $secretMap[$k] }
    return ''
}

function MasterQuery([string]$q) {
    $res = & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $App 'tools\Invoke-AppSql.ps1') -Database 'MasterCrm' -Query "SET NOCOUNT ON; $q"
    if ($LASTEXITCODE -ne 0) { throw 'MasterCrm query failed' }
    ($res | Where-Object { $_ -and $_.Trim() -ne '' } | Select-Object -First 1).Trim()
}

# Resolve Master DB name, Tenant A DB info, and Tenant B DB name
$masterCs = Parse-Cs (Get-ConnStr 'MasterCrm')
$masterDbName = $masterCs['Database']
$rowA = (MasterQuery "SELECT TOP (1) ServerName + '|' + DatabaseName + '|' + ISNULL(CredentialKey,'') + '|' + ISNULL(SqlUserId,'') + '|' + ISNULL(SqlPasswordEnc,'') FROM dbo.CompanyDatabases WHERE CompanyId = 1 AND IsActive = 1 ORDER BY CompanyDatabaseId") -split '\|', 5
$tenantBDbName = MasterQuery "SELECT TOP (1) DatabaseName FROM dbo.CompanyDatabases WHERE CompanyId = 2 AND IsActive = 1 ORDER BY CompanyDatabaseId"

$serverA = $rowA[0]
$dbA = $rowA[1]
$credKeyA = $rowA[2]
$sqlUserA = $rowA[3]
$sqlPassEncA = $rowA[4]
$sqlPassA = $null
$credSource = ''

if (-not [string]::IsNullOrWhiteSpace($sqlUserA) -and -not [string]::IsNullOrWhiteSpace($sqlPassEncA)) {
    # Decrypt using Aperture.infrastructure.dll's SecretProtector (requires PowerShell 7+/.NET 9; PS 5.1 falls back below)
    try {
        $infraDll = Join-Path $Scratch 'build\api\Aperture.infrastructure.dll'
        if (-not (Test-Path $infraDll)) { throw "Built API not found at $infraDll (run Build-All.ps1 first)." }
        Add-Type -Path $infraDll
        $mk = $secretMap['Secrets:MasterKey']
        if ([string]::IsNullOrWhiteSpace($mk)) { throw 'Secrets:MasterKey missing in user-secrets; cannot decrypt MasterCrm credentials.' }
        $prot = [Aperture.infrastructure.services.SecretProtector]::FromBase64($mk)
        $sqlPassA = $prot.Unprotect($sqlPassEncA)
        $credSource = 'MasterCrm encrypted credentials (SecretProtector)'
    }
    catch {
        $sqlPassA = $null
    }
}
if ([string]::IsNullOrWhiteSpace($sqlPassA)) {
    # Fallback to TenantCredentials:TenantA or ConnectionStrings:TenantA_Aperture
    if ($settings.TenantCredentials -and $settings.TenantCredentials.$credKeyA) {
        $sqlUserA = [string]$settings.TenantCredentials.$credKeyA.UserId
        $sqlPassA = [string]$settings.TenantCredentials.$credKeyA.Password
        $credSource = "appsettings.json TenantCredentials:$credKeyA fallback"
    }
    if ([string]::IsNullOrWhiteSpace($sqlUserA) -or [string]::IsNullOrWhiteSpace($sqlPassA)) {
        $tacs = Parse-Cs (Get-ConnStr 'TenantA_Aperture')
        $sqlUserA = $tacs['User Id']
        $sqlPassA = $tacs['Password']
        $credSource = 'ConnectionStrings:TenantA_Aperture fallback'
    }
}

if ([string]::IsNullOrWhiteSpace($sqlUserA) -or [string]::IsNullOrWhiteSpace($sqlPassA)) {
    throw 'Could not resolve Tenant A SQL credentials.'
}

Say "Tenant A login: $sqlUserA (source: $credSource; password never printed)"
Say "Target DBs: TenantA=$dbA, TenantB=$tenantBDbName, Master=$masterDbName"

function Invoke-AsTenantA([string]$query) {
    $env:SQLCMDPASSWORD = $sqlPassA
    try {
        $outText = (& sqlcmd -S $serverA -d $dbA -U $sqlUserA -N -l 30 -I -W -h -1 -Q $query 2>&1 | Out-String).Trim()
        return @{ Code = $LASTEXITCODE; Text = $outText }
    }
    finally {
        Remove-Item Env:\SQLCMDPASSWORD -ErrorAction SilentlyContinue
    }
}

# 1. Sanity: Tenant A login CAN read its own Customers table
$own = Invoke-AsTenantA 'SET NOCOUNT ON; SELECT COUNT(*) FROM dbo.Customers;'
$ownOk = ($own.Code -eq 0 -and $own.Text -match '^\d+$' -and [int]$own.Text -gt 0)
Check $ownOk "Tenant A login reads own dbo.Customers (count=$($own.Text))"

# 2. Cross-tenant: Tenant A login DENIED on Tenant B dbo.Customers (expect Msg 916)
$crossB = Invoke-AsTenantA "SELECT TOP (1) * FROM [$tenantBDbName].dbo.Customers;"
$msgB = if ($crossB.Text -match 'Msg (\d+)') { $matches[1] } else { 'none' }
Check ($msgB -eq '916' -or $msgB -eq '229') "Tenant A -> Tenant B ([$tenantBDbName].dbo.Customers) denied with Msg $msgB (expected 916)"
Say "  detail: $($crossB.Text -replace '\r?\n', ' ')"

# 3. Cross-database: Tenant A login DENIED on MasterCrm dbo.Companies (expect Msg 916 or 229)
$crossM = Invoke-AsTenantA "SELECT TOP (1) * FROM [$masterDbName].dbo.Companies;"
$msgM = if ($crossM.Text -match 'Msg (\d+)') { $matches[1] } else { 'none' }
Check ($msgM -eq '916' -or $msgM -eq '229') "Tenant A -> Master ([$masterDbName].dbo.Companies) denied with Msg $msgM (expected 916 or 229)"
Say "  detail: $($crossM.Text -replace '\r?\n', ' ')"

Say $(if ($fails) { "$fails FAILED" } else { 'ALL PASSED' })
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($fails) { exit 1 }
