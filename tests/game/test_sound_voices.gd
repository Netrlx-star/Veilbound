extends SceneTree

# Sound: who may cut off whom, how many sounds a crowd of hits makes, the dip under a cue, takes that never repeat, limits every
# new sound keeps so it can't be taken for a warning, and one check for each event that used to be silent. Runs in real time.
const CUE := 1
const LIGHT := 1
const MEDIUM := 2
const HEAVY := 3
const FLESH := 0
const SLIME := 1
const NEW := ["HitTick", "HitLight", "HitMedium", "HitHeavy", "MatFlesh", "MatSlime", "MatWings", "MatStone", "MatShell", "MatMetal",
	"KillWet", "KillHeavy", "KillBrittle", "WallHit", "PotBreak", "RockBreak", "OrbPop", "WebBreak", "EggBreak", "EggLay", "WardBreak",
	"CoinHit", "BombPlace", "BombFuse", "NotPossible", "Bell", "Bellshatter", "Horn", "Fireball", "Censer", "SlimeLeap", "SlimeLand",
	"ShooterWarn", "EnemyDash", "ChargerCrash", "BossRush", "BossImpact", "BossBurst",
	"StoneSwing", "CinderBlast", "SilkSnap", "NeedleSting", "GreatBlade", "WallCrash", "WingBeat", "BurstFan", "BurstRing", "BurstSpiral", "BossCrack", "AnvilCut", "StarsHome", "BoneStrike", "ShellBreak", "DoorClose", "DoorOpen", "NextFloor", "Defeat"]

var gm
var audio
var lab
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
	lab = load("res://scripts/systems/SoundLab.cs").new()
	run()

func ticks(n: int) -> void:
	for i in n: await physics_frame

# At least this long on the real clock too: after a stutter a timer ends early, and the game drops sounds that repeat too soon
func secs(s: float) -> void:
	var start := Time.get_ticks_msec()
	await create_timer(s, true, false, true).timeout
	while Time.get_ticks_msec() - start < s * 1000.0: await process_frame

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
	gm.EndRun(false)
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(run_seed)
	gm.StartNewRun()
	await ticks(5)
	while pl() == null or rm() == null or rm().CurrentRoom == null: await physics_frame
	await ticks(60)
	pl().DebugInvincible = true
	clear()
	await ticks(5)

func clear() -> void:
	for g in ["enemies", "player_projectiles", "enemy_projectiles"]:
		for e in get_nodes_in_group(g): e.queue_free()

func enemy(kind: String, offset: Vector2):
	var f = load("res://scenes/enemies/%sEnemy.tscn" % kind).instantiate()
	rm().CurrentRoom.add_child(f)
	f.global_position = pl().global_position + offset
	return f

func bus(name: String) -> float: return AudioServer.get_bus_volume_db(AudioServer.get_bus_index(name))

# True if the sound plays (again) within some seconds after the action
func heard(sound: String, act: Callable, wait := 1.0) -> bool:
	var before: int = audio.DebugPlayed(sound)
	act.call()
	var end := Time.get_ticks_msec() + int(wait * 1000)
	while Time.get_ticks_msec() < end:
		if audio.DebugPlayed(sound) > before: return true
		await process_frame
	return audio.DebugPlayed(sound) > before

func run() -> void:
	await ticks(10)
	voices()
	crowd()
	recordings()
	await mixing()
	await events()
	await doors()
	await refusals()
	finish()

func voices() -> void:
	# A cue plays, then 50 hits of every kind
	lab.Reset()
	var cue: int = lab.Take(CUE)
	for i in 50: lab.Take(2 + i % 5)
	ok("fifty_hits_never_stop_a_cue", lab.Playing(cue) == CUE)
	var ordinary := 0
	for v in 24: if lab.Playing(v) > CUE: ordinary += 1
	ok("ordinary_sounds_leave_six_voices", ordinary == 18, ordinary)
	# Full of important sounds: a less important one is dropped, a cue still plays
	lab.Reset()
	for i in 18: lab.Take(2)
	ok("less_important_is_dropped", lab.Take(3) == -1 and lab.Take(6) == -1)
	var first: int = lab.Take(2)
	ok("equal_one_replaces_the_oldest", first == 0, first)
	var cues := []
	for i in 6: cues.append(lab.Take(CUE))
	ok("six_cues_need_nobody_to_stop", cues.min() >= 18, str(cues))
	ok("seventh_cue_stops_an_ordinary_sound", lab.Take(CUE) == 1)
	# The least important goes first, whatever its age
	lab.Reset()
	for i in 17: lab.Take(3)
	var menu: int = lab.Take(6)
	ok("least_important_goes_first", lab.Take(3) == menu)
	lab.Reset()
	for i in 24: lab.Take(CUE)
	ok("only_a_cue_stops_a_cue", lab.Take(2) == -1 and lab.Take(CUE) == 0)
	var wrong := []
	for n in audio.DebugSoundNames():
		var is_cue: bool = n.begins_with("Warn") or n in ["GoldCue", "AimLock", "Parry", "PlayerHurt", "ChargerWarn", "GuardWarn", "BossIntro", "PhaseShift", "VeilBreak", "BossDeath"]
		if (lab.Priority(n) == CUE) != is_cue or lab.Priority(n) < 1 or lab.Priority(n) > 6: wrong.append(n)
	ok("only_warnings_and_big_moments_are_cues", wrong.is_empty(), str(wrong))

func crowd() -> void:
	lab.Reset()
	var parts := []
	for i in 8:
		var s: String = lab.Hit(1000 + i, HEAVY, i % 4, true)
		if s != "": parts.append_array(s.split(","))
	ok("bomb_on_eight_foes_is_four_voices", parts.size() == 4 and parts.count("body") == 1 and parts.count("kill") == 1 and parts.count("material") == 2, str(parts))
	lab.Reset()
	ok("stronger_hit_takes_over", lab.Hit(1000, LIGHT, FLESH, false) == "body,material" and lab.Hit(1010, HEAVY, FLESH, false) == "stronger body" and lab.Hit(1020, MEDIUM, SLIME, false) == "material")
	ok("next_moment_sounds_again", lab.Hit(1060, LIGHT, FLESH, false) == "body,material")
	lab.Reset()
	var n := 0
	for ms in range(1000, 5000, 50): if lab.Hit(ms, 0, FLESH, false) == "body": n += 1
	ok("ticks_at_most_twice_a_second", n == 8, n)
	ok("tick_that_kills_is_heard", lab.Hit(5010, 0, FLESH, true).contains("kill"))

func recordings() -> void:
	ok("all_recordings_differ", audio.DebugSoundProblems() == "", audio.DebugSoundProblems())
	var s := {}
	for n in audio.DebugSoundNames(): s[n] = audio.DebugSoundStats(n)
	var light: float = 10 * log(pow(10, s["HitLight"].loudness / 10) + pow(10, s["MatFlesh"].loudness / 10)) / log(10)
	var heavy: float = 10 * log(pow(10, s["HitHeavy"].loudness / 10) + pow(10, (s["MatFlesh"].loudness + 2.5) / 10)) / log(10)
	var levels := {"tick": s["HitTick"].loudness - light, "heavy": heavy - light, "kill": s["KillHeavy"].loudness - light, "hurt": s["PlayerHurt"].loudness - light}
	ok("levels_of_the_design", absf(levels.tick + 12) < 1 and absf(levels.heavy - 3) < 1 and absf(levels.kill - 2) < 1 and absf(levels.hurt - 5) < 1, str(levels))
	ok("heavier_is_longer_and_lower", s["HitLight"].length < s["HitMedium"].length and s["HitMedium"].length < s["HitHeavy"].length \
		and s["HitLight"].centre > s["HitMedium"].centre and s["HitMedium"].centre > s["HitHeavy"].centre, "%s %s %s" % [s["HitLight"], s["HitMedium"], s["HitHeavy"]])
	# Nothing new may be taken for a warning (the Shooter's is one, a quiet one): it doesn't rise, doesn't ring above 1 kHz, and differs from every cue
	var bad := []
	for n in NEW:
		if s[n].rise > 1.15 and n != "ShooterWarn": bad.append("%s rises %.2f" % [n, s[n].rise])
		if s[n].high_tone > 0.6: bad.append("%s rings %.2f" % [n, s[n].high_tone])
		for c in s:
			if lab.Priority(c) != CUE: continue
			if absf(s[n].tone - s[c].tone) < 0.2 and absf(log(s[n].rise / s[c].rise)) < 0.2 and absf(log(s[n].pitch / s[c].pitch)) < 0.12 and absf(log(s[n].centre / s[c].centre)) < 0.12:
				bad.append("%s is like %s" % [n, c])
	ok("new_sounds_are_no_warnings", bad.is_empty(), str(bad))
	# The hero attacks keep their limits in all four takes
	bad = []
	for e in ["Star", "Steel", "Flame", "Frost", "Foxfire", "Bolt", "Coin", "Spirit", "Shadow"]:
		if audio.DebugTakes(e + "Attack") != 4: bad.append(e + " takes")
		for t in audio.DebugTakes(e + "Attack"):
			var a = audio.DebugTakeStats(e + "Attack", t)
			if a.length > 0.121 or a.loudness > -21.4 or a.rise > 1.15 or a.high_tone > 0.6: bad.append("%s %d %s" % [e, t, a])
	ok("every_take_keeps_the_limits", bad.is_empty(), str(bad))

func mixing() -> void:
	await secs(1.3)
	var sm = root.get_node("SettingsManager")
	sm.SetBusVolume("SFX", 0.5)
	sm.SetBusVolume("Music", 0.4)
	var sliders := [bus("Master"), bus("SFX"), bus("Music")]
	seed(99)
	var clean := randi()
	seed(99)
	for i in 1000:
		if i % 4 == 0: audio.DebugPlay("HitLight")
		audio.DebugPlayHit(i % 4, i % 6, i % 9 == 0)
	ok("a_thousand_sounds_leave_the_dice_alone", randi() == clean)
	var twice := []
	var last := -1
	for i in 40:
		await secs(0.027)
		audio.DebugPlay("WallHit")
		if audio.DebugLastTake("WallHit") == last: twice.append(i)
		last = audio.DebugLastTake("WallHit")
	ok("no_take_twice_in_a_row", twice.is_empty() and last >= 0, str(twice))

	await secs(0.5)
	ok("mix_at_rest", bus("Bed") == 0.0 and bus("Hits") == 0.0 and bus("Enemies") == 0.0)
	audio.DebugPlay("WarnWall")
	for i in 50: audio.DebugPlayHit(HEAVY, i % 6, true)
	audio.DebugPlay("BombExplosion")
	await secs(0.1)
	ok("cue_lowers_the_rest", is_equal_approx(bus("Bed"), -6.0) and is_equal_approx(bus("Hits"), -4.0) and is_equal_approx(bus("Enemies"), -4.0) and bus("Cues") == 0.0 and bus("Hero") == 0.0, "%s %s %s" % [bus("Bed"), bus("Hits"), bus("Enemies")])
	ok("cue_survives_a_bomb_on_a_crowd", audio.DebugPlaying("WarnWall"))
	await secs(1.2)
	ok("the_rest_comes_back", bus("Bed") == 0.0 and bus("Hits") == 0.0 and bus("Enemies") == 0.0, "%s %s" % [bus("Bed"), bus("Hits")])
	audio.DebugPlay("Bell")
	var least := 0.0
	for i in 20:
		await process_frame
		least = minf(least, bus("Bed"))
	ok("a_relic_lowers_nothing", audio.DebugPlaying("Bell") and least == 0.0, least)
	ok("sliders_untouched", sliders == [bus("Master"), bus("SFX"), bus("Music")], str(sliders))
	var dip := 0.0
	for i in 3: dip = lab.Dip(dip, true, 0.010)
	var back := dip
	for i in 24: back = lab.Dip(back, false, 0.010)
	ok("dip_takes_30_ms_and_250_back", dip > 0.99 and back > 0.0 and back < 0.06, "%s %s" % [dip, back])

func events() -> void:
	await start(0)
	var room = rm().CurrentRoom
	pl().global_position = room.global_position + Vector2(1150, 160)   # beside the door, not in it
	ok("hears_shot_on_wall", await heard("WallHit", func(): pl().DebugAttack(Vector2.RIGHT), 2.0))
	pl().global_position = room.global_position + Vector2(400, 330)
	await ticks(5)
	var e = enemy("Shooter", Vector2(160, 0))
	ok("hears_shooter_warn", await heard("ShooterWarn", func(): pass, 5.0))
	ok("hears_shooter_fire", await heard("Shoot", func(): pass, 5.0))
	e.queue_free()
	e = enemy("Slime", Vector2(120, 0))
	ok("hears_slime_leap", await heard("SlimeLeap", func(): pass, 5.0))
	ok("hears_slime_land", await heard("SlimeLand", func(): pass, 2.0))
	e.queue_free()
	e = enemy("Charger", Vector2(130, 0))
	# It charges at a hero in line with it: stay in line, then step aside and let it run into the wall
	var warned: int = audio.DebugPlayed("ChargerWarn")
	for i in 240:
		pl().global_position = e.global_position + Vector2(-130, 0)
		await physics_frame
		if audio.DebugPlayed("ChargerWarn") > warned: break
	ok("hears_charger_warn", audio.DebugPlayed("ChargerWarn") == warned + 1)
	pl().global_position = room.global_position + Vector2(640, 560)
	ok("hears_charger_rush", await heard("EnemyDash", func(): pass, 3.0))
	ok("hears_charger_crash", await heard("ChargerCrash", func(): pass, 4.0))
	e.queue_free()
	clear()
	for kind in [[1, "PotBreak"], [0, "RockBreak"]]:
		var o = load("res://scenes/environments/RoomObstacle.tscn").instantiate()
		o.Type = kind[0]
		room.add_child(o)
		o.global_position = pl().global_position + Vector2(0, -200)
		await ticks(3)
		ok("hears_" + kind[1], await heard(kind[1], func(): o.Explode()))
	ok("hears_doors_close", await heard("DoorClose", func(): room.LockRoom()))
	ok("doors_already_shut_are_silent", not await heard("DoorClose", func(): room.LockRoom(), 0.3))
	e = enemy("Fly", Vector2(200, 0))
	ok("hears_a_kill", await heard("KillBrittle", func(): e.TakeDamage(9999.0, false)))
	var press := func(action: String): Input.action_press(action)
	for need in [["use_item", "NotPossible"], ["use_omen", "NotPossible"]]:
		ok("hears_nothing_to_use_" + need[0], await heard(need[1], press.bind(need[0]), 0.5))
		Input.action_release(need[0])
		await secs(0.35)
	while pl().DebugSnapshot()["bombs"] > 0:
		ok("hears_bomb_placed", await heard("BombPlace", press.bind("place_bomb"), 0.5))
		Input.action_release("place_bomb")
		await ticks(3)
	ok("hears_no_bomb_left", await heard("NotPossible", press.bind("place_bomb"), 0.5))
	Input.action_release("place_bomb")
	var b = load("res://scenes/items/BombEntity.tscn").instantiate()
	current_scene.add_child(b)
	b.global_position = pl().global_position + Vector2(-250, 0)
	ok("hears_fuse", await heard("BombFuse", func(): pass, 1.0))
	ok("hears_explosion", await heard("BombExplosion", func(): pass, 2.0))
	ok("hears_next_floor", await heard("NextFloor", func(): gm.NextFloor(), 1.0))
	await secs(1.5)
	while pl() == null: await physics_frame
	await ticks(60)
	pl().DebugInvincible = false
	pl().DebugSetHealth(1)
	ok("hears_defeat", await heard("Defeat", func(): pl().TakeDamage(1), 1.0))
	await secs(0.5)

func until(done: Callable, most: float) -> void:
	var t := Time.get_ticks_msec()
	while not done.call() and Time.get_ticks_msec() - t < most * 1000.0: await process_frame

# Walking into a fight shuts the doors behind the hero, winning opens them
func doors() -> void:
	await start(0)
	for row in [[1, "room"], [2, "boss_room"]]:
		var cell: Vector2i = rm().DebugFindRoom(row[0])
		ok("hears_doors_close_" + row[1], await heard("DoorClose", func(): rm().EnterRoom(cell, "center")))
		await until(func(): return gates() == [0.0], 3.0)   # a slow PC may stutter while the room loads
		ok("doors_are_shut_" + row[1], not rm().CurrentRoom.IsCleared and gates() == [0.0], str(gates()))
		if row[0] == 2: await secs(0.5)
		ok("hears_doors_open_" + row[1], await heard("DoorOpen", func():
			for e in get_nodes_in_group("enemies"):
				if e.has_method("DebugKill"): e.DebugKill()
				else: e.TakeDamage(99999.0, false), 4.0))
		await until(func(): return gates().has(1.0), 6.0)   # a boss dies in slow motion
		ok("doors_are_open_" + row[1], gates().has(1.0), str(gates()))

# How far the gates of this room stand open, each value once
func gates() -> Array:
	var seen := []
	for d in ["top", "bottom", "left", "right"]:
		var door = rm().CurrentRoom.find_child("Door_" + d, true, false)
		if door != null and not seen.has(door.get_node("Visual").Openness): seen.append(door.get_node("Visual").Openness)
	return seen

func refused() -> int: return audio.DebugPlayed("NotPossible")

# "Not possible" is heard once each time the hero steps up to it, not for as long as they stand there
func refusals() -> void:
	await start(0, "4242")   # its shop has a lock
	var shop: Vector2i = rm().DebugFindRoom(4)
	# The locked shop, from the room in front of it
	var dirs := {"top": Vector2i(0, -1), "bottom": Vector2i(0, 1), "left": Vector2i(-1, 0), "right": Vector2i(1, 0)}
	var door = null
	for d in dirs:
		if door != null or not rm().IsRoomAt(shop - dirs[d]) or shop - dirs[d] == rm().SecretRoomCell: continue
		rm().EnterRoom(shop - dirs[d], "center")
		clear()
		await ticks(5)
		rm().CurrentRoom.SetCleared()
		door = rm().CurrentRoom.find_child("Door_" + d, true, false)
	ok("shop_is_locked", door != null and door.get_meta("locked"))
	while pl().UseKey(): pass
	await ticks(60)
	var home: Vector2 = pl().global_position
	var before := refused()
	pl().global_position = door.global_position
	await secs(2.4)
	ok("refusal_once_locked_door", refused() == before + 1, refused() - before)
	pl().global_position = home
	await secs(0.4)
	pl().global_position = door.global_position
	await secs(0.4)
	ok("refusal_again_locked_door", refused() == before + 2, refused() - before)
	# Wares without the money (only now: going into a shop opens its lock for good)
	rm().EnterRoom(shop, "center")
	await ticks(60)
	pl().DebugSetCoins(0)
	pl().DebugSetDebt(5)   # already on the tab: the Broker refuses
	home = pl().global_position
	for kind in ["ItemPedestal", "ConsumablePickup"]:
		var ware = load("res://scenes/items/ItemPedestal.tscn").instantiate() if kind == "ItemPedestal" else load("res://scripts/items/ConsumablePickup.cs").new()
		if kind == "ItemPedestal": ware.SetRelic("veil_tear")
		ware.Price = 15
		rm().CurrentRoom.add_child(ware)
		ware.global_position = home + Vector2(0, -170)
		await ticks(90)
		before = refused()
		pl().global_position = ware.global_position
		await secs(1.6)
		ok("refusal_once_" + kind, refused() == before + 1, refused() - before)
		pl().global_position = home
		await secs(0.6)
		pl().global_position = ware.global_position
		await secs(0.6)
		ok("refusal_again_" + kind, refused() == before + 2, refused() - before)
		pl().global_position = home
		ware.queue_free()
		await ticks(5)
