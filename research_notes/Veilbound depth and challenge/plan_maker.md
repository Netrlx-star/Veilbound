# Plan for the maker: depth that one student can finish and defend

Written on 26 December 2026 from all 13 notes in this folder, the older report and its two unbuilt releases, the vault, and the code at `cd0377d`. I read the code and built, ran and tested nothing. I made no web search: every outside fact comes from the notes, and I say where it was checked.

**Marks:** [F] read in code, project files or a checked source. [M] measured by bots, or calculated from measured values. [G] my guess, to be settled by the test named beside it. **HH** = half a heart.

## 1. The plan on one page

**Order: first make a hit cost something, then add a foe the sword can't ignore and a real choice, then make the game remember, then deepen the heroes.** Four releases. Each ends in a build you could hand in.

| Release | What the player notices | Seeds | Size | When |
|---|---|---|---|---|
| **4. A hit costs something** | Foes that don't fly away, lost health that must be earned back, an honest Hard | no change | 1 medium-large, 1 medium, 3 small | by 30 December |
| **5. A new foe, a real choice** | The Grave Guard, one relic of two, first Time and Space relics | **change once (version 3)** | 3 large, 2 medium | whole by 3 January, otherwise January weekends |
| **6. The run is remembered** | Run history, an end page about your build, four Burdens, one story idea | no change | 1 large, 3 medium, 1 small | January, February |
| **7. Your hero, another way** | Second ways to play the Bladesmith, Wanderer and Sundered | no change | 1 large, 2 medium | March, if it is still fun |
| **Sealed** | Nothing new | no change | | from 2 April |

**If only three things get built:** steps 4.2 (steady foes and earned Rally), 5.2 (Grave Guard) and 6.1 (Chronicle).

**What changed against the earlier plan.** Its release 4 (choice of two) would have made the game easier, not harder. Its release 5 (Grave Guard) is the better half and moves forward, in a stronger form. Bone grates leave the plan.

**What nobody knows yet:** whether this is more fun. The only human evidence is one won run by the developer. Bots can say "a hit costs more than before". They can't say "this is exciting".

## 2. What "too easy" really was

The run has been reconstructed (`gap_1.md`), and it doesn't quite match your first impression:

- You had a **sword** and an unusually big health bar: 10 HH, then 12 [M].
- Of nine items only one raised the damage number, by 8.5%. The Mummer's wisp alone added about 57%, from the first room [M].
- What felt like stacking was probably **many sources at once**: wisp, poison, ghosts, thorns, returned shots [G].
- A careless sword bot wins 24 of 24 runs with or without relics, and also on Hard and Nightmare [M, `own_power_curve.md`]. It loses 5.2 HH a run and **wins all of it back** [M, `gap_3.md`].

So there are two separate problems with two separate cures:

| Problem | Where | Cure | Release |
|---|---|---|---|
| Nothing reaches a sword, and what does is healed at once | rooms, all floors | steady foes, earned Rally, the Guard | 4 and 5 |
| Relics cut the last boss short (48 > 32 s Bladesmith, 102 > 50 s Wanderer [M]) | floor 3 boss | damage as a share instead of flat | 5 |

**An honest limit.** No tested change alone made a sword lose on Normal. The best one costs it 8.2 HH instead of 5.2 [M]. Normal will become *felt*, not deadly. Hard and the Burdens are where a practised player should lose.

## 3. One yardstick for every step

The same whole-run bot before and after, on the **same new seeds (37 to 60)**. The tested version was picked on seeds 1 to 36, so new seeds are the fair exam. 24 runs per hero.

| Number, Normal, whole run | Today [M] | After 4 | After 5 | Alarm |
|---|---|---|---|---|
| Bladesmith, HH lost | 5.2 | 8 to 12 | 10 to 14 | under 7 |
| of it **not** won back by Rally | 0 | 3 or more | 4 or more | under 2 |
| Wanderer, HH lost | 16.2 | at most +20% **over today** | the same limit, not another 20% | above it |
| Any hero, unbeaten runs | 20 to 24 of 24 | at least 18 of 24 | at least 18 of 24 | fewer |
| Bot that sidesteps on foot, no dash | 24 of 24 | 24 of 24 | at least 23 of 24 | unfair, stop |
| Sovereign, all relics | 32 s Bladesmith, 50 s Wanderer | same | at most 10% faster, at most 15% slower | outside |
| Hard, Bladesmith unbeaten | 24 of 24 | report only | 20 of 24 or fewer | still 24: Hard needs more |

- Targets are guesses, today's column is measured. "24 of 24" only means "at least about 88%".
- **The Wanderer has one budget for releases 4 and 5 together.** He is preselected on a new profile, so he is the hero a friend or juror gets [F].
- Always name the relic kit with a boss time. The notes use two different ones.

## 4. Sizes, and whose time it is

Building is not the bottleneck. Release 3 went from its design commit (10:40) to the reviewed, exported and fully tested build (12:53) in 2 h 13 min [F, git]. From that one case I take, **for work I do with my tools**, tests included:

| Size | My time | Like |
|---|---|---|
| S | 15 to 20 min | the parry hint |
| M | about 45 min | the Play Log |
| L | 1.5 to 2 h | the 18 rooms and groups |

These are estimates from one release and can be off by half. If you write a step yourself I have no measurement to go by.

**Your time is what runs out:** playing each release, watching friends, and being able to explain the code. By the notes' reading of the national programme, 30 of 100 defence points are for answers and none for the amount of content [F, checked in `check_sources.md`, [programme](http://tcom-sf.org/schedules/files/nip_4810301-3spk-PP_251121-1.pdf)]. So every release has a "you explain" line.

**Code health rules**
1. `PlayerController`, `RoomManager`, `BaseEnemy` and `HUD` already have 1,000 to 1,560 lines. New logic goes into its own file, and they only get the call.
2. One change, one test, one commit. A number changes only together with its measurement in `docs/`.
3. Never tune two things on the same bench run.
4. Each release closes with a full run, a review, an export, and one old bug from the roadmap.

---

## 5. Release 4: a hit costs something

*No seed changes. I estimate about 3.5 hours for me, about 1 hour for you.*

### Step 4.1 Measure first, and start remembering (medium to large)

**Why first:** the whole-run bench lies only in a temporary folder that can vanish, and no run stores what happened to the hero's health.

| Part | Design | Size |
|---|---|---|
| a. Rescue the bench | Copy `gap3/whole.gd` (289 lines, still there on 26 December) to `tests/bench_whole_runs.gd`. Add coins lost, so the Tithe Warden counts. Results go to `docs/whole-runs.md` | S |
| b. Say where health comes from | New event `GameEvents.HealthWon(source, amount)`: Rally, heart, other. Four new Play Log lines: `healed`, health left on `cleared`, mouse or keys, the Mummer's roll | S |
| c. Store each run | Migration 4 with **two new local tables**: `RunHistory` (hero, difficulty, mode, seed, version, result, floor, time, cause of death, HH lost, won back by Rally and by hearts, lowest health, burdens) and `RunHistoryItems` (run, place in order, item id). Guests too | M |
| d. Damage by source | Sum of `HitContext.Dealt` and ticks: attack, power, status, companion, returned shots. Stored with the run | S to M |

- **Why the tables now and the screen in release 6:** every run you play from tomorrow is already in the history. Old runs can't be filled in later.
- Two joined tables also give "which relic is in most winning runs?" as an honest database query for the jury.
- **Trap:** `RunScores.UserId` is required and guests leave before saving [F], hence own tables. The seed stays out of the cloud sync.
- **Files:** `ProgressionStore.cs`, new `RunHistory.cs`, `GameEvents.cs`, `PlayLog.cs`, `PlayerController.cs` (one line in `Heal` and in the Rally payment), `ItemEffects.cs:83` (Bloodletter pays Rally on its own path).
- **Tests:** upgrade from a version 3 database with its backup; a guest run is stored; lost minus won back equals the change of health; a heart at full health counts 0; a tick that kills counts once; the log still draws no random number; demo and station runs store nothing.
- **Stop rule:** if d needs more than its size because damage doesn't all pass one place, leave it out. The columns stay.
- **Dropped first:** d, then the Mummer's roll line.

### Step 4.2 Steady foes and earned Rally (medium, plus one long measurement)

The version that `gap_3.md` found better, plus two small levers of mine:

| Change | Today | New | Basis |
|---|---|---|---|
| Chaser, resistance to being pushed | 0 | **1.0** | below about 0.5 a sword notices nothing [M] |
| Slime | 0 | **0.7**, and its leap warns 0.35 s instead of 0.25 | 2 hits in 292 meetings today [M] |
| Charger, Fly, Shooter, champions | 0 | **0** | resistance in the rush doubled the Wanderer's rush losses and gave the sword nothing [M] |
| Rally | each hit on each foe pays 1 HH | **3 swings or 2 shots pay 1 HH**, one count per attack however many foes it hits; a charged fireball pays at once; a heart closes its share; a new hit starts the count again; 2.5 s as today | [M] for swings and shots, [G] for the fireball |
| Charger's rush, Normal, **from floor 2** | 1 HH | **2 HH** | second lever, see below |
| Shooter's pause | 1.8 s | **2.1 s** | pays the Wanderer back |

**Why the last two.** Of the Bladesmith's losses 38% come from rushes, of the Wanderer's only 13%. Of the Wanderer's 64% come from Shooters' tears [M, from the table in `own_power_curve.md`]. So a harder rush is one of the few plain numbers that hits mainly the sword. A slower Shooter helps the Wanderer most, but tears are also 43% of the sword's losses, so it gives back some of the gain. That is why it comes last on the bench and is left out if the Wanderer keeps his limit without it. The rush has a 0.45 s warning and can be left on foot. My estimate: sword about 9.5 HH, Wanderer about 18 [G].

**Keep the sword satisfying.** A foe that stands firm must not look like a miss. Its *picture* jolts back 4 to 6 px and returns while the body stays (`BodyMotion.Recoil`, in line with the existing decision "movement is only in the picture"). Flash, pieces and sound stay. The feet kick up dust and the hit has a duller sound. The golden half heart fills in three or two steps.

- **Order of the bench, one row each:** today; foes and Rally; plus rush; plus Shooter. Bladesmith and Wanderer first. Then the Vow-Keeper (a rush can end her at once when her Wards are gone), Tithe Warden, Stormcantor, Pyre and Sundered with the final row only. The bot can't hold a charge, so the Pyre is judged by you.
- **Files:** `ChaserEnemy.cs`, `SlimeEnemy.cs`, `ShooterEnemy.cs`, `ChargerEnemy.cs`, new `RallyCount.cs`, `CombatPipeline.cs` (passes the attack along), `ItemEffects.cs` (Bloodletter), texts in `GuideHints.cs` and `PauseMenu.cs`.
- **Tests:** a struck Chaser doesn't move, but its picture does; a volley and a three-foe swing count once; the third swing pays; echoes, shards and companions never count; a heart closes Rally; the Sundered mixes thirds and halves; warnings in the plan match the code; the fingerprint of the dungeon stays version 2.
- **Accept:** the column "After 4" in section 3.
- **Stop rule:** three rounds of numbers at most. If the Wanderer breaks his limit: first give up the rush, then go to Chaser 0.7. If the sword stays under 7 HH, **accept it and go on**. The Guard is the next lever, not more tuning.
- **You:** two runs, one with the recovered seed `3921348585692978648` (still valid, because the dungeon doesn't change). Question: does a hit on a Chaser feel strong or dead? If dead, 0.7.

### Step 4.3 Hard keeps its word (small)

Hard promises 1.25x damage, but on floors 1 to 3 a hit of 1 rounds back to 1 [F].
- On Hard, **announced** attacks (rush, Turret orb, Slime's leap, a body that bursts) deal 2 from floor 1. A touch and a plain tear stay 1. A Crimson champion's touch must not become weaker than today's 3.
- The menu text says exactly this. The wrong comment "Floor 9" becomes floor 8.
- **Files:** `DifficultyScaler.cs`, the foes' damage calls, the menu text. **Test:** a damage table of every source, floors 1 to 9, three difficulties.
- **Stop rule:** no second round. How hard Hard really is gets measured again after the Guard.

### Step 4.4 Show the hidden rule, mend empty promises (small)

- **Visible guard:** while a boss's guard is stiff (`GuardFactor` under 1), its health bar has a steel edge; in an opening it turns bright. One hint, once: "Its guard is up. Strike in the openings." No number changes. A steel edge rather than gold, because gold means "parry now".
- **Hourglass of Time** says "slows all foes for 4 s", which is what it does [F]. Check the text of Frozen Hour in the same step.
- **Winter's Hymn** was an empty boss reward in your run, because it needs a slow [M]. It now brings its own: the first hit chills for 1 s. The third freezes, then that foe is immune for 4 s. The Vow-Keeper's own chill counts too.
- **Test:** a seeded boss fight is identical with and without the display (`test_only_looking` already does this).

### Step 4.5 The next step after a win (small)

The end screen of a won Normal run offers one button: **"Again, harder"** (same hero, Hard). Below it one true line, such as "Lowest: one heart, floor 3", from step 4.1. **Test:** the button follows the unlocks and appears neither for the Daily nor for Trials.

### Close
- **Old bug:** the Stormcantor fight that stands still for 45 s, since the whole-run bench depends on fights that end.
- **You explain:** why one hit goes through one pipeline, and why a sword was safe. Two bar charts, before and after.
- **If time runs out:** drop 4.5, 4.4 and 4.1d. Never drop 4.1a and 4.2.

---

## 6. Release 5: a new foe, a real choice

***Everything* that changes seeds is here, once: dungeon version 3.** *I estimate about 7 hours for me, 2 hours for you. It goes in whole or not at all: if it isn't whole on 3 January, release 4 stays the current build.*

| Changes the deal | Doesn't, but fights end differently |
|---|---|
| Guard in five groups, heart limit, choice of two, four relics in the pool | relic numbers, second rush |

`ContentVersion` goes to 3 once, in the last commit of the release. Until then nobody plays a signed-in Daily Rite on an unfinished build. Export after 00:00 UTC.

### Step 5.1 Damage as a share (medium)

**Why, although it wasn't the cause of "too easy":** it is the third boss's problem, it is what you said yourself, and it must stand before the choice of two. A player who picks for damage would otherwise be about 23% stronger as Wanderer and 12% as Bladesmith at boss 3 [M, a simulation]. A **new** profile gains even more from flat damage than a full one (index 2.25 against 1.66 for the Wanderer [M]), and that is what a friend plays.

| Relic | Today | New, first try [G] |
|---|---|---|
| Veil Tear | +1.5 | +20% |
| Heavy Reliquary | +1 | +25%, attacks 10% slower |
| Ghost Needle, Death Scythe | +0.8, +1 | +12% each |
| Solar Core, Viper Fang, Wraithglass Lens | +0.8, +0.5, +0.3 | +5% each |
| Quickening Shard | -0.10 s | -20% delay (the notes say 15 or 25; measure) |
| Twin Prism | 2 full shots | 2 shots at **70%**; blades: 30 degrees wider, +15% |
| Trinity Core | 3 full shots | 3 shots at **55%**; blades: 60 degrees wider, +20% |

- I start with higher shares than `builds_and_items.md` (65 and 50%), because its numbers take most from the weakest hero.
- **Files:** `ItemData.cs`, `StatBlock.cs` if a kind of bonus is missing, `Projectile.cs`, `BalanceSheet.cs` (regenerate). Move the simulation `sim3.js` from the temporary folder into `tests/tools/`.
- **Tests:** every relic at least as good as none for every hero; no order of picking gives another result; `stations_build` still needs its 45 s.
- **Accept:** the Sovereign row in section 3, measured together with step 5.3.
- **Stop rule:** two rounds. If the Wanderer gets more than 15% slower, raise the shares of Prism and Core, never his health.

### Step 5.2 The Grave Guard, the second rush, a limit on hearts (large)

**The Guard asks what no foe asks today: are you standing too close?**

| | Value [G] | Why |
|---|---|---|
| Health, speed | 32, 65 | three Bladesmith hits deal 31.5 in 0.6 s [M]: with 20, as once planned, it would die first |
| Pushing | resistance 1.0 | otherwise a sword holds it off |
| Attack | within 84 px it plants its feet, **0.65 s** warning, aim fixed for the last 0.25 s, cone 90 px long, 50 degrees each way | walking 35 px back takes about 0.18 s plus 0.3 s reaction [M, on paper] |
| Damage | 1 HH on Normal, 2 on floor 3 and on Hard | one lever, set by the bench |
| Rest | 0.9 s, takes x1.5 | the reward for stepping out |
| Front shield | **none** | it would hurt ranged heroes most. Other games cut or weakened such foes [F, checked: [Hyper Light Drifter](https://gamedeveloper.com/design/how-i-hyper-light-drifter-i-balances-difficulty-with-fairness)] |
| Parry | not now, so no gold cue | ordinary foes have no parry code yet [F] |

- **Where:** it takes one Chaser's place in `hunt`, `press` (floor 2), `sentry`, `stampede`, `siege` (floor 3). No new groups, so the rule "six groups a floor" stays. By the share of the groups that is about 3 to 4 Guards a run [M]. Never two in a room: extra foes on harder modes are never Guards.
- **Look:** our own drawn sheet like the Fly's and Turret's (`0096f09`), so there is no licence question and a clone looks the same. A bell-shaped helmet and a spade, so nobody takes it for the Bladesmith.
- **Second rush:** from floor 3 a Charger that missed turns once and rushes again, 0.45 s warning, 70% of the length, then 1.1 s dazed instead of 0.9.
- **Hearts:** at most 2 from ordinary drops in a room, and 10% instead of 30% at full health. The freed share gives **nothing**, because the purse is fixed by decision. Halving hearts did no clear harm to either hero [M]. This is no cure, but it stops later foes from paying for themselves.
- **Files:** new `GraveGuardEnemy.cs` and scene, `EncounterCatalog.cs`, `FloorPlan.cs`, `Room.cs`, `ChargerEnemy.cs`, `BaseEnemy.cs` (drops), `HurtCause.cs`, `art_manifest.json`, `EffectWarmup.cs`, sounds.
- **Tests:** `test_grave_guard.gd`: a hit neither moves it nor cancels its blow; the slowest hero (190 px/s) leaves the cone on foot from sword distance; freezing stops the warning; the fallback art shows. Extend `test_floor_plan` (never two), `test_foes_and_stones` (it reaches a moving hero), `test_content_version`. A sidestepping bot takes at most 1 of 20 blows.
- **Accept:** "After 5" in section 3, and at least one Bladesmith loss in five from the Guard. Otherwise it is only scenery.
- **Stop rule:** if two rounds of numbers don't bring it to life, ship it at 36 health and go on. If the Wanderer goes over his budget, take it out of `hunt` (it stands there with a Shooter).
- **Attack tickets are left out.** With one Guard a room the case is rare. Build them only if the sidestepping bot shows two blows landing within 0.4 s with no way out.

### Step 5.3 One of two (large; the shared code makes it so)

- Treasure rooms show two relics **of the same role** (two for attack, or two of the rest), 200 px apart. Take one and the other crumbles. Boss, shop and secret rooms keep one.
- Not "one attack, one other": that hands every damage seeker an attack relic each time (index 2.86 against 1.81 with the same role [M]).
- Pairs or sets then appear in about 32 to 41% of runs instead of 30% [M, simulation]. The old gate of 8 points is met when players look for pairs.
- **First commit, nothing visible:** the room items are spread over three dictionaries with 27 uses in the code [F]. Move them into one class `RoomOffers.cs`. The fingerprint must still be version 2 afterwards. This proves the clean-up changed nothing.
- **Second commit:** the second relic from its own stream `items2`, a save field `RoomOffers2`, two cards that never overlap, Minimap, Rite Candle, Omen of Plenty.
- **Tests:** both leave the pool; same seed, same two; leave the room, save, continue: the same two; a taken one leaves no ghost after Continue; an old save opens.
- **Accept:** 5.1 and 5.3 together keep the Sovereign row. A bot needs a "takes the most damage" rule for this.
- **Stop rule:** if the first commit isn't green in one sitting, postpone 5.3 as a whole. The release works without it.

### Step 5.4 Four relics that make you play differently (large, one commit each)

| Order | Relic | Rule | Why this one |
|---|---|---|---|
| 1 | **The Second Hand** (Time, Rare) | Every 4th attack happens again 0.9 s later, from where you stood, at 60% | The notes invent this echo five times. This is the cheapest trial |
| 2 | **Folded Veil** (Space, Uncommon) | A shot that hits the outer wall comes back in on the opposite side, once, at 70%. Blades through the Blade Echo | The first Space idea you can feel |
| 3 | **Impatient Rosary** (Uncommon) | The hero power comes sooner and smaller, with its own line for each of the eight heroes (table in `builds_and_items.md`) | Same relic, eight effects. The old "one count less" did nothing for two heroes |
| 4 | **Black Thread** (Uncommon) | The first foe you hit is bound: +40% to it, -20% to others; when it dies the thread jumps on. Bosses +10% | "Which foe first?" becomes a question |

With three pairs so synergies don't thin out: Folded Veil + Rubber Core, Second Hand + Hourglass, Black Thread + Executioner's Brand.
- **Rules:** no chance roll, no flat damage, proc coefficient 0, physics ticks instead of clocks, everything cleared at a door, no pull or time change on bosses.
- **Tests, per relic:** one blade, one ranged hero, Pyre, Vow-Keeper, Tithe Warden; same seed twice; a boss fight with and without (at most 15% faster); save and continue.
- **Stop rule:** one round of numbers each. A relic that isn't fun in one run of yours leaves the pool before the version is fixed.
- **Dropped first:** 4, then 3. Time and Space stay, because they are your idea and they answer the question about a Time hero.

### Step 5.5 Champions with one clear rule (medium, optional)

Only the two that ask nothing today: **Crimson** (when an ally dies it attacks next, with its full warning) and **Zephyr** (one marked sidestep after being hit, at most every 3 s). Chance and rewards stay. **Dropped first of the whole release.**

### Close
- **Old bug:** the slow frame when the Goliath dies through ANGLE, together with "first use" of the new effects.
- **People, round 1:** two friends on this build, using the rule table in `gap_2.md`, which is written *before* they play. The playtest guide says nobody under age plays with the log on before the supervisor has answered about consent. So probably after 4 January.
- **You explain:** what a dungeon version is, and why the clean-up commit needed the fingerprint.
- **Smallest whole version 3:** 5.1, 5.2 and the Second Hand. The choice of two then waits for the next version, if there ever is one.

---

## 7. Release 6: the run is remembered

*No seed changes. I estimate about 5 hours for me, 2 to 3 for you. This is the release the jury sees best.*

### Step 6.1 The Chronicle (large)
- A list of your runs: date, hero, result, floor, time, relic icons in order. **Filter** by hero, difficulty, mode, result. **Group** by hero or month. One run opens its page.
- Top line: win rate of the last 20, best time, longest streak, the relic most often in winning runs (below 5 runs show the count, no rate). Delete one run or all, after a question.
- **Why it ranks so high:** the exam programme's example task names reading, deleting, filtering and grouping of records [F, same programme]. Release 4 has already collected the data.
- **Your drill:** write one filter yourself, alone, with a test. It is the best practice for the live questions.
- **Files:** new `ChronicleModal.cs`, queries in `RunHistory.cs`. **Tests:** 500 made-up runs open without a visible stop; every filter against a hand count; old rows say "not recorded"; a guest sees only this PC's guest runs.
- **Dropped first:** month grouping, streak.

### Step 6.2 An end page about your build (medium)
- Relics in order; damage by source as bars (this answers "what stacked up?"); health lost and won back; time per floor; the run's code. The build gets a name: first complete set, else pair, else hero and most common tag.
- "Play this seed again" is unranked and only on the same profile. A code for friends waits, because relics depend on each profile's unlocks [F].
- **Dropped first:** saving a picture. **Test:** all numbers equal the stored run.

### Step 6.3 Four Burdens (medium)

They open after the first win, any mix, each with an icon in the run. Unranked, since the live server doesn't know them.

| Burden | Rule | Aims at |
|---|---|---|
| **Heavy Blows** | announced attacks take a whole heart on every floor | everyone, the sword most |
| **Thin Blood** | foes drop no hearts; Rally stays | careless play |
| **Lean Altar** | bosses pay coins instead of a relic | stacked relics |
| **Restless Ranks** | one more champion in two fights a floor, from its own stream | busy rooms |

- The list follows `check_fit.md`, except that I put Heavy Blows where it has the second rush. Heavy Blows needs only step 4.3's rule.
- They never skip or add a draw of the run's streams. The save keeps them. The best number per hero is a **counter**, because the server drops unknown marks silently but accepts counters [F].
- **Proof that they deserve the name:** each one alone costs a bot at least 25% more HH or makes the Sovereign last 15% longer. All four together: the sword bot unbeaten in at most 18 of 24. If all four still give 24 of 24, they aren't ready.
- **Stop rule:** four, not ten. More only if a friend asks.

### Step 6.4 One idea for the story (small, only after you choose)
- You pick one of the four premises in `world_and_story.md` and write one private page.
- Then only: about 12 contradicting texts cleaned, a new first-win text, a death line under the tip, boss subtitles that remember you, 12 more Broker lines from a shuffle bag. One catalog `StoryLines.cs`.
- Can be done without the choice: banners stay long enough to be read. Today the third chapter needs 26 characters a second [M].
- **Stop rule:** about 70 lines. Without your choice nothing is written.

### Step 6.5 The win is safe (medium, only with your yes)
When boss 3 falls the win counts; the trapdoor risks only the way beyond. **One** function pays the win exactly once, and portal, death, restart, new run, Daily and Trial all go through it. It fits here because Burdens, Chronicle and end page all ask "was this a win?".
- **Test:** each of the six exits, and Continue in between. **Stop rule:** if a second paying place is needed, drop it.

### Close
- **Old bug:** why the Weaver's fight differs without the art packs. A reviewer who builds from the repository would see it, and it weakens "same seed, same fight".
- Bring README, `docs/architecture.md` section 7 and the QA checklist up to date. Laptop test.
- **People, round 2:** two **other** friends.
- **If time runs out:** 6.1 and 6.2 alone are a complete release.

---

## 8. Release 7: your hero, another way

*No seed changes, no server change. I estimate about 4 to 5 hours for me, 2 to 3 for you. This is the passion release: it starts only if the exam papers are on time.*

A **Path** swaps what the attack button asks of you. It is chosen beside the vestments. The normal hero stays as he is.

| Step | Path | Rule | Size |
|---|---|---|---|
| **7.1** | Frame + **Bladesmith: Anvil** | Tap is a 0.7x slash. Hold 0.6 s and let go: a wide cut for 3x that ruptures a bleeding foe at once. Only the release returns shots | L |
| **7.2** | **Wanderer: Hanging Stars** | Tears stop at 180 px and hang, at most 6. A short pause in firing calls them back through the foes | M |
| **7.3** | **Sundered: Left Behind** | Changing form leaves the other form behind for 3 s. It repeats your next 3 attacks at 40% | M |

- **Why these three:** Anvil answers "holding the button wins", Hanging Stars gives the hero of every new player a decision of his own, and Left Behind tests Time as a hero's skill.
- **Files:** new `HeroPaths.cs` (catalog), a branch in `HeroPowers.cs`, charge code reused from the Pyre, a save field (missing = normal), a menu row. Daily, Trials and stations use the normal hero. Path runs are unranked at first.
- **Tests:** normal heroes play identically before and after 7.1 (checksums, as in `test_only_looking`); hold and dash don't lose the charge; the echo triggers no power and no relic; save and continue.
- **Accept:** boss times within 15% of the normal hero; floor 1 rooms not more than 10% faster and not less costly. Bots can't judge placing stars, so for 7.2 and 7.3 your three runs count.
- **Stop rule:** if after three runs you still just hold the button, the Path goes. After each step, stop or go on.
- **Then decide on a Time hero**, not before: only if both the Second Hand and Left Behind were fun. A ninth hero needs your server deploy first and changes the Daily's hero on nearly every day [F].

**The alternative for release 7: the guest room**, one optional room a floor with four events (Bell, Wager, Swap Altar, Scales) and the Trial fight. It gives more variety per run, but needs dungeon version 4, new save fields and its own economy sum. I recommend the heroes, since you like them most and nothing old breaks. Don't build both before the hand-in.

---

## 9. Calendar and the exam

| When | Game | Beside it |
|---|---|---|
| 27 to 30 December | release 4, two runs by you | sound on: nobody has judged it in play yet |
| 30 December to 3 January | release 5, whole or not at all | nothing |
| 4 January, first school day | nothing | **Ask the supervisor:** hand-in date, topic, may this project be the practical task, consent for players under 18, how to state AI help |
| January | round 1 with friends, fixes, 6.1 | topic and 4 or 5 measurable goals |
| 4 to 19 February | 6.2 to 6.5 | application for the exam [F, checked] |
| March | release 7 or nothing | comparison of known games, 20 practice questions aloud |
| **2 April** | **no new content** | four weeks before the earliest likely hand-in |
| April | last new player, laptop, backup video, three rehearsals | documents; the thesis text only from the day you name |

- The notes work out a hand-in of about 1 to 12 May 2027 from the ministry's dates. **The school has not confirmed it.** If it is earlier, release 7 goes first, then 6.5 to 6.3.
- Between 4 January and 2 April there are only 12 weekends. Releases 6 and 7 together need perhaps six of them.
- **AI help must be cited openly** [F, checked, [guidelines](https://www.mon.bg/nfs/2024/02/nasoki-izpolzvane-ii_190224.pdf)]. The commits don't mention it by your own rule, so the document has to.
- **Four measurable goals that this plan already proves:** the same seed gives the same dungeon (fingerprint); every boss attack can be avoided (audit); a careless sword pays at least 1.5 times what it paid before (whole-run bench); a run survives without the server (offline tests).

## 10. The old releases 4 and 5, judged again

| Old item | Verdict | Why |
|---|---|---|
| 4.1 One of two | **Yes, changed**, step 5.3 | Same role, and only after damage became a share. It is for choice, not against "too easy" |
| "Bosses at most 10% faster" as the only test | **Not enough** | Rooms were the easy part. Now rooms have their own numbers |
| 4.2 Safe win | **Later, only with your yes**, step 6.5 | It touches six exits; it makes sense once wins are remembered |
| 4.3 Relics for the hero power | **Half** | Rosary with a line per hero: yes. `long_memory` does nothing for five heroes: dropped. `echoing_vow` clears rooms, which are already easy: later |
| Status reactions | **Not now** | More automatic damage from more sources is what felt like stacking |
| 5.1 Grave Guard | **Yes, earlier and stronger**, step 5.2 | 32 health and not to be pushed, instead of 20 |
| 5.2 Bone grates | **No** | See below |

## 11. What we deliberately don't do

| Idea | Reason |
|---|---|
| More health for foes or bosses | Measured: the sword barely notices, the Wanderer loses 11 HH more a run |
| Fewer relics | Longer and duller, not more dangerous [M]. And finding things is the fun |
| Stronger hits for everything, more foes at once | Cost the Wanderer 4 to 5 of 12 runs and the sword none [M] |
| Weaker sword (damage, reach, no returned shots) | Damage minus 20% changed nothing measurable, and cutting shots is the joy of the blade |
| Weakening the Mummer or his wisp | One lucky run is no reason. The end page will show what the wisp does |
| A tighter boss guard | It is fine. It was only invisible |
| Difficulty that adapts in secret | Breaks "same seed, same run" |
| Bone grates, falling stars, slow band | The first hazard costs most and gives a sword no new question. Grates probably help ranged heroes run in circles [G] |
| Second waves | Touches everything that waits for the last foe |
| Boss forms, mini-bosses, a fourth boss | Large, each needs its own audit and tuning. The bosses are the strong part. First in line after the hand-in: the Quenched Goliath |
| Shield foe, Binder, Bomber, Lobber, Nest | One new foe, done well, first. If you want a second one later: the Binder |
| Time or Space hero now | Two relics and one Path try the idea at a fraction of the price |
| Twelve events, ten Burdens, eight Paths, 340 story lines | All good lists. Few players see the last third, and you have to test and explain every entry |
| Broken Sundial, Still Point, Crowded Psalm | More healing, or a reward for what the sword does anyway |
| Gamepad, translation, picture sharing | No exam point names them. Reopen if a friend or the supervisor asks |
| Score change, new server fields | Need your deploy; the server calculates the score |
| Comparing two builds with testers | You ruled it out on 23 December. Friends play the current build only |

## 12. Decisions only you can take

| # | Question | Before | My advice |
|---|---|---|---|
| 1 | May Normal become harder for blades from the first floor, for others only slightly? | 4.2 | Yes |
| 2 | May the game keep a history of every run on this PC, for guests too? Nothing is sent | 4.1 | Yes, with a delete button |
| 3 | May all seeds change once more (version 3)? | 5 | Yes, once. No version 4 before the hand-in |
| 4 | May known relics show percentages and weigh less, and may the relic you don't choose be gone? | 5.1, 5.3 | Yes |
| 5 | Which friends, are they of age, and when? | end of 5 | One who knows such games and one who doesn't. Two others stay unused for round 2 |
| 6 | Release 7: heroes' Paths, or the guest room? | March | Paths |
| 7 | What is the Veil: debt, stopped hour, stolen cloth, wall? | 6.4 | Read the four first-win lines aloud. The stopped hour leaves the most room for Time and Space; the stolen cloth is the most your own |
| 8 | Does beating boss 3 secure the win? | 6.5 | Yes, but it can wait |
| 9 | A Time hero as number nine? | after 7.3 | Decide only when you have played both trials |
| 10 | One server deploy (run id against double runs, heroes list, version on boards)? | February | Once, everything together, or not at all |
| 11 | Which day does the thesis text begin? | January | Name it soon after the supervisor's answer |

## 13. Where this plan is weakest

- **The danger targets are guesses.** Even the strongest tested version left the sword bot unbeaten. If the Guard changes little, Normal stays friendly and Hard and the Burdens must carry the challenge.
- The two extra levers in 4.2 (harder rush, slower Shooter) are derived from who gets hurt by what. They were never run.
- Bots attack in four directions and mostly don't dodge in rooms. Friends with a mouse may reverse the picture of the Wanderer.
- The builds simulation knows neither guard, crowds nor defence.
- Release 5 is the largest. If something slips, it slips there, and that is why its smallest whole version is written down.
- My times rest on one release. Reviews that find real faults cost more, as release 3's nine findings show.
