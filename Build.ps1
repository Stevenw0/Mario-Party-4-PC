param([switch]$Configure, [string]$PythonDirectory)
$ErrorActionPreference='Stop'
$vswhere="${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vs=& $vswhere -products '*' -version '[17,18)' -latest -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if(!$vs){throw 'Build Tools 2022 x64 absent'}
$oldCompilerOptions=$env:_CL_
$oldLink=$env:LINK
$old=$env:Path
Push-Location (Join-Path $PSScriptRoot 'partyboard')
try {
  $env:_CL_=($oldCompilerOptions+' /d1trimfile:"'+$PSScriptRoot+'\\"').Trim()
  # MSVC should record the symbol filename without the local checkout path.
  $env:LINK=($oldLink+' /PDBALTPATH:%_PDB%').Trim()
  if($PythonDirectory){
      $python=(Resolve-Path -LiteralPath $PythonDirectory).Path
      if(!(Test-Path -LiteralPath (Join-Path $python 'python.exe') -PathType Leaf)){throw 'PythonDirectory must contain python.exe'}
      $env:Path="$python;$old"
  }
  & python -c "import sys; sys.exit(sys.version_info.major != 3)"
  if($LASTEXITCODE){throw 'Install Python 3 on PATH or specify -PythonDirectory.'}
  $preset='windows-msvc-relwithdebinfo'
  $dev="call `"$vs\Common7\Tools\VsDevCmd.bat`" -arch=x64 -host_arch=x64 -no_logo"
  if($Configure -or !(Test-Path "build/$preset/build.ninja")){
      cmd.exe /d /c "$dev && cmake --preset $preset -DCMAKE_NINJA_FORCE_RESPONSE_FILE=ON"
      if($LASTEXITCODE){throw 'CMake configuration failed'}
  }
  cmd.exe /d /c "$dev && cmake --build --preset $preset --parallel 10 && cmake --install build/$preset"
  if($LASTEXITCODE){throw 'Build or local staging failed'}
} finally {Pop-Location; $env:Path=$old; $env:LINK=$oldLink; $env:_CL_=$oldCompilerOptions}
