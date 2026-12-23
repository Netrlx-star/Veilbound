# Movement with body: plan

**Goal:** the strike is seen in the frame it happens, and every figure looks as if it uses force.
**Spec:** `docs/superpowers/specs/2026-12-22-movement-with-body-design.md`, approved by the user on 2026-12-22 with step 3 ("Build with both").
**How:** poses are data in `assets/art_manifest.json` (`frames`, `hold`, `offsetY` are new). `ActorVisual` plays them, `BodyMotion` owns the
picture's offset, tilt and squash, dust goes through `GameEvents` to `HitEffects`. Built in the session, one review at the end.

## Limits that hold for every task
- No change to damage, reach, attack rate, speed, shot times or the draws of the shared random generator.
- Collision shapes and the point a shot starts from never move with the picture. Without the private art nothing breaks.
- Dust is dull and lies under the figures. Tilt at most 5 degrees, idle motion at most one art pixel (2 units).

## Task 1: heroes
Files: `ArtLibrary.cs`, `ActorVisual.cs`, new `BodyMotion.cs`, `PlayerController.cs`, `SwordSlashArc.cs`, `HitEffects.cs`, `GameEvents.cs`,
manifest, new `tests/game/test_body_motion.gd`.
- [x] Test: strike column at once for all eight heroes and the body form; the swing ends within 85% of the interval, also at twice the rate
- [x] Test: two swings differ, same hit area, order starts again after 0.6 s; dash pose as long as the dash; charge pose after 0.15 s
- [x] Test: recoil 3 units (fireball 4) and back within 0.1 s, body and spawn point unmoved; hurt breaks a swing; dust for steps and dash
- [x] Build; all pass; commit

## Task 2: enemies
Files: `BaseEnemy.cs`, the six enemies, manifest, the same test.
- [x] Confirm the Turret's glow in a picture before fixing it
- [x] Test: hover, lean, dust, recoil, Turret squeeze, appearing; frozen foes don't bob; everything returns to rest; same draws
- [x] Build; all pass; commit

## Task 3: fairer moments, one commit each
- [x] Shooter: `ShooterWarn` 0.3 s before each shot, shot times unchanged, hits don't break the picture
- [x] No contact damage in the first 0.5 s of a room, none of the enemies' first shots falls into it

## Task 4: proof
- [x] Pictures before and after, looked at; independent review, each real fault with a test; full run `-Heavy -Cloud`
- [x] Wave of eight, boss medians, frame time; vault, build, push; then the user's play session

## Most likely to bite
- A light hit during a heavy hold must not start the picture again (`SpeedScale`).
- The Sundered swaps its figure at the start of a dash: pose and motion must follow.
- Attack held down while a dash starts; hurt during a charge; death during any of them.
- A foe that dies while it hovers, leans or arrives.
- Room entry clears effects: dust of arriving enemies must come after that.
