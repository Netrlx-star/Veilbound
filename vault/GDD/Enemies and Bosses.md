---
title: Enemies and Bosses
tags:
  - gdd
  - bosses
---

# Enemies and Bosses

## Enemies
Chaser, Charger (telegraphs, then charges; from floor 3 on a second time after a miss), Fly, Shooter, Slime, Turret (stationary, fires),
Grave Guard (from floor 2, at most one a room: nothing pushes it, a marked blow, then a rest in which it takes 1.5 times the damage). They come in 18 planned groups
(`EncounterCatalog`) and walk around stones, so no stone is a safe place.
**Champions** are stronger variants with a coloured aura (e.g. Volatile bursts into bullets on
death). Enemies scale by floor and difficulty; statuses: Poison, Burn, Slow, Bleed, Freeze.

## Bosses
| Boss | Floor | Moves (current) |
|---|---|---|
| Veil Goliath | 1 | Crater Leap (landing circle follows, locks at takeoff; embers, then a shockwave after a 0.35 s warning; Exposed after); Ember Retch (aimed fan); Knuckle Sweep (parryable, close range); phase 2 at 55%: Cinder Rain, Twin Leap, Ember Retch+ with fragile embers |
| Shadow Weaver | 2 | Veil Step (fades, a ring marks where she returns, aimed fan); Silk Snare (webs, breakable); Spindle Spiral (a rune shows the direction); phase 2 at 66%: Egg Clutch (pop the sacs or they hatch), Loom Lattice (stand between the threads); phase 3 at 33%: stronger versions and Widow's Crown (spiral plus parryable gold needles) |
| Veil Sovereign | 3 | Blade Sweep (parryable cone); Blade Charge (warned lane, passes through; Exposed, longer at a wall); Veil Rings (drifting gap); phase 2 at 70%: double sweep, rings with fragile tears, Judgement Lances (circles under the hero, keep walking); phase 3 at 40%: Verdict Wall (feathers, stand in the lit lane), Triple Verdict (three charges, then long Exposed); last 10%: Last Rite (kneels in the middle, rings, takes +50%) |

Shared rules: a 2.4 s intro splash (no attacks, no damage), every attack warned on the floor,
~1 s death slow motion, bullets cleared on death, boss HP bar.

## Boss update (phases 0–7 done)
Fair, readable, seeded boss fights: minimum warning times, punish windows for both melee and
ranged heroes (**Veil Break** meter, **Exposed** windows, parries, fragile and parryable
bullets), phases that can't be skipped, new moves and code-driven animation for all three bosses.

> [!todo] Status
> Done: Phase 0 (fixes, seeding, warnings), Phase 1 (shared boss spine, Sovereign ported), Phase 2
> (rig toolkit), Phase 3 (Veil Goliath), Phase 4 (Shadow Weaver), Phase 5 (Veil Sovereign),
> Phase 6 (impact, warning sounds, comfort settings) and Phase 7 (bots, balance: fights last about 50, 70 and
> 110 s for a Wanderer without items). Optional next: Phase 8, a mini-boss. Roadmap: repo `reports/Veilbound boss update plan.md`.

Related: [[Bosses]] · [[Game Overview]]
