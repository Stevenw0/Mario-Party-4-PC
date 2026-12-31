#Requires -Version 7.0
param([Parameter(Mandatory)][string]$Archive)
$ErrorActionPreference='Stop'
$path=(Resolve-Path -LiteralPath $Archive).Path
$zip=[IO.Compression.ZipFile]::OpenRead($path)
try {
    $expected=@{}
    foreach($line in Get-Content -LiteralPath "$PSScriptRoot/dependencies.sha256"){
        if($line -cnotmatch '^([a-f0-9]{64})  (Jeu/[a-zA-Z0-9_.-]+\.dll)$'){throw "Invalid baseline: $line"}
        $expected.Add($Matches[2],$Matches[1])
    }
    if($expected.Count -ne 7){throw 'Incomplete dependency baseline'}
    $files=@{}
    $manifest=$zip.GetEntry('SHA256.txt')
    if(!$manifest){throw 'Missing SHA256.txt'}
    $reader=[IO.StreamReader]::new($manifest.Open())
    try {
        while($null -ne ($line=$reader.ReadLine())){
            if($line -cnotmatch '^([a-f0-9]{64})  (.+)$'){throw 'Invalid SHA256.txt'}
            $files.Add($Matches[2],$Matches[1])
        }
    } finally {$reader.Dispose()}
    $allowed=@('MP4.exe','Online.dll','Online.runtimeconfig.json','LICENSE','THIRD_PARTY_NOTICES.md','START-HERE.txt','recomplauncher.json','Jeu/portable.flag')
    $allowed+=Get-Content "$PSScriptRoot/runtime-files.txt" | ForEach-Object {"Jeu/$_"}
    $allowed+=Get-ChildItem "$PSScriptRoot/../licences" -File | ForEach-Object {"licences/$($_.Name)"}
    if($zip.GetEntry('mp4_achievements.dll')){
        $allowed+=@('mp4_achievements.dll','licences/RecompAchievements.txt','licences/RecompAchievements-cjson.txt','licences/RecompAchievements-rcheevos.txt')
    }
    if(Compare-Object $allowed @($zip.Entries.FullName | Where-Object {$_ -cne 'SHA256.txt'}) -CaseSensitive){throw 'Unexpected ZIP inventory'}
    if($zip.Entries.Count -ne $allowed.Count+1 -or $files.Count -ne $allowed.Count){throw 'Incorrect entry count'}
    foreach($name in $allowed){
        $stream=$zip.GetEntry($name).Open()
        try {$digest=(Get-FileHash -InputStream $stream).Hash} finally {$stream.Dispose()}
        if($digest -ne $files[$name]){throw "Checksum mismatch: $name"}
        if($name -in 'Jeu/bootDll.dll','Jeu/dol.dll'){
            $reader=[IO.BinaryReader]::new($zip.GetEntry($name).Open())
            try {
                $binary=[Text.Encoding]::ASCII.GetString($reader.ReadBytes([int]$zip.GetEntry($name).Length))
                if($binary -cmatch '(PB_CLIP|PB_LAST|PB_QA_LIMIT|PB_TIMING_TEST|av\.csv|restored\.bin)\x00'){
                    throw "Test instrumentation in $name"
                }
            } finally {$reader.Dispose()}
        }
        if($expected.ContainsKey($name)){
            if($digest -ne $expected[$name]){throw "Dependency changed since baseline, review required: $name"}
            $expected.Remove($name)
        }
    }
    if($expected.Count){throw 'Missing dependency'}
    Write-Host "PASS $($allowed.Count) files and 7 dependency hashes"
} finally {$zip.Dispose()}
