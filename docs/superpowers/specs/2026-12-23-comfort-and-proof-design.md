# Comfort and proof: design of phase 7

Status: waits for approval. The user asked for it on 2026-12-23, after phase 6.
Background: `reports/Veilbound effects and game feel.md` (phase 7). This is the last phase of that plan.

## Measured first (2026-12-23, Radeon RX 6800, in a window)

**First use.** The slowest single frame, with Godot's shader cache empty, against the second time in the same game:

| Moment | Normal path, first | ANGLE, first | ANGLE, second time |
|---|---|---|---|
| First run starts | 0.4 to 0.6 s | **4.0 to 4.8 s** | 0.13 s |
| First phase change, each of the three bosses | 0.02 s | **0.95 to 1.15 s** | 0.007 s |
| The Weaver appears | 0.05 s | **1.04 to 1.23 s** | 0.013 s |
| First fight, first blows | 0.07 s | 0.04 to 0.06 s | 0.01 s |

ANGLE is the second way to draw, over Direct3D 11. Godot uses it by itself on some older graphics chips. The freezes come once for each PC: after a
restart of the game they are gone (0.38 s and 0.02 s), because the finished shaders are kept on disk. A new player on such a PC meets
them in the very first boss fight, without seeing what hit them.

**Flashes.** The web standard WCAG 2.2 allows more than three flashes a second only on a small area, 21,824 px of the screen at a time. Three heroes
in a room fight, and two of them against all three bosses in every phase, kills included: the worst moment has 14,336 px, **66% of the limit**. The
counter was tried on made-up pictures first: it reports 5 flashes a second on a large square, and accepts 2 a second. Not measured: a full build with
many relics, bombs, the settings "Reduced" and "Off".

**Settings.** Shake, flashes, boss numbers and the heartbeat already have a row. "Low Graphics" halves the pieces of an effect, but also takes the torches
and shadows away, and leaves out some parts of a power's sign. Whoever only wants a calmer picture has no switch.

## Goal

Nobody loses a fight to a freeze, everybody can calm the picture, and there is evidence that the seven phases made the game better.

**Not in this part:** new effects, balance, tests on an old school laptop (the user is not worried about those), thesis text.
**It fails if** a warning gets weaker, if the game starts noticeably later on a normal PC, or if boss fights change.

## Approaches for the freezes

| | Trade-off |
|---|---|
| **A. Draw everything once at the first start, with a progress bar (recommended)** | About 6 s once on an ANGLE PC, hardly noticed elsewhere. Nothing can freeze later |
| B. Prepare quietly while the menu is open | No waiting screen, but the menu stutters, and whoever presses Play quickly still gets the freeze |
| C. Prepare each boss when its floor begins | Short waits, but in every run, and the 4 s at the first run stay |

## Step 1: no freezes

- Behind the dark screen at launch, the game draws one small sample of every kind of drawing it uses: the lit and unlit figures, light, shadows, glow,
  particles, the colour grade, the dark edge. The list is a table of material, way of drawing (picture, triangle, line and shape, particles,
  panel) and lit or unlit. All samples lie inside the picture and are not see-through, because Godot skips what is off screen. A real light touches them, one of them with a
  shadow, also when Low Graphics is on.
- Several samples share a frame while that is quick. After a frame of more than 50 ms it goes on one at a time, so the window stays alive.
- The pictures that are painted by code at first use (worn armour, broken wing, eclipse, smoke) are made here too, spread over frames.
- Only when more than half a second went into slow frames, a line and a bar appear: "Preparing effects (only the first time)". On a PC that has done it before,
  or on the normal path, the player sees neither.
- **Keys and gamepad do nothing until it is finished.** The menu is already awake behind the dark screen, and "Continue" has the focus: Enter would start the run.
- It makes no sound, starts no run, saves nothing, and takes nothing from `RunRng` or `BossRng`. If a sample fails, the game starts anyway. Without
  a window (the normal tests) it is skipped.
- First task: find the cause of every frame over 33 ms on both paths: shader, painting a picture, first run of code, or building a room. So far only the
  moments are known. The 0.07 s of the first fight is there on the normal path too, so it is probably not a shader.

**Limits:** with an empty cache, on both paths, no frame over 33 ms from the first room to the last boss's kill. The start of a run and a change of
floor don't count; walking into a new room does. From the second launch on, at most 0.2 s later on a normal PC. After preparing, a run through all three bosses
adds nothing to the shader cache: that proves the list is complete.

## Step 2: one new setting, "Hit Effects: Full / Fewer"

- "Fewer" halves the decorative pieces: sparks, dust, splinters, smoke, the bursts of the boss kill. The code gets a second question,
  `FewerPieces`, true with Low Graphics or with "Fewer". Low Graphics itself stays exactly as it is.

| Moves to `FewerPieces` | Stays with Low Graphics only |
|---|---|
| Pieces per hit (`HitEffects.Few`), step dust, dash trail | Torches, shadows, room colour, the fireball's light |
| Pieces and smoke of an element, side rays of a sign | Bright layers and the shape of a power's main sign |
| Bursts of a phase change and a kill, crumbs left on the floor | How many sparks can exist at once |

- It never removes a warning, a bullet, the gold flash, a power's main sign or a status colour. Full is the default. The row sits under
  "Screen Flashes".
- A row "Calm picture" with a button sets shake 30%, flashes Reduced, effects Fewer in one press. Each can still be changed alone.
- The low-health pulse from the report exists since phase 5 and stays as it is.

## Step 3: a flash counter among the tests

- The measuring script of today becomes two suites that need a window: `test_flashes` and `test_first_use`. The runner starts them with a new switch
  `-Window`, because the normal suites draw no pictures. They run alone, after the others, so that nothing else slows them down, and without sound
  (`--audio-driver Dummy`), as the user asked.
- The runner needs three more things for that: extra start arguments for a suite (ANGLE), no fixed frame rate for `test_first_use`, and a second start that keeps
  the profile, to check that no bar appears then.
- `test_flashes` plays three heroes, three bosses with their kills, a bomb among eight foes, and one full build with fast attacks, at "Full" and "Reduced". Red
  flashes are counted on their own.
- Limit: 80% of the allowed area in any second. If the full build goes over it, repeated hit flashes on the same foe get weaker, not fewer
  hits. The counter first has to find a made-up picture that breaks the rule, or its result doesn't count.
- The game is never called "safe for epilepsy", in no text.

## Step 4: proof with people

- **Two builds, "A" and "B":** today's game, and the one from before the effects work (`d232fa5`). Neither name says which is which. Both have their
  own save folder, no accounts and no cloud, so nothing reaches a real save or the live server.
- **That doesn't come by itself.** An exported game uses the real save folder and the live server, also when the address is left empty. So both are built in throw-away folders
  outside the repo, from commits (not from the user's open changes), with the same small patch that never goes to `main`: a dead address
  (`http://127.0.0.1:1`) in `cloud_config.json`, their own save folder, no sign-in window, a fixed hero, and one fixed seed for every run, also after a death.
- The private art is copied into both folders. Without it the old game would show drawn stand-ins, and people would compare the art.
- **Checked before anyone gets them:** only their own save folder appears, nothing leaves the PC, a picture of each shows the same art, and the seed
  gives the same first floor with a boss room in both.
- **What a tester does:** ten minutes with each, same hero, same seed; half of them start with A, half with B. Afterwards a page with six questions: What killed
  you? Did you see it coming? What covered something important? What tired your eyes? Which one hits harder? Which one would you play on?
- The page `tools/compare/questions.html` (copied to `build/compare/`, which is not in git) works offline, asks for no name, and gives a line of text to copy. A small script turns the lines into a table.
- **An honest limit:** the old build also has the old coins, music and Shooter. The test compares two versions of the game, not only effects, and with 5 to 10
  people it shows a tendency, no proof.
- The user finds the testers. Phase 7 counts as built when builds, page and script are ready; the answers can come later.

## Step 5: the closing numbers

- Drawing time per frame, old against today's build, in the wave of eight and in each boss fight: at most 1 ms more on average.
- One line of evidence each in `vault/05_Diploma_Thesis.md`. No thesis text.

## Checks

| What | How |
|---|---|
| Freezes | `test_first_use` with an empty cache, on the normal path and on ANGLE. Without step 1 it has to fail on ANGLE |
| Flashes | `test_flashes`; the pictures it judged are looked at once |
| Setting | Saved, loaded, applied at once; the warnings are the same picture with Full and Fewer |
| Boss fights | 48 fights before and after are identical |
| Everything | Full run with `-Heavy`, `-Cloud` and `-Window`, then a new build |

## Order and commits

1. The two measuring suites and `-Window`
2. Preparing the effects at launch
3. "Hit Effects" and "Calm picture"
4. Weaker repeated flashes, only if step 3 of this design finds a reason
5. Builds A and B, the page, the script
6. Closing numbers, vault, build

## Uncertain

- No PC with an old chip was measured. ANGLE on a fast PC shows that the freezes exist; on an old one they are probably longer.
- Flashes with many relics or bombs are not known yet; step 3 measures them.
- Graphics drivers keep a cache of their own that wasn't deleted. A PC that has never seen the game could be slower on the normal path too.
