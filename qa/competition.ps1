param([Parameter(Mandatory)][string]$GameFolder)
$ErrorActionPreference="Stop"
$root=Split-Path $PSScriptRoot
$dir=Join-Path $root ("tests/cup-"+[guid]::NewGuid().ToString("N").Substring(0,8))
$build="$dir/runtime"
$src=(Resolve-Path $GameFolder).Path
New-Item -ItemType Directory -Force $build,"$dir/Jeu/profile" | Out-Null
Write-Output $dir
Copy-Item "$src/*.exe","$src/*.dll" "$dir/Jeu"
Copy-Item "$src/res" "$dir/Jeu" -Recurse
New-Item -ItemType File "$dir/Jeu/portable.flag","$dir/Jeu/qa-cup.flag" | Out-Null
@{'backend.isoPath'=(Resolve-Path -LiteralPath $env:MP4_DISC).Path;'backend.skipPreLaunchUI'=$true;'backend.skipBootSequence'=$true;'backend.wasPresetChosen'=$true;'video.windowPreset'=1;'game.allowBackgroundInput'=$true;'game.pauseOnFocusLost'=$false;'audio.masterVolume'=0} | ConvertTo-Json | Set-Content "$dir/Jeu/profile/config.json"
Copy-Item "$root/launcher/*.cs" $build -Exclude Main.cs
Copy-Item "$root/launcher/compile.ps1","$root/launcher/Launcher.txt","$root/launcher/MP4.ico","$PSScriptRoot/CompetitionRun.cs" $build
$code=Get-Content "$build/DeckCompetition.cs" -Raw
if(!$code.Contains('cup.HumanMask.ToString()')){throw 'CPU override missing'}
$code.Replace('cup.HumanMask.ToString()','"0"') | Set-Content "$build/DeckCompetition.cs"
& "$build/compile.ps1" -Production
Copy-Item "$build/bin/Online.dll","$build/bin/Online.runtimeconfig.json" $dir
$env:SDL_AUDIO_DRIVER='dummy'
$env:SDL_WINDOW_ACTIVATE_WHEN_SHOWN='0'
foreach($kind in 1,0,2){
    for($round=0;$round -lt 10;$round++){
        $log="$dir/$kind-$round.log"
        $p=Start-Process dotnet -ArgumentList "Online.dll $kind $round" -WindowStyle Hidden -WorkingDirectory $dir -RedirectStandardOutput $log -RedirectStandardError "$log.err" -PassThru
        if(!$p.WaitForExit(180000)){$p.Kill($true);throw "timeout $log"}
        $p.WaitForExit()
        if($p.ExitCode -notin 0,10){throw "failed $log"}
        Select-String '^PASS' -Path $log | Select-Object -ExpandProperty Line
        if(!$p.ExitCode){break}
    }
    if($round -eq 10){throw 'Too many ties'}
}
