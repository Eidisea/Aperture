# Compares GET answers between the new API (-New, default 7199) and a reference API on an earlier build (-Ref, default 7198),
# both on the same databases, and prints each request's statement count and time from both API logs.
# -Cases: "user|path" strings, or -CasesFile: file with one "user|path" per line (# comments and blank lines ignored).
# Use user = 'anonymous' for unauthenticated routes. Placeholders {TODAY}, {YEAR_AGO}, {MONTH_AGO} are expanded.
# -IgnoreFile: optional noise list (default: tools\checks\get-ignore.txt if present), lines of "pathPrefix|jsonPath" or "pdf|pathPrefix".
# Usage:
#   powershell -ExecutionPolicy Bypass -File tools\checks\Compare-Get.ps1 -Cases 'admin|tenant/users','manager2|tenant/retention/assignees' [-Out <file>]
#   powershell -ExecutionPolicy Bypass -File tools\checks\Compare-Get.ps1 -CasesFile tools\checks\get-cases.txt [-IgnoreFile <file>] [-Out <file>] [-StatementsOut <file>]
param(
    [string[]]$Cases = @(),
    [string]$CasesFile = '',
    [string]$IgnoreFile = '',
    [string]$New = 'https://localhost:7199/',
    [string]$Ref = 'https://localhost:7198/',
    [string]$Out = '',
    [string]$StatementsOut = ''
)
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'compare-get.txt' }

if ($CasesFile) {
    if (-not (Test-Path $CasesFile)) { throw "CasesFile not found: $CasesFile" }
    $fileCases = @(Get-Content $CasesFile -Encoding utf8 | ForEach-Object { $_.Trim() } | Where-Object { $_ -and -not $_.StartsWith('#') })
    $Cases = @($Cases) + $fileCases
}
$Cases = @($Cases | ForEach-Object { $_ -split "`n" } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
if ($Cases.Count -eq 1 -and $Cases[0] -match ',') {
    # preserve legacy -Cases 'a|b,c|d' passed as one string when -CasesFile is not used
    if (-not $CasesFile) { $Cases = @($Cases[0] -split ',' | Where-Object { $_ }) }
}
if ($Cases.Count -eq 0) { throw "Provide -Cases or -CasesFile" }

if (-not $IgnoreFile) {
    $defaultIgnore = Join-Path $PSScriptRoot 'get-ignore.txt'
    if (Test-Path $defaultIgnore) { $IgnoreFile = $defaultIgnore }
}
$ignoreRules = @()
if ($IgnoreFile -and (Test-Path $IgnoreFile)) {
    $ignoreRules = @(Get-Content $IgnoreFile -Encoding utf8 | ForEach-Object { $_.Trim() } | Where-Object { $_ -and -not $_.StartsWith('#') })
}

$todayDate = (Get-Date).Date
$todayStr = $todayDate.ToString('yyyy-MM-dd')
$yearAgoStr = $todayDate.AddMonths(-12).AddDays(1).ToString('yyyy-MM-dd')
$monthAgoStr = $todayDate.AddDays(-29).ToString('yyyy-MM-dd')

function Expand-Path([string]$p) {
    return $p.Replace('{TODAY}', $todayStr).Replace('{YEAR_AGO}', $yearAgoStr).Replace('{MONTH_AGO}', $monthAgoStr)
}

function Invoke-GetRaw([string]$Path, [string]$Token, [string]$Api) {
    $req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, $Path)
    if ($Token) { $req.Headers.Authorization = [System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $Token) }
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $resp = (Get-ApiHttp $Api).SendAsync($req).GetAwaiter().GetResult()
    $bytes = $resp.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $sw.Stop()
    $ct = if ($resp.Content.Headers.ContentType) { $resp.Content.Headers.ContentType.ToString() } else { '' }
    $cd = if ($resp.Content.Headers.ContentDisposition) { $resp.Content.Headers.ContentDisposition.ToString() } else { '' }
    $text = [System.Text.Encoding]::UTF8.GetString($bytes)
    return @{ Status = [int]$resp.StatusCode; ContentType = $ct; ContentDisposition = $cd; Bytes = $bytes; Text = $text; Ms = [math]::Round($sw.Elapsed.TotalMilliseconds) }
}

function Is-IgnoredJsonPath([string]$routePath, [string]$jsonPath) {
    $routeBase = ($routePath -split '\?')[0]
    foreach ($rule in $ignoreRules) {
        $parts = $rule -split '\|', 2
        if ($parts.Count -ne 2) { continue }
        $rp, $jp = $parts[0].Trim(), $parts[1].Trim()
        if ($rp -eq 'pdf') { continue }
        if ($rp -eq '*' -or $routeBase -eq $rp -or $routePath -eq $rp) {
            if ($jsonPath -eq $jp -or $jsonPath -like $jp) { return $true }
        }
    }
    return $false
}

function Is-IgnoredPdf([string]$routePath) {
    $routeBase = ($routePath -split '\?')[0]
    foreach ($rule in $ignoreRules) {
        $parts = $rule -split '\|', 2
        if ($parts.Count -eq 2 -and $parts[0].Trim() -eq 'pdf') {
            $rp = $parts[1].Trim()
            if ($rp -eq '*' -or $routeBase -eq $rp -or $routePath -eq $rp) { return $true }
        }
    }
    return $false
}

$js = New-Object System.Web.Script.Serialization.JavaScriptSerializer
$js.MaxJsonLength = [int]::MaxValue

function Show-Val($v) {
    if ($null -eq $v) { 'null' }
    elseif ($v -is [System.Collections.IDictionary]) { '{...}' }
    elseif ($v -is [System.Collections.IList] -and $v -isnot [string]) { "[$($v.Count) items]" }
    else { "$v" }
}

function Compare-JsonObjects($a, $b, [string]$at, [string]$routePath, [System.Collections.Generic.List[string]]$diffs, [System.Collections.Generic.List[string]]$ignored) {
    if ($a -is [System.Collections.IDictionary] -and $b -is [System.Collections.IDictionary]) {
        $keysA = @($a.Keys)
        $keysB = @($b.Keys)
        if (($keysA -join ',') -cne ($keysB -join ',')) {
            $diffs.Add("$at (key order/set): [$($keysA -join ',')] -> [$($keysB -join ',')]")
            return
        }
        foreach ($k in $keysA) {
            Compare-JsonObjects $a[$k] $b[$k] "$at.$k" $routePath $diffs $ignored
        }
    }
    elseif ($a -is [System.Collections.IList] -and $b -is [System.Collections.IList] -and $a -isnot [string] -and $b -isnot [string]) {
        if ($a.Count -ne $b.Count) {
            $diffs.Add("$at : $($a.Count) items -> $($b.Count) items")
            return
        }
        for ($i = 0; $i -lt $a.Count; $i++) {
            Compare-JsonObjects $a[$i] $b[$i] "$at[$i]" $routePath $diffs $ignored
        }
    }
    else {
        $sa = Show-Val $a; $sb = Show-Val $b
        $ta = if ($null -eq $a) { 'null' } else { $a.GetType().Name }
        $tb = if ($null -eq $b) { 'null' } else { $b.GetType().Name }
        if ($sa -cne $sb -or $ta -cne $tb) {
            if (Is-IgnoredJsonPath $routePath $at) {
                $ignored.Add($at)
            }
            else {
                $diffs.Add("$at : $sa ($ta) -> $sb ($tb)")
            }
        }
    }
}

$lines = New-Object System.Collections.Generic.List[string]
$stmtLines = New-Object System.Collections.Generic.List[string]
function Say([string]$s) { $lines.Add($s); Write-Host $s }
$fails = 0
$logs = @{ $New = Join-Path $Scratch ("api-{0}.log" -f ([Uri]$New).Port); $Ref = Join-Path $Scratch ("api-{0}.log" -f ([Uri]$Ref).Port) }
$tokens = @{}
foreach ($c in $Cases) {
    $user = ($c -split '\|', 2)[0].Trim()
    if ($user -eq 'anonymous') { continue }
    if (-not $tokens[$user]) {
        $tokens[$user] = @{ $New = (Connect-Api -User $user -Api $New); $Ref = (Connect-Api -User $user -Api $Ref) }
    }
}

function LastLine([string]$api, [string]$path) {
    Start-Sleep -Milliseconds 120
    $p = '/' + ($path -split '\?')[0]
    $m = Get-Content $logs[$api] | Select-String ("GET {0} \d+ (\d+) ms (\d+) stmts" -f [regex]::Escape($p)) | Select-Object -Last 1
    if ($m) {
        return @{ Text = ("{0} stmts, {1} ms" -f $m.Matches[0].Groups[2].Value, $m.Matches[0].Groups[1].Value); Stmts = [int]$m.Matches[0].Groups[2].Value; Ms = [int]$m.Matches[0].Groups[1].Value }
    }
    return @{ Text = '? stmts'; Stmts = -1; Ms = -1 }
}

foreach ($c in $Cases) {
    $parts = $c -split '\|', 2
    $user = $parts[0].Trim()
    $rawPath = $parts[1].Trim()
    $path = Expand-Path $rawPath
    $tokNew = if ($user -eq 'anonymous') { '' } else { $tokens[$user][$New] }
    $tokRef = if ($user -eq 'anonymous') { '' } else { $tokens[$user][$Ref] }

    $a = Invoke-GetRaw -Path $path -Token $tokNew -Api $New; $sa = LastLine $New $path
    $b = Invoke-GetRaw -Path $path -Token $tokRef -Api $Ref; $sb = LastLine $Ref $path

    $ok = $false
    $note = ''
    $diffs = New-Object System.Collections.Generic.List[string]
    $ignored = New-Object System.Collections.Generic.List[string]

    if ($a.Status -eq $b.Status -and $a.ContentType -eq $b.ContentType -and $a.ContentDisposition -eq $b.ContentDisposition) {
        if ($a.Text -ceq $b.Text) {
            $ok = $true
        }
        elseif ($a.ContentType -like 'application/pdf*') {
            $aMagic = $a.Bytes.Length -ge 5 -and $a.Text.StartsWith('%PDF-')
            $bMagic = $b.Bytes.Length -ge 5 -and $b.Text.StartsWith('%PDF-')
            if ($aMagic -and $bMagic -and (Is-IgnoredPdf $path)) {
                $ok = $true
                $note = " (PDF headers/magic match; bytes $($a.Bytes.Length) vs $($b.Bytes.Length), ignored volatile PDF metadata)"
            }
            else {
                $diffs.Add("PDF bytes differ: new=$($a.Bytes.Length), ref=$($b.Bytes.Length)")
            }
        }
        elseif ($a.ContentType -like '*json*') {
            try {
                $objA = $js.DeserializeObject($a.Text)
                $objB = $js.DeserializeObject($b.Text)
                Compare-JsonObjects $objA $objB '$' $path $diffs $ignored
                if ($diffs.Count -eq 0) {
                    $ok = $true
                    if ($ignored.Count -gt 0) { $note = " (ignored: $($ignored -join ', '))" }
                }
            }
            catch {
                $diffs.Add("JSON parse failed: $_")
            }
        }
        else {
            $diffs.Add("Body differs (Content-Type: $($a.ContentType))")
        }
    }
    else {
        $diffs.Add("Meta differs: new=($($a.Status), $($a.ContentType), $($a.ContentDisposition)) ref=($($b.Status), $($b.ContentType), $($b.ContentDisposition))")
    }

    if (-not $ok) { $fails++ }
    Say ("{0}  {1} {2}: {3}, {4} bytes; new {5}; reference {6}{7}" -f $(if ($ok) { 'PASS' } else { 'FAIL' }), $user, $path, $a.Status, $a.Bytes.Length, $sa.Text, $sb.Text, $note)
    $stmtLines.Add(("{0}|{1}|{2}|{3}|{4}" -f $user, $rawPath, $a.Status, $sa.Stmts, $sb.Stmts))
    if (-not $ok) {
        if ($diffs.Count -gt 0) {
            foreach ($d in ($diffs | Select-Object -First 10)) { Say "      DIFF $d" }
            if ($diffs.Count -gt 10) { Say "      ... and $($diffs.Count - 10) more diffs" }
        }
        else {
            $i = 0; while ($i -lt [math]::Min($a.Text.Length, $b.Text.Length) -and $a.Text[$i] -eq $b.Text[$i]) { $i++ }
            $from = [math]::Max(0, $i - 60)
            Say ("      new:       ...{0}" -f $a.Text.Substring($from, [math]::Min(160, $a.Text.Length - $from)))
            Say ("      reference: ...{0}" -f $b.Text.Substring($from, [math]::Min(160, $b.Text.Length - $from)))
        }
    }
}
[IO.File]::WriteAllLines($Out, $lines, $Utf8)
if ($StatementsOut) { [IO.File]::WriteAllLines($StatementsOut, $stmtLines, $Utf8) }
if ($fails) { "$fails FAILED (written to $Out)"; exit 1 } else { "all $($Cases.Count) equal (written to $Out)" }
