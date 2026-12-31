# Achievements

Open F1 in a game started through MP4.exe and choose Achievements to see all 75 goals for the primary profile. The five tabs show progress for Boards, Story, Minigames, Chaos and Ultimate Chaos. The menu is read-only. Grey means Not earned, yellow means In progress, and green means Earned. Local tracking is on by default. Existing preferences are preserved.

The launcher supplies a temporary session snapshot under profile/Stats. Completed board results and Story gifts can refresh it while the game is open. In-game notifications follow the achievement toast setting. A standalone minigame reports its result when the game closes, so its unlock notice appears back in the launcher. Viewing the menu never submits an SDK event.

You can turn tracking off under Local statistics. Open My results → Achievements to see a profile's progress. The primary profile defaults to the first local human in controller order. Selecting a specific profile never redirects another player's result to it. Local histories stay separate. When launched through RecompLauncher, sharing defaults to on for the primary profile. Direct launches stay local. Change the RecompLauncher switch under My results → Achievements to opt out. Saved choices take precedence, including an off value saved by an older version. Trial builds request Casual mode.

These eight examples use stable IDs in the JSON export. The submission file below is authoritative for points. Local progress accepts all three board rulesets, including custom settings. Unlock All alone grants no progress. The first four goals use recorded minigame or competition results. Board rounds also contribute to wins and participation when game IDs are available. The last four use completed board results.

| ID | Points | Qualifies | Does not qualify |
|---|---:|---|---|
| mp4_first_win | 5 | One minigame victory | Draw |
| mp4_five_games | 5 | Five distinct minigames completed | Five plays of the same game |
| mp4_series_champion | 10 | Win a local competition | Win only the first round |
| mp4_hundred_coins | 10 | 100 recorded minigame coins combined | 99 coins |
| mp4_board_win | 10 | Finish first on a board | Second place |
| mp4_six_boards | 25 | Finish each of the six boards | Repeat a board and miss one |
| mp4_star_tycoon | 25 | Finish second with six stars including one handicap star | Finish with five including one handicap star |
| mp4_perfect_party | 25 | Five consecutive end-of-turn wins on one board, including team wins | Four wins, a tie and another win |

A neutral coin round neither advances nor resets a streak. A loss, draw, missing round or CPU replacement breaks it. Online results are filtered to local seats before assigning profiles. Board receipts are processed at game exit. Older receipts remain readable but cannot prove a handicap or streak. Interrupted sessions do not yet retain streak progress across restarts.

Run qa/deck.ps1 with a clean game folder to exercise the launcher. Before release, check native results on both regions, CPU takeover and return, online seat offsets, and checkpoint recovery. Use identical development binaries on both PCs.

## Windows development build

The local catalog currently evaluates all 73 base goals. Halfway and Superstars are calculated at 37 and 73 unique base goals respectively. Both thresholds have been tested with a synthetic profile. Per-profile exports include stable IDs. Receipts with seven round fields remain usable for streaks. The eighth field is the game number. Extended round records carry solo and Expert winner masks and four port-specific prizes. Battles are separate from regular rounds and do not break a streak. Ties for first do not count as a Battle win. The Battle pot is the sum of actual contributions. Minigame stars use the ceremony recipients, including shared awards. Unknown historical settings never prove a bonus-disabled game. Standings are sampled after payouts, with sole first and sole last calculated across all four players. Run qa/check_achievement_receipts.py in a Visual Studio Developer shell to check the native record writers. In local board history a positive game number marks a win, a negative number marks participation without a win.

Story results are marked separately. The five Story victories use the final board ranking before the host duel. Triple Bonus requires all three award types for the same human port, including shared awards. The Story ceremony overrides the Party bonus switch, so actual recipients determine credit. Story boards do not advance Party goals.

Story duel gifts are recorded separately from board results, even after resuming directly into a duel. Receiving a present triggers First Present. At the Castle Gates reads the five clear flags from one campaign at award time. Happy Birthday requires the final gift. Hard Mode Hero also checks all five flags and the campaign difficulty (2 or 3, excluding random). This trusts the campaign data in a resumed save. No progress is inferred from the collection menu or Unlock All. The four flags are stored per local profile in boards.json. Older histories default to no gift flags.

Board action receipts track human controller ports only. A new board clears uncommitted actions. These goals are evaluated on a completed Party board. A lamp must result in an actual paid star purchase on arrival for Express Delivery. A flashlight counts as a used item when it repels Boo. A bag must fill three free slots. Repeated Mega hits on one opponent count once per turn.

Ultimate Chaos checks the default Mushroom reward pool, without requiring the default quantity. Bowser events count on distinct turns of the active player. No Shopping Required needs a win, no completed shop purchase and a recorded turn for every turn of the game. Buying a star is allowed. Older or partial histories cannot establish a no-purchase run.

The six board-specific events require a single party. Ride pairs and different dolphin landing docks cannot carry over between boards. Goomba requires an unpaid star-bonus spin. Big Boo must deliver a star. The Bowser statue must destroy an item before the player wins.

Chaos tracks the order of successful Boo thefts by opponent. Random targets include the random menu choice. Wrong Target requires fourth place before the transfer. Rough Start requires an observed zero-star start, a single star earned and then lost to random Boo, and a win. Both automatic and interactive Fortune use net gains per event. Bankruptcy Simulator counts mandatory losses including Battle stakes, capped at available coins. Purchases, lottery entries and optional rides are excluded. Unbreakable requires a tracked start, three Expert CPU opponents on each player turn, a non-team win, at least one star earned before bonuses and no recorded star loss.

The optional [official SDK](https://github.com/elripalda/RecompAchievements/tree/ff8514904c3ef5ea7f914dc8f7b4b3f10e80c747) runs in the MP4 launcher. It receives achievements after results are persisted. Each ID is sent once per launcher session. An ID first reported as previously earned may be reported once more when earned live. Reloading a save does not reset this session state. Local results continue to accumulate on every play. The session can start without the DLL. In a Windows x64 Developer PowerShell, from the repository root, use a fresh SDK directory.

~~~powershell
git clone https://github.com/elripalda/RecompAchievements.git tests/achievements/sdk
git -C tests/achievements/sdk checkout --detach ff8514904c3ef5ea7f914dc8f7b4b3f10e80c747
$sdk = (Resolve-Path tests/achievements/sdk).Path
cmake -S integrations/recomp -B tests/achievements/native-sdk -G Ninja -DCMAKE_BUILD_TYPE=Release "-DSDK_ROOT=$sdk"
cmake --build tests/achievements/native-sdk
cmake --install tests/achievements/native-sdk --prefix tests/achievements/sdk-out
./qa/recomp-events.ps1 -SdkFolder tests/achievements/sdk-out
~~~

Use the normal Windows packaging command with the additional argument `-AchievementsSdk tests/achievements/sdk-out` to include mp4_achievements.dll and its three notices. The smoke test clears RL_SESSION in the child process. The test generates a local reference from the launcher and checks the actual submission file against it before running the SDK probes.

## RecompLauncher catalog

Use [mario-party-4-pc.json](../integrations/recomp/mario-party-4-pc.json) for the claimed project in [Developer Hub](https://recompstore.com/hub) → PC recomps → Achievements. This is a separate submission from a GitHub release. The project's installed ID is `mario-party-4-pc`. Do not use the older GitHub import ID. The English catalog uses built-in icons and the [event list format](https://github.com/elripalda/RecompAchievements/blob/main/docs/SPEC.md). Keep numeric IDs and event names stable, including gaps.

The proposed public range starts at 0.2.0. Test a draft against a matching build before publishing. Do not assume the public version filter matches a development prerelease. The local SDK probe bypasses the website, version filter and account.

| Milestone | Requirement |
|---|---|
| Beaten | At the Castle Gates (progression, 12) and Happy Birthday! (win, 13) |
| Mastered | All 75 achievements, including the two local milestones. No bonus exclusions. |
| Points | 17 × 5, 41 × 10, 12 × 25 and 5 × 50 for 1,045 total |

The catalog uses 10 points for former 15-point proposals and 25 for former 20-point proposals. Halfway to the Party awards 25 points and Superstars awards 50. The release build leaves normal play to the SDK. Unlock everything and turn restores mark the SDK session Casual. Online play uses the host’s effective settings. Loading a memory card signals a save load. Previously earned IDs are reported separately. Restart MP4.exe for a fresh session after assisted play. Ranked eligibility and live synchronization have not been verified.


The console probe sends every ID to check list spelling separately from the isolated profile test. That probe is not evidence that each gameplay requirement was met. Run qa/deck.ps1 without the SDK for the standalone path. Real account, ranked, interrupted-session progress and remote device testing are still pending.
