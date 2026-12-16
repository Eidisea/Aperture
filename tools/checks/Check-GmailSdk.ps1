# P8 (Note 5): Builds and runs GmailSdkCheck against the scratch folder to prove GmailClient
# (backed by Google.Apis.Auth + Google.Apis.Gmail.v1) with a fake HttpMessageHandler (0 real network calls).
# Usage: powershell -ExecutionPolicy Bypass -File tools\checks\Check-GmailSdk.ps1 [-Out <file>]
param(
    [string]$Out = ''
)
. "$PSScriptRoot\Common.ps1"
if (-not $Out) { $Out = Join-Path $Scratch 'check-gmail-sdk.txt' }

$buildDir = Join-Path $Scratch 'build\gmailsdkcheck'
$proj = Join-Path $App 'tools\checks\GmailSdkCheck\GmailSdkCheck.csproj'

Write-Host "Building GmailSdkCheck to $buildDir ..."
$buildOut = & dotnet build $proj -c Debug -m:1 -nr:false "-p:OutDir=$buildDir\" 2>&1
if ($LASTEXITCODE -ne 0) {
    $buildOut | ForEach-Object { Write-Host $_ }
    exit $LASTEXITCODE
}

$dll = Join-Path $buildDir 'GmailSdkCheck.dll'
$runOut = & dotnet $dll 2>&1
$code = $LASTEXITCODE

$runOut | ForEach-Object { Write-Host $_ }
$outDir = Split-Path -Parent $Out
if ($outDir -and -not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }
[IO.File]::WriteAllLines($Out, ($runOut | ForEach-Object { "$_" }), $Utf8)
exit $code
