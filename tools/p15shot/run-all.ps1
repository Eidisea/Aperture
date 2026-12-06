$W = "$env:LOCALAPPDATA\Temp\aperture-work\p15shot"
$out = "$env:LOCALAPPDATA\Temp\aperture-work\p15out"
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" "C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture\Aperture.csproj" /t:Build /p:Configuration=Debug /nologo /v:q | Select-String "error"
Set-Location $W
dotnet build -nologo -v q -o bin | Select-String " error "
Copy-Item "C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture\bin\Debug\net472\*" "$W\bin" -Recurse -Force
$users = if ($args.Count -gt 0) { $args } else { @('manager2', 'lenslight.admin', 'manager') }
foreach ($scale in '150', '100') {
  foreach ($u in $users) {
    $p = Start-Process "$W\bin\P15Shot.exe" -ArgumentList $scale, "$out\scale-$scale", $u -PassThru
    $p.WaitForExit()
  }
}
"done"
