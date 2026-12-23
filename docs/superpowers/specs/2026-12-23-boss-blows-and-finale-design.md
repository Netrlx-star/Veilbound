# Boss blows and the big show: design of phase 6

Status: approved and built 2026-12-23. The user asked for it on 2026-12-23, after phase 5.
Background: `reports/Veilbound effects and game feel.md` (phase 6). The numbers are starting points, to be tuned by eye and ear.

## Why

- **Bosses borrow their sounds.** The Goliath's fist, the Weaver's threads and the Sovereign's sweep all play the hero's sword sound. Cinder
  blasts, every bullet pattern and the crash into a wall make no sound at all.
- **A phase change passes quickly:** a ring, a banner, one tone. Afterwards the boss looks almost as before.
- **A kill is over in a second.** Trapdoor, portal and open gates appear in the same frame as the killing blow, on top of the dying boss.

**Two bugs found while looking (both reproduced on 2026-12-23):**

1. **No way down.** Whoever leaves the room of a beaten boss and comes back finds no trapdoor, and on floor 3 no victory portal. The run
   can't be finished. By the code, continuing a saved run in that room has the same result.
2. **Falling without the relic.** The trapdoor opens under a hero who stands within about 20 px of its spot and pulls them down 1.7 s after the
   kill. The boss's relic is lost.

**Goal:** with closed eyes you know which boss struck and with what; and a kill is the best moment of the run.

**Not in this part:** damage, attack timing, patterns, health, new attacks, new bosses, downloads.
**It fails if** a warning gets harder to hear or see, if a boss fight gets longer or shorter, or if the show annoys at the tenth kill.

## Approaches for the kill

| | Trade-off |
|---|---|
| **A. A show in the room, the hero stays free (recommended)** | Falls apart in stages for 3 s. You can walk, nothing can hurt you, and Dash cuts it short |
| B. A film: black background, camera moves, controls locked | The strongest picture. Takes the game out of the player's hands at every kill |
| C. Today's second with more particles | Cheap. The reward still lands on top of the boss, and it is no bigger moment |

## Step 1: the two bugs, first and on their own

- In a room whose boss is beaten, trapdoor and portal are always there: after coming back, and after continuing a saved run.
- Trapdoor and portal take nobody who was standing on them when they appeared. That hero has to step off once and on again.

## Step 2: a voice for every blow

| Boss | Blow | Sound |
|---|---|---|
| Goliath | landing | today's, stays |
| | fist sweep | a heavy swing that ends in stone |
| | cinder blast | a short, dull burst of fire |
| Weaver | threads snap tight | a low plucked string |
| | needles | three thin, dry stings |
| Sovereign | sweep | a large blade, much lower than the hero's |
| | charge | today's rush, stays |
| | charge hits a wall | stone cracks, metal rings on |
| | lances | today's, stays |
| | wall of feathers | one large wing beat |

**Bullets** get one soft sound per pattern: fan, ring, spiral. Of a spiral's 33 bursts only every third is heard. They are the quietest boss
sounds and the first to be dropped when too much is playing. **Warnings, the gold "ting" and the parry stay exactly as they are.**

## Step 3: blows with weight

- **Every landing of a leap** kicks up dust; today only the entrance does. The Sovereign's **crash into a wall** throws stone chips there.
- **The strike is seen when it hurts.** On the tick that does damage, the fist or blade is at its target, at most 3 frames later, with one
  small overshoot. This is **measured first**; only strikes that miss it are changed, and only in the figure. Timing stays in the attack data.
- Only ornaments (ribbons, silk, crown shards) may lag behind.

## Step 4: a phase change that stays

- While the boss can't be hurt, the floor goes 20% darker and comes back within 0.3 s. Figures, HUD and the boss's own light stay bright.
  Ring, banner, pause and sound stay as today.
- **From then on the body shows it:**

| Boss | Change |
|---|---|
| Goliath, second phase | a shoulder plate is gone, the cracks keep glowing |
| Weaver, second / third phase | the abdomen has a violet crack / the crack is open and torn silk trails from it |
| Sovereign, 2nd / 3rd / last phase | two crown shards are missing / today's black eclipse / one wing is broken |

Only the picture changes, also in the trails that leaps and charges leave behind. The area that can be hit stays the same, and the Weaver keeps all eight legs, because her walk needs them.

## Step 5: the kill

Real time from the killing blow:

| Time | What happens |
|---|---|
| 0 s | Freeze of 0.2 s, one pale pulse, bullets vanish, the music stops. From here **nothing can hurt the hero** |
| 0.2–1.2 s | 35% speed, as today. The boss freezes in the pose of the blow, the first cracks open |
| 1.2–2.4 s | Full speed. Six parts come off, faster and faster, each with a small burst and a crack. The view moves up to 5% closer |
| 2.5 s | One large burst in the boss's colour with the deep tone of today; the body is gone, what the boss drops lies there |
| 2.5–3.0 s | Silence. The view goes back |
| 3.0 s | Gates, trapdoor, portal and relic appear, with the chime |

- **What falls:** the Goliath its plates and fists, the Weaver her legs and abdomen, the Sovereign its shards, wings and blades.
- **The dash button** from 1.2 s on jumps to the large burst, also when the dash itself isn't ready or not allowed. No hint is shown; whoever is in a hurry dashes anyway.
- **The gates stay shut for these 3 s,** so nobody walks out of the show and away from the relic. This is a change to a rule of the game.
- **The victory counts at the blow,** not at the end: progress, achievements and the cleared room. Whoever quits during the show finds
  gates, trapdoor, portal and relic there after "Continue" (step 1 makes that possible); the relic is chosen at the blow. A heart or bomb
  the boss dropped is lost then, as everything lying on a floor is today.
- If the hero falls in the same moment, there is no show: the defeat goes first, as today.
- **Nothing can hurt the hero** means hits. Items that cost health on purpose still do.
- The show counts real time, but not while the game is paused. However it ends (new run, menu, or leaving by the Omen of the Gate), view,
  speed and hero go back to normal.

## Limits

- At most one pale pulse per 0.5 s. The small bursts stay under 60 px, so they don't count as flashes. Never red over large areas.
- Shake in the show stays at 8 units or less, as the kill has today. So no wider border has to be drawn around the room.
- The zoom follows the setting "Screen shake": at 0 there is none. Low graphics halves the pieces.
- No name strip: the banner of a phase change already says it.

## Rules kept

- Bosses run on `SpineBoss`, every attack passes `BossAudit`, no attack changes its timing. Only `TimeScaleService` changes the speed.
- The same seed gives the same fight, drop and relic. Effects use a random generator of their own.
- `scripts/ui/HUD.cs` stays untouched. New sounds go to the end of `SfxType`.

## How it is built

- `RoomManager.SpawnBoss` does everything on `EnemyDied` in one go today. It is split: what counts happens at once; what is shown (gates,
  trapdoor, portal, relic) moves into one method that is called by the end of the show **and** on entering a cleared boss room.
- `BossFinale`, a node of its own in the room, runs the table of step 5. The boss's figure hands it the parts as pictures.
- It pushes and ends its own slow motion, because the timers of `TimeScaleService` go on during a pause. Its `_ExitTree` cleans up.
- Two things in the way today: `Cancelled` puts the figure back into its rest pose, and `BaseEnemy.Die` dissolves and frees the boss after 0.9 s.
  The pose is kept before that, and for bosses the finale takes the place of the dissolve.
- `MusicDirector` gets a state of its own for the show: silence. With the gates shut it would play boss music on.
- The hero gets a protection that ends with the finale, not the test switch `DebugInvincible`. It also covers the hero's own bombs.
- Sounds are recipes in `HitSounds`. The boss plays the pattern's sound where `Emit` fires.

**Commits:** one per bug, the sounds of each boss, bullets, landing and wall, strikes, phase change, each boss's body, the kill.

## How it is checked

Tests first:

- Both bugs: leave and return, save and continue, on floors 1 and 3; hero in the middle at the kill, with and without stepping off.
- Every blow and pattern plays its own sound; no boss plays the hero's sword. Every warning is still heard over blows and music (measured as in phase 5).
- For each strike: distance between the striking part and its target on the damage tick.
- The kill for all three bosses: order and times, no damage from any source, the dash button (also in "Oath of Steel"), pause, restart, menu, Omen of the Gate, quitting at 0.1, 1 and 2.8 s, one relic only.
- Brightness of the whole picture over the show: never more than two flashes a second.
- 48 boss fights before and after must be identical. `test_boss_room`, `test_boss_juice` and `test_boss_deaths` expect the reward or the end earlier; they are adapted
  to the new times, not loosened.

A fresh reader has checked this design against the code; the findings are worked in.

Then an independent review, the full run and a new build. **For the user:** beat all three bosses, then the first one five times in a row. Does the show still please you?
