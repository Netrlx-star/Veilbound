---
title: Enemies and Bosses
tags:
  - gdd
  - bosses
---

# Enemies and Bosses

## Enemies
Chaser, Charger (telegraphs, then charges), Fly, Shooter, Slime, Turret (stationary, fires).
**Champions** are stronger variants with a coloured aura (e.g. Volatile bursts into bullets on
death). Enemies scale by floor and difficulty; statuses: Poison, Burn, Slow, Bleed, Freeze.

## Bosses
| Boss | Floor | Moves (current) |
|---|---|---|
| Veil Goliath | 1 | Crater Leap (landing circle follows, locks at takeoff; embers, then a shockwave after a 0.35 s warning; Exposed after); Ember Retch (aimed fan); Knuckle Sweep (parryable, close range); phase 2 at 55%: Cinder Rain, Twin Leap, Ember Retch+ with fragile embers |
| Shadow Weaver | 2 | Veil Step (fades, a ring marks where she returns, aimed fan); Silk Snare (webs, breakable); Spindle Spiral (a rune shows the direction); phase 2 at 66%: Egg Clutch (pop the sacs or they hatch), Loom Lattice (stand between the threads); phase 3 at 33%: stronger versions and Widow's Crown (spiral plus parryable gold needles) |
| Veil Sovereign | 3 | parryable blade sweep; charge down a warned lane; rings of tears with a drifting gap; phase 2 at 50% |

Shared rules: a 2.4 s intro splash (no attacks, no damage), every attack warned on the floor,
~1 s death slow motion, bullets cleared on death, boss HP bar.

## Boss update (in progress)
Fair, readable, seeded boss fights: minimum warning times, punish windows for both melee and
ranged heroes (**Veil Break** meter, **Exposed** windows, parries, fragile and parryable
bullets), phases that can't be skipped, new moves and code-driven animation for all three bosses.

> [!todo] Status
> Done: Phase 0 (fixes, seeding, warnings), Phase 1 (shared boss spine, Sovereign ported), Phase 2
> (rig toolkit), Phase 3 (Veil Goliath) and Phase 4 (Shadow Weaver). Next: Phase 5, the Veil
> Sovereign's redesign; until then its base HP (140) is below the other two (220 and 260). Roadmap: repo `reports/Veilbound boss update plan.md`.

Related: [[Bosses]] · [[Game Overview]]
