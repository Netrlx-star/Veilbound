# Gap: how much of the blade/ranged difference is the control mode?

Date: 2026-12-24. Code read at commit `5cb4ce9`. No game, build or test was run for this note.

Marks: **[F]** read in our code or result files. **[C]** calculated here from those numbers. **[R]** reasoning. **[G]** guess, needs a measurement.

## Short answer

1. **The existing tables measure Hybrid with arrow keys, played by a bot. They do not measure the default mode.** Both bots set mode 2 and press only arrows [F] (`tests/game/test_boss_fights.gd:74, 295-302`; `tests/game/test_balance_benchmark.gd:94, 141-152`).
2. **In that mode, aiming explains little of the gap in the wave and up to about half of it at the Goliath.** In the wave, the kits alone predict a ratio of 1.62 and 1.47 was measured. At the Goliath, about half of the gap is still there when both heroes stand still and only attack [C].
3. **In the default mode the gap is probably larger.** Ranged heroes lose retreat fire and most of their firing time while dodging. Blades lose something too, but much less [R]. Nobody has measured it.
4. **Free aim helps tears most, the Pyre a little and blades hardly at all.** With four arrows a blade already covers all 360 degrees [C].
5. **Order: repair the bots, then aiming, then hero base numbers and powers, then item values, then enemy and boss health.** Measure after each step and change one thing at a time.
6. **Hold back two planned buffs until then:** more melee power damage, and a shorter Pyre charge. At bosses the guard swallows most of both [C].

## 1. What each mode does in the code

`GetShootDirection` is `scripts/player/PlayerController.cs:1131-1158`.

| | SingleButton (default) | Hybrid, arrows | Free aim (does not exist yet) |
|---|---|---|---|
| Directions | 8, always the last walking direction | 4; with two arrows held, one wins, no diagonal | all |
| Walk one way, attack another | no | yes | yes |
| Attack while standing | yes, in the last direction walked | yes, any of 4 | yes |
| Attack while retreating | only by turning round for a moment | yes, if the foe is on an axis | yes |

- [F] Default: `scripts/systems/SettingsManager.cs:54, 74, 168`.
- [F] `_lastMoveDirection` is overwritten on every physics tick with movement input (`PlayerController.cs:845-850`), before shooting is handled (`:390-392`).
- [R] So a standing diagonal aim is fragile: let go of one of the two keys a tick earlier and the aim snaps to an axis.
- [F] In Hybrid the F key is checked first, so **holding F overrides the arrows** (`:1138-1144`). If Hybrid becomes the default, the arrows should win while one is pressed. Otherwise a player who holds F will think the arrows are broken.
- [F] No mouse button or gamepad input is bound to attacks (`project.godot`, `[input]`).

## 2. Hit chance

### Tears and fireball

Share of all directions around the hero in which a still target can be hit without moving first [C].
Tear radius is 6 px, small foes 12 to 15, bosses 24 to 26 (`scenes/player/Projectile.tscn:6`, enemy and boss scenes line 7). The fireball is scaled by 2.2 (`scripts/player/Projectile.cs:83`).

| Shot and target | Distance | One direction | 4 (arrows) | 8 (walking) |
|---|---|---|---|---|
| Tear, small foe | 100 px | 6% | 26% | 51% |
| Tear, small foe | 220 px | 3% | 12% | 23% |
| Tear, boss | 220 px | 5% | 18% | 36% |
| Fireball, small foe | 220 px | 4% | 16% | 32% |
| Fireball, boss | 220 px | 6% | 22% | 44% |

- "One direction" is the case that matters in SingleButton while the hero is dodging: the direction is chosen by the dodge, not by the target.
- SingleButton covers **more** directions than the arrows when the hero can stand and turn. Its weakness is moving, not standing.
- The fireball also pierces and bursts in 80 px for 60%, but only when it ends at full range or on a wall, not on the first foe (`PlayerController.cs:964-979`; `ProjectileBehaviours.cs:46-60`).

**Free aim is not 100% in play.** Tears fly at 350 px/s (`PlayerStats.cs:150`), so a shot over 220 px takes 0.63 s.
- [C] Aimed at where a small foe is now, it misses if the foe moves sideways faster than about 32 px/s. At 280 px the limit is 25 px/s.
- [F] The Shooter keeps 240 to 340 px away and strafes at 30 px/s (`ShooterEnemy.cs:12, 34, 64-78`). At 280 px the player must lead the shot.
- [C] With a normally spread aim error, hits on a still small foe at 220 px are 92% (3 degrees), 70% (5 degrees) and 49% (8 degrees). On a boss: 99%, 89% and 69%.

The 100% for free aim in `first_hour_and_ux.md:61` is therefore an upper limit.

### Blades

- [F] The arc is 120 degrees wide, reaches 54 px and starts 16 px in front of the hero (`PlayerController.cs:1076-1080, 1094-1099`; `SwordSlashArc.cs:43-56`).
- [C] Four directions with 60 degrees to each side leave no gap: **every angle is hit at up to 75 px**, small foes and bosses alike. Eight directions or free aim cannot raise that.
- [C] In SingleButton one direction covers 30 to 42% of the circle. A small foe is hit up to about 58 degrees off the walking direction, a boss up to about 68. Circling a foe at 90 degrees misses.
- [F] The same arc deflects bullets (`SwordSlashArc.cs:119-139`). [R] Walking away in SingleButton gives up that protection too.

## 3. Uptime and retreat fire

### Retreating in SingleButton [C]

To shoot backwards the hero must press the opposite direction for a moment, attack, and turn again. Net retreat speed if every shot is fired that way:

| Hero | Turn of 0.05 s | 0.10 s | 0.15 s |
|---|---|---|---|
| Wanderer (200 px/s, a shot every 0.36 s) | 144 | 89 | 33 |
| Stormcantor (225, 0.28 s) | 145 | 64 | -16 |
| Pyre with fireballs (190, one every 0.87 s) | 168 | 146 | 124 |

Chasers walk at 60 px/s and Flies at 90 (`ChaserEnemy.cs:23`, `FlyEnemy.cs:30`).

- With 0.10 s turns the Wanderer only just holds a Fly off, and the Stormcantor does not. It also takes a clean rhythm: holding the key spends shots in the retreat direction.
- **The faster a tear hero shoots, the worse the default mode treats them.** Attack speed relics are partly wasted in it.
- **The Pyre is hurt least.** Charging works while walking anywhere, and the fireball takes the direction held on the last tick (`PlayerController.cs:947-960`). One turn per shot is enough.
- Blades cannot hit behind them in this mode, but they rarely need to retreat [R].

### Side by side

| | SingleButton | Hybrid, arrows | Free aim |
|---|---|---|---|
| **Tears** | approach good, standing fair, dodging and retreat poor | works on an axis; time goes into lining up | large gain; range and leading now matter |
| **Pyre** | usable, one turn per shot | must be on an axis at release only | moderate gain |
| **Blades** | front only; circling and backing off miss | full coverage | almost nothing |

## 4. How much of the measured gap is aiming?

### The wave [C]

Fewest attacks needed for the eight foes, times the attack delay, against the measured clear time (`docs/test-results.md`, "Balance benchmark"). It ignores walking, multi-hits, Bright Star, Toll and Burn.

| Hero | Attacks | Ideal, s | Measured, s | Ideal / measured |
|---|---|---|---|---|
| Wanderer | 27 | 9.7 | 16.5 | 59% |
| Bladesmith | 20 | 6.0 | 11.2 | 54% |
| Vow-Keeper | 15 | 4.8 | 9.2 | 52% |
| Tithe Warden | 23 | 7.8 | 12.1 | 65% |
| Stormcantor | 35 | 9.8 | 17.0 | 58% |
| Pyre | 14 | 12.1 | 19.9 | 61% |

- All heroes lose a similar share: ranged heroes to lining up, blades to walking. **The difference in clear time is already in the kits.**
- Free aim removes the ranged loss but not the blade's walk. At 85% efficiency the Wanderer would need about 11.4 s, **level with the Bladesmith's 11.2 s without any buff** [C from an assumed efficiency].
- The hearts lost (3.5 against 0.5) are not a clean hero number. This bot never dodges bullets (`test_balance_benchmark.gd:71-83`), and the blade deflects them just by swinging. Backing off is also usually off-axis, so its shots miss.

### The bosses

[F] Goliath, Normal, base kit (`docs/test-results.md`, "Boss fights"):

| Bot | Wanderer | Bladesmith | Ratio |
|---|---|---|---|
| dodge | 46.7 s | 17.1 s | 2.73 |
| idle (starts lined up, only attacks) | 32.7 s | 19.9 s | 1.64 |

- [C] On a log scale the kit accounts for about **half** of the gap (1.64 of 2.73). The other half is the price of dodging and lining up, which only the Wanderer pays.
- That half is a **ceiling** for what aiming can win back, because dodging itself also costs time. It is one boss; idle bots did not finish the other two fights.
- [C] A simple model of the guard (`SpineBoss.cs:245-291, 352`) fits the Wanderer's times if 60% (Goliath), 39% (Weaver) and 58% (Sovereign) of possible hits land. It leaves out openings, phase changes and teleports, so read it as rough size only.

### The guard hides changes to blades

[F] Outside openings a boss lets full damage through only up to about 11 to 13 a second, and never less than 40% (`docs/balance.md:180-186`). The Bladesmith makes about 35 a second, the Wanderer about 12.

| Model, Goliath [C] | Time |
|---|---|
| Wanderer, 60% / 80% / 100% of hits land | 46.8 / 35.3 / 28.4 s |
| Bladesmith, 60% / 80% / 100% | 28.2 / 26.4 / 22.2 s |
| Bladesmith, Rupture 18 instead of 12 | 18.9 s (from 22.2) |
| Pyre with Burn, charge 0.8 s / 0.6 s | 28.6 / 28.0 s |
| Boss health +40%, Wanderer at 80% | 49.3 s (from 35.3) |
| Boss health +40%, Bladesmith at 80% | 28.2 s (from 26.4) |

Only the differences between rows are useful: the model is too slow for blades (17.1 s measured).

- The Wanderer's time follows accuracy almost one to one. A blade's barely moves.
- So "blades gain little from items" is partly a **guard effect**, not an item effect. Judge blade items in rooms.
- Boss health is not a neutral knob: more of it slows tears far more than blades.
- Free aim may push the Wanderer below the 45 to 60 s design target for the Goliath. The test's alarm is at 38 s (`test_boss_fights.gd:27-28`).

### The Pyre is a special case

- [F] Burn deals 40% of the hit every 0.4 s for 3.5 s (`CombatPipeline.cs:32-34, 112-113`; `StatusEffectManager.cs:172`). [C] A fireball's Burn is about 9 damage a second, nearly as much as the fireballs themselves (10.4). Missing one or two hardly matters, which explains the short boss fights.
- [F] A running Burn keeps the strength of the hit that **started** it; later hits only refresh its time (`StatusEffectManager.cs:110-112, 132-142`). [R] Opening with a tapped ember leaves a weak Burn (3 a second) for as long as it is refreshed. This looks unintended and should be decided before the charge time is touched.
- [F] The wave bot releases the fireball after 0.85 s **whether or not a foe is in line** (`test_balance_benchmark.gd:144-148`). The boss bot waits for the line (`test_boss_fights.gd:301`). The Pyre's 19.9 s in the wave is therefore partly a bot fault.

## 5. What this does to the other notes

| Earlier conclusion | Now |
|---|---|
| Ranged heroes are slow | True in Hybrid. Mostly kit in the wave, about half kit at the Goliath. Size in the default mode unknown |
| Ranged heroes get hurt more | Weak evidence: the wave bot does not dodge. The dodge bot at bosses loses 0 to 0.5 hearts with any hero |
| Blades gain little from items | Still true at bosses, but the guard causes part of it. Not shown for rooms |
| Shorten the Pyre's charge | Wait. Little effect at bosses; repair the wave bot and decide the Burn rule first |
| Percent instead of flat damage | Sound for item fairness, but do it after the hero numbers are fixed, because it is defined relative to them |
| Raise melee powers | Wait. Free aim closes part of the gap from the other side, and blades are ahead today |

## 6. Order of work

**Rule: one change, one measurement, one commit. Never tune two layers from the same table.**

| Step | Change | Measure | Go on when |
|---|---|---|---|
| 0. Bots | Aim mode as an environment variable; Pyre waits for the line; count attacks made and attacks that hit; report game time | All heroes, base kit, Hybrid. This is the new baseline | Hybrid numbers match the old ones, except the Pyre's |
| 1. Aiming | Hybrid as default with arrows before F; then mouse and stick aim. Fix the feel and any aim help, then freeze it | Heroes x modes, base kit, wave and three bosses | The target mode is chosen and no longer changes |
| 2. Heroes | Base damage, delay, Burn rule, powers. If powers become a share of damage, choose the share so that the base value stays the same | Base kit only | Wave times within the band below |
| 3. Items | Flat to percent, tears against blades | Build against kit, **rooms first**, bosses second | Similar gain for each hero in rooms |
| 4. Health | Enemy health, then boss health and guard | Wave, then `-BossMatrix` once | Wanderer back in the design times |

Why this order [R]:
- **Aiming first**, because it changes how many hits land. Every damage number is multiplied by that, and by a different factor for each hero.
- **Heroes before items**, because an item's worth is a share of the hero's base.
- **Health last**, because it moves all heroes together in rooms. It should set the length of a fight, not repair differences between heroes. Small foes die in 2 to 5 hits, so check hits-to-kill again after any change.
- **The long matrix only once, at the end.** It takes about 195 minutes of suite time (`docs/boss-measurements.md`).

### Which mode to balance for

- Tune on **the mode most players will use**: mouse or stick if they are built before 4 January, otherwise Hybrid.
- Keep SingleButton as a comfort option and only check that it can win. Do not raise ranged damage to rescue it: that would overshoot in every other mode.
- Better help for keyboard-only play is **aim assist**: bend the shot to the foe with the smallest angle, then the nearest, a fixed rule so the same seed still behaves the same. One prototype gives keyboard-only players up to 50 degrees of assist for ranged attacks and automatic aim for melee, and leaves mouse players manual ([Castle Fractal devlog](https://hatfelt.itch.io/castle-fractal-combat-prototype-02/devlog/744345/06052024-melee-and-ranged-auto-aiming)).

### Suggested bands [G]

- Wave, base kit: every hero within 0.7 to 1.4 times the median. Today the test allows 2.5 times.
- Goliath: Bladesmith at least 0.5 of the Wanderer's time (today 0.37; the test allows 0.25 to 1.1).
- The same hero in Hybrid against free aim: at most 1.3 times slower. If it is more, improve the aim help, not the damage.

### How the bots should aim

- **SingleButton:** press F, and for each shot walk 0.10 s towards the nearest of the eight directions. Dodging has priority; shots fired while dodging go where the hero walks.
- **Hybrid:** as today.
- **Free aim:** the bot needs a way to set an aim vector, best as one input that `GetShootDirection` reads and that mouse and stick also fill. `DebugAttack` (`PlayerController.cs:314`) is not enough, because it skips the attack delay.
- Free aim needs human error or it will flatter ranged heroes: 0.25 s delay, no leading, and spreads of 3 and 8 degrees as a good and a weak player. The error must come from the test's own seeded numbers, not from `RunRng`.
- **More trials.** The Wanderer's three wave trials were 15.7, 16.5 and 22.2 s, so differences under about 30% cannot be seen. Use at least ten rotations.
- Remove the Stormcantor's stalled 45 s trial from comparisons until its cause is known (`vault/04_Roadmap.md:31`).

## 7. What other games and studies say

- The Binding of Isaac, built on four directions, sells more aiming freedom as an **item**: Analog Stick gives diagonal fire on keys and any direction on a stick, plus a small fire rate bonus ([wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Analog_Stick)). [R] There, freedom of aim counts as power, so it should be measured like a buff here.
- In a shooter study with 16 advanced players, mouse and keyboard made 28.1 hits a minute and a standard gamepad 21.7 ([York University](https://www.yorku.ca/mack/FuturePlay2.html)). First-person tasks, so only a hint: mouse and stick need separate measurements, and stick aim probably needs help.
- I found no study comparing four-way, eight-way and free aim in a top-down game, and no published balance figures split by input device (three searches).

## 8. Limits

- Nothing was measured for SingleButton or free aim. Those parts come from geometry and reading the code.
- The hit tables assume still targets, no obstacles and exact circles.
- The split at the Goliath rests on one boss, one pair of heroes and five seeds. The idle bot also stands in danger, which a real player does not.
- The Sundered and the Mummer were left out of the split: one changes form when it dashes, the other has a random kit.
- The first useful check is step 0 plus a SingleButton run of the wave: it shows whether the default mode is as bad for tears as this note expects.
