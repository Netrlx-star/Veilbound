---
title: Combat and Items
tags:
  - architecture
---

# Combat and Items

## Player (`scripts/player/`)
- `PlayerController` — movement, dash (i-frames), attacks by hero style (**Tears**, **Blade**,
  **Charge**), active item and Omen use, the trinket slot, health, Wards, hero rules (coin health, dual form…).
- `PlayerStats` + `StatBlock` — base values plus a stack of modifiers (flat, % add, % mult).
- `SwordSlashArc` — the blade's arc: hits enemies, parries bosses, deflects enemy bullets.
- `Projectile` + `ProjectileBehaviours` — pierce, bounce, split, homing, spectral, swell,
  gravebloom, boomerang.

## One hit pipeline (`CombatPipeline`)
Every player hit (tear, blade, Blade Echo, item proc) goes through `HitEnemy(HitContext)`, so
on-hit items and synergies work for melee and ranged heroes alike. A **proc guard** limits chains
to depth 2 so effects can't loop forever.

## Enemies (`scripts/enemies/`)
`BaseEnemy` (HP scaling, champions, contact damage, knockback, hit feedback, status effects via
`StatusEffectManager`: Poison, Burn, Slow, Bleed, Freeze). `EnemyProjectile` (enemy bullets; the
blade and Mirror of Rebuke deflect them with `Deflect()`, after which they hurt enemies). All
three bosses take bullets from `BossBulletPool` in normal / fragile / parryable kinds. A hit on an
enemy that can't be hurt right now does nothing, and its status effects pause.

## Items (`scripts/items/`)
- Catalogs: `ItemData` (51 relics), `ActiveItemData` (12 actives, charge kinds), `TrinketData`
  (6 trinkets + 5 Omens), `SynergyData` (15 pairs + 4 sets).
- `ItemPool` — rarity by floor, per-room pools, no repeats, filler after exhaustion; seeded.
- `ItemEffects` — the central listener that runs item behaviours on game events (familiars,
  auras, procs, shop prices…). `ItemPedestal` shows and swaps items.
- `ItemUnlocks` gates locked items through [[Persistence and Cloud|progression]].

Related: [[Items and Synergies]] · [[Bosses]] · repo `docs/balance.md`
