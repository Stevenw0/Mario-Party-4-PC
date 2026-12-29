#Requires -Version 7.0
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$work=Join-Path $root "tests/rebuild-$([Guid]::NewGuid().ToString('N'))"
$first=@{}
foreach($pass in 1,2){
    $dir=Join-Path $work "pass $pass"
    [void][IO.Directory]::CreateDirectory($dir)
    Copy-Item "$root/launcher/*.cs","$root/launcher/Launcher.txt","$root/launcher/MP4.ico","$root/launcher/compile.ps1" $dir
    & "$PSHOME/pwsh.exe" -NoProfile -File "$dir/compile.ps1" -Production | Out-Host
    if($LASTEXITCODE){throw "Build $pass failed"}
    foreach($name in 'MP4.exe','Online.dll','Online.runtimeconfig.json'){
        $hash=(Get-FileHash -LiteralPath "$dir/bin/$name").Hash
        if($pass -eq 1){$first[$name]=$hash}
        elseif($hash -ne $first[$name]){throw "Non-repeatable output: $name"}
        else {
            Write-Host "$hash  $name"
            if($env:GITHUB_STEP_SUMMARY){
                "    $hash  $name" | Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY
            }
        }
    }
}
Write-Host "PASS two isolated launcher builds in $work"
