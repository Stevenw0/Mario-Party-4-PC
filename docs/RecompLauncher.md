# RecompLauncher for Windows x64

This is a local integration build. Install .NET 10 Desktop Runtime x64.
Use a writable folder with a short path, such as D:\Games\MP4. Keep the whole ZIP together when extracting.
Supply your own Mario Party 4 GameCube ISO or CISO, USA GMPE01 or Europe GMPP01, revision 0.
MP4 checks the disc header and revision. No full-disc checksums are declared.

## Launch choices

RecompLauncher opens the MP4 menu by default. Choose **Game → Start in → Local game** to go straight into the game. With manual launch options, append `--direct` to the managed command or run `MP4.exe --play` with a saved disc.

- Run MP4.exe without arguments for the usual menu.
- Run `MP4.exe --play --game "D:\Games\My disc.ciso"` for local play. Omit --game to reuse a saved disc.
- Add `--menu` to open MP4 with that disc for private rooms, controller mapping or minigames.
- In RecompLauncher builds with developer tools, use Settings → Developers → Add a build and select the extracted folder containing MP4.exe. Review the Developer tab, choose your disc, and press Play. Adding a project URL is a separate catalogue feature.

Explicit options persist in the local profile. Leave choices at MP4 setting or Last used to reuse the current settings.
Rules select a family for a new game. To resume an existing Ultimate Chaos card, use the MP4 menu.
The language option changes European game text only. The MP4 interface has its own language setting.

The package uses Jeu/portable.flag and Jeu/profile. The manifest lists memory cards, saved turns,
competition progress, statistics, presets and rule state. It excludes disc paths, friend addresses,
logs, bindings and shader caches from save backups. Keep the order of the saves array stable for restores.
The Mods button points to Jeu/Mods. The ZIP does not include player data.

## Package and validate

After Build.ps1 has staged the native runtime in partyboard/build/install, run PowerShell 7 from the repository root.
Choose a fresh version or output directory. Review windows/runtime-files.txt whenever native dependencies change.

```powershell
./windows/Package.ps1 -Version 0.1.1-local.1 -OutputDirectory D:\Builds
python -m pip install jsonschema
curl.exe -fsSL https://raw.githubusercontent.com/elripalda/RecompLauncher/main/docs/recomplauncher.schema.json -o D:\Builds\schema.json
python qa/check-recomplauncher.py D:\Builds\Mario-Party-4-PC-v0.1.1-local.1-Windows-x64.zip D:\Builds\schema.json --public
./qa/deck.ps1 -GameFolder (Resolve-Path partyboard/build/install).Path
```

Use `python qa/check-patches.py partyboard` to replay the patch list in a disposable checkout.
The optional `--public` check reports embedded Windows user, workspace and debug paths.
For preview 2, this strict check reports two prebuilt dependencies. The DXIL library includes a vendor symbol path and nod includes Rust registry paths. Compare each file byte for byte with the corresponding dependency before distributing a new build. Review any new path separately. A passing scan does not establish redistribution rights or rule out all sensitive data.

Test both disc regions and the menu on a clean extraction. Check backup and restore on disposable saves.
Never re-zip a folder after playing. Use the generated archive and its companion SHA-256 file.
See the [developer guide](https://github.com/elripalda/RecompLauncher/blob/main/docs/DEVELOPERS.md).

## Achievements in v0.2.0

RecompLauncher sessions default to sharing unless a preference is already saved. Direct launches stay local. Change this setting under My results > Achievements > RecompLauncher. Only the primary profile reports events. [Catalog and SDK checks](Achievements.md) cover local tests. Website approval and account synchronization are separate from the GitHub release.
