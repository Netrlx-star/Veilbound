extends SceneTree

# Every blow of the three bosses: its own sound in the tick it strikes, never the hero's sword; one soft sound per
# bullet pattern, of a spiral every third burst; dust under a landing, chips at a wall; and the fist or blade is at
# its target at most three frames after the damage tick.

var gm
var audio
var boss: Node2D
var center := Vector2.ZERO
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
	run()
	create_timer(120.0, true, false, true).timeout.connect(func(): print("TEST TIMEOUT"); finish())   # game time

func ticks(n: int) -> void:
	for i in n: await physics_frame

func pl(): return get_first_node_in_group("player")
func rm():
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func named(part: String) -> int:
	return root.find_children("*" + part + "*", "CPUParticles2D", true, false).size()

func meet(file: String) -> void:
	if is_instance_valid(boss): boss.queue_free()
	await ticks(3)
	boss = load("res://scenes/bosses/%s.tscn" % file).instantiate()
	rm().CurrentRoom.add_child(boss)
	boss.global_position = center
	boss.DebugHoldAttacks = true
	await ticks(20)
	boss.DebugEndIntro()
	await ticks(90)

func phase(n: int) -> void:
	while boss.DebugPhase() < n:
		boss.TakeDamage(999999.0, false)
		await ticks(130)

# Plays one move to its end: how often each of the sounds was heard, and what the watcher saw each tick
func play(move: String, sounds: Array, hero: Vector2, watch := Callable()) -> Array:
	boss.global_position = center
	pl().global_position = center + hero
	await ticks(2)
	var before := sounds.map(func(s): return audio.DebugPlayed(s))
	boss.DebugForceAttack(move)
	for i in 900:
		await physics_frame
		if watch.is_valid(): watch.call()
		if boss.DebugRunner() == "": break
	return range(sounds.size()).map(func(i): return audio.DebugPlayed(sounds[i]) - before[i])

# Frames from the blow's sound (played in its damage tick) until the figure's gap to its target is small enough
func late(move: String, sound: String, hero: Vector2, near: float) -> int:
	boss.global_position = center
	pl().global_position = center + hero
	await ticks(2)
	var before: int = audio.DebugPlayed(sound)
	boss.DebugForceAttack(move)
	for i in 300:
		await process_frame
		if audio.DebugPlayed(sound) > before: break
	var gaps := []
	var frames := -1
	for i in 30:
		gaps.append(snappedf(boss.DebugStrikeGap(), 0.1))
		if frames < 0 and gaps[-1] <= near: frames = i
		await process_frame
	while boss.DebugRunner() != "": await physics_frame
	print("STRIKE ", move, " ", gaps)
	return frames

func run() -> void:
	Engine.max_fps = 60   # real time: the same sound twice within 25 ms is heard once
	await ticks(20)
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await ticks(100)
	for e in get_nodes_in_group("enemies"): e.queue_free()
	center = rm().CurrentRoom.global_position + Vector2(640, 360)
	pl().DebugInvincible = true
	var sword: int = audio.DebugPlayed("Slash")

	await meet("BossEnemy")
	var dust := [0]
	var n: Array = await play("crater_leap", ["BossImpact", "BurstRing"], Vector2(0, 170), func(): dust[0] = maxi(dust[0], named("LandingDust")))
	ok("goliath_lands", n == [1, 1], str(n))
	ok("landing_kicks_up_dust", dust[0] == 1, str(dust))
	n = await play("knuckle_sweep", ["StoneSwing"], Vector2(60, 0))
	ok("goliath_swings_stone", n == [1], str(n))
	n = await play("ember_retch", ["BurstFan", "BurstRing", "BurstSpiral"], Vector2(0, 170))
	ok("a_fan_sounds_once", n == [1, 0, 0], str(n))
	for way in [Vector2(60, 0), Vector2(-60, 20), Vector2(20, 60)]:
		var f: int = await late("knuckle_sweep", "StoneSwing", way, 3.0)
		ok("fist_is_there_when_it_hurts %s" % way, f >= 0 and f <= 3, "%d frames" % f)
	var slam: int = await late("crater_leap", "BossImpact", Vector2(0, 170), 3.0)
	ok("fists_are_down_when_it_lands", slam >= 0 and slam <= 3, "%d frames" % slam)
	await phase(1)
	n = await play("cinder_rain", ["CinderBlast"], Vector2(0, 170))
	ok("every_cinder_is_heard", n == [6], str(n))

	await meet("ShadowWeaverBoss")
	n = await play("spindle_spiral", ["BurstSpiral", "BurstRing"], Vector2(0, 200))
	ok("a_spiral_ticks_every_third_burst", n[0] >= 4 and n[0] <= 12 and n[1] == 0, str(n))
	n = await play("veil_step", ["BurstFan"], Vector2(0, 200))
	ok("her_fan_sounds_once", n == [1], str(n))
	await phase(2)
	n = await play("loom_lattice", ["SilkSnap"], Vector2(0, 100))
	ok("threads_snap_like_a_string", n == [1], str(n))
	n = await play("widows_crown", ["NeedleSting"], Vector2(0, 200))
	ok("needles_sting", n[0] >= 2, str(n))

	await meet("VeilSovereignBoss")
	n = await play("sweep", ["GreatBlade"], Vector2(60, 0))
	ok("sovereign_sweeps_a_large_blade", n == [1], str(n))
	for way in [Vector2(60, 0), Vector2(-60, 20), Vector2(0, 60)]:
		var f: int = await late("sweep", "GreatBlade", way, 0.0)
		ok("blade_is_there_when_it_hurts %s" % way, f >= 0 and f <= 3, "%d frames" % f)
	var chips := [0]
	center += Vector2(380, -170)   # near the wall, away from its door
	n = await play("charge", ["BossRush", "WallCrash"], Vector2(120, 0), func(): chips[0] = maxi(chips[0], named("WallChips")))
	center -= Vector2(380, -170)
	ok("charge_ends_in_the_wall", n == [1, 1] and chips[0] == 1, "%s %s" % [n, chips])
	n = await play("charge", ["BossRush", "WallCrash"], Vector2(150, 0))
	ok("no_crash_without_a_wall", n == [1, 0], str(n))
	n = await play("rings", ["BurstRing"], Vector2(0, 200))
	ok("rings_sound_once_each", n[0] == 2, str(n))
	await phase(2)
	n = await play("verdict_wall", ["WingBeat"], Vector2(0, 150))
	ok("two_waves_two_wing_beats", n == [2], str(n))

	ok("no_boss_plays_the_heros_sword", audio.DebugPlayed("Slash") == sword, str(audio.DebugPlayed("Slash") - sword))
	finish()
