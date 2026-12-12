<#
  Syncs authoritative MasterCrm.AspNetUsers rows into each tenant database's dbo.Users table (D2).
  Idempotent: updates Username, FullName, Role, BranchId, IsActive for existing rows and inserts any
  company users who have not yet authored records. Never prints passwords or customer PII.
    powershell -ExecutionPolicy Bypass -File tools\Sync-TenantUsersFromMaster.ps1 [-Databases TenantC_Aperture]
#>
param(
    [string[]]$Databases = @('TenantC_Aperture', 'TenantA_Aperture', 'TenantB_Aperture')
)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)

$companyByDb = @{
    'TenantA_Aperture' = 1
    'TenantB_Aperture' = 2
    'TenantC_Aperture' = 3
}

$raw = powershell -NoProfile -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database MasterCrm -Raw -Query @"
SET NOCOUNT ON;
SELECT (
    SELECT u.Id, u.UserName, u.FullName, ISNULL(r.Name, N'Staff') AS Role, u.CompanyId, u.BranchId, u.IsActive
    FROM dbo.AspNetUsers u
    LEFT JOIN dbo.AspNetUserRoles ur ON ur.UserId = u.Id
    LEFT JOIN dbo.AspNetRoles r ON r.Id = ur.RoleId
    WHERE u.CompanyId IS NOT NULL
    ORDER BY u.CompanyId, u.UserName
    FOR JSON PATH
) AS j;
"@
$users = ($raw -join '') | ConvertFrom-Json

function SqlLit([string]$s) {
    if ($null -eq $s) { return 'NULL' }
    return "N'" + $s.Replace("'", "''") + "'"
}

foreach ($db in $Databases) {
    $cid = $companyByDb[$db]
    if (-not $cid) { throw "Unknown database '$db'." }
    $mine = @($users | Where-Object { $_.CompanyId -eq $cid })
    $lines = @(
        "SET NOCOUNT ON;",
        "SET XACT_ABORT ON;",
        "BEGIN TRANSACTION;"
    )
    foreach ($u in $mine) {
        $short = ($u.UserName -split '@')[0]
        $uid = SqlLit $u.Id
        $un = SqlLit $short
        $fn = SqlLit $u.FullName
        $role = SqlLit $u.Role
        $bid = [int]$u.BranchId
        $act = if ($u.IsActive) { 1 } else { 0 }
        $lines += @"
IF EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = $uid)
    UPDATE dbo.Users SET Username = $un, FullName = $fn, Role = $role, BranchId = $bid, IsActive = $act WHERE UserId = $uid;
ELSE
    INSERT INTO dbo.Users (UserId, Username, FullName, Role, BranchId, IsActive, CreatedAt)
    VALUES ($uid, $un, $fn, $role, $bid, $act, DATEADD(HOUR, 8, SYSUTCDATETIME()));
"@
    }
    $lines += @"
-- Re-link any legacy name columns if still present (pre-R7 schemas only)
IF COL_LENGTH(N'dbo.Customers', N'EmailOptInBy') IS NOT NULL
    EXEC(N'UPDATE c SET c.EmailOptInByUserId = u.UserId FROM dbo.Customers c JOIN dbo.Users u ON u.FullName = c.EmailOptInBy WHERE c.EmailOptInBy IS NOT NULL AND c.EmailOptInByUserId IS NULL;');
IF COL_LENGTH(N'dbo.RetentionActions', N'OutcomeByName') IS NOT NULL
    EXEC(N'UPDATE r SET r.OutcomeByUserId = u.UserId FROM dbo.RetentionActions r JOIN dbo.Users u ON u.FullName = r.OutcomeByName WHERE r.OutcomeByName IS NOT NULL AND r.OutcomeByUserId IS NULL;');
IF COL_LENGTH(N'dbo.GmailConnections', N'ConnectedByName') IS NOT NULL
    EXEC(N'UPDATE g SET g.ConnectedByUserId = u.UserId FROM dbo.GmailConnections g JOIN dbo.Users u ON u.FullName = g.ConnectedByName WHERE g.ConnectedByName IS NOT NULL AND g.ConnectedByUserId IS NULL;');

-- B1: ensure one Branch team conversation per active branch and keep active store staff membership in step
IF OBJECT_ID(N'dbo.Conversations') IS NOT NULL
BEGIN
    INSERT INTO dbo.Conversations (KindId, BranchId, CreatedAt)
    SELECT 1, b.BranchId, DATEADD(HOUR, 8, SYSUTCDATETIME())
    FROM dbo.Branches b
    WHERE b.IsActive = 1
      AND NOT EXISTS (SELECT 1 FROM dbo.Conversations c WHERE c.KindId = 1 AND c.BranchId = b.BranchId);

    DELETE cm
    FROM dbo.ConversationMembers cm
    JOIN dbo.Conversations c ON c.ConversationId = cm.ConversationId AND c.KindId = 1
    JOIN dbo.Users u ON u.UserId = cm.UserId
    WHERE u.IsActive = 0 OR c.BranchId <> u.BranchId;

    INSERT INTO dbo.ConversationMembers (ConversationId, UserId, JoinedAt)
    SELECT c.ConversationId, u.UserId, DATEADD(HOUR, 8, SYSUTCDATETIME())
    FROM dbo.Users u
    JOIN dbo.Conversations c ON c.KindId = 1 AND c.BranchId = u.BranchId
    WHERE u.IsActive = 1 AND u.Role IN (N'Staff', N'Manager', N'AdminClient')
      AND NOT EXISTS (SELECT 1 FROM dbo.ConversationMembers cm WHERE cm.ConversationId = c.ConversationId AND cm.UserId = u.UserId);
END;

COMMIT TRANSACTION;
SELECT COUNT(*) AS SyncedUsers FROM dbo.Users;
"@
    $tmp = [IO.Path]::GetTempFileName()
    try {
        [IO.File]::WriteAllText($tmp, ($lines -join "`n"), (New-Object System.Text.UTF8Encoding($false)))
        $res = powershell -NoProfile -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database $db -File $tmp
        Write-Host "$db (CompanyId=$cid): synced $($mine.Count) master users -> tenant dbo.Users count = $(($res | Select-Object -Last 1).Trim())"
    }
    finally {
        Remove-Item $tmp -ErrorAction SilentlyContinue
    }
}
