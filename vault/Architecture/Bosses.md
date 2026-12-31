---
title: Bosses (code)
tags:
  - architecture
  - bosses
---

# Bosses (code)

## Shared base (`BossBase`)
Boss HP scaling, health bar signal, outline/dissolve shader, aura light, ground shadow, ambient
particles, entrance, and the staged kill (`BossFinale`): the body comes apart, bursts and drops its reward, then the room opens. Bosses neither
act nor take damage during the 2.4 s intro splash. Each fight has seeded streams (`BossRng`).
Time scale is owned by `TimeScaleService` (hit-stop and slow motion can't cancel each other).

## The three bosses
| Boss | Script | Animation |
|---|---|---|
| Veil Goliath (floor 1) | `BossEnemy.cs` (spine) + `GoliathShockwave` | rig (`GoliathPuppet`): IK arms, spring fists, squash, jaw, furnace glow, afterimages |
| Shadow Weaver (floor 2) | `ShadowWeaverBoss.cs` (spine) + `WebZone`, `EggSac`, `LoomThread`, `SpinRune` | rig (`WeaverPuppet`): planted feet, IK knees, abdomen on a spring, eye and spinneret glow, silk threads |
| Veil Sovereign (floor 3) | `VeilSovereignBoss.cs` (spine) + `SovereignSweep`, `VerdictLanes`, `LightPillar` | rig (`SovereignPuppet`): IK arms, blades in 32 drawn directions, ribbons, crown shards, wing beat, eclipse palette, afterimages |

**Another face** (`BossForms.cs`, dungeon version 5): `BossEnemy` with form "quenched" (`StoneBlock`, `StoneSlab`), `ShadowWeaverBoss` with form "moulted" (`WeaverHusk`). Each is
an entry of its own in `BossCatalog`; `ScreenName` is what the player reads, `DisplayName` what records keep.

Attack warnings use `TelegraphDecal` (circle, line, ring, cone floor decals).

## Boss spine (`scripts/bosses/spine/`)
Boss update Phase 1 (done): moves are **data** (`BossDef` → `AttackDef` steps:
telegraph → damage → recovery) played by `AttackRunner`, picked by a seeded shuffle-bag
`AttackSelector`. `SpineBoss` adds phases with an HP lock, the **Veil Break** meter, Exposed
windows, parries and pooled bullets (`BossBulletPool`); `BossAudit` checks fairness rules at
startup (debug builds and tests). The Sovereign was ported first; the Goliath was rebuilt on
it in Phase 3 (5 moves, 2 phases, 330 base HP), the Weaver in Phase 4 (6 moves plus stronger
versions, 3 phases, 260 base HP), the Sovereign in Phase 5 (7 moves, 3 phases plus Last Rite, 480 base
HP). Exposed and Broken show as a ring under the boss (`BossStateRing`); the
HUD boss bar gets phase ticks and a Break meter (`BossBarOverlay`).

## Balance (Phase 7, done)
- `BossDef` holds `BaseHealth` and `GuardSeconds`. The **guard** weakens damage that comes in too fast
  (never below 40% of it) unless the boss is Exposed or Broken.
- Bots measure fight length: Wanderer, base kit, Normal, with the hero powers: 47 / 69 / 102 s. The Bladesmith is at about
  0.28-0.47 of that.
- All heroes, difficulties and floors 1-9, from before the hero powers: repo `docs/boss-measurements.md` (`-BossMatrix`). The guard's rate
  follows the floor but not the difficulty, so Hard and Nightmare lengthen blade fights (by about 20-60%).
- Numbers per boss and move: repo `docs/balance.md` (generated). Rules and reasons: `docs/design.md` section 8.

## Impact and sound
Boss update Phase 6 (done): freezes on parry, phase change and kill; a ring (`BossWave`) and one faint
screen pulse (`ScreenFlash`) on big moments; a warning sound per attack family (`TelegraphDef.Cue`,
required by `BossAudit`); a tick and a white edge when an aimed warning locks; a turning broken ring while a
phase change makes the boss untouchable. Comfort settings: see [[UI]].

## Things on the floor
`IBreakable` marks what a slash or explosion can break (webs, egg sacs); `Breakables.BreakNear` is the
hook for bombs and bursts. Flies from sacs are `BaseEnemy.IsSummon`: no drops, no champion, no kill
credit. Enemy bullets and warnings use `RoomLighting.Unlit`, so gold (parry) and violet (pop) keep
their colour next to a light.

## Rig toolkit (`scripts/bosses/rig/`)
Boss update Phase 2 (done): shared procedural animation helpers. Springs
(`SecondOrderDynamics`), two-bone IK (`TwoBoneIk`), a rope (`VerletChain`), planted feet in
alternating groups (`LegStepper`, `LegGait`), fading afterimages (`AfterimagePool`), pixel
snapping and the Root → Attack → HitReact → Parts layer stack (`PixelSnap`, `RigLayers`).
They drive looks only; attack timing stays in the attack data. `ShaderLook` gives drawn parts the body's
hit flash and dissolve. All three bosses use the toolkit.
Tests: `test_boss_rig`, `test_goliath_boss`, `test_weaver_boss`, `test_sovereign_boss`, `test_sovereign_fight`,
`test_boss_juice`, `test_boss_room` (door to reward), `test_boss_fights` (bots).

> [!info] Plan
> Full design and roadmap: repo `reports/Veilbound boss update plan.md`.

Related: [[Enemies and Bosses]] · [[Testing and Tools]]
