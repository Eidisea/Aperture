<#
  Revision task 6.7 (UI-03): extends Tenant B (COMP002, Lens & Light) sales and interactions
  across a rolling window ending on -Until (default: today in StoreClock UTC+08:00, spanning
  -Days days, default 30 — e.g. Nov 14 to Dec 13 for -Until 2026-12-13), so Home, Sales
  ("This month"), and dashboard trend charts stay populated without a single-day spike.
  Seeded rows sit alongside existing non-seeded rows in that window; non-seeded rows are never touched.

  Parameters:
    -Until <yyyy-MM-dd>  End date of the seeded window (default: today in StoreClock UTC+08:00).
    -Days  <int>         Number of calendar days ending on -Until (default: 30; must be >= 1).

  Idempotency marker:
    Every row inserted by this script carries a fixed ClientRowId GUID prefix:
      D3005EED-0001-4000-8000-000000000NNN  -> dbo.Receipts   (200 rows)
      D3005EED-0002-4000-8000-000000000NNN  -> dbo.Purchases  (300 lines linked to those 200 receipts)
      D3005EED-0003-4000-8000-000000000NNN  -> dbo.Inquiries  (200 rows)
      D3005EED-0004-4000-8000-000000000NNN  -> dbo.Complaints (200 rows)
      D3005EED-0005-4000-8000-000000000NNN  -> dbo.Feedback   (200 rows)
    Matched via: ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE 'D3005EED-%'.
    Earlier marker rows (and any child status/notification/message rows pointing to them) are
    deleted first inside the same XACT_ABORT transaction; non-seeded rows are never touched.

  Distribution, attribution & risk safety:
    - Daily counts follow realistic trading volume: fewer on weekdays, more on Saturdays/Sundays,
      at least 1 receipt every day in the window (when -Days <= 200), none after -Until, and
      multiple receipts on -Until.
    - CreatedBy / ResolvedBy use real active Tenant B staff & manager user IDs looked up from MasterCrm.
    - Uses only already-Active customers (never CUST001-CUST003, Paolo, Bianca, New, At risk, or Lost),
      ordered by LastSaleAt ASC so seeded dates stay in chronological order per customer.
    - Spreads categories across two disjoint passes so no short category-cycle distortion occurs,
      resolves all complaints older than 7 days (leaving at most 8 recent Open/In Progress complaints,
      with ResolvedAt strictly after CreatedAt), and weights ratings to 4-5 (with occasional 3) so
      dbo.vw_CustomerRisk segment counts remain unchanged.

  Run from the "Aperture CRM" folder:
    powershell -ExecutionPolicy Bypass -File tools\Seed-DemoUntil.ps1
    powershell -ExecutionPolicy Bypass -File tools\Seed-DemoUntil.ps1 -Until 2026-12-13
    powershell -ExecutionPolicy Bypass -File tools\Seed-DemoUntil.ps1 -Until 2026-12-13 -Days 30
#>
param(
    [string]$Until = '',
    [int]$Days = 30
)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)

if ($Days -lt 1) {
    throw "-Days must be at least 1 (got $Days)."
}

# Resolve StoreClock today (UTC+08:00) if -Until omitted
$tz = [TimeZoneInfo]::FindSystemTimeZoneById('Singapore Standard Time')
$storeToday = [TimeZoneInfo]::ConvertTimeFromUtc([DateTime]::UtcNow, $tz).Date
if (-not $Until) {
    $UntilDate = $storeToday
}
else {
    $UntilDate = [DateTime]::ParseExact($Until, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture).Date
}
$StartDate = $UntilDate.AddDays(-($Days - 1))
$startStr = $StartDate.ToString('yyyy-MM-dd')
$untilStr = $UntilDate.ToString('yyyy-MM-dd')

# Build a realistic 200-row date schedule across $StartDate..$UntilDate:
# fewer rows on weekdays, more on Saturdays/Sundays, >= 1 per day when $Days <= 200,
# never exceeding 15/day when $Days >= 20, and zero dates after $UntilDate.
$totalRows = 200
$dayEntries = New-Object System.Collections.Generic.List[psobject]
for ($i = 0; $i -lt $Days; $i++) {
    $d = $StartDate.AddDays($i)
    $w = switch ($d.DayOfWeek) {
        ([DayOfWeek]::Monday)    { 4.2 }
        ([DayOfWeek]::Tuesday)   { 4.8 }
        ([DayOfWeek]::Wednesday) { 5.2 }
        ([DayOfWeek]::Thursday)  { 5.0 }
        ([DayOfWeek]::Friday)    { 6.2 }
        ([DayOfWeek]::Saturday)  { 10.6 }
        ([DayOfWeek]::Sunday)    { 9.6 }
    }
    # Subtle deterministic variation (+/- ~0.35) so adjacent weekdays/weekends don't look flat
    $jitter = (($i * 7 + $d.Day) % 3 - 1) * 0.35
    $dayEntries.Add([pscustomobject]@{
        Index  = $i
        Date   = $d
        Weight = [Math]::Max(1.0, $w + $jitter)
        Count  = 0
        Rem    = 0.0
    })
}

$weightSum = 0.0
foreach ($e in $dayEntries) { $weightSum += $e.Weight }
if ($Days -le $totalRows) {
    # Guarantee every day gets at least 1 row, then apportion the remaining rows by weight (Hamilton method)
    $remaining = $totalRows - $Days
    $assigned = 0
    foreach ($e in $dayEntries) {
        $exact = ($e.Weight / $weightSum) * $remaining
        $add = [int][Math]::Floor($exact)
        $e.Count = 1 + $add
        $e.Rem = $exact - $add
        $assigned += $add
    }
    $leftover = $remaining - $assigned
    $byRem = $dayEntries | Sort-Object -Property @{ Expression = { $_.Rem }; Descending = $true }, @{ Expression = { $_.Index }; Ascending = $true }
    for ($k = 0; $k -lt $leftover; $k++) {
        $byRem[$k].Count += 1
    }
}
else {
    # If -Days > 200, apportion 200 rows across the window ensuring -Until gets at least 1
    $assigned = 0
    foreach ($e in $dayEntries) {
        $exact = ($e.Weight / $weightSum) * $totalRows
        $add = [int][Math]::Floor($exact)
        $e.Count = $add
        $e.Rem = $exact - $add
        $assigned += $add
    }
    $leftover = $totalRows - $assigned
    $byRem = $dayEntries | Sort-Object -Property @{ Expression = { $_.Rem }; Descending = $true }, @{ Expression = { $_.Index }; Descending = $true }
    for ($k = 0; $k -lt $leftover; $k++) {
        $byRem[$k].Count += 1
    }
    if ($dayEntries[$Days - 1].Count -eq 0) {
        $donor = $dayEntries | Where-Object { $_.Count -gt 1 } | Select-Object -First 1
        if ($donor) {
            $donor.Count -= 1
            $dayEntries[$Days - 1].Count += 1
        }
    }
}

$dayRowsSql = New-Object System.Collections.Generic.List[string]
$seqNo = 0
foreach ($e in $dayEntries) {
    $ds = $e.Date.ToString('yyyy-MM-dd')
    for ($c = 1; $c -le $e.Count; $c++) {
        $seqNo++
        $dayRowsSql.Add("($seqNo, '$ds', $c)")
    }
}
if ($seqNo -ne $totalRows) {
    throw "Internal schedule error: expected $totalRows rows, built $seqNo."
}
$dayDatesValuesSql = ($dayRowsSql -join ",`r`n        ")

# Look up active Tenant B (COMP002) Staff & Manager user IDs through Invoke-AppSql.ps1
$userQuery = @"
SET NOCOUNT ON;
SELECT u.Id + '|' + ISNULL(r.Name, '') + '|' + u.UserName
FROM dbo.AspNetUsers u
JOIN dbo.Companies c ON c.CompanyId = u.CompanyId
LEFT JOIN dbo.AspNetUserRoles ur ON ur.UserId = u.Id
LEFT JOIN dbo.AspNetRoles r ON r.Id = ur.RoleId
WHERE c.CompanyCode = 'COMP002'
  AND u.IsActive = 1
  AND r.Name IN ('Staff', 'Manager')
ORDER BY r.Name, u.UserName;
"@
$userRows = & 'tools\Invoke-AppSql.ps1' -Database 'MasterCrm' -Query $userQuery
if ($LASTEXITCODE -ne 0) { throw "Failed to look up Tenant B users from MasterCrm (exit $LASTEXITCODE)." }

$staffIds = New-Object System.Collections.Generic.List[string]
$managerIds = New-Object System.Collections.Generic.List[string]
$allCrewIds = New-Object System.Collections.Generic.List[string]
foreach ($line in $userRows) {
    $trimmed = "$line".Trim()
    if (-not $trimmed) { continue }
    $parts = $trimmed -split '\|'
    if ($parts.Count -lt 2) { continue }
    $uid = $parts[0].Trim()
    $role = $parts[1].Trim()
    if ($uid -notmatch '^[0-9a-fA-F-]{36}$') { continue }
    if (-not $allCrewIds.Contains($uid)) { $allCrewIds.Add($uid) }
    if ($role -eq 'Staff' -and -not $staffIds.Contains($uid)) { $staffIds.Add($uid) }
    if ($role -eq 'Manager' -and -not $managerIds.Contains($uid)) { $managerIds.Add($uid) }
}
if ($allCrewIds.Count -eq 0) {
    throw "No active Staff or Manager users found for COMP002 in MasterCrm."
}
if ($staffIds.Count -eq 0) {
    foreach ($uid in $allCrewIds) { $staffIds.Add($uid) }
}
if ($managerIds.Count -eq 0) {
    foreach ($uid in $allCrewIds) { $managerIds.Add($uid) }
}

function Format-SqlValues([System.Collections.Generic.List[string]]$ids) {
    $vals = for ($i = 0; $i -lt $ids.Count; $i++) { "($($i + 1), N'$($ids[$i])')" }
    return ($vals -join ", ")
}

$crewValuesSql = Format-SqlValues $allCrewIds
$staffValuesSql = Format-SqlValues $staffIds
# Match existing Tenant B Complaints.ResolvedBy mix: Manager + Staff
$resolverIds = New-Object System.Collections.Generic.List[string]
foreach ($uid in $managerIds) { $resolverIds.Add($uid) }
foreach ($uid in $staffIds) { if (-not $resolverIds.Contains($uid)) { $resolverIds.Add($uid) } }
$resolverValuesSql = Format-SqlValues $resolverIds

$sqlText = @"
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

BEGIN TRANSACTION;

DECLARE @StartDate date = '$startStr';
DECLARE @UntilDate date = '$untilStr';
DECLARE @StoreToday date = CAST(DATEADD(HOUR, 8, SYSUTCDATETIME()) AS date);
DECLARE @MarkerLike varchar(16) = 'D3005EED-%';

-- 1. Remove any child rows pointing to earlier demo-seed inquiries/complaints, then remove earlier demo-seed rows only
DELETE FROM dbo.Notifications
WHERE InquiryId IN (SELECT InquiryId FROM dbo.Inquiries WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike)
   OR ComplaintId IN (SELECT ComplaintId FROM dbo.Complaints WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike);

DELETE FROM dbo.StaffMessages
WHERE InquiryId IN (SELECT InquiryId FROM dbo.Inquiries WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike)
   OR ComplaintId IN (SELECT ComplaintId FROM dbo.Complaints WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike);

DELETE FROM dbo.InquiryStatusChanges
WHERE InquiryId IN (SELECT InquiryId FROM dbo.Inquiries WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike);

DELETE FROM dbo.ComplaintStatusChanges
WHERE ComplaintId IN (SELECT ComplaintId FROM dbo.Complaints WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike);

DELETE FROM dbo.Feedback   WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike;
DELETE FROM dbo.Complaints WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike;
DELETE FROM dbo.Inquiries  WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike;
DELETE FROM dbo.Purchases  WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike;
DELETE FROM dbo.Receipts   WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike;

-- 2. Load Active customer pool (never CUST001-CUST003, Paolo, Bianca, New, At risk, or Lost).
--    Order by Personal cycle first, then LastSaleAt ASC so each customer's seeded purchases stay
--    chronologically at or after their real last purchase and risk segments remain unchanged.
DECLARE @Pool TABLE (Seq int IDENTITY(1,1) PRIMARY KEY, CustomerId int NOT NULL);
INSERT INTO @Pool (CustomerId)
SELECT TOP (100) r.CustomerId
FROM dbo.vw_CustomerRisk r
JOIN dbo.Customers c ON c.CustomerId = r.CustomerId
WHERE r.Segment = N'Active'
  AND c.IsActive = 1
  AND c.CustomerCode NOT IN (N'CUST001', N'CUST002', N'CUST003')
  AND c.CustomerName NOT LIKE N'%Paolo%'
  AND c.CustomerName NOT LIKE N'%Bianca%'
ORDER BY CASE WHEN r.CycleSource = N'Personal' THEN 0 ELSE 1 END, r.LastSaleAt ASC, r.CustomerId ASC;

DECLARE @PoolCount int = (SELECT COUNT(*) FROM @Pool);
IF @PoolCount < 10
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50301, 'Not enough Active customers in Tenant B for demo-seed.', 1;
END;

DECLARE @Branches TABLE (Seq int IDENTITY(1,1) PRIMARY KEY, BranchId int NOT NULL);
INSERT INTO @Branches (BranchId)
SELECT BranchId FROM dbo.Branches WHERE IsActive = 1 ORDER BY BranchId;
DECLARE @BranchCount int = (SELECT COUNT(*) FROM @Branches);
IF @BranchCount < 1
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50302, 'No active branches found in Tenant B for demo-seed.', 1;
END;

DECLARE @Crew TABLE (Seq int PRIMARY KEY, UserId nvarchar(450) NOT NULL);
INSERT INTO @Crew (Seq, UserId) VALUES $crewValuesSql;
DECLARE @CrewCount int = (SELECT COUNT(*) FROM @Crew);

DECLARE @Staff TABLE (Seq int PRIMARY KEY, UserId nvarchar(450) NOT NULL);
INSERT INTO @Staff (Seq, UserId) VALUES $staffValuesSql;
DECLARE @StaffCount int = (SELECT COUNT(*) FROM @Staff);

DECLARE @Resolvers TABLE (Seq int PRIMARY KEY, UserId nvarchar(450) NOT NULL);
INSERT INTO @Resolvers (Seq, UserId) VALUES $resolverValuesSql;
DECLARE @ResolverCount int = (SELECT COUNT(*) FROM @Resolvers);

-- Pre-computed 200-row weekday/weekend date schedule across @StartDate..@UntilDate
DECLARE @Schedule TABLE (
    n int PRIMARY KEY,
    SeedDate date NOT NULL,
    DaySeq int NOT NULL
);
INSERT INTO @Schedule (n, SeedDate, DaySeq) VALUES
        $dayDatesValuesSql;

-- Two disjoint category groups across Pass 1 (n=1..100) and Pass 2 (n=101..200)
-- so no customer buys the same category on two different seeded dates (preserves categoryCycle).
DECLARE @Catalog TABLE (
    PassGroup tinyint NOT NULL,
    Slot tinyint NOT NULL,
    ProductCode nvarchar(40) NOT NULL,
    ItemName nvarchar(200) NOT NULL,
    CategoryName nvarchar(100) NOT NULL,
    UnitPrice decimal(12,2) NOT NULL,
    PRIMARY KEY (PassGroup, Slot)
);
INSERT INTO @Catalog (PassGroup, Slot, ProductCode, ItemName, CategoryName, UnitPrice) VALUES
    -- Pass 1: Cameras, Lenses, Lighting
    (1, 0, N'LL-LEN-008', N'Canon RF 50mm f/1.8 STM',       N'Lenses',           11990.00),
    (1, 1, N'LL-LEN-003', N'Sigma 30mm f/1.4 DC DN',        N'Lenses',           15990.00),
    (1, 2, N'LL-LGT-002', N'Godox V860III flash',           N'Lighting',         11990.00),
    (1, 3, N'LL-LEN-005', N'Fujifilm XF 23mm f/2',          N'Lenses',           25990.00),
    (1, 4, N'LL-CAM-004', N'Sony A6700 body',               N'Cameras',          84990.00),
    (1, 5, N'LL-LGT-004', N'Neewer RGB LED panel',          N'Lighting',          4990.00),
    -- Pass 2: Accessories, Bags and tripods, Sensor cleaning
    (2, 0, N'LL-ACC-001', N'SanDisk Extreme Pro 128GB SD',  N'Accessories',       2490.00),
    (2, 1, N'LL-ACC-004', N'NiSi 67mm UV filter',           N'Accessories',       1890.00),
    (2, 2, N'LL-BAG-002', N'Peak Design Everyday Sling 6L', N'Bags and tripods',  6990.00),
    (2, 3, N'LL-SVC-001', N'Sensor cleaning (mirrorless)',  N'Sensor cleaning',   1800.00),
    (2, 4, N'LL-ACC-005', N'Peak Design Slide strap',       N'Accessories',       3990.00),
    (2, 5, N'LL-BAG-004', N'Ulanzi travel tripod',          N'Bags and tripods',  4490.00);

-- 3. Seed 200 Receipts spread across @StartDate..@UntilDate
INSERT INTO dbo.Receipts (BranchId, CustomerId, ReceiptNo, PurchaseDate, PaymentMethod, CreatedAt, CreatedBy, ClientRowId, SyncedAt)
SELECT
    b.BranchId,
    p.CustomerId,
    CONCAT(N'DS-', FORMAT(s.SeedDate, 'yyMMdd'), N'-', RIGHT('000' + CAST(s.n AS varchar(3)), 3)),
    s.SeedDate,
    CASE (s.n % 20)
        WHEN 0 THEN N'Bank Transfer'
        WHEN 1 THEN N'Bank Transfer'
        WHEN 2 THEN N'E-Wallet'
        WHEN 3 THEN N'E-Wallet'
        WHEN 4 THEN N'E-Wallet'
        WHEN 5 THEN N'E-Wallet'
        WHEN 6 THEN N'E-Wallet'
        WHEN 7 THEN N'Card'
        WHEN 8 THEN N'Card'
        WHEN 9 THEN N'Card'
        WHEN 10 THEN N'Card'
        WHEN 11 THEN N'Card'
        WHEN 12 THEN N'Card'
        ELSE N'Cash'
    END,
    DATEADD(MINUTE, (s.DaySeq * 13 + s.n * 5) % 55, DATEADD(HOUR, 10 + ((s.DaySeq - 1) % 8), CAST(s.SeedDate AS datetime2(0)))),
    cr.UserId,
    CAST('D3005EED-0001-4000-8000-' + RIGHT('000000000000' + CAST(s.n AS varchar(12)), 12) AS uniqueidentifier),
    NULL
FROM @Schedule s
JOIN @Branches b ON b.Seq = ((s.n - 1) % @BranchCount) + 1
JOIN @Pool p ON p.Seq = ((s.n - 1) % @PoolCount) + 1
JOIN @Crew cr ON cr.Seq = ((s.n - 1) % @CrewCount) + 1;

DECLARE @SeededReceipts TABLE (
    n int PRIMARY KEY,
    ReceiptId int NOT NULL,
    CustomerId int NOT NULL,
    BranchId int NOT NULL,
    PurchaseDate date NOT NULL,
    CreatedAt datetime2 NOT NULL
);
INSERT INTO @SeededReceipts (n, ReceiptId, CustomerId, BranchId, PurchaseDate, CreatedAt)
SELECT
    s.n, r.ReceiptId, r.CustomerId, r.BranchId, r.PurchaseDate, r.CreatedAt
FROM @Schedule s
JOIN dbo.Receipts r
  ON r.ClientRowId = CAST('D3005EED-0001-4000-8000-' + RIGHT('000000000000' + CAST(s.n AS varchar(12)), 12) AS uniqueidentifier);

-- 4. Seed 300 Purchase lines (200 primary + 100 secondary lines on even receipts, linked to the 200 Receipts)
INSERT INTO dbo.Purchases (
    ReceiptId, ProductId, ItemName, CategoryId, Quantity, Amount,
    IsVoided, VoidReason, VoidedAt, VoidedBy, VoidNote, SerialNo,
    CreatedAt, ClientRowId, SyncedAt
)
SELECT
    sr.ReceiptId,
    pr.ProductId,
    cat.ItemName,
    pc.CategoryId,
    1,
    cat.UnitPrice,
    0, NULL, NULL, NULL, NULL, NULL,
    sr.CreatedAt,
    CAST('D3005EED-0002-4000-8000-' + RIGHT('000000000000' + CAST(sr.n AS varchar(12)), 12) AS uniqueidentifier),
    NULL
FROM @SeededReceipts sr
JOIN @Catalog cat
  ON cat.PassGroup = CASE WHEN sr.n <= 100 THEN 1 ELSE 2 END
 AND cat.Slot = ((sr.n - 1) % 6)
JOIN dbo.Products pr ON pr.ProductCode = cat.ProductCode
JOIN dbo.ProductCategories pc ON pc.Name = cat.CategoryName;

INSERT INTO dbo.Purchases (
    ReceiptId, ProductId, ItemName, CategoryId, Quantity, Amount,
    IsVoided, VoidReason, VoidedAt, VoidedBy, VoidNote, SerialNo,
    CreatedAt, ClientRowId, SyncedAt
)
SELECT
    sr.ReceiptId,
    pr.ProductId,
    cat.ItemName,
    pc.CategoryId,
    1,
    cat.UnitPrice,
    0, NULL, NULL, NULL, NULL, NULL,
    sr.CreatedAt,
    CAST('D3005EED-0002-4000-8000-' + RIGHT('000000000000' + CAST(200 + (sr.n / 2) AS varchar(12)), 12) AS uniqueidentifier),
    NULL
FROM @SeededReceipts sr
JOIN @Catalog cat
  ON cat.PassGroup = CASE WHEN sr.n <= 100 THEN 1 ELSE 2 END
 AND cat.Slot = ((sr.n + 2) % 6)
JOIN dbo.Products pr ON pr.ProductCode = cat.ProductCode
JOIN dbo.ProductCategories pc ON pc.Name = cat.CategoryName
WHERE sr.n % 2 = 0;

-- 5. Seed 200 Inquiries spread across the same window (Converted links to seeded Receipts)
DECLARE @InqTopics TABLE (
    Slot tinyint PRIMARY KEY,
    ProductCode nvarchar(40) NOT NULL,
    CategoryName nvarchar(100) NOT NULL,
    Subject nvarchar(300) NOT NULL
);
INSERT INTO @InqTopics (Slot, ProductCode, CategoryName, Subject) VALUES
    (0, N'LL-LEN-008', N'Lenses',           N'Is the Canon RF 50mm f/1.8 STM in stock this week?'),
    (1, N'LL-LEN-003', N'Lenses',           N'Price check on Sigma 30mm f/1.4 DC DN'),
    (2, N'LL-CAM-004', N'Cameras',          N'Holiday bundle inquiry for Sony A6700 body'),
    (3, N'LL-ACC-001', N'Accessories',      N'Fast SD card recommendation for 4K video shoots'),
    (4, N'LL-SVC-001', N'Sensor cleaning',  N'Same-day sensor cleaning turnaround and fee'),
    (5, N'LL-LGT-002', N'Lighting',         N'Flash recommendation for indoor portrait events'),
    (6, N'LL-BAG-002', N'Bags and tripods', N'Compact sling bag fit check for mirrorless kit'),
    (7, N'LL-LEN-005', N'Lenses',           N'Availability and warranty for Fujifilm XF 23mm f/2');

INSERT INTO dbo.Inquiries (
    BranchId, CustomerId, CategoryId, ProductId, Subject, Channel, Status,
    CreatedAt, CreatedBy, WaitlistStatus, WaitlistUpdatedAt,
    ClientRowId, SyncedAt, ConvertedReceiptId
)
SELECT
    b.BranchId,
    p.CustomerId,
    pc.CategoryId,
    pr.ProductId,
    tp.Subject,
    CASE (s.n % 20)
        WHEN 0 THEN N'Email'
        WHEN 1 THEN N'Email'
        WHEN 2 THEN N'Email'
        WHEN 3 THEN N'Phone'
        WHEN 4 THEN N'Phone'
        WHEN 5 THEN N'Phone'
        WHEN 6 THEN N'Phone'
        WHEN 7 THEN N'Walk-in'
        WHEN 8 THEN N'Walk-in'
        WHEN 9 THEN N'Walk-in'
        WHEN 10 THEN N'Walk-in'
        WHEN 11 THEN N'Walk-in'
        WHEN 12 THEN N'Walk-in'
        ELSE N'Chat'
    END,
    st.StatusVal,
    ts.InqCreatedAt,
    cr.UserId,
    CASE WHEN st.StatusVal = N'Waiting for Stock' THEN N'Waiting' ELSE NULL END,
    CASE WHEN st.StatusVal = N'Waiting for Stock' THEN ts.InqCreatedAt ELSE NULL END,
    CAST('D3005EED-0003-4000-8000-' + RIGHT('000000000000' + CAST(s.n AS varchar(12)), 12) AS uniqueidentifier),
    NULL,
    CASE WHEN st.StatusVal = N'Converted' THEN sr.ReceiptId ELSE NULL END
FROM @Schedule s
CROSS APPLY (
    SELECT DATEADD(MINUTE, (s.n * 11) % 50, DATEADD(HOUR, 9 + ((s.DaySeq) % 8), CAST(s.SeedDate AS datetime2(0)))) AS InqCreatedAt
) ts
CROSS APPLY (
    SELECT CASE
        WHEN (s.n % 20) = 0 THEN N'Waiting for Stock'               -- 5% (10 rows)
        WHEN (s.n % 20) IN (1, 2, 3) THEN N'Open'                   -- 15% (30 rows)
        WHEN (s.n % 20) IN (4, 5, 6, 7, 8, 9, 10) THEN N'Converted' -- 35% (70 rows)
        ELSE N'Closed'                                              -- 45% (90 rows)
    END AS StatusVal
) st
JOIN @Branches b ON b.Seq = ((s.n - 1) % @BranchCount) + 1
JOIN @Pool p ON p.Seq = ((s.n - 1) % @PoolCount) + 1
JOIN @Crew cr ON cr.Seq = ((s.n - 1) % @CrewCount) + 1
JOIN @InqTopics tp ON tp.Slot = ((s.n - 1) % 8)
JOIN dbo.Products pr ON pr.ProductCode = tp.ProductCode
JOIN dbo.ProductCategories pc ON pc.Name = tp.CategoryName
LEFT JOIN @SeededReceipts sr ON sr.n = s.n;

-- 6. Seed 200 Complaints spread across the same window.
--    Complaints older than 7 days are always Resolved with ResolvedAt > CreatedAt.
--    At most 8 recent complaints (n = 193..200, within 3 days of both @UntilDate and @StoreToday)
--    remain Open / In Progress so Home's open-complaint tile stays realistic and vw_CustomerRisk is unchanged.
DECLARE @CmpTypes TABLE (Seq int IDENTITY(1,1) PRIMARY KEY, ComplaintTypeId int NOT NULL, Name nvarchar(100) NOT NULL);
INSERT INTO @CmpTypes (ComplaintTypeId, Name)
SELECT ComplaintTypeId, Name FROM dbo.ComplaintTypes WHERE IsActive = 1 ORDER BY ComplaintTypeId;
DECLARE @CmpTypeCount int = (SELECT COUNT(*) FROM @CmpTypes);
IF @CmpTypeCount < 1
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50303, 'No active complaint types found in Tenant B for demo-seed.', 1;
END;

INSERT INTO dbo.Complaints (
    BranchId, CustomerId, ComplaintTypeId, Priority, Details, Status,
    ResolutionNotes, CreatedAt, ResolvedAt, CreatedBy, ResolvedBy,
    ClientRowId, SyncedAt, ReceiptId
)
SELECT
    b.BranchId,
    p.CustomerId,
    ct.ComplaintTypeId,
    CASE (s.n % 20)
        WHEN 0 THEN N'High'
        WHEN 1 THEN N'High'
        WHEN 2 THEN N'High'
        WHEN 3 THEN N'Low'
        WHEN 4 THEN N'Low'
        WHEN 5 THEN N'Low'
        WHEN 6 THEN N'Low'
        WHEN 7 THEN N'Low'
        WHEN 8 THEN N'Low'
        WHEN 9 THEN N'Low'
        WHEN 10 THEN N'Low'
        ELSE N'Medium'
    END,
    CASE ct.Name
        WHEN N'Delay'          THEN N'Service turnaround took longer than quoted during peak store hours.'
        WHEN N'Product defect' THEN N'Accessory item showed an intermittent fault and was checked under warranty.'
        WHEN N'Staff service'  THEN N'Longer counter queue during busy afternoon shift.'
        WHEN N'Pricing'        THEN N'Customer requested clarification on bundle discount applied at checkout.'
        WHEN N'Repair quality' THEN N'Follow-up calibration check requested after initial lens service.'
        ELSE N'Customer reported an issue for store follow-up.'
    END,
    st.StatusVal,
    CASE WHEN st.StatusVal = N'Resolved' THEN N'Resolved promptly with customer confirmation.' ELSE NULL END,
    ts.CmpCreatedAt,
    CASE WHEN st.StatusVal = N'Resolved' THEN
        CASE
            WHEN s.SeedDate < @UntilDate THEN DATEADD(HOUR, 18 + (s.n % 12), ts.CmpCreatedAt)
            ELSE DATEADD(MINUTE, 60 + (s.n % 90), ts.CmpCreatedAt)
        END
    ELSE NULL END,
    sf.UserId,
    CASE WHEN st.StatusVal = N'Resolved' THEN rv.UserId ELSE NULL END,
    CAST('D3005EED-0004-4000-8000-' + RIGHT('000000000000' + CAST(s.n AS varchar(12)), 12) AS uniqueidentifier),
    NULL,
    CASE WHEN (s.n % 5) IN (0, 2) THEN sr.ReceiptId ELSE NULL END
FROM @Schedule s
CROSS APPLY (
    SELECT DATEADD(MINUTE, (s.n * 7) % 50, DATEADD(HOUR, 10 + ((s.DaySeq + 1) % 7), CAST(s.SeedDate AS datetime2(0)))) AS CmpCreatedAt
) ts
CROSS APPLY (
    SELECT CASE
        WHEN s.n > 192
         AND DATEDIFF(day, s.SeedDate, @UntilDate) <= 3
         AND DATEDIFF(day, s.SeedDate, @StoreToday) <= 3
        THEN CASE WHEN s.n % 3 = 0 THEN N'In Progress' ELSE N'Open' END
        ELSE N'Resolved'
    END AS StatusVal
) st
JOIN @Branches b ON b.Seq = ((s.n - 1) % @BranchCount) + 1
JOIN @Pool p ON p.Seq = ((s.n - 1) % @PoolCount) + 1
JOIN @Staff sf ON sf.Seq = ((s.n - 1) % @StaffCount) + 1
JOIN @Resolvers rv ON rv.Seq = ((s.n - 1) % @ResolverCount) + 1
JOIN @CmpTypes ct ON ct.Seq = (
    CASE
        WHEN @CmpTypeCount >= 5 THEN
            CASE (s.n % 20)
                WHEN 0 THEN 5 WHEN 1 THEN 5
                WHEN 2 THEN 4 WHEN 3 THEN 4 WHEN 4 THEN 4
                WHEN 5 THEN 3 WHEN 6 THEN 3 WHEN 7 THEN 3 WHEN 8 THEN 3
                WHEN 9 THEN 2 WHEN 10 THEN 2 WHEN 11 THEN 2 WHEN 12 THEN 2
                ELSE 1
            END
        ELSE ((s.n - 1) % @CmpTypeCount) + 1
    END
)
LEFT JOIN @SeededReceipts sr ON sr.n = s.n;

-- 7. Seed 200 Feedback rows spread across the same window (55% 5-star, 35% 4-star, 10% 3-star)
DECLARE @FbTemplates TABLE (Slot tinyint PRIMARY KEY, Rating tinyint NOT NULL, Comment nvarchar(1000) NOT NULL);
INSERT INTO @FbTemplates (Slot, Rating, Comment) VALUES
    (0, 5, N'Quick counter service and helpful lens advice even during peak hours.'),
    (1, 5, N'Smooth sensor cleaning turnaround and careful handling of my camera body.'),
    (2, 5, N'Knowledgeable staff who helped compare lenses side by side.'),
    (3, 5, N'Fast checkout and clear explanation of warranty coverage.'),
    (4, 5, N'Great stock of filters, batteries, and bags ready for pickup.'),
    (5, 4, N'Helpful staff and clean showroom; short wait at the counter.'),
    (6, 4, N'Good recommendation on accessories for my travel kit.'),
    (7, 4, N'Friendly follow-up on my inquiry and smooth pickup.'),
    (8, 4, N'Clear pricing and solid gear selection in store.'),
    (9, 3, N'Queue was a bit slow during the afternoon rush, but staff stayed polite.');

INSERT INTO dbo.Feedback (BranchId, CustomerId, Rating, Comment, CreatedAt, CreatedBy, ClientRowId, SyncedAt)
SELECT
    b.BranchId,
    p.CustomerId,
    ft.Rating,
    ft.Comment,
    DATEADD(MINUTE, (s.n * 17) % 55, DATEADD(HOUR, 11 + (s.DaySeq % 8), CAST(s.SeedDate AS datetime2(0)))),
    sf.UserId,
    CAST('D3005EED-0005-4000-8000-' + RIGHT('000000000000' + CAST(s.n AS varchar(12)), 12) AS uniqueidentifier),
    NULL
FROM @Schedule s
JOIN @Branches b ON b.Seq = ((s.n - 1) % @BranchCount) + 1
JOIN @Pool p ON p.Seq = ((s.n - 1) % @PoolCount) + 1
JOIN @Staff sf ON sf.Seq = ((s.n - 1) % @StaffCount) + 1
JOIN @FbTemplates ft ON ft.Slot = (
    CASE (s.n % 20)
        WHEN 0 THEN 9 WHEN 1 THEN 9                         -- 10% rating 3
        WHEN 2 THEN 5 WHEN 3 THEN 6 WHEN 4 THEN 7 WHEN 5 THEN 8
        WHEN 6 THEN 5 WHEN 7 THEN 6 WHEN 8 THEN 7           -- 35% rating 4
        ELSE (s.n % 5)                                      -- 55% rating 5
    END
);

COMMIT TRANSACTION;

SELECT
    @StartDate AS SeedStartDate,
    @UntilDate AS SeedUntilDate,
    (SELECT COUNT(DISTINCT PurchaseDate) FROM dbo.Receipts WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike) AS SeededDates,
    (SELECT COUNT(*) FROM dbo.Receipts   WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike) AS DemoReceipts,
    (SELECT COUNT(*) FROM dbo.Purchases  WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike) AS DemoPurchaseLines,
    (SELECT COUNT(*) FROM dbo.Inquiries  WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike) AS DemoInquiries,
    (SELECT COUNT(*) FROM dbo.Complaints WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike) AS DemoComplaints,
    (SELECT COUNT(*) FROM dbo.Feedback   WHERE ClientRowId IS NOT NULL AND CONVERT(varchar(36), ClientRowId) LIKE @MarkerLike) AS DemoFeedback;
"@

$tmpSql = Join-Path ([IO.Path]::GetTempPath()) ("demo-seed-" + [Guid]::NewGuid().ToString('N') + '.sql')
try {
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [IO.File]::WriteAllText($tmpSql, $sqlText + "`r`n", $utf8NoBom)
    & 'tools\Invoke-AppSql.ps1' -Database 'TenantB_Aperture' -Table -File $tmpSql
    if ($LASTEXITCODE -ne 0) { throw "Seed-DemoUntil failed (exit $LASTEXITCODE)" }
    Write-Host "Tenant B demo-seed applied for $startStr..$untilStr ($Days days, marker ClientRowId LIKE 'D3005EED-%')." -ForegroundColor Green
}
finally {
    if (Test-Path $tmpSql) { Remove-Item $tmpSql -Force -ErrorAction SilentlyContinue }
}
