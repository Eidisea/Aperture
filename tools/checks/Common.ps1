# Shared helpers for the revision's check scripts. Dot-source it: . "$PSScriptRoot\Common.ps1"
# Demo passwords come from Aperture.api\appsettings.Development.json (SeedUsers) and are never printed.
# Build output, logs and test APIs live under $Scratch (outside the repo); set APERTURE_SCRATCH to move it.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
Add-Type -AssemblyName System.Web.Extensions
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$App = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$Scratch = if ($env:APERTURE_SCRATCH) { $env:APERTURE_SCRATCH } else { Join-Path $env:LOCALAPPDATA 'Temp\aperture-work\revision' }
New-Item -ItemType Directory -Force $Scratch | Out-Null
$Utf8 = New-Object System.Text.UTF8Encoding($false)
if (-not $script:HttpClients) { $script:HttpClients = @{} }

# The client build every harness and the regression run use.
$ClientBuild = Join-Path $Scratch 'build\client'

function Get-ApiHttp([string]$Api) {
    if (-not $script:HttpClients.ContainsKey($Api)) {
        $h = New-Object System.Net.Http.HttpClient
        $h.BaseAddress = [Uri]$Api
        $h.Timeout = [TimeSpan]::FromSeconds(300)
        $script:HttpClients[$Api] = $h
    }
    return $script:HttpClients[$Api]
}

# Sends one request. Returns @{ Status; Json; Text; Ms }. Json is $null when the body is not JSON.
function Invoke-Api {
    param([string]$Method = 'GET', [Parameter(Mandatory)][string]$Path, $Body, [string]$Token, [string]$Api = 'https://localhost:7199/')
    $req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::new($Method.ToUpper()), $Path)
    $req.Headers.Accept.Add([System.Net.Http.Headers.MediaTypeWithQualityHeaderValue]::new('application/json'))
    if ($Token) { $req.Headers.Authorization = [System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $Token) }
    if ($null -ne $Body) {
        $text = if ($Body -is [string]) { $Body } else { $Body | ConvertTo-Json -Depth 20 -Compress }
        $req.Content = New-Object System.Net.Http.StringContent($text, $Utf8, 'application/json')
    }
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $resp = (Get-ApiHttp $Api).SendAsync($req).GetAwaiter().GetResult()
    $out = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $sw.Stop()
    $json = $null
    if ($out) { try { $json = $out | ConvertFrom-Json } catch { $json = $null } }
    return @{ Status = [int]$resp.StatusCode; Json = $json; Text = $out; Ms = [math]::Round($sw.Elapsed.TotalMilliseconds) }
}

# Signs in as a demo user from SeedUsers and returns the token. Only for an API on localhost.
function Connect-Api {
    param([Parameter(Mandatory)][string]$User, [string]$Api = 'https://localhost:7199/')
    if (([Uri]$Api).Host -notin @('localhost', '127.0.0.1')) { throw "Connect-Api signs in only against an API on localhost, not $Api" }
    $settings = Join-Path $App 'Aperture.api\appsettings.Development.json'
    $seed = (Get-Content $settings -Raw | ConvertFrom-Json).SeedUsers | Where-Object { $_.Username -eq $User } | Select-Object -First 1
    if (-not $seed) { throw "No seed user '$User' in appsettings.Development.json" }
    $r = Invoke-Api -Method POST -Path 'auth/login' -Body @{ username = $seed.Username; password = $seed.Password } -Api $Api
    if ($r.Status -ne 200 -or -not $r.Json.token) { throw "Sign-in as $User failed: HTTP $($r.Status)" }
    return $r.Json.token
}

# True when something listens on the port.
function Test-Port([int]$Port) {
    return [bool](Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue)
}

# Copies a build folder over another (the destination is emptied first; it must be under $Scratch or tools\clientbuild).
function Copy-Build([string]$From, [string]$To) {
    $okTo = $To.StartsWith($Scratch, 'OrdinalIgnoreCase') -or $To.StartsWith((Join-Path $App 'tools\clientbuild'), 'OrdinalIgnoreCase')
    if (-not $okTo) { throw "Copy-Build only replaces folders under $Scratch or tools\clientbuild, not $To" }
    if (Test-Path $To) { Remove-Item $To -Recurse -Force }
    New-Item -ItemType Directory -Force $To | Out-Null
    Copy-Item (Join-Path $From '*') $To -Recurse -Force
}
