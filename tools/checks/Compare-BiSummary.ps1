# V-numbers: exports -Ref with git archive into <scratch>\ref\<sha>\, builds its API, starts it on 7198, fetches GET tenant/bi/summary
# (manager2, last 12 months, the dashboard's default) from 7198 and 7199, and prints every JSON path whose value differs.
# Starts the 7199 API from <scratch>\build\api if nothing listens there; stops only the APIs it started.
# Before task 4.7 lands, run it after 07:00 Philippine time: the tenant server's "today" is a day behind before then.
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Compare-BiSummary.ps1 [-Ref <commit>] [-User manager2] [-Out <folder>]
param([string]$Ref = 'HEAD~1', [string]$User = 'manager2', [string]$Out = '')
. "$PSScriptRoot\Common.ps1"
$sha = (& git -C $App rev-parse --short $Ref).Trim()
if ($LASTEXITCODE -ne 0) { throw "Unknown commit $Ref" }
if (-not $Out) { $Out = Join-Path $Scratch "numbers\vs-$sha" }
New-Item -ItemType Directory -Force $Out | Out-Null

# the old API: its source from git, the settings files (git-ignored) from the working folder
$src = Join-Path $Scratch "ref\$sha"
$refBuild = Join-Path $Scratch "ref-build\$sha"
if (-not (Test-Path (Join-Path $refBuild 'Aperture.api.exe'))) {
    if (Test-Path $src) { Remove-Item $src -Recurse -Force }
    New-Item -ItemType Directory -Force $src | Out-Null
    $tar = Join-Path $Scratch "ref\$sha.tar"
    & git -C $App archive -o $tar $sha
    if ($LASTEXITCODE -ne 0) { throw "git archive $sha failed" }
    # Windows' own tar: started from Git Bash, a bare 'tar' is GNU tar, which reads 'C:' as a remote host
    & (Join-Path $env:SystemRoot 'System32\tar.exe') -xf $tar -C $src
    if ($LASTEXITCODE -ne 0) { throw "Could not extract $sha into $src" }
    Remove-Item $tar
    Copy-Item (Join-Path $App 'Aperture.api\appsettings*.json') (Join-Path $src 'Aperture.api') -Force
    & dotnet build (Join-Path $src 'Aperture.api\Aperture.api.csproj') -c Debug "-p:OutDir=$refBuild" -nologo -v q 2>&1 | Select-String ' error |Build succeeded'
    if ($LASTEXITCODE -ne 0) { throw "The API at $sha did not build" }
}

$started = @()
try {
    if (Test-Port 7198) { throw "Port 7198 is busy; Stop-TestApi.ps1 -Port 7198" }
    & "$PSScriptRoot\Start-TestApi.ps1" -Port 7198 -Source $refBuild; $started += 7198
    if (-not (Test-Port 7199)) { & "$PSScriptRoot\Start-TestApi.ps1" -Port 7199; $started += 7199 }

    $today = (Get-Date).Date
    $path = 'tenant/bi/summary?from={0:yyyy-MM-dd}&to={1:yyyy-MM-dd}' -f $today.AddMonths(-12).AddDays(1), $today
    $answers = @{}
    foreach ($port in 7198, 7199) {
        $api = "https://localhost:$port/"
        $r = Invoke-Api -Path $path -Token (Connect-Api -User $User -Api $api) -Api $api
        if ($r.Status -ne 200) { throw "bi/summary on $port answered HTTP $($r.Status)" }
        $file = Join-Path $Out ($(if ($port -eq 7198) { "bi-summary-$sha.json" } else { 'bi-summary-current.json' }))
        [IO.File]::WriteAllText($file, $r.Text, $Utf8)
        $answers[$port] = $r.Text
    }
}
finally { foreach ($port in $started) { & "$PSScriptRoot\Stop-TestApi.ps1" -Port $port | Out-Null } }

$js = New-Object System.Web.Script.Serialization.JavaScriptSerializer
$js.MaxJsonLength = [int]::MaxValue
$diffs = New-Object System.Collections.Generic.List[string]
function Show($v) { if ($null -eq $v) { 'null' } elseif ($v -is [System.Collections.IDictionary]) { '{...}' } elseif ($v -is [System.Collections.IList] -and $v -isnot [string]) { "[$($v.Count) items]" } else { "$v" } }
function Walk($a, $b, [string]$at) {
    if ($a -is [System.Collections.IDictionary] -and $b -is [System.Collections.IDictionary]) {
        foreach ($k in (@($a.Keys) + @($b.Keys) | Sort-Object -Unique)) {
            if (-not $a.ContainsKey($k)) { $diffs.Add("$at.$k : (missing) -> $(Show $b[$k])") }
            elseif (-not $b.ContainsKey($k)) { $diffs.Add("$at.$k : $(Show $a[$k]) -> (missing)") }
            else { Walk $a[$k] $b[$k] "$at.$k" }
        }
    }
    elseif ($a -is [System.Collections.IList] -and $b -is [System.Collections.IList] -and $a -isnot [string] -and $b -isnot [string]) {
        if ($a.Count -ne $b.Count) { $diffs.Add("$at : $($a.Count) items -> $($b.Count) items") }
        for ($i = 0; $i -lt [math]::Min($a.Count, $b.Count); $i++) { Walk $a[$i] $b[$i] "$at[$i]" }
    }
    elseif ((Show $a) -cne (Show $b)) { $diffs.Add("$at : $(Show $a) -> $(Show $b)") }
}
Walk $js.DeserializeObject($answers[7198]) $js.DeserializeObject($answers[7199]) '$'
$report = Join-Path $Out 'diff.txt'
@("bi/summary ($path, $User): $sha on 7198 -> working build on 7199", "$($diffs.Count) differences") + $diffs | Set-Content $report -Encoding utf8
$diffs | Select-Object -First 100
if ($diffs.Count -gt 100) { "... and $($diffs.Count - 100) more" }
"V-numbers: $($diffs.Count) differences between $sha and the working build (report $report)"
