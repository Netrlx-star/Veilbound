# Movement with body: design of phase 3

Status: approved by the user on 2026-12-22, with step 3.
Background: `reports/Veilbound effects and game feel.md` (phase 3). Phases 0 to 2 are built (`2026-12-22-hit-weight-design.md`).
The numbers are starting points, to be tuned by eye.

## Why

Hits now have weight, but the bodies that deal them don't. Looking at the sheets and the code showed one clear fault:
**the picture of an attack comes later than the attack.** The blade hurts at once, but the figure first shows its wind-up.

| Hero | Strike is seen after | Attacks every |
|---|---|---|
| Wanderer | 100 ms | 360 ms |
| Bladesmith | 115 ms; the swing (308 ms) is cut off by the next one | 300 ms |
| Pyre Acolyte | 125 ms | 450 ms |
| Vow-Keeper | 154 ms | 320 ms |
| Mummer | 56 ms | random |
| Stormcantor | 111 ms | 280 ms |
| Tithe Warden | 154 ms | 340 ms |
| Sundered, soul / body | 167 / 154 ms | 400 ms |

(Calculated from the art manifest and the drawn strike frame. Rates without relics.)

**Goal:** the strike is seen in the frame it happens, and every figure looks as if it uses force.

**Not in this part:** powers and their sounds (phase 4), music and rooms (5), bosses (6). No change to damage, reach, attack rate,
hero speed or the way enemies move. No new full-screen effect, no camera change, no downloads.

**It fails if** a body that collides moves with its picture, a warning gets harder to see, the same seed gives another run, or
the pictures look nervous after ten minutes.

## Approaches

| | Trade-off |
|---|---|
| **A. Retime the sheets we have, add small moves in code (recommended)** | Every hero gains at once; poses are limited to what the packs draw |
| B. Moves in code only (stretch, tilt) | Works without the packs; the late strike stays |
| C. New drawn frames | Best look; needs an artist or more packs, for eight heroes |

## Step 1: heroes strike at once

1. **Start on the strike.** Each attack begins on its strike frame, holds the end pose, then returns. The whole takes at most 85% of
   the hero's present attack interval, so fast relics never cut it off. Strike 50 ms, hold 100-150 ms, return 50 ms. The art
   manifest gets a length per frame (`hold`); it stays plain data.
2. **Second swing.** Blade heroes alternate: Vow-Keeper a thrust (`Attack 3`), the Sundered's body an upward cut (`Attack_3`), the
   Tithe Warden a wide swing (`Attack_1`), the Mummer a push of foxfire (`Attack_2`). The Bladesmith has no spare sheet: his swing plays backwards as a backhand. The drawn
   slash runs the other way too. The area that hurts is the same. After 0.6 s without an attack the first swing comes again.
3. **Recoil for ranged heroes.** The figure jumps 3 units against the shot and is back within 100 ms, squashed 0.92/1.08. Fireball: 4
   units. The body that collides doesn't move, and the shot starts where it does today.
4. **Charge pose.** While the Pyre Acolyte charges, the raised hand with the flame (`Fireball.png`) is held. Tapping stays quick:
   the pose starts after 0.15 s of holding.
5. **Dash pose.** One held frame for the length of the dash: the leap from the unused `Jump` sheet, or the widest running step where
   there is none or it looks wrong. Chosen by eye, hero by hero.
6. **Dust.** Two grey-brown puffs behind every second step while running, six at the start of a dash. Drawn by the present layer
   for short pieces. None for steps on Low graphics.

Being hurt and dying always win over these poses. Without the private art, recoil, squash, dust and the reversed slash still work.

## Step 2: enemies move by their kind

| Enemy | Movement (picture only) | Attack |
|---|---|---|
| Slime | hop as today, 4 bits of dust on landing | - |
| Fly | hovers by at most 2 units, each in its own rhythm | - |
| Chaser | leans up to 3 degrees into its walk | contact swing starts on the strike |
| Charger | dust with each step; leans 5 degrees and trails dust in the charge | its warning stays as it is |
| Shooter | leans up to 3 degrees | picture jumps back 4 units when it fires, starting on the strike |
| Turret | none, it is stone | shrinks to 0.94 while the eye glows, springs to 1.08 when it fires |

- One small class (`BodyMotion`) owns the picture's offset, tilt and squash. The jump of an enemy that is hit goes through
  it, so two effects never fight over one value. Rhythms come from a generator of its own.
- A frozen or held enemy doesn't bob. Bosses are left out.
- **Appearing.** When a room loads, each enemy drops into place: 1.2 times as high and 0.8 as wide, normal after 0.2 s, with a ring of
  dust. It is fully visible from the first frame, because it is dangerous from the first frame.
- **Repairs on the way:** the Turret's warning glow could not be seen with the pack art, because it was set on the hidden drawn
  sprite (confirmed in pictures); it moves to the art itself. Enemies also looked the wrong way: the packs' rows were mixed up.

## Step 3, only with a separate yes: two fairer moments

Both change the game itself, so they come last, as commits of their own that can be taken back alone.

1. **The Shooter warns.** 0.3 s before a shot it raises its arm (hits no longer interrupt that picture) and makes a quiet sound. It still
   fires at the same moments, in the same direction as today. The player only learns of it earlier.
2. **A harmless moment at the door.** For 0.5 s after the hero enters, enemies move but can't hurt, and nobody shoots. Enemies appear
   anywhere in the room today: by my calculation one touches or nearly touches the hero (within 40 units) in about 2 to 4% of rooms
   with 4 to 8 enemies, and stands within 100 units in 12 to 22%. Where they appear stays the same, so seeds stay the same.

**Recommended: both.** Damage taken may fall a little; the wave of eight shows how much.

## Limits

Tilt at most 5 degrees. Idle motion at most one art pixel. Pieces are dull, never gold, violet, red or pink, and lie under bullets
and warnings. At most 0.3 ms more per frame in a full room and 10 more draw calls.

## How it is checked

Tests first, in a new suite `test_body_motion`:

- Every hero shows the strike frame in the frame the attack starts, and the swing ends before the next one, also at twice the rate.
- Two swings in a row differ, their hit areas don't. The pause resets the order.
- Recoil, squash, tilt and appearing never move a body, a collision shape or the point a shot starts from, and return to rest exactly.
- Hurt breaks a swing; death breaks everything. Ten hits during a hop leave the right size.
- The charge pose starts after 0.15 s and ends with the release. The dash pose lasts as long as the dash, also for the Sundered.
- Same seed, same enemy draws, with and without movement. Everything passes once with and once without the private art.
- With step 3: the times of shots are unchanged; contact in the first 0.5 s doesn't hurt, after it does.

Then pictures before and after for each hero and enemy, frame time in a full room, the wave of eight before and after, one independent
review, and the full run with `-Heavy` and `-Cloud`. Steps are committed one after the other, one commit per change.

## Open

The long play session for phases 1 and 2 hasn't happened yet. If it changes the weight table, this part isn't affected: it only
moves pictures. **After phase 3 the play session comes before phase 4.**
