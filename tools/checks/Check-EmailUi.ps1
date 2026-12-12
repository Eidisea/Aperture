# Phase 8 (D7) screens: runs tools\p8beh (text only, off-screen, posted clicks) against its own test API on -Port with the stand-in
# Gmail (Email:UseFakeGmail, Development only), a key made for this run and test recipient = customer A's seeded example.com address.
# Picks two at-risk customers of tenant B with an email and no pending action, ticks "OK to send promos by email" for them, and at
# the end prints the rows the run made, deletes them, puts consent back, disconnects and stops the API.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-EmailUi.ps1 [-Port 7199] [-Source <api build>] [-Out <file>]
param([int]$Port = 7199, [string]$Source = '', [string]$Out = '')
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'check-email-ui.txt' }
function Sql([string]$q) { & powershell -NoProfile -ExecutionPolicy Bypass -File "$App\tools\Invoke-AppSql.ps1" -Database TenantB_Aperture -Query "SET NOCOUNT ON; $q" 2>&1 | Where-Object { $_ -and $_ -notmatch 'rows affected' } }

$pick = @(Sql "SELECT TOP 2 CONCAT(c.CustomerId, '|', c.EmailAddress, '|', c.CustomerName) FROM dbo.Customers c JOIN dbo.vw_CustomerRisk r ON r.CustomerId = c.CustomerId WHERE r.Segment IN (N'At risk', N'Lost') AND c.IsActive = 1 AND c.EmailAddress LIKE N'%_@_%._%' AND c.EmailOptIn = 0 AND c.EmailOptOutAt IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.RetentionActions a WHERE a.CustomerId = c.CustomerId AND a.Status = N'Pending') ORDER BY r.LifetimeValue DESC" |
    ForEach-Object { $p = "$_".Trim() -split '\|'; if ($p.Count -ge 3) { [pscustomobject]@{ Id = [int]$p[0]; Email = $p[1]; Name = $p[2] } } })
if ($pick.Count -lt 2) { throw "Tenant B needs 2 at-risk customers with an email and no pending action (found $($pick.Count))." }
$A, $B = $pick
$ids = ($pick.Id) -join ','
"customers: A #$($A.Id) $($A.Name), B #$($B.Id) $($B.Name)"
Sql "UPDATE dbo.Customers SET EmailOptIn = 1, EmailOptInAt = DATEADD(HOUR, 8, SYSUTCDATETIME()), EmailOptInSource = N'Counter', EmailOptInByUserId = (SELECT TOP (1) UserId FROM dbo.Users WHERE IsActive = 1 ORDER BY UserId) WHERE CustomerId IN ($ids)"

& "$PSScriptRoot\Stop-TestApi.ps1" -Port $Port | Out-Null
$keep = @{ F = $env:Email__UseFakeGmail; K = $env:Secrets__MasterKey; R = $env:Email__TestRecipients }
$env:Email__UseFakeGmail = 'true'
$env:Secrets__MasterKey = [Convert]::ToBase64String((1..32 | ForEach-Object { [byte](Get-Random -Maximum 256) }))
$env:Email__TestRecipients = $A.Email
try { & "$PSScriptRoot\Start-TestApi.ps1" -Port $Port -Source $Source | Select-Object -Last 1 }
finally { $env:Email__UseFakeGmail = $keep.F; $env:Secrets__MasterKey = $keep.K; $env:Email__TestRecipients = $keep.R }
try {
    & "$PSScriptRoot\Invoke-Harness.ps1" -Name p8beh -HarnessArgs "$($A.Id),$($B.Id),$($A.Name),$($B.Name)" -Out $Out | Out-Null
    Get-Content $Out -Encoding utf8
}
finally {
    "--- removing what the check made (rows printed first)"
    Sql "SELECT CONCAT('EmailSends ', SendId, ' action ', ActionId, ' customer ', CustomerId, ' ', Status, ' ', ToAddress) FROM dbo.EmailSends WHERE CustomerId IN ($ids); SELECT CONCAT('RetentionActions ', ActionId, ' customer ', CustomerId, ' ', Status, ' ', CONVERT(varchar(19), CreatedAt, 120)) FROM dbo.RetentionActions WHERE CustomerId IN ($ids) AND ActionTypeId = (SELECT ActionTypeId FROM dbo.RetentionActionTypes WHERE Code = N'EMAIL_OFFER')"
    Sql "BEGIN TRAN; DELETE FROM dbo.EmailSends WHERE CustomerId IN ($ids); DELETE FROM dbo.RetentionActions WHERE CustomerId IN ($ids) AND ActionTypeId = (SELECT ActionTypeId FROM dbo.RetentionActionTypes WHERE Code = N'EMAIL_OFFER'); DELETE FROM dbo.GmailConnections; UPDATE dbo.Customers SET EmailOptIn = 0, EmailOptInAt = NULL, EmailOptInSource = NULL, EmailOptInByUserId = NULL, EmailOptOutAt = NULL, UnsubscribeToken = NULL WHERE CustomerId IN ($ids); COMMIT; SELECT CONCAT('left: sends ', (SELECT COUNT(*) FROM dbo.EmailSends WHERE CustomerId IN ($ids)), ', consent ', (SELECT COUNT(*) FROM dbo.Customers WHERE CustomerId IN ($ids) AND (EmailOptIn = 1 OR EmailOptOutAt IS NOT NULL OR UnsubscribeToken IS NOT NULL)))"
    & "$PSScriptRoot\Stop-TestApi.ps1" -Port $Port | Select-Object -Last 1
}
