<#
  Adds the 7 Tenant C (COMP003, Aperture Digital Cameras, Premium) demo users to git-ignored
  Aperture.api\appsettings.Development.json -> SeedUsers if they are not already present:
    1 AdminClient (Branch 1) + 1 Manager and 1 Staff for each of the 3 branches.
  Generates strong random passwords and NEVER prints any password.
  Run from the "Aperture CRM" folder:   powershell -ExecutionPolicy Bypass -File tools\Seed-TenantCUsers.ps1
#>
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)

$devPath = 'Aperture.api\appsettings.Development.json'
if (-not (Test-Path $devPath)) { throw "$devPath not found." }

function New-DemoPassword {
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $pick = {
        param([string]$chars, [int]$count)
        $bytes = New-Object byte[] $count
        $rng.GetBytes($bytes)
        $sb = New-Object System.Text.StringBuilder
        foreach ($b in $bytes) { [void]$sb.Append($chars[$b % $chars.Length]) }
        $sb.ToString()
    }
    $raw = (& $pick 'ABCDEFGHJKLMNPQRSTUVWXYZ' 4) +
           (& $pick 'abcdefghijkmnopqrstuvwxyz' 5) +
           (& $pick '23456789' 3) +
           (& $pick '!@#$%&*' 2)
    $arr = $raw.ToCharArray()
    $shuf = New-Object byte[] $arr.Length
    $rng.GetBytes($shuf)
    for ($i = $arr.Length - 1; $i -gt 0; $i--) {
        $j = $shuf[$i] % ($i + 1)
        $tmp = $arr[$i]; $arr[$i] = $arr[$j]; $arr[$j] = $tmp
    }
    $rng.Dispose()
    -join $arr
}

$wanted = @(
    [ordered]@{ CompanyCode = 'COMP003'; Username = 'aperture.admin';  FullName = 'Clarissa Mendoza'; Role = 'AdminClient'; BranchId = 1 }
    [ordered]@{ CompanyCode = 'COMP003'; Username = 'manager.main';    FullName = 'Marco Villanueva'; Role = 'Manager';     BranchId = 1 }
    [ordered]@{ CompanyCode = 'COMP003'; Username = 'staff.main';      FullName = 'Camille Soriano';  Role = 'Staff';       BranchId = 1 }
    [ordered]@{ CompanyCode = 'COMP003'; Username = 'manager.itpark';  FullName = 'Rafael Bautista';  Role = 'Manager';     BranchId = 2 }
    [ordered]@{ CompanyCode = 'COMP003'; Username = 'staff.itpark';    FullName = 'Denise Castillo';  Role = 'Staff';       BranchId = 2 }
    [ordered]@{ CompanyCode = 'COMP003'; Username = 'manager.seaside'; FullName = 'Lorenzo Aquino';   Role = 'Manager';     BranchId = 3 }
    [ordered]@{ CompanyCode = 'COMP003'; Username = 'staff.seaside';   FullName = 'Tricia Morales';   Role = 'Staff';       BranchId = 3 }
)

$doc = Get-Content $devPath -Raw | ConvertFrom-Json
$existing = New-Object System.Collections.Generic.List[object]
$seen = @{}
foreach ($u in $doc.SeedUsers) {
    $existing.Add($u)
    $seen[$u.Username.ToLowerInvariant()] = $true
}

$added = @()
foreach ($w in $wanted) {
    if ($seen.ContainsKey($w.Username.ToLowerInvariant())) { continue }
    $entry = [ordered]@{
        CompanyCode = $w.CompanyCode
        Username    = $w.Username
        FullName    = $w.FullName
        Role        = $w.Role
        BranchId    = $w.BranchId
        Password    = (New-DemoPassword)
    }
    $existing.Add([pscustomobject]$entry)
    $added += "$($w.Username) ($($w.Role), Branch $($w.BranchId))"
}

if ($added.Count -gt 0) {
    $doc.SeedUsers = $existing.ToArray()
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [IO.File]::WriteAllText((Resolve-Path $devPath).Path, ($doc | ConvertTo-Json -Depth 10), $utf8NoBom)
    Write-Host "Added $($added.Count) Tenant C seed users to $devPath (passwords generated, not printed):" -ForegroundColor Green
    $added | ForEach-Object { Write-Host "  - $_" }
}
else {
    Write-Host "All 7 Tenant C seed users already present in $devPath." -ForegroundColor Yellow
}
