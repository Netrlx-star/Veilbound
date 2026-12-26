# Our own power curve

Made on 26 December 2026 from the code at `9181fe5` and from bots: 1,374 boss fights, about 8,700 room fights and 1,176 whole runs, all on 26 December. Paths are inside the repo; `PC` = `scripts/player/PlayerController.cs`, `DS` = `scripts/systems/DifficultyScaler.cs`.

**Marks:** [F] read in the code or at the linked page. [M] measured or worked out by me. [G] my guess. [P] player opinion. **HH** = half a heart.

**The one page version**
1. Relics do stack up, but they are **not** why a sword can't lose. A sword bot that never dodges in rooms wins 24 of 24 whole runs on Normal, with or without relics, and also 24 of 24 on Hard **and on Nightmare**.
2. The reason is that foes rarely reach the sword (5 HH lost in a whole run, against a bar of 8), and **what they take comes back**: Rally returns nearly all of it, and about 14 hearts drop per run on top. Either one alone is enough to keep the sword safe.
3. More foe health is the wrong knob. Up to doubled health plus 1.8 times boss health still gave 24 of 24 for the sword, and cost the Wanderer 11 more HH a run.
4. The strongest single knob found is **knockback**: every swing throws every foe back. Weaker knockback alone took the sword's room losses from 3.8 to 10.0 HH.
5. Threat and cost must change together. Each alone left the sword unbeaten; together the sword fell to 19 of 24.

**How the bots play, so the numbers aren't read as people.** The room bot walks to the nearest foe and attacks with four-way arrows; it never dodges. The boss bot sees danger with a 0.25 s delay and avoids it well, without the dash. Real players are better in rooms and worse at bosses. Whole runs clear all fights, take every relic pedestal ("all"), only the treasure and boss relic ("careful") or none, never use actives, curses or shop hearts, and use the hero's true health. Compare rows with each other; don't read a row as "people win 24 of 24".

## 1. Why is a sword so strong from the first room?

### Takeaway
It has about three times the damage, hits everything in front of it at once, throws foes away, destroys shots, and has more health. Any two of these would be fair pay for standing close. It gets all five.

### Cited Findings
Damage a second on still targets that can't die, 20 s, powers included [M]:

| Hero | One foe | Three foes, all together | Bare numbers [F: `scripts/systems/CharacterDef.cs`] |
|---|---|---|---|
| Bladesmith | **31.5** | **94.5** | 6.5 every 0.30 s, 8 HH |
| Vow-Keeper | 30.1 | 90.2 | 8.0 every 0.32 s, 2 HH and 2 Wards that grow back |
| Tithe Warden | 23.6 | 71.6 | 5.5 every 0.34 s, coins are health |
| Pyre Acolyte | 15.2 | 41.9 | 3.0, charged x3 |
| Wanderer | 11.3 | 14.5 | 4.0 every 0.36 s, 6 HH |
| Stormcantor | 10.5 | 12.5 | 2.4 every 0.28 s, 5 HH |
| Sundered (tears) | 9.1 | 9.1 | 85% of the Wanderer |

- The arc is 120 degrees wide and hits each foe in it for full damage (`scripts/player/SwordSlashArc.cs`) [F]. So the lead over the Wanderer grows from 2.8 times on one foe to 6.5 times on three [M].
- Each swing carries knockback 280 (`CharacterDef.cs`, Bladesmith; `SwordSlashArc.cs:14, 107`), and foes resist none of it: `BaseEnemy.cs:708` returns 0, only the Turret overrides it (`TurretEnemy.cs:53`) [F]. A swing comes every 0.30 s.
- The swing deflects shots by itself, back at the foes at 1.4 times the speed (`SwordSlashArc.cs:120-140`) [F]. No timing is asked in rooms.
- A third bleed bursts for 12 (`scripts/enemies/StatusEffectManager.cs:104`) [F]. Three hits therefore deal 31.5, more than any normal foe's health on floor 1 (8 to 22) and about the Turret's 28.8 on floor 3 [M].
- **The Mummer** gets a sword in half of all seeds, and each number is rolled by 0.8 to 1.2 on its own (`CharacterDef.Resolve`) [F]. Damage and delay multiply, so the sword's base damage a second lies between 0.67 and 1.5 times the Bladesmith's 21.7, that is 14 to 33 [M]. Two relics and an active come on top (`PC:1043-1075`) [F].

Room fights without relics, 20 to 30 seeds, 70 to 137 fights per cell [M]:

| Hero | HH lost per fight, floor 1 / 2 / 3 | Median seconds | Fights without any loss |
|---|---|---|---|
| Bladesmith | 0.11 / 0.44 / 0.55 | 6.7 / 6.6 / 8.9 | 88 / 60 / 56% |
| Mummer, sword | 0.11 / 0.50 / 0.50 | 5.7 / 5.4 / 8.0 | 88 / 55 / 55% |
| Vow-Keeper | 0.23 / 0.66 / 0.89 | 6.2 / 6.2 / 8.9 | 77 / 46 / 43% |
| Wanderer | 0.49 / 1.40 / 3.40 | 8.8 / 11.6 / 18.5 | 67 / 36 / 10% |
| Mummer, tears | 0.91 / 1.29 / 3.89 | 9.0 / 11.0 / 18.8 | 72 / 36 / 13% |
| Stormcantor | 0.53 / 1.55 / 3.40 | 8.8 / 11.9 / 18.1 | 67 / 36 / 14% |
| Sundered | 0.54 / 1.66 / 4.22 | 9.9 / 12.1 / 21.7 | 68 / 38 / 14% |

The Pyre and the Tithe Warden are missing on purpose: this bot can't release a charge, and the count doesn't see coins lost.

### Inferences
- A sword loses **a sixth** of what a ranged hero loses on floor 3 and needs half the time. That is the gap to close, not the damage alone.
- Taking 20% of the sword's damage away did nothing measurable: floor 3 with relics 0.47 against 0.49 HH a fight [M]. Kills in two or three hits stay kills in two or three hits.

### Gaps
- No person was measured. Four-way arrows hurt ranged heroes more than a mouse does, and the bot never sidesteps a slow tear.

## 2. Which foes ever threaten a sword?

### Takeaway
Two: the Charger's rush and the Shooter's tear. Slimes, Flies and Chasers, more than half of all foes, practically never touch it.

### Cited Findings
What cost the Bladesmith health, all three floors, no relics, 372 fights [M]:

| Cause | Times | Foes of that kind met |
|---|---|---|
| Shooter's tear | 62 | 204 |
| Charger's rush | 55 | 197 |
| Stone Eye (Turret) orb | 11 | 119 |
| Bursting body, poison cloud (champions) | 12 | |
| **Slime's leap** | **2** | **292** |
| **Fly** | **1** | **366** |
| **Chaser** | **0** | **192** |

- For the Wanderer the Shooter's tear causes 442 of about 690 losses, the Turret 114, the rush 90 [M].
- Contact deals 1 HH on Normal (red champions 2), and after any hit nothing can hurt for 1.0 s (`PC:24`) [F]. A crowd therefore can't deal more than 1 HH a second.
- Bosses with a hero who **stands still and swings**, Normal, no relics, 6 fights each: Goliath takes 2.5 of the Bladesmith's 4 hearts, the Sovereign 14.5 in 60 s without a win [M]. The Weaver took 0 in 60 s but wasn't beaten either: it keeps away, and so does its harm.
- Hades solves this visibly: armoured foes can't be stunned or knocked back until their yellow bar is gone, and builds that lock down early foes stop working in Elysium ([wiki](https://hades.fandom.com/wiki/Unblockable), [PC Gamer](https://www.pcgamer.com/hades-guide-tips-and-tricks)) [F, read as search summaries].

### Inferences
- The six foes contain **no question for a sword**. "Walk here and swing" answers all of them.
- **The Grave Guard as planned is too weak against a sword** (`research_notes/Veilbound whole game advancement/plan_variety.md`, phase 3: 20 health, 0.55 s warning). Three swings deal 31.5 within 0.6 s of the first, and each one pushes it away. Most of them would die before or as they strike [M, not tried]. It needs about 36 health, full knockback resistance, and a strike that a hit doesn't cancel.

### Gaps
- Per-group numbers with relics weren't split.

## 3. How do relics stack, and how many does a run give?

### Takeaway
A full clear gives about 8 relics before the last boss, and the Mummer has two more. One relic adds about 10% on average, but attack speed, damage and slow multiply each other. Swords gain less than tears do.

### Cited Findings
**Supply**, 120 seeds, three floors [M]: 12.4 fights and 45.6 foes a run. Each floor has a treasure, a shop and a secret pedestal, each a relic three times out of four (`ItemPool.ActiveShare` 0.25) [F].

| Before the Sovereign | Relics |
|---|---|
| Treasure rooms, 3 floors | 2.3 |
| Shops, if all are paid | 2.2 |
| Secret rooms, if all are found (each also gives a curse) | 2.3 |
| Rewards of the first two bosses | about 1.5 |
| **Full clear** | **about 8.2** (pedestals alone: median 7, from 3 to 9) |
| Mummer's start | +2 and an active |

- The user's run had 15 rooms and 49 kills. The average run holds 12.4 fights and 3 bosses, 45.6 foes and 3 bosses: so **he cleared practically everything**, and "many relics" means roughly 8 to 10 [M; the exact list isn't known].

**One relic alone**, damage a second against a still target, compared with none [M]:

| Relic or set | Sword | Tears |
|---|---|---|
| Quickening Shard | **1.40** | 1.36 |
| Death Scythe | 1.38 | 1.25 |
| Hollowed Heart | 1.19 | 1.50 |
| Solar Core | 1.26 | 1.61 |
| Veil Tear | 1.14 | 1.38 |
| Twin Prism | 1.05 | **2.25** |
| Trinity Core (three foes) | 1.10 | **2.79** |
| Average of all 51 | 1.10 | 1.11 |
| Veil Tear + Quickening Shard | 1.60 | 1.87 |
| Shard + Trinity Core + Twin Prism (Prism Storm; three foes) | 2.25 | **5.14** |
| Frost Needle + Ghost Needle (Glacial Lance) | 1.53 | 1.88 |
| the same + Veil Tear + Shard | **2.48** | **3.24** |

- A still target hides relics that need kills, low health or movement: 26 of 51 showed nothing for the sword. Real worth is higher for Bloodlust Sigil, Executioner's Brand, Last Vigil, Carrion Moths and Ossuary Drum.
- The Shard takes a **flat** 0.10 s off the delay (`scripts/items/ItemData.cs:93`) [F]. That is +50% swings for a Bladesmith, +38% shots for a Wanderer [M]. On paper the fastest hero gets the most.
- Isaac tames the same problem with a square root: each damage up adds less than the one before, while multipliers stay strong ([wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Damage)) [F].

**What relics change in whole runs**, Normal, 24 runs per sword row [M]:

| Hero and relics | Unbeaten | HH lost a run | Sovereign, seconds |
|---|---|---|---|
| Sword Mummer, only the start relics | 24 of 24 | 5.4 | 42 |
| careful (5.5 at the end) | 24 of 24 | 4.4 | 35 |
| all (10.0) | 24 of 24 | 3.9 | 28 |
| Bladesmith, careful (3.7) | 24 of 24 | 7.4 | 38 |
| Bladesmith, all (8.5) | 24 of 24 | 5.3 | 30 |

### Inferences
- The user is right that power piles up: the Sovereign falls a third sooner. But **the sword was already safe before the first relic**. Fewer relics would make the run longer and duller, not more dangerous.
- For a Wanderer relics matter much more: floor 3 rooms cost 3.40 HH bare, 2.35 careful and 1.67 with all [M].

### Gaps
- Synergy chances with a player who chooses, actives and curses weren't played.

## 4. How do foe and boss health, guard, Exposed, Broken and parry work together?

### Takeaway
Foes grow by 31% until floor 3, a good pair of relics alone gives 60 to 150% on a still target. At bosses the guard hides nearly all of it from swords: a sword is already at the guard's floor with no relic at all.

### Cited Findings
- Foe health is 1.10 per floor and 1.08 per tier: 1.00 / 1.10 / 1.31; bosses 1.00 / 1.22 / 1.58; Hard 1.35 and Nightmare 1.75 times that (`DS:134-153`) [F].
- **Guard** (`scripts/bosses/spine/SpineBoss.cs:253-300`) [F]: damage outside openings fills a bucket that drains at health / `GuardSeconds`, 11 to 13 a second. A full bucket weakens hits down to 40% (`GuardFloor`), after 1.5 s of slack. Exposed x1.25 and Broken x1.5 have no guard.
- So, between openings, raw damage of 11 to 27 a second all arrives as about 11, and more arrives as 40% of itself [M]. The Bladesmith's 31.5 becomes 12.6.

Boss fights with the relics a seed really offers, dodging bot, Normal, 10 fights per cell, median seconds [M]:

| | Goliath none / careful / all | Weaver | Sovereign |
|---|---|---|---|
| Bladesmith | 18.4 / 17.7 / 17.1 | 22.1 / 19.0 / 17.5 | 48.1 / 43.0 / 32.1 |
| Sword Mummer (6 fights) | 19.5 / 19.0 / 16.3 | 22.9 / 19.0 / 18.0 | 46.6 / 38.3 / 30.4 |
| Wanderer | 46.7 / 43.0 / 40.4 | 63.2 / 59.3 / 29.3 | 102.0 / 98.1 / 49.7 |

- With 1.5 times the boss health and all relics: Bladesmith 20.9 / 21.9 / 41.0 s, Wanderer 60.8 / 44.0 / 62.1 s [M]. The sword pays 4, 4 and 9 seconds; the Wanderer 20, 15 and 12.
- Openings are 4 to 18% of the time but give 10 to 37% of the damage [M]. A Bladesmith without relics broke the boss in 2 of 40 fights on floors 1 and 2, and about once per Sovereign fight.
- Other games: Gungeon caps bosses at 30, 42, 60, 70 and 78 damage a second by floor, over 3 s ([wiki](https://enterthegungeon.wiki.gg/wiki/Bosses)); Isaac's late bosses have a soft cap over 4 s with at least 9% getting through ([wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Damage_Scaling)); Risk of Rain 2 gives foes +30% health **and +20% damage** per level ([wiki](https://riskofrain2.wiki.gg/wiki/Difficulty)) [F]. Ours grows in health only.

### Inferences
- **Changing `GuardSeconds` alone does nothing for a sword.** At 40 s instead of 30 the rate falls to 8.3, but the sword still gets its 40% = 12.6 [M, formula only]. Only `GuardFloor` moves it: 0.30 gives about 11, so a Goliath fight of roughly 20 s. That is little gain for a rule players dislike elsewhere. Leave the guard alone.
- Agrees with the earlier report that the guard hides blade relics, and gives the reason in one number.

### Gaps
- A person parries and breaks more or less often than this bot. Unknown.

## 5. How do Rally, hearts and Wards change the danger?

### Takeaway
This is the part no earlier note measured. Rally gives back nearly everything the bots lose, and hearts would do it a second time.

### Cited Findings
- Lost health stays open for 2.5 s; **each own hit on each foe returns 1 HH** and restarts the 2.5 s (`PC:1335-1395`, `PlayerStats.cs:72`, `CombatPipeline.cs:118`) [F]. A sword swings every 0.30 s and can hit three foes at once, so a lost half heart is back in the next swing.
- On Normal a hit costs 1 HH on floors 1 to 7. **Hard's 1.25 is rounded away on floors 1 to 3** (`DS:178-182`) [F].
- **Per room fight, after Rally and hearts**, the Bladesmith is down 0.00 to 0.05 HH on every floor; the Wanderer 0.04 / 0.06 / 0.72 [M].
- **At bosses, where no hearts lie about**, about 400 dodging fights: average final loss 0.00 hearts in nearly every cell. A Bladesmith who stands still loses 2.3 hearts to the Goliath and wins **all** of it back, 8 of 8 lived [M].
- (In whole runs the "won back" count can pass the losses a little, because hits still count while a heart has already filled the bar.)
- **Nightmare**, Bladesmith, whole runs: lost 30 HH, won back 30.7, 24 of 24 unbeaten. The Wanderer lost 102 and was unbeaten in 1 of 12 [M].
- **The repo's benches can't see this.** `test_boss_fights.gd:432` and `bench_fight_rooms.gd:140` refill the health after each hit, so their damage and "survived" are before Rally [F].
- Hearts drop from 45% of kills when hurt and from **30% at full health** (`scripts/enemies/BaseEnemy.cs:944`); red champions always drop one [F]. That was 14 hearts a run, 1.7 full bars of a Bladesmith [M].
- `Heal()` doesn't touch the open Rally amount (`PlayerStats.cs:197`), so a heart picked up during Rally and the next hits both heal, up to the maximum [F]. Small, probably not intended.
- Bloodborne, the usual model, returns a share of the lost health by weapon and attack; guides disagree on the window, about 2.5 to 5 s ([wiki](https://bloodborne.wiki.fextralife.com/Rally)) [F, search summary]. Firearms there don't win health back. Ours returns the same for a swing and a tear.

### Inferences
- Rally is a fine idea and suits a sword. The fault is the exchange rate: **one swing pays for one hit**, so there is nothing to earn.
- It also explains why "Hard" and "Nightmare" don't help a sword.

### Gaps
- Wards weren't measured apart. The Vow-Keeper gets no Rally from lost Wards in these numbers (0.89 HH lost, 0.81 final, floor 3), so she shows what a sword costs without Rally.

## 6. Which remedies work, by measurement?

### Takeaway
Seven kinds of change, tried on whole runs. For a sword only knockback, slower swings and more foes add real danger, and only together with less healing does anyone lose.

### Cited Findings
Normal, all relics. Bladesmith 24 runs, Wanderer 12 runs, start values 5.3 and 15.4 HH lost [M]:

| Change | Bladesmith unbeaten, HH lost | Wanderer unbeaten, HH lost |
|---|---|---|
| **Today** | 24 of 24, 5.3 | 11 of 12, 15.4 |
| Foe health x1.3 / 1.6 / 2, boss x1.2 / 1.5 / 1.8 | 24, 7.4 | 9, 26.8 |
| Hits x1 / 1.5 / 2 by floor | 24, 8.2 | **6**, 25.2 |
| No Rally | 24, 6.2 | 9, 15.9 |
| Hearts at 40% | 24, 5.3 | 11, 13.5 |
| No Rally, hearts at 40% | 24, 6.3 | 5, 18.1 |
| Half Rally, hearts at 40% | 24, 5.8 | 9, 19.2 |
| the same + hits x1 / 1.5 / 2 | 24, 7.9 | 3, 27.6 |
| the same + foe health x1 / 1.25 / 1.5 | 24, 10.3 | **0**, 37.3 |
| **Knockback x0.4** | 24, 6.9 | not tried |
| **Knockback x0.1** | 24, **11.8** (rooms 10.0 instead of 3.8) | not tried |
| Swing delay x1.3 | 24, 9.0 | - |
| Reach x0.8 | 24, 6.6 | - |
| Knockback x0.4, delay x1.3, reach x0.8 | 24, **16.2** | - |
| Foes walk 1.4 times as fast | 24, 6.3 | 9, 20.8 |
| Half as many foes again | 24, 8.5 (hearts 14 > 29) | 7, 30.3 |
| **Knockback x0.4, delay x1.15, half as many foes again, half Rally, fewer hearts, hits x1 / 1.5 / 2** | **19**, 28.1 | not tried |
| Hard with hits x1.5 / 1.5 / 2, half Rally, fewer hearts | **19**, 14.4 | 0, 48.8 |

The sword Mummer agrees wherever both were run (24 of 24, except 23 with everything but knockback, and 18 on that last Hard).

### Inferences
- **Every blunt knob lands on the ranged heroes.** Health, hits, hearts, speed and number of foes cost the Wanderer 2 to 11 of 12 runs and the sword none.
- **More foes feed the hero**: hearts doubled. Any plan for more foes needs a limit of hearts per room.
- The order is therefore: first make foes reach the sword, then make a hit cost something, and only then look at numbers.

### Gaps
- 24 of 24 says "at least about 88%", not "always" (95% range). Rows with 12 runs differ by luck by up to 3 or 4 runs.
- "Half Rally" took back every second returned half heart; "hits x1.5" let Rally return only the first part. The built rules will differ slightly.
- The extra foes stood beside the planned ones, not in planned places.

## 7. The remedies in detail: files, numbers, effect

### Takeaway
Build A to D as one step, play it, then decide on E. Don't do F and G.

### Cited Findings
Everything here is a proposal [G]; effects are from section 6 [M]. "Deal" = the same seed gives other rooms, foes or drops, so `ContentVersion.Current` (`scripts/systems/ContentVersion.cs:10`) goes from 2 to 3 and `test_content_version.gd` gets a new line.

| | Change | Files and numbers | Effect | Deal changes |
|---|---|---|---|---|
| **A. Steady foes** | Some foes keep walking when struck | `KnockbackResist` (`BaseEnemy.cs:708`) overridden: Chaser 0 to **0.7**, Charger 0 to **0.6** and 1.0 during its rush, Slime 0.3, champions +0.2. Fly and Shooter stay 0. Later the Grave Guard 1.0 | sword's room losses up by 40% (x0.4 for all) to 160% (x0.1 for all) | no |
| **B. Rally is earned** | One swing returns at most 1 HH however many foes it hits, and **3 hits** are needed per HH; a heart closes that part of Rally | `PC:1335-1381`, `PlayerStats.cs:72` and `:197`; keep 2.5 s. Bloodsworn keeps 4 s and needs 2 hits; check Bloodletter, Dagger. Texts in `GuideHints.cs`, `PauseMenu.cs`, HUD | alone nothing for a sword; it is what makes A count | no |
| **C. Hearts when needed** | 45 > **30%** hurt, 30 > **10%** at full health, at most 2 per room | `BaseEnemy.cs:944`; the freed share becomes coins, or runs get poorer | 14 > about 7 hearts | yes |
| **D. Hard keeps its word** | On Hard, announced attacks (rush, Turret orb, leap) and champions deal 2 from floor 1; a Fly and a plain tear stay 1 | `DS:178` gets a second rule, `ChargerEnemy.cs`, `TurretEnemy.cs:50`, `SlimeEnemy.cs` | close to the measured Hard row: sword 19 of 24 instead of 24, but there **every** hit was raised, so this gentler rule gives less | no |
| **E. Grave Guard for real** | 36 health, resists all knockback, front blocks swings and tears until it strikes, 0.55 s warning, 0.9 s opening | new foe, floor 2 on, one per group, in place of a Chaser | first foe that a sword must walk around | yes |
| **F. Foe or boss health** | not recommended | `DS:138`, `DS:150` | sword nothing; Wanderer +11 HH a run, bosses +12 to 20 s | no |
| **G. Fewer relics** | not recommended as a cure | `RoomManager`, `ItemPool` | longer fights, no new danger | yes |

- **Small honest fixes to go with it:** Quickening Shard from -0.10 s to **-25% delay** (`ItemData.cs:93`), so every hero gets +33% instead of +38 to +50%. The Mummer's sword: roll the damage **a second** once (0.8 to 1.2) and split it at random into strong-and-slow or weak-and-fast, so the range is 0.8 to 1.2 instead of 0.67 to 1.5 (this changes what a Mummer seed gives, so do it with C).
- **Only if A to E aren't enough:** sword delay 0.30 > 0.34 s. Measured x1.3 gave 9.0 instead of 5.3 HH.

### Inferences
- **Expected after A to D on Normal** [G]: a sword loses 8 to 12 HH a run instead of 5, wins back about a third instead of all, finds 7 hearts. A careless sword should then sometimes reach the Sovereign hurt. A good player still wins, which is fine for Normal.
- **Protect the Wanderer.** B and C cost the ranged bot about 2 of 12 runs. Give back: on floors 1 and 2 `watcher` and `cover` get one Shooter shot less often (fire 1.8 > 2.1 s). Shooters cause two thirds of all Wanderer losses.
- **For relics to feel strong and still leave a fight**, pay in kind: relics that change the attack (release 4) instead of more plain damage.
- Ranked runs: A, B and D change how hard a run is without changing the deal. Raise the content number once for the whole package anyway, so scores from before and after don't share a board.

### Gaps
- A to E as written were **not** built. Knockback was lowered for all foes on the hero's side, not per foe. The Wanderer wasn't tried with A; his tears push too, so foes would come closer to him as well. Measure that first.
- Fairness: with weak knockback, can a sword still step out of two Chasers on foot? Needs a test with the 190 px/s hero.

## 8. How should it be tested from now on?

### Takeaway
Keep a whole-run bench. It showed in an hour what the separate benches couldn't.

### Cited Findings
- My scripts lie only in the scratchpad: `C:/Users/nsarh/AppData/Local/Temp/claude/s/725961786906/scratchpad/power/` (`whole.gd` whole runs, `rooms.gd`, `boss2.gd`, `dps.gd`, `offers.gd`, logs beside them). That folder can vanish; copy `whole.gd` to `tests/` if it is wanted.

### Inferences
- **Bands for Normal** [G], for bots that don't dodge in rooms: sword loses 9 to 14 HH a run (now 5.3), Wanderer 12 to 18 (now 15.4); Rally returns 30 to 50% (now about 90 to 100%); no hero is unbeaten more often than another by over 20 points.
- Log four numbers per real run: HH lost, HH won back, hearts taken, lowest health. The user's next run then answers what this note can't.

### Gaps
- The feeling of a fight isn't in any number here.

## 9. Against the earlier notes

### Takeaway
The earlier work was right about the guard and about heroes before health. It missed the healing.

### Cited Findings
- **Confirmed:** the guard swallows blade relics (`gap_aim_mode_confounds_hero_balance.md`); foe health should come last; healing relics are weak because of Rally (`own_builds_items_economy.md:164`).
- **Corrected:** "Bladesmith 18.4 > 18.3 s with two relics a floor" used relics that a seed doesn't offer. With real pedestals it is 18.4 > 17.1, 22.1 > 17.5 and 48.1 > 32.1 s [M].
- **Corrected:** `challenge_and_power.md` calls 4.9 hits a run "the strongest number behind too easy". The whole-run number is nearly the same (5.3 HH), but about all of it is healed again, which matters more.
- **Contradicted:** its step "play Hard, once repaired, before changing Normal" is still sensible, but repairing the damage alone won't threaten a sword: Nightmare already deals 2 and the sword bot lost no run.
- **Changed:** the Grave Guard needs more health and must not be pushed.

### Inferences
- The user's feeling is right, his explanation half right: relics make it faster, Rally and knockback make it safe.

### Gaps
- One human run without a log, against bots that are neither good nor bad in the way people are. For a few minutes five test programs ran at once instead of four; game time is fixed per frame, so results shouldn't be affected. One extra series (Wanderer without relics, whole runs) hit the time limit and is left out.
- The Bloodborne, Hades and PC Gamer facts come from search summaries; the Gungeon, Isaac and Risk of Rain 2 pages were read through a summarising tool.
