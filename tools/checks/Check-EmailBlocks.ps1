# Backend 05 Step B2: verifies email blocks & images endpoints (upload image, GET image, bad magic bytes 400,
# PUT/GET template blocks, plain-text Body rewrite, POST /tenant/email/preview with html & image URLs,
# plain-text template preview with html=null, NO sends), then deletes ONLY the test rows it created on Tenant C.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-EmailBlocks.ps1 [-Api https://localhost:7199/] [-Out <file>]
param(
    [string]$Api = 'https://localhost:7199/',
    [string]$Out = ''
)
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'check-email-blocks.txt' }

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
$handler = New-Object System.Net.Http.HttpClientHandler
$handler.ServerCertificateCustomValidationCallback = [System.Net.Http.HttpClientHandler]::DangerousAcceptAnyServerCertificateValidator
$script:LocalHttp = New-Object System.Net.Http.HttpClient($handler)

function Upload-File([string]$url, [string]$token, [byte[]]$bytes, [string]$fileName, [string]$contentType) {
    $mp = New-Object System.Net.Http.MultipartFormDataContent
    $bc = New-Object System.Net.Http.ByteArrayContent(,$bytes)
    $bc.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse($contentType)
    $mp.Add($bc, 'file', $fileName)
    $req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, $url)
    $req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token)
    $req.Content = $mp
    $resp = $script:LocalHttp.SendAsync($req).GetAwaiter().GetResult()
    $text = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $json = $null; try { if ($text) { $json = $text | ConvertFrom-Json } } catch {}
    @{ Status = [int]$resp.StatusCode; Text = $text; Json = $json }
}

$tokAdmin = Connect-Api -User 'aperture.admin' -Api $Api
$tokStaff = Connect-Api -User 'staff.main' -Api $Api
$tokMgr = Connect-Api -User 'manager.main' -Api $Api

$createdTplId = $null
$createdImgId = $null

# Minimal valid 1x1 PNG (67 bytes)
$validPng = [byte[]](
    0x89,0x50,0x4E,0x47,0x0D,0x0A,0x1A,0x0A,
    0x00,0x00,0x00,0x0D,0x49,0x48,0x44,0x52,
    0x00,0x00,0x00,0x01,0x00,0x00,0x00,0x01,0x08,0x02,0x00,0x00,0x00,0x90,0x77,0x53,0xDE,
    0x00,0x00,0x00,0x0C,0x49,0x44,0x41,0x54,0x78,0x9C,0x63,0xF8,0xCF,0xC0,0x00,0x00,0x03,0x01,0x01,0x00,0x18,0xDD,0x8D,0x05,
    0x00,0x00,0x00,0x00,0x49,0x45,0x4E,0x44,0xAE,0x42,0x60,0x82
)
$fakePng = [Text.Encoding]::UTF8.GetBytes('NOT_A_REAL_PNG_FILE_CONTENT')

try {
    # 1. Reject fake PNG (bad magic bytes) with 400
    $rBadImg = Upload-File ($Api.TrimEnd('/') + '/tenant/email/images') $tokAdmin $fakePng 'fake.png' 'image/png'
    Check ($rBadImg.Status -eq 400) "POST /tenant/email/images rejects bad magic bytes with 400 (got $($rBadImg.Status))"

    # 2. Upload valid 1x1 PNG -> returns imageId, width=1, height=1, sizeBytes
    $rImg = Upload-File ($Api.TrimEnd('/') + '/tenant/email/images') $tokAdmin $validPng 'b2-check.png' 'image/png'
    if ($rImg.Status -eq 200 -and $rImg.Json.imageId) { $createdImgId = [int]$rImg.Json.imageId }
    Check ($rImg.Status -eq 200 -and $createdImgId -gt 0 -and $rImg.Json.width -eq 1 -and $rImg.Json.height -eq 1 -and $rImg.Json.sizeBytes -eq $validPng.Length) `
        "POST /tenant/email/images uploaded valid PNG (id=$createdImgId, $($rImg.Json.width)x$($rImg.Json.height), $($rImg.Json.sizeBytes) B)"

    # 3. GET /tenant/email/images/{id} accessible to signed-in store staff with image/png content-type
    $reqImg = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, ($Api.TrimEnd('/') + "/tenant/email/images/$createdImgId"))
    $reqImg.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $tokStaff)
    $respImg = $script:LocalHttp.SendAsync($reqImg).GetAwaiter().GetResult()
    $gotBytes = $respImg.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $gotCt = $respImg.Content.Headers.ContentType.MediaType
    Check ([int]$respImg.StatusCode -eq 200 -and $gotCt -eq 'image/png' -and $gotBytes.Length -eq $validPng.Length) `
        "GET /tenant/email/images/$createdImgId as Staff returns 200 $gotCt ($($gotBytes.Length) B)"

    # 4. Create temporary test template (initially plain-text)
    $stamp = (Get-Date).ToString('HHmmss')
    $rTpl = Invoke-Api -Method POST -Path 'tenant/email/templates' -Token $tokAdmin -Api $Api -Body @{
        name = "B2 Check Template $stamp"
        subject = "Special offer for {FirstName}"
        body = "Plain body for {FirstName}."
        sortOrder = 99
        isActive = $true
    }
    if ($rTpl.Status -eq 201 -and $rTpl.Json.templateId) { $createdTplId = [int]$rTpl.Json.templateId }
    Check ($rTpl.Status -eq 201 -and $createdTplId -gt 0) "Created test template (id=$createdTplId)"

    # 5. Preview plain-text template (no blocks yet) -> html is null
    $rPrevPlain = Invoke-Api -Method POST -Path 'tenant/email/preview' -Token $tokMgr -Api $Api -Body @{
        templateId = $createdTplId
        customerIds = @(1)
        voucherCode = 'B2TEST'
    }
    $firstPlain = @($rPrevPlain.Json)[0]
    Check ($rPrevPlain.Status -eq 200 -and $null -ne $firstPlain -and $null -eq $firstPlain.html) `
        "POST /tenant/email/preview on plain-text template returns html=null"

    # 6. PUT blocks with invalid http:// button URL -> 400
    $rBadBtn = Invoke-Api -Method PUT -Path "tenant/email/templates/$createdTplId/blocks" -Token $tokAdmin -Api $Api -Body @{
        previewText = 'Bad button check'
        blocks = @(
            @{ type = 'Button'; sortOrder = 1; text = 'Click'; linkUrl = 'http://insecure.example.com' }
        )
    }
    Check ($rBadBtn.Status -eq 400) "PUT blocks rejects non-https Button URL with 400 (got $($rBadBtn.Status))"

    # 7. PUT valid block set (Header image, Heading, Text, Button, Divider) -> replaces blocks & rewrites plain Body
    $rPut = Invoke-Api -Method PUT -Path "tenant/email/templates/$createdTplId/blocks" -Token $tokAdmin -Api $Api -Body @{
        previewText = 'Exclusive B2 preview for {FirstName}'
        blocks = @(
            @{ type = 'Header image'; sortOrder = 1; imageId = $createdImgId; altText = 'Store banner' },
            @{ type = 'Heading'; sortOrder = 2; text = 'Welcome back {FirstName}' },
            @{ type = 'Text'; sortOrder = 3; text = 'Use code {VoucherCode} at {StoreName} for your {LastCategory}.' },
            @{ type = 'Button'; sortOrder = 4; text = 'Claim offer'; linkUrl = 'https://aperturedigital.example.com/offer' },
            @{ type = 'Divider'; sortOrder = 5 }
        )
    }
    Check ($rPut.Status -eq 200 -and $rPut.Json.previewText -eq 'Exclusive B2 preview for {FirstName}' -and @($rPut.Json.blocks).Count -eq 5) `
        "PUT /tenant/email/templates/$createdTplId/blocks saved 5 blocks and previewText"

    # 8. GET blocks returns all 5 in SortOrder
    $rGet = Invoke-Api -Path "tenant/email/templates/$createdTplId/blocks" -Token $tokMgr -Api $Api
    $types = (@($rGet.Json.blocks) | ForEach-Object { $_.type }) -join ','
    Check ($rGet.Status -eq 200 -and $types -eq 'Header image,Heading,Text,Button,Divider') `
        "GET /tenant/email/templates/$createdTplId/blocks returned ordered blocks ($types)"

    # 9. POST /tenant/email/preview now returns non-null HTML with 600px table, image URL, alt text, HTML button, filled placeholders & Unsubscribe link (NO send!)
    $rPrevHtml = Invoke-Api -Method POST -Path 'tenant/email/preview' -Token $tokMgr -Api $Api -Body @{
        templateId = $createdTplId
        customerIds = @(1)
        voucherCode = 'B2VOUCHER'
    }
    $firstHtml = @($rPrevHtml.Json)[0]
    $html = [string]$firstHtml.html
    $hasImgUrl = $html -match "tenant/email/images/$createdImgId"
    $hasAlt = $html -match 'alt="Store banner"'
    $hasBtn = $html -match 'https://aperturedigital\.example\.com/offer' -and $html -match 'Claim offer'
    $hasVoucher = $html -match 'B2VOUCHER' -and ($firstHtml.body -match 'B2VOUCHER')
    $hasUnsub = $html -match 'Unsubscribe' -and $html -match 'width="600"'
    Check ($rPrevHtml.Status -eq 200 -and $hasImgUrl -and $hasAlt -and $hasBtn -and $hasVoucher -and $hasUnsub) `
        "POST /tenant/email/preview returns valid 600px HTML (imgUrl=$hasImgUrl alt=$hasAlt btn=$hasBtn voucher=$hasVoucher unsub=$hasUnsub, len=$($html.Length))"
}
finally {
    if ($createdTplId) {
        SqlC "DELETE FROM dbo.EmailTemplateBlocks WHERE TemplateId = $createdTplId; DELETE FROM dbo.EmailTemplates WHERE TemplateId = $createdTplId;" | Out-Null
    }
    if ($createdImgId) {
        SqlC "DELETE FROM dbo.EmailImages WHERE ImageId = $createdImgId;" | Out-Null
    }
    $leftTpl = (SqlC "SELECT COUNT(*) FROM dbo.EmailTemplates WHERE Name LIKE N'B2 Check Template %';").Trim()
    $leftImg = (SqlC "SELECT COUNT(*) FROM dbo.EmailImages WHERE FileName = N'b2-check.png';").Trim()
    Say "Cleanup complete (B2 check templates left: $leftTpl, images left: $leftImg)"
}

Say $(if ($fails) { "$fails FAILED" } else { 'ALL PASSED' })
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($fails) { exit 1 }
exit 0
