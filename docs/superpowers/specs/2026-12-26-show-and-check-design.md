# Release 3: show it and check it

Date: 2026-12-26. Plan: `reports/Veilbound whole game advancement.md`, release 3. Status: waits for the user's yes.
Checked against the code by three readers (facts, builder, "what goes wrong on the day"); their corrections are in the text.

## Why
Two things are missing before the diploma is handed in: a way to show the game in five minutes that can't go wrong, and proof from people
that it can be understood. Both need the same small tools. No seed changes in this release.

**Goals:** three stations that start with one click and can't get stuck; a view that shows the technology to people who don't read code; a
log that replaces most of the notes taken by hand; one weak laptop measured.
**Not in it:** new content, online statistics, replays, a demo that plays by itself, an automatic graphics setting, new hero numbers.
**Would be a failure:** a presentation that depends on luck, on the internet or on a good player; a tool that changes the fight it shows.

## Approaches
1. **Stations inside the real game, on the demo profile (chosen).** What is shown is the game itself, and seed, profile and badge exist.
2. A separate demo build. Safe, but every fix has to go into two builds, and the wrong one could be handed in.
3. Only a recorded video. Can't fail, but shows nothing live. It stays the backup, and recording it is a step of the order below.

For the log: a file on this PC (chosen), a server (privacy, and the user would have to deploy), or notes by hand only (misses times and causes).

## 1. First a bug: a demo run deletes the real saved run
Proven: a saved run with seed 4242, demo profile on, one demo run, and the save holds seed 11. The demo profile has its own progress but
shares the save file (`SaveManager.GetSavePath`) and the settings with the hint counters (`settings.cfg`).
- In demo mode the game neither writes, reads nor deletes a saved run. Continue is hidden there, and no question about a saved run appears.
- In demo mode settings and hints change in memory only. Changes made in the main menu stay until demo mode ends; changes made inside a station are
  undone at the next start of a station. Every start shows all hints again, so the second visitor sees what the first one saw.
- Leaving demo mode brings back the user's own settings.
- Test: saved run, its good copy and `settings.cfg` are byte for byte the same after demo runs that are left, lost, won and restarted, with changed volume and keys.

## 2. Three stations
**`Showcase.bat`** beside the game is the normal way in. It starts the game with `-- --showcase` (read with `OS.GetCmdlineUserArgs`), and
`tools/export_windows.ps1` writes it. The main menu then shows only the three stations, Settings and Exit, and Exit asks first. Ctrl+Shift+D stays as the
spare way: the normal menu, plus the three buttons at the badge. A stranger who just starts the game never sees any of it.

| Station | Hero | Starts | Shows | Length |
|---|---|---|---|---|
| **1. The first floor** | Wanderer | seed 11, start room | rooms, foes, hints, shop, a first synergy | 3 to 5 min |
| **2. The Goliath** | Bladesmith, no relics | in front of the boss's door, floor 1 | warnings, parry, the staged kill | 30 s to 1 min |
| **3. The Sovereign** | Wanderer, six fixed relics | in front of the boss's door, floor 3 | four phases, bullets, a finished build | 1 to 2 min |

- **Station 1.** Seed 11 was looked at after release 2: four fights, treasure room, shop, and a secret room beside the start. Today the first synergy needs a bomb
  on the right wall. In the station, Splinterglass lies in the start room and Death Scythe in the treasure room, so it happens without a guide. The secret room
  gets Gargoyle Pup, the shop keeps Hollow Comet: the second synergy, for a presenter who knows the way.
- **Stations 2 and 3.** Hero, difficulty, seed and floor are set after the reset in `StartNewRun`. One neighbour of the boss room counts as won and the hero stands in it; the
  fight begins when they walk in. Floor 3 here is not the floor 3 of a whole seed 11 run, which doesn't matter.
- **Relics of station 3:** Splinterglass, Death Scythe, Hollow Comet, Gargoyle Pup and two plain ones. Rule: the dodge bot with exactly these six needs at least 45 s (median of
  five seeds). If no plain pair reaches that, Death Scythe goes first, then Hollow Comet.
- Always Normal and the same seed, so the boss shuffles its attacks the same way. Which one comes next still depends on where the hero stands.

**Starting again.** F5, or "Start again" in the pause menu, from anywhere, within two seconds. During a fade the key is remembered and carried out once when the fade
ends; until then nothing of the run changes (today a new run would begin while the old room stays on screen). Every Restart button does the same in a station.

**Falling.** In a station the hero never dies. A killing blow is caught before health reaches 0, at the same place as Gallows Reprieve: full health, two safe seconds, and a
sign "In the showcase you stand up again" that counts the falls. Boss, pause and staged kill go on untouched. From the fifth fall the sign also names the two ways out.

**Leaving.** After its boss every station has one exit, back to the stations, instead of trapdoor and portal. The pause menu has Resume, Settings, Start again, Glass View and
Back to the stations. After 90 s without any input a station goes back by itself; pause counts too. The game pauses when its window loses focus. All of this only in demo mode.

**Offline.** No sign-in, nothing recorded, no run data sent, as today. New: with `--showcase` the game also skips its question to the server at the start.

## 3. The Glass View
**F3** or the button in the pause menu, only on the demo profile. Three blocks at the left edge, small and half transparent:

```text
DUNGEON   seed 11 · version 2          BOSS   charge · phase 2 of 4
          room two_graves, mirrored           warning 0.70 s · smallest allowed 0.35 s
          group watcher: Shooter, Slime       aim locks 0.30 s before · allowed 0.25 s
MACHINE   frame 6.9 ms · slowest 9.1
          offline · guest
```

- The boss numbers are the planned ones from the attack data, and the limits come from `BossAudit`: 0.40 s for melee attacks, 0.35 s for the rest. The aim line appears
  only for aimed warnings. Lances and cinders also show the 0.90 s marker of each single hit. Between attacks the block says "resting".
- It only reads. Text is renewed four times a second and only where it changed. The number of waiting runs comes from the database, so it is read once when the view
  opens, and shown only when someone is signed in.
- Limit: three blocks, no graphs, no settings. In a station F3 and F5 win over an action the user bound to the same key.

## 4. The play log
Settings → "Play Log", **off by default**, with a field for the player's letter and a button that opens the folder. One text file per run in `user://playlog/`, columns split by
tabs, so it opens in Excel and can be read as it is:

```text
0:00   start     B  Bladesmith  Normal  seed 4242  version 2  fullscreen  Low Graphics off
0:07   attack    first
0:31   room      two_graves  watcher   2 foes
0:38   hit       a Shooter's tear      paid by health, 7 of 8 left
0:52   cleared   21 s   frames 6.9 ms, slowest 1% 11.2 ms, worst 18 ms
1:40   left      Heavy Reliquary (seen for 6 s)
4:10   end       died   the Veil Goliath's leap
```

- **Lines:** start or continued, first attack, first dash, first parry, room, hit (also one that a Ward or coins paid for), cleared, item taken or left, bought, key and bomb used, boss begins,
  phase, boss beaten, changed fullscreen, Low Graphics or attack mode, end, quit, next run.
- **New events needed:** hit with cause and who paid, parry (today it can't be told from a returned bullet), boss begins, phase, key used, item seen and left. A bought trinket or Omen
  must carry its id (today it is empty).
- **Frames** are real time between two frames, never `delta`, which slow motion falsifies. Pause, fades and the first half second after a fade don't count. A boss room is measured
  until its gates open, so the staged kill is in it.
- **Writing:** an own background queue, built like the save's. It writes after each room, each boss phase, at death, victory, leaving and closing. After a crash everything up to the last
  of these is there. Continue starts a new file.
- **Privacy:** no account name, no PC name, nothing is sent. It draws no random number.
- While it is on, main menu and pause menu say "Play Log on, player A", so nobody forgets it or leaves it on. With `--showcase` it is always off.
- It answers points 1, 3, 4, 6, 7 (what it really was), 8 and 10 of the playtest guide. Points 2, 5 and 9 need eyes.

## 5. The weak laptop
No extra tool: the log measures. `docs/laptop-test.md` has four rows (fullscreen or window, Low Graphics on or off). The user turns the log on, opens the demo profile with
Ctrl+Shift+D, plays station 2 once per row and sends the four files.
- Good enough: 99 of 100 frames within 20 ms in the boss room's line. If fullscreen fails but the window passes, that is the advice in the README. If all four fail,
  that is its own piece of work, planned then.

## 6. People
0. **The user asks the supervisor** when the hand-in is, what is judged, and what consent is needed for players under 18 and for recordings. Nobody under age plays with log or
   recording on before that answer.
1. The user plays two runs (release 2's own test).
2. Two friends: fresh profile, log on, letter set, all hints on. I read the logs, the user brings the notes, we fix what stopped them.
3. Two **other** friends on the repaired build. One more person is kept for the last weeks.

The guide moves to `docs/playtest-guide.md`, shortened by what the log does and with the consent rule; the table "problem, seen by, change, commit, seen again?" is `docs/playtest.md`.
Whether floor 1's Shooter becomes a Fly is decided here. That changes seeds, so it would raise the dungeon version to 3.

## 7. Hero numbers wait
Nothing is measured or changed before round 1. Today the Bladesmith needs 17.1 s against the Goliath and the Wanderer 46.7 s (0.37; the plan's guess was at least 0.5), and against the wave the
Pyre Acolyte is slowest with 25.1 s (`docs/test-results.md`). These are bots, and the bands are guesses.
Afterwards: ten trials for the heroes a friend had trouble with or called too easy, one number per commit, at most 15%, heroes only, never foes.

## Tests
- Demo mode leaves save and settings untouched (1).
- Each station starts, restarts ten times, survives twenty falls and ends in the menu. F5 twice within 0.3 s, in every part of a fade, in pause, map, settings and during the kill.
  A killing blow during a leap, during a hit-stop and in the frame of the boss's death.
- Station 1's floor has a treasure room, shop, secret room and two fights before the boss, so a new dungeon version can't break it unseen.
- Glass View and log change no rule: with fixed frames, a fixed global random stream and the existing bot, ten seeded boss fights run off, off, on. Each tick's hero and boss place and health, attack and
  number of tears go into one checksum. The two runs without must match first. This says nothing about two fights played by hand, which always differ.
- Log off means no file.
- The dungeon's fingerprint stays the same.
- The exported game started once through `Showcase.bat` without internet. Then the full run, a review and a Windows build.

**Done when** the three stations ran three times in a row without a repair and without internet, and the table has its first full round.

## Order, one commit each
**Built now**, on `main`, because every step is a finished game: 1. the save and settings bug. 2. stations. 3. Glass View. 4. log. 5. laptop page, playtest guide and a half-page list for the day
(projector connected before the start, fullscreen, sound, power supply, Sticky Keys off, F3 and F5 tried on that laptop, video on the desktop). Then a build for the friends.
**Needs the user:** the recorded backup video of the three stations, the laptop, the friends, the supervisor's answers.
**After people:** fixes from round 1, round 2, hero numbers.
