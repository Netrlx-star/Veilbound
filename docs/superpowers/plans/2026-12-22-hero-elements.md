# Hero Elements Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every hero gets a unique element: colour, attack effects, sounds and one power.

**Architecture:** One `HeroElement` entry per element in a C# catalog; a `CharacterDef` names its element. Every hero attack
creates one `HeroAttack` tag that its slash or tears carry into `HitContext`, so powers count only real attacks. Powers live in
`HeroPowers`, drawing in `ElementArt`, sounds in a new part of `AudioManager`.

**Tech Stack:** Godot 4.7.2 .NET, C#; GDScript for tests.

**Spec:** `docs/superpowers/specs/2026-12-22-hero-elements-design.md`

**Execution:** in this session, task by task (the user said to go ahead), then a fresh review of the whole change.

## Global Constraints

- Median boss times stay within 15% of the "before" run (base kit, Normal, dodge bot, 15 seeds); the Stormcantor may get faster.
- Power damage: `HitSource.Proc`, `ProcCoefficient = 0`. No `GD.Rand*` in powers. Effects use their own generator.
- Hero effects never use gold, violet, red or pink; only fire uses orange, never as a round dot. Drawn unlit, `ZIndex` at most 9; enemy bullets at 10.
- Reach, speed, timing and hit area of normal attacks do not change.
- Attack sounds: at most 0.12 s, no louder than today's shot, no rising pitch, no clear tone above 1 kHz.
- Never touch `scripts/ui/HUD.cs`. No build while tests or measurements run.
- Another element must need only: one catalog entry, one shape in `ElementArt`, two sounds, and (if new) one power case.

## Review Focus

1. A tear fired before a dash lands after the Sundered changed form: the form that fired it decides (test in Task 1).
2. A returning or multi-shot attack hits the same foe twice: it counts once (Task 1).
3. A foe dies while a wisp or coin flies at it: it finds another foe or fades, no error (Task 1).
4. A status relic is held: every power still works (Task 1).
5. The run is left or the floor changes with effects in the air: no error in the log (smoke tour, Task 6).

---

### Task 1: Elements and powers

**Files:** Create `scripts/systems/HeroElement.cs`, `scripts/player/HeroPowers.cs`, `tests/game/test_hero_elements.gd`. Modify `CharacterDef.cs`,
`CombatPipeline.cs`, `Projectile.cs`, `ProjectileBehaviours.cs`, `SwordSlashArc.cs`, `PlayerController.cs`, `ItemEffects.cs`, `StatusEffectManager.cs`, `ContentValidator.cs`, `tests/run_tests.ps1`.

**Interfaces, produced:**
- `enum HeroPower { BrightStar, Rupture, Burn, Icebreak, Wisp, Grounding, Toll, Reckoning }`
- `enum ElementShape { Star, Steel, Flame, Frost, Foxfire, Bolt, Coin, Spirit, Shadow }`
- `sealed class HeroElement { string Id, Name; Color Color, Core; ElementShape Shape; HeroPower Power; string PowerName, PowerText; SfxType AttackSfx, DashSfx; }`, `ElementCatalog.All`, `ElementCatalog.Get(string id)`
- `CharacterDef.ElementId`, `BodyElementId`, `HeroElement Element` (the body's while a dual-form hero holds the blade); `TitleColor` becomes the element's colour
- `sealed class HeroAttack { HeroElement Element; bool Star; bool Counted; bool FirstHitOn(BaseEnemy) }`; `HitContext.Attack`, `HitContext.Label`; `Projectile.Attack`; `SwordSlashArc.Attack`
- `sealed class HeroPowers` owned by `PlayerController.Powers`: `HeroAttack Begin(HeroElement)`, `void OnHit(BaseEnemy, HitContext)`, `bool Ready`; constants `StarEvery=4, StarDamage=1.4f, IceHits=4, IceDamage=13, ChillRadius=60, ChillTime=1, WispEvery=3, WispBlade=12, WispShare=0.4f, GroundShare=0.25f, TollEvery=5, TollCoins=3, TollDamage=6, MarkMax=3, MarkDamage=10, CountTime=4`
- `partial class HuntingSpark : Node2D` (wisp and coin): flies at its target, deals its damage on arrival, retargets if the foe dies
- `StatusEffectManager.AddPowerCount(HeroElement, int max) -> int`, `ClearPowerCount()`, `PowerCount`, `ApplyChill(float)`, `HasRelicSlow`

- [ ] Write the test: per hero, the power fires on exactly the right attack for exactly the right damage (foes with 1,000 health, weak base damage); Blade Echo, shards and pup shots do not count; a returning shot counts once; the count fades after 4 s; every power works with Frost Needle held; Winter's Hymn does not react to the chill; a boss is not chilled; a soul tear landing in body form only marks; a wisp whose target is freed ends cleanly.
- [ ] Run it: fails (no such members).
- [ ] Implement. `CombatPipeline` calls `Powers.OnHit` last, only when `ctx.Attack != null` and the hit landed. The Bladesmith's arc always adds Bleed; other blades never do.
- [ ] Run `hero_elements`, `combat_pipeline`, `projectile_rules`, `heroes_wave1`, `content_wave2`: pass. Commit.

### Task 2: Attack effects and dash trails

**Files:** Create `scripts/player/ElementArt.cs`. Modify `Projectile.cs`, `ProjectileArt.cs`, `SwordSlashArc.cs`, `PlayerController.cs` (afterimage, dash tint, ready glow), `BaseEnemy.cs` (hit sparks), `EnemyProjectile.cs` (`ZIndex = 10`).

**Interfaces, produced:** `ElementArt.DrawShot(CanvasItem, HeroElement, float time, bool star, float size, Color trail)`, `ElementArt.DrawSlash(CanvasItem, HeroElement, float start, float sweep, float radius, float progress, Color glow)`, `ElementArt.DrawCrescent(...)` for the Blade Echo, `partial class ElementBurst : Node2D` (hit and dash puffs, at most 0.3 s), `partial class PowerGlow : Node2D`; `BaseEnemy.HitElement`.

- [ ] Add to the test: no element colour lies in a reserved hue; enemy bullets draw above every hero effect; normal attacks keep their hit area; Low graphics halves burst pieces.
- [ ] Implement; photograph every hero in a crypt and a boss room, in colour and greyscale; look at them and fix what cannot be told apart.
- [ ] Run the Task 1 suites again. Commit.

### Task 3: Sounds

**Files:** Create `scripts/systems/HeroSounds.cs` (partial `AudioManager`). Modify `AudioManager.cs` (enum, partial calls), `PlayerController.cs`.

**Interfaces, produced:** `SfxType` gains `<Element>Attack` and `<Element>Dash` for the nine elements; `AudioManager.DebugSoundStats(string) -> { length, loudness, pitch, tone }`.

- [ ] Add to the test: limits from Global Constraints; no hero sound is close in length, loudness and pitch to another hero's or a protected sound; each hero's attack and dash play their own sound.
- [ ] Implement with band-limited noise and falling tones; run the test and `boss_juice`. Commit.

### Task 4: Menus, colours, sheets

**Files:** `scenes/ui/MainMenu.tscn` (`StatPowerLabel`), `MainMenu.cs`, `PauseMenu.cs`, `assets/art_manifest.json` (outline colours), `BalanceSheet.cs`.

- [ ] Add to the test: every hero's Power line appears in the menu, `???` while locked.
- [ ] Implement; photograph the menu with the longest text. The pause menu shows Bleed only for the Bladesmith. Commit.

### Task 5: Balance

- [ ] Run the 15-seed measurement again, compare medians with "before", Mummer split by weapon; tune the constants until the 15% rule holds. Measure item builds and report them.
- [ ] Put the final numbers in the spec. Commit.

### Task 6: Review and finish

- [ ] Fresh review of the whole diff against the spec; fix what is real.
- [ ] Full run `-Heavy -Cloud`: all suites pass. Update `docs/design.md`, `docs/balance.md` (generated), `vault/GDD/Heroes.md`, `vault/HANDOFF.md`.
- [ ] Commit by file name, push, export, start-check the build.
