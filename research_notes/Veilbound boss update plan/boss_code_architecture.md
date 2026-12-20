# Boss AI and Bullet-Pattern Code Architecture (Godot 4 .NET / C#, testable, data-driven)

Scope note: research done 2026-12-20. The Godot "stable" docs now show **4.8** (and say 4.8 requires .NET 10+); the project targets **4.7**. APIs cited from 4.8 pages are long-standing (RandomNumberGenerator, PhysicsServer2D, RenderingServer, MultiMeshInstance2D), but confirm against the 4.7 docs before relying on details. "Repo" findings come from inspecting the Veilbound source tree directly, not from the web.

Current state of the Veilbound bosses (repo inspection):
- Each boss is a hand-written enum FSM: `BossEnemy` (`Idle, PreparingLeap, InAir, Landing, SpewingTears`), `ShadowWeaverBoss` (`Idle, Vanishing, Appearing, Spiral, CastingWeb, Shrieking`), `VeilSovereignBoss` (`Idle, SweepWindup, ChargeWindup, Charging, Rings, Staggered, Ascending`), all deriving from `BossBase : Enemies.BaseEnemy` — [scripts/bosses/*.cs](C:/Users/nsarh/source/repos/CrashOut/Netrlx-star/Veilbound/scripts/bosses)
- Boss randomness uses the **global** `GD.Randf()` / `GD.RandRange()` (e.g. attack roll `float roll = GD.Randf();` in ShadowWeaverBoss.cs:175 and VeilSovereignBoss.cs:164; ring-gap index in VeilSovereignBoss.cs:404; spiral start angle in ShadowWeaverBoss.cs:315), while the rest of the game already has seeded named streams: `RunRng.Stream(name)` creates `new RandomNumberGenerator { Seed = Fnv1a(Seed, name) }` — [scripts/systems/RunRng.cs](C:/Users/nsarh/source/repos/CrashOut/Netrlx-star/Veilbound/scripts/systems/RunRng.cs)
- Every boss bullet is `_projectileScene.Instantiate<Enemies.EnemyProjectile>()` from `res://scenes/enemies/EnemyProjectile.tscn` (BossEnemy.cs:260, ShadowWeaverBoss.cs:490, VeilSovereignBoss.cs:468), so no pooling — [scripts/bosses](C:/Users/nsarh/source/repos/CrashOut/Netrlx-star/Veilbound/scripts/bosses)

## 1. FSM vs HFSM vs behaviour tree vs utility AI vs "attack data + scheduler": what action games use, and how phases are modelled

### Takeaway
Shipped 2D/action bosses mostly use simple state machines or a "pool of authored attacks plus a selector and timing rules". Behaviour trees show up mostly as the attack selector, and the most transferable production example (Psychonauts 2) is a data-driven chain of reusable "maneuvers", each built as telegraph, attack, recovery. For a solo C# developer the sensible target is a thin top-level FSM for boss phase/lifecycle that runs attacks defined as data and picked by a selector. A full behaviour tree or utility system is unnecessary.

### Cited Findings
- An AIIDE paper on boss design in 2D action games says FSMs are "a typical representation used in implementations of bosses in this domain" — [AIIDE paper (ojs.aaai.org)](https://ojs.aaai.org/index.php/AIIDE/article/download/12891/12739)
- Nystrom (Game Programming Patterns, "State"): an FSM has a fixed set of states, one current state and hardcoded transitions. It has no memory, and combining independent aspects multiplies the state count. His fixes are **concurrent state machines** (n + m states instead of n × m), **hierarchical state machines** (a superstate handles inputs its substates don't, like inheritance) and **pushdown automata** (a stack of states, so a state like "firing" can push and then pop back to whatever came before). He says FSMs suit behaviour that falls into "a small number of distinct options", and that complex game AI is moving toward behaviour trees and planners — [Game Programming Patterns: State](https://gameprogrammingpatterns.com/state.html)
- Psychonauts 2 (Double Fine; Rebecca Vessal, GDC 2023): boss actions are **maneuvers**, "a set of variables" that animators and designers tweak in a simple interface. An attack is a **maneuver chain**, chains can contain sub-chains, and designers add or remove maneuvers without rebuilding the attack. Common attacks (projectile, melee) are reused across bosses (Lucky, Cassie, Maligula). Variables are tuned **per boss and per phase**. "Every maneuver follows a pattern of telegraph, attack, and recovery." Light randomization is allowed within set parameters. It was built because the bosses came late and had to be made quickly (two months of concepting and prototyping for Lucky and Maligula) — [Game Developer: Psychonauts 2 maneuver system](https://www.gamedeveloper.com/marketing/using-a-modular-system-of-maneuvers-to-design-i-psychonauts-2-i-s-boss-fights-in-a-hurry)
- Cody Olivier (FireFight, top-down 2D shooter, 2015): first version was a BT with a timer decorator spacing attacks. Changing an attack's criteria meant restructuring its subtree, and testing one attack in isolation meant recreating its exact conditions. Replacement: a **Random Selector** shuffles the attacks, checks each one's criteria (a per-attack **distance chart**, plus extra conditions for Heal) and runs the first that qualifies. Stated pros: simpler, testable in isolation by editing criteria, scales, not boss-specific. Stated con: timing (when attacks happen) still had to be designed separately — [Game Developer: Using Behavior Trees to Create Retro Boss AI](https://www.gamedeveloper.com/programming/using-behavior-trees-to-create-retro-boss-ai)
- A Utrecht student project dropped its behaviour tree for state machines because it risked missing deadlines without a complete boss AI — [babel.speldesign.uu.se](https://babel.speldesign.uu.se/2017/05/27/causality/)
- Josh Bycer (2018): "every attack pattern is a fixed design by the developers". Fixed-pattern bosses are puzzles that are easy to design but have limited replay value. Random-pattern bosses choose from authored attacks "in varying orders", with selection based on HP or proximity (FromSoftware attack pools). Difficulty levers are the number of attacks to account for, frequency, **cooldowns**, and stun/knockback windows. Early bosses get longer cooldowns — [Game Developer: Evolution of Boss Designs](https://www.gamedeveloper.com/design/the-evolution-of-boss-designs-in-video-games)
- Unity's general article: bosses escalate by switching phase (chain patterns, change timing, shorten openings, speed up, add an enemy) while avoiding attacks that are harder to read. "Weighing options" (scoring actions by health, distance and ammo; essentially utility AI) feels more natural but is less predictable — [Unity: How bosses and enemies decide what to do](https://unity.com/blog/how-enemy-ai-works-video-games)
- GDC Vault has a Warframe boss-AI session on typical boss AI problems. Speaker and content details were not retrievable — [GDC Vault](https://gdcvault.com/play/1023071/contactUs)

### Inferences
- **Recommended shape for Veilbound (inference):** keep one small top-level state machine per boss for the *lifecycle*: `Intro → Phase(n) → PhaseTransition → Staggered → Dying`. The `Phase` state is generic. It owns an **attack scheduler** that (a) picks an `AttackDef` with a selector (section 4) and (b) runs it as a telegraph → execute → recover sequence (section 3), then idles for a recovery/cooldown gap. Most of today's enum values (`SweepWindup`, `ChargeWindup`, `Rings`, `Spiral`, `CastingWeb`) would become *attack definitions* rather than states, so per-boss classes shrink to movement plus a few custom actions.
- This is effectively an HFSM: the Phase superstate handles "took damage → check phase threshold" and "stagger" for every attack substate. That gives what Nystrom's HFSM offers without a framework.
- Phases are best modelled as data: `PhaseDef { hpThreshold, attackPool (weights), cooldownScale, speedScale, onEnter transition attack }`. This matches Psychonauts 2's per-phase variables and Unity's "speed up, shorten openings, chain patterns" escalation list.
- Behaviour trees add the most value when bosses have many concurrent concerns (movement, targeting, adds). For three or four 2D bosses with authored attacks, the BT failure modes Olivier reports (restructuring subtrees, hard to test in isolation) outweigh the benefits. Utility scoring is only worth it as a small refinement inside the selector (e.g. a distance-based weight multiplier).

### Gaps
- No primary developer source found for Enter the Gungeon, Hades, Hollow Knight, Furi or The Binding of Isaac boss code architecture. Tommy Thompson (AI and Games) coverage of these bosses was not found in text form.
- The Warframe GDC talk content and the Subsideria "attack management system" article (moddb returned 403) could not be read.

## 2. Data-driven attack/pattern definitions: emitters as data, DSLs (BulletML etc.), Godot addons, composition, async vs tick scripting

### Takeaway
The canonical model is BulletML (Kenta Cho). It defines patterns as nested actions (fire / repeat / wait / changeDirection / changeSpeed / accel / vanish), with direction modes aim / absolute / relative / sequence and parameterised expressions using `$rand` and `$rank`. A small C# version of that vocabulary (an emitter record plus an action list, stored as Godot `Resource`s or plain C# records) gives composition and data-driven tuning without parsing XML. Attack *timing* is easiest to read as `async` sequences, but for determinism and headless tests a tick-driven interpreter (or async driven by a manual, injectable clock) is safer.

### Cited Findings
- BulletML is an XML "Bullet Markup Language" for shmup bullet patterns, created by Kenta Cho. Examples cited: Progear, Psyvariar, G DARIUS. The grammar is defined in RELAX and released as free software — [BulletML home](https://www.asahi-net.or.jp/~cs8k-cyu/bulletml/index_e.html)
- BulletML vocabulary — [BulletML reference](https://www.asahi-net.or.jp/~cs8k-cyu/bulletml/bulletml_ref_e.html):
  - Definitions: `bullet` (direction, speed, actions), `action` (a command sequence), `fire` (spawns a bullet). Each can be labelled and reused via `bulletRef` / `actionRef` / `fireRef`, with `param` children filling `$1, $2…`.
  - Commands: `changeDirection` and `changeSpeed` over `term` frames, `accel` (horizontal/vertical), `wait` N frames, `vanish`, `repeat times=…`.
  - Direction: `aim` (0 = toward the player), `absolute` (0 = up), `relative` (to the bullet's own heading), `sequence` (offset from the previous fire's direction; this is how spirals and fans are expressed).
  - Expressions: `+ - * / %`, `$rand` (0..1), `$rank` (difficulty 0..1). `term` is in frames (1/60 s).
- BulletML is frame-based: it "assumes that the game runs at 60 FPS" — [Noxalus/BulletML wiki](https://github.com/Noxalus/BulletML/wiki/Improvements)
- BulletML ports and descendants: BulletML for Unity (Pixelnest) — [pixelnest docs](https://pixelnest.io/docs/bulletml-for-unity/about/); a Godot 4 BulletML addon on the asset library — [godotassetlibrary BulletML](https://godotassetlibrary.com/asset/IJaNPL/bulletml); C# implementations Noxalus/BulletML — [GitHub](https://github.com/Noxalus/BulletML/wiki/Improvements) and Luomu/BulletML — [GitHub](https://github.com/Luomu/BulletML); Firedancer (Haxe, BulletML-inspired) — [GitHub](https://github.com/fal-works/firedancer); Barrage (a small DSL inspired by BulletML) — [GitHub](https://github.com/beeblerox/barrage)
- BulletUpHell (Dark Peace, MIT): a Godot 3/4 bullet-hell plugin ("version 4 recommended and maintained") with "custom nodes and a bunch of resources" for authoring patterns without code. Features: movement from math equations to drawn paths, homing, animation, sound, randomization, lasers, event triggers. It recommends about **1500 bullets, 2000 possible**. GDScript-tagged, no C# API mentioned — [GitHub Dark-Peace/BulletUpHell](https://github.com/Dark-Peace/BulletUpHell); [Godot Asset Library](https://godotengine.org/asset-library/asset/2576). There is a paid "BLAST" edition, and a devlog notes Godot 4.3 broke parts of the plugin until fixed — [itch.io](https://bottled-up-studio.itch.io/godot-bullethell-plugin)
- Psychonauts 2 builds attacks from reusable data blocks composed into chains and sub-chains (see section 1) — [Game Developer](https://www.gamedeveloper.com/marketing/using-a-modular-system-of-maneuvers-to-design-i-psychonauts-2-i-s-boss-fights-in-a-hurry)
- Async in Godot C#: you can await a timer with `await ToSignal(GetTree().CreateTimer(t), Timer.SignalName.Timeout)` — [Godot forum](https://forum.godotengine.org/t/async-task-in-c-with-timer/56572). The C# signals docs note that the nested `SignalName` class is useful for awaiting signals — [Godot docs: C# signals](https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/c_sharp_signals.html). Plain `ToSignal` has no official cancellation. The third-party **GDTask** adds `CancellationToken` overloads and pause-aware `GDTask.Delay` — [GitHub Fractural/GDTask](https://github.com/Fractural/GDTask)

### Inferences
- **Do not adopt BulletUpHell wholesale (inference):** it is GDScript plus its own node/resource ecosystem, it has had version breakages (4.3), and calling it from C# means crossing the GDScript/C# boundary. Veilbound already has its own `EnemyProjectile` and twin-stick rules. Its 1500–2000 bullet guidance is still a useful ceiling.
- **Do not parse BulletML XML (inference):** borrow its *vocabulary* instead. A minimal C# emitter that covers almost every twin-stick boss pattern:
  ```
  EmitterDef { int Count; float SpreadDeg; DirMode Dir (Aim|Absolute|Sequence); float BaseAngleDeg;
               float AngleStepPerShotDeg /*spiral*/; float Speed; float SpeedStepPerShot; float AngularVelDeg /*curving*/;
               float Accel; int Repeat; float RepeatInterval; int GapStart, GapWidth /*ring gaps*/; float Lifetime; string BulletKind }
  AttackDef  { string Id; TelegraphDef Telegraph; List<AttackStep> Steps /*Emit(EmitterDef) | Wait(t) | Move(...) | Custom(name)*/;
               float Recovery; float Cooldown; float Weight; Conditions (minPhase, maxDist, minDist, hpBelow) }
  ```
  Make these `[GlobalClass] partial class … : Resource` with `[Export]` fields so they can be edited in the inspector, or plain C# records built in code for unit tests. The pure math (`EmitterDef → List<(angle, speed, delay)>`) must live in a static, Node-free function. That function is the unit-test seam (section 6).
- **Express time in seconds, not frames.** BulletML's 60 FPS assumption is a known flaw. Drive it from `_PhysicsProcess` (fixed tick), so a "frame" is a stable physics step anyway.
- **async vs tick (inference):** `async`/`await ToSignal` reads nicely (`await Telegraph(); Fire(ring); await Wait(0.4f); Fire(ring2);`). The problems:
  - cancellation on stagger, phase change or death needs a `CancellationToken` or `IsInstanceValid` checks after every await
  - `SceneTreeTimer` wall-clock timing is not deterministic for replays
  - it cannot be stepped synchronously in a plain unit test

  Recommended alternative: an `AttackRunner` that interprets `List<AttackStep>` with an explicit `Tick(float dt)` called from `_PhysicsProcess`. That makes it cancellable (just drop it), pausable, deterministic, and testable with a fake dt loop. If async is preferred, write it against an injected clock interface (e.g. awaiting `clock.Wait(seconds)` whose tasks complete during `Tick`) rather than `SceneTreeTimer`.

### Gaps
- I did not verify BulletUpHell's internal rendering/collision approach (the README doesn't say), or the exact maintenance status of the Godot 4 BulletML addon.
- No source found for how Touhou's own danmaku scripting (ECL) is structured, beyond fan reverse-engineering, which wasn't fetched.

## 3. Telegraph systems: separating windup from execution, danger-zone shapes, time-to-impact

### Takeaway
Telegraph → attack → recovery is the standard decomposition. Psychonauts 2 enforces it on every maneuver, and Unity's guidance stresses that a given cue must always mean the same attack. Making the telegraph a reusable component (shape + duration + style) attached to every `AttackDef` lets you enforce minimum reaction times centrally and in tests.

### Cited Findings
- "Every maneuver follows a pattern of telegraph, attack, and recovery" (Psychonauts 2) — [Game Developer](https://www.gamedeveloper.com/marketing/using-a-modular-system-of-maneuvers-to-design-i-psychonauts-2-i-s-boss-fights-in-a-hurry)
- Bosses warn players with wind-up animations, glows, sounds or ground markers. Warnings should be consistent, so the same cue always means the same thing, and damage should match how dangerous an attack looks — [Unity blog](https://unity.com/blog/how-enemy-ai-works-video-games)
- Escalating phases by shortening openings is a standard lever, but attacks should not become harder to read — [Unity blog](https://unity.com/blog/how-enemy-ai-works-video-games)
- Veilbound already models windups as explicit states (`SweepWindup`, `ChargeWindup`, `PreparingLeap`, and `ChargerState.Telegraph` on a regular enemy) — [repo scripts/bosses, scripts/enemies](C:/Users/nsarh/source/repos/CrashOut/Netrlx-star/Veilbound/scripts/bosses)

### Inferences
- **Telegraph component (inference):**
  ```
  TelegraphDef { Shape (Circle|Line/Rect|Cone|Ring|ArcSegments); float Duration; float MinReactionTime;
                 Color/Style; bool TrackTarget /*until LockTime*/; float LockTime; string Sfx; string AnimName }
  ```
  A reusable `TelegraphDrawer` node draws the shape (`_Draw`, or one `RenderingServer` canvas item) and fills it over `Duration`. The `AttackRunner` cannot run `Execute` steps before `Telegraph.Duration` has elapsed. Separating `LockTime` (aim freezes) from `Duration` (impact) is what makes aimed attacks fair: the player reacts to the lock, not the windup start.
- **Time-to-impact for projectiles:** for bullets fired from the boss, effective warning = telegraph duration + travel time to the player's position (distance / speed). A test can compute the minimum over all bullets of `telegraphDuration + dist(boss, playerPosAtFire)/speed` and assert it is at least a floor. Roughly 0.4–0.6 s is common design folklore; I found no authoritative number (see Gaps).
- Danger-zone shapes should be generated from the same `EmitterDef`/hitbox data that does the damage. One source of truth means the visual can't drift from the hitbox.
- Phase scaling should shrink `Recovery`/`Cooldown` before it shrinks telegraph `Duration`, following Unity's "don't make attacks harder to read".

### Gaps
- No sourced industry figure for minimum telegraph or reaction time (human simple reaction time is ~200–250 ms in general literature, but I did not fetch a source in this session).

## 4. Attack selection: weighted random, no-repeat, decks, cooldowns, conditions, seeded RNG for deterministic replays

### Takeaway
Bosses in the wild use condition-filtered pools (distance, HP, phase) with some randomness, plus cooldowns/timers to space attacks. Godot's `RandomNumberGenerator` (PCG32) supports `seed`, saveable/restorable `state`, and `rand_weighted`. Veilbound already has a hashed named-stream system (`RunRng.Stream(name)`), but its bosses currently bypass it with global `GD.Randf()`. That is a real determinism hole for seeded runs and the Daily Rite.

### Cited Findings
- FireFight's selection: shuffle attacks (Random Selector), filter by per-attack criteria (distance chart, HP for Heal), take the first eligible. A timer decorator spaces attacks out — [Game Developer: Olivier](https://www.gamedeveloper.com/programming/using-behavior-trees-to-create-retro-boss-ai)
- Random-pattern bosses choose from authored pools with HP/proximity conditions, and cooldowns are a key difficulty lever — [Game Developer: Bycer](https://www.gamedeveloper.com/design/the-evolution-of-boss-designs-in-video-games)
- Godot `RandomNumberGenerator` — [Godot docs: RandomNumberGenerator (4.8 page)](https://docs.godotengine.org/en/stable/classes/class_randomnumbergenerator.html):
  - It "currently uses PCG32", but the algorithm "is an implementation detail and should not be depended upon".
  - `seed` gives a reproducible sequence, but there is **no avalanche effect**, so similar seeds produce similar streams. Hash external seeds first.
  - `state` can be saved and restored to replay values. Set `seed` before assigning a saved `state`, and never set `state` to arbitrary values.
  - `rand_weighted(weights)` returns an index weighted by relative likelihood. A weight of 0 is never chosen. An empty array or a negative weight prints an error and returns -1.
  - No statement about cross-platform determinism.
- Veilbound's `RunRng` already hashes per-stream seeds with FNV-1a (`Seed = Fnv1a(Seed, name)`), which matches the "hash your seeds" advice — [repo scripts/systems/RunRng.cs](C:/Users/nsarh/source/repos/CrashOut/Netrlx-star/Veilbound/scripts/systems/RunRng.cs)
- Boss code uses global `GD.Randf()`/`GD.RandRange()` for attack choice, ring-gap placement, spiral direction and teleport points — [repo scripts/bosses](C:/Users/nsarh/source/repos/CrashOut/Netrlx-star/Veilbound/scripts/bosses)

### Inferences
- **Selector algorithm (inference, standard practice):**
  1. Filter the pool by conditions (phase, HP band, distance band, not on cooldown).
  2. Weight each candidate: base weight × a decay for recent use (e.g. ×0 for the last attack, ×0.5 for the one before), which gives no immediate repeats without being fully predictable.
  3. Choose with `rng.RandWeighted(weights)`, or a C# cumulative-sum loop over `rng.Randf()` for full control.
  4. Fall back to a guaranteed "basic" attack if nothing qualifies (Olivier's worst case: all fail).

  An **attack deck** (shuffle bag: shuffle N cards, draw without replacement, reshuffle when empty) guarantees variety over a cycle. It suits phases with 3–5 attacks.
- **Determinism (inference):**
  - Give each boss its own stream, e.g. `RunRng.Stream($"boss:{bossId}:floor{n}")`, created at fight start. Route *every* random call in boss and attack code through an injected `RandomNumberGenerator` (or a thin `IRng` wrapper), and ban `GD.Randf` in `scripts/bosses`. A test or a grep check can enforce the ban.
  - Seeding at fight start, rather than drawing from the run stream, also keeps the boss sequence from depending on how many rolls happened earlier in the floor.
  - The boss's choices will still depend on player position (distance conditions, aimed shots), so replays are identical only if player inputs replay too. That is expected, and it still makes Daily Rite runs fair because everyone faces the same RNG stream.
- Because Godot says PCG32 is an implementation detail and gives no cross-platform guarantee, a tiny self-implemented C# PRNG (e.g. xorshift/PCG, ~15 lines) is the safest choice if exact cross-version replay ever matters. It is also trivially usable in pure unit tests without the Godot runtime. `RandomNumberGenerator` is a GodotObject, so tests that use it need the engine (see section 6).
- Cooldowns should be per-attack (`AttackDef.Cooldown`) plus a global inter-attack gap scaled by phase and difficulty (`DifficultyScaler` already provides projectile speed multipliers per floor/mode).

### Gaps
- No primary developer source found describing shuffle-bag or no-repeat weighting in a specific shipped boss, although it is widespread practice. The version that introduced `rand_weighted` was not verified (I believe 4.3, unconfirmed).

## 5. Performance for many projectiles in Godot 4 (pooling, Area2D vs servers, MultiMesh, counts, C# GC)

### Takeaway
A node per bullet (Area2D + Sprite2D + scripts) is the main cost. Community reports put naive node bullets at roughly 150–400 on weak hardware. Data-array bullets with server-side shapes and batched drawing reach thousands. For a twin-stick roguelite whose bosses fire tens to low hundreds of bullets at once, **pooling the existing `EnemyProjectile` nodes plus collision-layer hygiene is probably enough**. Moving to a C# bullet manager (struct array + distance checks or PhysicsServer2D shapes + one draw pass or MultiMesh) is the upgrade path if profiling shows a need.

### Cited Findings
- Official servers guide (4.8 page): the scene system is slower, can't be multithreaded and uses more memory than direct server calls, but use servers only after other optimisations, e.g. "tens of thousands of instances" per frame. RIDs must be freed manually and do not keep resources alive. Create a canvas item with `RenderingServer.canvas_item_create()`. Primitives can't be edited (clear and re-add), but transforms can. Call `canvas_item_reset_physics_interpolation()` on the first frame. **Avoid server getters that return values**: they force the asynchronous servers to sync and can severely hurt performance — [Godot docs: Optimization using Servers](https://docs.godotengine.org/en/stable/tutorials/performance/using_servers.html)
- MultiMeshInstance2D draws a MultiMesh in 2D. It can be faster than many Sprite2D nodes with large transparent areas (less fill rate, more vertex work). Its `texture` is used with the default CanvasItemMaterial. The class page lists no Compatibility-renderer limitation — [Godot docs: MultiMeshInstance2D](https://docs.godotengine.org/en/stable/classes/class_multimeshinstance2d.html)
- Worldeater devlog: bullets as plain data objects in an array. One Area holds a circle shape per bullet (`circle_shape_create` + `area_add_shape`), moved with `area_set_shape_transform`, and the bullets are drawn in one `_draw()` loop with `draw_texture`. A naive node version (20 bullets every 0.1 s) reached ~230 ms per physics step. A commenter reported ~**240 FPS with 2.5k bullets** on an integrated GPU in compatibility mode (previously <80 FPS). The original is Godot 3. The author's Godot 4 port reportedly uses one Area per bullet moved by transform instead — [itch.io devlog](https://worldeater-dev.itch.io/bittersweet-birthday/devlog/210789/howto-drawing-a-metric-ton-of-bullets-in-godot)
- Godot forum (Godot 4.3, Compatibility, Android) — [Godot forum: Bullet Hell Optimization](https://forum.godotengine.org/t/bullet-hell-optimization/129732):
  - Area2D + per-bullet Animation/Sprite/Particle nodes peaked at ~**160 bullets**.
  - Pooled, hidden-on-despawn Sprite2D with distance-squared checks in a manager reached ~**300–400**, and ~**400–500 at 60 FPS** in a collision-only script.
  - A naive PhysicsServer attempt caused multiple hits per frame and tanked at ~100 (an implementation problem, not the API itself).
  - Advice from replies: profile, don't guess. Don't mix per-bullet scripts with a manager loop. Avoid node create/destroy churn. Nest checks (skip hurt if graze fails). Use native collision with layered shapes. The official `bullet_shower` demo was pointed to.
- Forum post on collision pairs: as few as ~100 close collision shapes can tank performance, and tightening layers/masks can cut collision pairs by 2–4× or more — [Godot forum: Collision Pairs](https://forum.godotengine.org/t/collision-pairs-optimizing-performance-of-bullet-hell-enemy-hell-games/35027)
- BulletUpHell recommends ≤1500 bullets (2000 possible) — [GitHub](https://github.com/Dark-Peace/BulletUpHell)
- C# in Godot: most `GodotObject` property access is a native interop call, so cache values in locals. Passing `string`/arrays to the API marshals ("comparatively pricey"). Implicit `string → StringName/NodePath` costs interop and allocations, so use the generated `PropertyName`/`MethodName`/`SignalName`. Profile with dotTrace/dotMemory or Visual Studio — [Godot docs: C# basics](https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/c_sharp_basics.html)

### Inferences
- **Step 1 (cheap, inference):** pool `EnemyProjectile`, since `Instantiate()` per shot plus `QueueFree` is the churn the forum flags. Pre-instantiate N (e.g. 256) per boss fight and recycle them by hiding, disabling monitoring and moving them off-screen. Also check that enemy-projectile layers only mask the player and walls, not each other.
- **Step 2 (if profiling shows a need, inference):** a C# `BulletManager` node with `struct Bullet { Vector2 Pos, Vel; float AngVel, Accel, Life; byte Kind; }` in a preallocated array (no per-bullet objects, zero GC per frame).
  - Collision: player-vs-bullet circle checks in C# (one player, so O(n) is trivial for under a few thousand bullets) plus a wall check. Use a spatial hash only if player bullets must hit enemy bullets.
  - Rendering: one `MultiMeshInstance2D` (set `InstanceCount` once, update `VisibleInstanceCount` and the transforms, or bulk-set the buffer each frame), or one `_Draw` pass. Avoid server getters.
- For C#, the main GC traps are LINQ, lambdas capturing locals, `string` concatenation for names, and `new List<>` per attack in hot paths. Precompute emitter angle tables at attack start.
- Rough target (inference): a twin-stick roguelite with readable patterns rarely needs more than ~200–400 simultaneous boss bullets. The ~150–400 node-bullet ceilings above were measured on Android, so desktop headroom with pooling is likely much higher, but measure on the lowest-spec target machine.

### Gaps
- No authoritative Godot 4.x desktop benchmark comparing Area2D-per-bullet vs PhysicsServer2D vs C# manual checks was found. MultiMesh 2D behaviour specific to the Compatibility renderer in 4.7 wasn't confirmed (the docs list no limitation). No C#-specific bullet benchmark found.

## 6. Testability: pure pattern math, headless fights with a bot, fixed seeds, fairness checks, beatability/TTK benchmarks

### Takeaway
GdUnit4 (with the gdUnit4Net C# API) can load scenes and simulate frames from C# tests, but the biggest win is architectural. If pattern math, attack selection and the attack runner are plain C# with an injected RNG and an explicit `Tick(dt)`, most fairness and determinism properties can be checked in fast unit tests without a scene. A thin headless scene test with a scripted dodge bot then covers integration and rough time-to-kill.

### Cited Findings
- GdUnit4 is an embedded test framework for Godot 4. C# support comes via the `gdUnit4.api` NuGet package with a VS Test Platform adapter (Visual Studio, VS Code, Rider). Results can be exported as JUnit XML, and a CI action exists — [GitHub MikeSchulze/gdUnit4](https://github.com/MikeSchulze/gdUnit4); [NuGet gdUnit4.api](https://www.nuget.org/packages/gdunit4.api)
- The Scene Runner simulates input events and "scene processing over a certain number of frames". In C#: `ISceneRunner.Load("res://…")`, `await runner.SimulateFrames(60)` (optional per-frame delay). One runner per scene — [GdUnit4 Scene Runner docs](https://mikeschulze.github.io/gdUnit4/advanced_testing/sceneRunner)
- Tests marked `[RequireGodotRuntime]` are skipped if the binary does not support C#. In other words, tests that don't need the engine can run as plain .NET tests — [NuGet gdUnit4.api](https://www.nuget.org/packages/gdUnit4.api/)
- Godot RNG `state` can be saved and restored to reproduce sequences — [Godot docs: RandomNumberGenerator](https://docs.godotengine.org/en/stable/classes/class_randomnumbergenerator.html)
- Olivier's critique: BT-embedded attacks were hard to test in isolation, while criteria-driven leaves let him "test attacks in isolation by modifying their criteria" — [Game Developer](https://www.gamedeveloper.com/programming/using-behavior-trees-to-create-retro-boss-ai)
- Veilbound already has an in-repo test setup (commit "test: proc guard, bounce and boomerang checks; export script that exits" and "Phase 8 … tests in repo") — repo git log

### Inferences
- **Layer the tests (inference):**
  1. **Pure unit tests (no Godot runtime).** `PatternMath.Expand(EmitterDef, origin, aimAngle) → BulletSpawn[]`. Assert counts, angular spacing, gap positions and speeds.
     - Ring-gap fairness: for every ring, the largest angular gap θ at the radius where the player meets it must satisfy `2·r·sin(θ/2) ≥ playerHitboxDiameter + margin`. Check this at the slowest player speed and at the radius where the ring first overlaps the arena edge or player.
     - Spiral/sequence: assert that no two consecutive rings close the gap faster than the player can move. Gap angular drift × radius ÷ time between rings must be at most player speed.
  2. **Selector tests.** With a fixed seed, run 10,000 selections and assert: no immediate repeats (if required), observed frequencies within tolerance of the weights, and only eligible attacks chosen per phase/HP/distance. The same seed must give the same sequence (a golden list).
  3. **Runner timing tests.** Tick an `AttackRunner` with dt = 1/60. Assert the first damaging spawn happens no earlier than `Telegraph.Duration`, and that `Telegraph.Duration + minTravelTime ≥ MinReactionTime` for every `AttackDef` in every phase, including after difficulty scaling (`DifficultyScaler` speed multipliers).
  4. **Headless integration (GdUnit4 Scene Runner, or the project's existing headless runner).** Load an arena with the boss, a scripted bot player and a fixed seed. Run N simulated seconds.
     - Bot options: (a) a stand-still bot, which measures the damage-per-second ceiling; (b) a greedy dodge bot that samples 8–16 move directions each tick, simulates current bullets forward 0.3–0.5 s and picks the safest direction while firing at the boss.
     - Record time-to-kill, damage taken, and whether the fight completes. Assert TTK sits inside a band per difficulty, and that the dodge bot survives at least X% of seeds. These are regression alarms, not proof of fairness.
- Run the boss in `_PhysicsProcess` with fixed dt. Do not use `SceneTreeTimer` or wall-clock time in attack logic, because headless runs at uncapped speed will diverge from timers. Putting all randomness through the injected stream is what makes integration runs reproducible per seed.
- A cheap static guard: a test that greps `scripts/bosses/**/*.cs` for `GD.Randf`/`GD.RandRange`/`GD.Randi` and fails, which keeps the determinism rule from regressing.

### Gaps
- I found no published source describing automated fairness verification (gap fits hitbox, minimum reaction time) or bot-driven beatability testing for bullet-hell bosses specifically. The approach above is inference from general testing practice.
- The exact command-line invocation for running gdUnit4Net C# tests headlessly under Godot 4.7 was not confirmed from docs in this session.
