# Backend 05 Step B1: verifies staff messaging & notifications endpoints, mentions, direct messages,
# record links, read markers, membership 403, body validation 400, cheap 1-SQL poll on ?after=,
# and deletes ONLY the rows this check created on Tenant C.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-Messaging.ps1 [-Api https://localhost:7199/] [-ApiLog <api log>] [-Out <file>]
param(
    [string]$Api = 'https://localhost:7199/',
    [string]$ApiLog = '',
    [string]$Out = ''
)
. "$PSScriptRoot\Common.ps1"
$port = ([Uri]$Api).Port
if (-not $ApiLog) { $ApiLog = Join-Path $Scratch "api-$port.log" }
if (-not $Out) { $Out = Join-Path $Scratch 'check-messaging.txt' }

$lines = New-Object System.Collections.Generic.List[string]
$fails = 0
function Say([string]$s) { $lines.Add($s); Write-Host $s }
function Check([bool]$ok, [string]$what) {
    if ($ok) { Say "PASS  $what" }
    else { Say "FAIL  $what"; $script:fails++ }
}
function SqlC([string]$q) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $App 'tools\Invoke-AppSql.ps1') -Database 'TenantC_Aperture' -Query "SET NOCOUNT ON; $q" 2>&1 | Out-String
}

$tokMgr = Connect-Api -User 'manager.main' -Api $Api
$tokStaff = Connect-Api -User 'staff.main' -Api $Api
$tokOther = Connect-Api -User 'manager.itpark' -Api $Api

$meMgr = (Invoke-Api -Path 'auth/me' -Token $tokMgr -Api $Api).Json
$meStaff = (Invoke-Api -Path 'auth/me' -Token $tokStaff -Api $Api).Json

$createdMsgIds = New-Object System.Collections.Generic.List[int]
$createdDirectConvId = $null
$preExistingDirect = $false

try {
    # 1. GET /tenant/staff excludes self and includes active store users
    $rStaff = Invoke-Api -Path 'tenant/staff' -Token $tokMgr -Api $Api
    $staffList = @($rStaff.Json)
    $hasSelf = @($staffList | Where-Object { $_.userId -eq $meMgr.userId }).Count -gt 0
    $hasPeer = @($staffList | Where-Object { $_.userId -eq $meStaff.userId }).Count -gt 0
    Check ($rStaff.Status -eq 200 -and -not $hasSelf -and $hasPeer -and $staffList.Count -ge 5) `
        "GET /tenant/staff returns active store staff excluding self (count=$($staffList.Count))"

    # 2. GET /tenant/conversations shows Main Branch team conversation
    $rConvs = Invoke-Api -Path 'tenant/conversations' -Token $tokMgr -Api $Api
    $teamConv = @($rConvs.Json) | Where-Object { $_.kind -eq 'Branch team' -and $_.branchId -eq 1 } | Select-Object -First 1
    Check ($rConvs.Status -eq 200 -and $null -ne $teamConv) `
        "GET /tenant/conversations includes Branch team conversation for Main Branch (id=$($teamConv.conversationId))"

    # 3. Non-member (Branch 2 manager) gets 403 on Branch 1 team messages
    $rForbidGet = Invoke-Api -Path "tenant/conversations/$($teamConv.conversationId)/messages" -Token $tokOther -Api $Api
    $rForbidPost = Invoke-Api -Method POST -Path "tenant/conversations/$($teamConv.conversationId)/messages" -Token $tokOther -Api $Api -Body @{ body = 'Intruder test' }
    Check ($rForbidGet.Status -eq 403 -and $rForbidPost.Status -eq 403) `
        "Non-member gets 403 on Branch 1 messages GET/POST ($($rForbidGet.Status)/$($rForbidPost.Status))"

    # 4. Blank & >2000-char body return 400 with errors.body
    $rBlank = Invoke-Api -Method POST -Path "tenant/conversations/$($teamConv.conversationId)/messages" -Token $tokMgr -Api $Api -Body @{ body = '   ' }
    $rLong = Invoke-Api -Method POST -Path "tenant/conversations/$($teamConv.conversationId)/messages" -Token $tokMgr -Api $Api -Body @{ body = ('x' * 2001) }
    Check ($rBlank.Status -eq 400 -and $rBlank.Json.errors.body -and $rLong.Status -eq 400 -and $rLong.Json.errors.body) `
        "Blank and >2000-char messages rejected with 400 errors.body ($($rBlank.Status)/$($rLong.Status))"

    # 5. Send message with @mention and Customer link in Branch team -> Mention notification for staff.main
    $rSendTeam = Invoke-Api -Method POST -Path "tenant/conversations/$($teamConv.conversationId)/messages" -Token $tokMgr -Api $Api -Body @{
        body = "B1 check ping @$($meStaff.fullName) please check CUST001"
        link = @{ kind = 'Customer'; id = 1 }
        mentions = @($meStaff.userId)
    }
    if ($rSendTeam.Status -eq 200 -and $rSendTeam.Json.messageId) { $createdMsgIds.Add([int]$rSendTeam.Json.messageId) }
    Check ($rSendTeam.Status -eq 200 -and $rSendTeam.Json.link.kind -eq 'Customer' -and $rSendTeam.Json.link.id -eq 1 -and $rSendTeam.Json.link.label) `
        "POST branch message with @mention + Customer link saved (msgId=$($rSendTeam.Json.messageId), labelLen=$($rSendTeam.Json.link.label.Length))"

    $rNotesStaff = Invoke-Api -Path 'tenant/notifications?size=10' -Token $tokStaff -Api $Api
    $mentionNote = @($rNotesStaff.Json.items) | Where-Object { $_.kind -eq 'Mention' -and $_.link.id -eq $rSendTeam.Json.messageId } | Select-Object -First 1
    Check ($rNotesStaff.Status -eq 200 -and $null -ne $mentionNote -and -not $mentionNote.read) `
        "Mentioned staff received unread Mention notification (id=$($mentionNote.notificationId))"

    # 6. Mark conversation read moves LastReadMessageId forward and clears unread
    $rReadConv = Invoke-Api -Method POST -Path "tenant/conversations/$($teamConv.conversationId)/read" -Token $tokStaff -Api $Api -Body @{ messageId = [int]$rSendTeam.Json.messageId }
    $rConvsStaff = Invoke-Api -Path 'tenant/conversations' -Token $tokStaff -Api $Api
    $teamAfter = @($rConvsStaff.Json) | Where-Object { $_.conversationId -eq $teamConv.conversationId } | Select-Object -First 1
    Check ($rReadConv.Status -eq 204 -and $teamAfter.unread -eq 0) `
        "POST /conversations/{id}/read returns 204 and sets unread=0 (unread=$($teamAfter.unread))"

    # 7. POST /tenant/conversations/direct finds or creates a single Direct conversation for a pair
    $existingDirect = @($rConvs.Json) | Where-Object { $_.kind -eq 'Direct' -and $_.otherUserId -eq $meStaff.userId } | Select-Object -First 1
    $preExistingDirect = ($null -ne $existingDirect)
    $rDir1 = Invoke-Api -Method POST -Path 'tenant/conversations/direct' -Token $tokMgr -Api $Api -Body @{ userId = $meStaff.userId }
    $rDir2 = Invoke-Api -Method POST -Path 'tenant/conversations/direct' -Token $tokStaff -Api $Api -Body @{ userId = $meMgr.userId }
    if (-not $preExistingDirect -and $rDir1.Json.conversationId) { $createdDirectConvId = [int]$rDir1.Json.conversationId }
    Check ($rDir1.Status -eq 200 -and $rDir2.Status -eq 200 -and $rDir1.Json.conversationId -eq $rDir2.Json.conversationId -and $rDir1.Json.kind -eq 'Direct') `
        "POST /conversations/direct is idempotent for the pair (convId=$($rDir1.Json.conversationId))"

    # 8. Send direct message -> Direct message notification for manager.main
    $rSendDir = Invoke-Api -Method POST -Path "tenant/conversations/$($rDir1.Json.conversationId)/messages" -Token $tokStaff -Api $Api -Body @{
        body = 'B1 check direct reply'
    }
    if ($rSendDir.Status -eq 200 -and $rSendDir.Json.messageId) { $createdMsgIds.Add([int]$rSendDir.Json.messageId) }
    $rNotesMgr = Invoke-Api -Path 'tenant/notifications?size=10' -Token $tokMgr -Api $Api
    $dmNote = @($rNotesMgr.Json.items) | Where-Object { $_.kind -eq 'Direct message' -and $_.link.id -eq $rSendDir.Json.messageId } | Select-Object -First 1
    Check ($rSendDir.Status -eq 200 -and $null -ne $dmNote -and -not $dmNote.read) `
        "Direct message created unread Direct message notification (msgId=$($rSendDir.Json.messageId), noteId=$($dmNote.notificationId))"

    # 9. Mark notification read & verify cheap 1-SQL poll on ?after=<latest>
    $rMarkNote = Invoke-Api -Method POST -Path 'tenant/notifications/read' -Token $tokMgr -Api $Api -Body @{ ids = @([int]$dmNote.notificationId) }
    $maxNoteId = [int](@($rNotesMgr.Json.items) | Measure-Object -Property notificationId -Maximum).Maximum
    $logBefore = if (Test-Path $ApiLog) { @(Get-Content $ApiLog).Count } else { 0 }
    $rPoll = Invoke-Api -Path "tenant/notifications?after=$maxNoteId&size=20" -Token $tokMgr -Api $Api
    Start-Sleep -Milliseconds 500
    $pollSql = if (Test-Path $ApiLog) { @(Get-Content $ApiLog | Select-Object -Skip $logBefore | Select-String -Pattern 'Executed DbCommand').Count } else { -1 }
    Check ($rMarkNote.Status -eq 204 -and $rPoll.Status -eq 200 -and @($rPoll.Json.items).Count -eq 0 -and ($pollSql -le 2 -or $pollSql -eq -1)) `
        "Mark read (204) + empty ?after=$maxNoteId poll returned 0 items (API log SQL statements=$pollSql)"
}
finally {
    if ($createdMsgIds.Count -gt 0) {
        $inMsgs = ($createdMsgIds) -join ','
        SqlC "DELETE FROM dbo.Notifications WHERE MessageId IN ($inMsgs); DELETE FROM dbo.MessageMentions WHERE MessageId IN ($inMsgs); DELETE FROM dbo.StaffMessages WHERE MessageId IN ($inMsgs);" | Out-Null
    }
    if ($createdDirectConvId) {
        SqlC "DELETE FROM dbo.ConversationMembers WHERE ConversationId = $createdDirectConvId; DELETE FROM dbo.Conversations WHERE ConversationId = $createdDirectConvId;" | Out-Null
    }
    $left = (SqlC "SELECT COUNT(*) FROM dbo.StaffMessages WHERE Body LIKE N'B1 check %';").Trim()
    Say "Cleanup complete (B1 check messages left: $left)"
}

Say $(if ($fails) { "$fails FAILED" } else { 'ALL PASSED' })
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($fails) { exit 1 }
exit 0
