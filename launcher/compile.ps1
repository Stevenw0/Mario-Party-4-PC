param([switch]$Production)
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
Add-Type -Path "$PSHOME/Microsoft.CodeAnalysis.dll"
Add-Type -Path "$PSHOME/Microsoft.CodeAnalysis.CSharp.dll"
$refs = [System.Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
foreach($component in 'Microsoft.NETCore.App','Microsoft.WindowsDesktop.App'){
 $dir = Get-ChildItem "$env:ProgramFiles/dotnet/shared/$component" -Directory | Where-Object Name -Like '10.*' | Sort-Object {[version]$_.Name} -Descending | Select-Object -First 1
 Get-ChildItem $dir.FullName -Filter *.dll | ForEach-Object {
  try { [void][Reflection.AssemblyName]::GetAssemblyName($_.FullName);$refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($_.FullName)) } catch [System.BadImageFormatException] {}
 }
}
$trees=[System.Collections.Generic.List[Microsoft.CodeAnalysis.SyntaxTree]]::new()
$prefix=if($Production){""}else{"#define TRIAL`n"}
foreach($f in Get-ChildItem -Filter *.cs){$trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($prefix+[IO.File]::ReadAllText($f.FullName),$null,$f.Name))}
$options=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::ConsoleApplication)
$comp=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create("Online",$trees,$refs,$options)
$buffer=[IO.MemoryStream]::new()
$result=$comp.Emit($buffer)
$result.Diagnostics | Where-Object Severity -ne Hidden | ForEach-Object { $_.ToString() }
if(!$result.Success){throw "Compilation failed"}
[void][IO.Directory]::CreateDirectory("$PSScriptRoot/bin")
[IO.File]::WriteAllBytes("$PSScriptRoot/bin/Online.dll",$buffer.ToArray())
'{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.WindowsDesktop.App","version":"10.0.0"}}}' | Set-Content bin/Online.runtimeconfig.json -Encoding ascii

& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /target:winexe /platform:x64 /codepage:65001 /win32icon:MP4.ico /out:bin/MP4.exe /r:System.Windows.Forms.dll Launcher.txt
if($LASTEXITCODE){throw "Launcher build failed"}
