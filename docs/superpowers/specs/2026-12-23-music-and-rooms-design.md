# Music, rooms and the hero's own state: design of phase 5

Status: waits for the user's approval. The user asked for it on 2026-12-23, heard the sample (`build/music-sample.html`, not in git) and
wants **both pieces, mixed, in every situation, with the parts changing from time to time**.
Background: `reports/Veilbound effects and game feel.md` (phase 5). The numbers are starting points, to be tuned by eye and ear.

## Why

- **The music never changes.** One 8-second drone plays in the menu, in fights, against bosses and on the defeat screen.
- **A room change is a hard cut,** and enemy bullets that are in the air come along into the next room and can still hit.
- **The last kill of a room** feels like every other kill; the chime starts in the same frame as the blow.
- **Low health** is shown only by the beating hearts, far from where the player looks. The Tithe Warden never gets even that.
- **Death:** the hero falls, the drone goes on as if nothing had happened.
- **Heart, bomb and key** sound the same. A rare relic sounds like a common one.

**Goal:** with closed eyes, a player knows whether they are walking, fighting, facing a boss, nearly dead or defeated.

**Not in this part:** damage, enemy behaviour, boss blows and the staged boss death (phase 6), a camera zoom, more menus, downloads.
**It fails if** a warning gets harder to hear or see, if the music annoys after ten minutes, or if the same seed gives another run.

## Approaches

| | Trade-off |
|---|---|
| **A. Two pieces made in code, in five parts that fit each other (recommended)** | 32 mixtures from ten short loops; fits the made sounds, no licences. It stays simpler than a real orchestra |
| B. Free recordings (CC0) | Richer sound. The one pack with fitting layers is 571 MB and shows its licence only as a tag; tempo and key are unknown |
| C. One finished track per situation | Easiest to build; hard changes between tracks, and each one repeats soon |

If a part still sounds fake in the game, a recording can replace that one part later. That was agreed on 2026-12-22.

## Step 1: music that follows the game

**Two pieces, one tempo.** "Slow" and "Driven" share 88 beats a minute, D minor and the same eight bars of chords (21.8 s). Each has five
parts: strings, harp, pulse, drums and heavy strokes. So any part of one fits any part of the other.

| Situation | Heard |
|---|---|
| Menu, walking, treasure, secret room | strings and harp |
| Shop | mostly harp, softer strings |
| Fight | strings, pulse, drums |
| One foe left (rooms that began with three or more) | the drums stop, the pulse goes on |
| Boss | strings, pulse, drums, heavy strokes |
| Boss phase change | everything but the strings drops out for its 1.0 to 1.4 s, then comes back |
| Pause menu, map | the same music, dulled |
| Defeat | see step 5 |
| Victory screen | strings and harp, 6 dB lower while the victory sound plays |

**Who plays what changes.** For each part the game picks the slow or the driven version:

- On the first visit to a room **one** part that is heard before and after the door goes over to the other piece, never the same part twice
  in a row. A part that was silent picks its version when it starts.
- If nothing happens for two rounds (44 s), one part changes at the start of the next bar. This also happens in long boss fights.
- After three rounds in a quiet room the harp rests for one round. Melody is what tires first.

**Fades.** In: 0.4 s. Out: 2.5 s, but 0.15 s for a boss's phase change and for the drums at the last kill. A change between the pieces: 1.5 s.
A quiet state must last 0.6 s before the music follows, so a step into the shop and out again changes nothing; everything else acts at once.
Taking something from a pedestal lowers the music by 6 dB while its fanfare plays.

## Step 2: rooms

- **Room change:** the new room is there at once, as today, and brightens from a veil within 0.18 s. The veil starts at 60% dark
  and is below 20% after 0.09 s, so enemies are seen from the first frame. The HUD stays. Nothing waits and nothing is paused; the 0.5 s in
  which enemies are harmless and the 0.6 s before the first shot still count from the entry.
- **Enemy bullets in the air are removed on a room change.** Today they appear in the new room at the same spot, for up
  to 4 s, without any warning. Bullets the hero has turned back go too. The hero's own shots, bombs and pickups stay as they are.
- **The sound of a place,** very quiet, on the music slider: dripping stone (Crypt), dry wind (Ossuary), a far, airy hum (Astral Sanctum),
  crackling embers (Blood Chapel). Silent during boss fights.

## Step 3: the last kill

The room is won with one accent: 35% speed for 0.4 s of real time, the drums stop, a short swell; the chime and the banner follow 0.25 s
after the blow. Doors open at once, as today. If the hero walks through one earlier, the chime comes there and the slow motion ends (only
its own, never a hit pause). Not for bosses, whose death has its own slow motion.

**Two rules of the game change in this phase:** the bullets of step 2 and this slow motion, which slows the hero and the last bullets alike.
Those bullets can still hurt until the hero leaves the room, as today.

## Step 4: hurt and low health

- **Hurt** (every hit, also when a Ward or coins pay for it): the screen's edge goes dark for 0.3 s. Black, because any grey is lighter than the borders of the dark rooms (measured); never red: red is what enemies use. It follows the setting "Screen flashes".
- **Low health:** a weaker edge stays, the music is dulled, and a low, quiet heartbeat sounds about once a second. Warnings are never dulled.
- **When it counts as low:** never while a Ward is left, for any hero. Otherwise by the rule of the beating hearts; the **Tithe Warden**, for
  whom that rule never applies, is in danger at 0 coins.
- The hearts themselves keep today's rule, because `HUD.cs` stays untouched. So for the Vow-Keeper and the Tithe Warden they can differ from the edge.
- A new switch "Low-health heartbeat" under Comfort turns the sound off. The low edge stays, also with "Screen flashes" off, because it doesn't flash.

## Step 5: death

The music falls in pitch and volume within 0.7 s, then one low bell instead of today's sinking tones. It rings on into the defeat screen,
which has no music for its first 3 s; then the strings return alone. A new run or the menu brings the music back at once.

## Step 6: pickups

- The icon flies to the hero in 0.12 s **after** it has been collected. It is only a picture: reach and the count stay, so the Moth-Eaten
  Glove keeps its worth.
- Heart: one warm, soft swell (no beat: the beat means "nearly dead"). Bomb: a dull thud. Key: a small metal click. Coins stay.
- Everything taken from a pedestal (relic, active item, trinket, Omen) has one of three fanfares by its rarity: common short, uncommon as
  today, rare longer with a lower note under it. Other uses of the fanfare keep today's sound and lower nothing.

## Rules kept

- Music and ambience give way to warnings on `Bed`, as the drone does today; the heartbeat does so on `Hits` and follows the effects slider. No rising lines and no clear tones above 1 kHz in the drums and
  the pulse, and a warning must stand out with the full boss music.
- The choice of parts uses a random generator of its own. The same seed gives the same rooms, enemies and boss patterns with music on or off.
- `scripts/ui/HUD.cs` stays untouched. The dark edge is a layer of its own below the HUD, so Low graphics keeps it, and enemy bullets stay clearly visible in it.
- The volume sliders keep their meaning. Only `TimeScaleService` changes the speed of the game.

## How it is built

- `MusicMaker` calculates the ten loops (22 kHz stereo, about 18 MB together, and four quiet places in one channel) in the background, so the start doesn't wait. The
  drone plays until they are ready. One thread of low priority works on one loop after the other and stops when the game closes. In tests
  without a window it starts only when a test asks for it, or all 58 suites would calculate music while they measure time.
- `MusicDirector` knows the situation and sets the parts. It looks at the room, the boss and the hero every frame and listens to
  `RunStarted`, `RoomEntered`, `PlayerDamaged` (died) and `RunEnded`; without a room it is the menu. A fight is a room that isn't cleared; in a room of type 2 it is a
  boss fight, from the door on. The phase change is read from the boss (`InTransition`), so no new event was needed.
- **One player per part, not `AudioStreamSynchronized`:** Godot 4.7.2 changes its volumes in jumps, which clicks (issue #106900, fixed for
  4.9). Whether ten players start exactly together must be **measured first**. If they don't, the director starts them again until they do,
  or the parts are mixed by our own code. This test comes before anything else is built.
  After the fall in pitch at a death all players stop, and later start together again from bar 1.
- Fades use the volume of the players. A new bus `Score` between them and `Bed` takes the dulling and the dip for fanfares, because the dip
  under warnings already owns `Bed`.
- `RoomVeil` and `DangerEdge` draw the veil and the edge. The heartbeat and the pickup sounds go to the end of `SfxType`; the bell is a new recipe for
  the existing `Defeat`, played 0.7 s after the deadly hit.

**Commits:** the bullets, the music, the changing parts, the room veil, the places, the last kill, hurt and low health, death, pickups. One each.

## How it is checked

A fresh reader has checked this design against the code; the 22 findings are worked in. Tests first, in two new suites (`test_music`,
`test_room_flow`):

- The parts start in the same sample, have the same length and loop without a jump; fades have no steps. None of the 32 mixtures clips.
- Each situation is followed: door, fight, last foe, boss, phase change, death, new run, menu, leaving a fight by the Omen of the Gate.
- Over 100 rooms the parts change as described, never two audible parts at once, and every part is heard in both versions.
- Every warning is heard over the full boss music (measured as for the hit sounds).
- After `seed(99)`, 100 changes of parts, veils, edges and heartbeats leave the next `randi()` as it was (enemies use that generator). The same
  seed gives the same rooms, drops and boss patterns with and without the director.
- No old bullet hurts in a new room. The veil is gone after 0.18 s, also after 50 quick changes; the time of a change is measured before and after.
- Low health for all eight heroes, also with Wards, coins and rally. The switch works after saving and loading.
- By hand, in a real window, before and after: the start takes at most 0.3 s longer, a frame at most 0.2 ms more, and a minute after the start
  memory is at most 25 MB higher.

Then boss fights and the wave of eight before and after, one independent review, the full run and a new build. **For the user:** play one
floor, then listen for ten minutes. Goal: you don't want to turn it off.
