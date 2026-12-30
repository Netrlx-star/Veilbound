extends SceneTree

# Rooms and the hero's own state: no old bullet in a new room, the veil is short and thin, a room's last kill has one accent that
# ends at the door, the edge of the screen and the heartbeat follow the danger of each hero, pickups fly and sound. Real time.
var gm
var audio
var sm
var results := []

func ok(label: String, cond: bool, detail = "") -> void:
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish() -> void:
	var fails := 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize() -> void:
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	audio = root.get_node("AudioManager")
	sm = root.get_node("SettingsManager")
	run()

func ticks(n: int) -> void:
	for i in n: await physics_frame

func secs(s: float) -> void:
	var at := Time.get_ticks_msec()
	while Time.get_ticks_msec() - at < s * 1000.0: await process_frame

func pl():
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func start(hero: int, run_seed := "77") -> void:
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(run_seed)
	gm.StartNewRun()
	await secs(0.45)
	while pl() == null or rm() == null or rm().CurrentRoom == null: await physics_frame
	await ticks(5)

func veil() -> float: return current_scene.get_node("RoomVeil").DebugDark()
func edge(): return current_scene.get_node("DangerEdge")
func foes() -> Array: return get_nodes_in_group("enemies").filter(func(e): return not e.is_queued_for_deletion() and rm().CurrentRoom.is_ancestor_of(e))
func bullets() -> int: return get_nodes_in_group("enemy_projectiles").filter(func(b): return not b.is_queued_for_deletion() and b.visible).size()

func bullet(at: Vector2):
	var b = load("res://scenes/enemies/EnemyProjectile.tscn").instantiate()
	current_scene.add_child(b)
	b.global_position = at
	return b

func run() -> void:
	await ticks(10)
	await rooms()
	await last_kill()
	await danger()
	await pickups()
	finish()

func rooms() -> void:
	await start(0)
	pl().DebugInvincible = true
	var cells := [rm().DebugFindRoom(3), rm().DebugFindRoom(1), rm().DebugFindRoom(4)]
	for i in 5: bullet(Vector2(200 + 100 * i, 300))
	await ticks(1)
	var before := bullets()
	rm().EnterRoom(cells[0], "center")
	ok("room_is_there_at_once", rm().CurrentRoomPos == cells[0])
	await ticks(1)
	ok("no_old_bullet_in_a_new_room", before == 5 and bullets() == 0, "%d %d" % [before, bullets()])
	var wave = load("res://scripts/bosses/GoliathShockwave.cs").new()
	wave.add_to_group("boss_shockwaves")
	current_scene.add_child(wave)
	rm().EnterRoom(cells[2], "center")
	ok("no_old_wave_in_a_new_room", wave.HitHero and wave.is_queued_for_deletion())
	# The veil: thin from the first frame, under 20 % after 0.09 s, gone after 0.18 s
	rm().EnterRoom(cells[1], "center")
	var first := veil()
	await process_frame   # the first picture
	var at := Time.get_ticks_usec()
	var late := 0.0
	var gone := 0.0
	while Time.get_ticks_usec() - at < 400000:
		await process_frame
		var t := (Time.get_ticks_usec() - at) / 1e6
		if t > 0.092: late = maxf(late, veil())
		if veil() > 0.0: gone = t
	ok("veil_is_short_and_thin", first > 0.55 and first < 0.601 and late < 0.2 and gone < 0.21, "%.2f %.2f %.3f s" % [first, late, gone])
	ok("nothing_waits_behind_the_veil", not paused and Engine.time_scale == 1.0)
	# 50 quick changes leave nothing behind
	var nodes := current_scene.get_child_count()
	for i in 50:
		rm().EnterRoom(cells[i % 3], "center")
		await process_frame
	await secs(0.5)
	ok("fifty_changes_leave_nothing", veil() == 0.0 and Engine.time_scale == 1.0 and current_scene.get_child_count() <= nodes + 3, "%.2f %d %d" % [veil(), nodes, current_scene.get_child_count()])

	gm.NextFloor()
	var most := 0.0
	for i in 12:
		most = maxf(most, veil())
		await process_frame
	ok("a_new_floor_has_the_veil", most > 0.4, most)

# A timer with something to do is made by Later.After alone. A tween's end has the same danger (the warm-up of ScreenFader is a node)
func scan(path: String, unsafe: Array) -> void:
	for f in DirAccess.get_files_at(path):
		if not f.ends_with(".cs") or f == "Later.cs": continue
		var lines := FileAccess.get_file_as_string(path + "/" + f).split("\n")
		for i in lines.size():
			if lines[i].contains("Timeout +=") or lines[i].contains("\"timeout\"") or lines[i].contains("SignalName.Timeout") \
					or (lines[i].contains(".Finished +=") and f != "ScreenFader.cs"): unsafe.append("%s:%d" % [f, i + 1])
	for d in DirAccess.get_directories_at(path): scan(path + "/" + d, unsafe)

func last_kill() -> void:
	await start(0)
	pl().DebugInvincible = true
	rm().EnterRoom(rm().DebugFindRoom(1), "center")
	await secs(0.3)
	var chimes: int = audio.DebugPlayed("RoomClear")
	var swells: int = audio.DebugPlayed("RoomSwell")
	pl().global_position = rm().CurrentRoom.global_position + Vector2(640, 360)
	for e in foes(): e.TakeDamage(99999.0, false)
	ok("last_kill_slows_and_swells", Engine.time_scale <= 0.35 and audio.DebugPlayed("RoomSwell") == swells + 1 and audio.DebugPlayed("RoomClear") == chimes, Engine.time_scale)
	ok("doors_open_at_once", rm().CurrentRoom.IsCleared)
	var limit := Time.get_ticks_msec() + 2000
	while audio.DebugPlayed("RoomClear") == chimes and Time.get_ticks_msec() < limit: await process_frame
	ok("chime_follows", audio.DebugPlayed("RoomClear") == chimes + 1 and Engine.time_scale < 1.0)
	# The timer of the chime is over, so the room must be free of it: .NET's clean-up removes what is left from its own thread
	var left: Array = rm().CurrentRoom.get_incoming_connections().filter(func(c): return c["signal"].get_name() == "timeout")
	ok("a_timer_that_fired_lets_go_of_the_room", left.is_empty(), left.size())
	var unsafe := []
	scan("res://scripts", unsafe)
	ok("timers_only_through_After", unsafe.is_empty(), unsafe)
	await secs(0.2)
	ok("time_is_back", Engine.time_scale == 1.0, Engine.time_scale)
	# Leaving at once: the chime comes at the door, the slow motion ends, and nothing sounds twice
	await start(1)
	pl().DebugInvincible = true
	rm().EnterRoom(rm().DebugFindRoom(1), "center")
	await secs(0.3)
	chimes = audio.DebugPlayed("RoomClear")
	for e in foes(): e.TakeDamage(99999.0, false)
	await secs(0.1)
	rm().EnterRoom(rm().DebugFindRoom(3), "center")
	ok("the_door_ends_it", audio.DebugPlayed("RoomClear") == chimes + 1 and Engine.time_scale == 1.0, "%d %s" % [audio.DebugPlayed("RoomClear") - chimes, Engine.time_scale])
	await secs(0.5)
	ok("told_once", audio.DebugPlayed("RoomClear") == chimes + 1)
	# A boss has its own slow motion and no swell
	swells = audio.DebugPlayed("RoomSwell")
	rm().EnterRoom(rm().DebugFindRoom(2), "center")
	await secs(0.5)
	for e in foes(): if e.has_method("DebugKill"): e.DebugKill()
	await secs(1.5)
	ok("no_swell_for_a_boss", audio.DebugPlayed("RoomSwell") == swells)
	# The hero falls just after, or just before, the last foe: nothing is won
	for before in [false, true]:
		await start(0)
		rm().EnterRoom(rm().DebugFindRoom(1), "center")
		pl().DebugInvincible = true
		await secs(0.3)
		chimes = audio.DebugPlayed("RoomClear")
		swells = audio.DebugPlayed("RoomSwell")
		pl().DebugInvincible = false
		pl().DebugSetHealth(1)
		if before: pl().TakeDamage(1)
		for e in foes(): e.TakeDamage(99999.0, false)
		if not before: pl().TakeDamage(1)
		await secs(0.4)
		ok("the_dead_win_nothing_%s" % before, rm().CurrentRoom.IsCleared and audio.DebugPlayed("RoomClear") == chimes and audio.DebugPlayed("RoomSwell") == swells + (0 if before else 1))
		await secs(1.2)
		paused = false

# health, wards, coins -> in danger?
func danger() -> void:
	var rows := [[0, 6, 0, 0, false], [0, 2, 0, 0, true], [0, 2, 1, 0, false], [1, 3, 0, 0, false], [1, 2, 0, 0, true], [2, 2, 0, 9, true],
		[3, 1, 2, 0, false], [3, 1, 0, 0, true], [4, 1, 0, 0, true], [5, 1, 0, 0, true], [6, 1, 0, 3, false], [6, 1, 0, 0, true], [7, 2, 0, 0, true]]
	var wrong := []
	var hero := -1
	for row in rows:
		if row[0] != hero:
			hero = row[0]
			await start(hero)
			pl().DebugInvincible = true
		pl().DebugSetDanger(row[1], row[2], row[3])
		await secs(0.5)
		if (edge().DebugLow() == 1.0) != row[4] or (edge().DebugDark() > 0.0) != row[4]: wrong.append("%s %.2f" % [row, edge().DebugLow()])
	ok("danger_of_every_hero", wrong.is_empty(), str(wrong))
	# A hit darkens the edge for 0.3 s, also when a Ward pays; and not with flashes off
	await start(0)
	pl().DebugSetDanger(6, 1, 0)
	pl().DebugInvincible = false
	pl().TakeDamage(1)
	await process_frame
	await process_frame
	var dark: float = edge().DebugDark()
	await secs(0.4)
	ok("a_ward_that_pays_darkens_too", dark > 0.4 and edge().DebugDark() == 0.0, "%.2f %.2f" % [dark, edge().DebugDark()])
	sm.SetScreenFlashes(0)
	await secs(0.8)
	pl().TakeDamage(1)
	await process_frame
	await process_frame
	ok("flashes_off_no_hurt_edge", edge().DebugDark() == 0.0, edge().DebugDark())
	pl().DebugInvincible = true
	pl().DebugSetDanger(1, 0, 0)
	await secs(0.6)
	ok("flashes_off_keeps_the_low_edge", edge().DebugDark() > 0.3)
	sm.SetScreenFlashes(2)
	# The heartbeat: about once a second, and it can be switched off for good
	var beats: int = audio.DebugPlayed("Heartbeat")
	await secs(3.0)
	ok("heart_beats_once_a_second", absi(audio.DebugPlayed("Heartbeat") - beats - 3) <= 1, audio.DebugPlayed("Heartbeat") - beats)
	ok("music_is_dulled", audio.get_node("MusicDirector").DebugDull() == 1.0)
	sm.SetLowHealthBeat(false)
	sm.SaveSettings()
	sm.LoadSettings()
	beats = audio.DebugPlayed("Heartbeat")
	await secs(1.4)
	ok("heartbeat_stays_off", sm.LowHealthBeat == false and audio.DebugPlayed("Heartbeat") == beats and edge().DebugDark() > 0.3)
	sm.SetLowHealthBeat(true)
	pl().DebugSetDanger(6, 0, 0)
	await secs(0.6)
	ok("healed_and_clear_again", edge().DebugDark() == 0.0 and audio.get_node("MusicDirector").DebugDull() < 0.6)

func pickups() -> void:
	await start(0)
	pl().DebugInvincible = true
	pl().DebugSetDanger(3, 0, 0)
	for row in [[0, "HeartPickup"], [1, "Coin"], [2, "BombPickup"], [3, "KeyPickup"]]:
		var p = load("res://scripts/items/ConsumablePickup.cs").new()
		p.Type = row[0]
		current_scene.add_child(p)
		p.global_position = pl().global_position + Vector2(400, 0)
		await ticks(2)
		var before: int = audio.DebugPlayed(row[1])
		var held := str(pl().DebugSnapshot())
		var at: Vector2 = p.global_position
		p.TryCollect(pl())
		ok("counts_and_sounds_at_once_" + row[1], audio.DebugPlayed(row[1]) == before + 1 and str(pl().DebugSnapshot()) != held)
		await secs(0.09)
		var sprite = p.get_node("Sprite2D") if is_instance_valid(p) else null
		ok("only_the_picture_flies_" + row[1], sprite != null and p.global_position == at and sprite.global_position.distance_to(at) > 60.0)
		await secs(0.15)
		ok("gone_" + row[1], not is_instance_valid(p))
	# Taken while it still pops up: it flies at its full size
	var drop = load("res://scripts/items/ConsumablePickup.cs").new()
	current_scene.add_child(drop)
	drop.Initialize(pl().global_position + Vector2(400, 0), 0, 0, 1)
	pl().DebugSetDanger(3, 0, 0)
	await process_frame
	drop.TryCollect(pl())
	await process_frame
	var icon = drop.get_node("Sprite2D")
	ok("a_fresh_drop_flies_at_full_size", icon.scale.x > 1.0, icon.scale.x)
