<#
.SYNOPSIS
    Runs Veilbound's automated tests: every game suite headless in Godot, and optionally the cloud
    API against a LOCAL Cloudflare Worker (never the live server).

.DESCRIPTION
    Safety, for every run:
      - Every suite gets its own empty profile folder in %TEMP% (its own %APPDATA%, plus a temporary
        override.cfg that names the folder VeilboundTest), so the player's saves, settings and database
        are never touched. The folders and override.cfg are removed afterwards.
      - Game suites see VEILBOUND_API_URL=http://127.0.0.1:1, so they contact no server at all.
      - Every test script also refuses to run unless it sees the isolated folder.
      - -Cloud starts `wrangler dev --local` with a throw-away database in %TEMP%; test accounts
        only ever exist there.

.PARAMETER Godot
    Path to the Godot 4.7 .NET *console* executable. Defaults to $env:GODOT.

.PARAMETER Filter
    Only run suites whose file name contains this text (e.g. "meta", or several: "meta,goals").

.PARAMETER Jobs
    How many game suites run side by side (default 1). They mostly wait for the game's clock, so 4 on a
    machine with 8 or more cores is about twice as fast. Re-run a failed suite alone before trusting the
    failure: suites measure real time, and an overloaded machine can miss their windows.

.PARAMETER Heavy
    Also run the long boss fights: 5 seeds, with and without the dash, standing still, and with item builds
    (225 more fights).

.PARAMETER BossMatrix
    Run only the boss measurements (1,680 bot fights): all 8 heroes on Normal, Hard and Nightmare, floors 1-9,
    with and without items. They measure and don't judge, so use -Report docs/boss-measurements.md, not test-results.md.

.PARAMETER Cloud
    Also run the cloud tests against a local Worker (needs Node.js and `npm install` in backend/).

.PARAMETER Window
    Also run the suites that need a real window (on a desktop of its own that nobody sees, and without sound): nothing freezes the first time it is seen (with Godot's
    normal drawing and with ANGLE, each with an empty shader cache), and nothing flashes too fast on a large area.
    Leave the computer alone meanwhile: the first ones measure single frames. One that fails is run once more, because a
    freeze of the game comes back and one from another program doesn't.

.PARAMETER Report
    Write a Markdown results table to this path (e.g. docs/test-results.md).

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tests\run_tests.ps1 -Godot C:\Godot\Godot_v4.7.2-stable_mono_win64_console.exe
#>
param(
    [string]$Godot = $env:GODOT,
    [string]$Filter = "",
    [ValidateRange(1, 16)][int]$Jobs = 1,
    [switch]$Heavy,
    [switch]$BossMatrix,
    [switch]$Cloud,
    [switch]$Window,
    [string]$Report = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

if (-not $Godot -or -not (Test-Path $Godot)) {
    Write-Host "Godot console executable not found. Pass -Godot <path> or set `$env:GODOT." -ForegroundColor Red
    exit 2
}
if (Test-Path "override.cfg") {
    Write-Host "override.cfg already exists in the project folder - refusing to overwrite it." -ForegroundColor Red
    exit 2
}

# The manifest of a computer without the private packs: the same figures, but none of their files
$noArt = Join-Path $env:TEMP "veilbound-no-art.json"
[IO.File]::WriteAllText($noArt, [IO.File]::ReadAllText((Resolve-Path "assets/art_manifest.json")).Replace("assets/licensed/", "assets/not_installed/"))

# The order is roughly the order the features were built in.
$suites = @(
    @{ File = "tests/game/test_content_foundation.gd"; Area = "Content data, hero catalog, item ids, save format v3 (and v2 loading)" },
    @{ File = "tests/game/test_combat_pipeline.gd";    Area = "Stat stack, statuses, hit pipeline, projectile behaviours, seeded item pools" },
    @{ File = "tests/game/test_heroes_wave1.gd";       Area = "Pyre Acolyte, Vow-Keeper, Mummer; Wards; charge types; wave 1 items and sets" },
    @{ File = "tests/game/test_hero_elements.gd";      Area = "Hero elements: every power fires on the right hit for the right damage and never chains, also with status relics; attack and dash sounds measured"; FixedFps = $true },
    @{ File = "tests/game/test_hero_signatures.gd";   Area = "Hero signatures: every power has its own sign and sound in the frame it strikes, one full sign every half second, what is ready is shown on the hero or the foe"; FixedFps = $true },
    @{ File = "tests/game/test_hit_weight.gd";         Area = "Hit weight: every source has the weight of the design, pauses and camera kicks follow it, burn and poison never disturb the game, status colours survive hits, low health for every hero"; FixedFps = $true },
    @{ File = "tests/game/test_hit_effects.gd";        Area = "Hit effects: every hit, kill, shot end, bomb and broken thing shows its pieces, never more than 200, bright ones gone in 0.3 s, holds end at rest, warnings stay clear"; FixedFps = $true },
    @{ File = "tests/game/test_body_motion.gd";       Area = "Movement with body: strikes seen at once, two swings with one reach, recoil, poses and dust, the body never moves with the picture"; FixedFps = $true },
    @{ File = "tests/game/test_body_motion.gd"; Name = "body_motion_plain"; Area = "Movement with body without the private art"; FixedFps = $true; Env = @{ VEILBOUND_ART_MANIFEST = $noArt } },
    @{ File = "tests/game/test_music.gd"; Name = "music_loops"; Area = "Music: ten loops of one length without a seam, no mixture too loud, every warning stands out over a boss fight, all parts in step, silence and a bell after a death, a restart brings the music back"; Env = @{ MUSIC_PART = "1" } },
    @{ File = "tests/game/test_music.gd"; Name = "music_moods"; Area = "Music: follows walk, shop, fight, last foe and boss, one part at a time goes over to the other piece, dull in a pause, no dice of the game used"; Env = @{ MUSIC_PART = "2" } },
    @{ File = "tests/game/test_room_flow.gd";         Area = "Rooms: nothing old hurts in a new room, short veil, one accent for a room's last kill, dark edge and heartbeat for every hero in danger, pickups fly and sound" },
    @{ File = "tests/game/test_sound_voices.gd";      Area = "Sound: cues are never cut off or lowered, crowds of hits stay a few voices, takes never repeat, every event is heard, volume sliders untouched" },
    @{ File = "tests/game/test_progression.gd";        Area = "Database migration, locked content, achievements, unlocks, difficulty ladder" },
    @{ File = "tests/game/test_showcase_demo.gd";      Area = "Showcase demo profile (unlock-all, fixed seed, nothing recorded)" },
    @{ File = "tests/game/test_demo_no_trace.gd";      Area = "A showcase leaves no trace: saved run, its copy and the settings file stay the same, own settings and hints come back"; FixedFps = $true },
    @{ File = "tests/game/test_boss_duel.gd"; Name = "duel_trace"; Area = "A boss fought again from the menu leaves no trace: won, lost, restarted while it falls apart, closed, left; save, settings, database and profile stay the same, and the next run counts"; FixedFps = $true; Timeout = 90; Env = @{ DUEL_PART = "trace" } },
    @{ File = "tests/game/test_boss_duel.gd"; Name = "duel_fight"; Area = "A boss fought again is the one of a run on each difficulty; a plain hero at a door, no hit in the entrance, nothing in the room after it, both fall at once, wishes during a fade, the Mummer's kit stays"; FixedFps = $true; Timeout = 90; Env = @{ DUEL_PART = "fight" }; UserArgs = @("--seed=777") },
    @{ File = "tests/game/test_boss_duel.gd"; Name = "duel_window"; Area = "The window FACE THEM AGAIN and the page after a fight: what is open when, keyboard alone, again, harder, other boss, the Mummer's kit, one file each in the Play Log"; FixedFps = $true; Timeout = 90; Env = @{ DUEL_PART = "window" } },
    @{ File = "tests/game/test_boss_duel.gd"; Name = "duel_best"; Area = "Paths and bests of the single fights: a Path without the win, only there; best time and fewest hits kept apart, only wins, own rows for Path and difficulty, none on the demo profile"; FixedFps = $true; Timeout = 120; Env = @{ DUEL_PART = "best" } },
    @{ File = "tests/game/test_stations.gd"; Name = "stations_start"; Area = "Showcase stations: each starts as planned, ten restarts, F5 in every part of a fade, in pause, map and settings"; FixedFps = $true; Env = @{ STATION_PART = "start" } },
    @{ File = "tests/game/test_stations.gd"; Name = "stations_fall"; Area = "Showcase stations: twenty falls, a killing blow in a leap, a hit-stop and at the boss's death, one exit to the menu, back to the menu when nobody plays"; FixedFps = $true; Env = @{ STATION_PART = "fall" } },
    @{ File = "tests/game/test_stations.gd"; Name = "stations_menu"; Area = "The game started with --showcase: only stations, Settings and Exit, no question to the server"; FixedFps = $true; Env = @{ STATION_PART = "menu" }; UserArgs = @("--showcase") },
    @{ File = "tests/game/test_glass_view.gd"; Area = "Glass View: says what the attack data, the limits and the room's plan say; only in a demo run"; FixedFps = $true },
    @{ File = "tests/game/test_play_log.gd"; Area = "Play Log: no file while off; on, one file per run with every line of the design and no names"; FixedFps = $true; Timeout = 60 },
    @{ File = "tests/game/test_run_history.gd"; Area = "Every finished run is remembered on this PC: health adds up, relics in order, chosen seed never ranked, showcase stores nothing, old database upgraded"; FixedFps = $true; UserArgs = @("--seed=77") },
    @{ File = "tests/game/test_damage_sources.gd"; Area = "Every hit counts for its own source, together exactly what the foes lost; Continue goes on, an old save stays unknown"; FixedFps = $true; Timeout = 60 },
    @{ File = "tests/game/test_damage_shares.gd"; Area = "A damage relic is the same share for every hero in any order; more shots share the damage out, a blade and the fireball swing harder"; FixedFps = $true; Timeout = 60 },
    @{ File = "tests/game/test_fewer_hearts.gd"; Area = "Ordinary foes drop fewer hearts, at most two a room, for each hero's own kind of health; champions and bosses as before"; FixedFps = $true; Timeout = 60 },
    @{ File = "tests/game/test_grave_guard.gd"; Area = "The Grave Guard warns, strikes only inside its arc, rests and is open then; Freeze and death take the blow back; every hero can walk out of it"; FixedFps = $true; Timeout = 90 },
    @{ File = "tests/game/test_second_rush.gd"; Area = "A Charger from floor 3 on rushes once more if it missed and the hero is in its lane: fully warned, shorter, then a longer daze"; FixedFps = $true; Timeout = 90 },
    @{ File = "tests/game/test_one_of_two.gd"; Area = "A treasure room offers two items of one role: take one and the other crumbles, also after coming back, Rite Candle, Continue and with an old save"; FixedFps = $true; Timeout = 120 },
    @{ File = "tests/game/test_guest_room.gd"; Area = "Guest rooms: one dead end per floor beside a fight, and nothing else changes; the Bell of Trial once and twice, its champions, gifts and Continue; none in Trials and older runs"; FixedFps = $true; Timeout = 180 },
    @{ File = "tests/game/test_wager.gd"; Area = "The Wager: three coins that the next fight brings few hits; every blow counts, also after Continue; won, lost, in debt, and no hero can pay with their life"; FixedFps = $true; Timeout = 180 },
    @{ File = "tests/game/test_swap_altar.gd"; Area = "The Swap Altar: offers fixed at the first visit, as rare and nothing in common, one swap; every relic that can be given leaves nothing behind; fixed hearts and Continue"; FixedFps = $true; Timeout = 180 },
    @{ File = "tests/game/test_dark_way.gd"; Area = "The dark way down: the same floor with one more foe per fight and two more champions that leave nothing, its two relics after the last fight, Continue, none in older runs"; FixedFps = $true; Timeout = 180 },
    @{ File = "tests/game/test_second_hand.gd"; Area = "The Second Hand: every 4th attack again after 0.9 s from the old place at 60%, no attack of its own, gone with the room"; FixedFps = $true; Timeout = 90 },
    @{ File = "tests/game/test_folded_veil.gd"; Area = "Folded Veil: a shot goes on from the wall across, once, at 70%, corners too; no attack of its own, and with Rubber Core it folds, then bounces"; FixedFps = $true; Timeout = 90 },
    @{ File = "tests/game/test_strike_back.gd"; Area = "A struck Chaser stands firm, Rally takes three swings or two shots, one attack counts once, a heart fills the wound, nobody is stuck in a corner"; FixedFps = $true },
    @{ File = "tests/game/test_end_page.gd"; Area = "YOUR RUN beside the end screen says what is stored: build, relics, damage shares, one attack, health; both windows fit at every text size"; FixedFps = $true; Timeout = 60 },
    @{ File = "tests/game/test_burdens.gd"; Name = "burdens_rules"; Area = "Burdens: who has them, each rule for itself, kept by Continue, never ranked, never in a Daily Rite, a Trial or the showcase"; FixedFps = $true; Timeout = 150; Env = @{ BURDEN_PART = "rules" } },
    @{ File = "tests/game/test_burdens.gd"; Name = "burdens_seed"; Area = "The same seed gives the same three floors with and without burdens"; FixedFps = $true; Timeout = 150; Env = @{ BURDEN_PART = "seed" } },
    @{ File = "tests/game/test_burdens.gd"; Name = "burdens_menu"; Area = "Burdens in the menu, the HUD, the end page; Heavy Blows is grey on Hard; again on Hard keeps the others"; FixedFps = $true; Timeout = 60; Env = @{ BURDEN_PART = "menu" } },
    @{ File = "tests/game/test_hero_paths.gd"; Name = "paths_frame"; Area = "Paths: open after a win with the hero, kept by Continue, in the Chronicle, never ranked, never in a Daily Rite, a Trial or the showcase, an old save has none"; FixedFps = $true; Timeout = 150; Env = @{ PATH_PART = "frame" } },
    @{ File = "tests/game/test_hero_paths.gd"; Name = "paths_anvil"; Area = "Anvil: a tap 0.8x leaves a Bleed, returns and parries nothing; the held half circle 2.25x bursts it, returns shots and parries; charge time, walking, dash, Rally"; FixedFps = $true; Timeout = 150; Env = @{ PATH_PART = "anvil" } },
    @{ File = "tests/game/test_hero_paths.gd"; Name = "paths_stars"; Area = "Hanging Stars: 0.6x out and back, hangs at 60% of the range, comes home when you stop, 2.5 s, six at most, through walls; Bright Star, pierce, sickle, Gravebloom, Second Hand"; FixedFps = $true; Timeout = 150; Env = @{ PATH_PART = "stars" } },
    @{ File = "tests/game/test_hero_paths.gd"; Name = "paths_behind"; Area = "Left Behind: the form that is left repeats three attacks for 30% at the foe nearest to it, 3 s, one at a time; no mark, relic, Rally or returned shot; dash 1.5 s"; FixedFps = $true; Timeout = 150; Env = @{ PATH_PART = "behind" } },
    @{ File = "tests/game/test_foe_dice.gd"; Area = "Foes move by their own dice: decoration and art packs change no fight"; FixedFps = $true; Timeout = 60 },
    @{ File = "tests/game/test_chronicle.gd"; Area = "The Chronicle with 500 runs: no long frame, filters and sums against a count by hand, open, delete one or all, a guest sees no account"; Timeout = 60 },
    @{ File = "tests/game/test_again_harder.gd"; Area = "After a won Normal run the end screen tells the lowest health and offers Hard; never otherwise, and it still fits"; FixedFps = $true },
    @{ File = "tests/game/test_guard_edge.gd"; Area = "The boss bar shows the guard and its openings, one hint once, Winter's Hymn works alone, banners stay as long as their text needs"; FixedFps = $true },
    @{ File = "tests/game/test_honest_hard.gd"; Area = "What every foe costs on floors 1 to 9 in the three modes; a whole heart takes six coins on Hard, one Ward stops any hit"; FixedFps = $true },
    @{ File = "tests/game/test_play_log.gd"; Name = "play_log_showcase"; Area = "Play Log: always off with --showcase"; FixedFps = $true; Timeout = 60; Env = @{ LOG_PART = "showcase" }; UserArgs = @("--showcase") },
    @{ File = "tests/game/test_only_looking.gd"; Name = "only_looking_goliath"; Area = "Watching changes nothing: four seeded Goliath fights are the same tick by tick with and without it"; FixedFps = $true; Env = @{ LOOK_BOSS = "0"; LOOK_SEEDS = "4" } },
    @{ File = "tests/game/test_only_looking.gd"; Name = "only_looking_weaver"; Area = "Watching changes nothing: three seeded Weaver fights are the same tick by tick with and without it"; FixedFps = $true; Env = @{ LOOK_BOSS = "1"; LOOK_SEEDS = "3" } },
    @{ File = "tests/game/test_only_looking.gd"; Name = "only_looking_sovereign"; Area = "Watching changes nothing: three seeded Sovereign fights are the same tick by tick with and without it"; FixedFps = $true; Env = @{ LOOK_BOSS = "2"; LOOK_SEEDS = "3" } },
    @{ File = "tests/game/test_boss_fights.gd"; Name = "stations_build"; Area = "Showcase station 3: with its six relics the Sovereign still takes a bot at least 45 s (5 seeds)"; Env = @{ FIGHT_BOSSES = "2"; FIGHT_HEROES = "0"; FIGHT_BOTS = "dodge"; FIGHT_KITS = "station"; FIGHT_SEEDS = "5"; FIGHT_RELICS = "splinterglass,death_scythe,hollow_comet,gargoyle_pup,soul_vessel,astral_boots" }; FixedFps = $true },
    @{ File = "tests/game/test_content_wave2.gd";      Area = "Stormcantor, Tithe Warden, Sundered; trinkets and Omens; wave 2 items, sets, achievements" },
    @{ File = "tests/game/test_meta_progression.gd";   Area = "Soul Ash, Reliquary (vestments, skins, seals, consecration), Trials" },
    @{ File = "tests/game/test_goals.gd";              Area = "Goals after the first win: Trials, titles, Daily dates, old profiles, next goals" },
    @{ File = "tests/game/test_mouse_aim.gd";          Area = "Mouse: left attacks towards the pointer, right dashes, last pressed of mouse and arrows wins, no click from a menu attacks"; FixedFps = $true },
    @{ File = "tests/game/test_projectile_rules.gd";    Area = "Proc-depth guard, bouncing shots, boomerang shots" },
    @{ File = "tests/game/test_save_continue.gd";      Area = "Auto-save and continue restores the loadout and synergies" },
    @{ File = "tests/game/test_floor_layout.gd";       Area = "40 generated floors: boss, treasure, shop and secret room on every floor" },
    @{ File = "tests/game/test_seeded_rooms.gd";       Area = "The same seed gives the same rooms, enemies, obstacles, drops and shop wares in any walking order, Normal and Nightmare"; FixedFps = $true },
    @{ File = "tests/game/test_content_version.gd";   Area = "The dungeon's version: a run keeps the one it started with, a Daily Rite from an older one is on no board, the same number always gives the same four floors"; FixedFps = $true },
    @{ File = "tests/game/test_map_key.gd";            Area = "Tab opens the stats, the map key opens and closes the map, both can be rebound, texts name the right key"; FixedFps = $true },
    @{ File = "tests/game/test_shop_lock.gd";          Area = "Key-locked shop: shut without a key, one key opens it for good (also after continue), Warden's Keyring"; FixedFps = $true },
    @{ File = "tests/game/test_boss_blows.gd";      Area = "Boss blows: each has a sound of its own and never the hero's sword, each bullet pattern one soft sound, dust and chips, fist and blade are at their target when it hurts" },
    @{ File = "tests/game/test_boss_phases.gd";     Area = "Phase changes: the floor is 20% darker while the boss can't be hurt, its light is not, and its figure stays damaged"; FixedFps = $true },
    @{ File = "tests/game/test_boss_finale.gd";     Area = "The staged boss kill: times, six parts, one burst, nothing hurts the hero, dash jumps ahead, pause, leaving, restarting and quitting at any moment"; FixedFps = $true },
    @{ File = "tests/game/test_item_banner.gd";     Area = "The banner of a found item: small, any key, mouse button or gamepad input closes it, and the hero keeps walking with the same press"; FixedFps = $true },
    @{ File = "tests/game/test_parry_hint.gd";      Area = "The parry hint: only for blade heroes, at a strike that can be parried, once a fight in at most three fights, gone for good after a parry"; FixedFps = $true },
    @{ File = "tests/game/test_freeze_and_champions.gd"; Area = "A frozen foe can't act and warns anew afterwards, a frozen rush ends; Plague clouds are marked and hurt once, Volatile bodies swell first, a won room is clean"; FixedFps = $true },
    @{ File = "tests/game/test_nothing_lost.gd";    Area = "No button deletes a run without asking, a broken save falls back to the last good one, beaten bosses still pay after Continue, Restart repeats the Daily or Trial"; FixedFps = $true },
    @{ File = "tests/game/test_first_minutes.gd";  Area = "The first ten minutes: arrows beat F and old settings move once, real key names on the first floor, a card for every free item, a name for every hit, one hint at a time, no text under 12 px"; FixedFps = $true },
    @{ File = "tests/game/test_win_stays.gd"; Area = "Boss 3 beaten is a win, however the run ends: portal, death on floor 4, restart, Continue, a new run, killed at the blow; one win, one mark, one line; the first win says that a Path is open"; FixedFps = $true; Timeout = 240 },
    @{ File = "tests/game/test_way_down.gd";         Area = "The way down: trapdoor, portal and relic after returning, continuing and quitting at the kill; nobody falls who stood there; shop prices after continuing"; FixedFps = $true },
    @{ File = "tests/game/test_coins_and_shops.gd";  Area = "Coins and shops: every room pays its share of the purse once, a boss pays, one ware at half price, bought wares stay sold, the tab and its debt"; FixedFps = $true },
    @{ File = "tests/game/test_secret_room.gd";        Area = "Secret room generation, bomb reveal, loot" },
    @{ File = "tests/game/test_foes_and_stones.gd";   Area = "No stone is a safe place: Chaser, Slime and Fly reach a standing hero on every side of every block, Chasers are awake at once, a Turret has no spot it never hits, shots break pots"; FixedFps = $true },
    @{ File = "tests/game/test_room_layouts.gd"; Name = "room_layouts_1"; Area = "The six drawn rooms of floor 1 in all mirrorings: nothing at a door, fair places, a free reward; foes reach a hero who walks and one who stands at any side of any stone"; FixedFps = $true; Env = @{ LAYOUT_PART = "1" } },
    @{ File = "tests/game/test_room_layouts.gd"; Name = "room_layouts_2"; Area = "The six drawn rooms of floor 2 in all mirrorings: nothing at a door, fair places, a free reward; foes reach a hero who walks and one who stands at any side of any stone"; FixedFps = $true; Env = @{ LAYOUT_PART = "2" } },
    @{ File = "tests/game/test_room_layouts.gd"; Name = "room_layouts_3"; Area = "The six drawn rooms of floor 3 in all mirrorings: nothing at a door, fair places, a free reward; foes reach a hero who walks and one who stands at any side of any stone"; FixedFps = $true; Env = @{ LAYOUT_PART = "3" } },
    @{ File = "tests/game/test_floor_plan.gd";        Area = "What the seed deals to 1600 runs: no room and no group twice, as many foes as before, fair places, few Shooters and Turrets, two fights before each boss"; FixedFps = $true },
    @{ File = "tests/game/test_enemies.gd";            Area = "Charger telegraph and charge, stationary Turret" },
    @{ File = "tests/game/test_sovereign_boss.gd";     Area = "Veil Sovereign on the spine: rig, sweeps and parries, charge through the hero, Triple Verdict, fragile rings, Judgement Lances, Verdict Wall's safe lane, phase locks, Last Rite"; Timeout = 300 },
    @{ File = "tests/game/test_sovereign_fight.gd";    Area = "Veil Sovereign's free fight at the hardest attack tier: at most 120 tears in the air, no move over a passing Verdict Wall, clean death"; Timeout = 300 },
    @{ File = "tests/game/test_boss_patterns.gd";      Area = "Boss data audit (warnings, gaps, drift, openings) at every tier, pattern math, pinned attack order for a seed, deck shuffles independent of position" },
    @{ File = "tests/game/test_boss_spine.gd";         Area = "Boss spine live: blade deflects, parry, fragile and parryable bullets, Exposed, Freeze, Veil Break, phase lock and transition, bullet pool"; Timeout = 300 },
    @{ File = "tests/game/test_goliath_boss.gd";       Area = "Veil Goliath on the spine: rig, Crater Leap (follow, lock, flight, landing, shockwave, Exposed), Ember Retch, Knuckle Sweep, phase 2 Cinder Rain, Retch+, Twin Leap" },
    @{ File = "tests/game/test_weaver_boss.gd";        Area = "Shadow Weaver on the spine: Veil Step, breakable webs and egg sacs, brood cap, Loom Lattice, phase locks, Widow's Crown needles, clean death"; Timeout = 300 },
    @{ File = "tests/game/test_boss_juice.gd";        Area = "Comfort settings (screen shake, flashes, boss damage numbers) saved and obeyed, parry cue kept at every setting, freezes and pale pulses on parry, Break, phase change and kill, a sound for every warning" },
    @{ File = "tests/game/test_boss_rig.gd";           Area = "Rig toolkit (springs, IK, chain, gait, snapping, afterimages) and the Weaver's planted feet" },
    @{ File = "tests/game/test_boss_rules.gd";         Area = "Boss intro gate, no hit-stop on boss hits, knockback resistance, attack warnings, seeded boss decisions"; Timeout = 300 },
    @{ File = "tests/game/test_boss_deaths.gd";        Area = "All 3 bosses: death dissolve, cleanup, time restored" },
    @{ File = "tests/game/test_smoke_tour.gd";         Area = "Smoke tour: all 8 heroes with every relic, active, trinket and Omen, floors 1-3"; Timeout = 300 },
    @{ File = "tests/game/test_boss_room.gd";          Area = "Boss room from door to reward on floors 1-3: solid gates, intro, the boss's guard, trapdoor, pedestal, portal"; Timeout = 300 },
    @{ File = "tests/game/test_boss_forms.gd"; Area = "The bosses' other faces: one of two in every three floors, none in Trials, stations, the demo or older runs, their names, first moves and decks, and the Weaver's skin (a shadow until it warns, broken or fired, gone with her)"; FixedFps = $true },
    @{ File = "tests/game/test_boss_fights.gd"; Name = "boss_fights_goliath"; Area = "Bots fight the Veil Goliath (Normal, Wanderer, Bladesmith, Pyre Acolyte, 3 seeds each): fight length, survival, tears in the air"; Env = @{ FIGHT_BOSSES = "0"; FIGHT_HEROES = "0,1,2"; FIGHT_BOTS = "dodge"; FIGHT_KITS = "kit"; FIGHT_SEEDS = "3" }; FixedFps = $true },
    @{ File = "tests/game/test_boss_fights.gd"; Name = "boss_fights_weaver"; Area = "Bots fight the Shadow Weaver (Normal, Wanderer, Bladesmith, Pyre Acolyte, 3 seeds each): fight length, survival, tears in the air"; Env = @{ FIGHT_BOSSES = "1"; FIGHT_HEROES = "0,1,2"; FIGHT_BOTS = "dodge"; FIGHT_KITS = "kit"; FIGHT_SEEDS = "3" }; FixedFps = $true },
    @{ File = "tests/game/test_boss_fights.gd"; Name = "boss_fights_sovereign"; Area = "Bots fight the Veil Sovereign (Normal, Wanderer, Bladesmith, Pyre Acolyte, 3 seeds each): fight length, survival, tears in the air"; Env = @{ FIGHT_BOSSES = "2"; FIGHT_HEROES = "0,1,2"; FIGHT_BOTS = "dodge"; FIGHT_KITS = "kit"; FIGHT_SEEDS = "3" }; FixedFps = $true }
)
# The balance benchmark: one process per hero, so the run doesn't wait minutes for a single suite. The Mummer's kit is random
$benchHeroes = [ordered]@{ wanderer = 0; bladesmith = 1; pyre = 2; vowkeeper = 3; stormcantor = 5; tithe = 6; sundered = 7 }
foreach ($h in $benchHeroes.Keys) {
    $suites += @{ File = "tests/game/test_balance_benchmark.gd"; Name = "balance_$h"; Timeout = 300
        Area = "Balance benchmark: $h against the same fixed wave, 3 trials (clear time, damage taken)"; Env = @{ BENCH_HEROES = "$($benchHeroes[$h])" } }
}
if ($Heavy) {
    foreach ($b in @("goliath", "weaver", "sovereign")) { foreach ($h in @("wanderer", "bladesmith", "pyre")) {
        $suites += @{ File = "tests/game/test_boss_fights.gd"; Name = "boss_fights_heavy_${b}_$h"; Timeout = 900; FixedFps = $true
            Area = "Heavy: $h against the $b, 5 seeds, with and without the dash, standing still, base kit and item builds"
            Env = @{ FIGHT_BOSSES = "$(@('goliath','weaver','sovereign').IndexOf($b))"; FIGHT_HEROES = "$(@('wanderer','bladesmith','pyre').IndexOf($h))"
                     FIGHT_BOTS = "dodge,nodash,idle"; FIGHT_KITS = "kit,build"; FIGHT_SEEDS = "5" } }
    } }
}
# Suites with a window. Alone: they measure time, so nothing else may run beside them
$windowSuites = @()
if ($Window) {
    $parts = [ordered]@{ heroes = "every hero, enemy, active item, omen and relic"; "1" = "the rooms and boss of floor 1"; "2" = "the rooms and boss of floor 2"; "3" = "the rooms and boss of floor 3" }
    foreach ($driver in @("opengl3", "opengl3_angle")) {
        $tag = if ($driver -eq "opengl3") { "" } else { "_angle" }
        $how = if ($driver -eq "opengl3") { "normal drawing" } else { "drawing through ANGLE" }
        foreach ($p in $parts.Keys) {
            $windowSuites += @{ File = "tests/game/test_first_use.gd"; Name = "first_use_$p$tag"; Window = $true; Alone = $true; Driver = $driver
                Area = "No freeze at first sight, empty shader cache, ${how}: $($parts[$p])"; Env = @{ FIRST_PART = $p }; Profile = "first_use_$p$tag" }
        }
        # The second launch, with what the first one left behind
        $windowSuites += @{ File = "tests/game/test_first_use.gd"; Name = "first_use_again$tag"; Window = $true; Alone = $true; Driver = $driver
            Area = "The second launch has nothing to prepare, $how"; Env = @{ FIRST_PART = "again" }; Profile = "first_use_heroes$tag"; KeepProfile = $true }
    }
    foreach ($mode in @("Full", "Reduced")) { foreach ($p in @("heroes", "goliath", "weaver", "sovereign", "build", "paths")) {
        $windowSuites += @{ File = "tests/game/test_flashes.gd"; Name = "flashes_${p}_$($mode.ToLower())"; Window = $true; FixedFps = $true; Timeout = 400
            Area = "Fast flashes stay on a small area, Screen Flashes ${mode}: $p"; Env = @{ FLASH_PART = $p; FLASH_MODE = $mode } }
    } }
}
if ($BossMatrix) {
    $suites = @(foreach ($b in 0..2) { foreach ($h in 0..7) {
        $boss = @("goliath", "weaver", "sovereign")[$b]
        $hero = @("wanderer", "bladesmith", "pyre", "vowkeeper", "mummer", "stormcantor", "tithe", "sundered")[$h]
        $base = @{ FIGHT_BOSSES = "$b"; FIGHT_HEROES = "$h"; FIGHT_SEEDS = "5"; FIGHT_JUDGE = "0"; FIGHT_BOTS = "dodge"; FIGHT_KITS = "kit,build"; FIGHT_DIFFICULTIES = "0,1,2"; FIGHT_LOOPS = "0" }
        $parts = @(
            @{ Name = "modes"; Area = "floors 1-3, Normal, Hard and Nightmare, base kit and item builds"; Env = @{} },
            @{ Name = "bots"; Area = "Normal, without the dash and standing still"; Env = @{ FIGHT_BOTS = "nodash,idle"; FIGHT_KITS = "kit"; FIGHT_DIFFICULTIES = "0" } },
            @{ Name = "endless"; Area = "floors 4-9, Normal, Hard and Nightmare, item builds"; Env = @{ FIGHT_KITS = "build"; FIGHT_LOOPS = "1,2" } })
        foreach ($p in $parts) {
            $fightEnv = $base.Clone(); foreach ($k in $p.Env.Keys) { $fightEnv[$k] = $p.Env[$k] }
            @{ File = "tests/game/test_boss_fights.gd"; Name = "matrix_${boss}_${hero}_$($p.Name)"; Timeout = 1800; FixedFps = $true; Area = "${hero} against the ${boss}: $($p.Area)"; Env = $fightEnv }
        }
    } })
}
function Get-SuiteName($Suite) { if ($Suite.Name) { $Suite.Name } else { [IO.Path]::GetFileNameWithoutExtension($Suite.File) } }
# A second launch needs the first one, which fills its profile
$firstLaunch = @{}
foreach ($s in $windowSuites) { if ($s.Profile -and -not $s.KeepProfile) { $firstLaunch[$s.Profile] = $s } }
if ($Filter) {
    # "goals,parry" picks both; the picked suites run side by side (-Jobs)
    function Test-Wanted($suite) { foreach ($part in $Filter -split ",") { if ($suite.File -like "*$part*" -or $suite.Name -like "*$part*") { return $true } }; return $false }
    $suites = @($suites | Where-Object { Test-Wanted $_ })
    $picked = @($windowSuites | Where-Object { Test-Wanted $_ })
    $needed = @($picked | Where-Object { $_.KeepProfile } | ForEach-Object { $_.Profile })
    $windowSuites = @($windowSuites | Where-Object { $picked -contains $_ -or $needed -contains $_.Name })
}

$scratch = Join-Path $env:TEMP "veilbound-tests"
New-Item -ItemType Directory -Force $scratch | Out-Null
$profiles = Join-Path $scratch "profiles"
$running = New-Object System.Collections.Generic.List[object]
$results = New-Object System.Collections.Generic.List[object]
$bench = New-Object System.Collections.Generic.List[string]

# Starts Godot with its own %APPDATA%, which is where the game's user:// folder lives: processes that run
# side by side never share a profile, and the player's real one is out of reach
function Start-Godot([string[]]$GodotArgs, [string]$ProfileDir, [string]$Out, [string]$Err, [bool]$KeepProfile = $false, [bool]$Hidden = $false) {
    if (-not $KeepProfile -and (Test-Path $ProfileDir)) { Remove-Item $ProfileDir -Recurse -Force }
    New-Item -ItemType Directory -Force $ProfileDir | Out-Null
    $realAppData = $env:APPDATA
    try {
        $env:APPDATA = $ProfileDir
        $program = $Godot
        if ($Hidden) { $program = "powershell.exe"; $GodotArgs = @("-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "`"$PSScriptRoot\run_hidden.ps1`"", "`"$Godot`"") + $GodotArgs }
        $p = Start-Process -FilePath $program -ArgumentList $GodotArgs -PassThru -NoNewWindow -RedirectStandardOutput $Out -RedirectStandardError $Err
    } finally { $env:APPDATA = $realAppData }
    $null = $p.Handle   # keeps the exit code readable in Windows PowerShell 5
    return $p
}

# Ends a program with everything it started. It may be gone already: taskkill's complaint must not end the run
function Stop-Tree([int]$Id) {
    $ErrorActionPreference = "Continue"
    & taskkill.exe /PID $Id /T /F 2>&1 | Out-Null
}

function Start-Suite($Suite) {
    $name = Get-SuiteName $Suite
    $run = [pscustomobject]@{
        Suite = $Suite; Name = $name; Process = $null; Watch = [Diagnostics.Stopwatch]::StartNew()
        Timeout = $(if ($Suite.Timeout) { $Suite.Timeout } else { 300 })
        ProfileDir = Join-Path $profiles $(if ($Suite.Profile) { $Suite.Profile } else { $name }); Out = Join-Path $scratch "$name.log"; Err = Join-Path $scratch "$name.err"
    }
    # FixedFps: the game runs as fast as the computer allows, 1/60 s of game time a frame (suites that count game time)
    $screen = if ($Suite.Window) { @("--audio-driver", "Dummy", "--resolution", "1280x720", "--rendering-driver", $(if ($Suite.Driver) { $Suite.Driver } else { "opengl3" })) } else { @("--headless") }
    $godotArgs = @($screen) + $(if ($Suite.FixedFps) { @("--fixed-fps", "60") } else { @() }) + @("--path", ".", "-s", "res://$($Suite.File)") + $(if ($Suite.UserArgs) { @("--") + $Suite.UserArgs } else { @() })
    $before = @{}   # the caller's own values, put back afterwards (null removes the variable)
    try {
        if ($Suite.Env) { foreach ($k in $Suite.Env.Keys) { $before[$k] = [Environment]::GetEnvironmentVariable($k); [Environment]::SetEnvironmentVariable($k, $Suite.Env[$k]) } }
        $run.Process = Start-Godot $godotArgs $run.ProfileDir $run.Out $run.Err ([bool]$Suite.KeepProfile) ([bool]$Suite.Window)
    } finally { foreach ($k in $before.Keys) { [Environment]::SetEnvironmentVariable($k, $before[$k]) } }
    return $run
}

function Complete-Suite($Run, [bool]$TimedOut) {
    $Run.Watch.Stop()
    $lines = @(Get-Content $Run.Out, $Run.Err -ErrorAction SilentlyContinue)
    $passes = @($lines | Where-Object { $_ -match '^TEST PASS' }).Count
    $fails = @($lines | Where-Object { $_ -match '^TEST FAIL' })
    $errors = @($lines | Where-Object { $_ -match 'SCRIPT ERROR|^ERROR: |Unhandled exception|NullReferenceException' })
    $aborted = @($lines | Where-Object { $_ -match '^TEST (ABORT|TIMEOUT)' })
    $ok = (-not $TimedOut) -and $Run.Process.ExitCode -eq 0 -and $fails.Count -eq 0 -and $errors.Count -eq 0 -and $aborted.Count -eq 0
    $checks = if ($passes + $fails.Count -gt 0) { "$passes/$($passes + $fails.Count)" } else { "runs clean" }
    $seconds = [int]$Run.Watch.Elapsed.TotalSeconds
    Write-Host ("{0,-28} {1,-5} {2,-10} {3,5}s" -f $Run.Name, $(if ($ok) { "PASS" } else { "FAIL" }), $checks, $seconds) `
        -ForegroundColor $(if ($ok) { "Green" } else { "Red" })
    if ($TimedOut) { Write-Host "    timed out after $($Run.Timeout) s" -ForegroundColor DarkYellow }
    foreach ($l in ($fails + $errors + $aborted | Select-Object -First 6)) { Write-Host "    $l" -ForegroundColor DarkYellow }
    if (-not $Run.Suite.Profile) { Remove-Item $Run.ProfileDir -Recurse -Force -ErrorAction SilentlyContinue }
    return [pscustomobject]@{ Suite = $Run.Name; Area = $Run.Suite.Area; Ok = $ok; Checks = $checks; Seconds = $seconds; Lines = $lines }
}

# Runs suites, at most $MaxJobs at a time, and returns their results in the order of the list
function Invoke-Suites($List, [int]$MaxJobs) {
    $queue = New-Object System.Collections.Queue
    # Side by side, the long suites (those with their own time limit) go first so the run doesn't end waiting for one
    $order = if ($MaxJobs -gt 1) { @($List | Where-Object { $_.Timeout }) + @($List | Where-Object { -not $_.Timeout }) } else { $List }
    foreach ($s in $order) { $queue.Enqueue($s) }
    $done = @{}
    while ($queue.Count -gt 0 -or $running.Count -gt 0) {
        while ($queue.Count -gt 0 -and $running.Count -lt $MaxJobs) { $running.Add((Start-Suite $queue.Dequeue())) }
        Start-Sleep -Milliseconds 200
        foreach ($r in $running.ToArray()) {
            $timedOut = (-not $r.Process.HasExited) -and $r.Watch.Elapsed.TotalSeconds -gt $r.Timeout
            if (-not $r.Process.HasExited -and -not $timedOut) { continue }
            if ($timedOut) { Stop-Tree $r.Process.Id }   # with the programs it started
            $r.Process.WaitForExit()
            [void]$running.Remove($r)
            $done[$r.Name] = Complete-Suite $r $timedOut
        }
    }
    foreach ($s in $List) { $done[(Get-SuiteName $s)] }
}

Write-Host "Building C#..." -ForegroundColor Cyan
dotnet build Veilbound.csproj -nologo -v q | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host "Build failed." -ForegroundColor Red; exit 1 }

"[application]`n`nconfig/use_custom_user_dir=true`nconfig/custom_user_dir_name=`"VeilboundTest`"`n" | Set-Content "override.cfg" -Encoding ascii
$oldApi = $env:VEILBOUND_API_URL
$wrangler = $null; $slowServer = $null
# A program that crashes leaves a report here, which shows the place (a rare crash can't be repeated)
$crashes = Join-Path $scratch "crashes"
New-Item -ItemType Directory -Force $crashes | Out-Null
$crashesBefore = @(Get-ChildItem $crashes -Filter *.dmp | ForEach-Object { $_.Name })
$dumpEnv = @{ DOTNET_DbgEnableMiniDump = "1"; DOTNET_DbgMiniDumpType = "1"; DOTNET_DbgMiniDumpName = "$crashes\%p.dmp" }
$oldDumpEnv = @{}
foreach ($k in $dumpEnv.Keys) { $oldDumpEnv[$k] = [Environment]::GetEnvironmentVariable($k); [Environment]::SetEnvironmentVariable($k, $dumpEnv[$k]) }
try {
    $env:VEILBOUND_API_URL = "http://127.0.0.1:1"   # game suites: no server at all

    # Import first: a fresh clone has no .godot cache, and new scripts need their ids
    Write-Host "Importing the project..." -ForegroundColor Cyan
    # The importer is the editor: it saves every script that is open in a tab there, and would turn its spaces into tabs
    New-Item -ItemType Directory -Force (Join-Path $profiles "import\Godot") | Out-Null
    "[gd_resource type=`"EditorSettings`" format=3]`n`n[resource]`ntext_editor/behavior/files/convert_indent_on_save = false`n" |
        Set-Content (Join-Path $profiles "import\Godot\editor_settings-4.7.tres") -Encoding ascii
    $ip = Start-Godot @("--headless", "--path", ".", "--import") (Join-Path $profiles "import") (Join-Path $scratch "import.log") (Join-Path $scratch "import.err") $true
    if (-not $ip.WaitForExit(600000)) { Stop-Process -Id $ip.Id -Force; throw "The Godot import did not finish." }

    # The balance sheet is generated from the game's data, so it is refreshed on every run
    $bp = Start-Godot @("--headless", "--path", ".", "-s", "res://tests/write_balance_sheet.gd") (Join-Path $profiles "balance") (Join-Path $scratch "balance.log") (Join-Path $scratch "balance.err")
    if ($bp.WaitForExit(120000) -and $bp.ExitCode -eq 0) { Write-Host "Balance sheet regenerated (docs/balance.md)." -ForegroundColor Cyan }
    else { Write-Host "Balance sheet could not be regenerated." -ForegroundColor DarkYellow }
    foreach ($r in @(Invoke-Suites $suites $Jobs)) {
        $results.Add($r)
        foreach ($l in $r.Lines) { if ($l -match "^BENCH ") { $bench.Add($l) } }
    }
    # Side by side what counts pictures, one after the other what measures time
    foreach ($r in @(Invoke-Suites @($windowSuites | Where-Object { -not $_.Alone }) $Jobs)) { $results.Add($r) }
    foreach ($s in @($windowSuites | Where-Object { $_.Alone })) {
        $r = @(Invoke-Suites @($s) 1)[0]
        if (-not $r.Ok) {
            Write-Host "    once more, in case another program was in the way" -ForegroundColor DarkYellow
            if ($s.KeepProfile) { $null = Invoke-Suites @($firstLaunch[$s.Profile]) 1 }   # or it would be a third launch
            $r = @(Invoke-Suites @($s) 1)[0]
        }
        $results.Add($r)
    }
    # The heroes compared with each other: no one more than 2.5x slower than the median
    $clear = @($bench | ForEach-Object { if ($_ -match '^BENCH (\S+) clear_s=([\d.]+)') { [pscustomobject]@{ Hero = $Matches[1]; Time = [double]::Parse($Matches[2], [Globalization.CultureInfo]::InvariantCulture) } } } | Sort-Object Time)
    if ($clear.Count -gt 1) {
        $median = $clear[[int][Math]::Floor($clear.Count / 2)].Time
        $slow = @($clear | Where-Object { $_.Time -gt $median * 2.5 })
        $color = if ($slow.Count -eq 0) { "Green" } else { "Red" }
        Write-Host ("{0,-28} {1,-5} {2}" -f "balance_compare", $(if ($slow.Count -eq 0) { "PASS" } else { "FAIL" }), "$($clear.Count - $slow.Count)/$($clear.Count)") -ForegroundColor $color
        foreach ($s in $slow) { Write-Host "    $($s.Hero) needs $($s.Time) s, median $median s" -ForegroundColor DarkYellow }
        $results.Add([pscustomobject]@{ Suite = "balance_compare"; Area = "Balance benchmark: no hero more than 2.5x slower than the median"; Ok = $slow.Count -eq 0; Checks = "$($clear.Count - $slow.Count)/$($clear.Count)"; Seconds = 0; Lines = @() })
    }

    if ($Cloud) {
        Write-Host "Starting a local Worker with a throw-away database..." -ForegroundColor Cyan
        if (Get-NetTCPConnection -LocalPort 8787 -State Listen -ErrorAction SilentlyContinue) { throw "Port 8787 is already in use." }
        $d1 = Join-Path $scratch ("d1-" + [guid]::NewGuid().ToString("N").Substring(0, 8))
        Push-Location backend
        $ErrorActionPreference = "Continue"   # wrangler prints warnings on stderr; they are not failures
        try {
            npx.cmd wrangler d1 execute veilbound-db --local --persist-to $d1 --file=./schema.sql 2>&1 | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "Creating the local database failed." }
            Get-ChildItem migrations\*.sql | Sort-Object Name | ForEach-Object {
                npx.cmd wrangler d1 execute veilbound-db --local --persist-to $d1 --file="./migrations/$($_.Name)" 2>&1 | Out-Null
                if ($LASTEXITCODE -ne 0) { throw "Migration $($_.Name) failed on the local database." }
            }
            $wrangler = Start-Process -FilePath "npx.cmd" -ArgumentList @("wrangler", "dev", "--local", "--persist-to", $d1, "--port", "8787") `
                -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $scratch "wrangler.log") -RedirectStandardError (Join-Path $scratch "wrangler.err")
        } finally { Pop-Location }
        $up = $false
        for ($i = 0; $i -lt 60 -and -not $up; $i++) {
            Start-Sleep -Seconds 1
            try { $up = (Invoke-RestMethod "http://127.0.0.1:8787/api/health" -TimeoutSec 2).ok -eq $true } catch { }
        }
        if (-not $up) { throw "The local Worker did not start (see $scratch\wrangler.err)." }

        # API tests (accounts, scores, progress sync, Daily Rite validation)
        $sw = [Diagnostics.Stopwatch]::StartNew()
        $api = @(node tests/cloud/api_test.mjs 2>&1 | ForEach-Object { "$_" })
        $apiPass = @($api | Where-Object { $_ -cmatch '^TEST PASS' }).Count; $apiFail = @($api | Where-Object { $_ -cmatch '^TEST FAIL' })
        $apiOk = $LASTEXITCODE -eq 0 -and $apiFail.Count -eq 0 -and $apiPass -gt 0
        Write-Host ("{0,-28} {1,-5} {2,-10} {3,5}s" -f "api_test (Worker)", $(if ($apiOk) { "PASS" } else { "FAIL" }), "$apiPass/$($apiPass + $apiFail.Count)", [int]$sw.Elapsed.TotalSeconds) -ForegroundColor $(if ($apiOk) { "Green" } else { "Red" })
        foreach ($l in ($apiFail | Select-Object -First 6)) { Write-Host "    $l" -ForegroundColor DarkYellow }
        $results.Add([pscustomobject]@{ Suite = "api_test"; Area = "Worker API: accounts, scores, validation, progress merge, Daily Rite"; Ok = $apiOk; Checks = "$apiPass/$($apiPass + $apiFail.Count)"; Seconds = [int]$sw.Elapsed.TotalSeconds })

        # The game itself against the local Worker: guest merge, sync, a Daily Rite run, then a server-side check
        $daily = Invoke-RestMethod "http://127.0.0.1:8787/api/daily"
        $env:P5_DAILY = "$($daily.date)|$($daily.seed)|$($daily.heroClass)"
        $env:VEILBOUND_API_URL = "http://127.0.0.1:8787"
        $sync = @(Invoke-Suites @(@{ File = "tests/cloud/test_cloud_sync_game.gd"; Area = "Game against the local Worker: account, guest merge, sync, Daily Rite run" }) 1)[0]
        $results.Add($sync)
        foreach ($r in @(Invoke-Suites @(@{ File = "tests/cloud/test_offline_queue.gd"; Area = "Runs waiting for the cloud survive an expired sign-in" }) 1)) { $results.Add($r) }
        # The same through a server that saves the run but answers after the game has given up
        $slowServer = Start-Process -FilePath "node" -ArgumentList "tests/cloud/slow_server.mjs" -PassThru -WindowStyle Hidden
        $env:VEILBOUND_API_URL = "http://127.0.0.1:8788"
        foreach ($r in @(Invoke-Suites @(@{ File = "tests/cloud/test_slow_answer.gd"; Area = "A run whose answer came too late is sent again and counted once" },
            @{ File = "tests/cloud/test_duel_cloud.gd"; Area = "A boss fought again while signed in: the server's answer in the middle of it is kept with its ash, and the fight sends nothing" }) 2)) { $results.Add($r) }
        Stop-Process -Id $slowServer.Id -Force -ErrorAction SilentlyContinue; $slowServer = $null
        $user = (($sync.Lines | Where-Object { $_ -match '^USER ' } | Select-Object -First 1) -replace '^USER ', '').Trim()
        if ($user) {
            $v = @(node tests/cloud/verify_game_sync.mjs $user 2>&1 | ForEach-Object { "$_" })
            $vFail = @($v | Where-Object { $_ -cmatch ' FAIL' }); $vPass = @($v | Where-Object { $_ -cmatch ' PASS' }).Count
            $vOk = $vFail.Count -eq 0 -and $vPass -gt 0
            Write-Host ("{0,-28} {1,-5} {2,-10}" -f "server-side check", $(if ($vOk) { "PASS" } else { "FAIL" }), "$vPass/$($vPass + $vFail.Count)") -ForegroundColor $(if ($vOk) { "Green" } else { "Red" })
            $results.Add([pscustomobject]@{ Suite = "verify_game_sync"; Area = "Server holds the game's progress and Daily Rite run (not on the standard board)"; Ok = $vOk; Checks = "$vPass/$($vPass + $vFail.Count)"; Seconds = 0 })
        }
    }
}
finally {
    Remove-Item "override.cfg" -Force -ErrorAction SilentlyContinue   # first: it must never stay behind
    if ($slowServer) { Stop-Process -Id $slowServer.Id -Force -ErrorAction SilentlyContinue }
    if ($wrangler) { Stop-Tree $wrangler.Id }
    foreach ($r in $running.ToArray()) { if (-not $r.Process.HasExited) { Stop-Tree $r.Process.Id; $r.Process.WaitForExit() } }   # interrupted
    if (Test-Path $profiles) { Remove-Item $profiles -Recurse -Force -ErrorAction SilentlyContinue }
    $env:VEILBOUND_API_URL = $oldApi
    foreach ($k in $oldDumpEnv.Keys) { [Environment]::SetEnvironmentVariable($k, $oldDumpEnv[$k]) }
    foreach ($c in @(Get-ChildItem $crashes -Filter *.dmp | Where-Object { $crashesBefore -notcontains $_.Name })) { Write-Host "A program crashed: $($c.FullName)" -ForegroundColor Yellow }
    Remove-Item Env:P5_DAILY -ErrorAction SilentlyContinue
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Host ""
Write-Host ("{0} of {1} suites passed." -f ($results.Count - $failed), $results.Count) -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })

if ($Report) {
    $md = New-Object System.Text.StringBuilder
    [void]$md.AppendLine("# Veilbound $(if ($BossMatrix) { 'boss measurements' } else { 'test results' })")
    [void]$md.AppendLine("")
    [void]$md.AppendLine("Generated by ``tests/run_tests.ps1`` on $(Get-Date -Format 'yyyy-MM-dd HH:mm') (Godot $((& $Godot --version) | Select-Object -First 1)).")
    [void]$md.AppendLine("")
    [void]$md.AppendLine("**$($results.Count - $failed) of $($results.Count) suites passed.** Checks are the individual assertions in each suite; ""runs clean"" means the suite has no assertions and passes when it finishes without any script or engine error.")
    [void]$md.AppendLine("")
    [void]$md.AppendLine("| Suite | What it covers | Result | Checks | Time |")
    [void]$md.AppendLine("|---|---|---|---|---|")
    foreach ($r in $results) {
        [void]$md.AppendLine("| ``$($r.Suite)`` | $($r.Area) | $(if ($r.Ok) { 'pass' } else { '**FAIL**' }) | $($r.Checks) | $($r.Seconds) s |")
    }
    if (@($bench | Where-Object { $_ -match ' clear_s=' }).Count -gt 0) {
        [void]$md.AppendLine("")
        [void]$md.AppendLine("## Balance benchmark")
        [void]$md.AppendLine("")
        [void]$md.AppendLine("Each hero with its base kit on floor 1 against the same wave of 8 enemies (3 Chasers, 2 Shooters, 2 Flies, 1 Charger), same seed, 3 trials with the wave rotated. A bot plays with the real controls. Median of the 3 trials; damage in hearts (a hit absorbed by a Ward, or 3 of the Tithe Warden's coins, counts as half a heart, like an ordinary hit).")
        [void]$md.AppendLine("")
        [void]$md.AppendLine("| Hero | Clear time (s) | Damage taken (hearts) | Trials (s) |")
        [void]$md.AppendLine("|---|---|---|---|")
        foreach ($b in $bench) {
            if ($b -match '^BENCH (\S+) clear_s=([\d.]+) damage_hearts=([\d.]+) trials=(.*)$') {
                [void]$md.AppendLine("| $($Matches[1]) | $($Matches[2]) | $($Matches[3]) | $($Matches[4]) |")
            }
        }
    }
    if (@($bench | Where-Object { $_ -match ' time_s=' }).Count -gt 0) {
        [void]$md.AppendLine("")
        [void]$md.AppendLine("## Boss fights")
        [void]$md.AppendLine("")
        [void]$md.AppendLine("Bots with the real controls and a 0.25 s reaction time. Medians, in game time. ""Lived"": the damage stayed under the hero's starting health (Wards and the Tithe Warden's coins included), with no healing. A fight is stopped after 300 s. *idle* stands still and is stopped after 60 s: see ""Won"". *kit*: the hero as it starts; *build*: plus 2 random relics per floor.")
        [void]$md.AppendLine("")
        [void]$md.AppendLine("| Boss | Hero | Bot | Items | Difficulty | Floor | Time (s) | Damage (hearts) | Lived | Won | Breaks | Most tears |")
        [void]$md.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|")
        # With -Heavy a fight can be measured twice: keep the row with the most seeds
        $fights = [ordered]@{}
        foreach ($b in $bench) {
            if ($b -match '^BENCH (\S+ \S+ \S+ \S+ \S+ f\d+) time_s=.* survived=\d+/(\d+)') {
                $key = $Matches[1]; $seeds = [int]$Matches[2]
                if (-not $fights.Contains($key) -or $fights[$key].Seeds -lt $seeds) { $fights[$key] = @{ Seeds = $seeds; Line = $b } }
            }
        }
        foreach ($b in $fights.Values.Line) {
            if ($b -match '^BENCH (\S+) (\S+) (\S+) (\S+) (\S+) f(\d+) time_s=([\d.]+) damage_hearts=([\d.]+) survived=(\S+) won=(\S+) breaks=(\d+) peak_tears=(\d+)') {
                [void]$md.AppendLine("| " + ((1..12 | ForEach-Object { $Matches[$_] }) -join " | ") + " |")
            }
        }
    }
    [IO.File]::WriteAllText((Join-Path $root $Report), $md.ToString().Replace("`r`n", "`n"))
    Write-Host "Report written to $Report"
}
exit $(if ($failed -eq 0) { 0 } else { 1 })
