param([string]$GameFolder=(Join-Path $PSScriptRoot '../partyboard/build/install'),[switch]$InterruptTransfer)
$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot '../tests/deck-board'
New-Item -ItemType Directory -Force "$root/bin/Jeu/profile" | Out-Null
Copy-Item "$PSScriptRoot/../launcher/*.cs" $root -Exclude Main.cs
Copy-Item "$PSScriptRoot/../launcher/compile.ps1","$PSScriptRoot/../launcher/Launcher.txt","$PSScriptRoot/../launcher/MP4.ico","$PSScriptRoot/DeckTest.cs" $root
Copy-Item "$GameFolder/SDL3.dll" "$root/bin/Jeu"
Copy-Item "$env:WINDIR/System32/where.exe" "$root/bin/Jeu/partyboard.exe"
$room="$root/Room.cs"
(Get-Content $room -Raw).Replace('RunCore(OperatingSystem.IsLinux(),Play)','RunCore(OperatingSystem.IsLinux(),TestStart)') | Set-Content $room
if($InterruptTransfer){
    $transfer="$root/NetworkLobby.cs"
    $src=Get-Content $transfer -Raw
    $src=$src.Replace('async Task SendTurn(', 'bool interrupted; async Task SendTurn(')
    $src=$src.Replace('await stream.WriteAsync(initial,cancel);','if(!interrupted){interrupted=true;await stream.WriteAsync(initial.AsMemory(0,40),cancel);await peer.Link.CloseAsync(73,cancel);Console.WriteLine("Simulated interruption after 40 bytes");throw new EndOfStreamException();} await stream.WriteAsync(initial,cancel);')
    Set-Content $transfer $src
}
$path="$root/DeckSdl.cs"
$src=Get-Content $path -Raw
$src=$src.Replace('while(!exit){','ProbePad(); int frames=0; while(!exit){ if(++frames==3)Input("back"); if(frames==4)Input("ok"); if(frames>6)throw new Exception("Exit");')
Set-Content $path $src
Push-Location $root
$old=$env:SDL_VIDEO_DRIVER
try {
    & ./compile.ps1 -Production
    $env:SDL_VIDEO_DRIVER='dummy'
    dotnet ./bin/Online.dll
    if($LASTEXITCODE){throw "Deck tests failed"}
} finally { $env:SDL_VIDEO_DRIVER=$old; Pop-Location }
