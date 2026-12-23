# Music, rooms and the hero's own state: plan

**Goal:** with closed eyes, a player knows whether they are walking, fighting, facing a boss, nearly dead or defeated.
**Spec:** `docs/superpowers/specs/2026-12-23-music-and-rooms-design.md`, approved by the user on 2026-12-23 ("Build it").
**How:** `MusicMaker` calculates the loops on one quiet thread, `MusicDirector` looks at the game every frame and moves the parts.
Built in the session, one commit per change, one independent review at the end.

## Measured first
Ten players started in one frame were in step in 60 of 60 starts, on the Dummy and the WASAPI driver (one of each pair inverted: in step
they cancel to silence). A player started 50 ms late was found by the same test. So: one player per part, no own mixer.

## Limits that hold for every task
- No draw from the shared random generator, no change to damage, reach or timing. Only two rules change: bullets and the last kill's slow motion.
- Volumes: never on `Bed` (cue dip) or `Music` (slider). Dulling and fanfare dip sit on the new bus `Score`.
- `HUD.cs` stays untouched. New `SfxType` entries go to the end.

## Tasks, each with its test first
- [x] Bullets leave with the room: `RoomManager.EnterRoom` calls `EnemyProjectile.ClearAll`
- [x] Music that follows the game: `MusicMaker.cs`, `MusicDirector.cs`, bus `Score`, `test_music.gd`
- [x] Parts that change between the pieces, harp rest
- [x] Room veil: `RoomVeil.cs`, `test_room_flow.gd`
- [x] The sound of a place
- [x] The last kill: `Room.ClearRoom`, `Room.Leave`
- [x] Hurt and low health: `DangerEdge.cs`, `HudSkin.InDanger`, switch "Low-health Heartbeat"
- [x] Death: fall, bell, silence, strings
- [x] Pickups: flight, three sounds, three fanfares
- [x] Proof: warnings over the boss music, boss fights before and after, start time, frame time, memory, room change, pictures, review, full run, build

## Most likely to bite
- The hero dies, and a new run starts before the fall has ended; the menu is opened during the fall.
- A room is left during the last kill's slow motion, or the game is paused in it.
- The game is closed while the loops are being calculated.
- Hearts, Wards or coins change several times in one frame: edge and heartbeat may not flicker.
- A pickup is collected in the frame in which the room is left.

## Measured at the end
- **Fights:** 48 boss fights (8 heroes, 3 bosses, 2 seeds) are identical before and after, line by line.
- **Wave of eight** (7 heroes, 3 trials each): 227.7 s of game time before, 227.0 s after; damage taken 119 and 121. The Stormcantor's third trial
  stands still until the time limit, before and after alike (in the roadmap).
- **Real window, before and after:** room change 12.5 and 12.5 ms, frame 0.47 and 0.50 ms, memory 90 and 114 MB (limit +25). Start: 0.85 to 1.0 s
  before, 0.9 to 1.4 s after; it varies more from run to run than between the two. The loops are ready about 2 s later.
- **Warnings:** every one of the 19 stands at least 10.7 dB over the loudest boss music, in the octave where it stands out most. For that the
  music plays 2 dB below the approved sample. Weighed over all pitches at once, one of them would have been only 1 dB above.
- **Edge:** in all four themes the border is 35 to 45% darker at low health and the middle unchanged; red, violet and yellow bullets stay visible in it.
  The first version was a dark grey and made the border of two themes lighter. Only the pictures showed that.
- **Start in step:** the ten players now start under `AudioServer.Lock`: 60 of 60 in step again (WASAPI).

## Review
One reader for the music, one for the rooms, a third tried to refute their nine findings; all nine were real and are fixed, each with a test that
fails on the old code (except the start under the lock, which is only measured). The two that mattered: a death while a restart fades out silenced
the whole new run, and the old hero's death then ended the new run, which was no longer saved (older than this phase).
