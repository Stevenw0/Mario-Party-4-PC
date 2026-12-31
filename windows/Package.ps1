#Requires -Version 7.0
param(
    [Parameter(Mandatory)][ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+(-[a-zA-Z0-9.-]+)?$')][string]$Version,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$AchievementsSdk,
    [string]$Runtime="$PSScriptRoot/../partyboard/build/install"
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$runtimePath=(Resolve-Path $Runtime).Path
$out=[IO.Directory]::CreateDirectory($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)).FullName
$name="Mario-Party-4-PC-v$Version-Windows-x64"
$stage=Join-Path $out $name
$zip="$stage.zip"
if((Test-Path $stage) -or (Test-Path $zip) -or (Test-Path "$zip.sha256")){throw 'Choose a new version or empty output directory.'}
& "$root/launcher/compile.ps1" -Production
New-Item -ItemType Directory -Path $stage | Out-Null
foreach($file in Get-Content "$PSScriptRoot/runtime-files.txt"){
    if($file -notmatch '^([\w.-]+\.dll|partyboard\.exe|res/(rml/)?[\w .-]+\.(ttf|otf|png|rcss))$'){throw "Unexpected file: $file"}
    $target=Join-Path "$stage/Jeu" $file
    [void][IO.Directory]::CreateDirectory((Split-Path $target))
    $source=if($file -eq 'res/icon.png'){"$root/launcher/public-icon.png"}else{"$runtimePath/$file"}
    Copy-Item -LiteralPath $source -Destination $target
}
New-Item -ItemType File -Path "$stage/Jeu/portable.flag" | Out-Null
foreach($file in 'MP4.exe','Online.dll','Online.runtimeconfig.json'){Copy-Item "$root/launcher/bin/$file" $stage}
foreach($file in 'LICENSE','THIRD_PARTY_NOTICES.md','START-HERE.txt','recomplauncher.json'){Copy-Item "$root/$file" $stage}
[void][IO.Directory]::CreateDirectory("$stage/licences")
Get-ChildItem "$root/licences" -File | Copy-Item -Destination "$stage/licences"
if($AchievementsSdk){
    Copy-Item -LiteralPath "$AchievementsSdk/mp4_achievements.dll" -Destination $stage
    foreach($notice in 'RecompAchievements.txt','RecompAchievements-cjson.txt','RecompAchievements-rcheevos.txt'){
        Copy-Item -LiteralPath "$AchievementsSdk/licences/$notice" -Destination "$stage/licences"
    }
}
Get-ChildItem $stage -File -Recurse | Sort-Object FullName | ForEach-Object {
    $relative=[IO.Path]::GetRelativePath($stage,$_.FullName).Replace('\','/')
    if($relative -ne 'SHA256.txt'){"$((Get-FileHash -LiteralPath $_.FullName).Hash.ToLowerInvariant())  $relative"}
} | Set-Content "$stage/SHA256.txt" -Encoding utf8NoBOM
$partial="$zip.partial"
if(Test-Path -LiteralPath $partial){throw 'An unfinished archive exists. Choose a clean output directory.'}
[IO.Compression.ZipFile]::CreateFromDirectory($stage,$partial)
& "$PSScriptRoot/Verify-Package.ps1" -Archive $partial
[IO.File]::Move($partial,$zip)
"$((Get-FileHash $zip).Hash.ToLowerInvariant())  $name.zip" | Set-Content "$zip.sha256" -Encoding ascii
Write-Output $stage
