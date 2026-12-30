extends SceneTree

# The staged kill of all three bosses, in real time: freeze, slow motion with cracks, six parts faster and faster, one large
# burst at 2.5 s, the room opens at 3 s. Nothing hurts the hero meanwhile. The dash button jumps to the burst, a pause stops
# the clock, and leaving, restarting, the menu or quitting never leave a slow or enlarged game behind, nor lose the reward.

const BOSSES := ["BossEnemy", "ShadowWeaverBoss", "VeilSovereignBoss"]

var gm
var audio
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

func ticks(n: int) -> void: for i in n: await physics_frame
func frames(n: int) -> void: for i in n: await process_frame
func pl():
	for n in get_nodes_in_group("player"): if not n.is_queued_for_deletion(): return n
	return null
func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null
func boss():
	for e in get_nodes_in_group("enemies"): if e.has_method("DebugEndIntro") and not e.is_queued_for_deletion(): return e
	return null
func show():
	for n in get_nodes_in_group("boss_finale"): if not n.is_queued_for_deletion(): return n
	return null
func find(part: String) -> Array:
	return rm().CurrentRoom.get_children().filter(func(n): return n.get_script() != null and part in n.get_script().resource_path and not n.is_queued_for_deletion())
func state() -> String:
	return "trapdoor %d pedestal %d cleared %s" % [find("Trapdoor").size(), find("ItemPedestal").size(), rm().CurrentRoom.IsCleared]
func zoom() -> float: return root.get_camera_2d().zoom.x
func normal() -> bool: return Engine.time_scale == 1.0 and is_equal_approx(zoom(), 1.0) and show() == null

func ready_run() -> bool:
	for i in 500:
		await physics_frame
		if i > 60 and not paused and rm() != null and pl() != null: return true
	return false

func start() -> void:
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await ready_run()

func enter_fight() -> void:
	rm().EnterRoom(rm().DebugFindRoom(2), "center")
	await ticks(5)
	boss().DebugHoldAttacks = true
	boss().DebugEndIntro()
	pl().global_position = rm().CurrentRoom.global_position + Vector2(200, 200)
	await ticks(60)

# Until the show has reached this second
func reach(at: float) -> void:
	for i in 400:
		if show() == null or show().DebugTime() >= at: return
		await process_frame

func press_dash() -> void:
	Input.action_press("dash")
	await frames(2)
	Input.action_release("dash")

func run() -> void:
	await ticks(20)
	await start()
	for file in BOSSES: await whole(file)
	await rooms()
	await dash()
	await pausing()
	await leaving()
	await both_fall()
	await quitting()
	await figures()
	finish()

func whole(file: String) -> void:
	for e in get_nodes_in_group("enemies"): e.queue_free()
	await ticks(2)
	var b: Node2D = load("res://scenes/bosses/%s.tscn" % file).instantiate()
	rm().CurrentRoom.add_child(b)
	b.global_position = rm().CurrentRoom.global_position + Vector2(640, 360)
	pl().global_position = b.global_position + Vector2(0, 200)
	b.DebugHoldAttacks = true
	await ticks(20)
	b.DebugEndIntro()
	await ticks(90)
	var hearts: int = pl().DebugSnapshot()["hp"]
	var deaths: int = audio.DebugPlayed("BossDeath")
	var cracks: int = audio.DebugPlayed("BossCrack")
	b.DebugKill()
	ok(file + " no longer counts as a foe", not b.is_in_group("enemies") or b.is_queued_for_deletion())
	var bad := []
	var off := []
	var gone := -1.0
	var opened := -1.0
	var widest := 0.0
	var seen_cracks := 0
	var lines := 0
	var last := 0.0
	var began := Time.get_ticks_msec()
	while show() != null and Time.get_ticks_msec() - began < 20000:
		var t: float = show().DebugTime()
		last = t
		pl().TakeDamage(1)
		var want := 0.05 if t < 0.18 else (0.35 if t > 0.23 and t < 1.17 else (1.0 if t > 1.23 else -1.0))
		if want > 0.0 and absf(Engine.time_scale - want) > 0.001: bad.append("%.2f at %.2f" % [Engine.time_scale, t])
		while off.size() < show().DebugPartsOff(): off.append(snappedf(t, 0.01))
		if t > 1.0 and t < 2.3: lines = maxi(lines, show().DebugCracks())
		if gone < 0.0 and (not is_instance_valid(b) or b.is_queued_for_deletion()): gone = t
		widest = maxf(widest, zoom())
		await process_frame
	opened = last
	ok(file + " freeze, slow motion, full speed", bad.is_empty(), str(bad.slice(0, 4)))
	var closer := true
	for i in range(2, off.size()): closer = closer and off[i] - off[i - 1] < off[i - 1] - off[i - 2] + 0.02
	ok(file + " six parts, faster and faster", off.size() == 6 and closer and off[0] >= 1.2 and off[-1] <= 2.45, str(off))
	ok(file + " each part cracks", audio.DebugPlayed("BossCrack") - cracks == 6, str(audio.DebugPlayed("BossCrack") - cracks))
	ok(file + " cracks run over it first", lines >= 3, str(lines))
	ok(file + " bursts at 2.5 s, once", gone >= 2.48 and gone <= 2.56 and audio.DebugPlayed("BossDeath") - deaths == 1, "%.2f" % gone)
	ok(file + " ends at 3 s", opened >= 2.93 and opened <= 3.05, "%.2f" % opened)
	ok(file + " view up to 5 percent closer", widest > 1.045 and widest <= 1.0501, "%.3f" % widest)
	ok(file + " nothing hurt the hero", pl().DebugSnapshot()["hp"] == hearts, "%s of %d" % [pl().DebugSnapshot()["hp"], hearts])
	await frames(2)
	ok(file + " all is as before", normal())
	pl().TakeDamage(1)
	ok(file + " and hits count again", pl().DebugSnapshot()["hp"] < hearts)
	pl().DebugSetHealth(hearts)
	await ticks(100)

func rooms() -> void:
	await start()
	await enter_fight()
	boss().DebugKill()
	await reach(2.8)
	ok("the room stays shut during the show", state() == "trapdoor 0 pedestal 0 cleared false", state())
	await reach(3.2)
	await ticks(5)
	ok("then it opens", state() == "trapdoor 2 pedestal 1 cleared true", state())

func dash() -> void:
	for oath in [false, true]:
		if oath:
			gm.DebugStartTrial("oath_of_steel")
			await ready_run()
		else: await start()
		await enter_fight()
		boss().DebugKill()
		await reach(0.6)
		await press_dash()
		ok("dash does nothing before 1.2 s, oath %s" % oath, show() != null and show().DebugTime() < 1.0)
		await reach(1.4)
		var before: int = audio.DebugPlayed("BossDeath")
		await press_dash()
		ok("dash jumps to the burst, oath %s" % oath, show() != null and show().DebugTime() >= 2.5 and show().DebugTime() < 2.7 and audio.DebugPlayed("BossDeath") == before + 1)
		await frames(40)
		await ticks(5)
		ok("and the room opens, oath %s" % oath, normal() and state() == "trapdoor %d pedestal 1 cleared true" % (1 if oath else 2), state())

func pausing() -> void:
	await start()
	await enter_fight()
	boss().DebugKill()
	for at in [0.1, 0.7, 1.6]:
		await reach(at)
		paused = true
		await frames(2)
		var t: float = show().DebugTime()
		await frames(60)
		var speed: float = Engine.time_scale
		ok("a pause at %.1f s stops the clock" % at, absf(show().DebugTime() - t) < 0.001, "%.3f" % (show().DebugTime() - t))
		paused = false
		await process_frame
		ok("and the speed is as it was at %.1f s" % at, is_equal_approx(speed, Engine.time_scale), str(speed))
	await reach(3.2)
	await ticks(5)
	ok("paused thrice, it still ends well", normal() and state() == "trapdoor 2 pedestal 1 cleared true", state())

func leaving() -> void:
	for way in ["another room", "a new run", "the menu"]:
		for at in [0.1, 0.8, 1.9]:
			await start()
			await enter_fight()
			boss().DebugKill()
			await reach(at)
			match way:
				"another room": rm().TeleportToRoomType(4)
				"a new run": gm.StartNewRun()
				"the menu": gm.ReturnToMenu()
			for i in 150: await process_frame
			ok("%s at %.1f s: speed and view are normal" % [way, at], Engine.time_scale == 1.0 and show() == null and (root.get_camera_2d() == null or is_equal_approx(zoom(), 1.0)), str(Engine.time_scale))
			if way == "another room":
				var hearts: int = pl().DebugSnapshot()["hp"]
				pl().TakeDamage(1)
				ok("hits count there", pl().DebugSnapshot()["hp"] < hearts)
				rm().EnterRoom(rm().DebugFindRoom(2), "bottom")
				await ticks(20)
				ok("and the boss room is open on return", state() == "trapdoor 2 pedestal 1 cleared true", state())

func fighter(file: String) -> Node2D:
	for e in get_nodes_in_group("enemies"): e.queue_free()
	await ticks(3)
	var b: Node2D = load("res://scenes/bosses/%s.tscn" % file).instantiate()
	rm().CurrentRoom.add_child(b)
	b.global_position = rm().CurrentRoom.global_position + Vector2(640, 360)
	pl().global_position = b.global_position + Vector2(0, 110)
	b.DebugHoldAttacks = true
	await ticks(20)
	b.DebugEndIntro()
	await ticks(60)
	return b

# What the frozen figure looks like when the blow lands in the middle of a move
func figures() -> void:
	await start()
	pl().DebugInvincible = true
	var b: Node2D = await fighter("BossEnemy")
	b.TakeDamage(999999.0, false)
	await ticks(130)
	var body: Sprite2D = b.get_node("Sprite2D")
	var whole: Image = body.texture.get_image()
	b.DebugKill()
	await reach(2.45)
	var left: Image = body.texture.get_image()
	var lost := []
	for y in range(5, 25): for x in range(9 if y < 8 else 8, 23 if y < 8 else 24):   # head and torso, in cells of the art
		var at := Vector2i(5 + 2 * x, 5 + 2 * y)
		if whole.get_pixelv(at).a > 0.5 and left.get_pixelv(at).a < 0.5: lost.append(Vector2i(x, y))
	ok("the Goliath's head and torso stay whole", lost.is_empty(), str(lost))
	ok("and both horns are gone", left.get_pixel(5 + 2 * 5, 5 + 2 * 3).a < 0.5 and left.get_pixel(5 + 2 * 26, 5 + 2 * 3).a < 0.5)
	await reach(3.2)

	b = await fighter("ShadowWeaverBoss")
	b.DebugForceAttack("veil_step2")
	body = b.get_node("Sprite2D")
	for i in 120:
		await process_frame
		if body.self_modulate.a < 0.4: break
	var faded := body.self_modulate.a
	b.DebugKill()
	await reach(0.5)
	ok("the Weaver beaten while she fades is there for her end", faded < 0.4 and body.self_modulate.a == 1.0, "%.2f then %.2f" % [faded, body.self_modulate.a])
	await reach(3.2)

	b = await fighter("VeilSovereignBoss")
	var struck: int = audio.DebugPlayed("GreatBlade")
	b.DebugForceAttack("sweep")
	for i in 200:
		await physics_frame
		if audio.DebugPlayed("GreatBlade") > struck: break
	await ticks(2)
	b.DebugKill()
	await reach(1.15)
	var traces := b.get_children().filter(func(n): return n.get_script() != null and "SovereignSweep" in n.get_script().resource_path)
	ok("the trace of the last blow fades out", audio.DebugPlayed("GreatBlade") > struck and traces.is_empty(), str(traces))
	await reach(3.2)

	b = await fighter("BossEnemy")
	b.DebugKill()
	await reach(1.25)
	var before := zoom()
	await press_dash()
	ok("jumping ahead doesn't jerk the view", zoom() - before < 0.005, "%.3f then %.3f" % [before, zoom()])
	await reach(3.2)

	b = await fighter("BossEnemy")
	b.DebugKill()
	await process_frame
	var esc := InputEventAction.new()
	esc.action = "ui_cancel"
	esc.pressed = true
	Input.parse_input_event(esc)
	await frames(2)
	var menu = null
	for n in root.find_children("*", "Control", true, false):
		if n.get_script() != null and "PauseMenu" in n.get_script().resource_path: menu = n
	var at := Time.get_ticks_msec()
	var waited := create_timer(0.35, true, false, true)
	await waited.timeout
	ok("the pause menu opens in real time during the freeze", paused and menu != null and menu.modulate.a > 0.95, "%s after %d ms" % [menu.modulate.a if menu != null else "none", Time.get_ticks_msec() - at])
	paused = false
	await frames(5)

func both_fall() -> void:
	await start()
	await enter_fight()
	var b = boss()
	pl().DebugSetHealth(1)
	pl().TakeDamage(9)
	b.DebugKill()
	await frames(2)
	ok("no show when the hero falls in the same moment", show() == null)
	gm.ReturnToMenu()
	await frames(150)
	ok("and the speed is normal afterwards", Engine.time_scale == 1.0)

func quitting() -> void:
	for at in [0.1, 1.0, 2.8]:
		await start()
		await enter_fight()
		boss().DebugKill()
		await reach(at)
		gm.ReturnToMenu()
		await ticks(100)
		gm.ContinueSavedRun()
		await ready_run()
		await ticks(10)
		ok("quit at %.1f s: all is there after Continue" % at, state() == "trapdoor 2 pedestal 1 cleared true", state())
