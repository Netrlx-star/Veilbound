# Gap 1: what happened in the user's winning run

Written 26 December 2026. **The gap is mostly closed without a new run.** The Play Log was off, but the game log, the save's result rows and the run's seed (recovered here) say nearly everything except how much health was lost.

**Marks:** [F] read in the code, the save or the game log. [M] worked out by me from them. [G] my guess. [P] what the user said. **HH** = half a heart.

**How it was done, so it can be judged.** I read a copy of the local save (result, counter, codex and achievement tables; not the accounts table) and `godot.log`. The seed isn't stored for ordinary runs. `RunRng.Begin` takes it from Godot's clock-based randomizer, and the session's start is known from the log, so I searched the possible clock values in a scratch program outside the repo, with a copy of the floor and item rules. The program was first checked against an older save, whose floor 1 it reproduced cell for cell. Nothing in the repo or the real save was changed.

**The run's seed: `3921348585692978648`** (dungeon version 2, Mummer, Normal).

## Is the recovered seed really the run?

### Takeaway
Yes, as good as certain. The search used only the room routes. The items were not used to find the seed, and all of them fit.

### Cited Findings
- The log shows floors of 8, 6 and 10 rooms (floor 3 drawn twice: 6, then 10) and every cell entered. One candidate among about 3.7 billion fits all three floors. [M, `godot.log`; `RoomManager.cs:298-398`]
- Godot seeds from Unix time plus microseconds since the start — [Godot source, random_pcg.cpp](https://raw.githubusercontent.com/godotengine/godot/4.7.2-stable/core/math/random_pcg.cpp). The generator's constructor already does so once — [random_number_generator.h](https://raw.githubusercontent.com/godotengine/godot/4.7.2-stable/core/math/random_number_generator.h). [F]
- Not used in the search, and all right: the two starting relics in order, seven more relics and actives at the right time, the trinket in room (4,3), the Omen of the Gate in room (4,5) on floor 1 and its jump to the treasure room (the log goes from (5,5) straight to (3,4)), and the Wax Seal in floor 3's shop. [M]
- The item count fits: 9 in the save, 9 in the list below. [F, `RunScores.ItemsCollected`; M]

### Inferences
- Any seed can be set with `GameManager.DebugSetNextSeed`, so this very run can be played again by the user or by bots.

### Gaps
- The seed was not replayed in the real game (no builds or tests allowed here). A replay should show the items below; that is the last check.

## Which weapon and which numbers did the Mummer roll?

### Takeaway
A **sword**, with a slightly weak blade but a very large health bar: 5 hearts, then 6 with the first relic.

### Cited Findings
| | Bladesmith | This Mummer | With the relics |
|---|---|---|---|
| Damage | 6.5 | 5.85 (x0.90) | 6.35 (Viper Fang +0.5) |
| Time between swings | 0.30 s | 0.314 s | 0.314 s |
| Health | 8 HH | **10 HH** | **12 HH** (Soul Vessel) |
| Speed | 215 | 217 | 267 after boss 1 (Astral Boots) |
| Reach | 54 px | 45 px | 45 px |

- [M] from `CharacterDef.Resolve` (`CharacterDef.cs:329-349`) and the seed. The save agrees on the sword: 80 deflected shots, and in this run only a blade (or a parry with it) can deflect (`SwordSlashArc.cs:120-140`, `SpineBoss.cs:407`). [F]
- Viper Fang's poison: 35% of the hit every 0.7 s, about 3.2 damage a second beside about 20 from the blade, so roughly +16% while it lasts. [M, `SwordSlashArc.cs:110`, `CombatPipeline.cs:112`, `StatusEffectManager.cs:9`]
- The Mummer's wisp strikes on every 3rd attack that hits, for a flat 10 in sword runs (`HeroPowers.cs:41-44`). [F] That is 3.3 extra per landed swing, about **+57%** on 5.85. [M]

### Inferences
- Most of the extra damage was there **from the first room** and came from the hero's power, not from relics. [M]
- 10 HH is the top of what the roll can give (6, 8 or 10). The roll was lucky in health, unlucky in damage and reach. [M]

### Gaps
- None that matter.

## Which relics, and did the damage really stack up?

### Takeaway
Nine items, but only **one** raised the damage number: +0.5, or 8.5%. What the user felt is real, but it was not stacked damage relics.

### Cited Findings
| When | Item | From | What it did for this hero |
|---|---|---|---|
| Start | Soul Vessel | kit | +1 heart |
| Start | Last Vigil | kit | +30% damage, only at 1 heart or less |
| Start | Ember Censer (active) | kit, not counted | only 1 burning kill in the run's counters |
| Floor 1 | Viper Fang | treasure | +0.5 damage, poison on every hit |
| Floor 1 | Astral Boots | boss 1 | +50 speed |
| Floor 2 | Lingering Shade | treasure | each kill raises a ghost for 3 s, half the hero's damage per touch |
| Floor 2 | Winter's Hymn | boss 2 | **nothing**: it needs a slowed foe, and no item here slows |
| Floor 3 | Astral Burst (active) | shop | clears bullets, hits foes |
| Floor 3 | Bramble Mail | treasure | foes that touch the hero take 3x damage |
| End | Shroud of Ash | boss 3 | nothing, the run was over |

- [M] for places, from the seed. [F] for what was taken: codex rows and the count of 9. Bramble Mail is the one item without its own proof of the pick-up: it was already in the codex, but the count is only right with it.
- **No synergy or set.** The save has no synergy counter at all. [F]
- Trinkets: Pilgrim's Token (floor 1), then Wax Seal (floor 3). Four things were bought in shops; two are the Astral Burst and the Wax Seal, the other two are unknown. [F, M]
- Left lying or not found: Tithe Purse (shop 1), Hourglass of Time (shop 2), and all three secret rooms (Twin Prism, Lantern Wisp, Crimson Chalice). [M; no `secrets_found` counter, F]
- The user's words were that they got many relics and the damage stacked up. [P, `vault/04_Roadmap.md`]

### Inferences
- When the Sovereign fell, three of the nine had done little or nothing for damage or safety (Winter's Hymn, Shroud of Ash, and Last Vigil unless health was very low). [M]
- What probably felt like stacking: wisp + poison + ghosts + thorns + deflected shots all show numbers at once. **Many sources, not big numbers.** [G]
- So "one of two relics" (release 4) is right for *choice*, but it would hardly have made this run harder. [G]
- Winter's Hymn as a boss relic for a hero without any slow is a plain content fault: the reward for floor 2 was empty. [M]

### Gaps
- How much of the damage came from which source. Nothing records it, not even the Play Log's design.

## How much health was lost and won back?

### Takeaway
**Not recorded anywhere, and the seed can't tell.** The save only gives limits: the user was hit on every floor and lost health in all three boss fights.

### Cited Findings
- Lost at least 1 HH in **each** boss fight: a boss beaten without losing health sets an `untouched_...` counter, and none exists. So at least 3 HH in the run. [F, `ProgressionManager.cs:631`]
- Hit on every floor before or during its boss: no `unscarred_floors`. [F, `:630`]
- Picked up at least one heart before floor 3: no `abstinent_runs`. [F, `:599`]
- No fight ended at exactly half a heart: no `last_breath`. [F, `:89`]
- A sword bot that never dodges loses about 5 HH a run against a bar of 8, and Rally returns nearly all of it. [M, `own_power_curve.md`] The user had a bar of 12.

### Inferences
- With 12 HH, Rally and hearts, the run was probably never close. [G]

### Gaps
- Total lost, won back by Rally, by hearts, and the lowest point. **The Play Log as built answers only half of it.** It writes each hit with the health left after it (`PlayLog.cs:52`), but no line for Rally, hearts or other healing. From two hits in a row one can work out how much came back between them, not from what. So add idea 3 before the next run, then play this same seed.

## How long did each part take?

### Takeaway
Floor 1 took about half the time; floors 2 and 3 went by fast.

### Cited Findings
- The run began about 13:20:04 and ended 13:29:18: 9:14 on the clock, 7:48 counted by the game. [M from the seed's clock value; F, `RunScores`]
- Clock time: floor 1 about 4:00, floor 2 about 1:45, floor 3 about 3:30. [M, times at which the codex and achievements were written, so a few seconds off]
- Boss 1 fell within 4 minutes of play (`swift_floor1` went from 1 to 2). [F]
- 30 of the 80 deflected shots came in the last 55 seconds, the end of the Sovereign fight. [F, the 50th at 13:28:23]
- 49 kills, 6 of them champions; every room of every floor was entered except the secret ones. [F, M]

### Inferences
- 30 returned shots in 55 s means the sword **turned the last boss's bullets into its own attack** without needing timing. That fits the earlier finding that the plain swing deflects by itself. [M, G]
- The run was not long because of careful play and not short because rooms were skipped: this is what a full clear lasts. [M]

### Gaps
- The length of each boss fight.

## What does this change in the other notes?

### Takeaway
It confirms "safety, not damage" and corrects one line in `builds_and_items.md`.

### Cited Findings
- **Contradicts** `builds_and_items.md:26` (its relics are unknown): they are known now. [M]
- **Confirms** `own_power_curve.md` (relics make it faster, Rally and knockback make it safe): one direct damage relic, still an easy win. [M]
- **Weakens** the picture that relics on floor 3 made *this* run easy: the bots' 46 > 26 s used two random relics a floor on another roll. [M]

### Inferences
- Still one run by the developer, on a lucky health roll. It shows that a sword can win easily *without* a strong build. It doesn't show how often. [G]

### Gaps
- A ranged hero in human hands: still no data at all.

## Ideas from this gap

1. **Replay this seed three times (small, no seed break).** After idea 3. The user with the Play Log on; the sword bot; the same floors with the Wanderer. Risk: the user knows the rooms now, so it will be easier.
2. **Always keep a run's seed and items (small).** Seed for ordinary runs in `RunScores.Seed` (null today, `Game.cs:272`) and the item ids in order, local only. Every win could then be explained without a Play Log. Risk: the seed must not make ordinary runs look like Daily runs on the server; keep it out of the sync, and a new column needs a migration.
3. **Damage and health by source (small to medium).** Play Log and end screen: sword, power, poison, ghosts, thorns, returned shots; lost, won back by Rally, won back by hearts, lowest point. It answers "what stacked up?". Risk: a tick that kills must be counted once.
4. **No dead boss relics (small).** A boss relic that needs something the hero lacks (Winter's Hymn without a slow) is drawn again, or Winter's Hymn brings its own weak slow. The second is simpler. Risk: drawing again changes seeds and needs a new dungeon version; the own slow doesn't touch the draws.
5. **Wisp as a share of damage for swords too (small, after the replay).** A flat 10 is worth most to a weak roll. Test 0.8 to 1.2 times the hero's damage. Risk: `docs/balance.md` numbers for the Mummer must be measured again; don't touch it on one run's evidence.
