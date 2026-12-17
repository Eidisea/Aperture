# Uploads the 7 brand-matched 1200x400 PNG header images from assets\email-headers\ into dbo.EmailImages
# and builds rich, multi-block HTML EmailTemplateBlocks + PreviewText + synced plain-text Body for all 7
# retention templates across TenantA_Aperture, TenantB_Aperture, and TenantC_Aperture.
# Idempotent; never touches GmailConnections or EmailSends.
param([string[]]$Tenants = @('TenantA_Aperture', 'TenantB_Aperture', 'TenantC_Aperture'))
$ErrorActionPreference = 'Stop'
$App = Split-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) -Parent
$HeaderDir = Join-Path $App 'assets\email-headers'

$templates = @(
    @{
        Name        = 'We miss you'
        File        = '01-we-miss-you.png'
        AltText     = 'Back in focus — Ready for your next frame?'
        PreviewText = 'A personal welcome-back voucher is waiting for you at the counter.'
        Subject     = '{FirstName}, ready for your next frame at {StoreName}?'
        Blocks      = @(
            @{ Type = 'Header image'; Alt = 'Back in focus — Ready for your next frame?' }
            @{ Type = 'Heading'; Text = 'We saved something special for your next shoot, {FirstName}' }
            @{ Type = 'Text'; Text = "It has been a while since your last visit for {LastCategory} gear. Whether you are gearing up for a weekend portrait session, a travel assignment, or refreshing everyday accessories, our specialists at {StoreName} would love to welcome you back." }
            @{ Type = 'Divider' }
            @{ Type = 'Heading'; Text = 'Your Welcome-Back Voucher' }
            @{ Type = 'Text'; Text = "• 10% off your next {LastCategory} accessory or lens add-on`r`n• Complimentary quick camera exterior & mount check at the counter`r`n• Voucher Code: {VoucherCode}`r`n• Valid Until: {ValidUntil}" }
            @{ Type = 'Button'; Text = 'Redeem Voucher at {StoreName}'; Link = 'https://aperturecrm.ph/offers/welcome-back' }
            @{ Type = 'Divider' }
            @{ Type = 'Text'; Text = "Just mention {VoucherCode} at checkout before {ValidUntil} — no appointment needed. We look forward to seeing what you shoot next.`r`n`r`nWarm regards,`r`nThe {StoreName} Counter Team" }
        )
    },
    @{
        Name        = 'Maintenance Voucher'
        File        = '02-maintenance-voucher.png'
        AltText     = 'Bench care — Complimentary Camera and Lens Checkup'
        PreviewText = 'Claim your complimentary bench inspection and maintenance discount before your next shoot.'
        Subject     = '{FirstName}, your complimentary camera & lens checkup at {StoreName}'
        Blocks      = @(
            @{ Type = 'Header image'; Alt = 'Bench care — Complimentary Camera and Lens Checkup' }
            @{ Type = 'Heading'; Text = 'Keep your {LastCategory} kit calibrated and shoot-ready' }
            @{ Type = 'Text'; Text = "Precision optics perform best with periodic bench care. Because it has been some time since we last inspected your {LastCategory} equipment, we have reserved a complimentary 12-point camera and lens health check at {StoreName}." }
            @{ Type = 'Divider' }
            @{ Type = 'Heading'; Text = 'What Your Maintenance Voucher Covers' }
            @{ Type = 'Text'; Text = "• Autofocus micro-calibration & lens mount alignment inspection`r`n• Firmware audit, shutter actuation readout & weather-seal check`r`n• 15% off any recommended preventative bench servicing`r`n• Voucher Code: {VoucherCode} · Valid Until: {ValidUntil}" }
            @{ Type = 'Button'; Text = 'Claim Bench Checkup at {StoreName}'; Link = 'https://aperturecrm.ph/service/maintenance-checkup' }
            @{ Type = 'Divider' }
            @{ Type = 'Text'; Text = "Bring your body and primary lenses to the {StoreName} service counter anytime during store hours with code {VoucherCode}.`r`n`r`nClear frames ahead,`r`n{StoreName} Technical Bench" }
        )
    },
    @{
        Name        = 'Sensor Cleaning Reminder'
        File        = '03-sensor-cleaning.png'
        AltText     = 'Service counter — Keep Every Shot Dust-Free'
        PreviewText = 'Stop cloning out dust spots in post — enjoy priority wet-and-dry sensor cleaning.'
        Subject     = 'Time for a dust-free sensor clean, {FirstName}?'
        Blocks      = @(
            @{ Type = 'Header image'; Alt = 'Service counter — Keep Every Shot Dust-Free' }
            @{ Type = 'Heading'; Text = 'Spotless skies at f/16 — zero cloning in post' }
            @{ Type = 'Text'; Text = "Every lens change outdoors invites micro-dust onto your CMOS sensor. Our optical technicians at {StoreName} perform loupe-verified wet-and-dry sensor cleanings using lab-grade swabs so your highlights and skies stay razor clean." }
            @{ Type = 'Divider' }
            @{ Type = 'Heading'; Text = 'Priority Service Counter Perk' }
            @{ Type = 'Text'; Text = "• Loupe-verified full-frame / APS-C wet-and-dry sensor cleaning`r`n• Complimentary viewfinder, mirror-box & rear-element dust blow`r`n• Same-day counter turnaround when dropped off before 3:00 PM`r`n• Reference Code: {VoucherCode} · Valid Until: {ValidUntil}" }
            @{ Type = 'Button'; Text = 'Book Sensor Cleaning at {StoreName}'; Link = 'https://aperturecrm.ph/service/sensor-cleaning' }
            @{ Type = 'Divider' }
            @{ Type = 'Text'; Text = "Show code {VoucherCode} at the service desk before {ValidUntil}. Takes less than 45 minutes while you browse new glass.`r`n`r`nSee you soon,`r`n{StoreName} Service Counter" }
        )
    },
    @{
        Name        = 'Personal Gear Offer'
        File        = '04-personal-gear-offer.png'
        AltText     = 'Curated for your kit — A Personal Offer on Your Next Upgrade'
        PreviewText = 'Tailored trade-in bonus and specialist bundle pricing on your next upgrade.'
        Subject     = '{FirstName}, a personal {LastCategory} upgrade offer reserved for you'
        Blocks      = @(
            @{ Type = 'Header image'; Alt = 'Curated for your kit — A Personal Offer on Your Next Upgrade' }
            @{ Type = 'Heading'; Text = 'Curated for your {LastCategory} kit, {FirstName}' }
            @{ Type = 'Text'; Text = "Based on your history with {StoreName}, our gear specialists put together a private in-store offer on fresh mirrorless bodies, fast prime lenses, and studio lighting designed to complement your current setup." }
            @{ Type = 'Divider' }
            @{ Type = 'Heading'; Text = 'Your Private Upgrade Privileges' }
            @{ Type = 'Text'; Text = "• Exclusive store credit or bundle savings on {LastCategory} upgrades`r`n• Dedicated 1-on-1 hands-on lens testing right at our counter`r`n• Priority trade-in valuation toward your next body or lens`r`n• Offer Code: {VoucherCode} · Reserved Until: {ValidUntil}" }
            @{ Type = 'Button'; Text = 'Explore Personal Offer at {StoreName}'; Link = 'https://aperturecrm.ph/offers/personal-upgrade' }
            @{ Type = 'Divider' }
            @{ Type = 'Text'; Text = "Ask for a senior gear specialist and present code {VoucherCode} on or before {ValidUntil} — we will have demo units ready for you to test.`r`n`r`nHappy shooting,`r`nThe {StoreName} Specialists" }
        )
    },
    @{
        Name        = 'Follow-Up Check-In'
        File        = '05-follow-up-check-in.png'
        AltText     = 'Gear support — How is your setup performing?'
        PreviewText = 'Quick check-in from our specialists — plus a complimentary counter perk.'
        Subject     = 'How is your {LastCategory} setup performing, {FirstName}?'
        Blocks      = @(
            @{ Type = 'Header image'; Alt = 'Gear support — How is your setup performing?' }
            @{ Type = 'Heading'; Text = 'Checking in on your recent {LastCategory} gear, {FirstName}' }
            @{ Type = 'Text'; Text = "Great photography gear is a long-term partnership. We wanted to check how your {LastCategory} setup from {StoreName} has been performing in the field — and see if you need custom button setup, firmware updates, or lighting/filter advice for your next project." }
            @{ Type = 'Divider' }
            @{ Type = 'Heading'; Text = 'Drop By for Complimentary Gear Support' }
            @{ Type = 'Text'; Text = "• Free firmware update & custom autofocus profile walkthrough`r`n• Hands-on accessory compatibility check (filters, cages, batteries, straps)`r`n• Complimentary microfiber optic care kit with code {VoucherCode}`r`n• Valid Until: {ValidUntil}" }
            @{ Type = 'Button'; Text = 'Schedule Gear Check-In at {StoreName}'; Link = 'https://aperturecrm.ph/support/gear-checkin' }
            @{ Type = 'Divider' }
            @{ Type = 'Text'; Text = "Simply reply to this message or visit any {StoreName} counter before {ValidUntil}. We are always happy to talk shop.`r`n`r`nBest regards,`r`n{StoreName} Customer Care" }
        )
    },
    @{
        Name        = 'Priority Service Pass'
        File        = '06-priority-service-pass.png'
        AltText     = 'Expedited bench access — Your Priority Service Pass'
        PreviewText = 'Skip the standard repair queue with expedited diagnostics and manager oversight.'
        Subject     = '{FirstName}, your Priority Service Pass from {StoreName}'
        Blocks      = @(
            @{ Type = 'Header image'; Alt = 'Expedited bench access — Your Priority Service Pass' }
            @{ Type = 'Heading'; Text = 'Your dedicated Priority Service Pass is active' }
            @{ Type = 'Text'; Text = "We take every minute of gear downtime seriously. To make sure your next visit to {StoreName} is fast, transparent, and worry-free, store management has issued a Priority Service Pass directly under your account." }
            @{ Type = 'Divider' }
            @{ Type = 'Heading'; Text = 'Priority Pass Benefits' }
            @{ Type = 'Text'; Text = "• Front-of-line bench diagnostics within 24 hours of drop-off`r`n• Direct status updates from our lead service manager`r`n• Complimentary sensor & mount inspection on pickup`r`n• Pass Reference: {VoucherCode} · Valid Until: {ValidUntil}" }
            @{ Type = 'Button'; Text = 'Activate Priority Pass at {StoreName}'; Link = 'https://aperturecrm.ph/service/priority-pass' }
            @{ Type = 'Divider' }
            @{ Type = 'Text'; Text = "Present pass code {VoucherCode} to our store manager or counter lead anytime before {ValidUntil}. Thank you for giving us the opportunity to serve you better.`r`n`r`nSincerely,`r`n{StoreName} Store Management" }
        )
    },
    @{
        Name        = 'Loyalty Appreciation Discount'
        File        = '07-loyalty-appreciation.png'
        AltText     = 'Loyal photographer reward — Thank You for Shooting With Us'
        PreviewText = 'An exclusive repeat-photographer reward unlocked for your next purchase.'
        Subject     = 'Thank you for being a loyal {StoreName} photographer, {FirstName}'
        Blocks      = @(
            @{ Type = 'Header image'; Alt = 'Loyal photographer reward — Thank You for Shooting With Us' }
            @{ Type = 'Heading'; Text = 'A member-only thank-you for your continued trust, {FirstName}' }
            @{ Type = 'Text'; Text = "Photographers who keep returning to our counter are the foundation of {StoreName}. In appreciation of your loyalty across {LastCategory} and your continued support of our shop, we have unlocked an exclusive Loyalty Appreciation Discount for your next order." }
            @{ Type = 'Divider' }
            @{ Type = 'Heading'; Text = 'Your Loyal Member Reward' }
            @{ Type = 'Text'; Text = "• Exclusive member-tier savings on cameras, lenses, lighting & bags`r`n• Early access to freshly arrived stock and limited-edition glass`r`n• Priority bench checkup included with your next counter visit`r`n• Member Code: {VoucherCode} · Valid Until: {ValidUntil}" }
            @{ Type = 'Button'; Text = 'Claim Member Reward at {StoreName}'; Link = 'https://aperturecrm.ph/loyalty/member-reward' }
            @{ Type = 'Divider' }
            @{ Type = 'Text'; Text = "Share member code {VoucherCode} at checkout on or before {ValidUntil}. Thank you for shooting with us!`r`n`r`nWith gratitude,`r`nThe {StoreName} Team" }
        )
    }
)

$secrets = & dotnet user-secrets list --project (Join-Path $App 'Aperture.api\Aperture.api.csproj') 2>$null

foreach ($tenantKey in $Tenants) {
    $cs = ($secrets | Where-Object { $_ -like "ConnectionStrings:${tenantKey} =*" } | Select-Object -First 1) -replace "^ConnectionStrings:${tenantKey}\s*=\s*", ''
    if (-not $cs) { throw "Missing ConnectionStrings:$tenantKey in user-secrets" }

    $conn = New-Object System.Data.SqlClient.SqlConnection($cs)
    $conn.Open()
    $tx = $conn.BeginTransaction()
    try {
        # Load BlockTypeId lookup & actor user
        $btMap = @{}
        $cBt = $conn.CreateCommand(); $cBt.Transaction = $tx
        $cBt.CommandText = "SELECT Name, BlockTypeId FROM dbo.EmailBlockTypes"
        $rBt = $cBt.ExecuteReader()
        while ($rBt.Read()) { $btMap[$rBt.GetString(0)] = [byte]$rBt.GetValue(1) }
        $rBt.Close()

        $cUser = $conn.CreateCommand(); $cUser.Transaction = $tx
        $cUser.CommandText = "SELECT TOP (1) UserId FROM dbo.Users WHERE IsActive = 1 ORDER BY UserId"
        $actorId = [string]$cUser.ExecuteScalar()

        $seededCount = 0
        $totalBlocks = 0

        foreach ($tpl in $templates) {
            # Find template
            $cFind = $conn.CreateCommand(); $cFind.Transaction = $tx
            $cFind.CommandText = "SELECT TemplateId FROM dbo.EmailTemplates WHERE Name = @n"
            $cFind.Parameters.AddWithValue('@n', $tpl.Name) | Out-Null
            $tidObj = $cFind.ExecuteScalar()
            if ($null -eq $tidObj) { continue }
            $tid = [int]$tidObj

            # Upload or reuse EmailImages row for this header PNG
            $pngPath = Join-Path $HeaderDir $tpl.File
            $bytes = [IO.File]::ReadAllBytes($pngPath)
            if ($bytes.Length -gt 409600) { throw "$($tpl.File) exceeds 400 KB ($($bytes.Length) bytes)" }

            $cImgFind = $conn.CreateCommand(); $cImgFind.Transaction = $tx
            $cImgFind.CommandText = "SELECT TOP (1) ImageId FROM dbo.EmailImages WHERE FileName = @fn ORDER BY ImageId DESC"
            $cImgFind.Parameters.AddWithValue('@fn', $tpl.File) | Out-Null
            $imgIdObj = $cImgFind.ExecuteScalar()
            if ($null -eq $imgIdObj) {
                $cImgIns = $conn.CreateCommand(); $cImgIns.Transaction = $tx
                $cImgIns.CommandText = @"
INSERT dbo.EmailImages (FileName, ContentType, Width, Height, SizeBytes, Bytes, UploadedAt, UploadedByUserId)
OUTPUT INSERTED.ImageId
VALUES (@fn, N'image/png', 1200, 400, @sz, @bytes, DATEADD(HOUR, 8, SYSUTCDATETIME()), @uid);
"@
                $cImgIns.Parameters.AddWithValue('@fn', $tpl.File) | Out-Null
                $cImgIns.Parameters.AddWithValue('@sz', $bytes.Length) | Out-Null
                $pBytes = $cImgIns.Parameters.Add('@bytes', [System.Data.SqlDbType]::VarBinary, -1)
                $pBytes.Value = $bytes
                $cImgIns.Parameters.AddWithValue('@uid', $actorId) | Out-Null
                $imgId = [int]$cImgIns.ExecuteScalar()
            } else {
                $imgId = [int]$imgIdObj
                $cImgUpd = $conn.CreateCommand(); $cImgUpd.Transaction = $tx
                $cImgUpd.CommandText = "UPDATE dbo.EmailImages SET SizeBytes = @sz, Bytes = @bytes, Width = 1200, Height = 400 WHERE ImageId = @id"
                $cImgUpd.Parameters.AddWithValue('@sz', $bytes.Length) | Out-Null
                $pBytes = $cImgUpd.Parameters.Add('@bytes', [System.Data.SqlDbType]::VarBinary, -1)
                $pBytes.Value = $bytes
                $cImgUpd.Parameters.AddWithValue('@id', $imgId) | Out-Null
                $cImgUpd.ExecuteNonQuery() | Out-Null
            }

            # Build plain-text Body synced with blocks
            $plainParts = New-Object System.Collections.Generic.List[string]
            foreach ($b in $tpl.Blocks) {
                switch ($b.Type) {
                    'Header image' { if ($b.Alt) { $plainParts.Add("[$($b.Alt)]") } }
                    'Heading'      { if ($b.Text) { $plainParts.Add($b.Text) } }
                    'Text'         { if ($b.Text) { $plainParts.Add($b.Text) } }
                    'Button'       { if ($b.Text -and $b.Link) { $plainParts.Add("$($b.Text): $($b.Link)") } }
                    'Divider'      { $plainParts.Add('---') }
                }
            }
            $plainBody = [string]::Join("`r`n`r`n", $plainParts)

            # Update template Subject, Body, PreviewText
            $cTplUpd = $conn.CreateCommand(); $cTplUpd.Transaction = $tx
            $cTplUpd.CommandText = "UPDATE dbo.EmailTemplates SET Subject = @sub, Body = @body, PreviewText = @prev WHERE TemplateId = @tid"
            $cTplUpd.Parameters.AddWithValue('@sub', $tpl.Subject) | Out-Null
            $cTplUpd.Parameters.AddWithValue('@body', $plainBody) | Out-Null
            $cTplUpd.Parameters.AddWithValue('@prev', $tpl.PreviewText) | Out-Null
            $cTplUpd.Parameters.AddWithValue('@tid', $tid) | Out-Null
            $cTplUpd.ExecuteNonQuery() | Out-Null

            # Replace blocks cleanly
            $cDel = $conn.CreateCommand(); $cDel.Transaction = $tx
            $cDel.CommandText = "DELETE FROM dbo.EmailTemplateBlocks WHERE TemplateId = @tid"
            $cDel.Parameters.AddWithValue('@tid', $tid) | Out-Null
            $cDel.ExecuteNonQuery() | Out-Null

            [int16]$order = 1
            foreach ($b in $tpl.Blocks) {
                $btId = $btMap[$b.Type]
                $cBlk = $conn.CreateCommand(); $cBlk.Transaction = $tx
                $cBlk.CommandText = @"
INSERT dbo.EmailTemplateBlocks (TemplateId, BlockTypeId, SortOrder, Text, ImageId, AltText, LinkUrl)
VALUES (@tid, @bt, @ord, @txt, @img, @alt, @url);
"@
                $cBlk.Parameters.AddWithValue('@tid', $tid) | Out-Null
                $cBlk.Parameters.AddWithValue('@bt', $btId) | Out-Null
                $cBlk.Parameters.AddWithValue('@ord', $order) | Out-Null
                $cBlk.Parameters.AddWithValue('@txt', $(if ($b.Text) { $b.Text } else { [DBNull]::Value })) | Out-Null
                $cBlk.Parameters.AddWithValue('@img', $(if ($b.Type -eq 'Header image') { $imgId } else { [DBNull]::Value })) | Out-Null
                $cBlk.Parameters.AddWithValue('@alt', $(if ($b.Alt) { $b.Alt } else { [DBNull]::Value })) | Out-Null
                $cBlk.Parameters.AddWithValue('@url', $(if ($b.Link) { $b.Link } else { [DBNull]::Value })) | Out-Null
                $cBlk.ExecuteNonQuery() | Out-Null
                $order++
                $totalBlocks++
            }
            $seededCount++
        }

        $tx.Commit()
        Write-Host "${tenantKey}: upgraded $seededCount templates with $totalBlocks rich blocks + 7 PNG header images"
    }
    catch {
        $tx.Rollback()
        throw
    }
    finally {
        $conn.Close()
    }
}
