# Hit weight, sound and impact: implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Every hit gets a weight that decides its pause, camera kick, pieces and sound; common events get feedback.

**Architecture:** `BaseEnemy.TakeHit(damage, HitInfo)` is the one door for damage and raises `HitLanded`. `HitWeights` holds
the table. `HitstopManager` owns the 200 ms rule, `CameraShaker` the kick, `VoicePool` the choice of voices, `HitEffects`
everything that is drawn.

**Tech stack:** Godot 4.7.2 .NET, C#, Compatibility renderer; tests in GDScript.

**Spec:** `docs/superpowers/specs/2026-12-22-hit-weight-design.md` (approved 2026-12-22, including the one line in `HUD.cs`)

## Global constraints

- Only `TimeScaleService` changes `Engine.TimeScale`. No `GD.Rand*` in anything a run depends on; effects have their own generator.
- Never gold, violet, red or pink in hero effects. Bright pieces lie under enemy bullets (z 10), gone within 0.3 s.
- `HUD.cs`: only the low-health line, staged on top of the committed file; the user's re-indent stays uncommitted.
- Never build while tests run. One test runner at a time. One commit per change, no Claude attribution.

## Review focus

1. A swing on a crowd where one foe dies in a later frame: one pause, lengthened, never two.
2. A boss warning during a bomb on eight foes: heard, at its level, and visible.
3. An enemy hit while it winds up, is frozen, or dies during its hold: ends at rest, death plays to the end.
4. Leaving the room or the run while pieces, holds or a duck are active: nothing remains, no error, buses back at 0 dB.
5. The volume sliders after many ducks: still the player's values, also after a save and a reload.

## Files

| File | Responsibility |
|---|---|
| `scripts/systems/HitWeight.cs` (new) | `HitWeight`, `HitInfo`, `HitWeights` (the table) |
| `scripts/systems/HitstopManager.cs`, `CameraShaker.cs` | pause rule, kick |
| `scripts/enemies/BaseEnemy.cs`, `StatusEffectManager.cs` | `TakeHit`, resting colour, ticks, hold |
| `scripts/ui/FloatingCombatText.cs` | `NumberKind`, reuse of numbers |
| `scripts/systems/VoicePool.cs`, `SoundMix.cs`, `SoundSynth.cs`, `HitSounds.cs` (new) | voices; buses and ducking; synthesis; recipes |
| `scripts/systems/HitEffects.cs`, `SparkLayer.cs` (new) | what is drawn, and when |
| `tests/game/test_hit_weight.gd`, `test_sound_voices.gd`, `test_hit_effects.gd` (new) | the checks of the spec |

## Task 1: weights and repairs

**Produces:** `enum HitWeight { Tick, Light, Medium, Heavy }`; `record struct HitInfo(HitWeight Weight, Vector2 Direction, HeroElement
Element, HitSource Source, bool ShowNumber, bool Killed)`; `float BaseEnemy.TakeHit(float, HitInfo)`; `HitstopManager.Hit(Node, float seconds)`
and `Hurt(Node)`; `CameraShaker.Kick(Vector2 direction, float units)`; `HitContext.Weight` (nullable, else derived);
`HeroAttack.BaseDamage`; `enum NumberKind { Normal, Heavy, Burn, Poison, Named }`; `HudSkin.IsLowHealth(int, int)`;
test doors `DebugTakeHit(float, int)`, `DebugLastWeight`, `HitstopManager` counts through `GameManager.DebugHitstop()`.

- [x] Write `test_hit_weight.gd`: a burning foe never slows time; colour survives ten hits; each hero's plain attack and power
  have the table's weight, also with a damage relic; five foes one pause; 35 ms, 55 ms with a blade kill, 60 ms heavy; heavy
  100 ms after medium adds about 25 ms; a plain shot and a boss hit don't pause; low health for every hero; numbers on or off
  leave Godot's generator alone. See it fail.
- [x] Implement, move all six direct callers to `TakeHit`, change the three old checks named in the spec, see all pass.
- [x] Commit: weights and pause/kick; ticks and colour; numbers; low health (with the one `HUD.cs` line).

## Task 2: sound

**Produces:** `VoicePool(int voices, int reserved)` with `int Take(int priority)`, `Release(int)`, `Playing(int)`; `SoundInfo`
per `SfxType` (priority, bus, level); `AudioManager.PlayHit(HitWeight, HitMaterial, bool killed)`; new `SfxType` values for every
silent or shared event of the spec; `BaseEnemy.Material`.

- [x] Write `test_sound_voices.gd` against `SoundLab`: 50 hits never stop a cue; only a cue stops a cue; a less important sound
  is dropped; eight hits in one frame are at most 4 voices; no variant twice in a row; all recordings differ; the duck lowers
  hits, not cues, and returns to 0 dB; volume sliders unchanged; 1000 sounds leave Godot's generator alone; every silent
  event is heard. See it fail.
- [x] Implement; measure start-up before and after (at most 300 ms more). See all pass, with the limits of `test_hero_elements`.
- [x] Commit: voices and mix; hit layers; silent events.

## Task 3: hits, kills, impacts

**Produces:** events `HitLanded(BaseEnemy, HitInfo, float damage, bool killed)`, `ShotEnded(Vector2, Vector2, HeroElement, bool wall)`,
`BombExploded(Vector2, float radius)`, `ObstacleDestroyed(RoomObstacle)`; `SparkLayer.Add(...)`, `Count`; `HitEffects.Instance`.

- [x] Write `test_hit_effects.gd`: every table row makes its pieces; at most 200; all bright gone in 0.3 s; nothing after a
  room change; gold cue uncovered; the Charger's shudder survives; a held foe that dies ends its death; bomb 110 against body
  edges; drops where it died; Low graphics halves pieces and leaves no remains. See it fail.
- [x] Implement; see all pass. Take pictures before and after, look at each.
- [x] Commit: events and spark layer; victim hold; kills; bomb, walls, obstacles.

## Task 4: review and whole run

- [x] One independent review of the whole difference; fix what is real, each with a test.
- [x] Full run with `-Heavy -Cloud`; boss medians within 5%; wave of eight before and after (game time within 5%, real time and
  damage reported); frame time in a full room at most 1 ms more.
- [x] Vault, `docs/test-results.md`, push, new Windows build. Then the user's play session.
