# Phase 8 (D7, RET-01 to RET-04): the done-when checks for retention emails, in test mode on tenant B, with the Gmail stand-in
# (Email:UseFakeGmail, Development only), so no email leaves the laptop. Starts its own test API on -Port with a key made for
# this run only (never the user's Secrets:MasterKey) and test recipients built from the chosen customers' seeded example.com
# addresses. At the end it prints the rows it made, deletes them, puts the customers' consent back as it was, disconnects, and
# stops the API.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-Email.ps1 [-Port 7199] [-Source <api build>]
param([int]$Port = 7199, [string]$Source = '')
. "$PSScriptRoot\Common.ps1"
$Api = "https://localhost:$Port/"
$fails = 0
function Report([string]$name, [bool]$ok, [string]$detail) {
    if (-not $ok) { $script:fails++ }
    "{0}  {1}  -- {2}" -f $(if ($ok) { 'PASS' } else { 'FAIL' }), $name, $detail
}
function Sql([string]$q) { & powershell -NoProfile -ExecutionPolicy Bypass -File "$App\tools\Invoke-AppSql.ps1" -Database TenantB_Aperture -Query "SET NOCOUNT ON; $q" 2>&1 | Where-Object { $_ -and $_ -notmatch 'rows affected' } }

# ---- four at-risk customers of tenant B with an email, no pending action, no consent yet ----
$pick = @(Sql "SELECT TOP 4 CONCAT(c.CustomerId, '|', c.EmailAddress, '|', c.CustomerName) FROM dbo.Customers c JOIN dbo.vw_CustomerRisk r ON r.CustomerId = c.CustomerId WHERE r.Segment IN (N'At risk', N'Lost') AND c.IsActive = 1 AND c.EmailAddress LIKE N'%_@_%._%' AND c.EmailOptIn = 0 AND c.EmailOptOutAt IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.RetentionActions a WHERE a.CustomerId = c.CustomerId AND a.Status = N'Pending') ORDER BY c.CustomerId" |
    ForEach-Object { $p = "$_".Trim() -split '\|'; if ($p.Count -ge 3) { [pscustomobject]@{ Id = [int]$p[0]; Email = $p[1]; Name = $p[2] } } })
if ($pick.Count -lt 4) { throw "Tenant B needs 4 at-risk customers with an email and no pending action (found $($pick.Count))." }
$A, $B, $C, $D = $pick
$ids = ($pick.Id) -join ','
"customers: A #$($A.Id), B #$($B.Id), C #$($C.Id), D #$($D.Id) (their seeded example.com addresses)"

# ---- the test API: stand-in Gmail, a key for this run, allow-list = a busy address first, then A's own address ----
& "$PSScriptRoot\Stop-TestApi.ps1" -Port $Port | Out-Null
$keep = @{ F = $env:Email__UseFakeGmail; K = $env:Secrets__MasterKey; R = $env:Email__TestRecipients }
$env:Email__UseFakeGmail = 'true'
$env:Secrets__MasterKey = [Convert]::ToBase64String((1..32 | ForEach-Object { [byte](Get-Random -Maximum 256) }))
$env:Email__TestRecipients = "gmail-busy@example.org;$($A.Email)"
try { & "$PSScriptRoot\Start-TestApi.ps1" -Port $Port -Source $Source | Select-Object -Last 1 }
finally { $env:Email__UseFakeGmail = $keep.F; $env:Secrets__MasterKey = $keep.K; $env:Email__TestRecipients = $keep.R }

$m2 = Connect-Api -User manager2 -Api $Api
$adm = Connect-Api -User lenslight.admin -Api $Api
$basic = Connect-Api -User manager -Api $Api
try {
    # 1. plan and role gates
    $r = Invoke-Api -Path 'tenant/email/status' -Token $basic -Api $Api
    Report 'Shutter Corner (Basic) gets 403 from the email routes' ($r.Status -eq 403) "HTTP $($r.Status) '$($r.Json.detail)'"
    $r = Invoke-Api -Method POST -Path 'tenant/email/send' -Token $basic -Api $Api -Body @{ customerIds = @(1) }
    Report 'Basic: send answers 403 too' ($r.Status -eq 403) "HTTP $($r.Status)"
    $r = Invoke-Api -Path 'tenant/email/status' -Token $m2 -Api $Api
    Report 'status: set up, not connected, test mode on' ($r.Status -eq 200 -and $r.Json.setUp -and $r.Json.connection -eq 'Not connected' -and $r.Json.testMode) "HTTP $($r.Status) $($r.Text)"
    $r = Invoke-Api -Method POST -Path 'tenant/email/connect/start' -Token $m2 -Api $Api -Body @{ redirectUri = 'http://127.0.0.1:50123/'; codeChallenge = ('x' * 43); state = 's' }
    Report 'a Manager can''t connect Gmail' ($r.Status -eq 403) "HTTP $($r.Status)"

    # 2. connect (Admin Client), loopback only; the token isn't readable in the database
    $r = Invoke-Api -Method POST -Path 'tenant/email/connect/start' -Token $adm -Api $Api -Body @{ redirectUri = 'https://example.com/cb'; codeChallenge = ('x' * 43); state = 's' }
    Report 'connect refuses a redirect that isn''t this computer' ($r.Status -eq 400 -and $r.Json.field -eq 'redirectUri') "HTTP $($r.Status)"
    $r = Invoke-Api -Method POST -Path 'tenant/email/connect/start' -Token $adm -Api $Api -Body @{ redirectUri = 'http://127.0.0.1:50123/'; codeChallenge = ('x' * 43); state = 's' }
    Report 'connect/start gives the sign-in address' ($r.Status -eq 200 -and $r.Json.url) "HTTP $($r.Status)"
    $r = Invoke-Api -Method POST -Path 'tenant/email/connect/finish' -Token $adm -Api $Api -Body @{ code = 'fake-code'; codeVerifier = ('v' * 43); redirectUri = 'http://127.0.0.1:50123/' }
    Report 'connect/finish: Connected, by the Admin Client' ($r.Status -eq 200 -and $r.Json.connection -eq 'Connected' -and $r.Json.connectedByName) "HTTP $($r.Status) $($r.Json.connection) by $($r.Json.connectedByName)"
    $stored = "$(Sql "SELECT CONCAT(LEFT(RefreshTokenEnc, 3), '|', CASE WHEN RefreshTokenEnc LIKE N'%fake-refresh%' THEN 'plain' ELSE 'unreadable' END) FROM dbo.GmailConnections")".Trim()
    Report 'the refresh token is stored encrypted (v1:, not readable)' ($stored -eq 'v1:|unreadable') $stored

    # 3. templates: unknown placeholders refused
    $r = Invoke-Api -Method POST -Path 'tenant/email/templates' -Token $adm -Api $Api -Body @{ name = "Check $((Get-Date).Ticks)"; subject = 'Hi {Frstname}'; body = 'x'; sortOrder = 9; isActive = $true }
    Report 'a template with an unknown placeholder is refused' ($r.Status -eq 400 -and $r.Json.detail -match 'Frstname') "HTTP $($r.Status) '$($r.Json.detail)'"
    $tpl = @((Invoke-Api -Path 'tenant/email/templates' -Token $m2 -Api $Api).Json.items)[0]

    # 4. consent for A, B and D (C stays without); recipients say why C can't be picked
    foreach ($x in $A, $B, $D) {
        $det = (Invoke-Api -Path "tenant/customers/$($x.Id)" -Token $m2 -Api $Api).Json
        $null = Invoke-Api -Method PUT -Path "tenant/customers/$($x.Id)" -Token $m2 -Api $Api -Body @{ customerName = $det.customerName; contactNumber = $det.contactNumber; emailAddress = $det.emailAddress; emailOptIn = $true }
    }
    $r = Invoke-Api -Path "tenant/email/recipients?customerIds=$ids" -Token $m2 -Api $Api
    $byId = @{}; foreach ($x in @($r.Json)) { $byId[[int]$x.customerId] = $x }
    Report 'recipients: A, B, D can be emailed; C shows "No consent"' ($byId[$A.Id].canEmail -and $byId[$B.Id].canEmail -and $byId[$D.Id].canEmail -and -not $byId[$C.Id].canEmail -and $byId[$C.Id].reason -eq 'No consent') "C: $($byId[$C.Id].reason)"

    # 5. preview: A is on the allow-list (unchanged), B isn't (goes to the first test recipient, named in the subject)
    $assignee = @((Invoke-Api -Path 'tenant/retention/assignees' -Token $m2 -Api $Api).Json | Where-Object { $_.fullName })[0]
    $offer = @{ templateId = $tpl.templateId; customerIds = @($A.Id, $B.Id); voucherCode = 'CHECK10'; validUntil = (Get-Date).AddDays(30).ToString('yyyy-MM-dd');
                insightSource = 'At-risk customers'; justification = 'Phase 8 check: overdue regulars get a voucher.'; assignedToUserId = $assignee.userId; dueDate = (Get-Date).AddDays(14).ToString('yyyy-MM-dd') }
    $r = Invoke-Api -Method POST -Path 'tenant/email/preview' -Token $m2 -Api $Api -Body $offer
    $pa = @($r.Json | Where-Object customerId -eq $A.Id)[0]; $pb = @($r.Json | Where-Object customerId -eq $B.Id)[0]
    Report 'preview: A (allow-listed) goes to A unchanged' ($pa.to -eq $A.Email -and $pa.subject -notmatch '^\[TEST') "to=$($pa.to) subject='$($pa.subject)'"
    Report 'preview: B goes to the test recipient, named in the subject' ($pb.to -eq 'gmail-busy@example.org' -and $pb.subject.StartsWith("[TEST for $($B.Email)] ")) "to=$($pb.to) subject='$($pb.subject)'"
    Report 'preview: placeholders filled, unsubscribe footer added' ($pa.body -match 'CHECK10' -and $pa.body -notmatch '\{' -and $pa.body -match 'unsubscribe\?t=') ($pa.body -split "`n" | Select-Object -Last 1)

    # 6. send to A and B: 2 actions, 2 sends; A Sent with a Gmail id; B's first try is busy (Failed), retry sends it
    $r = Invoke-Api -Method POST -Path 'tenant/email/send' -Token $m2 -Api $Api -Body $offer
    $sa = @($r.Json | Where-Object customerId -eq $A.Id)[0]; $sb = @($r.Json | Where-Object customerId -eq $B.Id)[0]
    Report 'send to 2: 2 actions and 2 email rows' ($r.Status -eq 200 -and @($r.Json).Count -eq 2 -and $sa.actionId -and $sb.actionId -and $sa.actionId -ne $sb.actionId) "HTTP $($r.Status) $($r.Text)"
    Report 'A: Sent' ($sa.status -eq 'Sent') "$($sa.status) to $($sa.to)"
    Report 'B: Gmail busy -> Failed with a reason' ($sb.status -eq 'Failed' -and $sb.error -match 'busy') "$($sb.status) '$($sb.error)'"
    $r = Invoke-Api -Method POST -Path "tenant/email/sends/$($sb.sendId)/retry" -Token $m2 -Api $Api
    Report 'retry B: the same row is Sent, 2 attempts' ($r.Status -eq 200 -and $r.Json.status -eq 'Sent' -and $r.Json.attempts -eq 2 -and $r.Json.sendId -eq $sb.sendId) "HTTP $($r.Status) $($r.Json.status) attempts=$($r.Json.attempts)"
    $r = Invoke-Api -Method POST -Path "tenant/email/sends/$($sa.sendId)/retry" -Token $m2 -Api $Api
    Report 'a sent email can''t be sent again' ($r.Status -eq 409) "HTTP $($r.Status)"
    $rows = @(Sql "SELECT CONCAT(s.CustomerId, '|', s.ToAddress, '|', s.Status, '|', ISNULL(s.GmailMessageId, ''), '|', t.Code) FROM dbo.EmailSends s JOIN dbo.RetentionActions a ON a.ActionId = s.ActionId JOIN dbo.RetentionActionTypes t ON t.ActionTypeId = a.ActionTypeId WHERE s.ActionId IN ($($sa.actionId), $($sb.actionId))")
    $allowed = @('gmail-busy@example.org', $A.Email)
    $okRows = $rows.Count -eq 2 -and @($rows | Where-Object { $p = "$_".Trim() -split '\|'; $p[2] -eq 'Sent' -and $p[3] -like 'fake-*' -and $p[4] -eq 'EMAIL_OFFER' -and $allowed -contains $p[1] }).Count -eq 2
    Report 'database: 2 Email offer actions, 2 Sent rows with Gmail ids, only allow-listed addresses' $okRows (($rows | ForEach-Object { "$_".Trim() }) -join '; ')

    # 7. a second offer: refused while pending, then by the cooldown once the outcome is in
    $r = Invoke-Api -Method POST -Path 'tenant/email/send' -Token $m2 -Api $Api -Body ($offer.Clone() | ForEach-Object { $_.customerIds = @($A.Id); $_ })
    Report 'a second offer to A while its action is pending is refused' ($r.Status -eq 409 -and $r.Json.detail -match 'pending') "HTTP $($r.Status) '$($r.Json.detail)'"
    $null = Invoke-Api -Method POST -Path "tenant/retention/actions/$($sa.actionId)/outcome" -Token $m2 -Api $Api -Body @{ outcome = 'Retained'; notes = 'check' }
    $r = Invoke-Api -Method POST -Path 'tenant/email/send' -Token $m2 -Api $Api -Body ($offer.Clone() | ForEach-Object { $_.customerIds = @($A.Id); $_ })
    Report 'after the outcome, the cooldown refuses it with the reason' ($r.Status -eq 409 -and $r.Json.detail -match 'Emailed 0 days ago \(wait 30\)') "HTTP $($r.Status) '$($r.Json.detail)'"

    # 8. unsubscribe: the link sets EmailOptOutAt; B can't be picked again
    $tok = "$(Sql "SELECT LOWER(REPLACE(CONVERT(varchar(36), UnsubscribeToken), '-', '')) FROM dbo.Customers WHERE CustomerId = $($B.Id)")".Trim()
    $t = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("2:$tok")).TrimEnd('=').Replace('+', '-').Replace('/', '_')
    $r = Invoke-Api -Path "unsubscribe?t=$t" -Api $Api
    $out = "$(Sql "SELECT CONCAT(EmailOptIn, '|', CASE WHEN EmailOptOutAt IS NULL THEN 'null' ELSE 'set' END) FROM dbo.Customers WHERE CustomerId = $($B.Id)")".Trim()
    Report 'the unsubscribe link answers a page and sets EmailOptOutAt' ($r.Status -eq 200 -and $r.Text -match 'unsubscribed' -and $out -eq '0|set') "HTTP $($r.Status), consent|optout = $out"
    $r = Invoke-Api -Path "tenant/email/recipients?customerIds=$($B.Id)" -Token $m2 -Api $Api
    Report 'B now shows "Unsubscribed" and can''t be picked' (-not @($r.Json)[0].canEmail -and @($r.Json)[0].reason -eq 'Unsubscribed') "$(@($r.Json)[0].reason)"
    $r = Invoke-Api -Path "unsubscribe?t=bm90LWEtdG9rZW4" -Api $Api
    Report 'an unknown token gets the same page' ($r.Status -eq 200 -and $r.Text -match 'unsubscribed') "HTTP $($r.Status)"

    # 9. a manual action of the Email offer type is refused (it must go with its email)
    $typeId = [int]"$(Sql "SELECT ActionTypeId FROM dbo.RetentionActionTypes WHERE Code = N'EMAIL_OFFER'")".Trim()
    $r = Invoke-Api -Method POST -Path 'tenant/retention/actions' -Token $m2 -Api $Api -Body @{ customerId = $D.Id; actionTypeId = $typeId; insightSource = 'At-risk customers'; justification = 'Phase 8 check, manual email type.'; assignedToUserId = $assignee.userId; dueDate = (Get-Date).AddDays(7).ToString('yyyy-MM-dd') }
    Report 'logging an Email offer by hand is refused' ($r.Status -eq 400 -and $r.Json.field -eq 'actionTypeId') "HTTP $($r.Status) '$($r.Json.detail)'"

    # 10. an expired connection: the send fails with "reconnect", the status says Expired, the next send is refused
    $null = Invoke-Api -Method DELETE -Path 'tenant/email/connect' -Token $adm -Api $Api
    $null = Invoke-Api -Method POST -Path 'tenant/email/connect/finish' -Token $adm -Api $Api -Body @{ code = 'fake-code-expired'; codeVerifier = ('v' * 43); redirectUri = 'http://127.0.0.1:50123/' }
    $r = Invoke-Api -Method POST -Path 'tenant/email/send' -Token $m2 -Api $Api -Body ($offer.Clone() | ForEach-Object { $_.customerIds = @($D.Id); $_ })
    $sd = @($r.Json)[0]
    Report 'invalid_grant: the email fails with "reconnect"' ($r.Status -eq 200 -and $sd.status -eq 'Failed' -and $sd.error -match 'reconnect') "HTTP $($r.Status) $($sd.status) '$($sd.error)'"
    $r = Invoke-Api -Path 'tenant/email/status' -Token $m2 -Api $Api
    Report 'status shows Expired' ($r.Json.connection -eq 'Expired') "$($r.Json.connection) ($($r.Json.lastError))"

    # 11. disconnect removes the row
    $r = Invoke-Api -Method DELETE -Path 'tenant/email/connect' -Token $adm -Api $Api
    $n = "$(Sql "SELECT COUNT(*) FROM dbo.GmailConnections")".Trim()
    Report 'disconnect: Not connected, no token row left' ($r.Json.connection -eq 'Not connected' -and $n -eq '0') "$($r.Json.connection), rows=$n"
}
finally {
    # ---- put tenant B back: print the rows (the record of what is removed), delete them, reset consent ----
    "--- removing what the check made (rows printed first)"
    Sql "SELECT CONCAT('EmailSends ', SendId, ' action ', ActionId, ' customer ', CustomerId, ' ', Status, ' ', ToAddress) FROM dbo.EmailSends WHERE CustomerId IN ($ids); SELECT CONCAT('RetentionActions ', ActionId, ' customer ', CustomerId, ' ', Status, ' ', CONVERT(varchar(19), CreatedAt, 120)) FROM dbo.RetentionActions WHERE CustomerId IN ($ids) AND ActionTypeId = (SELECT ActionTypeId FROM dbo.RetentionActionTypes WHERE Code = N'EMAIL_OFFER'); SELECT CONCAT('EmailTemplates ', TemplateId, ' ', Name) FROM dbo.EmailTemplates WHERE Name LIKE N'Check %'"
    Sql "BEGIN TRAN; DELETE FROM dbo.EmailSends WHERE CustomerId IN ($ids); DELETE FROM dbo.RetentionActions WHERE CustomerId IN ($ids) AND ActionTypeId = (SELECT ActionTypeId FROM dbo.RetentionActionTypes WHERE Code = N'EMAIL_OFFER'); DELETE FROM dbo.EmailTemplates WHERE Name LIKE N'Check %'; DELETE FROM dbo.GmailConnections; UPDATE dbo.Customers SET EmailOptIn = 0, EmailOptInAt = NULL, EmailOptInSource = NULL, EmailOptInByUserId = NULL, EmailOptOutAt = NULL, UnsubscribeToken = NULL WHERE CustomerId IN ($ids); COMMIT; SELECT CONCAT('left: sends ', (SELECT COUNT(*) FROM dbo.EmailSends WHERE CustomerId IN ($ids)), ', consent ', (SELECT COUNT(*) FROM dbo.Customers WHERE CustomerId IN ($ids) AND (EmailOptIn = 1 OR EmailOptOutAt IS NOT NULL OR UnsubscribeToken IS NOT NULL)))"
    & "$PSScriptRoot\Stop-TestApi.ps1" -Port $Port | Select-Object -Last 1
}
# ---- an empty allow-list (no test recipients, and the demo users have no email): nothing can be sent in test mode ----
$keep = @{ F = $env:Email__UseFakeGmail; K = $env:Secrets__MasterKey; R = $env:Email__TestRecipients }
$env:Email__UseFakeGmail = 'true'
$env:Secrets__MasterKey = [Convert]::ToBase64String((1..32 | ForEach-Object { [byte](Get-Random -Maximum 256) }))
$env:Email__TestRecipients = ''
try { & "$PSScriptRoot\Start-TestApi.ps1" -Port $Port -Source $Source | Select-Object -Last 1 }
finally { $env:Email__UseFakeGmail = $keep.F; $env:Secrets__MasterKey = $keep.K; $env:Email__TestRecipients = $keep.R }
try {
    $m2 = Connect-Api -User manager2 -Api $Api
    $r = Invoke-Api -Path 'tenant/email/status' -Token $m2 -Api $Api
    Report 'empty allow-list: status says it can''t send' ($r.Status -eq 200 -and $r.Json.testMode -and -not $r.Json.canSend) "canSend=$($r.Json.canSend)"
    $r = Invoke-Api -Method POST -Path 'tenant/email/send' -Token $m2 -Api $Api -Body $offer
    Report 'empty allow-list: a send is refused before anything is saved' ($r.Status -eq 409 -and $r.Json.detail -match 'test recipient') "HTTP $($r.Status) '$($r.Json.detail)'"
    $n = "$(Sql "SELECT COUNT(*) FROM dbo.EmailSends")".Trim()
    Report 'empty allow-list: no email rows were made' ($n -eq '0') "rows=$n"
}
finally { & "$PSScriptRoot\Stop-TestApi.ps1" -Port $Port | Select-Object -Last 1 }

if ($fails) { "$fails FAILED"; exit 1 } else { 'ALL PASSED' }
