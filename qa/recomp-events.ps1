param([Parameter(Mandatory)][string]$SdkFolder)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$dst=Join-Path $root 'tests/achievements/events'
New-Item -ItemType Directory -Force $dst | Out-Null
Copy-Item "$SdkFolder/mp4_achievements.dll" $dst
Copy-Item "$root/launcher/*.cs" $dst -Exclude Main.cs
Copy-Item "$root/launcher/compile.ps1","$root/launcher/Launcher.txt","$root/launcher/MP4.ico","$PSScriptRoot/RecompEvents.cs" $dst
& "$dst/compile.ps1" -Production
Copy-Item "$dst/bin/Online.dll","$dst/bin/Online.runtimeconfig.json" $dst
Push-Location $dst
try {
    function Invoke-EventProbe($job,$list,$log){
        $proc=[System.Diagnostics.ProcessStartInfo]::new('dotnet',"Online.dll $job")
        $proc.WorkingDirectory=$dst
        $proc.UseShellExecute=$false
        $proc.CreateNoWindow=$true
        [void]$proc.Environment.Remove('RL_SESSION')
        $proc.Environment['RL_ACH_TEST']=$list
        $proc.Environment['RL_ACH_TEST_LOG']=$log
        $child=[System.Diagnostics.Process]::Start($proc)
        $child.WaitForExit()
        if($child.ExitCode){throw "Failed $job"}
    }
    Invoke-EventProbe list '1' 'list.log'
    foreach($kind in 'standard','assisted','resume','card'){
        Invoke-EventProbe $kind '1' "$kind.log"
        $trace=Get-Content "$kind.log" -Raw
        if((($trace -match 'assisted_session') -ne ($kind -in 'assisted','resume')) -or
           (($trace -match 'Save loaded') -ne ($kind -in 'card','resume')) -or
           ($kind -eq 'standard' -and $trace -match 'From now on unlocks count as Casual')){
            throw "Unexpected SDK mode for $kind. $trace"
        }
    }
    "PASS normal, assisted, turn restore and memory card SDK signals"
    Invoke-EventProbe profile '1' 'profile.log'
    Copy-Item "$root/integrations/recomp/mario-party-4-pc.json" 'submission.json' -Force
    $list=Get-Content submission.json -Raw | ConvertFrom-Json
    $expected=(Get-Content draft.json -Raw | ConvertFrom-Json).achievements
    if($list.format -ne 1 -or $list.game -cne 'mario-party-4-pc' -or $list.source -cne 'events' -or
       $list.versions -ne '>=0.2.0' -or $list.achievements.Count -ne 75 -or $expected.Count -ne 75){
        throw 'Unexpected achievement catalog metadata'
    }
    $icons='trophy star crown medal award flag done skull ghost swords sword shield heart target crosshair bomb flame bolt timer hourglass fast slow gem coins key unlock secret map compass mountain steps castle anchor rocket car controller gamepad book music fish leaf bug sparkles magic gift dice together build sun moon endless'.Split(' ')
    $seen=@{}
    foreach($goal in $list.achievements){
        $match=@($expected | Where-Object event -CEQ $goal.event)
        $icon,$color=$goal.icon.Split(':')
        $kind=switch($goal.id){12{'progression'} 13{'win'} default{''}}
        if($match.Count -ne 1 -or $match[0].id -ne $goal.id -or $match[0].points -ne $goal.points -or
           $goal.points -notin 5,10,25,50 -or $seen.ContainsKey($goal.id) -or !$goal.title -or !$goal.description -or
           $goal.bonus -or [string]$goal.type -cne $kind -or $icon -cnotin $icons -or
           $color -cnotin 'gold','orange','red','pink','purple','blue','cyan','green','gray'){
            throw "Invalid entry $($goal.id) $($goal.event)"
        }
        $seen[$goal.id]=$true
    }
    "PASS submission metadata, icons, points, completion rules and 75 game event mappings"
    Invoke-EventProbe repeat 'submission.json' 'repeat.log'
    $repeat=Get-Content repeat.log -Raw
    $numbers=[regex]::Matches($repeat,'Unlocked #(\d+)') | ForEach-Object {$_.Groups[1].Value}
    if($repeat -match 'PROBLEM|already had' -or ($numbers -join ',') -ne '1,2,3'){throw $repeat}
    Invoke-EventProbe catalog 'submission.json' 'catalog.log'
    $catalog=Get-Content catalog.log -Raw
    if($catalog -match 'PROBLEM' -or ([regex]::Matches($catalog,'Unlocked #')).Count -ne $expected.Count){throw $catalog}
    $events=@(Get-Content profile.log|Where-Object {$_ -match 'Event "'})
    if($events.Count -ne 2 -or $events[0] -notmatch 'mp4_first_win.*already had' -or $events[1] -notmatch 'mp4_first_win' -or $events[1] -match 'already had'){throw (Get-Content profile.log -Raw)}
    "PASS $($expected.Count) SDK event IDs, profile isolation, prior and live unlocks, duplicate suppression and cumulative rewards"
}finally{Pop-Location}
