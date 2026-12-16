<#
.SYNOPSIS
    Reverses the P12 final-round archive moves (docs\final\ARCHIVE-MANIFEST.csv).
.DESCRIPTION
    Moves every archived file or directory from ..\ApertureCRM-Archive\2026-12-16-final\
    back to its exact original relative path inside the Aperture CRM repository.
.PARAMETER Only
    Optional relative path (e.g. 'docs\RETENTION-EMAIL-DESIGN.md' or 'prompts') to restore a single item.
.PARAMETER ArchiveRoot
    Override the default archive folder (..\ApertureCRM-Archive\2026-12-16-final).
.PARAMETER WhatIf
    Preview what would be restored without moving any files.
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File docs\final\Restore-Archive.ps1
    powershell -ExecutionPolicy Bypass -File docs\final\Restore-Archive.ps1 -Only 'prompts'
#>
param(
    [string]$Only = '',
    [string]$ArchiveRoot = '',
    [switch]$WhatIf
)
$ErrorActionPreference = 'Stop'

$App = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$ManifestPath = Join-Path $PSScriptRoot 'ARCHIVE-MANIFEST.csv'
if (-not $ArchiveRoot) {
    $ArchiveRoot = Join-Path (Split-Path -Parent $App) 'ApertureCRM-Archive\2026-12-16-final'
}

if (-not (Test-Path $ManifestPath)) {
    throw "Manifest not found: $ManifestPath"
}
if (-not (Test-Path $ArchiveRoot)) {
    throw "Archive folder not found: $ArchiveRoot"
}

$rows = Import-Csv $ManifestPath
if ($Only) {
    $normOnly = ($Only -replace '/', '\').TrimEnd('\')
    $rows = @($rows | Where-Object { ($_.path -replace '/', '\').TrimEnd('\') -ieq $normOnly })
    if ($rows.Count -eq 0) { throw "No manifest entry matched -Only '$Only'." }
}

$restored = 0
$skipped = 0
foreach ($row in $rows) {
    $rel = ($row.path -replace '/', '\').TrimEnd('\')
    $src = Join-Path $ArchiveRoot $rel
    $dst = Join-Path $App $rel

    if (-not (Test-Path $src)) {
        Write-Warning "Missing in archive (already restored?): $src"
        $skipped++
        continue
    }
    if (Test-Path $dst) {
        Write-Warning "Destination already exists, skipping to avoid overwrite: $dst"
        $skipped++
        continue
    }

    if ($WhatIf) {
        Write-Host "[WhatIf] MOVE '$src' -> '$dst'"
        $restored++
        continue
    }

    $parent = Split-Path -Parent $dst
    if ($parent -and -not (Test-Path $parent)) {
        New-Item -ItemType Directory -Path $parent -Force | Out-Null
    }
    Move-Item -LiteralPath $src -Destination $dst
    Write-Host "RESTORED  $rel"
    $restored++
}

Write-Host "Done: restored=$restored, skipped=$skipped (from $ArchiveRoot)"
