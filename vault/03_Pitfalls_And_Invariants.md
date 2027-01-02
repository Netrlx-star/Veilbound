---
title: Pitfalls and Invariants
tags:
  - pitfalls
---

# Pitfalls and Invariants

Each entry: symptom → cause → **rule**, then where to look. Check the code before relying on a line here.

## Input and settings
- A new action works on a fresh profile but not with an old settings file → saved keys override `project.godot` → **add an
  action in `project.godot`, `ConfigurableActions` and the fallback in `LoadSettings`; if it takes over an old default key,
  add a migration.** `SettingsManager.cs`, `c1cfea8`
- Two actions share a key without a warning → **don't assume keys are unique; show keys with `GetActionKeyName`, never as fixed text.**
- `AudioManager._Ready` seems to load the settings twice → its buses don't exist when `SettingsManager` loads first → **keep `LoadSettings` after `SoundMix.EnsureBuses`.** `519ecc0`

## Enemies
- Champion bonuses, scaling or speed are lost → `BaseEnemy._Ready` has a fixed order: `EnemyReady`, champion,
  `ApplyFloorScaling`, `StatusManager` → **only base stats in `EnemyReady`, scaled values in `OnDifficultyScaled`; after a later
  speed change call `StatusManager.RefreshBaseSpeed`.** `cd95e41`
- A spawned enemy ignores its champion type, floor or summon flag → they are read once in `_Ready` → **set them before adding
  it to the scene; boss brood is `IsSummon`.**
- An enemy stays slow or frozen for good → nothing ran after the last effect ended → **give back what an effect changed in the
  step that removes it.** `d49cb59`
- A struck foe flies further with every hit, or goes on leaping after a thaw → its own movement starts from the pushed or kept Velocity →
  **keep its own speed apart and clear it in `OnFrozen`.** `SlimeEnemy._own`, `f8fdc14`
- An enemy keeps a wrong size after quick hits → two tweens at once → **tween back to a stored resting value and kill the old one.** `53b0d86`

## HUD and UI
- Two popups on one relic → the HUD draws its own card and Godot adds a tooltip → **never set `TooltipText` on a HUD control
  that has the hover card.** `4b3c809`
- Controls show Godot's default look → a `CanvasLayer` doesn't pass on the theme → **put UI under a Control directly on the
  `CanvasLayer`.** `GameManager._Ready`, `cc88647`
- A `.cs` file shows a huge diff but `git diff -w` is empty → it is open in a tab of Godot's script editor, and `--import` or an export saves
  it with tabs → **`git restore` it and close the tab; the test runner switches the conversion off.**
- Esc after the hero's death opened the pause menu over the end page, and its buttons were dead → timers from `After` also run in a pause, and Godot gives the mouse to the last child, not to the highest `ZIndex` → **nothing opens once the hero fell (`HUD.HeroFell`).** `eb034a0`
- An overlay opens but its key doesn't close it → `Game` is paused then and gets no input → **an open overlay closes itself (`ProcessMode` Always).** `051f392`
- The game stays paused behind a hidden menu after fast presses → the old fade-out hid it after it was opened again → **keep the fade tween in a field and kill it in `Open` and `Close`.** `dc51a6a`
- A label keeps its old text on screen, but `.Text` is new → it was changed inside its `Draw` signal → **use `SetDeferred`.** `051f392`
- A sign shows as an empty box → the interface font only has the signs drawn in `UiGlyphs.cs` → **draw it there first.** `6ae263b`
- "Signal 'pressed' is already connected" → a reparented button enters the tree again and `NodeAdded` runs twice → **mark it with a meta (`UiFeedback`).** `bd16b57`
- Arrow keys press something behind an open window → Godot's focus search ignores what covers a control → **`FocusKeeper.KeepIn(window)`.** `67e3556`
- The same seed gives another fight on another PC → decoration rolls Godot's global dice as often as there is art → **foes use `BaseEnemy.Roll`.** `4429407`

## Crashes and shutdown
- Godot reports leaked resources on exit → C# wrappers in static fields outlive its cleanup → **prefer resources per node, or release caches in `_ExitTree` (`HudArt.ReleaseCache`, `RunRng.Release`); `AudioManager` stops its players first.** `c61b005`
- A suite passes every check but is marked FAIL → a rare .NET crash (0xc000001d) on exit, cause unknown, none since 22 December → **read the log and rerun it; don't write down a cause that isn't proven.**
- A program ends with exit 139, and Windows' log has c0000005 at an address ending in `BA6C` → the volume of a playing sound was changed: Godot deletes the old one a frame later, even while its sound thread copies it → **`MusicDirector.SetVolume` (under `AudioServer.Lock`); no tween on a volume, no `AudioStreamPlayer2D` or `3D`, no new bus while a sound plays. Volumes of buses are safe.** Godot issue 124217. `e494adc`
- A crash inside Godot with an unknown cause → others may have found it already → **search Godot's issues with the names of its functions as soon as they are known; that would have saved hours here.**
- A crash of the sound thread comes once in 1,000 minutes → waiting for it proves nothing → **mix far more often: the stress program in `docs/sound-crash.md` crashes in seconds without the fix. Repeat it with a new Godot.**
- A crash with `Finalize` in it → .NET's clean-up thread destroys something that is still in use: a timer that has fired (or a tween's `Finished`) but is still connected to a node, or objects left over when Godot closes → **`GetTree().After(seconds, …)` in `Later.cs`, never `Timeout +=`; `GameManager` cleans up at exit.** `1962e4c`, `249f36e`
- Windows' log has 0x80131506 at an address ending in `98CD` → no crash, a time limit stopped the program → **compare it with the time the command was started. An entry without a "Stack:" line comes from a thread .NET doesn't know: look in Godot.**

## Cloud and SQLite
- A wrong password looks like "offline" → a 4xx answer is a real refusal, only timeouts and 5xx mean offline → **check `IsClientError` before any local fallback.** The timeout is 3 s. `CloudApiClient.cs`, `c6a27a3`
- Queued offline runs vanish → the flush dropped a run on every 4xx, also on an expired session (401) → **only a 400 says something about the run; every other answer keeps the queue.** `FlushPendingOfflineRunsAsync`, `81e137d`
- A run lands on the wrong account → `CurrentUser` was read again after an `await` → **copy the player and the token before the first `await` and use the copies.** `81e137d`
- A run counts twice on the server → its answer came after the 3 s and it was sent again → **`PlayedAt` names a run: send the same text both times.** `4a8dd8f`
- Signals or nodes touched off the main thread → `ConfigureAwait(false)` → **go back with `CallDeferred`.** `c6a27a3`
- A lowered value comes back after a sync → the merge keeps the maximum → **anything that can be spent is two growing counters;
  choices are `pref_*`, which never sync.** `0310e2b`
- New progress entries never arrive, but the sync succeeds → the Worker silently drops ids that don't match its patterns →
  **for a new id prefix change `backend/src/index.js` and ask the user to deploy; new DTO fields need lower-case JSON names.**
- Daily Rite runs are refused → the hero of the day is a position in the hero list → **keep `backend/src/heroes.js` in the order
  of `CharacterCatalog`, and have the Worker deployed before a new hero is released.** `034f8b2`
- A database upgrade fails → migrations run once, on top of the old tables → **never edit a shipped migration, add a number;
  don't add migrated columns to `InitializeSchema`.** `ProgressionStore.cs`, `07743a0`

## Tests and builds
- A test ends early without a message → Godot crashed in GDScript on `WorkerThreadPool` → **no threads in test scripts; a crash leaves a report in `%TEMP%\veilbound-tests\crashes`.** `7eddf55`
- A GDScript test can't call a C# method → default arguments don't exist there → **pass every argument.**
- The runner refuses to start → a leftover `override.cfg` from a hard stop → **delete it only when no run is active; never commit it.** `9afb23c`
- State worked out in `_Draw` stays empty in a headless test → nothing is drawn there → **work it out in `_Process`.** `5b314e8`
- A test passes even when the rule is broken → it never proved that the situation happened, or a check reads `a if found else true` → **break the rule once and see it fail.** `53b0d86`
- A sound counted in a `FixedFps` suite never repeats → sounds have a shortest gap in real time → **test repeats without `FixedFps`.** `test_sound_voices`
- A save changed by a test is not read, the game takes its good copy → `JSON.stringify` turns 3 into 3.0 → **change the raw text.** `test_one_of_two`
- A test sees coins or a gift and passes, but they came from something else (the room paid them) → **play the same fight without the event first and compare exactly.** `test_wager`
- A promise is empty for new players only → tests unlock everything → **test what gives items on an empty profile too.** `test_guest_room`
- A suite fails once and passes alone → it waited a fixed clock time, but in a stutter the game gets only a part of it (0.16 of 0.48 s) → **wait for the event, with a limit.** `09c1a0e`
- Every frame takes 30 ms in a hidden test, even an empty window → vsync on the desktop nobody sees; the game's settings turn it back on → **turn vsync off after the first frame, not in `_initialize`; time an empty window first.** `39ca233`
- Single frames of 35 ms in fights → each text or group list given to the engine every frame is an object .NET must clean up, tens of thousands at once → **per-frame names come from `Names.cs`, touch checks use `OverlapsBody`.** `20c4f6f`
- A test window pops up or takes the keyboard, even off screen or with `no_focus` → Windows pulls it back → **`tests/run_hidden.ps1`.** `b9fc7b4`
- A bot needs far longer with one hero → it dashes only to dodge, and the Sundered's dash is also their change of form → **look at what the bot does before changing a boss.** `docs/boss-forms.md`
- A fast build looks calmer or wilder in a test than in play → `DebugAttack` knows no pause → **strike at the hero's `fire_rate`.** `654a982`
- A save loads without its boss, relics and coins → a continued run builds its first room before the new HUD exists, and `HUD.Instance` was a freed one → **clear statics in `_ExitTree`; HUD calls from building a room are deferred.** `ae38dc6`
- The hero is hurt at a place they have just left → the physics server still has the old place for a tick → **`HarmlessFor` on the foe (`RoomManager.SpawnBoss`).** `dc6b053`
- Known boss fights change although only a new form was added → a random number was drawn before asking whether it is the form → **ask first, then draw; `DebugParamsUntouched`.** `5b9cf84`
- A test hits the wrong target → a shot from the step before is still in the air → **clear shots or wait before placing foes.**
- The cloud suite fails on some days only → its hero follows the date, and coins or wards take the first blows → **a test of today must pass for all eight heroes.** `d5860a6`

## Time and randomness
- Slow motion ends early, or timers run in the pause → several writers of the time scale, or the PC's clock → **use `TimeScaleService.Push`; count time with `GameManager.GameTimeUsec`.** `d794fdd`, `4e6fafc`
- The same seed gives other rooms → effects and damage numbers also use Godot's global generator, so its state depends on play → **everything that decides a run takes a `RunRng.ForRoom` or a floor generator as a parameter; `GD.Rand*` only for looks.** `bd44f42`
- A later draw changes with what was found before → found items were filtered out before drawing → **draw from the whole list and redraw until one is free (`ItemPool.DrawExact`).** `bd44f42`
- Something drawn late from the run's pool changes with the walking order → another room took an item out before → **deal it when the floor is made.** `1b97b53`
- Something in a room is new on every visit → it was drawn again on entering → **draw once, remember it per cell, and save it.** `bd44f42`
- Something meant for real time ends at once when a hit pauses the game → the frame's `delta` was made before the pause changed the time scale, so `delta / Engine.TimeScale` is far too big → **`GetTree().After(…, realTime: true)`.** `09895e4`
- An effect of two frames shows for one → it aged in the frame it was made, and a redraw before the frame's end is no proof that it
  was seen → **remember `Engine.GetProcessFrames()` and don't age in that frame.** `SparkLayer`, `b2db4f2`
- The seed's draws change although nothing calls `GD.Rand*` → `CpuParticles2D` takes its seed from the global generator when it is
  made → **draw looks with an own `RandomNumberGenerator`.** `HitEffects.cs`

## Physics
- A foe stops dead at the corner of a stone → `CharacterBody2D` starts in the mode for platform games, where a corner counts as floor → **foes
  use `MotionMode.Floating` (`BaseEnemy._Ready`).** `22dd12a`
- "Can't change this state while flushing queries" → collision objects changed inside a physics signal → **`CallDeferred`, `SetDeferred`.** `b6475c0`
- A shot sent to the other wall from a corner dies at once → it still flies at the second wall → **flip both axes; expect two walls in one step.** `64f3b1c`
- An area that others ignored for a while is never noticed again → an overlap is reported once, and switching `Monitorable` doesn't repeat it → **set `CollisionLayer` to 0 and back.** `dfe9fa1`

## Bosses
- Under Freeze or Slow a warning and its strike drift apart → something runs on its own timer → **drive decals and poses from the
  attack's progress (`TelegraphDecal.ExternalProgress`).** `dabfee7`
- `BossAudit` misses a dangerous move → it can't see inside a `CustomStep` → **mark it `Damaging` and test its pattern.**

## Heroes and art
- An orange round shot looks like an enemy bullet → orange is also an enemy colour → **hero effects never use a plain round
  dot, gold, violet, red or pink.** Design: `docs/superpowers/specs/2026-12-22-hero-elements-design.md`
- An enemy turns its back on the hero → the packs order their rows differently: Swordsman down, left, right, up; vampires and slimes down,
  up, left, right → **look at every sheet before mapping `directions` in `assets/art_manifest.json`.** `b30946e`
- A tint or glow is not seen with the packs → it was set on the drawn sprite, which is hidden under them → **use `BaseEnemy.Picture`.** `1f112b3`
- "RID allocations leaked at exit" → freed nodes leave textures to C# objects that .NET has not cleaned up; whether it shows depends on
  chance, any big allocation changes it → **`GameManager._ExitTree` cleans up; keep it last there.** `249f36e`
- A test says a sound was missing or its take repeated, only on a busy PC → after a stutter a frame timer ends early, and the game drops
  repeats by the real clock → **wait for both clocks, as `secs` in `test_sound_voices` does.** `03d8cad`
- A power looks or sounds as if it hit, but nothing was hurt → `CombatPipeline.HitEnemy` returns the damage asked for → **use `HitContext.Dealt`.** `168e876`
- The second of two equal sounds in one frame is missing → `PlaySfx` drops repeats within 25 ms → **`PlayPower` for sounds that must all be heard.** `11d6b7c`
- The same animation doesn't start over → `Play()` on a running one just goes on → **`Stop()` first (`ActorVisual`).** `946a4c2`
- An event of the old run hits the new one → after `StartNewRun` the old scene plays on for 0.25 s while it fades out → **compare
  `GameManager.RunNumber`, or ignore events until the first `RoomEntered`.** `90f983b`
- A test stands still after many rooms → 90 or more rooms built in one frame take the engine minutes to free → **one frame per room.** `b878169`
- The music's parts seem out of step → the sound thread moves on between two reads → **read under `AudioServer.Lock`.** `415683e`
- A sound of a blow is taken for a warning → its ringing outlasts the low hit, so it ends higher → **`test_sound_voices` after every
  new sound; tune the ring lower.** `808150f`
- A menu fades in very slowly → a kill's slow motion → **`SetIgnoreTimeScale` on every menu tween.** `c0dbeac`
- Music can be lowered in four places → `Music` is the slider, `Bed` the dip under warnings, `Score` dulling and fanfares, the players the
  parts → **never set another's volume.** `72492aa`
- An effect freezes although its material was prepared → a material that ignores light has a second shader where a lamp reaches it → **prepare
  new kinds of drawing with and without a lamp in `EffectWarmup`.** `a0d3e91`
- Something added to the HUD late stays on top of the game-over screen or map → these pause the game, so it can't hide itself → **put it right
  after `BossBarContainer` in the HUD, and attach `ParryHint` last: it must be the bar's neighbour.** `test_parry_hint`
- A test's mouse event misses the control under it → events count in window pixels, and a headless window is tiny → **multiply by
  `root.get_final_transform()`; events arrive with the next drawn frame.** `7e38587`
- Old sounds change when a new one is added → a sound's random numbers follow its place in the list → **new `SfxType` entries go last.** `05efee3`
- A frame is 6 to 10 ms longer when a room appears → saving is slow → **`SaveManager` writes on another thread; call `FinishWriting` before reading or deleting, tests too.**
- The flash test fails without a new flash → own shots fly along the same lines at foes that stand still (again since Chasers stand firm) → **`Projectile.SwarmFade`,
  `BaseEnemy.FlashRest`, `FloatingCombatText.CrowdAlpha` (`20b1be8`); find the culprit by hiding one kind of node per run, don't guess.**
- A synced counter stops growing → the server caps counters at 10,000,000 (`COUNTER_MAX`) → **store dates as days since 1970 (`daily_last`).** `3903c55`
- A test of frame times proves nothing → `FrameClock` skips 0.5 s of real time after a fade, and a test is faster → **`OS.delay_msec(600)`, then wait for
  `process_frame`; two physics ticks can fall into one drawn frame.** `test_glass_view`
