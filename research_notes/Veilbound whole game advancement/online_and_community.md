# Online and community: dailies, boards, seeds, ghosts, replays, co-op, spectators, cheating, privacy

Researched 2026-12-24. How to read the notes:
- **[snippet]** = the page itself was not opened; the claim rests on a search result only.
- **[opinion]** = a player, forum or commentary, not a developer or a measurement.
- **[code]** = read in our own repo today (read only; nothing was run).
- **[Steam]** = the public global achievement percentages, read on 2026-12-24 from `api.steampowered.com`. They are shares of *all owners who have stats*, not of active players, they include people who used unlock tools, and one achievement is only a rough sign of how many people use a mode.
- Effort sizes are my own estimates, not sourced.

## 1. How many players use a daily run, and does it keep them?

### Takeaway
A daily is cheap once a game is seeded, and it is loved by a minority. In most games with usable numbers about a fifth to a quarter of owners ever try or finish one. Real goals differ a lot: 23.8 % have *won* a daily in Slay the Spire, but only about 2 to 12 % reached the first score goal in the two Monster Train games. It is a good extra, not a retention engine that a small game can lean on.

### Cited Findings
- Dead Cells: 23.2 % of owners have completed one daily run, while 72.7 % have the scoring rune (internal name `EXPLO_GETRUNE_SCORING`) — [Steam](https://api.steampowered.com/ISteamUserStats/GetGlobalAchievementPercentagesForApp/v2/?gameid=588650). That rune, the Challenger Rune, is what unlocks the mode — [Dead Cells wiki](https://deadcells.wiki.gg/wiki/Daily_Challenge). (That the internal name is this rune is my reading.)
- Monster Train 1: 23.3 % started a daily, 11.7 / 7.4 / 3.6 % reached its three score tiers, while 81.2 % beat the level 8 boss — [Steam](https://api.steampowered.com/ISteamUserStats/GetGlobalAchievementPercentagesForApp/v2/?gameid=1102190). The first is "start a daily", the tiers are 30,000 / 40,000 / 50,000 points — [achievement lists, snippet](https://www.exophase.com/game/monster-train-steam/prices/).
- Monster Train 2: 2.4 % reached the daily score goal against 74.6 % who won a run — [Steam](https://api.steampowered.com/ISteamUserStats/GetGlobalAchievementPercentagesForApp/v2/?gameid=2742830).
- Slay the Spire 1: 23.8 % have won a Daily Climb ("My Lucky Day"), against 55.9 % who won with the first hero — [Steam](https://steamcommunity.com/stats/646570/achievements/).
- Crypt of the NecroDancer: only 1.8 % completed a daily ("Carpe Diem") — [Steam](https://steamcommunity.com/stats/247080/achievements/).
- Risk of Rain 2: 19.3 % completed a Prismatic Trial, its seeded time trial — [Steam](https://api.steampowered.com/ISteamUserStats/GetGlobalAchievementPercentagesForApp/v2/?gameid=632360).
- The Binding of Isaac: Rebirth: 5.9 % took part in 31 dailies, 6.3 % finished 7, 6.0 % won 5 in a row — [Steam](https://api.steampowered.com/ISteamUserStats/GetGlobalAchievementPercentagesForApp/v2/?gameid=250900); the ids 325, 354 and 336 are named on the [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements).
- Dead Cells had about 7,000 daily runs a day when its developer was interviewed — [Game Developer, "The 24-Hour Ticket"](https://gamedeveloper.com/design/the-24-hour-ticket-examining-daily-runs-).
- Caveblazers' daily was working after one weekend, and its developer called it one of the easiest big features; use fell very little from day to day — [same article](https://gamedeveloper.com/design/the-24-hour-ticket-examining-daily-runs-).
- For some OlliOlli players the daily became the whole game, says its developer; his "two hours each day" is an example of what one could do, not a measurement — [same article](https://gamedeveloper.com/design/the-24-hour-ticket-examining-daily-runs-).

### Inferences
- In Dead Cells roughly one in three of those who *could* play the daily ever finished one (23.2 / 72.7). Expect the same or less from us.
- With 50 players, a daily board will often hold 0 to 5 names. **An empty board is our main design problem, not cheating.** Everything on it must also be fun for the only person there.

### Gaps
- No developer has published a clean "daily players come back X % more often" comparison that I could find. Claims that dailies raise retention are design opinion.
- Hades has no achievement that measures this.

## 2. Rules of a good daily: attempts, score, length, reset

### Takeaway
There are two respected schools: one try (tension) and many tries (friendlier). The best answer for a small game is both: the first try is ranked, practice afterwards is free. Isaac does exactly this, and Dead Cells had a separate first-run board.

### Cited Findings
- Spelunky: one life, one entry a day. The writer says the fear of losing the day changes how people play and that friends' boards and shared videos turned a solo game into a social one — [Game Developer](https://gamedeveloper.com/design/the-understated-genius-of-the-i-spelunky-i-daily-challenge). [opinion]
- Isaac: one attempt; leaving ends it; off with mods or console; all unlocks are available to everybody; then an unscored practice copy that can be repeated — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Daily_Challenges).
- Isaac's score has explained parts: floor bonus up to 20,000, exploration, pickups, and penalties for hits, time and items — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Daily_Challenges).
- Dead Cells: 4:30 minutes, many tries, points per kill, elites worth 5 times, the boss 270; assist-mode runs are not posted — [wiki](https://deadcells.wiki.gg/wiki/Daily_Challenge). Its rewards come at the 1st, 5th and 10th completion and the days need not follow each other — [same page](https://deadcells.wiki.gg/wiki/Daily_Challenge). At launch it had a second board for first runs only — [PC Gamer](https://www.pcgamer.com/dead-cells-adds-daily-challenge-mode).
- Its developer's reason: one try raises the stakes, many tries are more welcoming, but a player who has memorised the map from a video has an unfair edge — [Game Developer](https://gamedeveloper.com/design/the-24-hour-ticket-examining-daily-runs-).
- OlliOlli: free practice first, then one attempt that counts — [same article](https://gamedeveloper.com/design/the-24-hour-ticket-examining-daily-runs-).
- Slay the Spire 1: same seed plus three modifiers — [wiki](https://slaythespire.wiki.gg/wiki/Daily_Climb).
- **Slay the Spire 2 threw away points in 2026.** Its board now sorts by win, then number of badges, then time. It showed friends only at first; a global rank view came back with the June 2026 update (v0.107.1) — [patch v0.103.0, 10 April 2026](https://patched.gg/games/slay-the-spire-2/beta-patch-notes-v01030). Badges are small per-run achievements such as a boss without losing health — [PCGamesN](https://www.pcgamesn.com/slay-the-spire-2/patch-notes-badges).
- Risk of Rain 2 uses a longer window: two stages, fixed seed, everything unlocked, no mods, a new seed every 72 hours — [guide, snippet](https://rogueranker.com/prismatic-trial-ror2/).
- Halls of Torment chose **weekly**: same hall, mode and artifacts for all, one score list; it reset its boards when the scoring changed — [patch notes](https://patchbot.io/games/halls-of-torment/articles/1891-hot-update-archives-release).
- Nuclear Throne has both: one try a day, and a weekly with a fixed loadout that runs Monday to Sunday — [fan site, snippet](https://idntg.pages.dev/dailies).

### Inferences
- A **weekly** suits few players: seven days gather more names on one board, and it does not ask a pupil to come back every day.
- "Win, then badges, then time" beats our formula. Ours is `floor*500 + rooms*120 + kills*35 + items*150 + 2000 for a win` [code: `backend/src/index.js`]: it rewards clearing everything and hoarding, and it says nothing about playing well. Since endless floors keep adding points, a long safe run also always beats a clean one.

### Gaps
- I did not find Derek Yu's own reasoning for one attempt; the Spelunky points are from a journalist.

## 3. Leaderboards: do they motivate?

### Takeaway
The popular advice "show the player their neighbours instead of the top 10" has weak evidence behind it. Studies disagree. Friends, own best, and "you were better than X %" are safer bets than either.

### Cited Findings
- 4,553 new players of a citizen-science game: 8.6 % came back with no board, 7.3 % with a top-5 board, 5.6 % with a neighbour board. **None of these differences was significant.** The authors advise against paying for a relative board without a proven gain — [Pedersen et al.](https://arxiv.org/pdf/1707.03704). Limits: three six-hour windows on different days, not a random split, and only 554 of the players saw the neighbour board. The top-5 board kept slightly more players inside the levels, also without significance.
- Low scorers were often demotivated in one qualitative study, but in an image-tagging experiment low ranks tried harder and high ranks became lazy — [overview](https://pmc.ncbi.nlm.nih.gov/articles/PMC8916940) and [Internet Research 2021](https://emerald.com/insight/content/doi/10.1108/INTR-12-2021-0897). [snippet]
- Opus Magnum shows a histogram for each of three values, so hardly anyone is best or worst at all of them — [article on its records, snippet](https://biggieblog.com/tracking-the-global-opus-magnum-records/).
- Spelunky players added each other on Steam just to fill their daily board — [Game Developer](https://gamedeveloper.com/design/the-understated-genius-of-the-i-spelunky-i-daily-challenge).
- Cogmind's developer saw names being faked and one person taking several places while boards were sorted by name; he moved to a player id — [Grid Sage Games 2019](https://www.gridsagegames.com/blog/2019/12/leaderboards-player-stats-old-way/). He resets boards with each release rather than by date — [IndieDB copy, snippet](https://www.indiedb.com/games/cogmind/news/leaderboards-and-player-stats-the-old-way).
- Slay the Spire 2 also keeps beta and main boards apart because the rules differ — [patch notes](https://patched.gg/games/slay-the-spire-2/beta-patch-notes-v01030).

### Inferences
- Our standard board has no version. After every balance change old scores stay on top although the game is now different. Store `GameVersion` or `Season` with each run and show the current season first.
- A **group code** ("class board": anyone with the code is on it) does what friends lists do, without friend requests, contacts or a Steam link. That fits a school very well.

## 4. Cheating: what works at our size?

### Takeaway
Even studios with millions of sales did not solve it. Slay the Spire 2 fell back to friends-only boards for about two months and says it cannot prevent maximum scores; Monster Train 2 bans with automatic checks plus manual review; Megabonk had to wipe its boards. For us: cheap server rules, a run ticket, an admin "hide" switch, and small boards. Full replay checking is not worth it.

### Cited Findings
- Slay the Spire 2 players saw scores up to about 2 billion; [Steam forum](https://steamcommunity.com/app/2868840/discussions/0/798966745989725135/) [opinion]. The developer's own notes of April 2026 say that without invasive anti-cheat they cannot stop people from sending the maximum score — [official notes, v0.103.2, read through Steam's news feed](https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=2868840&count=60&feeds=steam_community_announcements).
- Slay the Spire 1 had fake scores in the millions as well — [Steam forum, snippet](https://steamcommunity.com/app/646570/discussions/0/4337608650577897594).
- Monster Train 2: a developer says several automatic layers ban some cheaters and put others in a queue for review, partly by hand; bans are permanent, and F8 in the game is the quickest way to report someone — [Steam forum](https://steamcommunity.com/app/2742830/discussions/0/599653921546424791). So reports help, but they come on top of automatic checks.
- Megabonk (October 2025) wiped its boards, then brought them back within days with a secured backend and a permanent ban list; only the "all leaderboards" view stayed away — [wiki, snippet](https://megabonk.wiki/wiki/V1.0.12); reported by [PC Gamer](https://www.pcgamer.com/games/roguelike/after-cheaters-broke-steams-most-popular-roguelikes-leaderboards-its-dev-issued-a-fix-and-a-warning-cheaters-you-better-watch-your-ass-or-im-clapping-your-cheeks-back-to-the-shadow-realm-where-you-belong) (only the start could be read).
- Isaac's official board is so unreliable that a fan site filters it — [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Daily_Challenges); some honest players were removed by it — [Steam forum, snippet](https://steamcommunity.com/app/250900/discussions/0/451850213949719485). [opinion]
- A secret key inside the client can be pulled out — [InformIT](https://informit.com/articles/article.aspx?p=377318), [example with a hooked app](https://dev.to/pcktm/always-winning-at-juwenalia-hacking-rewards-from-the-festival-apps-mini-games-ngm). [snippets]
- A server-signed token with time and a one-time number protects against repeated or invented submissions without a secret in the client — [DEV article, snippet](https://dev.to/raxxostudios/how-i-built-an-anti-cheat-system-for-a-css-game-3hm1).
- Even replays are no proof: Trackmania records were cheated for years by recording at a slower game speed; it was caught by statistics on the inputs — [PC Gamer, snippet](https://www.pcgamer.com/cheating-allegations-catch-up-with-some-of-trackmanias-fastest-drivers).

### What our own backend does today [code: `backend/src/index.js`, `backend/src/daily.js`, `scripts/systems/DatabaseManager.cs`, `CloudApiClient.cs`]
Good: the server computes the score itself, checks seed, hero and difficulty of the daily, has simple limits on time and kills, and a rejected run leaves the queue.

Weak points, found by reading only (not reproduced):
1. **The same run can be stored twice.** The client gives up after 3 seconds and queues the run; if the server had already saved it, the queue sends it again. There is no run id, so the server cannot notice. `TotalRuns` and `TotalKills` then count twice too. Fix: a client-made `RunId` with a unique index and `INSERT OR IGNORE`.
2. **The daily can be tried without limit** and the board shows the best try. The game nowhere says so.
3. **Tomorrow's seed is known today.** It is a public formula from the date, and the game takes "today" from the PC clock, so anyone can practise ahead. Fixing it needs a server secret in the seed, which costs offline play of the daily.
4. **No rate limit was seen** on register, login, or run upload.
5. A play time of 0 is only refused when kills are over 20 or the floor is above 1, and nothing ties the claimed duration to real time.
6. There is no way to hide a run or player except by editing the database.

### Inferences
- A **run ticket** gives the most for the least: `POST /api/runs/start` returns an id and stores the server time; at the end the claimed duration may not be longer than the real time that passed, and each ticket works once. It does not stop a determined cheater, but it stops repeats and instant fakes. Runs without a ticket (offline) still count, but are marked "offline" and stay off the ranked daily.
- Upper limits can be exact, because the same seed gives the same rooms: for a daily, the number of rooms and possible kills per floor is knowable.

### Gaps
- One forum poster says Monster Train 2 replays choices on the server; I found no confirmation from its developer.

## 5. Seeds and sharing

### Takeaway
Seed entry and a good result card are the cheapest social features. The seed work is almost done in our code, but the player never sees it.

### Cited Findings
- Seeded runs usually give no unlocks: Balatro turns off unlocks and discoveries — [Destructoid, snippet](https://www.destructoid.com/?p=970716); Slay the Spire's custom mode gives no achievements and does not count for boards — [wiki](https://slaythespire.wiki.gg/wiki/Daily_Climb).
- Wordle grew from 90 players on 1 November 2021 to 300,000 on 2 January 2022 and over 2 million a week later — [Statista, snippet](https://www.statista.com/chart/amp/26667/usage-of-wordle-and-other-online-games-in-the-us). The square grid was a player's idea; the share button came after people had already begun sharing — [Axios](https://www.axios.com/2022/12/24/wordle-pop-culture-2022) and [Wikipedia](https://wikipedia.com/wiki/Wordle). [snippets] One site argues the player counts are estimates from posts — [Fiction Horizon, snippet](https://fictionhorizon.com/?p=74681).
- Monster Train lets others see the deck that a top player won with — [forum, snippet](https://steamcommunity.com/app/2179850/discussions/0/4768836645921978658/?l=japanese). [opinion]
- Godot can put text on the clipboard; the class page lists reading an image from it but no way to set one — [Godot DisplayServer](https://docs.godotengine.org/en/stable/classes/class_displayserver.html) (first part of the page read).

### Inferences
- [code] `RunRng.SeedCode` already makes a short base-36 code, but nothing in `scripts/` uses it, and there is no field to type a seed in. `GameManager.NextRunSeed` already accepts one.
- A seed alone is not enough: hero, difficulty, item pool (unlocks!) and game version change the run. Share a **run code** such as `v-hero-difficulty-seed` and use the full pool for seeded runs, as the daily does. Otherwise two friends get different relics from the same seed.
- Share as text (paste anywhere) plus a saved PNG with a button that opens its folder. That needs no server and no personal data.

## 6. Replays and ghosts

### Takeaway
Input replays need full determinism, which we do not have and Godot does not promise. A light "ghost" made of facts (room times, health, where others died) gives much of the feeling for a small part of the work.

### Cited Findings
- Godot's manual: "Physics in Godot, regardless of physics engine, is not deterministic" — [Godot docs](https://docs.godotengine.org/en/stable/tutorials/physics/physics_introduction.html).
- What breaks replays: shared random numbers for play and effects, order of execution, floating point, plugins, and **every game update**. Recording object states instead of inputs can be easier — [Game Developer](https://gamedeveloper.com/design/things-that-can-muddle-your-replay-feature).
- A forum answer for Godot also suggests storing positions, which survive changes in game logic — [Godot forum, snippet](https://forum.godotengine.org/t/making-physics-fully-deterministic/22575).
- The Rapier add-on promises equal physics for equal starts and offers record and replay — [godot.rapier.rs, snippet](https://godot.rapier.rs/docs/documentation/determinism).
- Open Hexagon planned to run each replay on the server without graphics; its author listed mixed logic and drawing code, very long spam replays and version differences as problems — [devlog, snippet](https://comic.gamedev.net/blogs/entry/2271580-open-hexagon-leaderboards-devlog-0).
- Devil Daggers lets players watch top runs from the board, and players use them — [PC Gamer, snippet](https://pcgamer.com/the-world-record-devil-daggers-run-is-still-under-15-minutes).

### Inferences
- [code] Ordinary enemies (`ChargerEnemy`, `FlyEnemy`, `ShooterEnemy`, `SlimeEnemy`), pickups and chance effects of relics in `ItemEffects.cs` use the global `GD.Rand*`. So the same seed gives the same rooms, items and boss fights, but not the same fight in normal rooms. Also, 18 `_Process` methods exist beside 13 `_PhysicsProcess` ones in player, enemy and boss code. Server re-simulation would mean reworking all of this, and running Godot on a machine we pay for: a Worker cannot do it.
- One cheap fairness gain: draw relic chance effects from a seeded stream. Movement noise of small enemies can stay as it is.
- **Splits ghost:** store seconds and health at each room and floor. Show "+12 s behind your best" at the floor end. A run is tens of numbers, under 1 KB as JSON.
- **Path ghost** of your own best daily: 10 positions a second × 4 bytes × 20 minutes = 48 KB. Fine as a local file, wasteful in D1. In a top-down shooter with doors and closed rooms a ghost soon runs ahead and is not seen, so the value is low.
- **Echoes of the fallen:** on the day's rooms, a small mark with "3 fell here". It needs only floor, room cell and cause of death per run, and it makes a nearly empty daily feel visited. With few players, show it even for one's own earlier deaths.

### Gaps
- I found no roguelite that published how many players watch replays or use ghosts.

## 7. Local co-op

### Takeaway
High joy, high cost. Developers agree that a prototype takes days and the good version takes months. Before the hand-in date is known, it is the riskiest item here. If wanted, plan it as a separate small mode.

### Cited Findings
- Enter the Gungeon: co-op was "the single feature that introduced the most bugs", months of fixing, yet the team was glad to have it — [Gameranx interview](https://gameranx.com/features/id/48447/article/enter-the-gungeon-interview-with-dodge-rolls-dave-crooks-the-past-present-and-future/).
- Salt and Sacrifice: two players on screen within a couple of weeks, then about two years of tuning (for the earlier game's co-op); enemy health rises about 75 %; test cases grow very quickly — [Game Developer](https://gamedeveloper.com/programming/the-highs-and-lows-of-just-adding-multiplayer-to-i-salt-and-sacrifice-i-).
- Jamestown: over a year of extra work on co-op systems — [Co-Optimus, snippet](https://www.co-optimus.com/editorial/976/page/1/indie-ana-co-op-and-the-dev-stories-you-re-all-in-this-together.html).
- Pixel Dungeon's (a local multiplayer game) postmortem: test with every count from 1 to n — [Game Developer, snippet](https://gamedeveloper.com/design/postmortem-pixel-dungeon).
- Vampire Survivors: up to 4 players, each with an own device, fewer weapon slots each, a dead player returns after a coffin timer, player outlines, no co-op-only levels or achievements — [poncle FAQ](https://poncle.games/coop-faq). No split screen; all stay together — [PC Gamer, snippet](https://pcgamer.com/vampire-survivors-has-couch-co-op-now).
- Brotato added free 4-player local co-op after release, announced April 2024 — [PC Gamer, snippet](https://www.pcgamer.com/games/roguelike/brotato-has-a-dlc-and-a-free-4-player-local-co-op-expansion-incoming/) — and out by October 2024 — [GamingOnLinux, snippet](https://www.gamingonlinux.com/2024/10/thats-the-weekend-sorted-brotato-adds-4-player-local-co-op-and-abyssal-terrors-dlc-out-now).
- Isaac's **online** play: 10.3 % played online, 7.6 % won online, 2.9 % won an online daily; for scale, 24.6 % have an achievement from the same update that only asks to beat Mom — [Steam](https://api.steampowered.com/ISteamUserStats/GetGlobalAchievementPercentagesForApp/v2/?gameid=250900), names from the [wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements).
- Godot on Windows supports at most 4 controllers — [Godot docs](https://docs.godotengine.org/en/stable/tutorials/inputs/controllers_gamepads_joysticks.html).
- Steam's Remote Play Together must be enabled per game by its developer — [Steam forum, snippet](https://steamcommunity.com/discussions/forum/0/3283695222735371862), and streaming non-Steam games is not officially supported — [Steam support, snippet](https://help.steampowered.com/faqs/view/0689-74B8-92AC-10F2).

### Inferences
- In Isaac 10.3 % have played online *once*, while about 6 % finished 7 or joined 31 dailies. These are different hurdles, so "playing together pulls more than ranking" is (not proven). It does cost far more.
- [code] About 18 places look up *the* player through its group or instance, and 14 read input or the mouse directly. That count looks small, but each boss's fairness rules (`BossAudit`), camera, HUD, relic offers, shop, saves and door logic also assume one hero. Every boss would need checks for two targets.
- **Cheap substitute:** "pass the pad" (hot seat): two players take turns on the same seed, then a side-by-side card. Uses what exists.
- **A boss duel room for two** (one arena, no relic choices, no shop, no save) would be the smallest real co-op slice, and strong at a school presentation.

### Gaps
- No studio has published the share of *local* co-op sessions. Trap: Vampire Survivors' achievement `Defeat0EnemiesInCoop` (4.8 %) is about a chicken-coop stage, not co-op ([Gamepressure, snippet](https://www.gamepressure.com/newsroom/how-to-defeat-0-enemies-in-the-coop-in-vampire-survivors-gaze-of/z17d06)). Gungeon's `_MULTI` achievement names also do not appear to mean co-op.

## 8. Spectators and streaming

### Takeaway
Chat voting works for games that already have streamers. We have none. A clean "watch mode" for a classroom screen is a better use of time.

### Cited Findings
- Motion Twin says its Twitch integration nearly doubled Dead Cells' *all-time* minutes watched within a month, built with hand-picked streamers — [Twitch blog](https://blog.twitch.tv/en/2019/01/07/how-twitch-integration-doubled-all-time-minutes-watched-in-a-month-4cdddaeab17c). It coincided with the game's second launch and is told on Twitch's own blog, so it does not prove cause.
- Viewers voted on dangers and helps, and one decided on healing — [Vice](https://www.vice.com/en/article/streamer-modes-are-usually-gimmicky-bs-but-in-dead-cells-its-magic) and [GamesBeat](https://gamesbeat.com/dead-cells-twitch-integration-is-great/). [snippets]

### Inferences
- Chat voting would also break "same seed, same run", and it needs a Twitch account, which is a bad fit for pupils.
- For an exam or open day: a self-running title loop with the day's board, a big readable seed code, and a "fight this boss now" start. No network needed.

## 9. Backend cost and limits

### Takeaway
Money is not the problem; the free limits are far above our needs. But since September 2026 going over D1's limit makes queries **fail** until midnight UTC, so wasteful reads now matter.

### Cited Findings
- D1 free: 5 million rows read and 100,000 rows written a day, 5 GB. Rows *scanned* are counted, and each index touched adds a written row — [Cloudflare D1 pricing](https://developers.cloudflare.com/d1/platform/pricing/).
- Since 1 September 2026 queries on the free plan return errors past the limit until 00:00 UTC — [Cloudflare changelog](https://developers.cloudflare.com/changelog/post/2026-09-01-d1-free-tier-limit-enforcement/).
- Workers free: 100,000 requests a day, **10 ms CPU per request**, 5 cron triggers — [Workers limits](https://developers.cloudflare.com/workers/platform/limits/).
- The built-in rate limiter allows windows of 10 or 60 seconds, is approximate, and counts per location — [Cloudflare docs](https://developers.cloudflare.com/workers/runtime-apis/bindings/rate-limit/). The page did not say whether the free plan includes it.
- An EU-only D1 database is possible, but only when the database is **created** — [Cloudflare changelog, 2025-11-05](https://developers.cloudflare.com/changelog/post/2025-11-05-d1-jurisdiction/).
- Community infrastructure dies: Nuclear Throne's board site, which the studio had built in, went down in January 2024 — [community page, snippet](https://idntg.pages.dev/community).

### Inferences
- [code] Each opening of our board runs `COUNT(*)` over all users **and** all runs. With 10,000 runs and 500 users that is about 10,500 rows for a decorative number: some 470 openings would use up the day. `RefreshTableAsync` is also called on every letter typed in the search field, one request each. Fix: keep a counter row, wait 300 ms after typing, and cache the top list for 30 to 60 seconds.
- An uploaded run writes about 5 rows (the run, three indexes, the user), so 100,000 writes allow about 20,000 runs a day. Uploads are no problem.
- **The game must stay complete without the server**, for exam day and for the years after. It already falls back to local SQLite; keep that rule for every idea here.

## 10. Privacy for school-age players in the EU

*Not legal advice. A teacher or the school's data protection officer should look at it once.*

### Takeaway
A public board of user names counts as personal data processing even for a hobby or school project. The best protection is to hold almost nothing: no e-mail, no real names, a made-up name, an easy delete button and a short text in plain words. The new EU proposals speak against daily **streaks** for minors.

### Cited Findings
- The "private household" exception does not cover data published online to an unlimited number of people (Lindqvist) — [case summary](https://www.thomashelbing.com/en/wissen/dsgvo-hub/rechtsprechung/1.4.43-eugh-lindqvist); being non-commercial does not help — [commentary](https://medium.com/golden-data/lindquist-5a67d01c225). [snippets]
- The age at which a child can consent alone is set by each state between 13 and 16 — [European Commission](https://commission.europa.eu/law/law-topic/data-protection/information-business-and-organisations/legal-grounds-processing-data/are-there-any-specific-safeguards-data-about-children_en). At the end of 2025: 7 states at 13, 6 at 14, 5 at 15, 9 at 16. The parental consent rule applies only if consent is the legal basis, not for contract or legitimate interest — [Commission special panel report, p. 84](https://commission.europa.eu/document/download/d833504d-5ec3-4fac-945f-38e7d0bd5326_en?filename=Special-panel-report.pdf).
- If consent is used, asking for the year of birth or a simple statement can be enough in low-risk cases, and a parent's e-mail may do; age checks must not collect more data than needed — [EDPB Guidelines 05/2020, paragraphs 132 to 145](https://www.edpb.europa.eu/system/files/documents/files/file1/edpb_guidelines_202005_consent_en.pdf).
- Information for children must be in clear, plain language — [European Commission](https://commission.europa.eu/law/law-topic/data-protection/information-business-and-organisations/legal-grounds-processing-data/are-there-any-specific-safeguards-data-about-children_en).
- The Spanish and Belgian authorities' video game guide (June 2026): a nickname alone often allows tracking across games; protective defaults should apply to all when ages are unknown; offer ways to update, export and delete — [AEPD guide](https://www.aepd.es/en/guides/videogames-recommendations-industry.pdf).
- The UK regulator (outside the EU, useful as good practice) suggests letting players hide their name so that others cannot search for them — [RPC summary, snippet](https://www.rpclegal.com/snapshots/data-protection/spring-2023/ico-publishes-guidance-on-compliance-of-game-design-with-the-childrens-code/).
- **EU KIDS Act** (proposed 17 September 2026, *not law*): games must be safe by design, and streaks that *punish a child for not returning every day* are on the Commission's list of banned addictive features — [Commission FAQ](https://digital-strategy.ec.europa.eu/en/faqs/kids-act-explained). How far this reaches into games' own streaks is still discussed; push notifications off by default and features that punish leaving are named for games, and a provider would have to treat every user as a minor until proven otherwise — [PocketGamer.biz](https://www.pocketgamer.biz/a-pocket-guide-to-the-eu-kids-act-what-games-companies-need-to-know/). [commentary]
- The Digital Fairness Act was proposed on 11 November 2026 and also names features that encourage excessive use — [European Parliament page](https://www.europarl.europa.eu/legislative-train/package-consumer-package/file-digital-fairness-act) and [Chambers](https://chambers.com/articles/the-proposed-digital-fairness-act-what-video-game-companies-should-watch-out-for). [snippets]
- Cogmind went back to opt-in uploads and dropped anonymous ones because of the GDPR — [Grid Sage Games 2019](https://www.gridsagegames.com/blog/2019/12/leaderboards-player-stats-old-way/). The price is visible: with opt-out on Steam it received 33,181 sheets in ten weeks against about 15,000 in the two years before, 65.2 % of them anonymous — [Grid Sage Games 2017](https://www.gridsagegames.com/blog/2017/12/player-metrics-stats-preferences-steam/) (the Steam release happened at the same time).
- Password storage: OWASP asks for 600,000 rounds of PBKDF2-SHA-256 — [OWASP](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html). Workers are reported to refuse more than 100,000 (two outside sources, nothing found from Cloudflare itself, so test it on a local and a deployed Worker first) — [library docs, snippet](https://jsr.io/@tundralibs/crypt/doc/digest/~/pbkdf2Hash), [blog, snippet](https://lord.technology/2024/02/21/hashing-passwords-on-cloudflare-workers.html).

### Inferences
- [code] What we hold: user name, password hash, run history with exact times, last login, progress. **No e-mail: good.** Missing: a delete-account route, an export, and any privacy text in the game or README. Passwords need only 4 characters and are hashed with 10,000 rounds, 60 times below the advice. Pupils reuse passwords, so this is the most harmful thing that could leak.
- Raising the rounds collides with the 10 ms CPU limit of the free plan. A cleaner way out: **no password at all for new accounts.** The game makes a long random recovery key, shows it once and stores it locally; the server keeps only its hash. A random 128-bit key needs no slow hashing, and nobody can reuse their school password. Cost: a lost key means a lost cloud account; local progress stays.
- Default to no upload until the player says yes, a generated name ("Ashen Moth 42") offered first, and the board showing the day instead of the exact time. Run history with minutes shows when a pupil was playing during lessons.
- Rewards for "10 dailies in total" are fine, as in Dead Cells. Never "10 days in a row". Our `daily_devotion` achievement asks for one finished daily, so it is already fine [code].
- Free text (chat, messages on graves, comments) should not be built: it needs moderation.

### Gaps
- The player's country decides the age limit and the authority; I did not assume one.
- I could not check whether the live database was created with the EU setting (the live backend was not touched).
- I found no statement on whether micro businesses or pupils' projects would be exempt from the KIDS Act.

## Comparison table

| Game | Shared-seed mode | Tries | Ranked by | Everything unlocked? | Against cheating | Use (share of owners) | Playing together |
|---|---|---|---|---|---|---|---|
| Spelunky (HD) | Daily | 1 | Money and level | n/a | n/f | n/f | Local |
| Isaac: Rebirth | Daily | 1, then practice | Sum of bonuses minus penalties | Yes | Off with mods/console; fan site filters | 5.9 % did 31 dailies | Local and online; 10.3 % played online |
| Dead Cells | Daily, 4:30 min | Unlimited | Points | Gear given in the run | Assist runs not posted | 23.2 % finished one | None found |
| Slay the Spire 2 | Daily, 3 modifiers | n/f | Win, badges, time (2026) | n/f | Friends-only board April to June 2026, then global ranks again | n/f | Online, 4 players |
| Monster Train 1 / 2 | Daily | n/f | Points | n/f | Report key, manual bans | 23.3 % started (1); 2.4 % reached 50,000 (2) | n/f |
| Risk of Rain 2 | Trial, 72 hours | n/f | Time | Yes | Mods blocked | 19.3 % completed one | Trials are solo |
| Nuclear Throne | Daily and weekly | 1 for the daily | n/f | Weekly: set loadout | n/f; site down in 2024 | n/f | Local |
| Halls of Torment | Weekly | n/f | Torment score | Same artifacts for all | Board reset with new rules | n/f | None found |
| Caveblazers | Daily with traits | 1 | n/f | n/f | n/f | "Drops very little" per day | n/f |
| Vampire Survivors | None found | – | – | – | – | – | Local, 4 players |
| Brotato | None found | – | – | – | – | – | Local, 4 players (2024) |
| Enter the Gungeon | None found | – | – | – | – | – | Local; most bugs of any feature |
| **Ours today** [code] | Daily | Unlimited, best counts, not explained | Points from floor, rooms, kills, items, win | Yes | Server computes score, light limits | Unknown | None |

Sources are in the sections above. "n/f" = I did not find or verify it. "None found" is not proof that it does not exist. Local co-op for Spelunky, Isaac and Nuclear Throne is general knowledge, not checked here. Hades 1 and 2 have no official daily that I could find; their seeded and unseeded categories are community boards on [speedrun.com](https://www.speedrun.com/hades). [snippet]

## Popular opinions that the evidence does not support

1. **"A daily brings players back."** Only a minority uses it (section 1), and no clean measurement was found.
2. **"Show neighbours, not the top."** The one larger comparison found no significant gain, and the neighbour board had the lowest number, from a small group on another day (section 3). That does not prove it is worse either.
3. **"One attempt is the only true daily."** Dead Cells had about 7,000 runs a day with unlimited tries (section 1).
4. **"Send a signed score and you are safe."** The key is in the game file (section 4).
5. **"Replays prove a run."** Trackmania shows they can be made with a slowed-down game (section 4).
6. **"Our run is seeded, so replays are nearly free."** Godot's physics and our normal enemies are not deterministic (section 6).
7. **"Co-op is just a second player."** The prototype is; the rest took other teams months to years (section 7).

## What this means for a game like ours

Order: value against effort. Effort: S = up to half a day, M = one to three days, L = a week or more, for this project with an AI agent. Any backend change must be tested on a local Worker and deployed by the developer himself.

### Do first (high value, small effort)
| # | Idea | Why | Effort |
|---|---|---|---|
| 1 | **Run id + unique index**, so no run is stored twice | A real error path today, and the queue makes it likely on slow school Wi-Fi | S |
| 2 | **Delete account** (server and local), privacy text of about 10 plain sentences, exact times off the board | Duty towards minors; also easy to show and explain in a project | S–M |
| 3 | **Show and enter the run code** (version, hero, difficulty, seed), full item pool, no unlocks or ranks | `SeedCode` and `NextRunSeed` exist already | S |
| 4 | **Result card**: text to copy and a PNG, with hero, relics, floors, cause of death, run code | Spreads the game without server or data | S–M |
| 5 | **Daily rule in one line: first try is ranked, then practice** | Tension *and* kindness; must be decided on the server by first ticket or first upload | S–M |
| 6 | **Cheaper board**: no full counts, wait after typing, short cache; rate limit on login, register and upload | Going over the free limit now causes errors | S |

### Do next (high value, medium effort)
| # | Idea | Why | Effort |
|---|---|---|---|
| 7 | **Badges instead of raw points** on the daily: win, then badges, then time. Example: boss without a hit, no shop, floor under par, hero-specific feats | Each badge is a goal even on an empty board; fair for blade and ranged if every badge is checked with both | M |
| 8 | **Group boards by code** for a class or friends | Fills the board with people one knows; no friend list, no chat | M |
| 9 | **Weekly Rite** with one rule twist, seven days open | Suits few players and school weeks; no daily pressure | M |
| 10 | **Room and floor splits** against your own best, later against the group's best | The feeling of a ghost for under 1 KB | S–M |
| 11 | **Run ticket** with server time, hidden flag for runs, season/version on boards | Best protection per hour of work | M |
| 12 | **Recovery key instead of a password** for new accounts | Removes the most dangerous data | M |

### Nice, if time is left
| # | Idea | Note | Effort |
|---|---|---|---|
| 13 | **Echoes**: "3 fell here" in the day's rooms | Atmosphere, fits the theme; numbers only, no names, no text | M |
| 14 | **Hot-seat duel**: two players, same seed, one after the other, shared card | Good for a presentation; no co-op code | S–M |
| 15 | **Show mode** for an open day: attract loop, big code, straight to a boss | Uses the existing demo profile | S–M |
| 16 | **Seeded chance effects** for relics | Makes the daily a bit fairer; keep the number streams stable, or old seeds change | S–M |

### Only as an own project
| # | Idea | Note | Effort |
|---|---|---|---|
| 17 | **Two-player boss arena**, local, no relics or saves | Smallest honest co-op. Decide only when the hand-in date is known | L |
| 18 | **Path ghost of your own best run**, local file | Little to see in closed rooms | M–L |

### Do not build
- Full co-op runs or online play before the hand-in: the largest source of bugs in comparable games.
- Server replay checks: needs determinism we do not have, and more than a Worker can run.
- Daily streaks, login rewards, push messages: little proof, wrong for minors, and an EU proposal (not law) is directed against streaks that punish absence; how far it reaches login rewards is a lawyers' question.
- Twitch voting: no streamers yet, and it breaks the seed rule.
- Chat or free text of any kind: needs moderation.
- A secret key inside the game as "anti-cheat": it only looks safe.

### Three questions for the developer
1. Should the daily stay playable offline? If yes, its seed stays guessable, and that is acceptable for boards among friends.
2. Will pupils under the national age limit really use accounts? If that is unclear, offline play without an account should be the default, with cloud as a choice.
3. Was the live database created with the EU setting? It cannot be changed later, only by moving to a new database, and that is easiest while there are few accounts.

## Fact check

Done 2026-12-24 by a second reader. The note is complete; it does not break off.

| # | Claim | Result |
|---|---|---|
| 1 | Steam percentages on dailies (Dead Cells, Monster Train 1 and 2, Risk of Rain 2, Isaac) | **Holds**; read again, and the conditions behind the Isaac, Dead Cells and Monster Train 2 numbers were checked |
| 2 | "Slay the Spire 1 has no achievement that measures this" | **Wrong, corrected.** "Win a Daily Climb" exists: 23.8 %. The takeaway of section 1 was changed; a daily can do better than the note first said |
| 3 | Dead Cells 7,000 daily runs a day; Caveblazers built in a weekend | **Holds** as statements by the developers, some years old |
| 4 | OlliOlli players spend two hours a day | **Wrong, corrected.** It was a hypothetical example |
| 5 | Slay the Spire 2 has friends-only boards | **Outdated, corrected.** Global ranks returned in June 2026. The new sorting (win, badges, time) holds |
| 6 | Megabonk took its boards down; Monster Train 2 bans by hand | **Corrected.** Wiped and restored within days (search results only); automatic checks plus manual review |
| 7 | Leaderboard study: 8.6, 7.3 and 5.6 %, not significant | **Holds**, read in the paper; the small third group is now named |
| 8 | "Playing together pulls more than ranking" | **Not proven**; it compared one online game with 7 to 31 dailies |
| 9 | D1 and Workers free limits, errors since 1 September 2026, EU setting only at creation | **Holds** on Cloudflare's own pages |
| 10 | OWASP 600,000 rounds; Workers cap at 100,000 | First part **holds**; the cap rests on outside sources only |
| 11 | KIDS Act proposed 17 September 2026; Digital Fairness Act 11 November 2026 | Dates **hold**, both only proposals. The ban on streaks is narrower than first written |
| 12 | Consent ages: 7, 6, 5 and 9 states | **Holds**, read in the Commission's report (end of 2025) |

What changes for the plan: badges, "first try ranked, then practice", run id, run ticket and the cheaper board stay well supported. Friends-only or group boards are still a good fit for a class, but Slay the Spire 2 is no longer an example of giving up global boards. Our own code points were not checked again in full.
