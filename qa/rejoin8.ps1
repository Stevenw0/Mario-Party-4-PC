$ErrorActionPreference="Stop"
$root=Join-Path $PSScriptRoot "../tests/rejoin8"
New-Item -ItemType Directory -Force "$root/stub" | Out-Null
Copy-Item "$PSScriptRoot/../launcher/*.cs" $root -Exclude Main.cs
Copy-Item "$PSScriptRoot/../launcher/compile.ps1","$PSScriptRoot/../launcher/Launcher.txt","$PSScriptRoot/../launcher/MP4.ico","$PSScriptRoot/Rejoin8.cs" $root
Set-Content "$root/stub/partyboard.exe" "test fingerprint"
Push-Location $root
try {
    & ./compile.ps1
    dotnet ./bin/Online.dll
    if($LASTEXITCODE){throw "Rejoin tests failed"}
} finally {Pop-Location}
