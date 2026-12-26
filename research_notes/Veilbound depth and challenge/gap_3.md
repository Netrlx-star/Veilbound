# Gap 3: weaker knockback and earned Rally, together, for the Wanderer

Measured on 26 December 2026 with a **copy** of the project outside the repo (scripts identical to `cd0377d`, plus switches for resistance per foe and for the Rally rule). About 1,190 whole bot runs on Normal and Hard. Nothing in the repo was changed except this file.

**Marks:** [F] read in the code or at the linked page. [M] measured or calculated by me. [G] my guess. [P] player opinion. **HH** = half a heart. "Unbeaten" = the run never reached 0 health.

**Short answer**
1. **Steady foes hardly touch the Wanderer.** Today a Chaser already walks through his tears. What costs him is one detail of the plan: a Charger that can't be stopped in its rush.
2. **Earned Rally is the part that hurts him.** It takes about 6 HH of healing a run from him, and 1 to 3 from the sword.
3. **Together, as written, the plan misses its own target.** Sword 5.2 > 8.1 HH a run (1.6 times, wanted: twice) and still 24 of 24 unbeaten. Wanderer 16.2 > 18.7 HH (+15%, just at the limit) and 33 > 29 of 36 unbeaten.
4. **A better version:** full resistance for the Chaser, 0.7 for the Slime, **none for the Charger**; Rally after 3 swings or 2 shots. The sword loses the same 8.2 HH, the Wanderer's rush losses stay where they are.
5. **Neither version makes a sword lose on Normal.** Build it as a base for the Grave Guard and Hard, not as the cure.

## 1. What do per-foe resistances do to the Wanderer and to the sword?

### Takeaway
Chaser and Slime resistance costs only the sword. Resistance in the Charger's rush costs only the Wanderer. A resistance under about 0.5 does nothing at all to a sword.

### Cited Findings
How it was measured: the earlier whole-run bench (`own_power_curve.md`, section 8), same seeds in every row, all relics, real health, hearts fetched, bot doesn't dodge in rooms. It reproduces the old values: Bladesmith 5.2 HH (then 5.3), Wanderer 16.2 (then 15.4 with 12 seeds) [M].

| Normal | Wanderer: runs unbeaten | HH lost | of it, rush | Bladesmith: unbeaten | HH lost | of it, Chaser |
|---|---|---|---|---|---|---|
| **Today** | 33 of 36 | 16.2 | 1.4 | 24 of 24 | 5.2 | 0.0 |
| Mild: Chaser and Charger 0.4, rush 1.0, Slime 0.2, champions +0.1 | 22 of 24 | 18.3 | **3.1** | 24 of 24 | 6.0 | 0.1 |
| **Plan A:** Chaser 0.7, Charger 0.6, rush 1.0, Slime 0.3, champions +0.2 | 33 of 36 | 17.0 | **2.7** | 24 of 24 | 7.1 | 1.3 |
| Only the Chaser, 0.7 | 22 of 24 | 15.0 | 1.2 | 24 of 24 | 6.4 | 1.1 |
| Only the Charger, 0.6, rush 1.0 | 22 of 24 | 16.2 | **2.9** | 24 of 24 | 5.5 | 0.0 |

All values [M]. Rows with 24 runs use seeds 1 to 24; on those seeds today's Wanderer loses about 14.4 HH, not 16.2. Compared seed by seed (95% range):
- Wanderer: plan A +0.7 (-1.6 to +3.0), only the Chaser +0.6 (-0.9 to +2.1), only the Charger +1.8 (-0.1 to +3.7), mild +3.9 (+1.1 to +6.7).
- Bladesmith: plan A +1.9 (+1.0 to +2.8), only the Chaser +1.3 (+0.6 to +2.0), only the Charger +0.4 (-0.5 to +1.3), mild +0.8 (0.0 to +1.6).

**Why, in pixels** [M from F: `BaseEnemy.ApplyKnockback`, friction 600, Chaser 60 px/s, sword push 280 every 0.30 s, tear push 150 every 0.36 s]:

| Resistance | Pushed back between two swings | Pushed back between two tears |
|---|---|---|
| 0 | 57 px | 19 px |
| 0.3 | 32 px | 9 px |
| 0.4 | 23 px | 7 px |
| 0.5 | 16 px | 5 px |
| 0.7 | 6 px | 2 px |
| *a Chaser walks meanwhile* | *18 px* | *22 px* |

### Inferences
- **The table explains the whole result.** Tears never held a Chaser, so taking the push away changes nothing for the Wanderer: he keeps his distance by walking (200 against 60 px/s). A sword holds a Chaser until the push falls under 18 px, which is at a resistance just under 0.5.
- **Corrects `check_fit.md`:** its advice "start at 0.3 to 0.5" gives a change the sword doesn't feel (Chaser losses 0.0 > 0.1). Its worry that ranged heroes lose their distance too isn't confirmed for Chasers.
- **Corrects `own_power_curve.md`, remedy A:** "+40% to +160% in rooms" came from lowering the push for every foe. Built per foe, room losses rise from 3.6 to 5.4 HH (+50%). Flies and Shooters, which stay light, were part of the bigger numbers.
- The rush: a tear that hits a rushing Charger slows it today. With 1.0 the rush always arrives. That doubles the Wanderer's rush losses in every row that has it, and gives the sword nothing clear (1.6 > 1.7).
- Other games tie the push to the foe as well. In Isaac it is divided by the foe's mass and doesn't depend on damage ([wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Hidden_Attributes)) [F, read through a summarising tool]. In Hades armoured foes can't be stunned or pushed until a visible yellow bar is gone ([wiki](https://hades.fandom.com/wiki/Unblockable)) [F, search summary only]. The lesson is to **show** which foe stands firm.

### Gaps
- Losses per cause rest on few events (about 1 to 3 a run). The rush result is trusted because it repeats in all rows with rush 1.0 and for three heroes; the difference between 15.0 and 16.2 in the total isn't.
- A resistance between 0.7 and 1.0 for the Chaser alone wasn't separated.

## 2. What does earned Rally do to the Wanderer?

### Takeaway
It lands on ranged heroes, because the sword lost little and got it all back anyway. Two shots instead of three soften it.

### Cited Findings
The rule as I built it: only the hero's own attacks count, each attack once however many foes it hits; echoes, shards and companions don't count; N such attacks give 1 HH; 2.5 s window, renewed by a win-back; a new hit starts the count again; a heart closes part of Rally.

| Normal | HH lost | won back | not won back | unbeaten | at 1 heart or less, or dead |
|---|---|---|---|---|---|
| Wanderer today | 16.2 | 13.9 (86%) | 2.3 | 33 of 36 | 6 of 36 |
| only Rally, 3 attacks | 17.3 | 8.2 (47%) | 9.1 | 29 of 36 | 13 of 36 |
| only Rally, 2 attacks | 17.5 | 11.3 (65%) | 6.2 | 19 of 24 | 7 of 24 |

[M] Over all Wanderer rows of this note:

| Rally rule | Unbeaten | At 1 heart or less, or dead |
|---|---|---|
| today's, with or without steady foes | 132 of 144 (92%) | 26 of 144 (18%) |
| 3 attacks | 103 of 120 (86%) | 37 of 120 (31%) |
| 2 shots | 94 of 108 (87%) | 25 of 108 (23%) |

- Left out of this count: the rows with half the hearts and the one with a renewed window. On seeds 1 to 24 alone, today's Wanderer loses 14.4 HH; compare every 24-run row with that.
- The rise in close calls from 18 to 31% is probably real; the fall in unbeaten runs (92 to 86%) may be luck. The rows share seeds, so the runs aren't fully independent.
- **Dead Cells already asks for about five hits:** a hit heals 12% of its damage, at most 20% of the health lost; the pool drains at 30% of the bar a second, and skills give nothing since version 1.9 ([wiki](https://deadcells.wiki.gg/wiki/Mechanics)) [F, read through a summarising tool]. The page says nothing about melee against ranged.
- Bloodborne gives a set amount per weapon and nothing for firearms; one page says 5 s ([wiki](https://bloodborne.wiki.fextralife.com/Rally)) [F, same limit].

### Inferences
- **Corrects `own_power_curve.md`, remedy B** ("alone nothing for a sword; it is what makes A count"): plausible for the sword (I didn't run it alone there), but it left out the bill for ranged heroes.
- "Earned" is common practice, so the idea stands. A split by weapon is common too, but Bloodborne's goes **against** guns. Ours must go the other way, because our ranged heroes are the weak ones and hit less often.
- Letting every hit renew the 2.5 s (3 attacks) returned 10.8 HH in 24 runs, about as much as 2 shots do. Two shots is easier to say in one sentence.

### Gaps
- **Pyre Acolyte: not measured**, the bot can't hold a charge. Two fireballs take at least 1.6 s of the 2.5 s. My guess: a charged hit should pay 1 HH by itself.
- `Bloodletter` wins Rally back on its own path (`ItemEffects.cs:83`) and skips any new rule. Bloodsworn's 4 s wasn't looked at apart.

## 3. Both together: does the plan hold?

### Takeaway
Plan A plus B is fair to the Wanderer only just, and too weak against the sword. Moving the resistance from the Charger to the Chaser and Slime is the better trade.

### Cited Findings
"Better version" = Chaser 1.0, Slime 0.7, all others 0, champions no extra; Rally after 3 swings or 2 shots. "Maximum" = Chaser, Charger and rush 1.0, Slime 0.7, Fly 0.5, 3 attacks. [M]

| Normal | Unbeaten | HH lost | won back | not won back |
|---|---|---|---|---|
| **Wanderer** today | 33 of 36 | 16.2 | 13.9 | 2.3 |
| plan A + B | 29 of 36 | 18.7 | 8.4 | 10.3 |
| plan A + 2 shots | 22 of 24 | 17.7 | 11.6 | 6.1 |
| **better version** | 30 of 36 | 18.2 | 11.0 | 7.2 |
| maximum | 24 of 24 | 16.6 | 8.7 | 7.9 |
| **Bladesmith** today | 24 of 24 | 5.2 | 5.8 | 0 |
| plan A + B | 24 of 24 | 8.1 | 4.6 | 3.5 |
| **better version** | 24 of 24 | 8.2 | 5.1 | 3.1 |
| maximum | 24 of 24 | **9.3** | 5.6 | 3.7 |

Seed by seed: plan A + B costs the Wanderer +2.4 (+0.8 to +4.0) and the Bladesmith +2.9 (+2.0 to +3.8). The better version costs +1.9 (0.0 to +3.8) and +3.0 (+1.9 to +4.1). Rush losses of the Wanderer: 1.4 today, 2.8 with plan A + B, **1.1** with the better version.

Other heroes, HH lost and unbeaten [M]:

| Hero | Today | Plan A + B | Better version |
|---|---|---|---|
| Stormcantor | 16.2, 20 of 24 | 19.2, 20 of 24 | 16.8, 19 of 24 |
| Sundered (tears only) | 18.2, 23 of 24 | 19.2, 21 of 24 | 19.4, 22 of 24 |
| Sword Mummer (12 runs) | 4.4, 12 of 12 | 5.7, 12 of 12 | 5.6, 12 of 12 |
| Vow-Keeper (Wards counted) | 6.7, 24 of 24 | 8.3, **22 of 24** | not run |

- **With half the hearts as well:** Wanderer 22 of 24 and 17.4 HH, Bladesmith 24 of 24 and 8.2 HH. No clear extra harm.
- **Hard, plan A + B:** Bladesmith 12.7 HH (8.6 on today's Hard, old bench), still 24 of 24. Wanderer 25.8 against 24.6, 20 of 24 in both.
- **A bot that sidesteps tears and rushes** (new, simple, no dash): the Wanderer is unbeaten in 24 of 24 in all five versions tried and loses 4 to 5 HH, today 4.8, better version 4.4. The Bladesmith goes from 2.1 to 3.7 (plan A + B, 12 runs) and 5.2 (better version).

### Inferences
- **The target in `check_fit.md`** ("sword at least twice today's HH, Wanderer at most 15% more") isn't reached by any version on Normal. Even the maximum gives 1.8 times. The guess "8 to 12 HH after A to D" lands at its lower end.
- **What does change for the sword:** today it ends each run with everything won back. Afterwards 3 to 4 of its 8 HH really have to come from hearts. That is a feelable cost, not a danger.
- **For somebody who dodges, the whole change is almost invisible with the Wanderer.** For a beginner who doesn't, runs get closer. That speaks for 2 shots.
- The step still pays: the Grave Guard and any later foe need a sword that can't simply push everything away.

### Gaps
- 24 of 24 means "at least about 88%". Differences of 2 or 3 unbeaten runs between rows are luck.
- The better version was chosen after seeing the other rows and tested on the same seeds. Test it once more on seeds 37 to 60.
- No person has felt it. Bots fire in four directions, which makes ranged heroes look worse than with a mouse.

## 4. What should be built?

### Takeaway
A small change without new seeds: two overrides, one Rally rule, one sign.

### Cited Findings
- `KnockbackResist` is a protected property that foes can override (`BaseEnemy.cs:708`), as the Turret does with 1.0 (`TurretEnemy.cs:53`) [F].
- Rally is paid out in `PlayerController.OnSuccessfulAttackHit`, called from `CombatPipeline.cs:118`, which knows the attack (`ctx.Attack`) [F]. All shots of one volley carry the same attack [F].
- `PlayerStats.Heal` doesn't touch Rally [F].

### Inferences
Proposal [G], effects from section 3 [M]:

| | Value |
|---|---|
| Chaser | 1.0 ("walks on"). 0.7 is the softer choice |
| Slime | 0.7 |
| Charger, also in its rush | **0**. A hit may slow a rush: a reward for aiming |
| Fly, Shooter | 0: pushing light foes away stays fun |
| Champions | no extra |
| Rally | one count per attack; 3 swings or 2 shots for half a heart; 2.5 s; a charged hit pays at once; a heart closes its part |
| Sign | a Chaser that is hit flashes but plants its feet, with a dull sound; the gold half heart on the HUD fills in 3 or 2 steps |

- **Sundered:** count each attack by its form, a swing as one third and a shot as one half.
- **Text:** "Hit back quickly to win lost health back!" stays true. Add the number to the pause page.
- **Tests:** a Chaser hit by a sword doesn't move; a volley counts once; a heart closes Rally; the third swing pays. Copy the whole-run bench into `tests/`.
- **Accept if**, on fresh seeds, the Bladesmith loses 7 to 10 HH and the Wanderer at most 20% more, with no hero unbeaten in fewer than 3 of 4 runs.
- Fights get harder but the deal stays the same. If scores from before and after shouldn't share a board, raise `ContentVersion` together with the next change that needs it.
- **Next lever for the sword, in this order:** Grave Guard, then stronger announced attacks on Hard. More knockback resistance has little left to give.

### Gaps
- Whether a full 1.0 feels like a bug ("my hit did nothing") can only be answered by playing. That is why the sign belongs to the first version.
- Fairness on foot was only calculated: every hero walks at 190 px/s or more, an ordinary Chaser at 60. Two Chasers and a Slime in a corner weren't tested.
- Material: `C:/Users/nsarh/AppData/Local/Temp/claude/s/725961786906/scratchpad/gap3/` (`whole.gd`, `run.sh`, `an.mjs`, `q*.txt`, logs, patched copy in `proj/`). The folder can vanish. One test program crashed on floor 3 of a run, cause not looked into; its 12 runs (dodging Bladesmith, plan A + B, seeds 13 to 24) are left out.
