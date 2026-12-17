# Phase B Verification: Auditable User Terms of Service & RA 10173 Clickwrap Gate.
# Proves against test API on 7199 (using a disposable Tenant C user cleaned up in finally):
#  1. New user login returns mustAcceptTerms = true and currentTermsVersion = "2026.1".
#  2. Calling GET /tenant/home before accepting returns 403 with code = "TERMS_ACCEPTANCE_REQUIRED".
#  3. Calling GET /auth/terms/current returns 200 with versionCode = "2026.1", alreadyAccepted = false.
#  4. Calling POST /auth/terms/accept succeeds (200) and persists UserTermsAcceptances.
#  5. Calling GET /tenant/home after accepting returns 200.
#  6. Re-logging in returns mustAcceptTerms = false.
#  7. Cleans up disposable user from MasterCrm & TenantC_Aperture in finally.
param([int]$Port = 7199)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\Common.ps1"

$base = "https://localhost:$Port"
$fails = 0
function Check([bool]$ok, [string]$what, [string]$detail = '') {
    $msg = if ($detail) { "$what -- $detail" } else { $what }
    if ($ok) { Write-Host "PASS  $msg" } else { $script:fails++; Write-Host "FAIL  $msg" }
}

# Accept localhost self-signed dev cert on Windows PowerShell 5.1
Add-Type @"
using System.Net;
using System.Security.Cryptography.X509Certificates;
public class DevCertBypass {
    public static void Enable() {
        ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
    }
}
"@
[DevCertBypass]::Enable()

function Api-Call([string]$Method, [string]$Path, [string]$Token = '', $Body = $null) {
    $headers = @{ Accept = 'application/json' }
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $json = if ($null -ne $Body) { $Body | ConvertTo-Json -Depth 10 } else { $null }
    try {
        if ($null -ne $json) {
            $resp = Invoke-RestMethod -Method $Method -Uri "$base/$Path" -Headers $headers -ContentType 'application/json' -Body $json
        } else {
            $resp = Invoke-RestMethod -Method $Method -Uri "$base/$Path" -Headers $headers
        }
        return @{ Status = 200; Data = $resp; Raw = '' }
    } catch {
        $code = 0; $raw = ''
        if ($_.Exception.Response) {
            $code = [int]$_.Exception.Response.StatusCode
            $sr = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
            $raw = $sr.ReadToEnd()
        }
        $parsed = $null
        try { if ($raw) { $parsed = $raw | ConvertFrom-Json } } catch { }
        return @{ Status = $code; Data = $parsed; Raw = $raw }
    }
}

$devSettings = Get-Content (Join-Path $App 'Aperture.api\appsettings.Development.json') -Raw | ConvertFrom-Json
$adminPass = ($devSettings.SeedUsers | Where-Object { $_.Username -eq 'aperture.admin' }).Password

$createdUserId = $null
$createdUsername = "tos.check." + [Guid]::NewGuid().ToString('N').Substring(0, 6)

try {
    Write-Host "== Check-Terms (port $Port)"
    $adminLogin = Api-Call 'POST' 'auth/login' '' @{ username = 'aperture.admin'; password = $adminPass }
    Check ($adminLogin.Status -eq 200 -and $adminLogin.Data.mustAcceptTerms -eq $false) 'Existing admin login succeeds with mustAcceptTerms=false' "version=$($adminLogin.Data.currentTermsVersion)"
    $adminToken = $adminLogin.Data.token

    # Create disposable staff user on Tenant C
    $createRes = Api-Call 'POST' 'tenant/users' $adminToken @{ fullName = 'ToS Verification User'; username = $createdUsername; role = 'Staff'; branchId = 1 }
    Check ($createRes.Status -eq 200 -and $createRes.Data.temporaryPassword) 'Created disposable Tenant C user' "user=$createdUsername"
    $createdUserId = $createRes.Data.user.userId
    $tempPass = $createRes.Data.temporaryPassword

    # 1. Login as disposable user -> mustAcceptTerms = true
    $uLogin = Api-Call 'POST' 'auth/login' '' @{ username = $createdUsername; password = $tempPass }
    Check ($uLogin.Status -eq 200 -and $uLogin.Data.mustAcceptTerms -eq $true -and $uLogin.Data.currentTermsVersion -eq '2026.1') `
        'New user login returns mustAcceptTerms=true and version 2026.1' "mustAccept=$($uLogin.Data.mustAcceptTerms) ver=$($uLogin.Data.currentTermsVersion)"
    $uToken = $uLogin.Data.token

    # 2. Protected /tenant/home blocked with 403 TERMS_ACCEPTANCE_REQUIRED
    $blocked = Api-Call 'GET' 'tenant/home' $uToken
    Check ($blocked.Status -eq 403 -and $blocked.Data.code -eq 'TERMS_ACCEPTANCE_REQUIRED') `
        'GET /tenant/home returns 403 TERMS_ACCEPTANCE_REQUIRED before acceptance' "status=$($blocked.Status) code=$($blocked.Data.code)"

    # 3. GET /auth/terms/current allowed and returns 2026.1
    $terms = Api-Call 'GET' 'auth/terms/current' $uToken
    Check ($terms.Status -eq 200 -and $terms.Data.versionCode -eq '2026.1' -and $terms.Data.alreadyAccepted -eq $false) `
        'GET /auth/terms/current returns active version 2026.1 with alreadyAccepted=false'

    # 4. POST /auth/terms/accept succeeds
    $acc = Api-Call 'POST' 'auth/terms/accept' $uToken @{ versionCode = '2026.1'; appVersion = 'check-terms-1.0' }
    Check ($acc.Status -eq 200 -and $acc.Data.versionCode -eq '2026.1') `
        'POST /auth/terms/accept records acceptance' "acceptedAt=$($acc.Data.acceptedAt)"

    # 5. GET /tenant/home now allowed (200)
    $homeOk = Api-Call 'GET' 'tenant/home' $uToken
    Check ($homeOk.Status -eq 200) 'GET /tenant/home returns 200 after ToS acceptance' "status=$($homeOk.Status)"

    # 6. Second login returns mustAcceptTerms=false
    $uLogin2 = Api-Call 'POST' 'auth/login' '' @{ username = $createdUsername; password = $tempPass }
    Check ($uLogin2.Status -eq 200 -and $uLogin2.Data.mustAcceptTerms -eq $false) `
        'Subsequent login returns mustAcceptTerms=false'
}
finally {
    if ($createdUserId) {
        try {
            $secrets = & dotnet user-secrets list --project (Join-Path $App 'Aperture.api\Aperture.api.csproj') 2>$null
            $masterCs = ($secrets | Where-Object { $_ -like 'ConnectionStrings:MasterCrm =*' } | Select-Object -First 1) -replace '^ConnectionStrings:MasterCrm\s*=\s*', ''
            if ($masterCs) {
                $conn = New-Object System.Data.SqlClient.SqlConnection($masterCs)
                $conn.Open()
                $cmd = $conn.CreateCommand()
                $cmd.CommandText = "DELETE FROM dbo.AspNetUsers WHERE Id = @id"
                $cmd.Parameters.AddWithValue('@id', $createdUserId) | Out-Null
                $cmd.ExecuteNonQuery() | Out-Null

                $conn.Close()
                $tcs = ($secrets | Where-Object { $_ -like 'ConnectionStrings:TenantC_Aperture =*' } | Select-Object -First 1) -replace '^ConnectionStrings:TenantC_Aperture\s*=\s*', ''
                if ($tcs) {
                    $tconn = New-Object System.Data.SqlClient.SqlConnection($tcs)
                    $tconn.Open()
                    $tcmd = $tconn.CreateCommand()
                    $tcmd.CommandText = "DELETE FROM dbo.Users WHERE UserId = @id"
                    $tcmd.Parameters.AddWithValue('@id', $createdUserId) | Out-Null
                    $tcmd.ExecuteNonQuery() | Out-Null
                    $tconn.Close()
                }
            }
            Write-Host "  (cleaned up disposable user $createdUsername)"
        } catch {
            Write-Host "  WARN cleanup failed: $($_.Exception.Message)"
        }
    }
}

Write-Host "Summary: $fails failures"
if ($fails -gt 0) { exit 1 }
