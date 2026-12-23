# Comfort and proof: plan

**Goal:** nothing freezes the first time it is seen, anyone can calm the picture down, and both are proven by tests.
**Spec:** `docs/superpowers/specs/2026-12-23-comfort-and-proof-design.md`, approved by the user on 2026-12-23 ("Build it"); the user took the
comparison of two builds out.
**How:** `EffectWarmup` draws one sample of every shader program behind the dark screen of the launch, paints pictures in small bites in the
menu and compiles the game's code ahead on a thread of its own. Built in the session, one independent review at the end.

## Measured first
- Through ANGLE each lit program takes 1.0 to 1.4 s, once for each PC. They were built in the middle of fights: bomb, first relic, shop, Weaver.
- On the normal path the rest was the game's own code at its first call (the first room took 34 ms, later ones 4 to 8 ms).
- Material that ignores the light still has a second program where a lamp reaches it. A tour that lists the shader cache found that one.
- Four games at once slow each other's drawing: frame times count only when one game runs alone.

## Tasks, each with its test
- [x] Runner: `-Window`, start arguments and kept profile for a suite, one repeat, a desktop of its own that nobody sees (`run_hidden.ps1`), no sound
- [x] `test_first_use.gd`: every hero, enemy, item, room and boss once, on both ways of drawing; second launch
- [x] Preparing at launch: `EffectWarmup.cs`, `ScreenFader.cs`; keys do nothing until it is done; line and bar only where it takes long
- [x] "Hit Effects" and "Calm Picture": `SettingsManager`, `SettingsMenu`, `GraphicsQuality.FewerPieces`
- [x] `test_flashes.gd`: the counter must first find a made-up picture that breaks the rule
- [x] Weaker repeated flashes: one full flash per foe in 0.35 s, and a word that still stands isn't written again
- [x] Review, full run, vault, build
- [x] Freeze tests (10 of 10) and drawing time (0.68 ms a frame, 0.62 before all effects work). The slow frames were vsync on the hidden desktop
  (a mistake in the test) and memory cleanups (a real one, fixed), not the game running beside it
