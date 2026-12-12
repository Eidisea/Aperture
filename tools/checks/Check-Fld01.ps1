# FLD-01: the short "+ Add contact" box sends no Additional details. On tenant B "Camera system" is Required, so the create must
# accept a contact whose field values are not given, online (POST tenant/customers) and from the offline queue (POST tenant/sync),
# where an item queued by the old client still carries "fieldValues": {}.
# Creates two customers named "Revision test <time> ..." on tenant B; Aperture.infrastructure\Database\Maintenance\Cleanup_TenantB_RevisionTests.sql removes them.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-Fld01.ps1 [-Api https://localhost:7199/]
param([string]$Api = 'https://localhost:7199/')
. "$PSScriptRoot\Common.ps1"
$token = Connect-Api -User manager2 -Api $Api
$stamp = Get-Date -Format 'HHmmss'
$fails = 0

function New-UnusedMobile {
    for ($i = 0; $i -lt 10; $i++) {
        $m = '0999' + (Get-Random -Minimum 1000000 -Maximum 9999999)
        $r = Invoke-Api -Path "tenant/customers?page=1&size=1&search=$m&includeInactive=true" -Token $token -Api $Api
        if ($r.Status -eq 200 -and $r.Json.total -eq 0) { return $m }
    }
    throw 'No unused 0999 number found'
}
function Report([string]$name, [bool]$ok, [string]$detail) {
    if (-not $ok) { $script:fails++ }
    "{0}  {1}  -- {2}" -f $(if ($ok) { 'PASS' } else { 'FAIL' }), $name, $detail
}

# 1. online create with an empty map
$body = @{ customerName = "Revision test $stamp online"; contactNumber = (New-UnusedMobile); fieldValues = @{} }
$r = Invoke-Api -Method POST -Path 'tenant/customers' -Body $body -Token $token -Api $Api
$detail = if ($r.Status -eq 201) { "HTTP 201, customer #$($r.Json.customerId) '$($r.Json.customerName)'" } else { "HTTP $($r.Status) '$($r.Json.detail)'" }
Report 'POST tenant/customers with fieldValues {} is created' ($r.Status -eq 201) $detail

# 2. the same body shape, queued offline and sent through sync
$payload = @{ customerName = "Revision test $stamp sync"; contactNumber = (New-UnusedMobile); fieldValues = @{} }
$batch = @{ items = @(@{ clientRowId = [guid]::NewGuid().ToString(); kind = 'contact'; createdAt = (Get-Date -Format 'yyyy-MM-ddTHH:mm:ss'); customerClientRowId = $null; payload = $payload }) }
$r = Invoke-Api -Method POST -Path 'tenant/sync' -Body $batch -Token $token -Api $Api
$item = if ($r.Json) { @($r.Json.results)[0] } else { $null }
$detail = if ($item) { "HTTP $($r.Status), $($item.status)" + $(if ($item.serverId) { " as customer #$($item.serverId)" } else { " '$($item.reason)'" }) } else { "HTTP $($r.Status) '$($r.Text)'" }
Report 'POST tenant/sync with a queued contact (fieldValues {}) is accepted' ($r.Status -eq 200 -and $item.status -eq 'Accepted') $detail

if ($fails) { "$fails FAILED"; exit 1 } else { 'ALL PASSED' }
