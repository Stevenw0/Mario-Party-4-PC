<div align="center">

# 🎲 Mario Party 4 PC ⭐

![Windows x64](https://img.shields.io/badge/Windows-x64-2454bd) [![Windows v0.2.0](https://img.shields.io/badge/version-0.2.0-ffcf43)](CHANGELOG.md) [![MIT](https://img.shields.io/badge/license-MIT-158067)](LICENSE)

**6 boards · 60 minigames · 5 launcher languages · Up to 4 players**

An unofficial PC port built on [PartyBoard](https://github.com/mariopartyrd/partyboard). Play together on one PC or invite friends to a private room.

[📦 Download v0.2.0 for Windows x64](https://github.com/Stevenw0/Mario-Party-4-PC/releases/download/v0.2.0/Mario-Party-4-PC-v0.2.0-Windows-x64.zip) · [Release notes](https://github.com/Stevenw0/Mario-Party-4-PC/releases/tag/v0.2.0) · [🎮 Windows guide](docs/Windows.md) · [🛠️ Build instructions](docs/Compilation.md) · [📜 MIT License](LICENSE)

<a href="https://recomplauncher.com"><picture><source media="(prefers-color-scheme: dark)" srcset="https://recomplauncher.com/assets/press/launcher/badge-light.svg"><img alt="Get it on RecompLauncher" src="https://recomplauncher.com/assets/press/launcher/badge-dark.svg" height="48"></picture></a>

[RecompLauncher integration in testing](docs/RecompLauncher.md)

</div>

> [!IMPORTANT]
> **You must own Mario Party 4 for Nintendo GameCube and provide your own copy of the game.**
> No disc image is provided. Do not upload game files, disc images or download links to this project. Each PC needs an **ISO or CISO** image made from your own disc, even when joining someone else’s room.

![Windows launcher showing the six home screen tiles, from Local play to Settings](docs/accueil.png)

## 🏆 Windows v0.2.0

Press **F1 → Achievements** during play to check all 75 goals across five categories. Grey means **Not earned**, yellow means **In progress**, and green means **Earned**. Standalone minigame awards appear when you return to the launcher.

Local statistics are on by default for new profiles. Existing preferences are preserved. When launched through RecompLauncher, sharing defaults to on unless you have a saved preference. Direct launches stay local. Change sharing under **My results → Achievements → RecompLauncher**. The online catalog is under review and account sync is unverified. Local achievements work independently. [Read the achievement guide](docs/Achievements.md).

## ⭐ Highlights from v0.1.4

- **Unlock everything** is available in all modes under **Settings → General**. It is off by default. In an online room, only the host’s setting applies.
- **Ultimate Chaos** now shares progress across seeds on one memory card per disc region. You can still [open older saves](#progress-and-unlocks).
- **Online play** brings the launcher back when a guest disconnects. The host can [wait or continue with a CPU](#if-a-guest-disconnects). A new message identifies mismatched game builds.
- **Minigames** have improved widescreen water effects in *Cheep Cheep Sweep* and *Mario Medley*, separate shadows for each camera in *Paths of Peril*, and adjustments to pencil lines in *Trace Race*.

## 🚦 Which version should I use?

| Platform | Status |
| --- | --- |
| 🟢 **Windows x64** | [Download the ZIP](https://github.com/Stevenw0/Mario-Party-4-PC/releases/download/v0.2.0/Mario-Party-4-PC-v0.2.0-Windows-x64.zip) · [SHA-256 checksum](https://github.com/Stevenw0/Mario-Party-4-PC/releases/download/v0.2.0/Mario-Party-4-PC-v0.2.0-Windows-x64.zip.sha256) · [build from source](docs/Compilation.md). |
| 🟠 **Linux x86-64** | **Experimental and out of date.** The Linux port is still in early development. Older builds use a different network protocol. Crossplay with the current Windows build has yet to be verified. [Linux notes](linux/README.md) |

The Windows troubleshooting guide and historical test notes are in French.

> [!TIP]
> **Updating from a previous version?** Close the game and launcher, then back up `Jeu/profile`. Extract v0.2.0 into a new folder and copy your profile into its `Jeu` folder before starting `MP4.exe`. Use the same build on every PC in an online room.

## ⭐ Start here

1. Install **.NET Desktop Runtime 10 x64**. Extract the Windows ZIP to a folder you can write to, then run **`MP4.exe`**. Keep `Online.dll`, `Online.runtimeconfig.json` and the `Jeu` folder next to it. If you are upgrading, update any shortcuts that still point to `Online.exe`.
2. New installations start in English. Existing profiles keep their saved language. Open **Settings → General → Launcher language** and press left or right to [choose your language](#launcher-languages). The launcher remembers your choice.
3. Click **Select disc** in the top-left corner to open the Windows file dialog. Selecting a valid ISO or CISO here saves it immediately. To switch discs later, click the region in the same spot.
4. In **Settings → General**, check the region and choose **Game language** if your disc supports it. Select **Save changes**.
5. Open **Local play → Start game**. Choose your characters and board in the game.

**Using a controller?** Open **Settings → General → Game disc** to browse folders in the launcher. With a mouse or keyboard, **Game disc** opens the Windows dialog instead. **Browse folders** and **Disc path** are available for manual selection. Save any changes made in Settings.

**Controls and window size** — Open **Settings → Controllers → Button mapping** to customize keyboard or controller buttons. Game bindings are saved per port. Launcher controls are separate. New windowed setups start maximized. Choose a size under **Settings → Display → Window** to override it.

In **Settings**, expand a section and click a value or press A to open its list. Use arrows, the wheel or the D-pad to move, then confirm or press B to cancel. Left and right still adjust the selected setting directly when the list is closed.

## 🖥️ Widescreen and movies

Choose **Auto** for 16:9 or 16:10 framing in supported menus and scenes. Movies can retain their original framing, zoom in or fill the sides with a blurred background. Some scenes still use 4:3.

## RecompLauncher preview

With the [Windows integration](docs/RecompLauncher.md), **Play** opens the MP4 menu by default. Choose **Game → Start in → Local game** for direct play. The manifest has passed schema validation. Installation, updates and save restoration through RecompLauncher still need testing.

## Launcher languages

The Windows launcher supports all five languages with either disc. The setting changes the menus, help text and main room messages. Some technical errors may still appear in French or English.

| Language | Where to change it |
| --- | --- |
| 🇫🇷 Français | Paramètres → Général → Langue du lanceur |
| 🇬🇧 English | Settings → General → Launcher language |
| 🇩🇪 Deutsch | Einstellungen → Allgemein → Launcher-Sprache |
| 🇪🇸 Español | Ajustes → General → Idioma del lanzador |
| 🇮🇹 Italiano | Impostazioni → Generali → Lingua del launcher |

### Game languages and minigame titles

| Supported GameCube disc | Game ID | Game languages |
| --- | --- | --- |
| Europe · Revision 0 | `GMPP01` | English, French, German, Spanish, Italian |
| USA · Revision 0 | `GMPE01` | English |

On a **European disc**, the 60 minigame titles in the launcher follow whichever language setting you changed last.

- **Launcher language** changes the menus and titles while keeping the in-game text unchanged.
- **Game language** changes the in-game text and titles while keeping the menus unchanged.

For example, to use English menus with Spanish game text and titles, choose English for the launcher first, then select **Game language → Español** and save.

On a **US disc**, the game and minigame titles stay in English. The former French translation pack is no longer included.

## 🎉 Pick a tile

| Tile | What you can do |
| --- | --- |
| 🎲 **Local play** | Choose Classic, Chaos or Ultimate Chaos. Set the turn count and pace in any mode. |
| 🌐 **Online** | Host a private room, join friends or resume a board game from the start of a turn. |
| 🎮 **Minigames** | Jump straight into any of the 60 local minigames, save favorites and build playlists. |
| 🏆 **Competitions** | Play Marathon, Tournament or Sudden death on one PC. |
| 📊 **Statistics** | View local profiles, records, achievements and match history. |
| ⚙️ **Settings** | Adjust aspect ratio, resolution, anti-aliasing and audio. Choose GameCube, Xbox or PlayStation button icons and manage [mods](docs/Windows.md#mods). |

With a minigame highlighted, click **Start game**, press **F5** or use **Start** on the controller to launch a local round. Press **Enter** or **A** on the title first to configure players or host a room.

Navigate with the D-pad, left stick, arrow keys or mouse. Press **Enter** to confirm and **Esc** to go back. On the home screen, use **Tab** or the mouse wheel to cycle through all six tiles.

## 🎲 Choose your board rules

Open **Local play** or **Online → Host a room**. Select **Rules**, then pick a mode.

| Mode | What happens |
| --- | --- |
| ⭐ **Classic** | Keep the original board rules and player decisions. |
| 🎲 **Chaos** | Automate any of 24 interactions, including Boo thefts and the Goomba roulette. Choose the chance per event and how often the rules activate. |
| 🔥 **Ultimate Chaos** | Combine Chaos with custom space layouts, item pools, prices, starting inventory, board events, minigame filters and bonus stars. |

**Quick party** lets you choose 5–50 turns and a board pace in any mode. Minigames keep their normal speed. Previous Chaos+ and Custom settings now live under Chaos. Older Randomizer configurations keep their original settings when loaded.

### Progress and unlocks

**Settings → General → Unlock everything** temporarily opens all boards, minigames, CPU difficulties, music and gifts. It defaults to off. Switch it off and relaunch to see your earned unlocks again. If the host leaves it off, a guest who enabled it locally still plays with normal progression. Joining a room never changes the guest’s saved preference.

New Ultimate Chaos matches share one memory card per region across seeds. Each board save retains its original rules. Choose **Local play → Local memory cards** to reopen a saved seed or an older, separate card. Saving a new board in the same slot replaces that slot. Classic, Chaos and online turn checkpoints keep their existing storage.

### Try Ultimate Chaos

The default preset rolls a new seed at the start of each match. All 24 interactions are enabled. The seven ordinary space types have equal weight, with a limit of two identical spaces in a row. Minigame teams follow player colors.

- **Bowser Hell** — Open **Edit rules → Presets**. Bowser Hell gives eligible spaces an 80% chance of Bowser and 20% of Mushroom. Scripted spaces stay in place.
- **Magic Lamps** — Under **Mushroom spaces**, choose custom rewards. Set Magic Lamp to 1 and every other item to 0. Check the full-inventory setting before starting.
- **Share a setup** — Chaos and Ultimate Chaos each have five save slots. Export writes to `Jeu/profile/Presets/Share.mp4rules` and replaces any previous export. Place the shared file there on another PC and select **Import** in the matching mode.
- **Replay a setup** — Keep a fixed seed or choose a new one per game. Resuming a saved match keeps its rules and seed. Enable bonus stars in game to use the selected bonus categories.

## 🌐 Play with friends

Everyone needs **the same port version, disc region and game language**. Each player can choose a different **launcher language**. Use Windows on both PCs when testing this preview.

### Host or join a room

1. Open **Online → Host a room**. Set a name, a unique 8–16 character password, the number of PCs and the game. Select **Open room**. Share the password privately.
2. Open **Online → Join a room** on the other PCs. Local IPv4 discovery uses UDP 51905. For Internet play, use **Add friend IP** once with the host's public IPv4 or IPv4:port. The launcher saves up to 16 addresses locally and checks them while the browser is open. Update the entry if the IP changes.
3. Choose the room, enter its password and review the rules. The host checks seats and guests confirm. Choose the board in game. If Quick party is enabled, the host’s configured turn count applies.

Rooms are discovered directly, without a central directory. The host needs a reachable UDP game port (51904 by default). UPnP can request a temporary mapping. Manual forwarding may be needed. Discovery only works on networks allowing local broadcasts. Anyone who can reach the game port can request listing details. Use a fresh, hard-to-guess password for each session. For an unlisted room, use **Advanced settings → Private invite only**. Relays still use invitations.

### If a guest disconnects

The game pauses and the launcher shows **Wait for reconnection**. Play resumes automatically when the guest reconnects. During a board game, once the first turn has been confirmed, the host can also choose **Replace with CPU** when offered. A returning guest can take back control at the next turn boundary after synchronization.

### Resume a board game

**Save and leave** keeps the last confirmed start of a turn. You’ll replay any actions taken since then. The v0.1.4 release can load turn saves from the previous release for the same disc region. Older saves may lack recent minigame history, so future draws can differ.

To continue a saved match, open **Online → Resume**. Use the same nicknames and player count as before. [Room and save guide](docs/Windows.md#salon-privé-et-reprise)

## 🔍 Testing and troubleshooting

In v0.1.4, local network tests covered reconnection and continuing with a CPU after a guest left. Save tests verified two seeds and their turn numbers. A full restore through the in-game menus on the shared card still needs testing.

Earlier tests covered launching all 60 minigames in French and reading their titles in all five European languages. Two local Windows instances started a 20-turn Ultimate Chaos match, saved identical first-turn states and resumed successfully. A full 20-turn match on separate PCs remains unverified.

The intermittent missing line in *Trace Race* and black silhouettes in 4:3 in *Cheep Cheep Sweep* could not be reproduced consistently. If you see either issue, include your aspect ratio and internal resolution.

When reporting an issue, include the build, disc region, game language, board or minigame, and turn number. Press **F4** in-game to save a performance report. Keep invitations private and never attach game files.

[Test procedures](qa/README.md) · [Graphics benchmarks](qa/quality-results.csv) · [Previous releases and test history](docs/Historique.md)

## 🛠️ Development

[Build the Windows port](docs/Compilation.md) · [Contribute](CONTRIBUTING.md) · [Changes](CHANGELOG.md) · [Report a security issue](SECURITY.md)

The launcher source lives in [launcher](launcher/). The [native patches](patches/) apply to pinned PartyBoard, Aurora and MusyX revisions. The build guide includes their exact order and a local verification command.

## 📜 License and credits

Original code and documentation contributed to this project are available under the [MIT License](LICENSE). Include the copyright and license notices when redistributing copies or substantial portions of the software.

This port builds on [PartyBoard](https://github.com/mariopartyrd/partyboard), [Aurora](licences/aurora-LICENSE), [MusyX](licences/musyx-LICENSE) and [SDL3](licences/SDL3.txt). Third-party components retain [their respective licenses](licences/).

This is an independent fan project with no affiliation with Nintendo. Mario Party 4, its characters, trademarks and game content belong to their respective owners. The project’s MIT License does not cover these materials.

The Windows release uses the yellow four-pip die icon from the catalogue artwork.

[Third-party notices](THIRD_PARTY_NOTICES.md)
