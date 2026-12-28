$ErrorActionPreference="Stop"
$root=Join-Path $PSScriptRoot "../tests/upnp"
New-Item -ItemType Directory -Force "$root/stub" | Out-Null
Copy-Item "$PSScriptRoot/../launcher/*.cs" $root -Exclude Main.cs
Copy-Item "$PSScriptRoot/../launcher/compile.ps1","$PSScriptRoot/../launcher/Launcher.txt","$PSScriptRoot/../launcher/MP4.ico","$PSScriptRoot/TestBox.cs" $root
# Simulate the original Windows error without contacting a router.
$source=Get-Content "$root/Lease.cs" -Raw
$source.Replace("await Discover(search.Token)", "await Task.FromException<(IPAddress,IPAddress,Uri)>(new NotImplementedException())") | Set-Content "$root/Lease.cs"
Set-Content "$root/stub/partyboard.exe" "hash input only"
Push-Location $root
try {
    & ./compile.ps1 -Production
    dotnet ./bin/Online.dll
    if($LASTEXITCODE){throw "UPnP tests failed"}
} finally {Pop-Location}
