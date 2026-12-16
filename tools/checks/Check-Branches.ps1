# Phase 4 (LF-R1, LF-R2): Verifies branch CRUD, Premium plan gating, user branch assignment,
# Manager/Staff branch scoping (403 on other branch), store-wide lookups, distinct BI dashboard per branch,
# constant cross-branch customer LifetimeValue under every filter, inquiries/board, and PDF branch filtering.
# Leaves MasterCrm and TenantC_Aperture clean after temporary branch/user checks.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-Branches.ps1 [-Api https://localhost:7199/] [-Out <file>]
param([string]$Api = 'https://localhost:7199/', [string]$Out = '')
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'check-branches.txt' }
$lines = New-Object System.Collections.Generic.List[string]
function Say([string]$s) { $lines.Add($s); Write-Host $s }
$fails = 0
function Check([bool]$ok, [string]$what) { if ($ok) { Say "PASS  $what" } else { Say "FAIL  $what"; $script:fails++ } }

$createdBranchId = $null
$createdUserId = $null
$tempBranchName = "Check Branch " + ([DateTime]::UtcNow.ToString('HHmmss'))
$tempUsername = "check.br." + ([DateTime]::UtcNow.ToString('HHmmss'))

try {
    # 1. Plan gating: Basic (Tenant A) and Standard (Tenant B) get 403 on POST/PUT /tenant/branches, 200 on GET
    $tokA = Connect-Api -User 'admin' -Api $Api
    $tokB = Connect-Api -User 'lenslight.admin' -Api $Api
    $tokCAdmin = Connect-Api -User 'aperture.admin' -Api $Api
    $tokCMgr1 = Connect-Api -User 'manager.main' -Api $Api
    $tokCMgr2 = Connect-Api -User 'manager.itpark' -Api $Api
    $tokCMgr3 = Connect-Api -User 'manager.seaside' -Api $Api
    $tokCStaff3 = Connect-Api -User 'staff.seaside' -Api $Api

    $rGetA = Invoke-Api -Path 'tenant/branches' -Token $tokA -Api $Api
    $rPostA = Invoke-Api -Method POST -Path 'tenant/branches' -Body @{ branchName = 'Blocked Basic'; address = 'Test'; isActive = $true } -Token $tokA -Api $Api
    $rPutA = Invoke-Api -Method PUT -Path 'tenant/branches/1' -Body @{ branchName = 'Main Branch'; address = 'Test'; isActive = $true } -Token $tokA -Api $Api
    Check ($rGetA.Status -eq 200 -and $rGetA.Json.total -ge 1) "Basic GET /tenant/branches returns 200 (total=$($rGetA.Json.total))"
    Check ($rPostA.Status -eq 403 -and $rPutA.Status -eq 403) "Basic POST/PUT /tenant/branches blocked with 403 ($($rPostA.Status)/$($rPutA.Status))"

    $rGetB = Invoke-Api -Path 'tenant/branches' -Token $tokB -Api $Api
    $rPostB = Invoke-Api -Method POST -Path 'tenant/branches' -Body @{ branchName = 'Blocked Standard'; address = 'Test'; isActive = $true } -Token $tokB -Api $Api
    $rPutB = Invoke-Api -Method PUT -Path 'tenant/branches/1' -Body @{ branchName = 'Main Branch'; address = 'Test'; isActive = $true } -Token $tokB -Api $Api
    Check ($rGetB.Status -eq 200 -and $rGetB.Json.total -ge 1) "Standard GET /tenant/branches returns 200 (total=$($rGetB.Json.total))"
    Check ($rPostB.Status -eq 403 -and $rPutB.Status -eq 403) "Standard POST/PUT /tenant/branches blocked with 403 ($($rPostB.Status)/$($rPutB.Status))"

    # 2. Tenant C (Premium) branch list, validation, add, edit
    $rBrC = Invoke-Api -Path 'tenant/branches' -Token $tokCAdmin -Api $Api
    Check ($rBrC.Status -eq 200 -and $rBrC.Json.total -eq 3) "Premium Tenant C GET /tenant/branches returns 3 active branches (total=$($rBrC.Json.total))"

    $rDeactMain = Invoke-Api -Method PUT -Path 'tenant/branches/1' -Body @{ branchName = 'Main Branch'; address = 'Ayala Center Cebu'; isActive = $false } -Token $tokCAdmin -Api $Api
    Check ($rDeactMain.Status -eq 400 -and $rDeactMain.Json.errors.isActive) "Deactivating Main Branch (id=1) returns 400 with errors.isActive"

    $rDup = Invoke-Api -Method POST -Path 'tenant/branches' -Body @{ branchName = 'IT Park Branch'; address = 'Dup'; isActive = $true } -Token $tokCAdmin -Api $Api
    Check ($rDup.Status -eq 409 -and $rDup.Json.errors.branchName) "Duplicate branch name returns 409 with errors.branchName"

    $rMgrPost = Invoke-Api -Method POST -Path 'tenant/branches' -Body @{ branchName = 'Mgr Attempt'; address = 'No'; isActive = $true } -Token $tokCMgr1 -Api $Api
    Check ($rMgrPost.Status -eq 403) "Manager POST /tenant/branches returns 403"

    # Add a 4th branch without any schema change
    $rAdd = Invoke-Api -Method POST -Path 'tenant/branches' -Body @{ branchName = $tempBranchName; address = 'Mactan Newtown'; isActive = $true } -Token $tokCAdmin -Api $Api
    Check ($rAdd.Status -eq 201 -and $rAdd.Json.branchId -gt 3 -and $rAdd.Json.branchName -eq $tempBranchName) "Add 4th branch succeeded (id=$($rAdd.Json.branchId))"
    $createdBranchId = $rAdd.Json.branchId

    $rEdit = Invoke-Api -Method PUT -Path "tenant/branches/$createdBranchId" -Body @{ branchName = "$tempBranchName Edited"; address = 'Mactan Newtown, Lapu-Lapu'; isActive = $true } -Token $tokCAdmin -Api $Api
    Check ($rEdit.Status -eq 200 -and $rEdit.Json.branchName -eq "$tempBranchName Edited") "Edit 4th branch succeeded"

    # 3. Create user assigned to the new 4th branch, verify their lists are isolated to that empty branch
    $rUser = Invoke-Api -Method POST -Path 'tenant/users' -Body @{ username = $tempUsername; fullName = 'Branch Check User'; role = 'Staff'; branchId = $createdBranchId } -Token $tokCAdmin -Api $Api
    Check ($rUser.Status -eq 201 -and $rUser.Json.user.branchId -eq $createdBranchId -and $rUser.Json.user.branchName -eq "$tempBranchName Edited") "Create user assigned to branch $createdBranchId with branchName"
    $createdUserId = $rUser.Json.user.userId
    $tempPwd = $rUser.Json.temporaryPassword

    $rTempLogin = Invoke-Api -Method POST -Path 'auth/login' -Body @{ username = $tempUsername; password = $tempPwd } -Api $Api
    Check ($rTempLogin.Status -eq 200 -and $rTempLogin.Json.branchId -eq $createdBranchId) "New user signs in with branchId=$createdBranchId"
    $tokTemp = $rTempLogin.Json.token

    $rTempCust = Invoke-Api -Path 'tenant/customers?page=1&size=10' -Token $tokTemp -Api $Api
    $rTempSales = Invoke-Api -Path 'tenant/sales?page=1&size=10' -Token $tokTemp -Api $Api
    $rTempCross = Invoke-Api -Path 'tenant/customers?branchId=1' -Token $tokTemp -Api $Api
    Check ($rTempCust.Status -eq 200 -and $rTempCust.Json.total -eq 0 -and $rTempSales.Status -eq 200 -and $rTempSales.Json.total -eq 0) "New branch user sees 0 customers and 0 sales (isolated to branch $createdBranchId)"
    Check ($rTempCross.Status -eq 403) "New branch user passing ?branchId=1 gets 403"

    # Reassign user via PUT /tenant/users/{id} to Branch 2 (IT Park Branch)
    $rReassign = Invoke-Api -Method PUT -Path "tenant/users/$createdUserId" -Body @{ fullName = 'Branch Check User'; role = 'Staff'; branchId = 2 } -Token $tokCAdmin -Api $Api
    Check ($rReassign.Status -eq 200 -and $rReassign.Json.branchId -eq 2 -and $rReassign.Json.branchName -eq 'IT Park Branch') "PUT /tenant/users/{id} reassigned user to Branch 2 (IT Park Branch)"

    # 4. Manager / Staff branch scoping vs AdminClient on Tenant C
    $rCustAll = Invoke-Api -Path 'tenant/customers?page=1&size=5' -Token $tokCAdmin -Api $Api
    $rCustB2Admin = Invoke-Api -Path 'tenant/customers?page=1&size=5&branchId=2' -Token $tokCAdmin -Api $Api
    $rCustB2Mgr = Invoke-Api -Path 'tenant/customers?page=1&size=5' -Token $tokCMgr2 -Api $Api
    $rCustB3Staff = Invoke-Api -Path 'tenant/customers?page=1&size=5' -Token $tokCStaff3 -Api $Api
    Check ($rCustAll.Json.total -eq 100 -and $rCustB2Admin.Json.total -eq $rCustB2Mgr.Json.total -and $rCustB2Mgr.Json.total -lt 100 -and $rCustB3Staff.Json.total -lt 100) `
        "Customer list scoped: all=$($rCustAll.Json.total), B2=$($rCustB2Mgr.Json.total), B3=$($rCustB3Staff.Json.total)"
    $allB2Match = @($rCustB2Mgr.Json.items | Where-Object { $_.branchId -ne 2 }).Count -eq 0
    Check $allB2Match "Every customer row returned to manager.itpark has branchId=2"

    # Sales, Inquiries, Complaints, Feedback, Interactions, Retention actions scoped
    $rSalesAll = Invoke-Api -Path 'tenant/sales?page=1&size=5' -Token $tokCAdmin -Api $Api
    $rSalesB2 = Invoke-Api -Path 'tenant/sales?page=1&size=5' -Token $tokCMgr2 -Api $Api
    $rSalesB2Admin = Invoke-Api -Path 'tenant/sales?page=1&size=5&branchId=2' -Token $tokCAdmin -Api $Api
    Check ($rSalesB2.Json.total -eq $rSalesB2Admin.Json.total -and $rSalesB2.Json.total -gt 0 -and $rSalesB2.Json.total -lt $rSalesAll.Json.total) `
        "Sales scoped: all=$($rSalesAll.Json.total), B2=$($rSalesB2.Json.total)"

    $rInqAll = Invoke-Api -Path 'tenant/inquiries?page=1&size=5' -Token $tokCAdmin -Api $Api
    $rInqB3 = Invoke-Api -Path 'tenant/inquiries?page=1&size=5' -Token $tokCStaff3 -Api $Api
    Check ($rInqB3.Json.total -gt 0 -and $rInqB3.Json.total -lt $rInqAll.Json.total) "Inquiries scoped: all=$($rInqAll.Json.total), B3=$($rInqB3.Json.total)"

    $rCmpAll = Invoke-Api -Path 'tenant/complaints?page=1&size=5' -Token $tokCAdmin -Api $Api
    $rCmpB3 = Invoke-Api -Path 'tenant/complaints?page=1&size=5' -Token $tokCMgr3 -Api $Api
    Check ($rCmpB3.Json.total -gt 0 -and $rCmpB3.Json.total -lt $rCmpAll.Json.total) "Complaints scoped: all=$($rCmpAll.Json.total), B3=$($rCmpB3.Json.total)"

    # 403 checks when Manager/Staff passes another branch's branchId
    $forbiddenPaths = @(
        'tenant/sales?branchId=1',
        'tenant/inquiries?branchId=1',
        'tenant/complaints?branchId=1',
        'tenant/feedback?branchId=1',
        'tenant/interactions?branchId=1',
        'tenant/availability?branchId=1',
        'tenant/follow-ups?branchId=1',
        'tenant/home?branchId=1',
        'tenant/risk?branchId=1',
        'tenant/retention/actions?branchId=1',
        'tenant/bi/summary?branchId=1',
        'tenant/reports/operational/preview?branchId=1',
        'tenant/reports/bi/preview?branchId=1',
        'tenant/inquiries/board?branchId=1'
    )
    $bad403 = @()
    foreach ($fp in $forbiddenPaths) {
        $rf = Invoke-Api -Path $fp -Token $tokCMgr2 -Api $Api
        if ($rf.Status -ne 403) { $bad403 += "$fp=$($rf.Status)" }
    }
    Check ($bad403.Count -eq 0) ("Manager passing other branchId gets 403 on all $($forbiddenPaths.Count) endpoints" + $(if ($bad403) { " (failed: $($bad403 -join ', '))" } else { '' }))

    $rBadBranch = Invoke-Api -Path 'tenant/sales?branchId=999' -Token $tokCAdmin -Api $Api
    Check ($rBadBranch.Status -eq 400 -and $rBadBranch.Json.errors.branchId) "Admin passing unknown branchId=999 gets 400 with errors.branchId"

    # Store-wide lookups stay store-wide for branch users
    $rPicksB3 = Invoke-Api -Path 'tenant/customers/picks' -Token $tokCStaff3 -Api $Api
    Check ($rPicksB3.Status -eq 200 -and $rPicksB3.Json.total -eq 100) "customers/picks stays store-wide for Branch 3 Staff (total=$($rPicksB3.Json.total))"

    # 5. Dashboard differs per branch filter (All vs B1 vs B2 vs B3) + Branch 3 slower on Graph 5
    $today = (Get-Date).Date
    $qBi = 'from={0:yyyy-MM-dd}&to={1:yyyy-MM-dd}' -f $today.AddMonths(-12).AddDays(1), $today
    $biAll = (Invoke-Api -Path "tenant/bi/summary?$qBi" -Token $tokCAdmin -Api $Api).Json
    $biB1 = (Invoke-Api -Path "tenant/bi/summary?$qBi&branchId=1" -Token $tokCAdmin -Api $Api).Json
    $biB2 = (Invoke-Api -Path "tenant/bi/summary?$qBi&branchId=2" -Token $tokCAdmin -Api $Api).Json
    $biB3 = (Invoke-Api -Path "tenant/bi/summary?$qBi&branchId=3" -Token $tokCAdmin -Api $Api).Json
    $biB2Mgr = (Invoke-Api -Path "tenant/bi/summary?$qBi" -Token $tokCMgr2 -Api $Api).Json

    $actAll = ($biAll.kpis | Where-Object { $_.name -eq 'Active customers' }).value
    $actB1 = ($biB1.kpis | Where-Object { $_.name -eq 'Active customers' }).value
    $actB2 = ($biB2.kpis | Where-Object { $_.name -eq 'Active customers' }).value
    $actB3 = ($biB3.kpis | Where-Object { $_.name -eq 'Active customers' }).value
    Check (($actB1 + $actB2 + $actB3) -eq $actAll -and $actB1 -ne $actAll -and $actB2 -ne $actAll -and $actB3 -ne $actAll) `
        "BI Active customers splits cleanly across branches: all=$actAll, B1=$actB1, B2=$actB2, B3=$actB3"

    $g5Avg = {
        param($bi)
        $pts = @($bi.graphs.resolutionSpeed | Where-Object { $null -ne $_.average -and $_.count -gt 0 })
        $sum = 0.0; $cnt = 0
        foreach ($pt in $pts) { $sum += ([double]$pt.average * [int]$pt.count); $cnt += [int]$pt.count }
        if ($cnt -eq 0) { 0 } else { [math]::Round($sum / $cnt, 2) }
    }
    $avg1 = & $g5Avg $biB1; $avg2 = & $g5Avg $biB2; $avg3 = & $g5Avg $biB3
    Check ($avg3 -gt $avg1 -and $avg3 -gt $avg2) "Graph 5 complaint resolution shows slow Branch 3: B1=${avg1}d, B2=${avg2}d, B3=${avg3}d"
    $stripReadAt = { param($o) (($o | ConvertTo-Json -Depth 10 -Compress) -replace '"readAt":"[^"]*"', '"readAt":""') }
    Check ((& $stripReadAt $biB2.kpis) -eq (& $stripReadAt $biB2Mgr.kpis)) "manager.itpark BI KPIs match AdminClient ?branchId=2 exactly"

    # 6. Cross-branch customer LifetimeValue invariant (CUST001 bought at multiple branches)
    $cAll = (Invoke-Api -Path 'tenant/customers?q=CUST001&page=1&size=5' -Token $tokCAdmin -Api $Api).Json.items | Where-Object { $_.customerCode -eq 'CUST001' } | Select-Object -First 1
    $cB1Admin = (Invoke-Api -Path 'tenant/customers?q=CUST001&branchId=1&page=1&size=5' -Token $tokCAdmin -Api $Api).Json.items | Where-Object { $_.customerCode -eq 'CUST001' } | Select-Object -First 1
    $cB1Mgr = (Invoke-Api -Path 'tenant/customers?q=CUST001&page=1&size=5' -Token $tokCMgr1 -Api $Api).Json.items | Where-Object { $_.customerCode -eq 'CUST001' } | Select-Object -First 1
    $cDetailAdmin = (Invoke-Api -Path "tenant/customers/$($cAll.customerId)" -Token $tokCAdmin -Api $Api).Json
    $cDetailMgr2 = (Invoke-Api -Path "tenant/customers/$($cAll.customerId)" -Token $tokCMgr2 -Api $Api).Json
    Check ($cAll.lifetimeValue -gt 0 -and $cAll.lifetimeValue -eq $cB1Admin.lifetimeValue -and $cAll.lifetimeValue -eq $cB1Mgr.lifetimeValue -and $cAll.lifetimeValue -eq $cDetailAdmin.lifetimeValue -and $cAll.lifetimeValue -eq $cDetailMgr2.lifetimeValue) `
        "Cross-branch customer CUST001 has identical store-wide LifetimeValue under every filter & user ($($cAll.lifetimeValue))"

    # 7. Optional inquiries/board + Home branchName + PDFs
    $rBoardAll = Invoke-Api -Path 'tenant/inquiries/board' -Token $tokCAdmin -Api $Api
    $rBoardB2 = Invoke-Api -Path 'tenant/inquiries/board?branchId=2' -Token $tokCAdmin -Api $Api
    Check ($rBoardAll.Status -eq 200 -and $rBoardAll.Json.total -eq 240 -and $rBoardB2.Status -eq 200 -and $rBoardB2.Json.total -lt 240 -and $rBoardAll.Json.columns.Count -eq 4) `
        "GET /tenant/inquiries/board: all=$($rBoardAll.Json.total), B2=$($rBoardB2.Json.total), columns=$($rBoardAll.Json.columns.Count)"

    $rHomeAll = Invoke-Api -Path 'tenant/home' -Token $tokCAdmin -Api $Api
    $rHomeB3 = Invoke-Api -Path 'tenant/home?branchId=3' -Token $tokCAdmin -Api $Api
    Check ($rHomeAll.Json.branchName -eq 'All branches' -and $rHomeB3.Json.branchId -eq 3 -and $rHomeB3.Json.branchName -eq 'SM Seaside Branch') `
        "GET /tenant/home branchName: all='$($rHomeAll.Json.branchName)', B3='$($rHomeB3.Json.branchName)'"

    $rOpPdf = Invoke-Api -Path 'tenant/reports/operational?branchId=3' -Token $tokCAdmin -Api $Api
    $rBiPdf = Invoke-Api -Path 'tenant/reports/bi?branchId=3' -Token $tokCAdmin -Api $Api
    Check ($rOpPdf.Status -eq 200 -and $rOpPdf.Text.StartsWith('%PDF-') -and $rBiPdf.Status -eq 200 -and $rBiPdf.Text.StartsWith('%PDF-')) `
        "Operational & BI PDFs with ?branchId=3 return 200 valid PDFs"
}
finally {
    if ($createdUserId) {
        & 'tools\Invoke-AppSql.ps1' -Database 'TenantC_Aperture' -Query "IF OBJECT_ID('dbo.Notifications') IS NOT NULL DELETE FROM dbo.Notifications WHERE UserId = N'$createdUserId'; IF OBJECT_ID('dbo.MessageMentions') IS NOT NULL DELETE FROM dbo.MessageMentions WHERE UserId = N'$createdUserId'; IF OBJECT_ID('dbo.ConversationMembers') IS NOT NULL DELETE FROM dbo.ConversationMembers WHERE UserId = N'$createdUserId'; IF OBJECT_ID('dbo.Users') IS NOT NULL DELETE FROM dbo.Users WHERE UserId = N'$createdUserId';" | Out-Null
        & 'tools\Invoke-AppSql.ps1' -Database 'MasterCrm' -Query "DELETE FROM dbo.AspNetUserRoles WHERE UserId = '$createdUserId'; DELETE FROM dbo.AspNetUsers WHERE Id = '$createdUserId';" | Out-Null
    }
    if ($createdBranchId) {
        & 'tools\Invoke-AppSql.ps1' -Database 'TenantC_Aperture' -Query "IF OBJECT_ID('dbo.Conversations') IS NOT NULL DELETE FROM dbo.Conversations WHERE BranchId = $createdBranchId; DELETE FROM dbo.Branches WHERE BranchId = $createdBranchId;" | Out-Null
    }
}

Say $(if ($fails) { "$fails FAILED" } else { 'ALL PASSED' })
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($fails) { exit 1 }
