# Build on Windows x64

Use PowerShell 7.6, Git, Visual Studio 2022 Build Tools with Desktop development with C++, CMake, Ninja, Python 3 and the .NET 10 Desktop Runtime x64. Start from the root of this repository in a short writable path. The launcher compiler uses the Roslyn libraries supplied with PowerShell.

The following commands fetch [PartyBoard](https://github.com/mariopartyrd/partyboard/tree/de89693fc3bf43a98848afa0dd3f94852097af0e). Its submodule references pin Aurora to `51797212b9283e91cc03c273854d63b2421d8490` and MusyX to `15e2d06dd0cde2ff0e22012d4e40b281b75a4c8c`. Apply each patch once in the order shown. Stop on any Git error. To check patch application in a temporary directory, run `python qa/check-patches.py partyboard` after initializing submodules.

```powershell
git clone https://github.com/mariopartyrd/partyboard.git partyboard
git -C partyboard checkout de89693fc3bf43a98848afa0dd3f94852097af0e
git -C partyboard submodule update --init --recursive
git -C partyboard apply ../patches/partyboard.patch
git -C partyboard apply ../patches/chaos.patch
git -C partyboard apply ../patches/rumble.patch
git -C partyboard apply ../patches/modes-ui.patch
git -C partyboard apply --ignore-space-change ../patches/graphics.patch
git -C partyboard apply --ignore-space-change ../patches/widescreen.patch
git -C partyboard apply --ignore-space-change ../patches/diagnostics.patch
git -C partyboard/extern/aurora apply ../../../patches/modes-card.patch
git -C partyboard/extern/musyx apply ../../../patches/musyx.patch
git -C partyboard apply --ignore-space-change ../patches/controls-audio.patch
git -C partyboard apply --ignore-space-change ../patches/selector.patch
git -C partyboard apply --ignore-space-change ../patches/turn-preview.patch
git -C partyboard apply --ignore-space-change ../patches/seat-control.patch
git -C partyboard apply --ignore-space-change ../patches/chaos-plus.patch
git -C partyboard apply --ignore-space-change ../patches/plus-ui.patch
git -C partyboard/extern/aurora apply --ignore-space-change ../../../patches/plus-card.patch
git -C partyboard apply --ignore-space-change ../patches/randomizer.patch
git -C partyboard/extern/aurora apply --ignore-space-change ../../../patches/random-card.patch
git -C partyboard apply --ignore-space-change ../patches/series.patch
git -C partyboard apply --ignore-space-change ../patches/quick.patch
git -C partyboard apply --ignore-space-change ../patches/packs.patch
git -C partyboard apply --ignore-space-change ../patches/europe.patch
git -C partyboard apply --ignore-space-change ../patches/board-stats.patch
git -C partyboard apply --ignore-space-change ../patches/bowser-sync.patch
git -C partyboard apply --ignore-space-change ../patches/boo-sync.patch
git -C partyboard apply --ignore-space-change ../patches/auto-wide.patch
git -C partyboard apply --ignore-space-change ../patches/wide-panels.patch
git -C partyboard/extern/aurora apply --ignore-space-change ../../../patches/quick-card.patch
git -C partyboard apply --ignore-space-change ../patches/quality.patch
git -C partyboard/extern/aurora apply --ignore-space-change ../../../patches/quality-aurora.patch
git -C partyboard apply --ignore-space-change ../patches/pal-titles.patch
git -C partyboard apply --ignore-space-change ../patches/ultrawide.patch
git -C partyboard apply --ignore-space-change ../patches/scene-edges.patch
git -C partyboard apply --ignore-space-change ../patches/wide-limits.patch
git -C partyboard apply --ignore-space-change ../patches/board-balloon-shop.patch
git -C partyboard apply --ignore-space-change ../patches/board-filter-fade.patch
git -C partyboard/extern/aurora apply --ignore-space-change ../../../patches/ultrawide-aurora.patch
git -C partyboard apply --ignore-space-change ../patches/ultimate.patch
git -C partyboard/extern/aurora apply --ignore-space-change ../../../patches/ultimate-card.patch
git -C partyboard apply --ignore-space-change ../patches/economy.patch
git -C partyboard/extern/aurora apply --ignore-space-change ../../../patches/economy-card.patch
git -C partyboard apply --ignore-space-change ../patches/advanced.patch
git -C partyboard/extern/aurora apply --ignore-space-change ../../../patches/advanced-card.patch
git -C partyboard apply --ignore-space-change ../patches/preferences.patch
git -C partyboard apply --ignore-space-change ../patches/native-menu-wide.patch
git -C partyboard apply --ignore-space-change ../patches/native-battle-selection.patch
git -C partyboard apply --ignore-space-change ../patches/native-story-region.patch
git -C partyboard/extern/aurora apply --ignore-space-change ../../../patches/preferences-aurora.patch
git -C partyboard/extern/aurora apply --ignore-space-change ../../../patches/native-frame-aurora.patch
git -C partyboard/extern/aurora apply --ignore-space-change ../../../patches/shared-ultimate-card.patch
git -C partyboard apply --ignore-space-change ../patches/native-presentation.patch
git -C partyboard apply --ignore-space-change ../patches/native-secondary-scenes.patch
git -C partyboard apply --ignore-space-change ../patches/restore-board-history.patch
git -C partyboard apply --ignore-space-change ../patches/movie-captions.patch
git -C partyboard apply --ignore-space-change ../patches/water-panels.patch
git -C partyboard apply --ignore-space-change ../patches/progress-session.patch
git -C partyboard apply --ignore-space-change ../patches/achievement-rounds.patch
git -C partyboard apply --ignore-space-change ../patches/achievement-actions.patch
git -C partyboard apply --ignore-space-change ../patches/achievement-board-events.patch
git -C partyboard apply --ignore-space-change ../patches/achievement-overlay.patch
git -C partyboard apply --ignore-space-change ../patches/public-ui.patch
git -C partyboard apply --ignore-space-change ../patches/online-result-save.patch
./Build.ps1 -Configure
./launcher/compile.ps1 -Production
```

The native install goes to `partyboard/build/install`. The launcher is in `launcher/bin`. For a custom Python installation, pass `-PythonDirectory` with the directory containing python.exe to Build.ps1.

## Package and test

From a new PowerShell session at the repository root, run the launcher tests and create a fresh local package.

```powershell
./qa/deck.ps1 -GameFolder (Resolve-Path partyboard/build/install).Path
./qa/rejoin8.ps1
python qa/check_progress.py partyboard/build/install
./windows/Package.ps1 -Version 0.2.0-local.1 -OutputDirectory D:\Builds
```

Open MP4.exe in the staged folder. Select your own USA or Europe Rev. 0 disc. See [manifest validation](RecompLauncher.md) for ZIP checks. The Windows build has been tested from a clean source checkout with locally cached dependencies. A first build that downloads every dependency still needs verification.

## Windows release checks

Run `./qa/rebuild-launcher.ps1` with PowerShell 7.6 and the x64 .NET 10 Desktop runtime.
The Windows workflow repeats this test on a fresh runner. It compares two builds of
the launcher from separate directories on the same machine. Toolchain, runtime,
source bytes and icon must match. This check does not build the native game.

Packaging checks the ZIP before assigning its final name. To check a local copy again,
run `./windows/Verify-Package.ps1 -Archive <path-to-zip>`. Compare the outer ZIP hash
with the release digest from an independent trusted source as well.

The seven DLL fingerprints in `windows/dependencies.sha256` record the public v0.1.1
Windows archive as a historical baseline. Matching it does not prove that the DLLs
are safe. A different compiler or dependency version can change a DLL. Review the
upstream source, build inputs and license before changing the baseline in a reviewed
commit. Do not copy new digests automatically from an unverified archive.

### Windows v0.2.0 release build

For the public package, build and test the [pinned achievement SDK](Achievements.md#Windows-development-build) first. Add `-AchievementsSdk tests/achievements/sdk-out` to the packaging command above to include the bridge and its notices. The package script uses the production launcher. Trial builds force Casual mode.

### Windows v0.1.4 release build

The updated native modules and executable use the same MSVC linker flags described below. The release launcher recognizes v0.1.3 and local progress build turn saves for the matching region.

### Windows v0.1.3 release build

The nine updated native DLLs use MSVC linker flags `/INCREMENTAL:NO` and
`/PDBALTPATH:<module>.pdb` to avoid publishing local symbol directories.
For Abseil, the build uses a temporary include directory ahead of the normal
headers with a copy of `absl/container/internal/raw_hash_set.h` prefixed by
`#line 1 "absl/container/internal/raw_hash_set.h"`. This keeps compiler
diagnostics relative to the source tree. No vendor DLLs are modified.
