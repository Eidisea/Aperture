# Phase 8.0 (FLD-02, task 6.2 moved into phase 8): the promo-email consent on a contact.
# Creates contacts named "Revision test <time> consent ..." on tenant B; Aperture.infrastructure\Database\Maintenance\Cleanup_TenantB_RevisionTests.sql removes them.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-Consent.ps1 [-Api https://localhost:7199/]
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
function Show($j) { "optIn=$($j.emailOptIn) at=$($j.emailOptInAt) source=$($j.emailOptInSource) by=$($j.emailOptInBy) optOut=$($j.emailOptOutAt)" }

# 1. created with consent at the counter
$r = Invoke-Api -Method POST -Path 'tenant/customers' -Token $token -Api $Api -Body @{
    customerName = "Revision test $stamp consent"; contactNumber = (New-UnusedMobile); emailAddress = "rt$stamp@example.com"; emailOptIn = $true }
$id = $r.Json.customerId
Report 'consent given at the counter is stored with date, source and who' ($r.Status -eq 201 -and $r.Json.emailOptIn -eq $true -and $r.Json.emailOptInAt -and $r.Json.emailOptInSource -eq 'Counter' -and $r.Json.emailOptInBy) "HTTP $($r.Status) $(Show $r.Json)"

# 2. consent without an email is refused on the email field
$r = Invoke-Api -Method POST -Path 'tenant/customers' -Token $token -Api $Api -Body @{
    customerName = "Revision test $stamp consent no email"; contactNumber = (New-UnusedMobile); emailOptIn = $true }
Report 'consent without an email is refused' ($r.Status -eq 400 -and $r.Json.field -eq 'emailAddress') "HTTP $($r.Status) field=$($r.Json.field) '$($r.Json.detail)'"

# 3. a save without the field (an older client) leaves the consent as it was
$d = (Invoke-Api -Path "tenant/customers/$id" -Token $token -Api $Api).Json
$r = Invoke-Api -Method PUT -Path "tenant/customers/$id" -Token $token -Api $Api -Body @{
    customerName = $d.customerName; contactNumber = $d.contactNumber; emailAddress = $d.emailAddress }
Report 'a save without emailOptIn keeps the consent' ($r.Status -eq 200 -and $r.Json.emailOptIn -eq $true -and -not $r.Json.emailOptOutAt) "HTTP $($r.Status) $(Show $r.Json)"

# 4. unticking records the opt-out date
$r = Invoke-Api -Method PUT -Path "tenant/customers/$id" -Token $token -Api $Api -Body @{
    customerName = $d.customerName; contactNumber = $d.contactNumber; emailAddress = $d.emailAddress; emailOptIn = $false }
Report 'unticking sets the opt-out date' ($r.Status -eq 200 -and $r.Json.emailOptIn -eq $false -and $r.Json.emailOptOutAt) "HTTP $($r.Status) $(Show $r.Json)"

# 5. ticking again on Edit gives consent again, source Edit
$r = Invoke-Api -Method PUT -Path "tenant/customers/$id" -Token $token -Api $Api -Body @{
    customerName = $d.customerName; contactNumber = $d.contactNumber; emailAddress = $d.emailAddress; emailOptIn = $true }
Report 'ticking again on Edit gives consent, source Edit' ($r.Status -eq 200 -and $r.Json.emailOptIn -eq $true -and $r.Json.emailOptInSource -eq 'Edit' -and -not $r.Json.emailOptOutAt) "HTTP $($r.Status) $(Show $r.Json)"

# 6. an offline contact queued by the old client (no consent field) syncs as "not given"
$payload = @{ customerName = "Revision test $stamp consent sync"; contactNumber = (New-UnusedMobile); emailAddress = "rs$stamp@example.com"; fieldValues = @{} }
$batch = @{ items = @(@{ clientRowId = [guid]::NewGuid().ToString(); kind = 'contact'; createdAt = (Get-Date -Format 'yyyy-MM-ddTHH:mm:ss'); customerClientRowId = $null; payload = $payload }) }
$r = Invoke-Api -Method POST -Path 'tenant/sync' -Body $batch -Token $token -Api $Api
$item = @($r.Json.results)[0]
$s = if ($item.serverId) { (Invoke-Api -Path "tenant/customers/$($item.serverId)" -Token $token -Api $Api).Json } else { $null }
Report 'an old offline contact syncs with consent not given' ($item.status -eq 'Accepted' -and $s -and $s.emailOptIn -eq $false -and -not $s.emailOptInAt) "$($item.status) $(if ($s) { Show $s })"

# 7. the same contact queued with consent (the new client) keeps it
$payload = @{ customerName = "Revision test $stamp consent sync2"; contactNumber = (New-UnusedMobile); emailAddress = "rt2$stamp@example.com"; emailOptIn = $true }
$batch = @{ items = @(@{ clientRowId = [guid]::NewGuid().ToString(); kind = 'contact'; createdAt = (Get-Date -Format 'yyyy-MM-ddTHH:mm:ss'); customerClientRowId = $null; payload = $payload }) }
$r = Invoke-Api -Method POST -Path 'tenant/sync' -Body $batch -Token $token -Api $Api
$item = @($r.Json.results)[0]
$s = if ($item.serverId) { (Invoke-Api -Path "tenant/customers/$($item.serverId)" -Token $token -Api $Api).Json } else { $null }
Report 'an offline contact with consent keeps it, source Counter' ($item.status -eq 'Accepted' -and $s.emailOptIn -eq $true -and $s.emailOptInSource -eq 'Counter') "$($item.status) $(if ($s) { Show $s })"

if ($fails) { "$fails FAILED"; exit 1 } else { 'ALL PASSED' }
