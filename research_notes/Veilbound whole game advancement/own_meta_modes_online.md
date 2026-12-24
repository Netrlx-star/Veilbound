# Our own game: progress, modes and online

Read on 2026-12-24 at commit `5cb4ce9`. Only code and documents were read. Nothing was built, run, tested or sent to the server, and the real save was not opened.

**Labels.** **[F]** = fact, read in the named line or counted. **[R]** = reading, a conclusion from facts that was not reproduced in play. **[G]** = guess. **[M]** = result of a small calculation made for this note, with its assumptions.

Short file names: `PM` = `scripts/systems/ProgressionManager.cs`, `AC` = `scripts/systems/AchievementCatalog.cs`, `MC` = `scripts/systems/MetaCatalog.cs`, `GM` = `scripts/systems/GameManager.cs`, `DB` = `scripts/systems/DatabaseManager.cs`, `RM` = `scripts/systems/RoomManager.cs`, `DS` = `scripts/systems/DifficultyScaler.cs`, `W` = `backend/src/index.js`. Menus are in `scripts/ui/`.

## 1. Short answer

- The first ten or so runs are well supplied: something is unlocked nearly every run, and even a loss shows progress. [R]
- The Soul Ash shop is the first thing to run dry. All fixed goods cost 265 Ash; the achievements and first Trial wins alone pay 305. [F, sums in section 3]
- After that, progress hangs almost only on wins. 14 of 43 achievements need a win, and the Trials wait behind a win on Hard. [F]
- After the achievements, 16 of the 24 hero marks give only a colour tint, and the Daily Rite gives nothing after its first finish except ordinary Ash. [F]
- Several things that players will notice are bugs, not missing content: Ash lost after Continue, no lasting sign-in, a saved run deleted without a question, "Restart" of a Daily Rite starting a different kind of run. They were found by reading and should each be reproduced first.

## 2. What exists

| Part | Content | Where |
|---|---|---|
| Achievements | 43: 12 Mastery, 10 Cumulative, 7 Challenge, 7 Discovery, 5 Progress, 2 Quirky. All visible, all give something | AC:27-130 |
| Locked at the start | 39 of 74 items (23 of 51 relics, 6 of 12 actives, 5 of 6 trinkets, 5 of 5 Omens), 6 of 8 heroes, 2 of 3 difficulties, the Trials, 3 titles | AC:148-153; counted in `docs/balance.md` |
| Synergies | 19. Only 8 can be completed with the items of a fresh save | counted in `docs/balance.md` |
| Vestments | 16, two per hero, 15 Ash each | MC:17, 52-70 |
| Skins | 4 tints: default, Hard mark, Nightmare mark, one for 25 Ash that serves all heroes | MC:72-78 |
| Pool control | seal up to 5 items; unlock a locked one for 30 Ash | MC:110-111 |
| Trials | 6, each on Normal, +15 Ash for the first win | MC:47, 80-88; GM:153 |
| Daily Rite | one seed and hero per UTC day, Normal, all items, own board | `DailyRite.cs`:14-33; GM:171-180 |
| Codex | relics, actives, trinkets, Omens, synergies. No enemies, bosses, heroes, floors or story | `ReliquaryModal.cs`:245 |
| Statistics | account window: 4 numbers. Board: list of runs | `AccountModal.cs`:204-206 |
| Boards | standard and daily; filters for difficulty, hero, player; four sort orders | `LeaderboardModal.cs`:125-143 |
| Cloud progress | sets are joined, counters keep the larger value | PM:205-222; W:434-472 |

**Differences between notes and code**

- [F] Notes and `docs/design.md`:159 say kits keep the leaderboard fair. The starting relic of a kit raises `ItemsCollected` (`PlayerController.cs`:1028) and each item is worth 150 points (DB:774). So the 13 of 16 kits that give a relic are worth +150 before the first room, ×1.75 on Nightmare. The kit isn't sent with the run (DB:823-838), so nobody can see it. The Mummer's two random relics count too (`PlayerController.cs`:1066).
- [F] The achievements window says "Earned first, then the closest to done" (`AchievementsModal.cs`:98). The comparison returns 0 for all open ones (:104), so they aren't sorted by progress. .NET's `List.Sort` also promises no stable order for equal entries.
- [F] The comment at PM:286-287 says syncing can't create or destroy Ash out of order. It can, see section 6.

## 3. Soul Ash in numbers

Formula: 2 per floor + 3 per boss + 10 for a win, ×1.5 on Hard, ×2 on Nightmare (MC:102-107). +5 per achievement (MC:109).

| Run on Normal | Ash |
|---|---|
| death on floor 1 | 2 |
| death on floor 2, one boss beaten | 7 |
| death on floor 3, two bosses beaten | 12 |
| win on floor 3 | 25 (Hard 38, Nightmare 50) |

| Fixed goods | Ash |
|---|---|
| 16 vestments × 15 | 240 |
| Spectral skin | 25 |
| **All** | **265** |

| One-time income | Ash |
|---|---|
| 43 achievements × 5 | 215 |
| 6 Trials × 15 | 90 |
| **All** | **305** |

- [M] Someone who averages 14.7 Ash per run (one win in three runs, the losses on floors 2 and 3) and has earned 25 achievements can own every fixed good after about **10 runs' worth of Ash** (265 − 125 = 140). With only floor-2 deaths it takes 20 runs' worth. The order of unlocks makes it a little longer.
- [F] 12 of the 16 vestments belong to heroes that start locked, and their page can't be used until then (`ReliquaryModal.cs`:200). On a fresh save there are goods for 85 Ash plus consecrating.
- [F] Consecrating costs 30, twice as much as a vestment. If the achievement is earned later, it grants the same item anyway and nothing is paid back (PM:374-380, 598).
- [F] No repeatable purchase exists after that. The run-end screen still says "to spend in the Reliquary" (`GameOverScreen.cs`:229).
- [F] Neither the menu nor the run-end screen says that something new can be afforded. The button text is fixed (`MainMenu.cs`:196).

## 4. What pulls a player on

Run counts are **[G]**: no measurements of real players exist. The numbers behind them are facts.

### After 1 run
- [F] Certain on a loss: "Death Is a Door", 1 item, 5 Ash (AC:32). Reaching floor 2 adds two more, because the floor-1 boss is on the way (AC:30, 38).
- [F] The run-end screen shows up to 3 achievement cards and 1 or 2 nearest goals with a bar (`GameOverScreen.cs`:235-254).
- [F] First purchase: a vestment costs 15. A floor-2 death with three achievements pays 7 + 15 = 22, so it is possible after the first run.
- **Pull:** strong. [R]
- **Brake:** the sign-in window opens by itself before the player has seen the game (`MainMenu.cs`:304-308), and its guest button warns "Scores Not Saved" (`AccountModal.cs`:215).

### After 5 runs
- [F] In reach: Mummer (15 different relics), Pyre Acolyte (20 burning kills), Stormcantor (4 kills in 2 s), Vow-Keeper (a boss without a hit on that floor). AC:42-47, 94.
- [M] 15 different relics and actives take about 2 full runs or 3 runs of two floors.
- **Pull:** the best phase of the game: new heroes change how it plays. [R]
- **Brake:** the Tithe Warden needs 40 coins at once (AC:96). With the averages in the coins design (about 14, 14 and 21 before the bosses, 4 per boss), a hero who buys **nothing** holds about 36 after the floor-2 boss. So 40 comes on floor 3 and only without shopping. [M] That works against the new shops, which were built so that one relic per floor can be bought.

### After 20 runs
- [F] "Persistent" (10 runs) has given all 5 Omens and a trinket at once: 6 of 39 locked items in one go (AC:120-121). Until then the player meets Omens only in the Daily Rite and in two bought kits.
- [M] 40 different items (Archivist) take about 7 full runs or 12 runs of two floors. 500 kills take about 10 full runs, at about 50 kills each (coins from foes on floors 1 to 3: 3.0 + 4.2 + 5.2 on average, one coin per four foes, `BaseEnemy.cs`:879).
- [R] What is left splits in two: **win** (14 achievements) or **count** (2,500 kills).
- **It gets thin here for players who don't win.** Hard, Nightmare, the Trials, all 24 marks and 9 items wait for wins. The Trials are played on Normal (GM:153) but need a win on **Hard** (AC:70-71). Variety comes after the hardest hurdle.
- **For players who win**, this is a good phase: 8 heroes to win with, each giving an item. [R]
- The Ash shop is empty or nearly so (section 3).

### After 50 runs
- [M] Every relic and active except the six curses has been seen: 19 full runs, or 35 of two floors (median).
- [M] 2,500 kills take about 50 full runs. It is the only counter that still moves.
- [F] Still open for good players: the Hard and Nightmare marks of 8 heroes. That is 16 marks for two tints per hero. No achievement counts them; the last mark achievement is "Normal with all heroes" (AC:128).
- [F] "Next goals" only shows achievements with a target above 1 that have been started (PM:415). When those are done, the box vanishes, even if Nightmare or six Trials are still open.
- [F] Endless floors bring the same three bosses in the same order (RM:1308), one chapter name for all floors from 4 on (DS:354) and no new enemy kind after floor 3 (DS:289-325). New are two-trait elites from floor 8, on Nightmare from 5 (DS:220-231).
- [F] The only achievement beyond floor 3 is "reach floor 4" (AC:54). Depth 10 or 20 gives nothing but score.
- **Pull:** own ambition and the board. Whether there is anyone to beat on the board is unknown; the server was not asked. [G]

### When it runs dry
| Source | Dry after | Kind |
|---|---|---|
| Soul Ash shop | about 15 to 25 runs | [G] from section 3 |
| New heroes | about 10 to 20 runs, the Sundered needs two wins | [G] |
| New items | about 20 to 35 runs | [M] |
| Goals for someone who doesn't win | about 20 runs | [G] |
| Goals for someone who wins on Normal | about 40 to 60 runs | [G] |
| Reasons to come back tomorrow | after the first finished Daily Rite | [F] no reward after AC:126 |

**Assumptions of the item calculation [M]:** 400 simulated players; rarities and pools as in `ItemPool.cs`:46-57; four pedestals per floor (treasure, boss, shop, secret); everything on the first two is taken, 60% of the shop's, 40% of the secret one's; everything unlocked from the start, so a real new player is slower; six curses left out; trinkets counted at 7% per ordinary room, four rooms per floor.

## 5. The modes

### Difficulties
- [F] Hard: 1.35 health, 1.25 damage, 1.15 speed, one ware less. Nightmare: 1.75, 1.5, 1.3, two wares less, +20% prices (DS:56-87). Some enemies come one or two floors sooner, and bosses use higher attack tiers sooner (DS:303-333).
- [F] The only room kind that exists solely on Nightmare is the cursed room, from floor 5 on (DS:276-279). A win is offered from floor 3 on (RM:1411). **Whoever wins Nightmare the normal way never sees it**, although the menu advertises it (DS:77).
- [F] There is no step after Nightmare. Stacked modifiers are an idea in the roadmap.
- [F] **Taking the trapdoor on floor 3 gives up the win.** A win counts only in the portal (`VictoryPortal.cs`:94). Dying on floor 4 is a loss: no mark, no 2,000 points, +1 death (PM:523-540). The trapdoor only says "▼ FLOOR 4" (`Trapdoor.cs`:18). "Beyond the Veil" asks the player to do exactly this. The portal comes back on every later boss floor.

### Trials
- [F] Six rules: one heart with double damage, no shops, no map, no hearts, no dash, a fire kit. A mark (★) per Trial, not per hero.
- [F] A Trial win counts as a normal win: `OnRunEnded` doesn't separate it (PM:523-539). It gives the hero's Normal mark and "Win as …". "Glass Pilgrimage" sets one heart (`PlayerController.cs`:146-149), so its win also earns "Glass Vow".
- [F] `StartTrial` doesn't check whether the hero is unlocked (GM:148-156), and the Trials tab offers whatever hero stands on the menu (`ReliquaryModal.cs`:309-316). A locked hero can be played that way.
- [F] After a Trial, "Restart" starts an ordinary run: the button calls `StartNewRun` (`GameOverScreen.cs`:284, `PauseMenu.cs`:640), which clears the Trial (GM:190-191). A Trial has to be started from the menu every time.

### Daily Rite
- [F] The hero changes in an eight-day cycle. Dec 24 Vow-Keeper, 25 Mummer, 26 Stormcantor, 27 Tithe Warden, 28 Sundered, 29 Wanderer, 30 Bladesmith, 31 Pyre Acolyte, then from the front. The five days from Dec 24 to 28 are all heroes that a new player hasn't unlocked: a good free taste.
- [F] It can be tried any number of times. The board shows each player's best (W:348). With fixed items and rooms, a second try is a memory game. The rank message counts **runs**, not players (W:307), so one's own better tries push the rank down and it can differ from the board.
- [F] **"Restart" doesn't restart it.** It starts an ordinary run with a random seed and the hero of the day (GM:190-196). That hero stays selected (GM:174), and the lock is checked only by the menu's play button (`MainMenu.cs`:604). So a **locked hero** plays a **ranked** standard run.
- [F] Starting it, or a Trial or a new run, **deletes a saved run without a question** (GM:187; `MainMenu.cs`:220 and 610 call it directly).
- [F] The window only shows **today's** board (`LeaderboardModal.cs`:215). The server accepts yesterday's date too (`backend/src/daily.js`:39-44). Whoever finishes after midnight UTC, 1 o'clock in Central European winter time, gets a rank on a board that the game can't open. There is also no "yesterday's result".
- [F] No streak, no calendar, no reward after "Devoted".

### Things given away or measured oddly
- [F] **Tithe Warden:** maximum health 1 (`CharacterDef.cs`:286). "Last Breath" asks for health 1 at a room clear (PM:85), so the first cleared room gives it.
- [F] **"Glass Vow"** (maximum health of 4 or less, PM:538) comes free with every Vow-Keeper (2) and Tithe Warden (1) win.
- [F] **"Chain Reaction"** uses the PC's clock (PM:478), though the project's rule is `GameTimeUsec`. Hit pauses and the slow last kill (0.4 s) use up its 2 seconds. Floor 1 on Normal has 2 to 4 enemies per room, so all four must be there (DS:238-239).
- [F] Ctrl+Shift+U on the menu unlocks everything on the **real** profile, in every build, without a question or a way back (`MainMenu.cs`:699-706). For a signed-in player it goes to the cloud with the next sync.

## 6. Saves, accounts, sync, board

### Saves
- [F] Saved on entering a room, on closing the window and on going to the menu (RM:587, GM:112, 269). One slot per profile (`SaveManager.cs`:91-97).
- [F] **Ash is lost after Continue.** `_bossesThisRun` isn't in `SavedRunData` (`SaveManager.cs`:8-76), and nothing sets it on Continue (PM:449). After closing the game on floor 3 with two bosses beaten, a win pays 6 + 3 + 10 = **19 instead of 25**. The list of this run's achievements is lost too. The tests named for Ash and progress don't cover it; `test_meta_progression.gd` ends its runs in the same session. [R] Continue within the same session is fine.
- [F] The file is overwritten in place, with no temporary file and no copy (`SaveManager.cs`:202-205). If it can't be read, `LoadRun` returns null (:226-230) and Continue does nothing, without a message (GM:216-217). [R] A crash or power cut in the wrong moment costs the run.
- [F] The progress database is copied only before a schema upgrade (`ProgressionStore.cs`:89), at the moment schema 2. For a guest it is the only copy.
- [F] Restart in the pause menu takes effect at once, without a question (`PauseMenu.cs`:636-641). The run then ends without an event: no Ash, no "runs" count.

### Accounts
- [F] **The game never remembers a sign-in.** The session is kept only in memory (DB:25) and only the name is stored (`AccountModal.cs`:152-156). The server's session is valid for 30 days (W:14). So every start shows the window and asks for the password.
- [F] Escape there means "continue as guest" (`AccountModal.cs`:116-120, 279-288). The player then sees the **guest** profile: other unlocks, other Ash, and no Continue button for the account's run. [R] It looks as if everything was lost.
- [F] There is no way to get back into an account after a forgotten password, and none to delete one: the server's list of routes has neither (W:32-70). There is no limit on sign-in attempts in the Worker, and passwords need 4 characters (W:94). For a game that classmates may use, deletion matters most. [G]
- [F] The tester account's name unlocks everything (PM:246-256), and per the roadmap it is not registered yet. Whoever registers it first gets that. Its runs are ranked.

### Sync
- [F] Happens at sign-in and at run end (PM:154, 543). The result `LastSyncOk` is shown nowhere: only a test helper reads it (GM:341).
- [F] Counters keep the larger value. Two PCs with 300 kills each give 300, not 600. This is a known price in the ADR.
- [F] **It also applies to Ash.** Example: both PCs have earned 100 and spent 0. A spends 90 on six vestments, B spends 90 on six others. After the sync all twelve are owned (180 Ash worth), earned 100, spent 90. The other way round, Ash earned on the PC with the smaller total is lost.
- [F] **Merging guest progress has the same effect**, although the question says "nothing is lost" (`MainMenu.cs`:680). Guest 60 earned + account 100 earned = 100. Kills and runs behave the same way.
- [F] Kits, skins and seals chosen are not synced (PM:199). They have to be set again on a second PC.

### Board
- [F] Score = 500 per floor + 120 per room + 35 per kill + 150 per item + 2,000 for a win, ×1.35 or ×1.75 (DB:770-784, W:478-482). Time doesn't count, although it is stored.
- [M] One more endless floor is worth about 2,350 points (5 fights, 23 kills, 3 items): **more than a win**. A win on floor 3 gives about 8,400, on Nightmare 14,700. So the top is about endurance on Normal or a deep Nightmare run. Dying in floor 4's first room gives about 6,900, so 1,500 less than the portal.
- [F] The standard board lists runs, not players (W:349-351), and shows 60 rows (`LeaderboardModal.cs`:221). One busy player can fill it. The player's own place isn't shown if it is lower.
- [F] The default view mixes difficulties and heroes. Titles don't appear in it (`LeaderboardModal.cs`:307-315); other players never see them.
- [F] Offline, the daily board isn't reduced to the best run per player (DB:1206-1210), and a daily score can raise the local best score (DB:1091-1097), which the server prevents (W:302).

## 7. Known bugs in this area from the vault

Source: `vault/04_Roadmap.md`, "Open".

| Bug or open question | State in the code |
|---|---|
| A run can be stored twice: the server saves it, but the answer takes longer than 3 s | Confirmed: 3 s limit (`CloudApiClient.cs`:119), no run id in the message (DB:823-838), plain INSERT (W:289-294). Needs a deploy |
| Is the live Worker up to date? An old one drops Omen entries | The repo's pattern has `omen` (W:426). The live server wasn't asked |
| Tester account not registered; may it be ranked? | Still open, see section 6 |
| Hard, Nightmare and floors 4 to 9 not measured since the hero powers | Still open. Endless and the ladder rest on old numbers |
| Endless bosses don't take longer than the first three. Wanted? | Still open |
| Rejected daily runs, lost queues, wrong account after `await` | Fixed: only a 400 removes a run (DB:954-968), player and token are copied (DB:815-816) |

**New in this note, not in the roadmap** (all found by reading, none reproduced): Ash after Continue; Restart after a Daily Rite or Trial; locked heroes through Trial and Daily; a saved run deleted without a question; yesterday's daily board out of reach; "Last Breath" and "Glass Vow" for free; Ctrl+Shift+U; Ash in sync and merge; sorting of achievements; unreadable save without a message.

## 8. The ten weakest points a player would feel

Order is a judgement [R].

1. **Signing in at every start**, and seeing the wrong profile after Escape. (DB:25, `MainMenu.cs`:304-308)
2. **A saved run can vanish with one click** on Daily Rite, Trial or New Run. (GM:187)
3. **Soul Ash loses its purpose** after about 15 to 25 runs, while the game keeps paying it. (section 3)
4. **Players who don't win run out of goals** at about 20 runs; the Trials, the best variety, wait behind Hard. (AC:70-71)
5. **The trapdoor silently gives up the win.** (`Trapdoor.cs`:18, PM:523-540)
6. **The Daily Rite gives no reason to return**: no streak, no yesterday, no reward, and Restart leads somewhere else. (section 5)
7. **Endless is the same three bosses with bigger numbers** and has no goal after floor 4. (RM:1308, AC:54)
8. **Marks after Normal are worth a tint.** 16 of 24 have no achievement, and nothing shows an overall percentage. (AC:128, MC:75-76)
9. **The board rewards patience more than winning** and can be filled by one player; one's own place is missing. (section 6)
10. **Little to look back on.** The profile counts kills, bosses, deflects, secrets and wins per hero, but shows four numbers. The codex has no enemies or bosses. (`AccountModal.cs`:204-206, `ReliquaryModal.cs`:245)

## 9. The cheapest places to extend

Effort is a guess [G] for one person with a coding agent, tests included: **S** = up to half a day, **M** = one or two days. "Deploy" means that only the user can bring it live.

### First repair

| What | Where | Effort |
|---|---|---|
| Save bosses beaten and Ash so far with the run | `SavedRunData`, PM:449 | S |
| Ask before a saved run is deleted, and before Restart | `MainMenu.cs`, `PauseMenu.cs` | S |
| Restart repeats the same mode: Daily again, Trial again | `GameOverScreen.cs`:280, `PauseMenu.cs`:636, one function in GM | S |
| Check hero locks in `StartTrial` and on Restart | GM:148, 185 | S |
| Say it at the trapdoor: "the win is only in the portal", or count the win when the third boss falls | `Trapdoor.cs`, or PM | S; the second is a decision for the user |
| Write the save to a second file, then swap; keep the last good one; say so if it can't be read | `SaveManager.cs`:199-213 | S |
| Remember the sign-in: the token, encrypted for the Windows user, with a "stay signed in" choice | DB `_Ready`, `AccountModal.cs`. The server already allows 30 days, so no deploy | M |
| Take Ctrl+Shift+U out of release builds | `MainMenu.cs`:699 | S |

### Then extend

| What | Why it is cheap | Effort |
|---|---|---|
| **More achievements** on counters that already run: floors 6, 9 and 12, all Hard marks, all Trials, Daily finishes 3/7/14, bosses without a hit | One entry each in AC:27-130. Counters exist or need one line. Ids fit the server's pattern (W:425) | S |
| **Trials earlier**: after the first win, or two after 5 runs | Move `mode:trials` to another entry (AC:71). Players who have it keep it | S |
| **More Trials**, and a ★ per hero | A Trial with only starting items is pure data (`TrialDef.StartItems`); a rule needs one `TrialIs` check. ★ per hero is a counter `trial_<id>_<hero>`; the server's 40-character limit fits, the longest is 36 | S to M |
| **"Next goals" that never go empty**: also single-step goals, next mark, open Trial | PM:411-419 | S |
| **Statistics page** | The counters are already stored and synced; only a page is missing. Boss times and favourite relic would need new counters | S to M |
| **Codex for enemies, champions and bosses** with kills | New tab. Kills per kind need a new counter in PM:472. As counters they need no deploy; as codex entries `enemy:` would (W:426) | M |
| **Something to spend Ash on that lasts**: tints per hero, frames, dash trails, a chosen title. Prices rising from 25 to 100 | `Skins` is a list (MC:72), buying works for any kind (PM:324). No strength, so the ADR holds | S to M |
| **A Daily calendar and streak** | Local at first, from the stored daily runs (`RunScores.DailyDate`). Yesterday's board: the server already takes any date (W:343) | S to M |
| **Endless with a goal**: names for floors 4 to 6 and 7 to 9, a mark for depth, cursed rooms from floor 3 on Nightmare | DS:354, 276; AC. The cursed rooms change runs from known seeds and need a balance run | S to M |
| **Fair board**: best run per player, own place, kit shown, time as tie-breaker | The queries are in `handleLeaderboard`. The daily query already does "best per player" (W:348) | M, deploy |
| **Run id against double runs** | One column with a unique index, one field | S to M, deploy and migration |
| **A ladder after Nightmare** (stacked rules) | Trials show how rules are switched. But fairness and balance have to be measured for each | more than M |

### If only three things are done [R]
1. The repairs in the first table. They cost little, and each prevents a moment in which the game seems broken.
2. Trials earlier, more achievements on existing counters, and "Next goals" that never go empty. That closes the gap at 20 runs mostly with data.
3. Daily calendar with yesterday's result. It is the only part that gives a reason to come back tomorrow, and the server can already answer it.

## 10. Not known

- How long a run takes for a person, how often people win and where they die. Nothing of this has been measured; all run counts above rest on assumptions. The runs already stored (floor, time, win) would answer it if the user looks at them.
- How many players and runs the live board has, and which version of the Worker is running.
- Whether the trap at the trapdoor and the missing question before deleting a run are intended. No decision about them is in `vault/02_Decisions_ADR.md`.
- How large a full profile's sync is compared with the 3 s limit. It sends everything every time, in groups of 50 statements one after another (W:453-461). [G] Probably fine, but slow connections weren't tested.
