param([switch]$Production)
$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try {
Add-Type -Path "$PSHOME/Microsoft.CodeAnalysis.dll"
Add-Type -Path "$PSHOME/Microsoft.CodeAnalysis.CSharp.dll"
$refs = [System.Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
foreach($component in 'Microsoft.NETCore.App','Microsoft.WindowsDesktop.App'){
 $dir = Get-ChildItem "$env:ProgramFiles/dotnet/shared/$component" -Directory | Where-Object Name -Like '10.*' | Sort-Object {[version]$_.Name} -Descending | Select-Object -First 1
 Get-ChildItem $dir.FullName -Filter *.dll | Sort-Object Name -Culture en-US | ForEach-Object {
  try { [void][Reflection.AssemblyName]::GetAssemblyName($_.FullName);$refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($_.FullName)) } catch [System.BadImageFormatException] {}
 }
}
$trees=[System.Collections.Generic.List[Microsoft.CodeAnalysis.SyntaxTree]]::new()
$prefix=if($Production){""}else{"#define TRIAL`n"}
foreach($f in Get-ChildItem -Filter *.cs | Sort-Object Name -Culture en-US){$trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($prefix+[IO.File]::ReadAllText($f.FullName),$null,$f.Name))}
$options=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::ConsoleApplication)
$options=$options.WithDeterministic($true)
$comp=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create("Online",$trees,$refs,$options)
$buffer=[IO.MemoryStream]::new()
$result=$comp.Emit($buffer)
$result.Diagnostics | Where-Object Severity -ne Hidden | ForEach-Object { $_.ToString() }
if(!$result.Success){throw "Compilation failed"}
[void][IO.Directory]::CreateDirectory("$PSScriptRoot/bin")
[IO.File]::WriteAllBytes("$PSScriptRoot/bin/Online.dll",$buffer.ToArray())
'{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.WindowsDesktop.App","version":"10.0.0"}}}' | Set-Content bin/Online.runtimeconfig.json -Encoding ascii

# Compile the bootstrapper for .NET Framework so it can report a missing .NET 10 runtime.
$framework="$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319"
$refs.Clear()
foreach($dll in 'mscorlib','System','System.Windows.Forms'){
    $refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile("$framework/$dll.dll"))
}
$trees.Clear()
$trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText(
    [IO.File]::ReadAllText("$PSScriptRoot/Launcher.txt"),$null,'Launcher.txt'))
$options=$options.WithOutputKind([Microsoft.CodeAnalysis.OutputKind]::WindowsApplication).WithPlatform([Microsoft.CodeAnalysis.Platform]::X64)
$shim=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('MP4',$trees,$refs,$options)
$icon=[IO.File]::OpenRead("$PSScriptRoot/MP4.ico")
$exe=[IO.MemoryStream]::new()
try {
    $resources=$shim.CreateDefaultWin32Resources($true,$false,$null,$icon)
    $result=$shim.Emit($exe,$null,$null,$resources,$null,$null,[Threading.CancellationToken]::None)
    if(!$result.Success){throw "Launcher build failed: $($result.Diagnostics -join [Environment]::NewLine)"}
    [IO.File]::WriteAllBytes("$PSScriptRoot/bin/MP4.exe",$exe.ToArray())
} finally {
    $icon.Dispose()
    $exe.Dispose()
    if($resources){$resources.Dispose()}
}
} finally { Pop-Location }
