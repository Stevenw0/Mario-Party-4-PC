# Contributing to Mario Party 4 PC

Start with the [Windows build guide](docs/Compilation.md). Use a topic branch and keep changes focused on one issue.

## Report a problem

Include the build, disc region and revision, language, rules, player count and steps to reproduce. For a graphical issue, include the GPU, aspect ratio and internal scale. For a network issue, describe which player hosted and what happened on each PC. Redact invitations, usernames, addresses and local paths. Follow [SECURITY.md](SECURITY.md) for private reports.

## Prepare a change

* Edit launcher code in `launcher/`. Check English, German, French, Spanish and Italian for UI changes.
* For native changes, add a focused patch under `patches/` and insert its command in [the build guide](docs/Compilation.md). Run `python qa/check-patches.py partyboard`.
* Run `./qa/deck.ps1 -GameFolder (Resolve-Path partyboard/build/install).Path` for launcher changes. Check menu navigation with a controller and keyboard.
* For gameplay or network changes, include the boards, minigames, modes and number of PCs tested. Mark any untested paths.
* For packaging changes, follow the [RecompLauncher checks](docs/RecompLauncher.md).

Submit source changes and the test results. Keep disc images, extracted game content, generated builds, keys, saves and personal settings out of commits. Include the origin and license for new dependencies. Original contributions follow the [MIT license](LICENSE).
