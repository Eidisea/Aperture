# Phases C & D Verification: 4-Pillar Promotion Grounds Dossier, Rule Eligibility Guardrails, and Autonomous Retention Engine.
# Runs safely against Tenant C on test API port 7199 (Gmail NOT connected -> 0 real emails can ever be sent).
# Restores all test rules/actions/runs and AutoRetentionEnabled = 0 in finally.
param([int]$Port = 7199)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\Common.ps1"

$base = "https://localhost:$Port"
$fails = 0
function Check([bool]$ok, [string]$what, [string]$detail = '') {
    $msg = if ($detail) { "$what -- $detail" } else { $what }
    if ($ok) { Write-Host "PASS  $msg" } else { $script:fails++; Write-Host "FAIL  $msg" }
}

Add-Type @"
using System.Net;
public class DevCertBypassAuto {
    public static void Enable() {
        ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
    }
}
"@
[DevCertBypassAuto]::Enable()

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
        return @{ Status = $code; Data = $null; Raw = $raw }
    }
}

$devSettings = Get-Content (Join-Path $App 'Aperture.api\appsettings.Development.json') -Raw | ConvertFrom-Json
$adminPass = ($devSettings.SeedUsers | Where-Object { $_.Username -eq 'aperture.admin' }).Password

$tempRuleId = $null
$tempRunIds = New-Object System.Collections.Generic.List[int]

try {
    Write-Host "== Check-Automation & 4-Pillar Dossier (Tenant C, port $Port)"
    $login = Api-Call 'POST' 'auth/login' '' @{ username = 'aperture.admin'; password = $adminPass }
    Check ($login.Status -eq 200) 'Admin login on Tenant C'
    $token = $login.Data.token

    # 1. Settings include new Phase D / P7 fields and AutoRetentionEnabled is false (safe demo default)
    $st = Api-Call 'GET' 'tenant/settings' $token
    Check ($st.Status -eq 200 -and $st.Data.autoRetentionEnabled -eq $false -and $st.Data.promoConversionWindowDays -ge 1) `
        'GET /tenant/settings exposes autoRetentionEnabled=false and promoConversionWindowDays' `
        "auto=$($st.Data.autoRetentionEnabled) hour=$($st.Data.autoRetentionRunHour) win=$($st.Data.promoConversionWindowDays) hold=$($st.Data.promoHoldoutPercent)"

    # 2. GET /tenant/retention/automation status endpoint
    $auto = Api-Call 'GET' 'tenant/retention/automation' $token
    Check ($auto.Status -eq 200 -and $auto.Data.autoRetentionEnabled -eq $false) `
        'GET /tenant/retention/automation returns live status' `
        "gmail=$($auto.Data.gmailConnected) cap=$($auto.Data.sentToday)/$($auto.Data.dailyCap)"

    # 3. Create temporary AutoQueue rule with MinLifetimeValue + BlockIfOpenComplaint guardrails
    $ruleName = "Verify AutoQueue " + [Guid]::NewGuid().ToString('N').Substring(0, 6)
    $createRule = Api-Call 'POST' 'tenant/retention/rules' $token @{
        name = $ruleName
        businessReason = 'Verification test for AutoQueue execution and MinLifetimeValue guardrail'
        targetSegment = 'At risk'
        priority = 999
        isActive = $true
        minLifetimeValue = 99999999
        blockIfOpenComplaint = $true
        executionMode = 'AutoQueue'
        conditions = @(
            @{ logicalGroup = 1; metric = 'DaysSinceLastPurchase'; operator = 'GTE'; thresholdValue = 1 }
        )
    }
    Check ($createRule.Status -eq 200 -and $createRule.Data.executionMode -eq 'AutoQueue' -and $createRule.Data.minLifetimeValue -eq 99999999 -and $createRule.Data.blockIfOpenComplaint -eq $true) `
        'POST /tenant/retention/rules persists ExecutionMode, MinLifetimeValue, and BlockIfOpenComplaint' `
        "ruleId=$($createRule.Data.ruleId)"
    $tempRuleId = $createRule.Data.ruleId

    # 4. Run automation sweep on demand (MinLifetimeValue = 99,999,999 ensures guardrail skips everyone cleanly with 0 side effects!)
    $run = Api-Call 'POST' 'tenant/retention/automation/run-now' $token @{}
    Check ($run.Status -eq 200 -and $run.Data.status -eq 'Completed' -and $run.Data.triggerKind -eq 'ManualRun' -and $run.Data.emailsAutoSent -eq 0 -and $run.Data.actionsQueued -eq 0) `
        'POST /tenant/retention/automation/run-now completes cleanly and enforces MinLifetimeValue guardrail' `
        "runId=$($run.Data.runId) rules=$($run.Data.rulesEvaluated) skipped=$($run.Data.skippedCount)"
    if ($run.Data.runId) { $tempRunIds.Add([int]$run.Data.runId) }

    # 5. Verify run persisted in GET /tenant/retention/automation
    $auto2 = Api-Call 'GET' 'tenant/retention/automation' $token
    $foundRun = @($auto2.Data.recentRuns | Where-Object { $_.runId -eq $run.Data.runId }).Count -eq 1
    Check $foundRun 'RetentionAutomationRuns row appears in GET /tenant/retention/automation'

    # 6. Verify 4-Pillar Promotion Grounds Dossier on POST /tenant/email/preview
    $templates = (Api-Call 'GET' 'tenant/email/templates?size=10' $token).Data.items
    $risk = (Api-Call 'GET' 'tenant/risk?page=1&size=10' $token).Data.items
    if ($templates.Count -gt 0 -and $risk.Count -gt 0) {
        $prev = Api-Call 'POST' 'tenant/email/preview' $token @{
            templateId = $templates[0].templateId
            customerIds = @([int]$risk[0].customerId)
        }
        $p0 = if ($prev.Data -and $prev.Data.Count -gt 0) { $prev.Data[0] } else { $null }
        $hasDossier = ($null -ne $p0 -and $null -ne $p0.dossier -and $null -ne $p0.dossier.triggerGrounds -and $null -ne $p0.dossier.offerGrounds -and -not [string]::IsNullOrWhiteSpace($p0.dossier.offerGrounds.offerRationaleSummary) -and $null -ne $p0.dossier.complianceGrounds)
        Check $hasDossier 'POST /tenant/email/preview returns 4-Pillar PromotionGroundsDossier with offerRationaleSummary' `
            "summary=$($p0.dossier.offerGrounds.offerRationaleSummary)"
    } else {
        Check $false 'Tenant C has templates & risk customers for preview check'
    }

    # 7. Verify Tenant B send evidence endpoint returns 4-Pillar Dossier (read-only!)
    $bPass = ($devSettings.SeedUsers | Where-Object { $_.Username -eq 'manager.lenslight' }).Password
    $bLogin = Api-Call 'POST' 'auth/login' '' @{ username = 'manager.lenslight'; password = $bPass }
    if ($bLogin.Status -eq 200) {
        $bToken = $bLogin.Data.token
        $sends = (Api-Call 'GET' 'tenant/email/sends' $bToken).Data
        if ($sends -and $sends.Count -gt 0) {
            $sid = $sends[0].sendId
            $ev = Api-Call 'GET' "tenant/email/sends/$sid/evidence" $bToken
            $evOk = ($ev.Status -eq 200 -and $null -ne $ev.Data.dossier -and $null -ne $ev.Data.dossier.triggerGrounds -and $null -ne $ev.Data.dossier.offerGrounds -and $null -ne $ev.Data.dossier.attributionGrounds)
            Check $evOk "GET /tenant/email/sends/$sid/evidence returns 4-Pillar Dossier (Tenant B read-only)" `
                "rationale=$($ev.Data.dossier.offerGrounds.offerRationaleSummary)"
        }
    }
}
finally {
    # Clean up temporary rule, audit rows, and automation run row on Tenant C directly in SQL
    try {
        $secrets = & dotnet user-secrets list --project (Join-Path $App 'Aperture.api\Aperture.api.csproj') 2>$null
        $tcs = ($secrets | Where-Object { $_ -like 'ConnectionStrings:TenantC_Aperture =*' } | Select-Object -First 1) -replace '^ConnectionStrings:TenantC_Aperture\s*=\s*', ''
        if ($tcs) {
            $tconn = New-Object System.Data.SqlClient.SqlConnection($tcs)
            $tconn.Open()
            if ($tempRuleId) {
                $c1 = $tconn.CreateCommand()
                $c1.CommandText = "DELETE FROM dbo.RetentionRuleAudits WHERE RuleId = @rid; DELETE FROM dbo.RetentionRules WHERE RuleId = @rid;"
                $c1.Parameters.AddWithValue('@rid', $tempRuleId) | Out-Null
                $c1.ExecuteNonQuery() | Out-Null
            }
            foreach ($runId in $tempRunIds) {
                $c2 = $tconn.CreateCommand()
                $c2.CommandText = "DELETE FROM dbo.RetentionAutomationRuns WHERE RunId = @id;"
                $c2.Parameters.AddWithValue('@id', $runId) | Out-Null
                $c2.ExecuteNonQuery() | Out-Null
            }
            $c3 = $tconn.CreateCommand()
            $c3.CommandText = "UPDATE dbo.TenantSettings SET AutoRetentionEnabled = 0;"
            $c3.ExecuteNonQuery() | Out-Null
            $tconn.Close()
            Write-Host "  (cleaned up temp rule/run on Tenant C; AutoRetentionEnabled=0 verified)"
        }
    } catch {
        Write-Host "  WARN cleanup failed: $($_.Exception.Message)"
    }
}

Write-Host "Summary: $fails failures"
if ($fails -gt 0) { exit 1 }
