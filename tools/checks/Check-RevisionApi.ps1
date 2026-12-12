# Phase 7 verification (Revision tasks 6.1, 6.3, 6.4, 6.5, 7.1, 7.2):
# - Read-only checks & all 7 KPI tile count pairs on Tenant B (manager2, lenslight.admin)
# - Write checks on Tenant C (manager.main, staff.main, aperture.admin) with full SQL cleanup in finally
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-RevisionApi.ps1 [-Api https://localhost:7199/] [-CountPairsOut docs\backend\phase-7\count-pairs.txt]
param(
    [string]$Api = 'https://localhost:7199/',
    [string]$CountPairsOut = ''
)
. "$PSScriptRoot\Common.ps1"
$fails = 0
$passes = 0
function Check([string]$name, [bool]$ok, [string]$detail = '') {
    if ($ok) { $script:passes++; Write-Host "PASS  $name$(if ($detail) { " -- $detail" })" }
    else { $script:fails++; Write-Host "FAIL  $name$(if ($detail) { " -- $detail" })" -ForegroundColor Red }
}
function HasErr($json, [string]$key) {
    if ($null -eq $json -or $null -eq $json.errors) { return $false }
    $prop = $json.errors.PSObject.Properties | Where-Object { $_.Name -eq $key }
    return ($null -ne $prop -and @($prop.Value).Count -gt 0)
}
function SqlC([string]$q) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File "$App\tools\Invoke-AppSql.ps1" -Database TenantC_Aperture -Query "SET NOCOUNT ON; $q" 2>&1 | Out-String
}

$mB = Connect-Api -User manager2 -Api $Api
$aB = Connect-Api -User lenslight.admin -Api $Api
$mC = Connect-Api -User manager.main -Api $Api
$sC = Connect-Api -User staff.main -Api $Api
$aC = Connect-Api -User aperture.admin -Api $Api

$createdCustomerIds = New-Object System.Collections.Generic.List[int]
$createdReceipts = New-Object System.Collections.Generic.List[string]
$createdInquiryIds = New-Object System.Collections.Generic.List[int]
$createdComplaintIds = New-Object System.Collections.Generic.List[int]

try {
    Write-Host '=== 1. Task 6.1: Mobile normalization & digit search ===' -ForegroundColor Cyan
    $r = Invoke-Api -Method POST -Path 'tenant/customers' -Token $mC -Api $Api -Body @{
        customerName = 'Phase7 Bad Mobile'; contactNumber = '12345'
    }
    Check '6.1 invalid mobile rejected with errors.contactNumber' ($r.Status -eq 400 -and (HasErr $r.Json 'contactNumber')) "HTTP $($r.Status)"

    $r = Invoke-Api -Method POST -Path 'tenant/customers' -Token $mC -Api $Api -Body @{
        customerName = 'Phase7 RevTest Mobile'; contactNumber = '+63 998-765-4321'
    }
    Check '6.1 create with +63 normalizes to 09987654321' ($r.Status -eq 201 -and $r.Json.contactNumber -eq '09987654321') "HTTP $($r.Status) stored=$($r.Json.contactNumber)"
    $custId = [int]$r.Json.customerId
    if ($custId -gt 0) { $createdCustomerIds.Add($custId) }

    foreach ($qTerm in @('09987654321', '0998 765 4321', '+63 998 765 4321')) {
        $enc = [Uri]::EscapeDataString($qTerm)
        $sr = Invoke-Api -Path "tenant/customers?q=$enc&page=1&size=10" -Token $mC -Api $Api
        $hit = @($sr.Json.items | Where-Object { $_.customerId -eq $custId }).Count -eq 1
        Check "6.1 Customers digit search '$qTerm'" ($sr.Status -eq 200 -and $hit) "total=$($sr.Json.total)"
    }

    $r = Invoke-Api -Method PUT -Path "tenant/customers/$custId" -Token $mC -Api $Api -Body @{
        customerName = 'Phase7 RevTest Mobile'; contactNumber = '0998 765 4322'
    }
    Check '6.1 update normalizes spaced mobile to 09987654322' ($r.Status -eq 200 -and $r.Json.contactNumber -eq '09987654322') "HTTP $($r.Status) stored=$($r.Json.contactNumber)"

    # Offline sync with dashed pre-upgrade mobile & empty fieldValues
    $syncBatch = @{
        items = @(@{
            clientRowId = [guid]::NewGuid().ToString()
            kind = 'contact'
            createdAt = (Get-Date -Format 'yyyy-MM-ddTHH:mm:ss')
            customerClientRowId = $null
            payload = @{ customerName = 'Phase7 RevTest SyncMobile'; contactNumber = '0998-765-4323'; fieldValues = @{} }
        })
    }
    $sr = Invoke-Api -Method POST -Path 'tenant/sync' -Token $mC -Api $Api -Body $syncBatch
    $sItem = @($sr.Json.results)[0]
    $syncCustId = if ($sItem.serverId) { [int]$sItem.serverId } else { 0 }
    if ($syncCustId -gt 0) { $createdCustomerIds.Add($syncCustId) }
    $sCust = if ($syncCustId -gt 0) { (Invoke-Api -Path "tenant/customers/$syncCustId" -Token $mC -Api $Api).Json } else { $null }
    Check '6.1 offline sync normalizes dashed mobile to 09987654323' ($sr.Status -eq 200 -and $sItem.status -eq 'Accepted' -and $sCust.contactNumber -eq '09987654323') "status=$($sItem.status) stored=$($sCust.contactNumber)"

    # Read-only digit search on Risk (Tenant B)
    $riskSample = @((Invoke-Api -Path 'tenant/risk?page=1&size=1' -Token $mB -Api $Api).Json.items)[0]
    if ($riskSample -and $riskSample.contactNumber -and $riskSample.contactNumber.Length -eq 11) {
        $mRaw = $riskSample.contactNumber
        $mIntl = "+63 $($mRaw.Substring(1,3)) $($mRaw.Substring(4,3)) $($mRaw.Substring(7,4))"
        $rr = Invoke-Api -Path ("tenant/risk?q=" + [Uri]::EscapeDataString($mIntl)) -Token $mB -Api $Api
        Check '6.1 Risk digit search (+63 formatted) finds customer' ($rr.Status -eq 200 -and @($rr.Json.items | Where-Object { $_.customerId -eq $riskSample.customerId }).Count -eq 1) "total=$($rr.Json.total)"
    } else {
        Check '6.1 Risk digit search (+63 formatted) finds customer' $false 'No risk sample with 11-digit mobile'
    }

    # Waitlist digit search on Tenant C
    $prodList = @((Invoke-Api -Path 'tenant/availability?page=1&size=50' -Token $mC -Api $Api).Json.items)
    $inStockProd = @($prodList | Where-Object { $_.kind -eq 'Product' -and $_.quantityOnHand -gt 0 })[0]
    $svcList = @((Invoke-Api -Path 'tenant/availability?includeServices=true&page=1&size=50' -Token $mC -Api $Api).Json.items)
    $svcProd = @($svcList | Where-Object { $_.kind -eq 'Service' })[0]
    $wlInq = Invoke-Api -Method POST -Path 'tenant/inquiries' -Token $mC -Api $Api -Body @{
        customerId = $custId; productId = $inStockProd.productId; subject = 'Phase7 waitlist digit check'; channel = 'Phone'; status = 'Waiting for Stock'
    }
    if ($wlInq.Status -eq 201) { $createdInquiryIds.Add([int]$wlInq.Json.inquiryId) }
    $wlSearch = Invoke-Api -Path ("tenant/items/$($inStockProd.productId)/waitlist?q=" + [Uri]::EscapeDataString('+63 998 765 4322')) -Token $mC -Api $Api
    Check '6.1 Waitlist digit search (+63 formatted) finds customer' ($wlSearch.Status -eq 200 -and @($wlSearch.Json.items | Where-Object { $_.customerId -eq $custId }).Count -eq 1) "total=$($wlSearch.Json.total)"

    Write-Host '=== 2. Task 6.3: Field errors & API limits ===' -ForegroundColor Cyan
    $r = Invoke-Api -Method PUT -Path 'tenant/settings' -Token $aB -Api $Api -Body @{ recencyMultiplier = 2.0; lostMultiplier = 2.0 }
    Check '6.3 Settings Lost <= Overdue returns errors.lostMultiplier' ($r.Status -eq 400 -and (HasErr $r.Json 'lostMultiplier')) "HTTP $($r.Status)"

    $r = Invoke-Api -Method POST -Path 'tenant/custom-fields' -Token $aB -Api $Api -Body @{ label = 'BadTypeTest'; fieldType = 'Bogus'; sortOrder = 1; isActive = $true }
    Check '6.3 Custom field bad fieldType returns errors.fieldType' ($r.Status -eq 400 -and (HasErr $r.Json 'fieldType')) "HTTP $($r.Status)"

    $cfItems = @((Invoke-Api -Path 'tenant/custom-fields?page=1&size=20' -Token $mC -Api $Api).Json.items)
    $reqCfs = @($cfItems | Where-Object { $_.isRequired })
    function ValidCfVal($cf) {
        if ($cf.fieldType -eq 'Number') { return '1' }
        if ($cf.fieldType -eq 'Date') { return '2026-01-01' }
        if ($cf.fieldType -eq 'Choice' -and $cf.choices) { return ($cf.choices -split '\|')[0] }
        return 'ok'
    }
    $fvBody = @{ '99999' = 'abc' }
    foreach ($rcf in $reqCfs) { $fvBody[[string]$rcf.fieldId] = (ValidCfVal $rcf) }
    $r = Invoke-Api -Method POST -Path 'tenant/customers' -Token $mC -Api $Api -Body @{
        customerName = 'Phase7 BadFieldVal'; contactNumber = '09987654399'; fieldValues = $fvBody
    }
    Check '6.3 Custom field value error returns errors[fieldValues.99999]' ($r.Status -eq 400 -and (HasErr $r.Json 'fieldValues.99999')) "HTTP $($r.Status)"
    $textCf = @($cfItems | Where-Object { $_.fieldType -eq 'Text' })[0]
    if ($textCf) {
        $fvLong = @{ [string]$textCf.fieldId = ('A' * 201) }
        foreach ($rcf in $reqCfs) { if ($rcf.fieldId -ne $textCf.fieldId) { $fvLong[[string]$rcf.fieldId] = (ValidCfVal $rcf) } }
        $r = Invoke-Api -Method POST -Path 'tenant/customers' -Token $mC -Api $Api -Body @{
            customerName = 'Phase7 LongFieldVal'; contactNumber = '09987654398'; fieldValues = $fvLong
        }
        Check "6.3 Custom text > 200 chars returns errors[fieldValues.$($textCf.fieldId)]" ($r.Status -eq 400 -and (HasErr $r.Json "fieldValues.$($textCf.fieldId)")) "HTTP $($r.Status)"
    }

    $seedPath = Join-Path $App 'Aperture.api\appsettings.Development.json'
    $seed = (Get-Content $seedPath -Raw | ConvertFrom-Json).SeedUsers
    $mCpw = ($seed | Where-Object { $_.Username -eq 'manager.main' }).Password
    $r = Invoke-Api -Method POST -Path 'auth/change-password' -Token $mC -Api $Api -Body @{ currentPassword = $mCpw; newPassword = $mCpw }
    Check '6.3 Change password same as current returns errors.newPassword' ($r.Status -eq 400 -and (HasErr $r.Json 'newPassword')) "HTTP $($r.Status)"

    $oldDate = (Get-Date).AddDays(-400).ToString('yyyy-MM-dd')
    $r = Invoke-Api -Method POST -Path 'tenant/sales' -Token $mC -Api $Api -Body @{
        customerId = $custId; saleDate = $oldDate; paymentMethod = 'Cash'; lines = @(@{ productId = $inStockProd.productId; quantity = 1; amount = 1000 })
    }
    Check '6.3 Sale date > 1 year ago rejected with errors.saleDate' ($r.Status -eq 400 -and (HasErr $r.Json 'saleDate')) "HTTP $($r.Status)"

    $r = Invoke-Api -Method POST -Path 'tenant/sales' -Token $mC -Api $Api -Body @{
        customerId = $custId; paymentMethod = 'Cash'; lines = @(@{ productId = $inStockProd.productId; quantity = 1000; amount = 1000 })
    }
    Check '6.4 Sale qty > 999 rejected with errors.qty & line=0' ($r.Status -eq 400 -and (HasErr $r.Json 'qty') -and $r.Json.line -eq 0) "HTTP $($r.Status)"

    $r = Invoke-Api -Method POST -Path 'tenant/sales' -Token $mC -Api $Api -Body @{
        customerId = $custId; paymentMethod = 'Cash'; lines = @(@{ productId = $inStockProd.productId; quantity = 1; amount = 1000001 })
    }
    Check '6.3 Sale line amount > 1,000,000 rejected with errors.amount' ($r.Status -eq 400 -and (HasErr $r.Json 'amount')) "HTTP $($r.Status)"

    $r = Invoke-Api -Method POST -Path 'tenant/sales' -Token $mC -Api $Api -Body @{
        customerId = $custId; paymentMethod = 'Cash'; lines = @(@{ productId = $inStockProd.productId; quantity = 1; amount = 1000; serialNo = ('X' * 41) })
    }
    Check '6.4 Sale serialNo > 40 chars rejected with errors.serialNo' ($r.Status -eq 400 -and (HasErr $r.Json 'serialNo')) "HTTP $($r.Status)"

    $ctypeId = [int]@((Invoke-Api -Path 'tenant/complaint-types?page=1&size=1' -Token $mC -Api $Api).Json.items)[0].complaintTypeId
    $r = Invoke-Api -Method POST -Path 'tenant/complaints' -Token $mC -Api $Api -Body @{
        customerId = $custId; complaintTypeId = $ctypeId; priority = $null; details = 'Phase7 default priority test'
    }
    if ($r.Status -eq 201) { $createdComplaintIds.Add([int]$r.Json.complaintId) }
    Check '6.3 Complaint omitted priority defaults to Medium' ($r.Status -eq 201 -and $r.Json.priority -eq 'Medium') "HTTP $($r.Status) priority=$($r.Json.priority)"

    Write-Host '=== 3. Task 6.4: SerialNo, void reasons/note, usernames, deactivate 403 ===' -ForegroundColor Cyan
    $sn = 'SN-P7-884422'
    $r = Invoke-Api -Method POST -Path 'tenant/sales' -Token $mC -Api $Api -Body @{
        customerId = $custId; paymentMethod = 'Cash'; lines = @(@{ productId = $inStockProd.productId; quantity = 1; amount = 2500; serialNo = $sn })
    }
    Check '6.4 Sale with serialNo created (201)' ($r.Status -eq 201) "HTTP $($r.Status) receipt=$($r.Json.receiptNo)"
    $rec1 = [string]$r.Json.receiptNo
    if ($rec1) { $createdReceipts.Add($rec1) }

    $det = Invoke-Api -Path "tenant/sales/$([Uri]::EscapeDataString($rec1))" -Token $mC -Api $Api
    Check '6.4 Sale detail returns serialNo on product line' ($det.Status -eq 200 -and @($det.Json.lines)[0].serialNo -eq $sn) "serialNo=$(@($det.Json.lines)[0].serialNo)"

    $sFind = Invoke-Api -Path ("tenant/sales?q=" + [Uri]::EscapeDataString($sn)) -Token $mC -Api $Api
    Check '6.4 Sales search finds sale by serialNo' ($sFind.Status -eq 200 -and $sFind.Json.total -eq 1 -and @($sFind.Json.items)[0].receiptNo -eq $rec1) "total=$($sFind.Json.total)"

    $r = Invoke-Api -Method POST -Path "tenant/sales/$([Uri]::EscapeDataString($rec1))/void" -Token $mC -Api $Api -Body @{ reason = 'Made up reason' }
    Check '6.4 Void rejects non-list reason with errors.reason' ($r.Status -eq 400 -and (HasErr $r.Json 'reason')) "HTTP $($r.Status)"

    $r = Invoke-Api -Method POST -Path "tenant/sales/$([Uri]::EscapeDataString($rec1))/void" -Token $mC -Api $Api -Body @{ reason = 'Duplicate entry'; voidNote = 'Phase 7 verification note' }
    Check '6.4 Void accepts fixed reason + optional voidNote' ($r.Status -eq 200 -and $r.Json.status -eq 'Voided' -and $r.Json.voidReason -eq 'Duplicate entry' -and $r.Json.voidNote -eq 'Phase 7 verification note') "status=$($r.Json.status) note=$($r.Json.voidNote)"

    $sug = Invoke-Api -Path ('tenant/users/suggest-username?fullName=' + [Uri]::EscapeDataString([string]::Concat('Ni', [char]0x00F1, 'a Pe', [char]0x00F1, 'a'))) -Token $aC -Api $Api
    Check '6.4 Suggest username folds accents (Niña Peña -> nina.pena)' ($sug.Status -eq 200 -and $sug.Json.username -match '^nina\.pena\d*$') "suggested=$($sug.Json.username)"

    $r = Invoke-Api -Method POST -Path 'tenant/users' -Token $aC -Api $Api -Body @{
        fullName = 'Test Accent'; username = ([string]::Concat('pe', [char]0x00F1, 'a')); role = 'Staff'; branchId = 1
    }
    Check '6.4 User create rejects non-ASCII username with errors.username' ($r.Status -eq 400 -and (HasErr $r.Json 'username')) "HTTP $($r.Status)"

    $r1 = Invoke-Api -Method POST -Path "tenant/customers/$custId/deactivate" -Token $sC -Api $Api
    $r2 = Invoke-Api -Method POST -Path "tenant/customers/$custId/reactivate" -Token $sC -Api $Api
    Check '6.4 Decision 11: Staff gets 403 on deactivate & reactivate' ($r1.Status -eq 403 -and $r2.Status -eq 403) "deact=$($r1.Status) react=$($r2.Status)"

    $r1 = Invoke-Api -Method POST -Path "tenant/customers/$custId/deactivate" -Token $mC -Api $Api
    $r2 = Invoke-Api -Method POST -Path "tenant/customers/$custId/reactivate" -Token $mC -Api $Api
    Check '6.4 Decision 11: Manager can deactivate & reactivate (204)' ($r1.Status -eq 204 -and $r2.Status -eq 204) "deact=$($r1.Status) react=$($r2.Status)"

    Write-Host '=== 4. Task 6.5: ConvertedReceiptNo, Operational PDF channels, G3 insight ===' -ForegroundColor Cyan
    $svcSale = Invoke-Api -Method POST -Path 'tenant/sales' -Token $mC -Api $Api -Body @{
        customerId = $custId; paymentMethod = 'Cash'; lines = @(@{ productId = $svcProd.productId; quantity = 1; amount = 1500 })
    }
    $rec2 = [string]$svcSale.Json.receiptNo
    if ($rec2) { $createdReceipts.Add($rec2) }

    $inq = Invoke-Api -Method POST -Path 'tenant/inquiries' -Token $mC -Api $Api -Body @{
        customerId = $custId; subject = 'Phase7 convert receipt test'; channel = 'Walk-in'; status = 'Open'
    }
    $inqId = [int]$inq.Json.inquiryId
    if ($inqId -gt 0) { $createdInquiryIds.Add($inqId) }

    $badConv = Invoke-Api -Method PUT -Path "tenant/inquiries/$inqId/status" -Token $mC -Api $Api -Body @{ status = 'Converted'; convertedReceiptNo = 'OR-DOES-NOT-EXIST' }
    Check '6.5 Mark converted rejects invalid receipt with errors.convertedReceiptNo' ($badConv.Status -eq 400 -and (HasErr $badConv.Json 'convertedReceiptNo')) "HTTP $($badConv.Status)"

    $okConv = Invoke-Api -Method PUT -Path "tenant/inquiries/$inqId/status" -Token $mC -Api $Api -Body @{ status = 'Converted'; convertedReceiptNo = $rec2 }
    Check '6.5 Mark converted saves convertedReceiptNo' ($okConv.Status -eq 200 -and $okConv.Json.status -eq 'Converted' -and $okConv.Json.convertedReceiptNo -eq $rec2) "saved=$($okConv.Json.convertedReceiptNo)"

    # Operational PDF channels + lock (Tenant B)
    $pdfPath = Join-Path $Scratch 'phase7-op-report.pdf'
    $handler = New-Object System.Net.Http.HttpClientHandler
    $handler.ServerCertificateCustomValidationCallback = [System.Net.Http.HttpClientHandler]::DangerousAcceptAnyServerCertificateValidator
    $http = New-Object System.Net.Http.HttpClient($handler)
    $http.DefaultRequestHeaders.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $mB)
    $resp = $http.GetAsync("${Api}tenant/reports/operational?from=2025-12-12&to=2026-12-11").GetAwaiter().GetResult()
    $bytes = $resp.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $http.Dispose(); $handler.Dispose()
    [IO.File]::WriteAllBytes($pdfPath, $bytes)
    $pdfCheck = & python -I -c "import sys; from pypdf import PdfReader; r=PdfReader(sys.argv[1]); r.decrypt('') if r.is_encrypted else None; p=int(r.trailer['/Encrypt'].get_object()['/P'])&0xFFFFFFFF; txt='\n'.join((pg.extract_text() or '') for pg in r.pages); ok=r.is_encrypted and not (p&8) and all(k in txt for k in ['Inquiries by channel','Walk-in','Phone','Chat','Email']); print('OK' if ok else 'FAIL')" $pdfPath 2>&1
    Check '6.5 Operational PDF has Inquiries by channel & stays locked' ($resp.StatusCode -eq 200 -and "$pdfCheck".Trim() -eq 'OK') "status=$([int]$resp.StatusCode) pypdf=$pdfCheck"

    Write-Host '=== 5. Tasks 7.1 & 7.2: 7 KPI tile count pairs & KPI definitions ===' -ForegroundColor Cyan
    $bi = (Invoke-Api -Path 'tenant/bi/summary' -Token $mB -Api $Api).Json
    $from = $bi.from.Substring(0, 10)
    $to = $bi.to.Substring(0, 10)
    $kpis = @($bi.kpis)

    # G3 suggestion check (DATA-07)
    $g3Top = @($bi.graphs.complaintTypes)[0].label
    $g3Sug = @($bi.graphs.notes | Where-Object { $_.number -eq 3 })[0].suggestions[0]
    Check '6.5 G3 suggestion uses top complaint type (no hardcoded repair turnaround)' ($g3Sug -match [Regex]::Escape($g3Top) -and $g3Sug -notmatch 'repair turnaround') "top='$g3Top' sug='$g3Sug'"

    $pairLines = New-Object System.Collections.Generic.List[string]
    $pairLines.Add("# Phase 7 KPI Tile Count Pairs (Tenant B, $from to $to)")
    $pairLines.Add("")
    $pairLines.Add("| # | KPI Tile | BI Metric | List Endpoint | List Total | Match |")
    $pairLines.Add("|---|---|---|---|---|---|")

    # 1. Active customers -> customers?segment=New,Active
    $l1 = (Invoke-Api -Path 'tenant/customers?segment=New,Active&page=1&size=1' -Token $mB -Api $Api).Json
    $ok1 = ($kpis[0].numerator -eq $l1.total)
    Check '7.1 Tile 1 Active customers == customers?segment=New,Active' $ok1 "BI=$($kpis[0].numerator) List=$($l1.total)"
    $pairLines.Add("| 1 | Active customers | numerator=$($kpis[0].numerator) | GET /tenant/customers?segment=New,Active | $($l1.total) | $(if($ok1){'PASS'}else{'FAIL'}) |")

    # 2. Repeat customer rate -> customers?repeatFrom=&repeatTo=
    $l2 = (Invoke-Api -Path "tenant/customers?repeatFrom=$from&repeatTo=$to&page=1&size=1" -Token $mB -Api $Api).Json
    $ok2 = ($kpis[1].numerator -eq $l2.total)
    Check '7.1 Tile 2 Repeat customer rate == customers?repeatFrom&repeatTo' $ok2 "BI=$($kpis[1].numerator)/$($kpis[1].denominator) ($($kpis[1].value)%) List=$($l2.total)"
    $pairLines.Add("| 2 | Repeat customer rate | numerator=$($kpis[1].numerator) (of $($kpis[1].denominator)) | GET /tenant/customers?repeatFrom=$from&repeatTo=$to | $($l2.total) | $(if($ok2){'PASS'}else{'FAIL'}) |")

    # 3. Inquiry conversion -> inquiries?status=Converted&from=&to=
    $l3 = (Invoke-Api -Path "tenant/inquiries?status=Converted&from=$from&to=$to&page=1&size=1" -Token $mB -Api $Api).Json
    $ok3 = ($kpis[2].numerator -eq $l3.total)
    Check '7.1 Tile 3 Inquiry conversion == inquiries?status=Converted&from&to' $ok3 "BI=$($kpis[2].numerator)/$($kpis[2].denominator) List=$($l3.total)"
    $pairLines.Add("| 3 | Inquiry conversion | numerator=$($kpis[2].numerator) (of $($kpis[2].denominator)) | GET /tenant/inquiries?status=Converted&from=$from&to=$to | $($l3.total) | $(if($ok3){'PASS'}else{'FAIL'}) |")

    # 4. Complaint resolution -> complaints?from=&to=&sort=openFirst
    $l4 = (Invoke-Api -Path "tenant/complaints?from=$from&to=$to&sort=openFirst&page=1&size=5" -Token $mB -Api $Api).Json
    $ok4 = ($kpis[3].denominator -eq $l4.total)
    $firstOpen = @($l4.items).Count -eq 0 -or @($l4.items)[0].status -ne 'Resolved' -or $kpis[3].numerator -eq $kpis[3].denominator
    Check '7.1 Tile 4 Complaint resolution == complaints?from&to&sort=openFirst' ($ok4 -and $firstOpen) "BI=$($kpis[3].numerator)/$($kpis[3].denominator) List=$($l4.total) firstStatus=$(@($l4.items)[0].status)"
    $pairLines.Add("| 4 | Complaint resolution | denominator=$($kpis[3].denominator) (resolved=$($kpis[3].numerator)) | GET /tenant/complaints?from=$from&to=$to&sort=openFirst | $($l4.total) | $(if($ok4 -and $firstOpen){'PASS'}else{'FAIL'}) |")

    # 5. Average rating -> feedback?from=&to=&sort=ratingAsc
    $l5 = (Invoke-Api -Path "tenant/feedback?from=$from&to=$to&sort=ratingAsc&page=1&size=5" -Token $mB -Api $Api).Json
    $ok5 = ($kpis[4].denominator -eq $l5.total)
    $ascOk = $true
    $fbItems = @($l5.items)
    for ($i = 1; $i -lt $fbItems.Count; $i++) { if ($fbItems[$i].rating -lt $fbItems[$i - 1].rating) { $ascOk = $false } }
    Check '7.1 Tile 5 Average rating == feedback?from&to&sort=ratingAsc' ($ok5 -and $ascOk) "BI=sum:$($kpis[4].numerator)/n:$($kpis[4].denominator) List=$($l5.total) asc=$ascOk"
    $pairLines.Add("| 5 | Average rating | denominator=$($kpis[4].denominator) (avg=$($kpis[4].value)) | GET /tenant/feedback?from=$from&to=$to&sort=ratingAsc | $($l5.total) | $(if($ok5 -and $ascOk){'PASS'}else{'FAIL'}) |")

    # 6. At-risk customers -> risk?segment=At risk
    $l6 = (Invoke-Api -Path 'tenant/risk?segment=At%20risk&page=1&size=1' -Token $mB -Api $Api).Json
    $ok6 = ($kpis[5].numerator -eq $l6.total)
    Check '7.1 Tile 6 At-risk customers == risk?segment=At risk' $ok6 "BI=$($kpis[5].numerator) List=$($l6.total)"
    $pairLines.Add("| 6 | At-risk customers | numerator=$($kpis[5].numerator) | GET /tenant/risk?segment=At%20risk | $($l6.total) | $(if($ok6){'PASS'}else{'FAIL'}) |")

    # 7. Retention success -> retention/actions?outcomeFrom=&outcomeTo=
    $l7 = (Invoke-Api -Path "tenant/retention/actions?outcomeFrom=$from&outcomeTo=$to&page=1&size=1" -Token $mB -Api $Api).Json
    $l7Ret = (Invoke-Api -Path "tenant/retention/actions?status=Retained&outcomeFrom=$from&outcomeTo=$to&page=1&size=1" -Token $mB -Api $Api).Json
    $ok7 = ($kpis[6].denominator -eq $l7.total -and $kpis[6].numerator -eq $l7Ret.total)
    Check '7.1 Tile 7 Retention success == retention/actions?outcomeFrom&outcomeTo' $ok7 "BI=$($kpis[6].numerator)/$($kpis[6].denominator) List=$($l7.total) Retained=$($l7Ret.total)"
    $pairLines.Add("| 7 | Retention success | denominator=$($kpis[6].denominator) (retained=$($kpis[6].numerator)) | GET /tenant/retention/actions?outcomeFrom=$from&outcomeTo=$to | $($l7.total) | $(if($ok7){'PASS'}else{'FAIL'}) |")

    # 7.2 Small previous base (< 30) verification on default 12m + short 14d window
    $shortBi = (Invoke-Api -Path "tenant/bi/summary?from=2026-11-28&to=2026-12-11" -Token $mB -Api $Api).Json
    $metaOk = $true
    $sawSmallBase = $false
    foreach ($set in @($kpis, @($shortBi.kpis))) {
        foreach ($k in $set) {
            if ($k.asOfToday) {
                if ($null -ne $k.previousBase -or $k.changeShown -ne $false) { $metaOk = $false }
            } else {
                if ($k.previousBase -ne $k.previousDenominator) { $metaOk = $false }
                if ($k.previousBase -lt 30) {
                    $sawSmallBase = $true
                    if ($k.changeShown -ne $false -or $null -ne $k.previous) { $metaOk = $false }
                } else {
                    if ($k.changeShown -ne $true -or $null -eq $k.previous) { $metaOk = $false }
                }
            }
        }
    }
    Check '7.2 Small previous base (< 30) sets changeShown=false & previous=null' ($metaOk -and $sawSmallBase) "metaOk=$metaOk sawSmallBase=$sawSmallBase"

    $pairLines.Add("")
    $pairLines.Add("## 7.2 KPI Previous Base & ChangeShown (12-month default window)")
    $pairLines.Add("")
    $pairLines.Add("| KPI | Value | Previous | PreviousBase | ChangeShown |")
    $pairLines.Add("|---|---|---|---|---|")
    foreach ($k in $kpis) {
        $pairLines.Add("| $($k.name) | $($k.value) | $(if($null -eq $k.previous){'null'}else{$k.previous}) | $(if($null -eq $k.previousBase){'null'}else{$k.previousBase}) | $($k.changeShown) |")
    }
    if ($CountPairsOut) {
        $dir = Split-Path $CountPairsOut -Parent
        if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
        [IO.File]::WriteAllLines($CountPairsOut, $pairLines, $Utf8)
        Write-Host "Wrote count pairs to $CountPairsOut"
    }
}
finally {
    Write-Host '=== Cleanup Tenant C test rows ===' -ForegroundColor Cyan
    if ($createdInquiryIds.Count -gt 0) {
        $inInq = ($createdInquiryIds) -join ','
        SqlC "DELETE FROM dbo.InquiryStatusChanges WHERE InquiryId IN ($inInq); DELETE FROM dbo.Inquiries WHERE InquiryId IN ($inInq);" | Out-Null
    }
    if ($createdComplaintIds.Count -gt 0) {
        $inCmp = ($createdComplaintIds) -join ','
        SqlC "DELETE FROM dbo.ComplaintStatusChanges WHERE ComplaintId IN ($inCmp); DELETE FROM dbo.Complaints WHERE ComplaintId IN ($inCmp);" | Out-Null
    }
    if ($createdReceipts.Count -gt 0) {
        $inRec = ($createdReceipts | ForEach-Object { "N'$($_ -replace "'","''")'" }) -join ','
        SqlC "DELETE p FROM dbo.Purchases p JOIN dbo.Receipts r ON r.ReceiptId = p.ReceiptId WHERE r.ReceiptNo IN ($inRec); DELETE FROM dbo.Receipts WHERE ReceiptNo IN ($inRec);" | Out-Null
    }
    if ($createdCustomerIds.Count -gt 0) {
        $inCust = ($createdCustomerIds) -join ','
        SqlC "DELETE FROM dbo.CustomerFieldValues WHERE CustomerId IN ($inCust); DELETE FROM dbo.Customers WHERE CustomerId IN ($inCust);" | Out-Null
    }
    $left = (SqlC "SELECT COUNT(*) FROM dbo.Customers WHERE CustomerName LIKE N'Phase7 %';").Trim()
    Write-Host "Tenant C cleanup complete (Phase7 test customers left: $left)"
}

Write-Host ""
if ($fails -gt 0) { Write-Host "$passes passed, $fails FAILED" -ForegroundColor Red; exit 1 }
Write-Host "ALL PASSED ($passes/$passes)" -ForegroundColor Green
exit 0
