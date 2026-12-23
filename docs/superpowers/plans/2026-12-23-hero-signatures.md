# Hero signatures: plan

**Goal:** with the words hidden, a player knows by eye or by ear that a power went off, and whose.
**Spec:** `docs/superpowers/specs/2026-12-23-hero-signatures-design.md`, approved by the user on 2026-12-23 ("Build it").
**How:** powers announce `GameEvents.PowerStruck(PowerHit)`. `PowerSigns` keeps the 0.5 s limit, holds the short pictures as plain data and plays
`HeroElement.PowerSfx`; `SignatureArt` draws them. Built in the session, one commit per hero, one independent review at the end.

## Limits that hold for every task
- No change to damage, counts, reach, timing or the draws of the shared random generator.
- Under enemy bullets (z 10) and warnings; no gold, violet, red or pink; gone within 0.3 s; no sound rises or rings above 1 kHz.
- A sign stands almost complete in its first frame: a hit pause shows that frame for up to 60 ms.

## Task 1: shared part and the Bladesmith
Files: new `PowerSigns.cs`, `SignatureArt.cs`, `test_hero_signatures.gd`; `GameEvents.cs`, `HeroElement.cs`, `HeroSounds.cs`, `AudioManager.cs`,
`SoundMix.cs`, `StatusEffectManager.cs`, `CombatPipeline.cs`, `FloatingCombatText.cs`, `Game.cs`, `run_tests.ps1`.
- [x] Test: own shape and sound in the frame of the hit, one full signature per 0.5 s, gone in 0.3 s, relic Ruptures have none, words over the head

## Task 2: one commit each for the other seven
- [x] Bright Star, fireball, Icebreak, Wisp, Grounding with the arc, Toll (three falling tones, words apart), Reckoning
- [x] Test: the eight sounds keep the limits, differ from each other and from protected sounds, and are heard over a heavy hit

## Task 3: "the next one counts"
- [x] Test: signs on foes follow the counts, at most four, only the right hero and form; the tick is heard once; pieces gather in 0.15 s

## Task 4: the Sundered's change of form
- [x] Test: a sign and a sound each way, it follows the hero, the dash is unchanged

## Task 5: proof
- [x] Pictures before and after in colour and grey; boss fights and wave of eight; frame time and draw calls; independent review
- [x] Full run `-Heavy -Cloud`, build, page with buttons for the user, vault, push

## Most likely to bite
- Two coins land in the same frame: `PlaySfx` drops the second sound (25 ms rule).
- A foe that dies from the hit that sets off its power, or is freed while its sign is shown.
- A loaded run whose next attack is already the big one: the sign shows, the tick stays silent.

## Measured
- 48 boss fights (8 heroes, 3 bosses, 2 seeds) are identical before and after. Wave of eight: no change beyond chance (3 trials a hero).
- Frame time with powers going off all the time: 0.02 ms (Ruptures) and 0.14 ms (Grounding) more, one draw call more.
- One review with a second reader: everything it confirmed is fixed, the worst that an Icebreak that kills showed no sign.
- The full run found textures left at exit. The gap was old, the new sounds made it show (0 of 48 runs before, 36 of 48 after); fixed, 0 of 64.
- The guessing test (6 of 8) waits for the user.
