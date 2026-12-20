# Veilbound boss inventory and gap analysis (read-only code research)

Source convention: every citation is a repository file and line, relative to the repo root
`C:\Users\nsarh\source\repos\CrashOut\Netrlx-star\Veilbound` (state at commit 0cadfce plus an uncommitted
`scripts/ui/HUD.cs` change; `git diff --stat` shows that change as 1188 insertions and 1188 deletions, which suggests a
line-ending rewrite, so HUD line numbers come from the working tree). "Inferred" marks conclusions drawn from reading
the code, not from running the game. Nothing was built or run.

## 1. Boss behaviour inventory (BossBase, Veil Goliath, Shadow Weaver, Veil Sovereign, helpers)

### Takeaway
There are three code-driven bosses on one shared base. The Goliath is the simplest: 2 attacks, no HP phase, and its spit
has no telegraph. The Weaver has 3 attacks plus a 50% shriek phase. The Sovereign has 3 attacks, a 50% ascend phase and
the game's only punish window, a melee-only parry stagger. Each one is a hand-written state machine with
timers. They share no attack or telegraph helpers.

### Cited Findings

**BossBase (shared)**: `scripts/bosses/BossBase.cs`
- Derives from `Enemies.BaseEnemy`. Signal `BossHealthUpdated(current,max)` — `BossBase.cs:9-11`.
- Virtual hooks: `DisplayName` (14), `GetIntroSubtitle(attackTier)` (17), `DeathColor` (20, default (1,0.45,0.35)), `AuraColor` (23, defaults to DeathColor), `OutlineColor` (26, AuraColor darkened 0.15), `CreateAmbientFx()` (32), `PlayEntrance()` (98) — `BossBase.cs:14-32,98`.
- `DressBoss()` runs from `_Ready`. When the boss has no animated art it puts `res://shaders/actor_sprite.gdshader` on the Sprite with outline and dissolve-edge colours and uses Nearest filtering. It also adds a flattened ground shadow (alpha 0.42), a `PointLight2D` aura (radius 210, energy 0.85, `RoomLighting.CreateLight`) and the ambient particles, which are wrapped in `GraphicsQuality.Optional` so Low graphics hides them. Then it calls `PlayEntrance()` — `BossBase.cs:47-91`.
- Default entrance (used by the Goliath): Sprite.Offset starts at (0,-260) and tweens to 0 over 0.45 s (Quad In). Then camera shake 0.45 and a 28-particle landing-dust ring — `BossBase.cs:98-138`.
- `MakeMotes()` builds the shared ambient emitter: 18 particles by default, lifetime 2.2, LocalCoords false — `BossBase.cs:141-161`.
- `EmitBossHealth()` emits the signal. Every boss calls it every physics frame — `BossBase.cs:163-166`; `BossEnemy.cs:91`; `ShadowWeaverBoss.cs:148`; `VeilSovereignBoss.cs:136`.
- `Die()` frees every node in the `enemy_projectiles` group ("fairness"), spawns a 70-particle burst in DeathColor (velocity 120-320, lifetime 1.0), stops the ambient FX, tweens aura energy to 0 over 0.9 s, shakes the camera 0.75, sets `Engine.TimeScale = 0.35` and restores 1.0 after 0.7 s real time. Then `base.Die()` — `BossBase.cs:168-211`.

**Veil Goliath**: `scripts/bosses/BossEnemy.cs` (Monstro-inspired, floor 1 / 4 / 7 ...)
- Name "VEIL GOLIATH", aura (1.0,0.38,0.22), ember motes (20 particles, gravity -28, radius 30) — `BossEnemy.cs:12-20`.
- States: `Idle, PreparingLeap, InAir, Landing, SpewingTears`. Initial idle timer 1.5 s — `BossEnemy.cs:28-31`.
- Base stats: MaxHealth 80, MoveSpeed 40, ContactDamage 2. Loads `EnemyProjectile.tscn` — `BossEnemy.cs:43-51`.
- Tier scaling: attack tier from `GetBossAttackTier`, projectile speed multiplier, projectile damage = ScaleIntegerDamage(1). Leap arc speed 1.0 / 1.12 / 1.25 and rest multiplier 1.0 / 0.88 / 0.78 for tiers 0 / 1 / 2 — `BossEnemy.cs:53-60`.
- Idle: walks straight at the player at MoveSpeed and flips the sprite. When the timer expires it rolls `GD.Randf() < 0.6` for a leap, otherwise a spit — `BossEnemy.cs:94-120` (roll at line 111).
- Leap windup: 0.7 s x rest multiplier, Velocity zero, squash tween to scale (1.3,0.7) over 0.6 s x rest multiplier — `BossEnemy.cs:122-134`.
- Takeoff: the target is locked to the player's position at takeoff. Air time 1/arc speed. Sprite scale set to 1.2 — `BossEnemy.cs:136-151`.
- In air: GlobalPosition lerps from start to target. Height is simulated with `Sprite.Position.y = -sin(t*pi)*80` — `BossEnemy.cs:153-173`.
- Landing: sprite squash (1.4,0.6) back to 1 over 0.3 s. Radial burst of 8 + 2*tier tears (8 / 10 / 12) at speed 180. Tier 2 adds an aftershock: after 0.22 s, 8 tears at speed 165 offset by tau/16. Then idle for 1.5 s x rest multiplier — `BossEnemy.cs:175-201`. (Note: Landing state lasts 0.4 s x rest multiplier per line 171, but `HandleLanding` resolves on its first frame.)
- Spit ("SpewingTears"): Velocity zero, then an aimed fan fires immediately: half-fan 2 (5 tears) at tier 0, 3 (7 tears) at tier 1+, 16 degree step. Tier 2 adds a second fan after 0.32 s (5 tears, 13 degree step). The state is reset to Idle with a 2.0 s x rest multiplier cooldown in the same call. `HandleSpewing` is empty — `BossEnemy.cs:203-224,241-244`.
- Fan tear speed `200 + GD.RandRange(-20,20)` — `BossEnemy.cs:237`. Every tear's speed is multiplied by `_projectileSpeedMult` and its damage is `_projectileDamage` — `BossEnemy.cs:256-267`.
- No HP-threshold phase logic exists in the file. Escalation comes only from the floor/difficulty tier — `BossEnemy.cs` (whole file).

**Shadow Weaver**: `scripts/bosses/ShadowWeaverBoss.cs` (floor 2 / 5 / 8 ...)
- Name "THE SHADOW WEAVER", DeathColor and aura (0.70,0.40,1.0), astral motes (16 particles, tangential accel 18-30) — `ShadowWeaverBoss.cs:15-27`.
- States: `Idle, Vanishing, Appearing, Spiral, CastingWeb, Shrieking`. Room bounds X 150..1130, Y 140..580 (Room is 1280x720, `Room.cs:33-34`). MaxActiveWebs 4. Initial timer 1.6 — `ShadowWeaverBoss.cs:35-46`.
- Base stats: MaxHealth 110, MoveSpeed 70, ContactDamage 1. Loads `FlyEnemy.tscn` for summons. Attaches the puppet — `ShadowWeaverBoss.cs:69-80`.
- Cadence 1.0 / 0.88 / 0.78 by tier. Phase 2 multiplies rest by a further 0.8 — `ShadowWeaverBoss.cs:120-126,184-188`.
- Idle: orbits about 240 px from the player (offset rotated 0.35 rad) and faces the player. Attack pick uses `GD.Randf()`. A web is forced when 2 or more attacks have passed since the last web or roll >= 0.67, unless 4 webs are already active. Otherwise roll < 0.34 teleports (never twice in a row), else spiral — `ShadowWeaverBoss.cs:155-182`.
- Teleport: vanish 0.45 s. The destination is chosen from 8 `GD.RandRange` samples that are at least 190 px from the player, scored on distance. A void particle ring (22 particles, 0.45 s, radius 26-34) appears at the destination. **Collision is disabled** during vanish. Sprite tweens to (0.25,1.6) and alpha 0 over 0.4 s — `ShadowWeaverBoss.cs:194-212,243-265,272-301`.
- Appear: 0.3 s with a Crouch pose. Collision comes back on, then an aimed fan of 5 (7 in phase 2) at 14 degree step and speed 210. Rest 1.3 — `ShadowWeaverBoss.cs:214-241`.
- Spiral: duration 1.6 s (2.0 s in phase 2). 0.25 s windup before the first shot, Rear pose. The start angle and spin direction are random (`GD.RandRange`, `GD.Randf`). Each shot is 2 arms (3 in phase 2) at speed 165. The angle steps 15 degrees (17 at tier 1+). Shot interval 0.09 s (0.075 at tier 2). Rest 1.2 — `ShadowWeaverBoss.cs:307-345`.
- Web cast: 0.45 s windup with a Rear pose and stretch tween. Then one web at the player plus extra webs: 1 (2 in phase 2), +1 at tier 2, placed at a random angle and 110-190 px out (`GD.RandRange`). Rest 1.0 — `ShadowWeaverBoss.cs:351-393`.
- Web spawn: hard cap of 6 nodes in the `boss_webs` group (MaxActiveWebs + 2). Positions are clamped to the room bounds +-40/30. Radius 68 (78 in phase 2). SlowFactor 0.45 (0.40 at tier 2) — `ShadowWeaverBoss.cs:395-408`.
- Phase 2 shriek: triggers when HP <= 50% **and** the state is Idle. Lasts 0.8 s with a Rear pose, shake 0.35, BossIntro SFX, HUD banner "THE WEAVER ENRAGES", SelfModulate tint (1,0.7,1), scale pulse. Summons 2 Flies (which inherit SpawnFloor/SpawnDifficulty) and fires a 12-tear ring at speed 150 instantly. Rest 0.8 — `ShadowWeaverBoss.cs:133-136,414-468`.
- Tears are recoloured with a violet 7 px circle texture — `ShadowWeaverBoss.cs:42,78,486-500`.
- Die: dissolves all webs and fades and frees the summoned flies — `ShadowWeaverBoss.cs:506-523`.

**WebZone**: `scripts/bosses/WebZone.cs`
- Defaults: Radius 70, SlowFactor 0.45, TelegraphTime 0.55, ActiveTime 5.5, FadeOut 0.6 — `WebZone.cs:12-17`.
- While active it calls `player.ApplySlow(SlowFactor, 0.12)` every physics frame when the player is within Radius. The class comment says the dodge dash ignores the slow — `WebZone.cs:5-9,36-44`.
- Drawn by code every frame: a pulsing ring telegraph that grows from 0.35x to full, 8 spokes, 3 polygonal rings. The spin is cosmetic `GD.RandRange` — `WebZone.cs:28,62-111`.

**Veil Sovereign**: `scripts/bosses/VeilSovereignBoss.cs` (floor 3 / 6 / 9 ...)
- Name "THE VEIL SOVEREIGN", DeathColor and aura (1.0,0.85,0.35), golden falling motes (18 particles, lifetime 2.6) — `VeilSovereignBoss.cs:15-28`.
- States: `Idle, SweepWindup, ChargeWindup, Charging, Rings, Staggered, Ascending`. Constants: SweepRadius 175, SweepHalfAngle 1.31 rad (~75 degrees), ChargeSpeed 580, ParryStaggerTime 1.7. Initial timer 1.8 — `VeilSovereignBoss.cs:34-45`.
- Base stats: MaxHealth 140, MoveSpeed 55, ContactDamage 2. Sweep damage = ScaleIntegerDamage(2). Cadence 1.0 / 0.9 / 0.8. Phase 2 rest x0.8 — `VeilSovereignBoss.cs:74-84,106-113,186-191`.
- Idle: closes in until 130 px away. Attack pick with `GD.Randf()`. Close (< 215 px) gives sweep 45% / charge 25% / rings 30%. Far gives charge 55% / rings 45%. Charge and rings never repeat back-to-back (a repeat becomes a sweep if close, otherwise the other attack) — `VeilSovereignBoss.cs:145-184`.
- Blade Sweep: windup 0.75 s (0.62 in phase 2) with a Spread pose. A `SovereignSweep` cone is aimed at the player, and the sprite tilts +-0.35 rad over 80% of the windup. On strike: shake 0.30, Slash SFX, hit check of distance <= 175+12 and angle <= 1.31 rad. Damage `_sweepDamage`, and dash i-frames still protect. Phase 2 does 2 sweeps, the follow-up with a 0.5 s windup. Rest 1.3 — `VeilSovereignBoss.cs:197-264`.
- **Parry**: `OnMeleeHit` works only while in SweepWindup. It cancels the cone and the remaining sweeps, enters Staggered for 1.7 s, applies knockback 260, shake 0.4, Parry SFX, "PARRIED!" floating text, a blue tint and a rotation wobble. After the stagger it rests 0.6 s — `VeilSovereignBoss.cs:266-300`.
- Blade Charge: windup 0.6 s with a Folded pose. A red `Line2D` telegraph 520 px long and 30 px wide flickers alpha 0.18+-0.14. Then the boss charges at 580 px/s for up to 0.85 s (about 493 px) or until it hits a StaticBody2D wall, which adds shake 0.35. At the end it fires an impact ring of 8 (10 in phase 2) tears at speed 170 with a random offset and no gap. Rest 1.2. The charge deals no damage of its own; only BaseEnemy contact damage applies — `VeilSovereignBoss.cs:306-374`.
- Orbital Rings: 2 rings (3 in phase 2). First ring after 0.35 s, then one every 0.6 s. 20 tears per ring (24 at tier 2) with a 3-tear gap. The first gap faces the player, then shifts +-4 indices at random (`GD.Randf`). Speed 150. Rest 1.2 — `VeilSovereignBoss.cs:380-423`.
- Phase 2 ascend: triggers when HP <= 50% and the state is Idle. Lasts 0.9 s with a Spread pose, shake 0.4, BossIntro SFX, banner "THE SOVEREIGN ASCENDS" and a gold tint. Then one ring with a 4-tear gap at a random index and speed 140. Rest 0.7 — `VeilSovereignBoss.cs:120-123,429-458`.
- Die: cancels the sweep FX and frees the charge line — `VeilSovereignBoss.cs:480-487`.

**SovereignSweep**: `scripts/bosses/SovereignSweep.cs`
- Visual only ("the boss does the hit check"). Warning cone with a pulsing fill (red, alpha 0.14+0.06 pulse), an outline, and an inner fill that grows with age/WindupTime. Strike flash: gold arc band for 0.25 s. `Cancel()` frees it — `SovereignSweep.cs:5-14,19,27-38,55-100`.

**Movement summary**: Goliath walks straight at the player (`BossEnemy.cs:96-105`). Weaver orbits at 240 px (`ShadowWeaverBoss.cs:157-167`). Sovereign approaches to 130 px (`VeilSovereignBoss.cs:147-154`).

### Inferences
- Attack count: Goliath 2 patterns (leap-slam with radial burst, aimed fan), each with a tier-2 add-on. Weaver 3 (teleport plus fan, spiral, webs) plus the phase-2 shriek ring. Sovereign 3 (sweep, charge, rings) plus the phase-2 ascend ring.
- Approximate spiral volume (inferred from the timers, before frame quantisation): phase 1 tier 0 is about (1.6-0.25)/0.09 ≈ 15 volleys x 2 ≈ 30 tears. Phase 2 tier 2 is about (2.0-0.25)/0.075 ≈ 23 volleys x 3 ≈ 70 tears.
- The Goliath `SpewingTears` state is dead code: the state is entered and left in the same call, so the "0.8 s" timer at line 206 is overwritten.
- Phase transitions wait for the Idle state, so they can be delayed by up to one attack plus its rest. Both phase-2 boosts are static multipliers. Neither boss gets a new attack in phase 2 (only more arms, rings, sweeps or webs).

### Gaps
- Exact frame-quantised spiral tear counts and peak simultaneous projectile counts need a runtime measurement. Not done (read-only constraint).

## 2. HP and damage scaling, and randomness/determinism

### Takeaway
Boss HP uses its own linear-plus-milestone curve multiplied by the difficulty's HP multiplier. Attack complexity comes from a
3-step "boss attack tier". All boss randomness uses Godot's global RNG (`GD.Randf`/`GD.RandRange`), never a `RunRng`
stream. The global RNG is reseeded once per floor, then consumed by many frame-dependent systems, so boss patterns
are not reproducible in seeded or Daily Rite runs (inferred).

### Cited Findings
- Bosses skip Champion rolls (`!(this is Bosses.BossBase)`) — `scripts/enemies/BaseEnemy.cs:91-92`.
- `ApplyFloorScaling`: bosses use `GetBossHpMultiplier`, other enemies use `GetEnemyHpMultiplier`. MoveSpeed x `GetEnemySpeedMultiplier`. ContactDamage = ScaleIntegerDamage. Then `OnDifficultyScaled` — `BaseEnemy.cs:234-250`.
- `GetBossHpMultiplier = (1 + (f-1)*0.22) * (1 + milestoneTier*0.10) * profile.HpMult` — `scripts/systems/DifficultyScaler.cs:146-153`.
- Milestone floors 3, 5, 8, 11, 14, then every 3rd floor past 14 — `DifficultyScaler.cs:36,104-119`.
- HpMult: Normal 1.00, Hard 1.35, Nightmare 1.75. DamageMult 1.00 / 1.25 / 1.50. SpeedMult 1.00 / 1.15 / 1.30. ProjectileSpeedMult 1.00 / 1.08 / 1.20 — `DifficultyScaler.cs:40-87`.
- Damage multiplier `1 + (f-1)*0.075` x DamageMult. ScaleIntegerDamage rounds away from zero with a minimum of 1 — `DifficultyScaler.cs:170-182`.
- Projectile speed `min(1.45, 1 + (f-1)*0.03)` x ProjectileSpeedMult — `DifficultyScaler.cs:184-190`.
- `GetBossAttackTier`: tier 1 if f >= 3 or mode >= Hard. Tier 2 if f >= 5 or (Nightmare and f >= 3) — `DifficultyScaler.cs:323-330`.
- `RunRng`: named, FNV-1a-seeded streams, saved with the run — `scripts/systems/RunRng.cs:6-58`. Streams in use: "items", "drops", "floors", "mummer_kit". No boss stream exists — `scripts/items/ItemPedestal.cs:92`; `scripts/player/PlayerController.cs:968`; `scripts/systems/RoomManager.cs:130,653,707,776,945,1026`.
- Each new floor calls `GD.Seed(RunRng.Stream("floors").Randi())` before generation — `RoomManager.cs:129-131`.
- Boss global-RNG calls: `BossEnemy.cs:111,237`. `ShadowWeaverBoss.cs:175,254,315,316,386,387`. `VeilSovereignBoss.cs:164,404,414,455`. `WebZone.cs:28` (cosmetic).
- Other global-RNG users that run during play: `Room.cs` (13 calls), `ItemEffects.cs` (7), `FlyEnemy.cs` (7), `BaseEnemy.cs` (5: champion rolls, drop roll at 574), `CameraShaker.cs` (3), `FloatingCombatText.cs` (3), `AudioManager.cs` (2) — grep counts across `scripts/`.
- Daily Rite: one seed per UTC day (FNV-1a of "veilbound-daily-"+date), same hero, Normal difficulty, own leaderboard — `scripts/systems/DailyRite.cs:6-23`.

Computed HP (base x boss multiplier, from the formulas above):

| Floor / boss | Normal | Hard (x1.35) | Nightmare (x1.75) | Attack tier N/H/NM |
|---|---|---|---|---|
| F1 Goliath (80) | 80 | 108 | 140 | 0 / 1 / 1 |
| F2 Weaver (110) | 134.2 | 181.2 | 234.9 | 0 / 1 / 1 |
| F3 Sovereign (140) | 221.8 (x1.584) | 299.4 | 388.1 | 1 / 1 / 2 |
| F4 Goliath | 146.1 (x1.826) | 197.2 | 255.6 | 1 / 1 / 2 |
| F5 Weaver | 248.2 (x2.256) | 335.0 | 434.3 | 2 / 2 / 2 |
| F6 Sovereign | 352.8 (x2.52) | 476.3 | 617.4 | 2 / 2 / 2 |

- Example damage: projectile damage ScaleIntegerDamage(1) = 1 on F1 to F3 Normal and 2 on F1 Nightmare (1.5 rounds to 2). Sovereign sweep ScaleIntegerDamage(2) = 2 on F3 Normal and 3 on F3 Nightmare (3.45). Computed from `DifficultyScaler.cs:170-182`.
- Hero base DPS for comparison: Wanderer 11.1, Bladesmith 21.7 — `docs/balance.md:10-11`.

### Inferences
- Pure base-DPS time-to-kill (no items, 100% uptime): Goliath F1 Normal about 7 s for the Wanderer and 3.7 s for the Bladesmith. Sovereign F3 Normal about 20 s and 10 s. The F1 boss is very short. The 4-minute "Swift Rite" is a whole-floor timer (`ProgressionManager.cs:485`), not a fight timer.
- Because CameraShaker, FloatingCombatText, AudioManager, drops and champion rolls draw from the same global RNG at frame-dependent moments, two runs with the same seed reach the boss with different RNG states. Boss attack order, teleport spots, web offsets and ring gaps are therefore not deterministic for Daily Rite or shared seeds. A `RunRng.Stream("boss")` (or a per-fight seeded `RandomNumberGenerator`) would fix this.
- `GetAttackCadenceMultiplier` (`DifficultyScaler.cs:195-206`) is not used by the bosses. Each boss has its own hard-coded cadence table.

### Gaps
- Whether the Daily Rite leaderboard validates anything that depends on boss behaviour: not checked (`backend/src/daily.js` not read).

## 3. Animation, visuals and art assets

### Takeaway
All three bosses use procedural 64x64-class textures. The Weaver (code-drawn animated legs) and the Sovereign (flapping wing
sprites plus a hover bob) have puppet rigs with Normal and two attack poses. The Goliath has no rig: it is animated only
by Sprite scale and position tweens. No boss uses the ActorVisual sprite-sheet system. All three CraftPix vampire variants
are already assigned to regular enemies (Vampires1 = chaser, Vampires2 = shooter, Vampires3 = charger). That contradicts
the brief's premise that Vampires2 and 3 are unused. The licensed pack is git-ignored.

### Cited Findings
- Weaver puppet: 8 legs drawn every frame behind a leg-less body, with a tetrapod gait (L0 R1 L2 R3 versus the rest). Gait amplitude and speed follow measured movement (speed / 160). Poses `Normal, Rear, Crouch` blend at rate 6/s. `SetPose(pose, seconds)` holds the pose, then eases back. Legs use 4 px rim plus 2 px fill pixel segments. The puppet fades with the body's `dissolve` shader parameter — `scripts/bosses/puppets/WeaverPuppet.cs:5-16,41-76,87-122`.
- Weaver pose calls: entrance Crouch 1.1 s, appear Crouch 0.35, spiral Rear 0.6, web Rear 0.5, shriek Rear 0.9 — `ShadowWeaverBoss.cs:99,221,313,355,418`.
- Weaver entrance: descends from offset -300 on a silk `Line2D` thread over 1.0 s (Sine Out), then the thread fades — `ShadowWeaverBoss.cs:85-110`.
- Sovereign puppet: two `Sprite2D` wings (32x30 texture, the right one mirrored) pivot at the shoulders, with `UseParentMaterial` so they share the outline, flash and dissolve. Flap rate is 3 to 10 and amplitude 0.14 to 0.30 depending on spread. Folded damps both. Hover bob is ±2 px at 2.2 Hz. `EntranceOffset` is an export property. Poses `Normal, Spread, Folded` — `scripts/bosses/puppets/SovereignPuppet.cs:5-25,34-54,56-87`; wing texture `scripts/systems/AssetGenerator.cs:30-40`.
- Sovereign pose calls: entrance Spread 1.3, sweep Spread for the windup, charge Folded 1.5, rings Spread 1.4, ascend Spread 1.2 — `VeilSovereignBoss.cs:93,207,310,384,433`. Entrance glides `EntranceOffset` from -220 to 0 over 1.1 s — `VeilSovereignBoss.cs:89-96`.
- Goliath: squash (1.3,0.7) on windup, scale 1.2 on takeoff, height via `Sprite.Position`, landing squash (1.4,0.6) back to 1 over 0.3 s — `BossEnemy.cs:128-133,146-149,162-166,177-183`. It has no puppet and no PlayEntrance override (uses the base drop-slam) — `BossBase.cs:98-109`.
- Body textures: puppet bodies are built in memory without legs or wings — `AssetGenerator.cs:25-30`. Saved PNGs: `assets/bosses/goliath.png` 72x72 (32x32 art at 2x plus 4 px padding, `AssetGenerator.cs:949-954`), `shadow_weaver.png` 64x64, `veil_sovereign.png` 64x64 (dimensions measured with System.Drawing). Generated at `AssetGenerator.cs:122-124`. Assigned via `PlaceholderSprite.cs:31-33`.
- Boss scenes: CharacterBody2D, collision_layer 4, mask 3, circle radius 26 (Goliath) or 24 (Weaver, Sovereign), plus a PlaceholderSprite node — `scenes/bosses/BossEnemy.tscn`, `ShadowWeaverBoss.tscn`, `VeilSovereignBoss.tscn`.
- Shader `shaders/actor_sprite.gdshader`: a 1-texel outline (`outline_color`, `body_alpha` 0.9), `flash` towards `flash_color`, and a per-texel hash `dissolve` with an 8% `dissolve_edge_color` rim. Compatibility renderer — `actor_sprite.gdshader:1-64`. It is the only actor shader. `shaders/` also has `menu_fog` and `world_grade`.
- Boss hit flash: bosses have no ActorVisual, so the hit feedback is BaseEnemy's Modulate tween (white 2.5x for 0.03 s, red for 0.08 s, back to base tint for 0.12 s) plus a scale squash (1.25,0.8). The shader `flash` parameter is unused for bosses — `BaseEnemy.cs:351-369`.
- Boss death dissolve: when the Sprite material is `actor_sprite.gdshader`, BaseEnemy disables collision, leaves the "enemies" group and tweens `dissolve` 0 to 1 over 0.9 s, then frees the node — `BaseEnemy.cs:468-478`.
- HUD boss bar ("Ghost Bar"): shows the name with skull emoji, an "HP cur/max" label, a front bar with GothicBarFill, and a ghost bar that catches up over 0.35 s with a ±3 px jitter on damage. Colour turns "enraged" below 30% HP — `scripts/ui/HUD.cs:808-862` (30% check at 827). Wired via `RoomManager.BossHealthChanged` and `Game.cs:144-145`.
- Boss intro splash: modal title "— NAME —" plus subtitle by tier, BossIntro SFX, fade in 0.25 s, hold 1.8 s, fade out 0.35 s — `HUD.cs:999-1078` (show at 1055-1078); called from `RoomManager.cs:1261`.
- Phase banners use `HUD.ShowEscalationBanner` — `ShadowWeaverBoss.cs:424`; `VeilSovereignBoss.cs:439`.
- Boss-room atmosphere: crimson ember particles (`Room.cs:258-265`), boss vignette (`AtmosphereGenerator.cs:96-119`), blood-red ambient (`RoomLighting.cs:27`).
- ActorVisual: an `AnimatedSprite2D` attached as a child of the Sprite2D, which hides the host texture via SelfModulate alpha 0 while keeping the host's modulate, scale and rotation. Animations are named `state_direction` with left/right mirroring fallback. It has `SetMotion`, `PlayOneShot("attack"/"hurt"/"cast")`, `PlayDeath`, a shader `Flash` and `Dissolve`, and `DeathDuration` — `scripts/systems/ActorVisual.cs:5-213`. BaseEnemy attaches it when `ArtActorId` is non-null, and the manifest `hitboxRadius` can resize the hitbox — `BaseEnemy.cs:53-66,136-153,285-298`.
- No boss overrides `ArtActorId`. Overrides exist only in Charger, Chaser, Fly, Shooter, Slime and Turret — grep `ArtActorId =>` (`ChargerEnemy.cs:31`, `ChaserEnemy.cs:16`, `FlyEnemy.cs:21`, `ShooterEnemy.cs:22`, `SlimeEnemy.cs:22`, `TurretEnemy.cs:23`).
- art_manifest notes: states used by the game are idle, run, attack, cast, hurt, death. CraftPix top-down sheets are 64x64 frames with rows down/left/right/up. Every entry is optional and the game falls back to procedural art — `assets/art_manifest.json:2-12`.
- Vampire usage in the manifest: `enemy_chaser` uses Vampires1 (lines 137-208, hitboxRadius 17). `enemy_shooter` uses Vampires2 (209-280, hitboxRadius 18). `enemy_charger` uses Vampires3 (281-352). Frame counts: idle 4 @6fps, run 8 @12, attack 12 @18 (no loop), hurt 4 @14, death 11 @12 — `assets/art_manifest.json:137-352`.
- Vampire sheet sizes (measured; identical for Vampires1/2/3, With_shadow and Without_shadow): Attack 768x256 (12x4 frames), Death 704x256 (11x4), Hurt 256x256 (4x4), Idle 256x256 (4x4), Run 512x256 (8x4), Walk 384x256 (6x4, **not referenced in the manifest**), plus shadow_single 32x16 and shadow_death 64x16. `Parts/` has layered sheets per state (body, head, shadow, plus Attack_magic, Death_red, Death_smoke, Hurt_red) — `assets/licensed/craftpix/vampire/PNG/*`.
- Licensed packs are git-ignored (`.gitignore:29 assets/licensed/*`) and the credits name "Top-Down Vampires" — `scripts/ui/CreditsModal.cs:30`.

### Inferences
- No CraftPix vampire variant is free for a boss without visually duplicating a regular enemy. A vampire-based boss would need a recolour, scale-up or Parts layering (for example, tinting the `magic` or `red` layers), or a different pack. The 6-frame Walk sheets and the `Parts/` layers are the only unused vampire material.
- Licensed art is not committed, so any boss art from the pack still needs the procedural fallback (the current design already does this). A Goliath rig should probably be procedural, like the Weaver and Sovereign puppets.
- If a boss is given an `ArtActorId`, `DressBoss` skips the shader setup (`BossBase.cs:49`) and BaseEnemy's ActorVisual death path takes over (`BaseEnemy.cs:446-466`). The boss death burst, slow motion and projectile clear in BossBase would still run.
- Pose changes are the only "animation" for most windups. Goliath squash/stretch tweens on `Sprite.Scale` can collide with BaseEnemy's per-hit scale squash tween (`BaseEnemy.cs:359-364`). A hit during the leap windup can leave the scale mid-tween (inferred visual glitch risk).

### Gaps
- Pixel sizes of the `Parts/` layer sheets were not measured.
- No visual inspection of the boss textures or vampire frames was done (read-only, no run).

## 4. Integration points (spawn, rewards, events, achievements, combat, parry, projectiles)

### Takeaway
Bosses spawn in a single boss room per floor on a 3-boss rotation. Death fans out through a RoomManager signal plus
`GameEvents.BossDefeated`, which feed progression, achievements and Soul Ash. Player hits reach bosses through
`CombatPipeline.HitEnemy`. Only the sword arc calls `OnMeleeHit`, which is the parry hook. Enemy tears are
un-pooled Area2D instances.

### Cited Findings
- Boss room: the farthest dead end from the start, grid value 2 — `scripts/systems/RoomManager.cs:298-313`. Entering it calls `SpawnBoss` — `RoomManager.cs:1192-1194`.
- Rotation `(floor-1) % 3`: slot 0 Goliath, slot 1 Weaver, slot 2 Sovereign. `GetBossNameForFloor` is also used by the pause menu (`PauseMenu.cs:536`) — `RoomManager.cs:1217-1241`.
- `SpawnBoss`: boss placed at the room centre (640,360). SpawnFloor/SpawnDifficulty set, room locked, intro splash shown with the tier subtitle, BossHealthUpdated relayed to `BossHealthChanged(name,cur,max)` — `RoomManager.cs:1243-1266`.
- On `EnemyDied`: room marked cleared, `BossDefeated` signal emitted, `GameEvents.RaiseBossDefeated(name, CurrentFloor)`, `room.SetCleared()`, `GameManager.OnRoomCleared()`. A trapdoor spawns at centre (x-110 when the portal is offered), y-35. On floor >= 3 a `VictoryPortal` spawns at x+110. The reward pedestal spawns at y+75 (`SpawnTreasurePedestal`) — `RoomManager.cs:1268-1302`. Trapdoor arm delay 0.65 s — `scripts/rooms/Trapdoor.cs:12`. Victory portal — `scripts/rooms/VictoryPortal.cs:7`.
- `GameEvents.BossDefeated(string bossName, int floor)` — `scripts/systems/GameEvents.cs:35-36,83`.
- ProgressionManager.OnBossDefeated: `_bossesThisRun++`. Floor 1 adds `boss_floor1`, plus `swift_floor1` if `RunElapsedSeconds <= 240`. `unscarred_floors` if the player was not hit this floor — `scripts/systems/ProgressionManager.cs:72,479-489`.
- Achievements: Crypt Breaker (boss_floor1 → item orbiting_skull) `AchievementCatalog.cs:38-39`. Unscarred (unscarred_floors → char vow_keeper) `:46-47`. Swift Rite (swift_floor1 → item shadowstep_charm) `:76-77`. Veil Piercer (win → mode hard) `:52-53`. Deflector (50 deflects) `:78-79`.
- Soul Ash: bosses x3 per boss — `scripts/systems/MetaCatalog.cs:101-104`; `ProgressionManager.cs:508`.
- Player hits: `CombatPipeline.HitEnemy` handles PreHit, Glacial Lance x1.75 on slowed foes, `enemy.TakeDamage`, knockback if > 0, statuses, Bloodbound Rally and EnemyHit. It is the single path for Tear, Blade, BladeEcho and Proc — `scripts/player/CombatPipeline.cs:54-99`.
- Sword arc: `enemy.OnMeleeHit(SlashDirection)` is called **before** `CombatPipeline.HitEnemy`. Default statuses are Bleed. Enemy projectiles in the arc are deflected (IsDeflected, direction = slash, speed x1.4) — `scripts/player/SwordSlashArc.cs:80-127`. `OnMeleeHit` has no other caller (grep) — `BaseEnemy.cs:403-407`.
- Blade heroes (can parry): Bladesmith, Vow-Keeper, Tithe Warden (`AttackStyle.Blade`) — `scripts/systems/CharacterDef.cs:11,176,217,278`; `docs/balance.md:11,13,16`.
- `BaseEnemy.TakeDamage`: crit at >= 6 damage, floating text, `HitstopManager.Freeze` (0.035 / 0.065 s), shake, SFX, modulate flash, squash, sparks; `Die()` at <= 0 HP — `BaseEnemy.cs:331-379`.
- `HitstopManager.Freeze` sets `Engine.TimeScale = 0.05` and resets it **unconditionally to 1.0** on an ignore-time-scale timer — `scripts/systems/HitstopManager.cs:17-33`.
- Contact damage: from slide collisions with the player, x ItemEffects multiplier — `BaseEnemy.cs:300-316`.
- Statuses: Freeze sets MoveSpeed 0 and Slow sets it to x0.55 — `scripts/enemies/StatusEffectManager.cs:107-119`. Boss attacks use their own constants (ChargeSpeed 580, leap lerp, tear speeds), not MoveSpeed — `VeilSovereignBoss.cs:38,373`; `BossEnemy.cs:153-173`.
- Enemy projectile: Area2D, Speed default 220, Damage 1, MaxLifetime 4.0 s, group `enemy_projectiles`, emissive boost, default crimson 7 px texture. A wall frees it; when deflected it hits enemies for Damage x4 with knockback 250; otherwise it damages the player and frees itself — `scripts/enemies/EnemyProjectile.cs:9-73`. Scene: CircleShape radius 7, layer 16, mask 3 — `scenes/enemies/EnemyProjectile.tscn`. **No pooling**: every boss tear is `Instantiate` plus `AddChild` to CurrentScene — `BossEnemy.cs:256-267`, `ShadowWeaverBoss.cs:486-500`, `VeilSovereignBoss.cs:464-478`.
- Mirror of Rebuke active reverses every enemy shot (IsDeflected, x1.4) — `scripts/player/PlayerController.cs:581-593`.

### Inferences
- **Probable bug: boss death slow motion gets cut short.** A normal killing blow runs `TakeDamage`, which first calls `HitstopManager.Freeze` (`BaseEnemy.cs:345`) and then `Die()` (`:373`), so `BossBase.Die` sets TimeScale to 0.35 (`BossBase.cs:207`). The hitstop timer then fires 35-65 ms later and forces TimeScale to 1.0 (`HitstopManager.cs:30`). The intended 0.7 s slow motion therefore lasts only about 0.035-0.065 s. The tests miss this because they check `time_scale < 1.0` in the same frame (`tests/game/test_sovereign_boss.gd:95-96`).
- Parry is exclusive to blade heroes. Ranged heroes (Wanderer, Pyre Acolyte, Stormcantor, Sundered's soul form, ranged Mummer rolls) have no stagger or punish window on any boss. The Blade Echo crescent (HitSource.BladeEcho) does not call `OnMeleeHit`.
- Every player hit applies knockback to bosses (`CombatPipeline.cs:84`). Bosses have no knockback resistance, so tear builds can push bosses during windups. During the Goliath leap, knockback velocity combines with the direct `GlobalPosition` lerp.
- Freeze and Slow only affect boss walking speed, not attack timing or charges. The Hourglass of Time ("Freeze all enemies for 4s", `docs/balance.md:92`) is therefore much weaker against bosses (inferred; the item code was not read).
- During the Weaver's vanish and appear (0.45 + 0.3 s) collision is disabled, so player tears pass through it. This is an unannounced invulnerability window.
- Boss attacks can start while the intro splash is still on screen. The splash runs 2.4 s; the first attack timers are 1.5 s (Goliath), 1.6 s (Weaver) and 1.8 s (Sovereign).
- The boss bar turns "enraged" at 30% HP (`HUD.cs:827`), but the Weaver and Sovereign phase changes happen at 50%. The Goliath has no phase. The two cues disagree.
- `EmitBossHealth()` runs every physics frame, so the HUD reformats the name and HP strings every frame (`HUD.cs:813-814`). That is a minor per-frame cost.
- Endless floors: the boss rotation repeats with scaling only. Floor-4+ boss kills do not count for "floor 1" achievements (by design, `floor == 1`). No achievement references the Weaver, the Sovereign or the parry.

### Gaps
- `SpawnTreasurePedestal` reward pool details (boss vs treasure pool) and `VictoryPortal` flow were not read in depth. `ItemPool.cs:15` says Treasure is "treasure rooms, boss rewards".
- `PlayerController.ApplySlow` and the dash exemption were not read; the claim that the dash ignores the web slow comes from the `WebZone.cs` comment only.

## 5. Test coverage

### Takeaway
Two boss suites exist: Sovereign mechanics and death visuals for all 3 bosses. The Goliath and Weaver attacks, phase
transitions, webs, summons, determinism, rewards after a boss kill, and slow-motion duration are untested. The smoke tour and balance
benchmark do not fight bosses.

### Cited Findings
- Runner `tests/run_tests.ps1` lists 16 suites, including `test_sovereign_boss.gd` ("Final boss: telegraphs, parry stagger, death slow motion") and `test_boss_deaths.gd` ("All 3 bosses: death dissolve, cleanup, time restored"). It runs each suite headless with `-s`, a 300 s default timeout and an isolated `VeilboundTest` user dir — `tests/run_tests.ps1:51-90`.
- `test_sovereign_boss.gd` spawns the Sovereign 260 px from the player in a bare Node2D arena and heals the player every 30 frames. Checks: name and sprite; at least 2 sweeps telegraphed (SweepFx child seen); a parry on the 2nd sweep via direct `boss.OnMeleeHit(Vector2.RIGHT)` sets `IsStaggered`; the sweep FX is gone 2 frames later; the boss attacks (>= 1 projectile or speed > 300); then 55% damage, then a kill. It asserts `time_scale < 1.0` in the kill frame, plus time restored, the died signal and no SweepFx left at frame 1100 — `tests/game/test_sovereign_boss.gd:37-97`. `still_staggered_1s` is computed but never asserted (lines 30, 86).
- `test_boss_deaths.gd`: for each of the 3 boss scenes it checks the Sprite material, `BossAura` and `BossShadow` exist; kills with 999999 damage; checks `dissolve > 0` mid-way, the node freed, and time_scale 1.0 after about 2.6 s — `tests/game/test_boss_deaths.gd:19-65`.
- `test_smoke_tour.gd` covers every hero with every relic, active, trinket and Omen, floors 1-3 via `gm.NextFloor()`, pass = no script errors. It contains no boss references — `tests/game/test_smoke_tour.gd:3-4,98,104` (grep for boss/weaver/sovereign/goliath: no hits).
- `test_balance_benchmark.gd` fights only a fixed wave of 3 Chasers, 2 Shooters, 2 Flies and 1 Charger — `tests/game/test_balance_benchmark.gd:3-23`. The design doc confirms the benchmark "does not measure ... bosses" — `docs/design.md:155-156`.
- `test_floor_layout.gd` checks exactly one boss room on each of 40 floors — `tests/game/test_floor_layout.gd:3,45-54`.

### Inferences
- Untested: Goliath leap and spit patterns and tier-2 add-ons; every Weaver mechanic (teleport invulnerability, spiral, web slow and caps, shriek at 50%, fly summon and cleanup); Sovereign charge wall-stop, ring gaps and ascend; phase-threshold triggering; boss HP scaling values; the RoomManager boss-room flow (lock, intro, trapdoor, portal, pedestal, BossDefeated event, achievements); the slow-motion **duration**; parry through a real `SwordSlashArc`; seeded reproducibility; projectile-count or performance budgets.

### Gaps
- `docs/test-results.md` (latest pass/fail numbers) was not read.

## 6. What the docs say about bosses

### Takeaway
The docs barely cover bosses. There is no boss design section, no boss numbers in the balance sheet, and only passing
mentions in the architecture and design documents.

### Cited Findings
- `docs/design.md`: the Bladesmith row says "melee arc that can parry projectiles" (line 34). Soul Ash "3 per boss" (121). The layout check requires a boss room (152). The benchmark "does not measure item builds, later floors, bosses or player skill" (155-156). Melee heroes "carry the risk of ... mistimed parries, which matters most against bosses" (165-166).
- `docs/architecture.md`: "Enemies and bosses" node (31). `EnemyKilled / BossDefeated` events (72). Soul Ash bosses x3 (136). Test suites include "bosses" (162). `scripts/bosses` folder listed (176).
- `docs/balance.md` is generated by `BalanceSheet.cs` (line 3). Boss content appears only in the achievement rows Crypt Breaker, Unscarred and Swift Rite (171, 174, 185). There are no boss HP or attack tables.

### Inferences
- Any boss update should add a boss section to design.md (attacks, telegraphs, phases, fairness rules) and probably a generated boss table in `BalanceSheet.cs`/balance.md (HP by floor and mode, attack tier, damage), so the numbers stay in sync.

### Gaps
- `docs/QA_CHECKLIST.md` and `docs/testing.md` were not searched for boss items.

## 7. Gap list for a boss update

### Takeaway
The biggest gaps are the Goliath's missing rig, its missing telegraphs and its single phase. Next come inconsistent
telegraph lengths, non-seeded randomness, parry-only punish windows, and a probable slow-motion bug. After that come
thin test coverage and un-pooled projectiles.

### Cited Findings (each gap with its evidence)
1. **Goliath has no rig and no phase**: no puppet, poses only through `Sprite.Scale` and `Sprite.Position` tweens, no HP threshold logic — `BossEnemy.cs:122-201`, compared with the puppets attached at `ShadowWeaverBoss.cs:113-119` and `VeilSovereignBoss.cs:99-105`.
2. **Attack count is uneven**: Goliath 2, Weaver 3 plus shriek, Sovereign 3 plus ascend (section 1).
3. **Telegraph consistency**:
   - Goliath spit: 0 s telegraph, fires immediately (`BossEnemy.cs:203-224`).
   - Goliath leap: 0.7 s squash, scaled down to 0.546 s at tier 2. The landing spot is locked at takeoff but never marked on the ground (`BossEnemy.cs:125,142`).
   - Weaver shriek ring: instant (`ShadowWeaverBoss.cs:436-440`). Teleport: 0.45 s destination ring (`:199,203`). Spiral: 0.25 s (`:314`). Web: 0.45 s cast plus 0.55 s ground ring (`:357`; `WebZone.cs:14`).
   - Sovereign sweep: 0.75 / 0.62 / 0.5 s cone (`VeilSovereignBoss.cs:201,259`). Charge: 0.6 s line (`:311`). Rings: 0.35 s pose only (`:386`). Charge-end impact ring: instant (`:368`).
   - Charge telegraph length 520 px against an actual maximum travel of about 493 px (`:319,346,38`).
4. **Non-seeded randomness**: every boss decision uses `GD.Randf`/`GD.RandRange` (section 2 lines); there is no `RunRng` boss stream (`RunRng.cs`), and the global RNG is shared with frame-dependent systems.
5. **Punish windows**: the only one is the Sovereign parry stagger (1.7 s), melee-only (`VeilSovereignBoss.cs:266-291`; `SwordSlashArc.cs:87`). There is no vulnerable or recovery window for ranged heroes, and none at all on the Goliath or Weaver (the Goliath's landing goes straight back to Idle and walking).
6. **Phase transitions**: 50% only, gated on Idle (`ShadowWeaverBoss.cs:133`; `VeilSovereignBoss.cs:120`). They only tweak counts, so phase 2 adds no new move. The HUD enraged colour fires at 30% (`HUD.cs:827`).
7. **Probable slow-motion bug** on boss death (hitstop reset): `HitstopManager.cs:30` combined with `BaseEnemy.cs:345,373` and `BossBase.cs:207-208`.
8. **Unannounced invulnerability**: the Weaver disables collision during the teleport (`ShadowWeaverBoss.cs:204,238`).
9. **Status and knockback interactions**: bosses take full knockback from every hit (`CombatPipeline.cs:84`); Freeze and Slow affect only walking speed (`StatusEffectManager.cs:107-119`).
10. **Performance**: tears are instantiated without a pool (`EnemyProjectile.cs`; the boss SpawnTear methods), with peaks of about 70 tears in a Weaver phase-2 tier-2 spiral (inferred) and 3x21 to 3x24 ring tears for the Sovereign. Webs redraw every frame (`WebZone.cs:52`). The HUD boss bar updates every physics frame (`BossBase.cs:163-166`).
11. **Intro overlap**: the first attack timers (1.5 / 1.6 / 1.8 s) are shorter than the 2.4 s intro splash (`BossEnemy.cs:31`; `ShadowWeaverBoss.cs:46`; `VeilSovereignBoss.cs:45`; `HUD.cs:1068-1072`).
12. **Art**: no boss uses ActorVisual sheets. All 3 vampire variants are already used by chaser, shooter and charger (`art_manifest.json:137-352`). The licensed art is git-ignored (`.gitignore:29`).
13. **Tests**: see section 5; `still_staggered_1s` is never asserted (`test_sovereign_boss.gd:86`).
14. **Docs**: there is no boss design or balance section (section 6).
15. **Subtitle tiers**: the Sovereign has only 2 subtitle variants, while the other bosses have 3 (`VeilSovereignBoss.cs:30-32`).

### Inferences
- A shared boss "attack kit" in BossBase (telegraph helpers for ground circles, lines and cones, a seeded RNG accessor, a pooled SpawnTear, a recovery/vulnerable state) would remove the copy-pasted SpawnTear, FireAimedFan and cadence code across the three bosses and make telegraph timing uniform.
- A generic "stagger meter" or "exposed after a big attack" window would give ranged heroes a punish window without breaking the Sovereign parry identity.

### Gaps
- Real in-game feel, frame-accurate projectile peaks and the actual slow-motion length need runtime verification, which was out of scope (read-only, no run).
