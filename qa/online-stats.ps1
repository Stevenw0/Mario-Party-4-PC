param([int]$Game=408,[int]$Seats=2,[int]$Port=53979,[switch]$HostOnly)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$label="stats-"+[guid]::NewGuid().ToString("N").Substring(0,8)
$dir=Join-Path $root "tests/$label"
New-Item -ItemType Directory $dir | Out-Null
Write-Output $label
Copy-Item "$root/launcher/*.cs","$root/launcher/compile.ps1","$root/launcher/Launcher.txt","$root/launcher/MP4.ico","$PSScriptRoot/VerifyOnlineStats.cs" $dir
$trial=Get-Content "$dir/Main.cs" -Raw
$trial=$trial.Replace('var resume=Environment','var stats=group.Select((peer,i)=>Deck.TrackTrial(peer,i)).ToArray();var resume=Environment').Replace('try{await Task.WhenAll(jobs);}', 'try{await Task.WhenAll(jobs);foreach(var finish in stats)finish();}')
if(!$trial.Contains('Deck.TrackTrial(peer,i)') -or !$trial.Contains('foreach(var finish in stats)finish()')){throw 'Missing trial hooks'}
$trial | Set-Content "$dir/Main.cs"
$oldRunner=$env:MP_QA_RUNNER
Push-Location $root
try {
 & "$dir/compile.ps1"
 Set-Location $root
 $env:MP_QA_RUNNER="tests/$label/bin"
 $env:MP_TEST_HOST_ONLY=if($HostOnly){'1'}else{'0'}
 $env:MP_QA_BUILD='partyboard/build/local'
 $env:MP_QA_LANGUAGE='2'
 python qa/trial.py $label 2 $Port $Game $Seats
 if($LASTEXITCODE){throw "Check tests/online-$label/test.log"}
 "PASS local profiles in online minigame $Game"
}finally{$env:MP_QA_RUNNER=$oldRunner;Pop-Location}
