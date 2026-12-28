# Release 6: the run is remembered

From the report `reports/Veilbound depth and challenge.md`, chapter 6, checked against the code on 28 December 2026 by two reviewers (20 findings, all settled below). **Approved by the user and built on 28 December 2026** (`986fa9b` to `20b660c`).
No seed changes, the dungeon stays version 3. The server isn't touched.

## Why
- "We got many relics and the damage really got stacked up" (user, 2026-12-26). Nothing in the game shows what stacked up.
- Every run is stored on the PC since release 4, but nobody can see the runs.
- From about run 5 on no group of foes is new. Rules the players choose themselves keep the game fresh, and such a run can still be lost.

## 1. The end page
Today's window keeps its place in the middle of the screen or moves left; a second panel "YOUR RUN" stands beside it (there are 370 px free on each side).
- **Name of the build:** the first set completed in the run, else the first pair, else only the hero. The run's sets and pairs are stored in the order they were completed, because some need an active item or
  a trinket, which the list of relics doesn't hold. For runs of release 4 and 5 the name comes from the relics alone, so a few get only the hero's name.
- **Relics** as icons in the order they were taken; the name shows when the mouse or the focus is on one.
- **Three bars: where the damage came from.** Five sources, the three biggest are shown with their share:
  your attacks, your hero's power, relics and items, ailments, bombs and shots thrown back. Section 4 says which hit belongs where.
- **What relics did to one attack:** "One attack 4.0 > 2 x 3.9 · every 0.40 s > 0.28 s". Most stacking sits here, so the bars alone would hide it.
  Both numbers are worked out at the end from the same hero: once bare, once with the lasting bonuses. With the share of a volley or a swing (`ShotShare`), without bonuses of the moment
  (Last Vigil, Gilded Edge, Bloodlust). The Sundered shows both forms, the Pyre Acolyte the ember and the full fireball.
- **Health:** lost, won back by striking, won back otherwise, lowest and on which floor. The Vow-Keeper shows "17 Wards broken" and the Tithe Warden "42 coins paid for hits" instead; both are counted from now on.
- Burdens of the run as icons.

All damage passes through `BaseEnemy.TakeHit`, which already raises `GameEvents.HitLanded`. `HitInfo` gets one more field, without a default, that says which of the five sources it was.
On a killing blow only the health that was left counts: `damage + min(0, CurrentHealth)`. The event's own number stays, the damage numbers on the screen use it.
The sums live in `RunTally`, so they are saved and survive Continue. A new mark in `RunTally`, set only when a run begins, says that everything was counted from the start. A run begun before
this release doesn't have it and shows no bars; `Partial` keeps its old meaning.

## 2. The Chronicle
A window with your past runs, opened from the main menu (the row of LEADERBOARD is shared) and from the end screen.
- **One line per run:** date, hero, name of the build, difficulty, result ("Won", "Floor 2, a Shooter's tear" or "Given up on floor 2"), time, burdens, relic icons.
- **Filters:** hero, difficulty, result, kind (plain, with burdens, Daily Rite, Trial, chosen seed).
- **Top line for what is filtered:** wins of the last 20 runs ("7 of 20"), best time of a win, longest row of wins, and the relic most often in won runs. A relic needs five runs, or there is no line for it.
- **A click opens the run:** the same panel as on the end screen, plus the seed and the dungeon version.
- **Runs given up count.** Whoever begins a new run while a saved one waits gives that one up. From the first won room on it is stored, as not won, or everybody could keep a perfect row by leaving in time.
- **Delete** one run or all runs shown, after a question. The leaderboard and the progress stay.
- 20 runs a page, so 500 runs open as fast as 5.
- **Everything stays on this PC.** An account shows the runs it played here, a guest only guest runs. On the school laptop the list starts empty, unlike achievements. The window says so.
  Whoever merges their guest progress into an account takes the guest's runs along.

Database version 5: `RunHistory` gets `Burdens`, `Synergies`, `Attack` (the line above), `GivenUp`, `Partial`, `Wards` and `Coins`, all allowed to be empty; a new table `RunDamage` (run, source, amount).
The upgrade only adds and runs as one transaction: it happens completely or not at all. Before it the game tries to make a backup, as always.
Runs from release 4 and 5 show up, without bars.

## 3. Burdens
Rules the player adds to a run. They open with the first win and can be mixed freely, on every difficulty (Heavy Blows only on Normal). Not in the Daily Rite, Trials and showcases.
**None of them raises foe health.** The report had four; measured, only one of them did anything. So two got sharper and one went.

| Burden | Rule | In the report |
|---|---|---|
| **Heavy Blows** | rushes, leaps, spades and a Stone Eye's orb cost a whole heart; the Charger may rush twice from floor 1. The Tithe Warden pays 6 coins for every hit of a whole heart, also a boss's, as on Hard | the same |
| **Thin Blood** | ordinary foes drop no hearts, and striking back takes one hit more: 4 swings or 3 shots instead of 3 or 2, 3 swings instead of 2 with Bloodsworn. A full fireball pays two thirds of a half heart. Crimson champions, pots, bosses and the shop still have hearts | only the hearts |
| **Lean Altar** | relics wait only in treasure rooms and shops. A boss pays 9 coins instead of 4 (Tithe Warden 7 instead of 3, Gambler's Eye 18), a secret room keeps its coins, its bomb and its dark bargain | only the first two bosses |

### Measured
A throw-away copy, 24 runs each on seeds 37 to 60, Normal, bots that never dodge. Health in half hearts; "won" means without dying. Between two rows a difference of about 3 in lost health or 4 wins can be chance.

| | Bladesmith lost | won | last boss | Wanderer lost | won | last boss |
|---|---|---|---|---|---|---|
| no burden | 11.9 | 24 | 32 s | 24.3 | 17 | 71 s |
| Heavy Blows | **19.2** | 24 | 33 s | 26.1 | 16 | 73 s |
| Thin Blood | 13.1, won back 6.9 instead of 7.7 | 23 | 32 s | 21.4, won back **10.7** instead of 13.8 | 14 | 73 s |
| Lean Altar | 14.6 | 24 | **38 s** | 26.5 | 16 | **79 s** |
| **all three** | **22.0** | **6** | 38 s | **31.5** | **3** | 79 s |

Vow-Keeper: 21 wins without, 2 with all three. Tithe Warden: 23 and 1.

**All three, for bots that sidestep:** Wanderer 15 of 24, Bladesmith 24, Vow-Keeper 21, Tithe Warden 23. So the burdens punish standing still, and whoever moves well can win.

- One burden is a push, three are a fight for life. That is wanted: Hard is the step for everybody, burdens are for those who still win.
- Heavy Blows hits the sword most, Thin Blood the shots and the Vow-Keeper, Lean Altar everybody.
- The bot takes the shop's relic for free. A player has to pay for it, so Lean Altar weighs a little more for people.

### Tried and left out
- **Restless Ranks** (more champions): even with a champion in *every* fight, 13.9 and 25.2 lost and not one win fewer. Champions always drop something, and that pays for them.
- **Faster shots** (30%): nothing at all (12.0 and 23.9).
- **Thin Blood without the Rally part:** no win fewer, because striking back heals enough.

Not measured: the extra coins (the bot doesn't shop). The finished game stands under "Numbers reached".

### In the menu and in the run
- PLAY shares its row with a button "BURDENS · 0". It opens a small window with the three rules, each a switch with its icon. Before the first win it shows a lock and how to open it. The lock is `mode:hard`, not the counter of wins,
  because players who won before the achievements existed have only that.
- **Heavy Blows only exists on Normal.** Hard and Nightmare have the whole hearts already, so there it would be nearly free. The switch is grey there and says so.
- The icons stand in the HUD beside the floor's name and in the pause menu.
- The menu's choice and the running run's burdens are two things. A new run copies the choice, but not into a Daily Rite, a Trial, a showcase or a profile without the unlock.
  Continue takes the burdens from the save and makes them the choice, so "Play again" keeps them. "Again, on Hard" keeps the other two.
- The choice is forgotten when the game closes or the account changes, so nobody starts with a forgotten burden.
- **Not ranked,** like a chosen seed; the end screen says so. Soul Ash, achievements and marks count as always.
- The most burdens a hero has won with on Normal, and on Hard or above, stand beside the hero's marks. They are counters (`burdens_<hero>`, `burdens_hard_<hero>`), which the server already accepts.
- The run's save keeps them; an old save has none.
- **A seed gives the same rooms, foes and relics with and without burdens.** With Lean Altar the boss's and the secret room's relic are still drawn, in the same order, then marked as taken:
  that keeps every later draw the same, and no pedestal appears when the player comes back into the room.

## 4. Which hit belongs where
| Source | Hits |
|---|---|
| Your attacks | everything with `HitContext.Attack` set: tears, swings, fireballs, embers |
| Your hero's power | `HeroPowers.Strike`, hunting sparks, the Stormcantor's arc, the fireball's burst; burning for the Pyre Acolyte and Rupture for the Bladesmith, whose powers they are |
| Relics and items | every other hit of the pipeline: Second Hand, a tear after the fold, shards, Blade Echo, familiars, bursts; active items such as Astral Burst |
| Ailments | burn, poison, bleed and Rupture for everybody else |
| Bombs and shots thrown back | `BombEntity`, `EnemyProjectile` after a parry, a bursting champion that hurts others |

A small simplification: when a Pyre Acolyte also carries Solar Core, all burning counts as the hero's power, because a flame doesn't know who lit it.

## Not in this release
- **Story lines:** they wait for the user's answer to "what is the Veil?" (four choices in chapter 7 of the report).
- **A win that is safe once the last boss falls:** needs the user's yes.
- Grouping by month, filters by date, a code for friends, runs in the cloud, the glowing urn.

## Tests
| Part | Test |
|---|---|
| Sources | every row of the table in section 4; the five sums together equal the health all foes lost; a killing blow counts only what was left; Continue goes on counting; an old save shows no bars |
| End page | every number equals the stored run; no scrolling at any text size; winning and dying; a hero without relics and one with 20 |
| Chronicle | 500 made-up runs: no frame over 33 ms on opening and paging; every filter against a count by hand; a guest sees no account's runs; deleting one, all, and the relics with them; a run given up is there once, one left in the first room is not; a merge takes the guest's runs along |
| Database | a version 4 file with runs is upgraded, has a backup and loses nothing |
| Burdens | without one, run and fingerprint are exactly as before; the same seed with the same burdens gives the same run; Continue keeps them; never in Daily, Trial or showcase; never sent or ranked; the treasure rooms and shops of floors 1 to 3 hold the same with and without Lean Altar; after a boss and a secret room no relic appears on coming back or after Continue; the heart in the HUD fills right with 4 swings; each rule for itself, also for the Vow-Keeper and the Tithe Warden |

## Numbers to reach
Bots on the finished game, all eight heroes, 24 runs each.
The report asked that each burden alone costs 25% more health or makes the last boss 15% longer. Heavy Blows passes, Lean Altar passes for the sword (19%) but not for the Wanderer (11%),
**Thin Blood doesn't pass**: alone it takes healing away without costing a clear number of wins. It stays because all three together are what makes the difference, so two aims below are softer than the report's.

| | Aim | Otherwise |
|---|---|---|
| Heavy Blows, Bladesmith | at least 25% more health lost | measured +61%: a miss would be a bug |
| Thin Blood, Wanderer and Pyre Acolyte | at least 15% less won back (measured: Wanderer 22%) | one more shot |
| Lean Altar | last boss at least 10% longer | the shop sells no relic either |
| All three, any hero | at most 12 of 24 wins | the weakest burden gets sharper, once |
| All three, a bot that sidesteps | at least 4 of 24 wins for each hero | Thin Blood lets one heart a room fall |

## Numbers reached
The finished game, seeds 37 to 60, all eight heroes (Wanderer, Bladesmith, Pyre Acolyte, Vow-Keeper, Mummer, Stormcantor, Tithe Warden, Sundered).

| Aim | Reached |
|---|---|
| Heavy Blows, Bladesmith: 25% more lost | 11.8 > 19.0, **+61%** |
| Thin Blood: 15% less won back | Pyre Acolyte **48%**. **Wanderer 14%, missed** (72 pairs of runs, 11.7 > 10.0, difference 1.6 with an error of 0.3; wins 49 > 37) |
| Lean Altar: last boss 10% longer | Wanderer 73 > 81 s, Bladesmith 32 > 37 s |
| All three: at most 12 of 24 wins | 4, 9, 1, 6, 10, 5, 2, 3 (without burdens 17, 24, 23, 21, 24, 18, 23, 20) |
| All three, sidestepping: at least 4 of 24 | 16, 23, 19, 21, 23, 15, 19, 14 |

The missed one was to cost one more shot. **Not done:** it costs the Wanderer a sixth of the wins already, and four shots would hit the Pyre Acolyte hardest, who has the fewest wins with all three.

## Order
One commit each, nothing exported before the last.
1. Sources of damage and the hero's numbers, counted and stored (database version 5).
2. End page. 3. Chronicle. **1 to 3 alone are a complete release.**
4. Burdens: catalog, rules, save, not ranked. 5. Menu, HUD, pause menu, icons.
6. An old bug: without the art packs the Weaver's fight differs for the same seed (`vault/04_Roadmap.md`). If the cause isn't found in one sitting, it stays on the list.

Then the bots, a review, full tests, export and the vault.
