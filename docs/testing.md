# Veilbound testing

Veilbound is tested by **automated end-to-end suites that run the real game headless**. Each suite
is a GDScript scene-tree script that starts real runs, spawns real enemies and items, presses the
real input actions, and checks the result. Because they drive the actual game (C# systems, scenes,
physics, the SQLite database), they test what a player would see, not isolated functions.

Latest results: [test-results.md](test-results.md).

## Running the tests

```powershell
powershell -ExecutionPolicy Bypass -File tests\run_tests.ps1 -Godot <path to Godot_v4.7.2-stable_mono_win64_console.exe>
```

| Option | Effect |
|---|---|
| `-Filter meta` | run only suites whose file name contains "meta"; `-Filter "meta,goals"` picks several |
| `-Jobs 4` | run up to 4 game suites side by side (default 1). Suites measure real time, so re-run a failed one alone before trusting the failure |
| `-Heavy` | also run the long boss fights: 5 seeds, with and without the dash, standing still, base kit and item builds (225 fights) |
| `-BossMatrix` | run only the boss measurements (1,680 fights): 8 heroes, 3 difficulties, floors 1-9. They measure and don't judge; use `-Report docs/boss-measurements.md` |
| `-Cloud` | also start a local Worker and run the cloud tests (needs Node.js and `npm install` in `backend/`) |
| `-Window` | also run the suites that need a real window, silent and on a desktop of its own that nobody sees. Leave the PC alone meanwhile: some measure single frames |
| `-Report docs/test-results.md` | write the results table, including the balance benchmark |

The runner builds the C# project, runs each suite in a fresh process, and fails a suite if it
times out, exits non-zero, reports a failed check, or prints any script or engine error. A full
run takes about 15 minutes, most of it the balance benchmark and the smoke tour, or about half that
with `-Jobs 4`. Each suite's output is kept in `%TEMP%\veilbound-tests\<suite>.log` and `.err`.

## Safety: tests never touch real data

- **Separate profile.** Every suite runs with its own empty `%APPDATA%` in `%TEMP%\veilbound-tests`,
  and a temporary `override.cfg` names the game's folder in it `VeilboundTest`. The folders and
  `override.cfg` are removed afterwards, even if a run fails. Each test script also refuses to run
  unless it sees that folder name, so it cannot be run against a real profile by accident.
- **No server.** Game suites run with `VEILBOUND_API_URL=http://127.0.0.1:1`, an address nothing
  listens on, so they cannot reach the live leaderboard.
- **Cloud tests use a throw-away local server.** `-Cloud` runs `wrangler dev --local` with a new
  database in `%TEMP%`. The API test refuses any address other than `127.0.0.1`. Test accounts
  exist only in that database.
- **Test code is not shipped.** `tests/`, `docs/` and `reports/` are excluded from the Windows
  export.

## What is covered

| Area | Covered by | How |
|---|---|---|
| Content data (ids, rewards, synergy members, vestments, Trials) | `test_content_foundation`, every suite | `ContentValidator` runs at start-up; suites assert it reports 0 errors |
| 8 heroes: stats, rules, attacks | `test_heroes_wave1`, `test_content_wave2`, `test_smoke_tour`, `test_balance_benchmark` | each hero's special rule is triggered and its effect checked (Wards regenerate, coins pay for hits, forms swap, chain arcs hit a second enemy) |
| Hero elements and powers | `test_hero_elements` | every power fires on the right hit for the right damage, also with a status relic; echoes, shards and late shots don't count wrongly; bosses are never chilled; the 18 hero sounds are measured (length, loudness, pitch) and each hero plays their own; the menu shows each power |
| Combat pipeline, statuses, projectile behaviours | `test_combat_pipeline`, `test_content_wave2`, `test_projectile_rules` | stat modifiers, stacking statuses, Freeze and Slow cutting an enemy's speed and giving it back, the sword arc and Blade Echo going through the shared hit pipeline, split, homing, gravebloom, bouncing and boomerang shots, the proc-depth guard (a proc of a proc triggers nothing), active-item swapping |
| 74 items: relics, actives, trinkets, Omens | `test_combat_pipeline`, `test_heroes_wave1`, `test_content_wave2`, `test_smoke_tour` | items with a special rule are checked one by one; the smoke tour equips *every* item on every hero and plays floors 1 to 3 without errors |
| Synergies and sets | `test_heroes_wave1`, `test_content_wave2`, `test_save_continue` | sets activate at their threshold; synergies survive save and continue |
| Item pools and seeds | `test_combat_pipeline` | rarity odds by floor, no repeats, the same seed gives the same items |
| Seeded rooms | `test_seeded_rooms` | one seed is walked forwards and backwards with other dice rolled in between, on Normal and Nightmare (6 floors): same layout, items, enemies, champions, obstacles, loot, room drops, boss drops, shop wares (also on a second visit) and curses; skipping the earlier floors' rooms changes nothing later, except that a curse found before is replaced; another seed gives another floor |
| Keys | `test_map_key` | Tab opens only the stats, the map key opens and closes the map, Escape closes the map and the pause menu, both keys can be rebound and the texts on screen name the bound key; pressing them fast never leaves the game paused; binding a key doesn't use it; old settings keep a working map key |
| Floor generation | `test_floor_layout`, `test_secret_room` | 40 floors each have a boss room, treasure room, shop and secret room, and a locked shop never blocks the way; the secret room's crack, bomb reveal and loot, still there after leaving and returning |
| Key-locked shop | `test_shop_lock` | the hero walks into the door with the real controls: shut without a key, one key opens it once and for good (also after save and continue), the Warden's Keyring opens it for free |
| Enemies and bosses | `test_enemies`, `test_boss_deaths`, `test_boss_rules` | telegraphs, the Turret never moving; for all 3 bosses: death slow motion lasting at least 0.85 s of real time and cleanup; the intro gate (no attacks or damage during the 2.4 s splash), no hit-stop on boss hits, knockback resistance, measured warning times before each fixed attack (spit, spiral, Widow's Crown, rings) and decal sizes (charge lane = body width and charge length), the same attack order for the same seed, and no global random calls in boss code |
| Boss spine (data, fairness, determinism) | `test_boss_patterns` | no fight: the fairness audit passes for every spine boss at every tier and catches a deliberately unfair attack; ring and gap arithmetic; a pinned attack order for a fixed seed; the deck's shuffles don't depend on where the hero stands; saved stream state replays; the Weaver's layouts over 2000 random hero positions each: Loom Lattice lanes at least 96 px wide with shelter within 60 px, egg sacs at least 120 px from the hero and 90 px apart, Veil Step never closer than 190 px; the Sovereign's decks in phases 2 to 4, four fragile tears in each ring, and Verdict Wall over 2000 rolls: a free lane at least 96 px wide, never moving more than one lane width between waves, and no other gap a hero fits through |
| Veil Goliath (live) | `test_goliath_boss` | rig parts and 330 base HP; the entrance drop moves the whole rig, fists never leave their arms, and the pose, jaw, glow and squash return to rest after every move; Crater Leap: the landing circle follows the hero while it crouches and locks at takeoff, the Goliath flies out of reach, lands on the locked spot, hits a hero inside the circle, fires 8 embers and is Exposed with fists buried; a hero it landed on can hit it back at once and takes no contact damage until they step off (at most 2 s, then the same overlap does hurt); a hero in a corner can't draw it out of the room; the shockwave alone: a hero just outside the circle is missed by the landing and hit once by the band, at least 0.3 s later, and a phase change or the boss's death ends it; Ember Retch's cone matches its fan, the jaw opens, no tear before 0.5 s; Knuckle Sweep's 110° gold cone hits for 2, misses a hero who slipped behind after the aim locked, and under Freeze holds its reared pose until the slower strike; the phase lock at 55%; Cinder Rain's 6 spots at least 40 px apart while it keeps walking, the blast under the hero hurts only after its warning, with a visible burst; Ember Retch+ fires 7 with the outer 2 fragile; Twin Leap lands twice and is Exposed only after the second |
| Shadow Weaver (live) | `test_weaver_boss` | rig parts and 260 base HP; Veil Step: hittable while fading, untouchable while gone, comes out on its ring, no contact damage to a hero standing there, a Veil Break in the fade or in the veil brings her back whole, Freeze keeps the move in time; webs: one slash cuts one, three tears tear one, tears from inside don't count, never more than 4; egg sacs: a slash or tear pops one for 10 Break, the rest hatch after 4 s, the brood drops nothing and counts as no kill, no clutch over the cap; a bomb at a web's edge, Astral Burst and a homing tear reach the silk too; statuses pause while she can't be hurt and still end afterwards; Loom Lattice: webs gone, 4 threads, no damage before the pluck, one hit, a cell is safe, Exposed after; phase locks at 66% and 33% clear the floor and she touches nobody while she hangs; Widow's Crown: three needle volleys, each after gold lines, one slash through a volley adds 36 Break; dying inside the veil clears everything and nothing hatches later |
| Veil Sovereign (live) | `test_sovereign_boss`, `test_sovereign_fight` | rig parts and 480 base HP, blades never leave the hands and ribbons never stretch; the sweep warns, hits for 2, fills slowly under Freeze, and the double sweep's second warning can be parried; the charge passes through a hero who isn't pushed, hurts once, never slides out of its lane along a wall, and opens longer at a wall than on a miss; Triple Verdict's three warned lanes; rings with 4 fragile tears; Judgement Lances strike 0.9 s after their circle, walking at 170 px/s dodges all five, a Break clears them; Verdict Wall's lanes show at once, are safe for both waves, anywhere else hurts, feathers reach the far wall, a Break calls off the second wave; phase locks at 70, 40 and 10%; Last Rite in the middle of the room, immovable, +50% damage, repeating; death restores time. The free fight at the hardest attack tier: at most 120 tears in the air (measured peak 64), nothing starts over Verdict Wall's feathers, nothing left after death |
| Impact and comfort settings (live) | `test_boss_juice` | Screen Shake, Screen Flashes and Boss Damage Numbers have rows in the settings window, survive a save and load, and are obeyed (shake at 100, 25 and 0%; hit flash full, dimmed, none; numbers and poison ticks off for bosses only); the SFX volume survives a restart; with flashes off the gold parry flash still shows and a hit doesn't cover it; ordinary hits never freeze, a parry, a phase change and the kill do for their set time; the screen pulse is faint, not red, limited to two a second and gone when off; every sound differs, four moves play their family's warning, the aim lock ticks |
| Parry hint (live) | `test_parry_hint` | Only a blade hero sees it, at the first strike that can be parried and not at others; it names the bound attack key, stands above the boss bar for 4 s, comes once a fight, and never again after a parry, also after settings are loaded anew |
| First use (with `-Window`) | `test_first_use` (rows `first_use_*`) | with an empty shader cache, normally and through ANGLE: every hero, enemy, item, room and boss appears once without a frame over 33 ms and without a shader built late; keys do nothing while the effects are prepared; the second launch prepares nothing |
| Fast flashes (with `-Window`) | `test_flashes` (rows `flashes_*`) | counts opposing brightness and red changes on every 8x8 px cell in fights, boss kills and a bomb, at Screen Flashes Full and Reduced: under 80% of the area WCAG 2.2 allows, an extreme build under 100%. The counter must first find a made-up picture that breaks the rule. This is no medical promise |
| Music and the sound thread | `test_music` (rows `music_*`) | loops without a seam and in step, no mixture too loud, every mood and both pieces, silence after a death; while the test holds the sound thread, a change of volume waits for it and steady music never does; volumes are set in two files only |
| Between two rooms | `test_room_flow` | no old bullet or wave in a new room, a short thin veil, one accent for the last kill, the edge of danger for each hero; a timer that has fired lets go of its room, and all timers go through `After` |
| Rig toolkit | `test_boss_rig` | springs settle, overshoot when underdamped and anticipate with a negative response, and stay stable on a slow frame; IK keeps both lengths, clamps far targets and bends to the chosen side; a rope never stretches; feet stay planted under small moves and step while walking, never with both leg groups in the air, no group starved, no planted foot sliding and no foot left more than 3 thresholds behind, swept over 20-200 px/s at 30, 60 and 144 fps with out-of-sync feet and a squash; angle snapping; live with a fixed seed, the Weaver steps while it fights, its planted feet never slide, a teleport is caught on the frame the body jumps and its feet are put straight down under it; the afterimage pool reuses 8 copies that all fade |
| Boss spine (live) | `test_boss_spine` | the blade deflects bullets and a deflected bullet hurts enemies; a real parry cancels the sweep, makes the boss reel and adds 35 Break, while a slash at a non-parryable warning does nothing; fragile orbs pop under blades and tears; parryable needles; Exposed damage and Break gain; Slow and Freeze slow attacks (Freeze at most 1.5 s); Break decay; a Veil Break cancels a running attack (+50% damage, 2.5 s, lock); the phase lock at 70%, the invulnerable transition clears bullets, phase 2 plays only phase-2 moves; the live attack order matches the pinned lab sequence; the bullet pool is full again after the kill |
| Boss room, door to reward | `test_boss_room` | floors 1 to 3 through the real RoomManager: the shut gates are solid (walked and dashed at from all four sides), the boss neither acts nor is hurt during the intro, its guard weakens hits that come too fast to 40% and lets go after a pause, its death is announced once and opens the room, one trapdoor and one pedestal, a portal only on floor 3 |
| Boss fights | `test_boss_fights` (rows `boss_fights_*`) | bots with the real controls fight every boss as the Wanderer, Bladesmith and Pyre Acolyte: every fight ends in a kill, the Wanderer's time stays near the design target, no kit ends it in seconds, dodging keeps the hero alive, at most 120 tears in the air. `-Heavy` adds the no-dash bot (nothing needs the dash on Normal), the idle bot (standing still gets the Wanderer killed) and random item builds |
| Saving | `test_content_foundation`, `test_save_continue` | save format v3 and loading v2 files; auto-save and continue restore the exact loadout and items left lying in rooms |
| Progression database | `test_progression` | schema migration to the latest version, locked content on a fresh profile, achievements from game events, unlocks, difficulty ladder, completion marks, the tester account |
| 51 achievements | `test_progression`, `test_content_wave2`, `test_meta_progression` | each achievement with a special trigger is earned through gameplay; counter achievements are earned by raising the counter |
| Mouse | `test_mouse_aim` | real mouse events: left attacks towards the pointer at any angle, right dashes, the one pressed last of mouse and arrows wins, F only when neither is held; no click on a menu, on a HUD button or from before a pause attacks; no dash in the Oath of Steel |
| Goals after the first win | `test_goals` | any win opens the Trials; every title can be worn; a Daily Rite counts once per date; an old profile catches up at the next start without a pop-up; there is always a next goal; the fullest run-end screen fits the window, also with large text |
| Nothing gets lost | `test_nothing_lost` | every button that would end a saved run asks first; a broken save falls back to its copy; Continue keeps the bosses beaten; Restart repeats the Daily Rite or Trial |
| Freeze and champions | `test_freeze_and_champions` | a frozen enemy neither shoots nor rushes; Plague leaves a cloud that hurts; Volatile swells before it bursts |
| The first minutes | `test_first_minutes` | arrows aim and win over the attack key, old settings move once, the keys on the first floor name what is bound and fade once used, one hint at a time, every item text fits its card, no text under 12 px, the end screen names what felled the hero |
| Meta-progression | `test_meta_progression` | Soul Ash earned and spent, vestments, skins, seals, consecration, all 6 Trials' rules, titles, persistence after reload |
| Showcase demo profile | `test_showcase_demo`, `test_demo_no_trace` | unlock-all profile, fixed seed, demo runs never recorded, save and settings untouched |
| Single boss fights | `test_boss_duel` (`duel_*`), `test_duel_cloud` | no trace in any table, the saved run or the cloud; the window by keyboard alone; best time and fewest hits |
| Showcase stations | `test_stations` (`stations_*`) | each starts as planned, starts again, can't be lost, leads back to the menu |
| Glass View | `test_glass_view`, `test_only_looking` | shows the running attack and its limits; fights are identical tick by tick with and without it |
| Play Log | `test_play_log` | one file per run, right order and times, off by default |
| A hit costs something | `test_strike_back` | a struck Chaser stands and a Slime gives a little; Rally takes three swings or two shots, one attack counts once, a heart fills the wound; the slowest hero gets out of a corner |
| Relics as a share | `test_damage_shares` | damage relics add percent, shares add up and time multiplies; a volley shares the damage out, a blade swings harder |
| Fewer hearts | `test_fewer_hearts` | the chance of a heart when it helps and when not; at most two in a room, also after leaving it |
| Grave Guard | `test_grave_guard` | nothing pushes or interrupts it; its warning, arc, reach, rest and damage; freeze and death take the warning back |
| Charger's second rush | `test_second_rush` | only from floor 3, only after a miss, only at a hero in its lane, with a full warning; also off the wall that ended the first |
| One of two | `test_one_of_two` | every treasure room has two items of one role; one taken, the other crumbles; nobody takes one by accident; saves, old saves and rerolls; the starting kit is never offered |
| The Second Hand | `test_second_hand` | every 4th attack of every hero comes again from the same place, at 60%, and counts as no attack |
| Folded Veil | `test_folded_veil` | a shot goes on from the wall across, once, at 70%; corners, blades, fireballs, bell shots, stones, and the pair with Rubber Core |
| Honest Hard | `test_honest_hard` | what every foe costs on floors 1 to 9 in the three modes; a whole heart takes six coins, one Ward stops any hit |
| Guard and true texts | `test_guard_edge` | the boss bar's edge shows guard and opening, one hint once; Winter's Hymn works alone; banners stay as long as their text needs |
| Run history | `test_run_history` | every finished run is stored on this PC and its health adds up; a chosen seed is never ranked; the showcase stores nothing |
| Again, on Hard | `test_again_harder` | offered only after a plain won Normal run; the lowest health is named; it fits at every text size |
| Cloud API | `api_test` (with `-Cloud`) | accounts, score submission and validation, partitioned leaderboards, progress merge (union and max), Daily Rite validation |
| Runs waiting for the cloud | `test_offline_queue` (with `-Cloud`) | after the sign-in has expired, runs stay in the queue and the player is told to sign in; the next sign-in uploads them; only a run the server itself rejects is dropped, and the player is told so; signing out while a run is being sent doesn't lose it |
| A late answer | `test_slow_answer` (with `-Cloud`) | the server saves the run but answers after 5 s, when the game has given up: the run waits, goes out again, and the server counts it once |
| Game and server together | `test_cloud_sync_game`, `verify_game_sync` (with `-Cloud`) | the game's Daily Rite values match the server's, guest progress merges into a new account, the server holds the synced progress and the Daily Rite run |
| Balance | `test_balance_benchmark` | every hero clears a fixed wave; no hero is more than 2.5x slower than the median |

## What is not covered

- **Rendering and feel.** Headless runs have no screen. Visual changes were checked by taking
  screenshots in a windowed run during development, and by playing.
- **Code coverage.** The suites are end-to-end, so there is no line-coverage figure. The table
  above maps features to the suites that exercise them instead. Godot runs C# inside its own
  host, and measuring line coverage there would need an extra profiling tool.
- **Plain stat items.** Items that only change a stat are covered by the smoke tour (equipped
  without errors) and the generated balance sheet, not by a dedicated check each.
- **Balance beyond the first three bosses.** The benchmark measures base kits against one wave, and
  a normal run judges boss fights only on floors 1 to 3 at Normal. `-BossMatrix` measures Hard,
  Nightmare and floors 4 to 9 (`docs/boss-measurements.md`), but nothing fails on those numbers.
- **Whether a boss is fun.** The bots are regression alarms: a steady 0.25 s reaction, no panic, no
  learning. They show that a fight can be won, how long it lasts and what hits you, not how it feels.
- **Live server.** Cloud tests run only against the local Worker. The live deployment was checked
  by hand with read-only requests (health, daily, leaderboard).
