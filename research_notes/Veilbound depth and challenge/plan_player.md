# Plan for the player: run 3, run 10 and run 30

Written 26 December 2026 at commit `cd0377d`. I read all eight notes, both checks and the three gap files in this folder, the vault, `docs/balance.md`, the earlier report, and the code lines named below. Nothing was built, run or changed. I made no new web search: outside facts come from the notes, and I use only those that `check_sources.md` confirmed.

**Marks:** [F] read in code, a project file or at the linked page. [M] measured by our bots or calculated. [O] opinion. [G] my guess. **HH** = half a heart. "Bench" = the whole-run bench, a bot that plays entire runs and never dodges in rooms.

**Sizes** compare with finished work: small = parry hint (`bcc8569`), medium = coins and shops, large = hero signatures. I give no hours. The slow part is not the code but the evenings on which somebody plays and judges.

## 1. The plan on one page

| Release | What the player notices | Seeds | Size |
|---|---|---|---|
| **4. The blade must work for it** | Chasers keep coming, lost health is earned back, Hard is really hard, the end page says what carried you | no change | medium |
| **5. New questions** | A foe that strikes up close, champions with a rule, one of two relics, first Time and Space relics | **version 3** | large |
| **6. Second faces** | Three heroes with a second way to play (one Time, one Space), four burdens you choose yourself, a book of past runs | no change | large |
| **7. Strange rooms** | A guest room on every floor, a dark stair, a safe win, deeper floors that change | **version 4** | large |
| **8. One big thing** (only if there is time) | *Either* a Time hero *or* a new form of the Goliath | no change | large |

**If only three things get built:** release 4, the Grave Guard with the choice of two relics, and the first two second faces.

**Why this order**
1. The user said "too easy", so the first release answers that, on **the same dungeon as today**. The same seed can be played before and after.
2. The user likes heroes, elements and effects. They come in releases 5 and 6, not at the end where they would be cut.
3. Everything that changes seeds sits in two releases. All other releases leave them alone.

**The honest part.** Release 4 alone will not make a good sword player lose on Normal. The measurements say so (section 3). It makes hits cost something. The danger comes from release 5, from Hard, and from burdens.

## 2. What each run must show

### How fast today's game runs out [M]

A small simulation: 3 floors, 4.2 fights a floor, even draws. It counts what a player has *never seen before*. Real rarity makes some items last longer.

| New things per run | Run 1 | 2 | 3 | 4 | 5 | 10 | 30 |
|---|---|---|---|---|---|---|---|
| Fight groups, today (6 a floor) | 12.6 | 3.7 | 1.2 | 0.4 | 0.1 | 0 | 0 |
| Fight groups, 8 a floor (release 5) | 12.6 | 5.7 | 2.8 | 1.4 | 0.7 | 0 | 0 |
| Items offered, today (9 of 63 a run) | 9.0 | 7.7 | 6.6 | 5.7 | 4.8 | 2.2 | 0.1 |
| Guest room, 5 kinds | 3.0 | 1.2 | 0.5 | 0.2 | 0.1 | 0 | 0 |

**What follows from it**
- **From run 5 on no fight is new today.** Two more groups a floor push that back by about two runs, not more.
- More rooms, foes and events carry a player to about run 5, items to about run 12. **Run 30 cannot be reached with content.** It needs *rules the player chooses* (burdens, second faces, the dark stair) and *goals of his own*.
- So content comes first, but in small amounts, and choice comes right after it.

### The promise per run

| | What is new | What is hard | Comes from |
|---|---|---|---|
| **Run 3** | A Grave Guard (99% of runs in which every room is cleared hold one [M]), a choice of two relics, a champion whose rule you can name | You can't push everything away any more; a hit is not free | releases 4, 5 |
| **Run 10** | A second way to play your hero, a Time or Space relic, a guest room | You won once. Now Hard keeps its word, and the first burdens are open | releases 5, 6, 7 |
| **Run 30** | A dark stair, a burden mix nobody told you to try, your own book: best burden weight per hero | You set the weight yourself. There is always a step you can still lose | releases 6, 7 |

**Test of the promise:** the Play Log writes `first time` for each group, foe, champion kind, item, event, burden and second face. The log reader prints how many each run had. Goal: at least 5 in run 3, at least 2 in run 10. In run 30 at least one *choice* that differs from the run before.

## 3. "Too easy": what is known, and what proves a cure

### What the evidence says

- **The user's run is known now** [M/F, `gap_1.md`]. A sword Mummer with 5 hearts (6 with the first relic), seed `3921348585692978648`. Nine items, of which **one** raised the damage number, by 8.5%. The Mummer's wisp added about 57% from the first room on.
- What felt like stacked damage was probably many *sources* at once: wisp, poison, ghosts, thorns, returned shots [G].
- **A sword doesn't need relics to be safe** [M, `own_power_curve.md`]. The bench wins 24 of 24 runs with and without them, also on Hard and Nightmare. It loses 5.2 HH a run and wins all of it back.
- **Relics do shorten the last boss**: Bladesmith 48.1 > 32.1 s, Wanderer 102.0 > 49.7 s with the relics a seed really offers [M].
- So there are two causes in two places: *safety* in the rooms, *relics* at boss 3. Each needs its own cure.
- **Weak evidence.** One run by the developer, plus bots that are neither good nor bad in the way people are. No ranged run by a person exists.

### Remedy and proof

All limits under "Accept" are my starting values [G]; the numbers in brackets are measured.

| Remedy | Release | Measurement that proves it | Accept | If it fails |
|---|---|---|---|---|
| Chaser and Slime can't be pushed away; Rally is earned | 4.2 | Bench on fresh seeds 37 to 60, all 8 heroes that the bot can play | Bladesmith loses 7 to 10 HH (now 5.2) and wins back at most 70%. Wanderer loses at most 20% more (now 16.2). No hero unbeaten in fewer than 3 of 4 runs | Chaser 0.7 instead of 1.0; Rally after 2 instead of 3 swings |
| Hard keeps its word | 4.3 | Bench on Hard, sword and Wanderer | Sword unbeaten in at most 21 of 24 (now 24). Wanderer not below 16 of 24 | Announced attacks deal 2 only from floor 2 |
| Half the hearts | 5.1 | Bench counts hearts dropped and taken | 6 to 8 a run instead of 14 to 16. Wanderer unbeaten at least 20 of 24 | Back to 35% when hurt |
| Grave Guard, Charger's second rush | 5.2 | `bench_fight_rooms`: HH per fight on floor 3. A second bot that steps out of marks | Bladesmith 1.0 to 1.5 (now 0.55), Wanderer at most 15% more. The dodging bot takes almost none of the new hits, without the dash | Warning 0.65 > 0.75 s, or fewer Guards. Never more health |
| Relic damage in percent | 5.4 | Boss bot with real pedestals, none against all | Relics shorten the Sovereign by 15 to 35% for each hero (now Bladesmith 33%, Wanderer 51%). A **bare** Wanderer unchanged | Change one relic at a time |
| Choice of two | 5.5 | The same bot with a chooser that always takes more damage | Bosses at most 10% faster than after 5.4 | Offer actives and defence more often, not fewer relics |

**People decide, bots only sort.** After releases 4 and 5 the user plays **five logged runs with a sword on Normal and three on Hard**.

| What the log says | What we do |
|---|---|
| Normal: lowest health 1 heart or less in at least 2 of 5 | Right. Leave Normal alone |
| Normal: never below 2 hearts, but Hard lost at least once in 3 | Normal is for beginners. Point the user to Hard and burdens |
| Hard: won 3 of 3 without a close call | Next lever, in this order: a second Guard group on floor 3; Charger's second rush from floor 2; Bladesmith's delay 0.30 > 0.34 s |
| A stranger dies on floor 1 twice | Slow down there: Fly instead of Shooter in `watcher` and `cover` |

Five wins in five runs still fit a true loss rate of up to 45% [M]. So nobody writes "Normal can't be lost" or "Normal is fair" after five runs.

**Don't aim Normal at the developer.** When difficulty was simply assigned, the easiest version motivated most; when chosen, medium did ([TU Delft](https://repository.tudelft.nl/record/uuid:c8957097-737e-4587-9ec8-c42984c48957)) [F, an educational game]. That is why the strong steps are Hard, burdens and the dark stair: all chosen.

## 4. Release 4: the blade must work for it (no seed change)

**Outcome:** a sword hero can no longer stand still and swing. The end of a run explains itself.

### 4.1 Measure first (medium)

| | |
|---|---|
| **Design** | (a) **Keep a "before" build**: export today's rules plus the new log lines and store it. Friends can play it at any time, so waiting for them never blocks the work. (b) Play Log lines: `healed` with amount and source, health left on `cleared`, `aim mouse` or `aim keys` once per fight, rolled weapon and numbers of the Mummer, `first time`. (c) Damage dealt and health lost *by source*. (d) The seed and the item ids of every run, kept locally. (e) Start option `-- --seed N` for unranked replays. (f) A log reader that prints one table beside the bot's values, in counts, never percent |
| **Files** | `PlayLog.cs`, `CombatPipeline.cs`, `PlayerController.cs`, `PlayerStats.cs`, `GameManager.cs` (`DebugSetNextSeed` exists), new `tests/bench_whole_runs.gd`, `tests/read_playlogs.mjs`, `docs/playtest-guide.md` |
| **Tests** | `test_play_log.gd` extended; a tick that kills is counted once; the log draws no random number; bench repeats Bladesmith 5.2 and Wanderer 16.2 HH |
| **Urgent** | The benches lie only in a temporary folder: `.../scratchpad/gap3/whole.gd`, `power/whole.gd`, `boss2.gd`, `builds/sim3.js`. They still existed today. Copy them before anything else |
| **User plays** | Two logged runs with sound on: one Wanderer, one Bladesmith. Then seed `3921348585692978648` as the Mummer |
| **Stop rule** | If the bench doesn't repeat its old values, stop and find out why |
| **Dropped first** | The log reader's comparison column |

Care with the replay: `ItemPool` leaves out what a profile hasn't unlocked [F]. The win may have unlocked items, so the same seed can offer others. Compare the item list with `gap_1.md` first.

### 4.2 Feet on the ground, and Rally is earned (medium)

| | |
|---|---|
| **Design** | **Chaser resists all push (1.0), Slime 0.7. Charger, Fly and Shooter stay 0**, champions get no extra. A hit Chaser flashes, plants its feet and gives a dull thud. A *killing* hit still throws the body, so the sword keeps its punch. **Rally:** half a heart after 3 swings or 2 shots that hit, each attack once however many foes it strikes. Window stays 2.5 s. A charged hit pays at once. A heart closes its part of Rally. Bloodsworn: 2 swings, 4 s. The gold half heart on the HUD fills in steps |
| **Why these numbers** | Measured [M, `gap_3.md`]: sword 5.2 > 8.2 HH, Wanderer 16.2 > 18.2. Under a resistance of about 0.5 a sword feels nothing. A Charger that can't be slowed costs only ranged heroes |
| **Files** | `ChaserEnemy.cs`, `SlimeEnemy.cs` (`KnockbackResist`), `BaseEnemy.cs`, `PlayerController.OnSuccessfulAttackHit`, `CombatPipeline.cs:118`, `PlayerStats.Heal`, `ItemEffects.cs:83` (Bloodletter goes around the rule today), `HudSkin.cs`, `GuideHints.cs`, `PauseMenu.cs` |
| **Tests** | A struck Chaser doesn't move; one swing through three foes counts once; the third swing pays; a heart closes Rally; the slowest hero (190 px/s) walks out from between two Chasers and a Slime in a corner, without the dash |
| **Stop rule** | The table in section 3. Also: the user plays one evening. If "my hit does nothing" is the feeling, Chaser goes to 0.7 before anything else changes |
| **Dropped first** | HUD steps (keep the count in the text) |

**Pyre Acolyte and Tithe Warden:** the bot can't hold a charge and doesn't count lost coins. Both need a run by hand.

### 4.3 Hard keeps its word (small)

- Today Hard's "1.25x damage" rounds away on floors 1 to 3 [F, `DifficultyScaler.ScaleIntegerDamage`].
- **First** the Slime's warning goes from 0.25 to 0.35 s on all modes (`SlimeEnemy.cs:62`). Only then may its leap hurt more.
- **Rule on Hard:** announced attacks (rush, Turret's orb, leap, later the Guard) and champions' touch deal 2 from floor 1. A Fly and a plain tear stay 1. A Crimson champion never gets weaker than today.
- **Two heroes slip through today:** a Ward or 3 coins absorb a hit of *any* size [F, `PlayerController.TakeDamage`]. On Hard and Nightmare a hit of 2 takes 2 Wards or 6 coins. One Ward left still stops the whole hit, so nobody dies through a Ward.
- Text: "Announced attacks and champions hit twice as hard" replaces "1.25x DMG".
- **Files:** `DifficultyScaler.cs`, `ChargerEnemy.cs`, `TurretEnemy.cs`, `SlimeEnemy.cs`, `PlayerController.cs`. **Tests:** a table of every source on floors 1 to 4 in three modes.
- **Stop rule:** Vow-Keeper unbeaten in fewer than 14 of 24 on Hard: Wards go back to one per hit. **Dropped first:** the Ward and coin rule.

### 4.4 Say what is true (small)

- **Visible guard:** the boss bar gets a grey steel edge while `GuardFactor < 1` and turns gold in an opening. One hint, once: "Its guard is up. Strike when it is open." No number changes. In other games players argue most about caps they can't see ([Dead Cells thread](https://steamcommunity.com/app/588650/discussions/0/2727382174634432814)) [O].
- **Hourglass of Time:** the text says "freeze", the code slows [F]. The text changes, not the item.
- **Banners** stay long enough to read: the longer of 2.6 s and characters ÷ 17 + 0.3 s.
- **Files:** `BossBarOverlay.cs`, `ActiveItemData.cs`, `HUD.cs`. **Test:** a boss fight is identical with and without the steel edge.

### 4.5 The end page: what carried you (medium)

- Relics in the order taken; **top three sources of damage** and of lost health; lowest health with the room; time per floor; the build's name (first set, else pair, else hero and most common tag).
- After a win, one large button: **"Again, harder"** (Hard; later a burden). Small one: "Same again".
- This answers "the damage stacked up" directly: the player sees *what* stacked.
- **Files:** `GameOverScreen.cs`, `Game.cs`. **Tests:** all item icons fit at each text size; a run with no relics; the Pyre's burn counts as one source.
- **Stop rule:** the window must fit without scrolling. **Dropped first:** time per floor, build name.

**Release 4 is finished when** the bench is in its bands, the full test run is green, the user has played the same seed before and after, and can say what became harder. **If time runs out here,** the game is complete and better than today.

## 5. Release 5: new questions (dungeon version 3)

**Outcome:** each fight asks "where do I stand?", and each treasure room asks "which one?".

**One version for everything here.** Version 3 stays *open* while this release is built: the line for 3 in `test_content_version.gd` is updated with each step and fixed at the end. Until then nobody plays a signed-in Daily Rite on the new build. Unfinished version-2 runs keep their old rules, so each new part asks for the run's version first.

### 5.1 Hearts when they are needed (small)

- Heart chance per foe: 45 > **30%** when hurt, 30 > **10%** at full health, **at most one per room from ordinary foes**. A Crimson champion still always leaves one.
- [M] Expected: about 16 > 7 hearts a run (simple model; the bench counted 14 today).
- **No coins instead.** One roll decides heart, coin, bomb or key in bands that follow each other (`BaseEnemy.SpawnDrops`) [F]. With a smaller heart band the coin share stays 25%, so the purse rule of the ADR is safe.
- This must come **before** any extra foe. More foes doubled the hearts in the bench [M].
- **Tests:** 1,000 rooms never drop two hearts from ordinary foes; the coin share is unchanged. **Stop rule:** section 3.

### 5.2 The Grave Guard (medium to large)

| | |
|---|---|
| **Question** | "Are you standing too close?" No ordinary foe asks it today |
| **Numbers** [G] | 32 health, speed 65, push resistance 0.8. Within 84 px it plants its feet: warning **0.65 s**, direction locks for the last 0.25 s with a gold flash, cone 90 px long and 50 degrees to each side, 1 damage. Rest **0.9 s**, taking 1.5x |
| **Blade** | Step back about 35 px, then punish. 0.3 s to react plus 0.18 s to walk fits into 0.65 s [M] |
| **Ranged** | A slow wall that pushes you out of your corner. **It blocks nothing**: a front shield would hurt ranged heroes most |
| **At most one strike at a time** | A second Guard waits. That is all we need of the "attack tickets"; the general system makes fights easier |
| **New groups** | Six become eight per floor, the averages stay 3.0 / 3.5 / 4.5, so no filler foes are added. Floor 1: `vigil` G F F, `wake` G S S. Floor 2: `wardens` G A H, `procession` G S S F. Floor 3: `catacomb` G G F F, `last_watch` G C H S F |
| **Files** | New `GraveGuardEnemy.cs` and scene, `EncounterCatalog.cs` (`Audit` demands six today), `FoeKind` (at the end), `HurtCause.cs`, `ActorVisual.cs`, codex, sounds. Own drawn sheet in code, no pack needed |
| **Tests** | Leave the cone on foot from its middle; a hit doesn't cancel or move the strike; first meeting never beside the start; `test_foes_and_stones` with the new foe |
| **Parry** | Not in the first version. Only bosses can be parried today [F], and ordinary parry is new code with its own hint |
| **Stop rule** | Bladesmith under 1.0 HH per floor-3 fight: one more Guard group. Over 1.5, or the Wanderer up by more than 15%: longer warning |

**Second foe, only if the Guard is liked: the Thread Binder** (medium). 14 health, keeps 220 px away, ties a visible thread to one ally, who takes 50% less. Walking through the thread cuts it for 3 s. It would replace one foe in `procession` and `last_watch`. **This is the first thing to drop in 5.2.**

### 5.3 Old foes, one new trick (medium)

- **Charger, floor 3:** after a *miss* it turns and rushes once more, 70% as far, with its full 0.45 s warning, then stays dazed for 1.1 s instead of 0.9.
- **Champions:** a run holds about 6 [M from 45.6 foes; the user met 6]. Each kind gets one rule you can name:

| Champion | Rule | Answer |
|---|---|---|
| Zephyr | After being hit, one side step of 60 px with a 0.45 s mark, once in 3 s. Not on Turrets | Wait for the step, then strike |
| Plague | Leaves a small pool every 3 s while alive (still at most two) | Fight in front of it, not in its trail |
| Crimson | When an ally dies, its next attack or step comes at once, with full warning | Kill it first |
| Volatile | As today | Step back after the kill |

- Chance stays as it is. The name stands over the foe, with a shape as well as a colour.
- **Not built:** the Shooter's second shot (Shooters already cause two thirds of the Wanderer's losses [M]) and the Slime's second hop.
- **Files:** `ChargerEnemy.cs`, `BaseEnemy.cs`, `DeathRemains.cs` (clouds). **Tests:** the second rush can be left on foot; no rule acts while frozen. **Stop rule:** Wanderer's floor-3 losses up by more than 15%. **Dropped first:** Crimson's rule, then Zephyr's.

### 5.4 Damage in shares (medium)

| Relic | Today | New |
|---|---|---|
| Veil Tear | +1.5 | **+20%; the first hit on an unhurt foe +50%** |
| Heavy Reliquary | +1, 10% slower | +25%, 10% slower |
| Ghost Needle, Death Scythe | +0.8, +1 | +12% each |
| Solar Core, Viper Fang, Wraithglass Lens | +0.8, +0.5, +0.3 | +5% each |
| Quickening Shard | -0.10 s for everyone | -20% delay. The notes say 15 or 25; measure all three |
| Twin Prism | 2 shots at full damage | 2 at 65%; blades: arc +30 degrees and +15% |
| Trinity Core | 3 at full | 3 at 50%; blades: arc +60 degrees and +20% |

- **Repairs in the same step:** Winter's Hymn brings its own weak slow (third hit on the same foe chills it for 1 s). It was the user's reward for boss 2 and did nothing [M]. Last Vigil no longer runs all the time for the Vow-Keeper and Tithe Warden. The Mummer rolls his damage *per second* once (0.8 to 1.2) and splits it into slow and heavy or fast and light; today it ranges from 0.67 to 1.5 [F].
- **No dead boss reward:** a flag `NeedsPartner` on relics that do nothing alone keeps them out of the boss pool.
- **Keep the fun:** many small sources *feel* strong. The sum matters, not the number of effects. No effect is removed.
- **Files:** `ItemData.cs`, `StatBlock.cs`, `ItemEffects.cs`, `CharacterDef.Resolve`, `ItemPool.cs`, `docs/balance.md` (generated).
- **Tests:** each relic alone on a still target, all eight heroes. **Stop rule:** a Wanderer with relics loses more than 20% more HH on floor 3 than before: raise his shares first. **Dropped first:** Veil Tear's first-hit rule.

### 5.5 One of two relics (medium to large)

- Treasure rooms show two relics **of the same role**: two that attack, or two of the rest. Take one, the other crumbles.
- Why the same role: "one attack, one useful" would hand a damage seeker an attack relic every time. Simulated damage index at boss 3 for the Wanderer: 2.86 with that rule, 1.81 with the same role, 1.43 with the shares of 5.4, 1.66 today [M].
- Runs with a pair or set: 30% > 41% for a player who looks for pairs, 32% for one who only takes damage [M]. The old report asked for at least 8 more points. That gate is passed only for the first kind of player, which is why the card must keep naming the pairs.
- Boss, shop and secret rooms keep one item. **The number of relics per run doesn't rise.**
- The second relic comes from its own random stream, or every later relic would shift.
- **Files:** `RoomManager.cs` (`_roomItems`, `_roomItemPos`, `_takenItemRooms` hold one item per room), `SavedRunData.RoomItems`, `ItemPool.cs`, `ItemPedestal.cs`. **Tests:** save and continue before and after the choice; both leave the pool; the Rite Candle; same seed twice.
- **Stop rule:** bosses more than 10% faster with the choosing bot. **Dropped first:** nothing, this is the core.

### 5.6 Four relics, two of them Time and Space (medium to large)

| Relic | Rule | For |
|---|---|---|
| **The Second Hand** (Time, Rare) | Every 4th attack happens again 0.9 s later, from where you stood, at 60% | Plan your steps; crossfire |
| **Folded Veil** (Space, Uncommon) | A shot that hits the outer wall comes back in on the opposite side once, at 70%. Blades: through the Blade Echo | Ranged heroes, bold angles |
| **Black Thread** (Uncommon) | The first foe you hit is bound: +40% to it, -20% to others. When it dies the thread jumps to the next. Bosses +10% | One target at a time |
| **Impatient Rosary** (Uncommon) | The hero power comes sooner but smaller. One line per hero, table in `builds_and_items.md`, section 8 | All eight heroes play it differently |

- Three pairs come along, or new relics make pairs rarer: Folded Veil + Rubber Core, Second Hand + Hourglass, Black Thread + Executioner's Brand.
- Own colours: Time a dull bone, Space dark ink with a pale rim. Not gold, violet, red or pink, which mean warnings.
- All four count, none rolls dice. Proc coefficient 0. **Tests:** same seed twice; one blade, one ranged hero, the Pyre, the Vow-Keeper, the Tithe Warden each.
- **Stop rule:** more than 15% faster at any boss. **Dropped first:** Black Thread, then Rosary. Time and Space stay: they are the cheap trial of what the user wants.

**Release 5 is finished when** the values of section 3 hold, the five logged runs are played, and two friends have played the build. **If time runs out:** 5.1, 5.2 and 5.5 alone are a complete release.

## 6. Release 6: second faces (no seed change)

**Outcome:** the tenth run is not the same hero with other luck.

### 6.1 The frame, and Anvil for the Bladesmith (large)

- A **second face** swaps *what the player does*, not a number. It is chosen beside the vestment, saved by id with the run, off in the Daily Rite, Trials and stations. No new hero entry, no figure, no deploy.
- **Anvil:** a tap is a 0.7x slash. Hold 0.6 s and release: a 160 degree cut for 3x. If the foe already bleeds, it ruptures at once. He walks at 75% while holding. **Only the release returns shots.** Release within 0.15 s of full charge: +15%, with its own sound and a white edge.
- That last rule matters: today every plain swing returns shots without timing, and 30 of the user's 80 returned shots fell in the last 55 seconds [M]. Anvil makes the player earn it.
- **Files:** new `HeroFaces.cs`; `PlayerController.cs` (`HandleChargeAttack` exists), `HeroPowers.cs`, `SwordSlashArc.cs`, `SaveManager.cs`, `MainMenu.cs`. **Tests:** an old save loads the usual face; dash keeps the charge; bosses within 15% of the usual face.
- **Stop rule:** after three runs the user still just holds the button, or floor-1 rooms get more than 15% faster.

### 6.2 Two faces from the novels (medium each)

- **Wanderer, "Hanging Stars" (Space):** tears stop after 180 px or at a wall and hang for 2.5 s, at most 6. Let go of attack for 0.25 s, or dash, and all fly back to him: 0.6x on the way out, 0.6x on the way back. Where you stand is the skill. He is the first hero a new player sees, and today he has no decision of his own.
- **Sundered, "Left Behind" (Time):** changing form leaves the other form where the dash began, for 3 s. It repeats the next 3 attacks at 40% and fades.
- **They are the trial for new elements.** If Left Behind is loved, a Time hero has a foundation (release 8). If not, that saves a large job.
- Neither may set off relics or powers. No random numbers. Nothing on Normal needs them.
- Bots can't judge them, because the value lies in placement. A small bot addition or the user decides.
- **Dropped first:** Left Behind only if Anvil already failed; otherwise neither.

### 6.3 Four burdens (medium)

Open after the first win, on any difficulty, in any mix. Unranked, because the server doesn't know them.

| Burden | Rule | Weight |
|---|---|---|
| **Thin Blood** | No hearts from ordinary foes. Rally and champions still heal | 2 |
| **Lean Altar** | The first two bosses leave no relic | 3 |
| **Crowned** | One more champion in one fight per floor, from its own random stream | 1 |
| **Second Lesson** | Charger's second rush from floor 1, and the Guard rests only 0.6 s | 2 |

- Best weight per hero stands in the hero menu. As a *counter* it syncs without a deploy, because the larger value wins [F]. Marks at 3, 5 and 8. No Soul Ash per step, or people grind the cheapest.
- None raises foe health: in the bench even doubled health didn't cost the sword one run, but it cost ranged heroes most [M].
- **Files:** new `BurdenCatalog.cs`, `GameManager.cs`, `SaveManager.cs`, `ProgressionManager.cs`, menu. **Tests:** a run without burdens is unchanged; the same seed with the same burdens is the same run; Continue keeps them.
- **Stop rule:** a sword bench with all four is still unbeaten in 24 of 24: raise what they do before adding a fifth. **Dropped first:** Crowned.

### 6.4 The Chronicle (medium to large)

- A list of past runs: date, hero, result, floor, time, relic icons, burdens. Filter by hero, difficulty and result, group by hero or month, "play this seed again" (unranked).
- For run 30 it is the memory. For the diploma it shows a database, filtering and grouping, which the exam programme names ([programme](http://tcom-sf.org/schedules/files/nip_4810301-3spk-PP_251121-1.pdf)) [F].
- **Files:** migration 4 in `ProgressionStore.cs`, a table of its own for guests, a new window. Local only. **Dropped first:** grouping by month.
- If the hand-in turns out to be early, this step moves to the front of the release.

### 6.5 Hero rites (medium, droppable)

Hero plus any one of three named relics gives a named effect, for example Pyre + Frost Needle = "White Steam": the burst wipes out shots. No new item, so no new version. Met in 17% of runs, 27% with the choice of two [M]. Build three first: Pyre, Vow-Keeper, Stormcantor. They must not count towards "Synergist". **First thing to drop in release 6.**

## 7. Release 7: strange rooms (dungeon version 4)

**Outcome:** one odd moment on every floor, and a real fork.

### 7.1 The guest room (large)

- One on each floor, a dead end, never locked, a sign on the door. Grid number 6, placed **last** by its own generator, so the rest of the map stays.
- **Five kinds. None gives a relic for free, and none pays new coins:**

| Kind | Rule | Price |
|---|---|---|
| **Bell of Trial** | Ring once: one more champion in the next fight, then an Omen. Twice: two champions, then one of two trinkets | Safety |
| **The Wager** | Stake up to 3 coins (6 on floor 3), get double back after the next fight. Hits allowed on floors 1 / 2 / 3: none as a blade, 0 / 1 / 3 as a ranged hero | The stake |
| **Swap Altar** | Give a relic, get one of the same rarity with another tag. Coins show it first | A relic |
| **The Scales** | A heart container for 12 coins, or 8 coins for a container | Both ways |
| **Trial room** (floor 2 on) | One fight from the next floor's table with a champion. Then one of two trinkets | A hard fight |

- A price in health needs its own `PayHealth` that never kills: the normal way would open Rally and use up Wards [F].
- Every number is visible before the choice. Heroes who can't pay see why.
- **Files:** `RoomManager.cs`, `DoorArch.cs`, `Room.cs`, minimap, new `GuestRooms.cs`, `SavedRunData`. **Tests:** 1,000 floors with and without it agree in every other cell; save and load in the middle of each kind; no price kills.
- **Stop rule:** build Bell and Swap Altar first and play them. If the user walks past them, stop there. After 30 uses in the log no option should have more than 75%. **Dropped first:** Scales, then Wager.

### 7.2 The dark stair (medium)

- After bosses 1 and 2 there are two ways down. The quiet one is today's floor. The dark one: two more champions on the next floor and one more foe in each fight. In return **the next boss offers one of two relics**, not one more.
- The number stands on the sign. Same map for both. The end page and the Chronicle show the way taken. In the Daily Rite both ways are open to everyone.
- **Why it is the best late answer to "too easy":** a good player buys danger, a beginner never has to.
- **Tests:** the quiet way is the same floor as without the stair; Continue keeps the choice. **Stop rule:** the bench on the dark way must lose at least 25% more HH. **Dropped first:** nothing.

### 7.3 After the win (medium)

- **Safe win** (the user's decision): with boss 3 the win is saved. The portal goes home, the trapdoor goes on. One function pays the win, exactly once, for portal, death, restart, Daily and Trial.
- **Deeper floors stop repeating:** from floor 4 the groups come from all three tables (24 instead of 8), and from floor 5 each floor announces one burden from 6.3, dealt by the seed.
- **Stop rule:** measure floors 4 to 6 first; nobody has since the hero powers. **Dropped first:** the announced burdens.

## 8. Release 8: one big thing, only with time left

Not both. The user chooses after release 6.

**A. A Time hero** (large). Ranged, 6 half hearts. Every 5th attack that hits is echoed after 1 s from where it was fired. He starts with a rewind: once a room he steps back to where he was up to 3 s ago, with at most one heart of what he lost since. Only he goes back, never the world. That line is confirmed by others: a rewind of the whole game was tried for a League of Legends hero and given up ([PC Gamer](https://pcgamer.com/what-does-it-take-to-build-a-league-of-legends-champion/4)) [F].
- **New finding.** The notes say a ninth hero needs a deploy, because the hero of the day is picked by the *number* of heroes. Both sides do that [F: `DailyRite.cs`, `daily.js`]. If the game keeps its own fixed list of the eight Daily heroes, and runs of the ninth stay on this PC, nothing on the server has to change [G, not tried]. He would have no leaderboard until the user deploys. "Veilbound" and "Hard Chorus" must keep asking for eight.

**B. The Quenched Goliath** (large), from floor 4 or as a fifth burden. His landings raise stone blocks instead of embers. He throws them, the next leap shatters them. Blocks are cover for both sides. It needs its own `BossAudit` run and a rule for lasting objects, and a second round of tuning.

**My recommendation:** A if Left Behind was loved, otherwise B. The user's taste is reason enough. For run 30 a hero gives more than one boss form, because he changes every room.

**Stop rule for both:** nothing starts here later than about eight weeks before the hand-in [G].

## 9. The old releases 4 and 5, judged again

| Old step | Verdict | Why |
|---|---|---|
| 4.1 One of two relics | **Build, changed** | Only after damage in shares, and only with the same-role rule. Its limit "bosses 10% faster" isn't enough, rooms need a test of their own |
| 4.2 Safe win | **Build in release 7** | No effect on difficulty. It gains its meaning when the deeper floors have something new |
| 4.3 Impatient Rosary | **Rebuilt** | "One count less" did nothing for two heroes. Now one line per hero |
| 4.3 Echoing Vow | **Later** | It clears rooms, which makes them easier |
| 4.3 Long Memory | **Dropped** | Does nothing for five of eight heroes [F] |
| 4.3 Status reactions | **Later** | Hero rites say more about the hero |
| 5.1 Grave Guard | **Earlier and stronger** | 20 health would die before its strike: three swings deal 31.5 [M] |
| 5.2 Bone grates | **Postponed** | They help whoever keeps his distance, nothing is measured, and they cost as much as the guest room |

**Against the earlier report.** Confirmed: no hidden adaptive difficulty, no second waves, foe health last. Contradicted: relics are *not* why a sword is safe. New: fight groups are used up by run 5, so its 18 rooms carry a player less far than hoped.

## 10. Everything added up per run

Nobody had done this for all proposals together. For *this* plan:

| Per run until boss 3 | Today | After release 7 | Rule |
|---|---|---|---|
| Relics on offer that can be taken | about 8.2 | about 8.2 | A choice adds options, never items |
| Hearts dropped | 14 to 16 | 6 to 8 | At most one per room from ordinary foes |
| Coins from new sources | - | 0, the Wager aside | The ADR's purse stays. Six more coins once made the Weaver fall 13% sooner |
| Trinkets and Omens | rare | up to 3 more | One slot each, so they replace |
| Champions | about 6 | 6, up to 10 by choice | More only when chosen |
| Fight groups in the pool | 18 | 24 | Averages 3.0 / 3.5 / 4.5 unchanged |

**Seeds.** Version 3 = release 5. Version 4 = release 7. Nothing else touches them. Each raise retires one Daily board and nothing more, because the game shows no seed numbers.

## 11. Order, dates and what falls first

- **Before 4 January:** release 4, and release 5 only as far as it has been played. Start with 4.1, today if possible.
- **Hand-in:** probably about 1 to 12 May 2027, worked out from the ministry's dates and **not confirmed by the school**. New content then stops around the start of April; the last 14 days are repairs only.
- **After each release:** full test run, export, one evening of play, the log reader's table. The next release starts only then.
- **The story** runs beside this (small, no seeds): about 72 lines for death, first win, bosses and Broker. It starts when the user has picked what the Veil is.
- **Sounds needed:** Chaser's thud, Guard's step, gold cue and strike, second rush, thread, echo, fold, the stars' call, Anvil's true cut, bell. All in code, checked by ear.
- **Weak laptop:** measure once after release 5. Hanging Stars and echoes come after that number, not before.

**If time runs out, cut in this order:** release 8 > hero rites > Thread Binder > Scales and Wager > deeper floors' burdens > Black Thread > Crimson's and Zephyr's rules > the rest of release 7.
**Never cut:** 4.1, 4.2, the Grave Guard, one of two relics, one second face, the Chronicle, and the friends' sessions.

## 12. What we deliberately don't do

| Idea | Why not |
|---|---|
| More health for foes or bosses | Measured: costs the sword nothing, the Wanderer 11 HH a run |
| A tighter boss guard | It would hide relics even more. We show it instead |
| Fewer relics | Longer fights, no new danger, less fun |
| Difficulty that adapts secretly | Breaks "same seed, same run" |
| Foes that block or reflect everything | Hurts ranged heroes most. Hyper Light Drifter cut such a foe ([Game Developer](https://gamedeveloper.com/design/how-i-hyper-light-drifter-i-balances-difficulty-with-fairness)) |
| Second waves, more bodies per fight | More foes doubled the hearts and cost ranged heroes most. Only by choice, on the dark stair |
| Shooter's second shot, Slime's second hop | The first hits only ranged heroes, the second changes nothing |
| General attack tickets | They make fights easier. One rule for the Guard is enough |
| Still Point, Crowded Psalm, Broken Sundial | They reward what is already the sword's best situation, or heal more |
| Glutton's Oath, penances, Borrowed Mask | Good ideas. The first needs another price than foe health, the last is the hardest code. After release 7 |
| Space hero | Hanging Stars and Folded Veil test Space more cheaply |
| Falling stars, slow band, bone grates | Three hazards at once, none measured. The band even helps the hero |
| Mini-boss (Gravewright, Crimson Prior) | The Trial room is the one marked danger room. The Prior's art licence is still unclear |
| Uncrowned Sovereign, Moulted Weaver, two bosses together | One form first, if any |
| Twelve events, Grave of a Fallen Hero | Five kinds are seen within three runs; twelve would mostly go unseen by testers |
| Hero levels, permanent power | ADR: Soul Ash buys options, never strength |
| A new score rule | The server calculates the score. It needs a deploy |
| Gamepad, translation | Neither makes run 3, 10 or 30 better. Ask the supervisor about English text |
| Large story system, hub, voices | Optional texts reach few players |

## 13. Decisions only the user can take

| # | Question | Needed before | My advice |
|---|---|---|---|
| 1 | May Normal get harder for sword heroes, before friends have played it? | 4.2 | Yes. The change is small for ranged heroes, and the old build is kept for the friends |
| 2 | Chaser that can't be pushed at all, or only a little (0.7)? | after one evening | Start with "not at all" and judge by feel |
| 3 | May all seeds change twice more? | 5 and 7 | Yes |
| 4 | Is the user fine with smaller single numbers and more visible sources? | 5.4 | Yes, the end page shows the sum |
| 5 | Which second faces first? | 6 | Anvil, then Hanging Stars, then Left Behind |
| 6 | May runs with burdens or a second face enter the ranked board? | 6 | Burdens no. Faces no, until the server knows them |
| 7 | Does beating boss 3 secure the win? | 7.3 | Yes |
| 8 | Time hero or Quenched Goliath? | 8 | Decide after playing Left Behind |
| 9 | What is the Veil: a debt, a stopped hour, a stolen cloth, a wall? | any story text | The user's choice alone. The stopped hour gives Time and Space the best home |
| 10 | Which two friends, and when? Consent if they are under 18? | after 4.1 | One who knows such games, one who doesn't. Ask the supervisor first |
| 11 | When is the hand-in, and may the project be the practical task? | 4 January | First question to the supervisor |

## 14. Weakest points of this plan

- "Too easy" rests on one won run and on bots. If friends find the sword hard, release 4 shrinks to its honest texts and the end page.
- The better version of 4.2 was chosen and measured on the same seeds. It must hold on fresh ones.
- Hard's new rule, the Guard, the champion rules, the relic shares and the burdens have **never been run in the game**. Their numbers are starting values, the bands are my guesses.
- The accept limits count bot runs. Differences of 2 or 3 runs in 24 are luck.
- My novelty table assumes even draws and counts fight groups, not how different they feel. A player may tire sooner or later.
- Second faces and rites could make the game *easier*. That is why both come after the danger, and why each has a stop rule.
- That a ninth hero works without a deploy follows from reading two files. Queue, codex and achievements must be checked before anybody relies on it.
- The Pyre Acolyte and the Tithe Warden are in none of the whole-run numbers.
