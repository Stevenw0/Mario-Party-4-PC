# Changelog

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
