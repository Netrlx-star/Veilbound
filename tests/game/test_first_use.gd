extends SceneTree

# Nothing freezes the first time it is seen. Needs a window (run_tests.ps1 -Window) and an empty shader cache.
# FIRST_PART=heroes: every hero, enemy, item and menu once; 1, 2 or 3: the rooms and the boss of that floor; no frame over 33 ms between the start of a run and
# the last kill, and nothing is added to the shader cache after the game has prepared itself.
# FIRST_PART=again: a second launch with the cache of the first shows no bar and is ready at once.

const LIMIT := 33.0
const ACTIVES = ["astral_burst", "hourglass_of_time", "alchemists_crucible", "bloodbound_dagger", "bellshatter",
	"shadowstep_charm", "ember_censer", "crimson_chalice", "coin_eater_idol", "mirror_of_rebuke", "rite_candle", "gravecall_horn"]
const OMENS = ["omen_of_the_lantern", "omen_of_the_hearth", "omen_of_plenty", "omen_of_the_veil"]
const RELICS = ["veil_tear", "quickening_shard", "astral_boots", "soul_vessel", "ghost_needle", "twin_prism", "trinity_core",
	"death_scythe", "rubber_core", "viper_fang", "solar_core", "frost_needle", "hollow_comet", "splinterglass", "wraithglass_lens",
	"swelling_ember", "sermon_bell", "second_hand", "folded_veil", "heavy_reliquary", "thorned_rosary", "stormglass_vial", "winters_hymn", "witchfire_wick",
	"carrion_moths", "ossuary_drum", "bloodlust_sigil", "executioners_brand", "vampiric_thorn", "candle_ward", "shroud_of_ash",
	"last_vigil", "lucky_knucklebone", "gilded_edge", "tithe_purse", "gargoyle_pup", "orbiting_skull", "lantern_wisp",
	"hollowed_heart", "blindfold_veil", "gravebloom_seed", "returning_sickle", "lingering_shade", "bramble_mail", "bone_cage",
	"gravediggers_spade", "wardens_keyring", "grave_moth", "spectral_blade", "pact_of_hunger", "gamblers_eye", "bargain_of_bones", "ember_covenant"]

var gm
var results := []
var part := OS.get_environment("FIRST_PART")
var explain := OS.has_environment("FIRST_EXPLAIN")   # also prints where the time of each slow frame went

var label := "launch"
var counted := false        # the start of a run and a change of floor may take longer: the screen is dark then
var last := 0
var drawn_from := 0
var cache := Vector2i.ZERO
var slow := []
var frames := 0

func ok(label_, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label_, detail])

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	if DisplayServer.get_name() == "headless":
		print("TEST ABORT needs a window"); quit(3); return
	gm = root.get_node("GameManager")
	Engine.max_fps = 0
	RenderingServer.frame_pre_draw.connect(func(): drawn_from = Time.get_ticks_usec())
	RenderingServer.frame_post_draw.connect(on_drawn)
	last = Time.get_ticks_usec()
	run()

func on_drawn():
	var now = Time.get_ticks_usec()
	var ms = (now - last) / 1000.0
	frames += 1
	if ms > LIMIT or (explain and ms > 20.0):
		var size = shaders()
		slow.append([label, ms, counted, (now - drawn_from) / 1000.0, size - cache])
		if explain: print("SLOW %-26s %7.1f ms, drawing %7.1f, shader files +%d, bytes +%d%s" % [label, ms, (now - drawn_from) / 1000.0, size.x - cache.x, size.y - cache.y, "" if counted else " (dark)"])
		cache = size
		now = Time.get_ticks_usec()
	last = now

# Files and bytes of the shader cache
func shaders(at = "user://shader_cache") -> Vector2i:
	var sum = Vector2i.ZERO
	for f in DirAccess.get_files_at(at): sum += Vector2i(1, FileAccess.get_file_as_bytes(at.path_join(f)).size())
	for d in DirAccess.get_directories_at(at): sum += shaders(at.path_join(d))
	return sum

# With FIRST_EXPLAIN: names every program built since the last look, and what was going on
var known := {}
func look(quiet = false, at = "user://shader_cache"):
	for f in DirAccess.get_files_at(at):
		var path = at.path_join(f)
		var size = FileAccess.get_file_as_bytes(path).size()
		if not quiet and known.get(path, 0) != size: print("BUILT %-26s %s %d -> %d" % [label, path.trim_prefix("user://shader_cache/"), known.get(path, 0), size])
		known[path] = size
	for d in DirAccess.get_directories_at(at): look(quiet, at.path_join(d))

func say(what, count = true):
	if explain and not known.is_empty():
		var from = Time.get_ticks_usec()
		look()
		last += Time.get_ticks_usec() - from
	label = what; counted = count
func ticks(n): for i in n: await physics_frame
func pl():
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null
func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null
func boss():
	for e in get_nodes_in_group("enemies"):
		if e.has_method("DebugEndIntro") and not e.is_queued_for_deletion(): return e
	return null
func ready_run():
	for i in 400:
		await physics_frame
		if i > 60 and not paused and rm() != null and pl() != null: return

func start(hero, seed_code = "31337"):
	say("start of a run", false)
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(seed_code)
	gm.StartNewRun()
	await ready_run()
	pl().DebugInvincible = true

func wave():
	var names = ["FlyEnemy", "ChaserEnemy", "ShooterEnemy", "SlimeEnemy", "ChargerEnemy", "TurretEnemy", "GuardEnemy"]
	for i in names.size():
		var e = load("res://scenes/enemies/%s.tscn" % names[i]).instantiate()
		rm().CurrentRoom.add_child(e)
		e.global_position = rm().CurrentRoom.global_position + Vector2(640, 360) + Vector2.from_angle(i * TAU / names.size()) * 150

# Hits the nearest foe from close by, as fast as the hero can
func strike(seconds):
	for i in int(seconds * 60):
		await physics_frame
		var p = pl()
		var foes = get_nodes_in_group("enemies").filter(func(e): return not e.is_queued_for_deletion())
		if p == null or foes.is_empty(): continue
		var at = p.global_position
		foes.sort_custom(func(a, b): return a.global_position.distance_squared_to(at) < b.global_position.distance_squared_to(at))
		var origin = rm().CurrentRoom.global_position
		if i % 40 == 0: p.global_position = (foes[0].global_position + Vector2(0, 70)).clamp(origin + Vector2(90, 90), origin + Vector2(1190, 630))
		if i % 6 == 0: p.DebugAttack((foes[0].global_position - p.global_position).normalized())
		if i % 50 == 25: tap("dash")

func enter():
	for down in [true, false]:
		var e := InputEventKey.new()
		e.keycode = KEY_ENTER; e.physical_keycode = KEY_ENTER; e.pressed = down
		Input.parse_input_event(e)

func tap(action):
	Input.action_press(action)
	await ticks(3)
	Input.action_release(action)

func run():
	# The game prepares itself behind the dark screen
	var from = Time.get_ticks_msec()
	await process_frame   # the autoloads are ready after this script
	# Only now: the game's settings turn it on, and on the hidden desktop it holds every frame for 30 ms
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	var fader = gm.find_child("ScreenFader", true, false)
	var button := Button.new()   # stands for the menu, which is awake behind the dark screen
	var pressed := [0]
	button.pressed.connect(func(): pressed[0] += 1)
	root.add_child(button)
	button.grab_focus()
	var tries := 0
	var early := 0   # a key sent in the last frame arrives when all is ready, so only what came before counts
	while fader.has_method("DebugPreparing") and fader.DebugPreparing(): early = pressed[0]; enter(); tries += 1; await process_frame
	var took = Time.get_ticks_msec() - from
	var bar = fader.get("DebugBarShown") == true
	var own = fader.get("DebugPreparedIn")
	own = 0 if own == null else int(own * 1000)
	print("FIRST ready after %d ms, %d of them preparing, bar %s" % [took, own, bar])
	await ticks(40)
	enter(); await ticks(5)
	ok("keys do nothing until it is ready, and work then", tries > 1 and early == 0 and pressed[0] > 0, "%d tries, %d early, %d in all" % [tries, early, pressed[0]])
	button.queue_free()
	if part == "again":
		ok("the second launch shows no bar", not bar)
		ok("and is ready in 0.2 s", own <= 200, "%d ms" % own)
		finish(); return

	var prepared = shaders()
	cache = prepared
	if explain: look(true)
	gm.DebugUnlockAll()
	for hero in (8 if part == "heroes" else 0):
		await start(hero)
		say("hero %d in a room fight" % hero)
		wave()
		await strike(3.0)
		if hero == 0: await extras()
	for floor in ([int(part)] if part.is_valid_int() else []):
		await start(0)
		while gm.CurrentFloor < floor: gm.NextFloor(); await ticks(40)
		await rooms(floor)
		await fight(floor)
	say("the end", false)
	await ticks(30)

	var late = slow.filter(func(s): return s[2] and s[1] > LIMIT)
	ok("no frame over 33 ms outside the dark screen", late.is_empty(), "; ".join(late.map(func(s): return "%s %.0f ms" % [s[0], s[1]])))
	var end = shaders()
	# A program is a file of its own or at least 20 KB more in one; ANGLE saves old ones again with a few hundred bytes more
	ok("nothing was missing from the preparation", end.x == prepared.x and end.y - prepared.y < 5000, "files +%d, bytes +%d" % [end.x - prepared.x, end.y - prepared.y])
	ok("the tour was long enough to mean something", frames > 2000, str(frames))
	finish()

func extras():
	var p = pl()
	say("bomb"); p.DebugSetHealth(6); wave(); await ticks(10); await tap("place_bomb"); await ticks(150)
	say("active items")
	for id in ACTIVES: say(id); p.GrantActiveItem(id, -1); p.DebugSetCoins(20); p.DebugUseActive(); await ticks(25)
	say("omens")
	for id in OMENS: say(id); p.DebugSetOmen(id); p.UseOmen(); await ticks(25)
	say("all relics")
	for id in RELICS: say(id); p.GrantRelic(id); await ticks(3)
	for e in get_nodes_in_group("enemies"): e.queue_free()
	# Every relic at once is a load no player meets: its frames are printed, only its shaders are judged
	say("all relics in a fight", false); await ticks(3); wave(); await strike(4.0)
	say("hurt"); p.DebugInvincible = false; p.TakeDamage(1); await ticks(60)
	say("low health"); p.DebugSetHealth(1); await ticks(90)
	p.DebugSetHealth(6); p.DebugInvincible = true
	say("stats and map"); await tap("toggle_stats"); await ticks(30); await tap("toggle_stats"); await ticks(20)
	await tap("toggle_map"); await ticks(30); await tap("toggle_map"); await ticks(20)
	say("pause")
	var pause = current_scene.find_child("PauseMenu", true, false)
	if pause and pause.has_method("Open"): pause.Open(); await ticks(30); pause.Close(); paused = false; await ticks(20)
	for e in get_nodes_in_group("enemies"): e.queue_free()

func rooms(floor):
	for type in [1, 3, 4, 5, 6, 7, 8, 9]:
		var cell = rm().DebugFindRoom(type)
		if cell == Vector2i(-1, -1): continue
		say("floor %d, room of type %d" % [floor, type])
		rm().EnterRoom(cell, "center")
		await ticks(50)

func fight(floor):
	var tag = "boss %d " % floor
	say(tag + "appears")
	rm().EnterRoom(rm().DebugFindRoom(2), "bottom")
	await ticks(150)
	var b = boss()
	b.DebugEndIntro()
	b.DebugSetHealth(1000000.0)
	while true:
		say(tag + "phase %d" % b.DebugPhase()); await strike(5.0)
		var was = b.DebugPhase()
		if was == [1, 2, 2][floor - 1]: break
		say(tag + "changes to phase %d" % (was + 1)); b.TakeDamage(999999.0, false); await ticks(130)
	say(tag + "dies"); b.DebugKill(); await ticks(330)
