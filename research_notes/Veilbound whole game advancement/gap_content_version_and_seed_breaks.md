# Gap: content version and changes that break seeds

Date: 2026-12-24. Read from the code, nothing was run.
Marks: [F] read in the code, [R] my conclusion, [W] web page opened, [S] web search snippet only.
Short names: RM = `scripts/systems/RoomManager.cs`, Room = `scripts/systems/Room.cs`, SM = `scripts/systems/SaveManager.cs`, GM = `scripts/systems/GameManager.cs`, DB = `scripts/systems/DatabaseManager.cs`, W = `backend/src/index.js`.

## 1. The answer

**The one rule:** *A build has one whole number, `ContentVersion`. It goes up by one in every release in which the same seed and the same actions give a different run. Such releases start at a UTC day change, and a Daily Rite that was played on two versions is not ranked.*

| Question | Decision |
|---|---|
| One release or several? | **One first bundle ("content 2")**, then small batches. Changes that leave seeds alone go out any time |
| What decides if something is in the bundle? | It is ready on freeze day. If not, it waits for content 3. Nothing holds up the bundle |
| Ids in the save | `ContentVersion`; per room of the current floor the layout id (with mirroring) and the group id; the second relic of a choice; the boss form id |
| Version needed locally? | **Yes, first.** One constant, one save field, one column in the local database, one test. About half a day (guess) |
| Version needed on the server? | **Yes, but not first.** The client may send the number before the server knows it. The deploy is the user's step |
| Must a server change come before the bundle? | **No.** Without it, a Daily board can mix builds and that cannot be sorted out later. That is a small loss with few players, not a crash |

The only change here that does need the server first is a **ninth hero**, because it moves the hero of the day (section 5).

## 2. Why the notes disagree

All three describe a true part.

- `own_enemies_rooms_floors` is right that nothing breaks. The save holds the grid, themes, items and drops, but not what is in an uncleared room (SM:21-24, 56-64). That is made again from the seed on entry (RM:1259-1275). [F]
- `floors_and_rooms` is right that the player then meets other rooms than before. It offers "save the ids or accept it once". **Take both:** accept it for saves from before content 2, which hold no ids, and save ids from then on.
- `bosses_and_elites` is right for the boss. A boss that changes between two sessions is much more visible than a changed rock.
- `online_and_community` puts the version on boards in its second tier. That can stay, if the **local** number comes with the bundle.

New facts that make this easier:
- **No player can see a seed yet.** `RunRng.SeedCode` (RunRng.cs:78) is used nowhere else in `scripts/`. [F] So no shared codes exist that could break. Ship the bundle **before** seed sharing, and later show codes with the version, for example `2-1A9KX`. [R]
- **Ranked standard runs store no seed.** The client passes `null` (Game.cs:268) and the server writes `null` unless the run is a Daily (W:269-273). [F] Old standard rows cannot be replayed on any version, so nothing is lost there.
- **Standard seeds already differ between profiles**, because locked items stay out of the pools (ItemPool.cs:101, 149; ProgressionManager.cs:392-399). Only the Daily opens everything (ProgressionManager.cs:448). [F] "Same seed, same run" across players is a promise of the Daily only.

## 3. How the random numbers hang together

| Source | Decides | What a change does |
|---|---|---|
| `Stream("floors")`, one draw per floor (RM:129) | the seed of that floor's grid | a change in `GenerateFloor` alters the floors it applies to; other floors keep their seed |
| `ForRoom("content")`, order: curse, count, then per enemy kind, own seed and place, then layout and stones (RM:1259-1275, Room:732-747) | everything in a fight room | whatever changes a draw can move all later ones |
| the enemy's own seed (BaseEnemy.cs:124-175) | drop, champion, coin | changing champion odds or list can move the coin roll of that enemy; the room stays |
| `Stream("items")` plus the list of removed ids (RM:833-838, ItemPool.cs:110-153) | relics of treasure, shop, secret and boss | the state runs through the whole run: a change on floor 1 reaches floor 3 |
| `ForRoom("drop")`, `"shop"`, `"sale"`, `"curse"`, `"boss"` | one thing each | stay as they are if the cell and the lists stay |
| `BossRng`, keyed by class name and floor (BossRng.cs:23-31, BossBase.cs:50) | attack order and parameters | a form with a new key gets its own fight; the base form keeps its own |

Two traps:
- **A separate stream does not protect item draws.** The second relic of a choice can have its own stream, but it must leave the pool, and then every later draw picks from a shorter list. [R]
- **A new grid moves the cells.** All `ForRoom` streams contain the cell, so changing a floor's layout changes its fights, drops and shop too. [R]

## 4. Which recommended changes break seeds

"Saved run" means a run saved mid-floor on the old build and continued on the new one, **with the save fields of section 6**. "Daily" means two builds playing the same date.

| Change | What shifts | Saved run | Daily between two builds | Old board rows |
|---|---|---|---|---|
| **Room catalog**, 45-60 layouts for 5 | stones in every fight room; enemies stay if layouts are still drawn last | new stones in uncleared rooms of this floor | same foes, other rooms | stay; slightly different difficulty |
| **Safe spawns** (stones first, draw again) | places, and with them kinds and enemy seeds, so also champions and loot | new fights in uncleared rooms | other fights | stay |
| **Encounter groups**, pool by theme, Shooter or Chaser earlier | kinds, number, places, loot of fight rooms | new fights in uncleared rooms | other fights and other possible kills | stay, but **not comparable** if kills per floor change |
| **Waves** | adds foes | same; cleared rooms stay cleared | other possible score | as above: 35 points per kill (W:479) |
| **New enemy kind** in a pool | kinds in rooms of the floors where it appears | new kinds there | other fights | stay |
| **Champion odds or list** | trait, sometimes the coin roll, per enemy | uncleared rooms | other champions | stay |
| **Choice of two relics** | every item drawn **after** the first choice, through the pool | relics already drawn stay (`RoomItems`, SM:59). A treasure room without a saved second id shows one pedestal. Next floor: choice | other relics, stronger heroes | stay; new runs are stronger |
| **New relics, pool flags** (shop, Lantern Wisp), pools that skip useless items | all later item draws | this floor's relics stay, later ones differ | other relics | stay |
| **New trinket or Omen** | room drops, and the Omen in the shop | drops already rolled stay (SM:61); the Omen on the shop counter is drawn again on each visit (RM:1082) and can change | other drops | stay |
| **Boss forms** by seed and floor, in an own stream | only the boss of floors where forms exist | base form on this floor (no id in the save), forms from the next floor | other boss fight | stay |
| **Second boss for a floor** | as above | as above | as above, a big difference | stay |
| **Endless burdens, rooms or themes from floor 4** | floors 4 and deeper; a new look alone shifts nothing if the theme list keeps its length of 5 | nothing before floor 4 | same for most runs | stay; deep runs score differently |
| **Room counts** (RM:21-22) | the whole floor: grid, cells, fights, drops, which item lies where | current floor stays, its grid is saved; next floor new | another dungeon | not comparable: 120 points per room |
| **Guest rooms, elite room** | little if added last, from an own stream, into empty cells. Turning a fight room into one changes the coin shares and removes a fight | current floor has none; next floor yes | another map | stay |
| **Paid reroll** in the shop | nothing until someone pays, if it draws from an own stream; then later items | works at once | a choice only one build has | stay |
| **Weighting towards a synergy** | offers depend on what is held | later items | two players on **one** build see different offers | advice: leave it out of the Daily |

**No seed break, no waiting:** set progress on the pedestal, Plague's cloud and freeze (behaviour only), endless themes in turn, texts, art, sound, interface, records, codex, achievements, Unscathed marks without a loot change, the win counted at the third boss.

**Balance numbers** (damage, health, price, purse) move no draw, but the same seed and actions give another result. By the rule they raise the number as well. Collect them for a batch. Bug fixes that make a listed effect work may go out at once, unless they clearly move scores.

One worry in `own_builds_items_economy` can go: pools that skip items useless to the hero are fine in the Daily, because everybody plays the same hero that day (DailyRite.cs:26-33). [R]

## 5. What happens in each case

### A run saved mid-floor
- **Today, without any work:** it loads. Cleared rooms, grid, themes and items already drawn stay; uncleared fight rooms are filled by the new code. Unknown relic ids are skipped (RM:202-203). [F]
- **With the bundle:** a missing `ContentVersion` counts as 1. If it is not the current one, say one sentence on Continue: "The dungeon has changed since you saved. Rooms you have not cleared are new."
- Do **not** delete such runs and do not keep the old generator beside the new one. That would mean two generators to test, for a handful of saves. [R]
- **A save opened by an older build** is not protected. An unknown room type becomes an empty open room (RM:1298), and unknown fields are lost when it saves again. [R] Not worth a guard.

### The Daily Rite
- The server checks date, seed, hero and difficulty, nothing about the build (W:270-277). It accepts today and yesterday (daily.js:39-44). [F]
- **Two builds, one day:** both runs land on one board with the same seed text and are ranked together. No field tells them apart.
- **What the UTC change solves:** no board holds both versions **because of the release itself**. It is 1 o'clock at night in Central European winter time.
- **What it does not solve:** there is no automatic update, so somebody with an old copy keeps sending old runs to new boards. Only a number on the server can separate those.
- **A Daily started before and finished after the update** is mixed. The client can see that alone, from the save. Treat it like a Trial, which is already kept off the boards (Game.cs:255-259): "Finished across an update, not ranked." Say it already on Continue.
- **Runs waiting offline** were played wholly on one version and may still be sent, with the number stored in their own row, not the number of the current build.
- **Ninth hero:** the hero is "days modulo number of heroes" on both sides. An old Worker then refuses Daily runs with 400, and the client drops a run refused with 400 from its queue for good (DB:954-968). Worker first, then the game. This rule is already in the vault (`03_Pitfalls_And_Invariants.md`, "Daily Rite runs are refused").

### Old leaderboard rows
- Keep them all, never recalculate or delete. The server computed the score from floor, rooms, kills and items (W:478-482), and that formula does not change.
- They become harder or easier to beat. Waves are the largest risk: ten more kills are worth 350 points on Normal, almost three rooms. **So keep the expected kills per floor of the new groups close to today's**, or accept that content 2 has its own board.
- Old Daily boards are closed after two days and stay correct in themselves.

## 6. What to build

### Step 1: the local number (before any content)
1. `ContentVersion.Current = 1` in one small C# file, with a comment that says when it goes up.
2. `SavedRunData.ContentVersion`, default 1. This is **not** the existing `Version` (SM:10, 140), which describes the file format.
3. In `ContinueSavedRun` (GM:214): if the numbers differ, the run counts as mixed from then on, and the save keeps that. A mixed Daily is not recorded.
4. Local column `ContentVersion` as a **new numbered migration** in `ProgressionStore.cs` (the last one is 2). Fill it on insert (DB:1064-1088) and read it in the offline queue (DB:899-952).
5. Send `contentVersion` with each run (CloudApiClient.cs:168-184). The Worker in the repo reads only the fields it knows (W:248-287), so it ignores this one. [F] Whether the live Worker is the same is an open point in the roadmap (`04_Roadmap.md:49`).
6. **A fingerprint test.** For three fixed seeds and one Daily date, build floors 1 to 4 and hash grid, relics, room contents and drops. The helpers exist: `DebugLayout`, `DebugRoomItems`, `DebugRoomContent`, `DebugRoomDrop` (RM:639-670). The hash is stored next to the version. If it changes and the number does not, the test fails. `test_seeded_rooms` compares walks within one build and so cannot notice this.

The test makes the rule hold without anyone having to remember it. It cannot see balance numbers; those stay a matter of discipline.

### Step 2: separate the draws once, inside the bundle
- Give layout, group, places, waves, second relic and boss form their own names: `ForRoom("layout" / "squad" / "places" / "choice")` and one for the boss form. After that, a new layout moves only layouts.
- Decide layouts, groups and boss form **when the floor is made**, not on entry. "Not twice near each other" must not depend on the walking order.
- A new catalog entry still changes what a seed gives, since the list is longer. Separate streams make a break smaller, they do not prevent it.

### Step 3: ids in the save

| Field | Content | If missing (old save) |
|---|---|---|
| `ContentVersion` | number, or 0 for mixed | 1 |
| `RoomPlans` | "x,y" → layout id, mirroring, group id | made from the seed with the new code |
| `RoomChoices` | "x,y" → id of the second relic | one pedestal |
| `BossForm` | id of the boss form of this floor | base form |

- `TakenItemRooms` is enough for "one taken, the other fades". Both ids go into `PoolRemoved`, which is already saved.
- Enemy places, waves and champions need **no** field: they follow from the group id and the seed. If the group's text changes later, only uncleared rooms of one floor change.
- An id in a save that no longer exists must fall back to a plan from the seed, never to an empty room.
- The Rite Candle needs care: it matches a pedestal by its place (RM:774) and has to know the second one.
- Ids of layouts, groups and boss forms are permanent from the day of the bundle.

### Step 4: the server, whenever the user wants to deploy
- New file `0003_…sql`: `ALTER TABLE RunScores ADD COLUMN ContentVersion INTEGER;` **without a default**, so that "unknown" stays different from "1". SQLite allows this and does not rewrite existing rows. [W, 1] The vault rule applies: never edit a migration that was shipped.
- Accept a whole number in a small range, otherwise store `NULL`. **Do not refuse** old builds: a 400 would delete the run from the old client's queue.
- Three queries need the number, not one: the Daily board, its inner "best run per player" (W:347-348) and the rank after a run (W:306-307). Without the parameter the board shows everything, so old clients keep working.
- Daily: show the player's own version. Standard: show the current version first, with a switch to "all time".
- **Order: migration, then Worker.** The old Worker names its columns in every insert (W:291-294), so it runs with the extra column. A new Worker without the column would fail on every run. [F/R]
- Put the planned **run id against double runs** (`04_Roadmap.md:29`) into the same deploy, so the user has to do this once.
- Rows between the bundle and the deploy stay `NULL`. For Daily dates before the release, "version 1" is certain; after it, unknown.

**Rejected:** hiding the version in `playedAt`, which the server stores as sent (W:285-287). It would work without a deploy, but it spoils a date field for good. Also rejected: a new formula for the Daily seed, because the server would refuse every run.

## 7. One release or several

**One bundle for the first break, then batches.**

For the bundle:
- Room catalog, safe spawns, groups and waves touch the same twenty lines (RM:1259-1275, Room:722-756). In separate releases, the same tests and measurements are repeated each time.
- The balance has to be measured again after groups and after the choice of two. Once together is cheaper.
- `own_enemies_rooms_floors`, `art_and_production` and `build_variety` each ask for a single release already.

Against "one bundle for ever":
- With a number in place, a further break costs one line, one new hash and one day change. Waiting for boss forms or a new foe would only delay the best part.
- If everything arrives at once, a playtest cannot tell which part helped. **So commit each part separately**, and only the exported build is the release.

| Release | Content | Seeds | Number |
|---|---|---|---|
| **A, at once** | step 1; pedestal hints; save repairs; Plague, freeze | none | 1 |
| **B, the bundle** | own streams and save ids; layouts; safe spawns; groups; waves; choice of two; pool flags | all | 2 |
| **C, later** | boss forms, a new foe, endless burdens, guest rooms, new relics | parts | 3 and up |
| **Server** | version and run id in one deploy | none | - |

Suggested dates up to 4 January, all guesses: A by 26 December; B in work until 1 January; **freeze on 2 January**; measure and play on 2 and 3 January. If waves are not ready by then, they go to C. Layouts, safe spawns and groups are the core of B.

While B is in work, nobody should play a **signed-in Daily** from the unfinished build. The rows would look real, and they cannot be told apart later.

### Checklist for each release that breaks seeds
1. `ContentVersion` up by one, new hash in the fingerprint test.
2. Check the pinned seeds: showcase seed 11 needs its three special rooms on floor 1 (GM:125-127). Seed 4242 is used in `test_secret_room`, `test_shop_lock`, `test_way_down`, `test_coins_and_shops`, `test_boss_spine`, `test_boss_rig` and `test_sound_voices`. The room content can change under them, the grid only if the generator does.
3. Load a save from the previous version mid-floor: it opens, cleared rooms stay cleared, no pedestal is empty or doubled.
4. Continue an old Daily: it is not ranked, and the game says so before the player goes on.
5. Hand out the build after 00:00 UTC and ask everyone who has a copy to replace it.

## 8. How others do it

The evidence is thin. No developer page was found that explains how a roguelite treats seeds or saved runs after an update.

- Balatro: a player's accepted answer says that same seed and same actions give the same result "as long as they are running the same version". [W, 2] A player's word, not the developer's.
- A guide to Balatro seeds also says that updates can change what a seed gives. [S, 3]
- Hades II speedrunning: a patch did not split the board, but the version is recorded so that runs can be separated later. [S, 4] That is the same choice as here: **record first, separate when needed.**
- A game's patch notes on SteamDB say that a new score calculation breaks its earlier daily boards, and accept that. [S, 5]
- Unity's leaderboard service can keep a read-only archive of the old scores when a board is reset. [W, 6] This supports keeping old rows visible instead of deleting them.

## 9. Not certain

- How many people play, how many rows the live board has and which Worker is live. The live server was not asked. If only the user plays, the server part can wait a long time.
- Whether two builds of the **same** version always give the same boss fight. The roadmap says the Weaver fights differently without the licensed art (`04_Roadmap.md:33-34`). A content number does not catch that.
- Item effects roll on Godot's global random numbers (`own_builds_items_economy.md`, 7.3). Two players on one Daily therefore get the same rooms, but not the same procs, on any version.
- Efforts and dates are estimates.

## Sources

Web:
1. SQLite, ALTER TABLE: https://www.sqlite.org/lang_altertable.html (opened)
2. Steam discussion on Balatro seeds: https://steamcommunity.com/app/2379780/discussions/0/604143386282226837 (opened)
3. Balatro seed guide: https://www.positioniseverything.net/the-best-seeds-in-balatro/ (snippet only)
4. Hades II rules news: https://speedrun.com/hades2/news/430jlwx5 (snippet only, the page answered 403)
5. SteamDB patch notes. The search summary did not say which of its SteamDB results held this sentence, and the one tried, https://steamdb.info/patchnotes/14883581/, answered 403. Weak, do not build on it
6. Unity, leaderboard resets: https://docs.unity.com/leaderboards/concepts/resets (opened)

Code (paths from the repo root): `scripts/systems/RunRng.cs:33-68, 78`; `scripts/systems/RoomManager.cs:21-22, 129-133, 137-248, 254-398, 639-670, 698-733, 756-778, 818-851, 1016-1019, 1052-1102, 1248-1381`; `scripts/systems/Room.cs:722-767`; `scripts/systems/SaveManager.cs:8-83, 104-213`; `scripts/systems/GameManager.cs:125-127, 175-246`; `scripts/systems/DailyRite.cs:17-33`; `scripts/systems/DatabaseManager.cs:899-985, 1064-1115`; `scripts/systems/CloudApiClient.cs:168-184`; `scripts/systems/ProgressionStore.cs:31-75`; `scripts/systems/ProgressionManager.cs:392-399, 448`; `scripts/items/ItemPool.cs:99-153`; `scripts/enemies/BaseEnemy.cs:124-175`; `scripts/bosses/BossRng.cs:23-35`; `scripts/Game.cs:255-268`; `backend/src/index.js:248-327, 329-385, 478-482`; `backend/src/daily.js:28-44`; `backend/migrations/0002_progress_and_daily.sql`; `tests/game/test_seeded_rooms.gd`.

Notes compared: `own_enemies_rooms_floors.md:224-229, 344-367`; `floors_and_rooms.md:208-213`; `bosses_and_elites.md:240-245`; `online_and_community.md:74, 287`; `build_variety.md:228-256`; `enemy_design.md:240-280`; `own_builds_items_economy.md:317-339`; `own_meta_modes_online.md:200-233`; `run_structure.md:160-172`.
