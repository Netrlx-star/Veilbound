# Open the door, then vary the rooms

*Written 2026-12-24 at commit `5cb4ce9`. The code was read. Nothing was built, run or played for this report.*

## Summary on one page

**The game does not need more of everything. It needs four things, in this order: a way in, better rooms, more say for the player, and people who play it.** The combat, sound, music and boss presentation are strong and new. But a stranger who starts the game today is not told which key attacks unless they open a closed drawer or the settings, and by default the hero only shoots in the direction last walked. The rooms then repeat: there are five fixed layouts, and foes are picked and placed at random. After floor 3 no new kind of foe appears.

The plan has five releases before a final sealing phase. Each ends in a build you could hand in.

| Release | What the player notices | Size | Do old seeds change? | When |
|---|---|---|---|---|
| **1. A fair start** | No lost runs, keys on the floor, readable text, item text before taking, "what killed me", goals that don't run out, mouse aim | large, in 4 steps | no | before 4 January |
| **2. Rooms with a face** | 18 layouts, 18 planned groups of foes, nobody beside the door | large | **yes, once** | aim for 2 January, otherwise later as a whole |
| **3. Show and check** | Showcase stations, a view that shows the technology, fixes from watching people | medium | no | January |
| **4. Your build, your choice** | Take one of two relics, a win that can't be lost, relics that change the hero power | large, in 3 steps | yes | after release 3 |
| **5. One new foe, one new rule** | The Grave Guard, then bone grates | large, in 2 steps | yes | after release 4 |
| **Sealed** | Nothing new; it works on any PC | medium | no | the last weeks before hand-in |

**If only three things get done:** aiming apart from walking, rooms with planned groups, and a choice of two relics with readable cards.

**Realistic by 4 January:** release 1, and release 2 only if it is whole and you have played it. All three draft plans together would not fit. The limit is not writing code. It is testing, building, and above all you playing each step.

**What I need from you first** (all thirteen questions are in the section "Open decisions"):
1. When is the hand-in?
2. May mouse and arrow aiming become the default, also for existing settings?
3. May all seeds change once for the new rooms?
4. Which two to five friends could play?
5. May three visible things change: plain menu labels, no account window at the start, and Trials after any first win?

**What nobody knows yet:** whether any of this makes the game more fun. No person except you has judged it. That is why people are part of the plan and not an extra at the end.

**How to read the labels**

| Label | Meaning |
|---|---|
| **[F]** | Fact: read in our code or result files, or on the linked page |
| **[M]** | Calculated or simulated, or measured with bots. True for the model, perhaps not for people |
| **[O]** | Opinion: a judgement, by me or by the linked source |
| **[G]** | Guess: must be settled by a test or by playing |

Links marked *(search result only)* were not opened by the researchers. Sizes compare with finished work: **small** is the parry hint (`bcc8569`), **medium** is coins and shops, **large** is the hero signatures. I give no hours or days, because nobody has measured them.

## Where the game stands: strong fights, thin rooms, a hidden front door

### What is already good and should stay

- **The base is unusually solid [O].** There are 8 heroes, 3 audited bosses, 74 items, 19 synergies, 43 achievements, 6 Trials, a Daily Rite, a server that calculates the score itself, and about 90 test suites [F].
- **Progress unlocks variety, not power [F].** Nothing you buy is a permanent stat upgrade. Vestments are sidegrades that swap part of the starting kit for a relic. Keep that.
- **Good teaching already exists in places:** signs on doors, boss phase banners that say what to do, and the parry hint. New hints should copy the parry hint.
- The comfort settings (Calm Picture, text size, key rebinding) are better than usual for a student project [O].

The four older reports in this folder remain valid for their topics and are not repeated here: art style (`Veilbound HD pixel art upgrade`), boss craft (`Veilbound boss update plan`), items and heroes (`Veilbound content expansion plan`), and hits, sound and effects (`Veilbound effects and game feel`).

### The twelve weaknesses that matter most

| # | Weakness | Evidence |
|---|---|---|
| 1 | By default the hero shoots only in the direction last walked. A ranged hero can't walk back and shoot forward | [F] `PlayerController.cs:1131-1158` |
| 2 | The attack key stands only in the closed stats drawer (Tab) and in the settings. Nothing that appears by itself in the first minutes names it. There is no mouse aim and no gamepad support in a run | [F] `HUD.cs:898-924`; `project.godot`, `[input]` |
| 3 | New Run, Daily Rite, Trial and Restart delete a saved run without asking | [F] `GameManager.cs:185-187` |
| 4 | After closing the game and continuing, Soul Ash for bosses already beaten is lost: 19 instead of 25 in one example | [F] `_bossesThisRun` is only in memory |
| 5 | Free items are taken blind. Their text exists but is set invisible. Only shop wares show a card, and only a relic that completes a synergy shows a badge | [F] `ItemPedestal.cs:123-139, 160-177` |
| 6 | The death screen doesn't say what killed you | [F] |
| 7 | Five layouts for every floor. 70% of floors repeat one | [F] and [M] |
| 8 | Each foe is a separate random pick at a random spot. On floor 1, 29% of fights have only one kind | [F] and [M] |
| 9 | A frozen Shooter still shoots, and a frozen Charger still rushes | [F] read in the code: `CanAct` is always true. Not yet seen in play |
| 10 | Treasure rooms and bosses offer one item. Taking it is not a decision | [F] |
| 11 | From floor 3 on, the trapdoor puts the win at risk without saying so. The portal returns only after the next boss, and a death before that counts as a loss | [F] `RoomManager.OpenWayDown`; `VictoryPortal.cs:94` is the only place that counts a win |
| 12 | Players who don't win run out of goals at about 20 runs | [G] from the achievement list |

### What the bot numbers say, and what they don't

Against the first boss the Bladesmith needs 17.1 s and the Wanderer 46.7 s [M]. This looks like a pure balance problem, but part of it is aiming. The bots play with arrow keys in four directions, **not in the default mode**. When both heroes stand still and only attack, about half of the gap remains [M].

So aiming comes first and hero numbers later. Whoever changes damage today is tuning against a moving target.

### Two open bugs touch what the project promises

- One benchmark fight of the Stormcantor stood still until the 45 s limit, with foes left. It could be a bot fault or a real trap for players.
- The Weaver's fight differs when the licensed art is missing. That weakens the sentence "same seed, same fight" for anyone who clones the repository.

Both are in `vault/04_Roadmap.md`. The last full test run is not completely green either. The run at 22:07 on 23 December passed 87 of 87 suites. The later run at 23:20, with one more suite, passed 86 of 88: two freeze suites that draw through ANGLE failed and then passed alone [F]. A fresh full run at the end of release 1 settles whether they are only sensitive to load.

## What the evidence says: sameness is the usual complaint, and help must come early

### First hour: the largest gap is input, and short help beats long help

- In a shooting test with 16 experienced players, a mouse gave 28.1 hits a minute and a gamepad 21.7 ([York University](https://www.yorku.ca/mack/FuturePlay2.html)) [F]. It was a first-person task, so for us it is only a hint. No study was found that compares walk-direction, four-way and free aiming.
- The best tutorial study had over 45,000 players. In the most complex of three games, help at the right moment raised play time by 29%. In the two simple games tutorials brought no clear gain ([Andersen et al., 2012](https://grail.cs.washington.edu/projects/game-abtesting/chi2012/chi2012.pdf)) [F]. So we want a few short hints, not a tutorial level.
- A well-known rule is at most eight words on screen, shown only to someone who needs them ([George Fan's advice](https://gamedeveloper.com/design/gdc-2012-10-tutorial-tips-from-i-plants-vs-zombies-i-creator-george-fan)) [O].
- The Binding of Isaac hid its item effects for years. Its author later said "I should have done this years ago" ([interview](https://www.cubed3.com/features/interviews/edmund-mcmillen-discusses-the-binding-of-isaac-repentance)) [O]. A fan mod that shows them has about 4.5 million subscribers ([Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=836319872)) [F].
- Microsoft recommends text at least 18 px high at 1080p on PC ([guideline 101](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101)) [F]. That is 12 px on our 1280x720 canvas [M]. About 40 places in our scripts and scenes set sizes from 9 to 11 [F], and the setting "Small" shrinks them further. Step 1.2 fixes this.

### Rooms and foes: planned pieces, dealt by chance

- Repetition or too little variety is among the main complaints in 13 of 15 roguelites, most of them by small teams [M]. This is our count over automatic review summaries such as [this one](https://vaporlens.app/app/1037020/scourgebringer), so it is good for ranking and not for exact shares.
- In a study of Steam reviews, 57% of negative reviews name bad design and 17% name bugs ([Game Developer](https://gamedeveloper.com/business/steam-reviews-study-suggests-bad-design-not-bugs-irks-players-most)). The median negative review came after 6.6 hours ([PC Games Insider](https://www.pcgamesinsider.biz/news/67005/report-bad-design-is-the-no1-complaint-of-steam-user-review-authors/)) [F]. The data is ten years old and covers all genres.
- Enter the Gungeon's designer called hand-made rooms "more fun and more fair" ([interview](https://gamedeveloper.com/design/q-a-the-guns-and-dungeons-of-i-enter-the-gungeon-i-)) [O]. The generator only joins them, and its first stage draws from nearly 300 ([analysis](https://www.boristhebrave.com/2019/07/28/dungeon-generation-in-enter-the-gungeon)) [F].
- Slay the Spire uses written enemy groups, starts each act with easy ones, and doesn't repeat a group within the next two fights ([wiki](https://slaythespire.wiki.gg/wiki/Monsters)) [F].
- Foes that differ only in speed, damage or health get the same answer from the player every time ([Harvey Smith](https://www.gamedeveloper.com/design/designing-enemies-with-distinct-functions)) [O]. A new foe must therefore ask a new question.
- **Against "harder is more fun":** 143 people rated top-down roguelike levels, and difficulty and enjoyment were almost unrelated ([Biemer and Cooper](https://pcgworkshop.com/archive/biemer2024solution.pdf)) [F]. These were short level pieces limited by stamina, not live combat, and an earlier study of another game found the opposite. So it only says: don't assume it.

### Floors: one clear rule each, and hazards can annoy

Hades gives each area one idea, such as islands in magma ([its level designer](https://threadreaderapp.com/thread/1311777010239193088)) [F]. But hazards need care: Supergiant later reduced magma damage to foes ([patch notes](https://supergiantgames.com/blog/hades-the-high-speed-update-patch-notes)) [F]. One hazard done well is a better bet than three [O].

### Builds: two to choose from is the right size for us

- Two simulations were made for this project. With only treasure and boss relics, 10% of runs complete a pair or set today, and 31% with a choice of two. With shops included, it is 33% against 55% [M]. **Neither covers a choice in treasure rooms alone, which is what this plan builds.** That has to be simulated first.
- More choice is not bad in itself. Over 50 experiments the average effect of "too much choice" was near zero ([Scheibehenne et al.](https://abcwest.cogs.indiana.edu/pmwiki/pdf/scheibehenne.options.2010.pdf), *search result only*) [F].
- Items help some heroes far more than others. A build cuts the Wanderer's boss time by 38%, but the Vow-Keeper's by only 12% [M]. These numbers are older than the hero powers.

### Bosses: three is few, but forms are cheaper than new bosses

Gungeon has three bosses for each of its first four floors ([wiki](https://enterthegungeon.wiki.gg/wiki/Bosses)) and Slay the Spire three per act ([wiki](https://slaythespire.wiki.gg/wiki/Bosses)) [F]. Hades instead reworks its bosses in an optional difficulty condition called Extreme Measures, which its creative director says changes each fight "quite dramatically" ([Game Rant](https://gamerant.com/hades-interview-early-access-release-dlc-covid/)) [O]. In a small study with 41 people, fairness was the most important part of a good boss ([Wood and Summerville, 2019](https://exagworkshop.institutedigitalgames.com/archive/wood2019battles.pdf)) [F].

Our bosses are the best part of the game [O]. They can wait.

### Long-term goals: many players never win, so goals can't all need a win

- Shares of Steam owners who ever won once: Hades 46.5% ([Steam](https://steamcommunity.com/stats/1145360/achievements)), Dead Cells 40.4% ([Steam](https://steamcommunity.com/stats/588650/achievements)), Enter the Gungeon 20.8% ([Steam](https://steamcommunity.com/stats/311690/achievements)) [F].
- In our game 14 of 43 achievements need a win, and the Trials need a win on **Hard** [F].
- Everything with a fixed price in the Soul Ash shop costs 265, while one-time rewards alone pay 305 [M]. After that the currency has almost no use.
- Over 128 experiments, positive feedback raised people's own motivation and expected rewards lowered it ([Deci, Koestner and Ryan](https://depts.washington.edu/techdocs/papers/deciExtrinsicRewardsAndIntrinsicMotivation99.pdf)) [F]. So "you reached floor 6 for the first time" is worth more than another coin [O].

### Story: agree on one idea before writing more text

Only about half of Hades' first-time winners finish its main story (46.5% and 23.2%, same Steam page) [M]. What the game must say belongs in the first runs and on the death screen. Our real problem is that the texts disagree: tears, shattered timelines, a Void, a Bazaar, a debt and an oath are all mentioned, and nothing says what the Veil is [F].

### Online: small extras, no big investment

- In Dead Cells 23.2% of owners ever finished a daily run ([Steam data](https://api.steampowered.com/ISteamUserStats/GetGlobalAchievementPercentagesForApp/v2/?gameid=588650)) [F]. With a class of players, our board will often be empty [G].
- In a survey of 178 players, daily and seasonal rewards were mostly liked, but some felt them as a chore ([Frommel and Mandryk, 2022](https://research-portal.uu.nl/ws/files/140472596/3549489.pdf)) [F]. The proposed EU KIDS Act lists streaks that punish a child for not returning ([Commission](https://digital-strategy.ec.europa.eu/en/faqs/kids-act-explained)) [F]. It is not law. The simple answer is no streaks.
- Input replays are out: Godot says its physics "is not deterministic" ([docs](https://docs.godotengine.org/en/stable/tutorials/physics/physics_introduction.html)) [F].

### Proof: few people find problems, but they can't prove fun

- In a re-sampled usability test, five users found 85% of the problems on average, but only 55% in the worst group ([Human Factors International](https://humanfactors.com/newsletters/enough_is_enough.asp)) [F].
- Age of Empires II tested its tutorial with 16 people and changed it six times along the way. In the end 30 of 31 problems had a fix, and the last six people met none of the repaired ones ([Medlock et al.](https://jpattonassociates.com/wp-content/uploads/2015/04/rite_method.pdf)) [F]. We copy this method.
- One university's game rubric gives its top marks for process only if rejected ideas are shown with reasons ([Carnegie Mellon](https://www.cmu.edu/teaching/assessment/examples/courselevel-bycollege/cfa/tools/rubricsplayables.pdf)) [F]. Your school may judge differently.

## The plan: five releases, each one a finished game

### Rules for every step

1. One change, one test, one commit. A bug gets a failing test before its fix.
2. You play each release before the next one starts.
3. What is not ready on its stop date moves on. Nothing half-finished goes into a build.
4. `HUD.cs` stays untouched. Additions go into `HudSkin.cs`.
5. Three questions for every new thing: Does it ask the player something new? Can a blade hero and a ranged hero both answer it on Normal without the dash? Could you name the difference afterwards? One "no" cuts it.

### Release 1: a fair start (before 4 January, no seed changes)

#### Step 1.1: nothing gets lost, and effects keep their word (medium)

| Change | Design |
|---|---|
| Ask before deleting | If a run is saved, New Run, Daily Rite, Trial and Restart ask: "This ends your saved run on floor N." The button "Keep it" has the focus. One shared helper |
| Safe run file | Write to a second file, then swap, and keep the last good one. If a file can't be read, say so |
| Bosses stay counted | Save the bosses beaten with the run, so Soul Ash is right after Continue |
| Restart repeats the mode | A Daily restarts as the same Daily, a Trial as the same Trial. A locked hero can no longer slip into a ranked run |
| Freeze | A frozen ordinary foe can't act, its timers wait, and a frozen rush ends. Bosses keep their own rule |
| Plague champion | On death a green mark for 0.6 s, then a cloud of radius 48 for 2.5 s. One damage at most per cloud, two clouds at most |
| Volatile champion | The body swells for 0.45 s before it bursts |
| Last foe | Clouds and swelling bodies vanish when the room is won, as bullets do |

- **Files:** `SaveManager.cs`, `GameManager.cs`, `ProgressionManager.cs`, `MainMenu.cs`, `PauseMenu.cs`, `GameOverScreen.cs`, `ReliquaryModal.cs`, `BaseEnemy.cs` and a new `PoisonCloud.cs`.
- **Tests:** a frozen Shooter, Turret and Charger do nothing for the whole freeze (this must fail first). A run saved on floor 3, closed and won pays 25. A broken file falls back to the good copy. Run the wave of eight before and after. It uses each hero's base kit, so it measures the Stormcantor only. No hero starts with a freezing item, so add one small bot run each with Bellshatter, Winter's Hymn and the Hourglass of Time given at the start.
- **Done when:** no button can delete a run without a question, and the wave and the three item runs show how much freeze changed.

#### Step 1.2: a stranger understands the first ten minutes (medium)

- **Aim with the keys that exist.** *Hybrid* becomes the default: arrows and F both attack. While an arrow is held, it wins over F. Today F wins, so arrows seem broken to someone who holds F.
- **Old settings files** move to Hybrid once, with a marker (`ControlsVersion = 2`), so a later choice of the old mode stays. The marker is needed because the first launch already writes the old default into the file [F].
- **Keys on the floor.** The empty first room shows three worn marks: move, attack, dash. They are plain key labels with the real key names, and each fades for good once used. The Trial without a dash shows no dash mark.
- **Readable text.** At Normal text size no text is drawn below 12 px on the 1280x720 canvas. One lower limit in `UiFonts.ApplyTextScale` covers all places at once, so `HUD.cs` stays untouched. "Small" remains the player's own choice and may go lower.
- **Plain labels** (question 13). PLAY, CONTINUE, DIFFICULTY, SETTINGS, QUIT, and SAVE & EXIT TO MENU. The gothic words stay in headings.
- **No account window at the start** (question 13). Today it opens by itself on purpose. From now on it opens only from its own button.
- **The goal is named on floor 1:** "Three floors down, the Veil Sovereign waits."
- **Item cards before taking.** Free items reuse the shop's appraisal card, and the existing synergy badge stays. Within 170 px a free item shows its name, kind, effect in one line, "Mothkin 1 of 3" or "pairs with your Solar Core", and "Replaces your Y". A curse says so before you take it. No card appears while the room is locked, and only the nearest item shows one. The banner after taking still closes the way you asked for; only its small text grows from 11 to 12 px.
- **"Felled by the Charger's rush"** on the death screen, with one tip that fits. A new method `HurtBy(amount, cause)` sits beside `TakeDamage`, so the old tests keep working. The type is called `HurtCause`, because `HitSource` already exists. The cause is stored only if the hero can be hurt at that moment, otherwise a blocked hit would hide the real killer.
- **Three hints and no more,** each at most three times, until done once: hit back to regain health (Rally), a bomb opens a cracked wall, and cleared rooms recharge your item.
- **Clear exits from floor 3 on:** the portal says "FINISH THE RUN · victory". The trapdoor says "GO DEEPER · the next portal is behind the next boss". A win that can't be lost follows in release 4.

- **Files:** `SettingsManager.cs`, `PlayerController.cs`, `ItemPedestal.cs`, `GameOverScreen.cs`, `Trapdoor.cs`, `VictoryPortal.cs`, `DifficultyScaler.cs` (text), `UiFonts.cs`, `MainMenu.cs`, the menu scenes, and the roughly ten places that damage the hero. New: `FloorKeys.cs`, `GuideHints.cs`, `HurtCause.cs`.
- **Tests:** arrow beats F; an old file moves once and a later choice stays; rebound keys show the new name; all 74 item texts fit their card at each text size; no UI scene draws text below 12 px at Normal size, and none overflows because of it; every damage source has a name, also when the shooter is already dead; two hints never show at once.
- **Done when:** a person who has never seen the game attacks within 60 seconds without help.

#### Step 1.3: goals that don't run dry (medium)

None of the three draft plans had this. It is the cheapest answer to weakness 12.

- **Trials open after the first win** on any difficulty, not after a win on Hard (question 13). This replaces an earlier design decision (`docs/design.md`, the difficulty ladder), so it needs an entry in the decision log. Move `mode:trials` to the achievement "Veil Piercer". Profiles that already won get it at the next start.
- **New achievements, mostly on things the game already counts** (proposed ids). Only the three depth goals can use a counter as it is:

| Id | Goal | Counter |
|---|---|---|
| `depth_six`, `depth_nine`, `depth_twelve` | Reach that floor | `max_floor` exists |
| `hard_chorus` | A Hard mark with all eight heroes | New, counted from the saved marks |
| `all_trials` | Win all six Trials once | New, counted from the six saved Trial wins |
| `daily_three`, `daily_seven` | Finish a Daily Rite on that many different days. The days need not be in a row | New: distinct dates, with the last counted date stored. Today's `daily_runs` counts every finished run, so seven quick deaths on one day would be enough |
| `untouched_three` | Beat each of the three bosses once without losing health in the fight | New, one mark per boss. Today's `unscarred_floors` doesn't record which boss it was |

- **Old profiles catch up.** Today an achievement is checked only when its counter changes [F]. A profile that has already reached floor 12 would get none of the depth goals before floor 13. So when a profile loads, the derived counters are rebuilt and all counters are checked against the catalog, without pop-ups and without counting as earned in this run.

- **Rewards are titles, and others can see them.** Today the best title appears only on your own main menu's account button, not on the end screen or the leaderboard [F]. `BestTitle()` knows three fixed ids and `TitleName()` their names, so both must learn the new ones. The end screen shows the title in this step. The leaderboard would need a server change and waits for the online part.
- **"Next goals" is never empty.** If no counter is running, it suggests the next hero mark, an open Trial or the next depth.
- **Honest Soul Ash.** When nothing is left to buy, the end screen no longer says "to spend in the Reliquary".

- **Files:** `AchievementCatalog.cs`, `ProgressionManager.cs` (check on load, new counters, `BestTitle()`), `GameOverScreen.cs`, `ReliquaryModal.cs`.
- **Tests:** a full profile still gets a suggestion; an old profile with a win has the Trials; an old profile with `max_floor` = 12 has all three depth goals after the next start, without a pop-up; two Daily runs on one date count once; every new title can appear; the new ids match the server's pattern, so no deploy is needed.
- **Done when:** a profile without any win still has at least three open goals it can reach.

#### Step 1.4: point and strike (medium, a commit of its own)

- The left mouse button attacks towards the pointer, in all directions. Of mouse and arrows, **the one pressed last wins**, and F only counts when neither is held. Playing with the keyboard alone stays complete.
- The right mouse button dashes in the walking direction (question 4). Shift stays.
- A slim light cross with a dark edge replaces the arrow during a run.
- **Technical trap:** the mouse must not simply be added to the existing action. The code asks "is it pressed?", which also sees clicks on menus and a button still held from the menu. The mouse needs its own state, filled from unhandled input and cleared on pause, on losing the window and on a scene change.
- **Balance:** no hero number changes here. Add the mode to the bots, with 0.25 s delay and aim errors of 3 and 8 degrees. If the Wanderer beats the Goliath in under 38 s, which is the test's existing alarm, report it and ask.

- **Files:** `project.godot`, `PlayerController.cs`, `SettingsMenu.cs`, `PauseMenu.cs`, new `AimCursor.cs`, `test_boss_fights.gd`, `test_balance_benchmark.gd`.
- **Tests:** eight pointer angles at three window shapes; a click on a menu never attacks; the Pyre charges and releases; arrows still work.
- **Stop date:** not started after 30 December. If late, it becomes the first step after 4 January.

**End of release 1:** full test run, Windows export, one evening of play by you. Then the first two people play this build, whether or not release 2 is in work. This is a complete stopping point.

### Release 2: rooms with a face (all seeds change once)

**Goal:** no layout and no group of foes appears twice in a run of three floors.

Six layouts and six groups per floor are enough for that. A floor has 2 to 6 fights, which two separate simulations of the floor generator confirm [M].

#### Step 2.1: the version number comes first (small)

- One constant `ContentVersion`, one field in the save, and one new local database column as migration 3. Two tests that expect schema 2 must be updated: `test_progression.gd:61` and `test_cloud_sync_game.gd:41`.
- A **fingerprint test** hashes the grid, relics, foes and drops of floors 1 to 4 for three seeds and one Daily date. If the hash changes and the number doesn't, the test fails.
- A run saved on the old version opens normally and says: "The dungeon has changed since you saved. Rooms you have not cleared are new." A Daily played across two versions is not ranked.

#### Step 2.2: eighteen layouts

- They are text grids in a C# catalog with permanent ids. The grid is centred: its origin moves from (120, 90) to (154, 108).
- A pure function `FloorPlan.Make(seed, floor, grid, mode)` deals layout, mirroring and group to the rooms when the floor is made. The order in which you walk can't change anything, and nothing extra must be saved for each room.
- **Foes have no path finding.** They walk straight at the hero and stop at a flat wall in front of them [F]. So stones form small blocks, no straight side is longer than three cells, and there are no pockets.
- **Two of today's five layouts break this rule and are redrawn.** `stone_rows` has solid bars of six and five cells today [F]. It becomes bars of at most three with gaps of at least two cells. `heart_stone` is a closed 4x4 block of stones and pots [F]. It loses its four corners and becomes a rounded block, whose straight sides are two cells long. That makes 3 layouts kept, 2 redrawn and 13 new.

| Floor 1: open, easy to read | Floor 2: pillars and sight lines | Floor 3: islands and broken lanes |
|---|---|---|
| `open_arena` (exists) | `cross_pillars` (exists) | `stone_rows`: two rows of short bars with gaps (redrawn, today "pits") |
| `corner_stones` (exists) | `orbit`: eight single stones on a wide circle | `heart_stone`: a round block of stones and pots (redrawn) |
| `two_graves`: two flat blocks of 1x3 | `crescent`: five stones in a shallow arc | `three_lanes`: bars of three with wide gaps |
| `long_aisle`: single stones along the middle line | `twin_columns`: two rows of four pillars | `throne_steps`: short blocks facing the middle |
| `broken_ring`: single stones, two sides open | `star_map`: nine scattered stones, three pots | `four_islands`: four 2x2 blocks off the axes |
| `urn_garden`: fourteen pots, two stones | `split_nave`: two broken rows, off centre | `narrow_waist`: two blocks that leave a wide middle |

From floor 4 on, all 18 are shuffled. The looks of the three floors then take turns, with their own names, instead of repeating floor 3 for ever.

#### Step 2.3: eighteen groups

S is a Slime, F a Fly, H a Shooter, A a Chaser, C a Charger and T a Turret.

| Floor 1 | Floor 2 | Floor 3 |
|---|---|---|
| `first_steps` 2S | `bull` C 2F | `sentry` T 2A |
| `swarm` 3F S | `hunt` 2A H | `battery` T H 2F |
| `watcher` H S | `crossing` 2C S | `stampede` 2C 2A |
| `cover` H 2F | `press` 2A 2S | `siege` 2T 2S A |
| `hop` 2S F | `volley` 2H C | `gauntlet` 2H 2C S |
| `crowd` 2S 2F | `flock` 4F H | `court` T C H 3F |
| 3.0 foes on average | 3.5 | 4.5 |

- The averages equal today's [M], so scores should stay comparable. Difficulty may still rise, because a planned Shooter behind cover is harder than a random one [G].
- `first_steps` always goes to the fight nearest the start.
- Floor 1 gets a third kind of foe, and never more than one Shooter in a room. If it is too hard for beginners, H becomes F in two lines of data.
- On harder modes, in cursed rooms and on deeper floors, foes of the group's own kinds are added until today's count is reached. Shooters and Turrets are never added on floor 1, and elsewhere a room holds at most two of each. `siege`, `volley` and `gauntlet` already hold two, so they grow only by their other kinds.
- **From floor 4 on** the groups come from floor 3's list. Today's count grows at floors 5, 8, 11 and 14 [F], and the added foes follow it. No group repeats within a floor while unused ones are left. Groups do return from floor to floor, and no new kind of foe appears there. The new layouts and looks carry the change until release 5.

#### Step 2.4: fair places and a proper way to the boss

- Stones are placed first, then foes on marked places. A mark is at least 220 px from every door, 40 px from stones and 48 px from the next mark. Today one foe in 20 starts within 120 px of the hero [M].
- At least two fights lie between the start and the boss. Today it is only one on 13% of floors [M]. If a map has fewer, it is drawn again from the floor's own generator, at most 20 times.
- The Fly gets drawn wings and the Turret a stone base with an eye. Today both are recoloured slimes [F].
- The banner of floor 3 still says "Chasers & Shooters Awaken" and must change.

- **Files:** new `RoomLayoutCatalog.cs`, `EncounterCatalog.cs`, `FloorPlan.cs`, `ContentVersion.cs`; changed `RoomLayoutGenerator.cs`, `Room.cs`, `RoomManager.cs`, `DifficultyScaler.cs`, `SaveManager.cs`, `ProgressionStore.cs`, `ContentValidator.cs`, `ActorVisual.cs`.
- **Tests:** every layout in four mirrorings has a path as wide as the hero between all doors and marks; one foe of each walking kind reaches a **moving** hero from every mark, also in the two redrawn layouts; no room breaks the limits for Shooters and Turrets in any mode; 1,000 runs without a repeat; the same plan for any walking order. Check the fixed seeds 11 and 4242 again.
- **Balance check:** damage taken within 20% of today, with one blade and one ranged hero, on `watcher`, `volley` and `siege` as well as the old wave. Look at the fight that stood still in the same step.
- **Done when:** the tests pass, you have played two runs, and you can describe one room from memory.
- **Release rule:** freeze on 2 January. If it is not whole by then, it waits as a whole and the build of release 1 stays the current one. Hand the new build out after 00:00 UTC. While this is being built, nobody plays a signed-in Daily Rite on an unfinished build.

### Release 3: show it and check it (January, no seed changes)

**If the hand-in is early, this release moves in front of release 2.** The Glass View then leaves out the layout and group ids, which don't exist yet, and the stations are checked again after release 2.

#### Step 3.1: three showcase stations (medium)

The demo profile with seed 11 exists already [F]. It gets a menu entry and three starts: the first floor, the Goliath with a blade, and the Sovereign with a fixed set of relics. One key restarts a station. A fallen hero stands up again, and a sign says so. Everything works offline.

#### Step 3.2: the Glass View (small to medium)

This is a thin layer for the showcase only. It shows the seed, the layout and group ids, the boss's current attack, the planned warning time beside the smallest one allowed, the frame time and the offline queue. It only reads, and a test proves that a boss fight is identical with and without it. It makes your best engineering visible to people who won't read code.

#### Step 3.3: watch people, fix, watch others (medium)

- A **run log**, off by default and stored only on this PC. It has one line each for the run, room, hit with its cause, choice, boss and end. It draws no random numbers.
- The first two people have already played after release 1, with notes by hand. Fix what they ran into, then watch two others on the current build. One person is kept for the sealed phase. The guide is below.
- Measure one weak laptop: fullscreen against a small window, Low Graphics on and off.

#### Step 3.4: only then the hero numbers (medium)

Change one thing at a time, with at least ten bot trials per hero instead of three. The target bands are guesses: each hero between 0.7 and 1.4 times the middle value in the wave, and the Bladesmith at least half the Wanderer's time against the Goliath. Heroes come first, and foes' health last.

- **Done when:** the stations have run three times in a row without a repair, and the table "problem, change, seen again" has its first full round.

### Release 4: your build, your choice (three steps, each playable alone)

#### Step 4.1: take one of two (medium)

- Treasure rooms show two relics 200 px apart. Take one, and the other crumbles. At most one of them only raises a number. Boss, shop and secret rooms keep one item, so a boss relic stays a surprise.
- Both leave the pool and both are saved. The second is drawn from its own stream.
- **Before building:** simulate treasure rooms alone. If pairs rise by fewer than 8 points, consider the boss too.
- **Limit:** if bosses fall more than 10% faster, weaken the relics and don't strengthen the bosses.
- **Why not in release 2?** With a version number a second seed break is cheap, and only separate releases can tell us which part players liked. The code also assumes one item per room in at least five places.

#### Step 4.2: the win is safe (medium, a commit of its own, only with your yes)

- When the third boss falls, the win is stored in the save. The portal goes home and the trapdoor goes on.
- Portal, death, restart, New Run, Daily and Trial must **all** pass through one function that pays the win exactly once. Without that, a secured win could disappear when someone presses Restart.
- Deep runs gain the 2,000 points for a win, before the difficulty factor. The server code in the repository accepts a victory at any depth [F].

#### Step 4.3: relics that change the hero power (large)

This is the best long-term reason to play another hero [O], because one relic plays differently on each.

| Relic (proposed id) | Effect |
|---|---|
| `impatient_rosary` | The hero power needs one hit or count less |
| `echoing_vow` | The power also strikes the nearest foe within 120 px, for half |
| `long_memory` | Counts don't fade, and jump to the nearest foe when their bearer dies |

Two status reactions follow if these feel good. Burn on a slowed foe bursts, and a full bleed on a poisoned foe spreads the poison. A reaction never triggers another one. Test each with a blade, a ranged hero, the Pyre, the Vow-Keeper and the Tithe Warden.

- **Done when:** in three runs with different heroes you can say what your build was.

### Release 5: one new foe, one new rule (two steps)

#### Step 5.1: the Grave Guard (medium)

It asks a question no foe asks today: *are you standing too close?*

- 20 health, speed 70. Within 80 px it stops and raises its sword for **0.55 s**, strikes once in a cone of 80 px, then rests for **0.9 s**. The direction locks 0.25 s before the strike. All numbers are guesses.
- Fair to both: a blade hero needs one step back of about 40 px and can walk about 100 px in that time [M]. Then comes its opening. A ranged hero meets a slow wall that takes space away.
- A fitting figure is already on disk, from the same art pack as the Bladesmith's. It needs a helmet or tint so nobody mixes them up, and a drawn version for a copy without the packs.
- It joins two new groups, on floors 1 and 2.

#### Step 5.2: bone grates on floor 1 (large, the first hazard costs most)

- One or two grates in half of the rooms. They rattle for 0.9 s, spikes rise for 0.5 s, and they rest for 2.6 s. They sleep for the first 2 s and switch off when the room is won. They never appear in the first fight or in boss rooms.
- They hurt foes too, but never take a foe's last point. They help and can't win a room alone.
- No grate lies where a blade hero must stand to reach a Turret.
- **Test:** the slowest hero leaves the middle on foot within the warning, without the dash.

**Then stop and choose.** If time remains, take **one** from this list, in this order: the thread foe (ties a visible thread to an ally, which then takes half damage), a second form of the Goliath whose furnace is out, or endless floors that each carry one announced burden.

### Story and online run beside the releases

**Story (small, needs you).** Write one private page of at most 300 words. What is the Veil? What do the three bosses guard? What does the Broker want? A proposal that fits what exists: *the Veil keeps what the dead still owe; three keepers guard it; your debt is down there too.* Accept it, change it or throw it away. Then the words that contradict it are cleaned up, and the Broker gets about six lines that name what killed you. Endings wait until you have decided this.

**Online (medium, one deploy by you).** Everything is prepared and tested against a local Worker:

1. A run id, so no run is stored twice.
2. The content version on each run, so two builds don't mix on one Daily board.
3. A way to delete an account, and a limit on sign-in attempts. If classmates play, this matters more than any new board [O].

The database migration goes first, then the Worker. The game works without the deploy. Two things need no deploy: remembering the sign-in in encrypted form, and showing yesterday's Daily board.

### Sealed: the last weeks

- Stop new content four weeks before the hand-in [G].
- Full tests with `-Heavy` and `-Cloud`, and `-BossMatrix` once.
- Try the build on a PC without Godot and .NET.
- Bring `README.md`, `docs/architecture.md` and `docs/QA_CHECKLIST.md` up to date.
- Settle why the Weaver's fight depends on the art packs, or state it openly.
- The last new person plays, and there are three rehearsals of the demonstration, one of them without internet.

## What we deliberately don't do

| Idea | Why not |
|---|---|
| New heroes | Eight are plenty. A ninth changes the Daily's hero of the day, so the server has to change first [F] |
| A fourth boss or a mini-boss | About 1,000 lines plus rig, sound and audit [F]. The rooms are the weak part, not the bosses |
| Many new relics | They make pairs rarer unless pairs grow too [M] |
| Second waves in rooms | They touch everything that waits for the last foe: doors, coins, music, slow motion. High bug risk for a small gain |
| Three hazards, falling stars, the "tide" | First see whether one hazard is liked. The tide's +25% damage is a number, not a decision |
| 24 to 60 layouts | 18 already give no repeats on floors 1 to 3. More can follow at any time |
| Seven or more hints, or a tutorial level | Too many words get ignored. The screen itself should show more |
| A dash hint after taking damage | It could suggest that the dash is needed. The key is only named once, on the floor |
| Endings, lore pages, 30 Broker lines | Text without an agreed idea is filler |
| Permanent damage or health upgrades | They would break the fair board and hide skill |
| Streaks, weekly chores, limited rewards | Some players feel them as duty, and regulators watch them |
| Hidden difficulty that adapts | It breaks "same seed, same run" |
| Replays, co-op, online telemetry | Physics is not deterministic, co-op is a project of its own, and telemetry raises privacy questions |
| Gamepad, for now | It can't be judged without a pad at hand. Until then the game is honestly "mouse and keyboard" |
| A second language, for now | All text is fixed in code. Decide before many more words are written |
| Changing the item banner | You asked for a banner that closes at any key. Cards before taking solve the real problem |

## Open decisions for you

| # | Question | Needed before | My recommendation |
|---|---|---|---|
| 1 | **When is the hand-in, and is there a list of what is judged?** | now | Ask your supervisor first. If it is before March, release 3 moves in front of release 2 [G] |
| 2 | May Hybrid (arrows and F, later also the mouse) become the default, and may existing settings move once? | step 1.2 | Yes. The old way stays inside it |
| 3 | May all seeds change once for the rooms, and again for releases 4 and 5? | release 2 | Yes. The game never shows a seed number, so no shared seed can break [F]. Only a Daily played on the day of the change is affected, and the release rule covers that |
| 4 | What should the right mouse button do? | step 1.4 | Dash. It is used far more often than the active item |
| 5 | May a Shooter appear on floor 1? | release 2 | Yes, one per room at most. Swap it for a Fly if beginners suffer |
| 6 | Does beating the third boss secure the win? | step 4.2 | Yes, but it is not urgent. The portal returns after every later boss, so only a death before the next one loses the win, and step 1.2 already says so. Deep runs get 2,000 more points |
| 7 | What is the Veil? | any new story text | Write the page yourself. Nobody else should decide it |
| 8 | Which friends can play, and when? | release 1 and later | Two right after release 1, two others in release 3 after the fixes, one at the end. Don't use everybody at once |
| 9 | Do you have a weak laptop? A gamepad? | release 3 | The laptop matters, the gamepad can wait |
| 10 | When would you deploy the server, and is the live one up to date? | the online part | After release 2, once, with everything together |
| 11 | Can you open the CraftPix licence page once and save its text with the date? | release 5 | Yes. We could not open it, and whether changed art is allowed is not settled |
| 12 | What must be declared about AI help? | the hand-in | Ask the school. As an example, an Austrian ministry paper asks that tools and prompts be documented ([PDF](https://www.bmb.gv.at/dam/jcr:3bc6eb26-f4b1-499c-a601-675e7fd6fa0f/ki_abarb.pdf)). Your school may have other rules |
| 13 | May the menu labels become plain, may the account window stop opening by itself, and may Trials open after any first win? | steps 1.2 and 1.3 | Yes to all three. The first two help strangers, and the gothic look stays in headings. The third replaces your earlier rule that a win on Hard opens the Trials |

## Playtest guide for two to five friends (one page)

**Prepare**
- Keep a copy of today's build, so you can compare it yourself. No session with a new person is planned on it, so there will be no "before" numbers from strangers.
- Give everyone in a round the same build. Start with a fresh profile.
- Write letters (A, B, C) and not names. Ask before you record the screen. For anyone under age, ask what consent the school wants.
- A person can see the game for the first time only once. With five friends, plan two right after release 1, two after the fixes in release 3 and one in the sealed phase. With fewer, drop the last round first.

**Say only this:** *"I'm testing the game, not you. Problems help me most. Please play as you like. I will be quiet."*

**During play (20 to 30 minutes)**
- Hand over the game at the title screen. Explain nothing.
- Stay silent and don't point. Help only after three minutes of being stuck, and write that down as a failure.
- Write facts with times: "4:10, died to the Charger, was looking at the wrong side."

**Tick for each person, with the time**

| # | Can the player do it alone? |
|---|---|
| 1 | Hit something within 60 seconds |
| 2 | Shoot one way while walking another |
| 3 | Leave the first cleared room |
| 4 | Only note it, no pass or fail: was the dash used, and when? |
| 5 | Say what a taken item does |
| 6 | Buy something, or refuse it on purpose |
| 7 | Say what took the last heart |
| 8 | Reach the first boss |
| 9 | Blade hero: strike at the gold flash. Ranged hero: name a safe spot |
| 10 | Start a second run without being asked |

**Afterwards (10 minutes)**
1. Watch three moments of the recording together. "What were you doing here? What did you feel?"
2. "Which room do you remember?"
3. "What is the goal of a run? What is this place?"
4. "What annoyed you most?"
5. "What would you do next in the game?"

**Then write one table:** problem, seen by, change, commit, seen again with new people?

**What the numbers can say.** Report counts with their range. "5 of 5" means between about 51% and 100% of all players. "4 of 5" means about 36% to 97%, and "3 of 3" about 38% to 100% [M]. Two people have a 75% chance to show a problem that hits half of all players, but only 36% for one that hits a fifth. So never write "players find it fun". Write "in round 1, 1 of 2 people found the attack key alone; after the fix, 2 of 2 new people did".

Friends are polite. What they *do* counts more than what they say.

## Risks and how the plan answers them

| Risk | How likely [G] | Answer |
|---|---|---|
| Too much is started and nothing is finished by 4 January | high | Release 1 is complete alone. Release 2 goes in whole or not at all |
| Nobody has time to play over the holidays | high | Start anyway, since the first repairs are visible in the code. Keep today's build |
| Foes get stuck behind the new stones | medium | Small blocks, bars of at most three cells, two old layouts redrawn, and a test with a moving hero |
| Floor 1 becomes too hard | medium | Swap the Shooter for a Fly in two lines, then watch a beginner |
| Mouse aim makes ranged heroes too strong | medium | Measure, report and ask. Numbers change only in step 3.4 |
| Mouse clicks leak from menus into the fight | medium | Own mouse state, a commit alone, tests for each window |
| Real freeze makes some items too strong | medium | Wave benchmark for the Stormcantor and a bot run for each freezing item, before and after |
| New seeds mix two builds on one Daily board | low | Release after 00:00 UTC. The server learns the version at the next deploy |
| The choice of two adds less than hoped | medium | Simulate treasure rooms before building |
| The Glass View grows into a project | medium | Three blocks of information, no graphs |
| A weak PC is too slow for the demonstration | unknown | Measure one laptop in release 3 and carry a recorded video |
| The hand-in is earlier than expected | unknown | Ask now. Then show and seal first, rooms afterwards |

## Conclusion

The research changed the question. It began as "what should we add?", and the honest answer is that most of the next value lies in things the game already owns but hides, wastes or repeats: texts of free items set to invisible, titles other players never see, six foes that never work together, a fairness audit no visitor notices. That is good news for one student with an agent, because finishing what exists is cheaper and safer than inventing more.

It also moves the bottleneck. With an agent, code is no longer the scarce part. Your evenings of play and your friends' first impressions are, and a first impression can't be repeated. Spend them carefully: one release, one evening, one honest table. I expect at least one confident idea in this report to be wrong. When testing shows which one, that will be worth more to the project than another feature.

## Sources

**Our own files.** The code at `5cb4ce9`, `docs/test-results.md`, `docs/boss-measurements.md`, `docs/balance.md`, `vault/04_Roadmap.md`, and the research notes in `research_notes/Veilbound whole game advancement/`:

| Topic | Notes |
|---|---|
| State of the game | `own_enemies_rooms_floors`, `own_builds_items_economy`, `own_first_hour_and_ui`, `own_meta_modes_online`, `own_tech_art_limits` |
| Aiming and seeds | `gap_aim_mode_confounds_hero_balance`, `gap_content_version_and_seed_breaks` |
| Other games and studies | `player_reception`, `run_structure`, `enemy_design`, `floors_and_rooms`, `build_variety`, `bosses_and_elites`, `long_term_goals`, `story_and_world`, `first_hour_and_ux`, `online_and_community`, `art_and_production`, `playtest_and_proof` |
| Draft plans merged here | `plan_diploma` (scope, showcase, group and layout lists), `plan_newcomer` (death screen, cards, hints), `plan_variety` (floor plan, Grave Guard, hero-power relics) |

For this report I checked these points in the code again: the order of shooting inputs, the damage method, freeze, saving, starting a run, room filling, the hidden item text, the shop card, the stats drawer, where titles show, how achievements are checked, today's five layouts, the way down after a boss, the Trials unlock and the schema tests. The other code claims come from the notes.

**Web pages** are linked where they are used. They were read by the researchers on 2026-12-24. A second check then compared the main figures with their pages.

**Weakest points of the evidence**
- Four sources were not checked a second time: Deci et al., Scheibehenne et al., Frommel and Mandryk, and the Carnegie Mellon rubric.
- Steam shares count all owners, also those who hardly played.
- Review themes come from automatic summaries.
- Game wikis are written by fans.
- Most design advice comes from successful games. Failed games with the same ideas are missing.
- The relic simulations were not repeated by the fact check.
- Every design number marked [G], every size and every date is a starting value and not a result.
