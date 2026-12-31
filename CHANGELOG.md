# Changelog

## 0.2.0 (Windows x64)

* Track 75 local achievements in five languages across Boards, Story, Minigames, Chaos and Ultimate Chaos. Check progress in F1 → Achievements or My results → Achievements.
* Show grey, yellow and green status labels and notifications. Standalone minigames report their awards when the launcher returns.
* Turn on local statistics by default for new profiles. Existing choices and profile histories are preserved.
* Include the optional RecompAchievements SDK. Sharing defaults to on when launched through RecompLauncher. Saved preferences take priority. Standalone play stays local. Normal play no longer forces Casual mode. Unlock everything and restored turns still mark a session Casual.
* The RecompLauncher catalog is under review. Live account synchronization and Ranked eligibility are unverified.

## 0.2.0-dev.2 (Windows x64 preview)

* Open F1 → Achievements for a read-only view of the primary profile's 75 goals in five categories and five languages.
* Distinguish Not earned, In progress and Earned with grey, yellow and green labels.
* Show achievement notifications in game for received results and in the launcher after standalone minigames.
* Enable local tracking by default while preserving saved preferences. RecompLauncher sharing remains optional and disabled by default.

## 0.2.0-dev.1 (Windows x64 preview)

* Track 73 gameplay achievements and two milestones per local profile in five languages. Halfway to the Party requires 37 base achievements and Superstars requires all 73.
* View progress under My results → Achievements. Sharing through RecompLauncher is optional and off by default. This preview uses Casual mode.
* Repeated wins still advance local totals. The launcher suppresses duplicate SDK events within a session.
* See [achievement testing and limitations](docs/Achievements.md) before testing.

## 0.1.4

* Turn on **Settings → General → Unlock everything** to access boards, minigames, gifts, music and CPU difficulties. The option defaults to off. Online, the host decides for the session.
* Ultimate Chaos now shares one memory card per region across new seeds. Open older cards from **Local play → Local memory cards**. Saving over an existing slot replaces its board.
* Improved the pause and CPU replacement flow when a guest leaves. The launcher now explains when two game builds differ.
* Corrected widescreen water projections in Cheep Cheep Sweep and Mario Medley, isolated player shadows in Paths of Peril and adjusted pencil rendering in Trace Race.

## 0.1.3

* Native 16:9 and 16:10 framing in supported menus, story scenes and transitions.
* Original, zoom and blurred side treatments for movies. Intro captions handle skipped frames.
* Corrected water reflections in two split-screen minigames.
* Online turn saves preserve recent minigames and use saved state for board draws after a reload.
* Windows preview. Two-machine online play and visual MSAA 4× checks remain pending.

## 0.1.2

* Windows package verification, dependency checks and launcher build audit.

## 0.1.1

* RecompLauncher opens the MP4 menu by default. Local game remains available under Start in.

## 0.1.0

* RecompLauncher manifest for Windows x64 with local play and MP4 menu entry points.
* Direct launch through `MP4.exe --play`, with an optional ISO or CISO path.
* Seven settings covering launch destination, board rules, game language, internal resolution, fullscreen, VSync and FXAA.
* Save paths for memory cards, turn saves, competitions, statistics and rule presets.
* Windows packaging with a runtime file list, SHA-256 checksums and manifest validation.
* Public Windows builds use Inter for native menus and a four-pip die for the application icons.

## Earlier Windows previews

* Classic, Chaos and Ultimate Chaos board rules, configurable item pools and custom presets.
* Private online rooms, local discovery and turn saves.
* Five launcher languages and European disc language selection.
* Controller mapping, window sizing, minigame selection and local competitions.

See [historical release notes](docs/Historique.md) for previous test results and limitations.
