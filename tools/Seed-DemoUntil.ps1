<#
  Revision task 6.7: adds Tenant B (COMP002, Lens & Light) sales and interactions from 2026-11-28
  up to -Until (default: today in StoreClock UTC+08:00), tagged CreatedBy = 'demo-seed'.
  Removes its own earlier CreatedBy = 'demo-seed' rows first in the same transaction so it is idempotent
  and safe to re-run before a demo. Uses only existing Active customers (never Paolo, Bianca, At risk, or Lost).
  Run from the "Aperture CRM" folder:
    powershell -ExecutionPolicy Bypass -File tools\Seed-DemoUntil.ps1 -Until 2026-12-11
#>
param(
    [string]$Until = ''
)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)

# Resolve StoreClock today (UTC+08:00) if -Until omitted
$tz = [TimeZoneInfo]::FindSystemTimeZoneById('Singapore Standard Time')
$storeToday = [TimeZoneInfo]::ConvertTimeFromUtc([DateTime]::UtcNow, $tz).Date
if (-not $Until) {
    $UntilDate = $storeToday
}
else {
    $UntilDate = [DateTime]::ParseExact($Until, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture).Date
}

$startDate = [DateTime]::ParseExact('2026-11-28', 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture).Date
$untilStr = $UntilDate.ToString('yyyy-MM-dd')

$sql = New-Object System.Collections.Generic.List[string]
$sql.Add('SET NOCOUNT ON;')
$sql.Add('SET XACT_ABORT ON;')
$sql.Add('SET QUOTED_IDENTIFIER ON;')
$sql.Add('BEGIN TRANSACTION;')
$sql.Add("DELETE FROM dbo.Feedback WHERE CreatedBy = 'demo-seed';")
$sql.Add("DELETE FROM dbo.Complaints WHERE CreatedBy = 'demo-seed';")
$sql.Add("DELETE FROM dbo.Inquiries WHERE CreatedBy = 'demo-seed';")
$sql.Add("DELETE FROM dbo.Purchases WHERE CreatedBy = 'demo-seed';")

if ($UntilDate -ge $startDate) {
    # Pick 20 already-Active customers (never CUST001/Paolo/Bianca, never At risk / Lost) so risk segments stay intact
    $sql.Add(@"
DECLARE @Pool TABLE (Seq int IDENTITY(1,1) PRIMARY KEY, CustomerId int NOT NULL);
INSERT @Pool (CustomerId)
SELECT TOP (20) r.CustomerId
FROM dbo.vw_CustomerRisk r
JOIN dbo.Customers c ON c.CustomerId = r.CustomerId
WHERE r.Segment = 'Active'
  AND c.IsActive = 1
  AND c.CustomerCode NOT IN ('CUST001', 'CUST002', 'CUST003')
ORDER BY r.CustomerId;

IF (SELECT COUNT(*) FROM @Pool) < 10
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50301, 'Not enough Active customers in Tenant B for demo-seed.', 1;
END;
"@)

    $items = @(
        @{ Code = 'LL-LEN-008'; Name = 'Canon RF 50mm f/1.8 STM';        Cat = 'Lenses';           Price = 11990.00 }
        @{ Code = 'LL-LEN-003'; Name = 'Sigma 30mm f/1.4 DC DN';         Cat = 'Lenses';           Price = 15990.00 }
        @{ Code = 'LL-ACC-001'; Name = 'SanDisk Extreme Pro 128GB SD';   Cat = 'Accessories';      Price =  2490.00 }
        @{ Code = 'LL-ACC-004'; Name = 'NiSi 67mm UV filter';            Cat = 'Accessories';      Price =  1890.00 }
        @{ Code = 'LL-ACC-005'; Name = 'Peak Design Slide strap';        Cat = 'Accessories';      Price =  3990.00 }
        @{ Code = 'LL-LGT-002'; Name = 'Godox V860III flash';            Cat = 'Lighting';         Price = 11990.00 }
        @{ Code = 'LL-BAG-002'; Name = 'Peak Design Everyday Sling 6L';  Cat = 'Bags and tripods'; Price =  6990.00 }
        @{ Code = 'LL-SVC-001'; Name = 'Sensor cleaning (mirrorless)';   Cat = 'Sensor cleaning';  Price =  1800.00 }
        @{ Code = 'LL-CAM-004'; Name = 'Sony A6700 body';                Cat = 'Cameras';          Price = 84990.00 }
        @{ Code = 'LL-LEN-005'; Name = 'Fujifilm XF 23mm f/2';           Cat = 'Lenses';           Price = 25990.00 }
    )
    $payments = @('Cash', 'Card', 'E-Wallet', 'Bank Transfer')
    $channels = @('Walk-in', 'Chat', 'Phone', 'Email')
    $staffNames = @('Ana Villareal', 'Jun Pascual')
    $inqTopics = @(
        @{ Cat = 'Lenses';          Code = 'LL-LEN-008'; Subject = 'Is the Canon RF 50mm f/1.8 STM in stock for December?' }
        @{ Cat = 'Lenses';          Code = 'LL-LEN-003'; Subject = 'Price check on Sigma 30mm f/1.4 DC DN' }
        @{ Cat = 'Cameras';         Code = 'LL-CAM-004'; Subject = 'Holiday bundle inquiry for Sony A6700 body' }
        @{ Cat = 'Accessories';     Code = 'LL-ACC-001'; Subject = 'Fast SD card recommendation for 4K shoots' }
        @{ Cat = 'Sensor cleaning'; Code = 'LL-SVC-001'; Subject = 'Same-day sensor cleaning availability' }
        @{ Cat = 'Lighting';        Code = 'LL-LGT-002'; Subject = 'Flash recommendation for indoor events' }
    )
    $cmpItems = @(
        @{ Type = 'Delay';          Priority = 'Medium'; Details = 'Lens calibration took longer than quoted during holiday rush.' }
        @{ Type = 'Staff service';  Priority = 'Low';    Details = 'Longer counter queue during weekend afternoon.' }
        @{ Type = 'Pricing';        Priority = 'Low';    Details = 'Clarified holiday bundle discount at checkout.' }
        @{ Type = 'Product defect'; Priority = 'Medium'; Details = 'Memory card reader exchanged on warranty.' }
    )
    $fbComments = @(
        @{ Rating = 5; Comment = 'Quick service even during the December rush.' }
        @{ Rating = 4; Comment = 'Helpful advice on lenses, short wait at checkout.' }
        @{ Rating = 5; Comment = 'Great staff and smooth sensor cleaning.' }
        @{ Rating = 4; Comment = 'Good selection of accessories in stock.' }
    )

    $dayIndex = 0
    for ($d = $startDate; $d -le $UntilDate; $d = $d.AddDays(1)) {
        $ds = $d.ToString('yyyy-MM-dd')
        $tag = $d.ToString('yyMMdd')
        $daysFromEnd = ($UntilDate - $d).Days

        # 2 receipts per day (3 on weekends / Dec 1+ every 3rd day for December lift)
        $rcptCount = if ($d.Month -eq 12 -and ($dayIndex % 3 -eq 0)) { 3 } else { 2 }
        for ($r = 1; $r -le $rcptCount; $r++) {
            $seq = (($dayIndex * 3 + $r) % 20) + 1
            $it = $items[($dayIndex * 2 + $r) % $items.Count]
            $pay = $payments[($dayIndex + $r) % $payments.Count]
            $staff = $staffNames[($dayIndex + $r) % $staffNames.Count]
            $hr = 10 + (($r * 2 + ($dayIndex % 3)) % 8)
            $min = 10 + (($dayIndex * 7 + $r * 13) % 45)
            $ts = "{0}T{1:D2}:{2:D2}:00" -f $ds, $hr, $min
            $rcptNo = "DS-$tag-$r"
            $pName = $it.Name.Replace("'", "''")
            $cName = $it.Cat.Replace("'", "''")
            $sql.Add(
                "INSERT dbo.Purchases (BranchId, CustomerId, ReceiptNo, ProductId, ItemName, CategoryId, Quantity, Amount, PaymentMethod, " +
                "PurchaseDate, IsVoided, VoidReason, VoidedAt, VoidedBy, CreatedAt, CreatedBy, CreatedByName) VALUES (" +
                "1, (SELECT CustomerId FROM @Pool WHERE Seq = $seq), '$rcptNo', " +
                "(SELECT ProductId FROM dbo.Products WHERE ProductCode = '$($it.Code)'), N'$pName', " +
                "(SELECT CategoryId FROM dbo.ProductCategories WHERE Name = N'$cName'), 1, $($it.Price.ToString('0.00', [Globalization.CultureInfo]::InvariantCulture)), '$pay', " +
                "'$ds', 0, NULL, NULL, NULL, '$ts', 'demo-seed', N'$staff');"
            )
            # Add a second accessory line on every other receipt for realistic basket size
            if (($dayIndex + $r) % 2 -eq 0 -and $it.Code -ne 'LL-ACC-001') {
                $sql.Add(
                    "INSERT dbo.Purchases (BranchId, CustomerId, ReceiptNo, ProductId, ItemName, CategoryId, Quantity, Amount, PaymentMethod, " +
                    "PurchaseDate, IsVoided, VoidReason, VoidedAt, VoidedBy, CreatedAt, CreatedBy, CreatedByName) VALUES (" +
                    "1, (SELECT CustomerId FROM @Pool WHERE Seq = $seq), '$rcptNo', " +
                    "(SELECT ProductId FROM dbo.Products WHERE ProductCode = 'LL-ACC-001'), N'SanDisk Extreme Pro 128GB SD', " +
                    "(SELECT CategoryId FROM dbo.ProductCategories WHERE Name = N'Accessories'), 1, 2490.00, '$pay', " +
                    "'$ds', 0, NULL, NULL, NULL, '$ts', 'demo-seed', N'$staff');"
                )
            }
        }

        # 1 inquiry per day
        $inqSeq = (($dayIndex * 5 + 3) % 20) + 1
        $topic = $inqTopics[$dayIndex % $inqTopics.Count]
        $ch = $channels[$dayIndex % $channels.Count]
        $st = if ($daysFromEnd -le 1) { 'Open' } elseif ($dayIndex % 2 -eq 0) { 'Converted' } else { 'Closed' }
        $staff = $staffNames[$dayIndex % $staffNames.Count]
        $inqTs = "{0}T11:{1:D2}:00" -f $ds, (15 + ($dayIndex % 40))
        $subj = $topic.Subject.Replace("'", "''")
        $tCat = $topic.Cat.Replace("'", "''")
        $sql.Add(
            "INSERT dbo.Inquiries (BranchId, CustomerId, CategoryId, ProductId, Subject, Channel, Status, CreatedAt, CreatedBy, CreatedByName, WaitlistStatus, WaitlistUpdatedAt) VALUES (" +
            "1, (SELECT CustomerId FROM @Pool WHERE Seq = $inqSeq), " +
            "(SELECT CategoryId FROM dbo.ProductCategories WHERE Name = N'$tCat'), " +
            "(SELECT ProductId FROM dbo.Products WHERE ProductCode = '$($topic.Code)'), N'$subj', '$ch', '$st', " +
            "'$inqTs', 'demo-seed', N'$staff', NULL, NULL);"
        )

        # 1 complaint every 4 days (resolved within 1-2 days, except if within last 2 days leave Open)
        if ($dayIndex % 4 -eq 1) {
            $cmpSeq = (($dayIndex * 7 + 2) % 20) + 1
            $cm = $cmpItems[($dayIndex / 4) % $cmpItems.Count]
            $staff = $staffNames[$dayIndex % $staffNames.Count]
            $cmpTs = "{0}T13:20:00" -f $ds
            $det = $cm.Details.Replace("'", "''")
            if ($daysFromEnd -ge 2) {
                $resDate = $d.AddDays(1).ToString('yyyy-MM-dd')
                $resTs = "${resDate}T15:10:00"
                $sql.Add(
                    "INSERT dbo.Complaints (BranchId, CustomerId, ComplaintTypeId, Priority, Details, Status, ResolutionNotes, ResolvedAt, ResolvedBy, ResolvedByName, CreatedAt, CreatedBy, CreatedByName) VALUES (" +
                    "1, (SELECT CustomerId FROM @Pool WHERE Seq = $cmpSeq), " +
                    "(SELECT ComplaintTypeId FROM dbo.ComplaintTypes WHERE Name = N'$($cm.Type)'), '$($cm.Priority)', N'$det', 'Resolved', " +
                    "N'Resolved promptly with follow-up.', '$resTs', 'demo-seed', N'Paolo Lim', '$cmpTs', 'demo-seed', N'$staff');"
                )
            }
            else {
                $sql.Add(
                    "INSERT dbo.Complaints (BranchId, CustomerId, ComplaintTypeId, Priority, Details, Status, ResolutionNotes, ResolvedAt, ResolvedBy, ResolvedByName, CreatedAt, CreatedBy, CreatedByName) VALUES (" +
                    "1, (SELECT CustomerId FROM @Pool WHERE Seq = $cmpSeq), " +
                    "(SELECT ComplaintTypeId FROM dbo.ComplaintTypes WHERE Name = N'$($cm.Type)'), '$($cm.Priority)', N'$det', 'Open', " +
                    "NULL, NULL, NULL, NULL, '$cmpTs', 'demo-seed', N'$staff');"
                )
            }
        }

        # 1 feedback every 2 days (ratings 4-5 so no Active customer drops below 2.5)
        if ($dayIndex % 2 -eq 0) {
            $fbSeq = (($dayIndex * 3 + 1) % 20) + 1
            $fb = $fbComments[($dayIndex / 2) % $fbComments.Count]
            $staff = $staffNames[$dayIndex % $staffNames.Count]
            $fbTs = "{0}T16:{1:D2}:00" -f $ds, (10 + ($dayIndex % 45))
            $com = $fb.Comment.Replace("'", "''")
            $sql.Add(
                "INSERT dbo.Feedback (BranchId, CustomerId, Rating, Comment, CreatedAt, CreatedBy, CreatedByName) VALUES (" +
                "1, (SELECT CustomerId FROM @Pool WHERE Seq = $fbSeq), $($fb.Rating), N'$com', '$fbTs', 'demo-seed', N'$staff');"
            )
        }

        $dayIndex++
    }
}

$sql.Add('COMMIT TRANSACTION;')
$sql.Add(@"
SELECT
    (SELECT COUNT(DISTINCT ReceiptNo) FROM dbo.Purchases WHERE CreatedBy = 'demo-seed') AS DemoReceipts,
    (SELECT COUNT(*) FROM dbo.Purchases WHERE CreatedBy = 'demo-seed') AS DemoPurchaseLines,
    (SELECT COUNT(*) FROM dbo.Inquiries WHERE CreatedBy = 'demo-seed') AS DemoInquiries,
    (SELECT COUNT(*) FROM dbo.Complaints WHERE CreatedBy = 'demo-seed') AS DemoComplaints,
    (SELECT COUNT(*) FROM dbo.Feedback WHERE CreatedBy = 'demo-seed') AS DemoFeedback;
"@)

$tmpSql = Join-Path ([IO.Path]::GetTempPath()) ("demo-seed-" + [Guid]::NewGuid().ToString('N') + '.sql')
try {
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [IO.File]::WriteAllText($tmpSql, ($sql -join "`r`n") + "`r`n", $utf8NoBom)
    & 'tools\Invoke-AppSql.ps1' -Database 'TenantB_Aperture' -Table -File $tmpSql
    if ($LASTEXITCODE -ne 0) { throw "Seed-DemoUntil failed (exit $LASTEXITCODE)" }
    Write-Host "Tenant B demo-seed applied through $untilStr." -ForegroundColor Green
}
finally {
    if (Test-Path $tmpSql) { Remove-Item $tmpSql -Force -ErrorAction SilentlyContinue }
}
