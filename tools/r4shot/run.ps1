# Revisions R4: builds the client to a separate folder (the one in bin may be running from Visual Studio), builds the capture
# harness, and takes the screenshots. usage: run.ps1 <scales: 100,150> <parts: online, offline>
param([string[]]$Scales = @('150', '100'), [string[]]$Parts = @('online', 'offline'))
$root = "C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM"
$cb = "$env:LOCALAPPDATA\Temp\aperture-work\clientbuild-r4\"
$W = "$env:LOCALAPPDATA\Temp\aperture-work\r4shot"
$out = "$env:LOCALAPPDATA\Temp\aperture-work\r4out"
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" "$root\Aperture\Aperture.csproj" /t:Build /p:Configuration=Debug /p:OutDir=$cb /nologo /v:m /clp:ErrorsOnly
if ($LASTEXITCODE -ne 0) { "CLIENT BUILD FAILED"; exit 1 }
dotnet build "$root\tools\r4shot\R4Shot.csproj" -nologo -v q -o "$W\bin" | Select-String " error |Build succeeded"
Copy-Item "$cb*" "$W\bin" -Recurse -Force
foreach ($scale in $Scales) {
    foreach ($part in $Parts) {
        $p = Start-Process "$W\bin\R4Shot.exe" -ArgumentList $scale, "$out\scale-$scale", $part -PassThru
        $p.WaitForExit()
    }
    Get-Content "$out\scale-$scale\log.txt" | Select-String "CRASH|EXCEPTION"
}
"done"
