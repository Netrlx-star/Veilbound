extends SceneTree

# The Grave Guard: it warns 0.65 s with an arc on the floor whose aim stands still for the last 0.35 s, and strikes whoever is inside. Nothing
# pushes it or stops the blow except Freeze, which makes it warn anew. After the blow it rests 0.9 s and takes half as much again.
# Every hero can walk out of the arc, 0.3 s after it appears, without a dash.

const FREEZE := 5     # StatusEffectType
var gm: Node
var hero: Node2D
var arena: Node2D
var results: Array[String] = []

func ok(label: String, cond: bool, detail: Variant = "") -> void:
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish() -> void:
	var fails := 0
	for r: String in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize() -> void:
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	run()

func ticks(n: int) -> void:
	for i in n: await physics_frame

func start(hero_class: int) -> void:
	gm.DebugUnlockAll()
	gm.SelectedClass = hero_class
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ticks(125)
	hero = get_first_node_in_group("player")
	arena = Node2D.new()
	current_scene.add_child(arena)

func arcs() -> Array:
	return get_nodes_in_group("boss_telegraphs").filter(func(n: Node) -> bool: return not n.is_queued_for_deletion() and n.modulate.a >= 1.0)

## A Guard in the middle of the room and the hero beside it, healthy and with no protection left.
func guard(offset: Vector2) -> Node2D:
	for g in get_nodes_in_group("enemies"): g.queue_free()
	hero.global_position = Vector2(640, 360) + offset
	hero.DebugSetHealthPool(40)
	hero.DebugSetCoins(0)
	await ticks(100)
	var g: Node2D = load("res://scenes/enemies/GuardEnemy.tscn").instantiate()
	g.SpawnSeed = 5
	g.IsSummon = true          # no champion
	arena.add_child(g)
	g.global_position = Vector2(640, 360)
	return g

func until(g: Node2D, state: String, most := 200) -> int:
	for i in most:
		if g.DebugState == state: return i
		await physics_frame
	return -1

func lost() -> int:
	return 40 - hero.DebugHealth()

func run() -> void:
	await ticks(20)
	await start(0)

	# The blow and its warning
	var g := await guard(Vector2(70, 0))
	await until(g, "Warn")
	ok("an_arc_on_the_floor", arcs().size() == 1 and arcs()[0].Kind == 3 and arcs()[0].Fills)
	var warned := 0
	var fixed := 0
	while g.DebugState == "Warn":
		warned += 1
		if g.DebugAimFinal: fixed += 1
		await physics_frame
	ok("warned_long_enough", absi(warned - 39) <= 2, warned)
	ok("the_aim_stands_still_first", absi(fixed - 21) <= 2, fixed)
	ok("half_a_heart", lost() == 1 and hero.DebugHurtBy == "a Grave Guard's spade", "%d %s" % [lost(), hero.DebugHurtBy])
	ok("the_arc_goes", arcs().is_empty())
	ok("open_while_it_rests", is_equal_approx(g.TakeDamage(4.0, false), 6.0))
	var rested := await until(g, "Warn")
	ok("rests_long_enough", rested >= 54 and rested <= 62, rested)
	ok("closed_otherwise", is_equal_approx(g.TakeDamage(4.0, false), 4.0))

	# Nothing moves it and hits don't stop the blow
	g = await guard(Vector2(70, 0))
	g.DebugSetHealth(5000.0)
	await until(g, "Warn")
	var at: Vector2 = g.global_position
	var took := 0
	while g.DebugState == "Warn":
		if took % 5 == 0:
			g.TakeDamage(3.0, false)
			g.ApplyKnockback(Vector2.LEFT, 400.0)
		took += 1
		await physics_frame
	ok("hits_do_not_stop_it", absi(took - 39) <= 2 and lost() == 1, "%d ticks, %d lost" % [took, lost()])
	ok("nothing_pushes_it", g.global_position.distance_to(at) < 0.5, g.global_position.distance_to(at))

	# Where it hits: [place of the hero when the aim is final, hit]
	for spot: Array in [[Vector2.from_angle(deg_to_rad(36)) * 80, true], [Vector2.from_angle(deg_to_rad(44)) * 80, false], [Vector2(97, 0), true], [Vector2(104, 0), false], [Vector2(-60, 0), false]]:
		g = await guard(Vector2(70, 0))
		g.HarmlessFor = 99.0
		await until(g, "Warn")
		while not g.DebugAimFinal: await physics_frame
		hero.global_position = g.global_position + spot[0]
		await until(g, "Rest")
		ok("arc_%d_%d" % [spot[0].x, spot[0].y], (lost() == 1) == spot[1], lost())

	# Freeze takes the blow back, death too
	g = await guard(Vector2(70, 0))
	await until(g, "Warn")
	await ticks(25)
	g.StatusManager.ApplyEffect(FREEZE, 0.5, 0.0)
	await ticks(3)
	ok("frozen_no_blow", g.DebugState == "Walk" and arcs().is_empty())
	await until(g, "Warn")
	ok("warns_anew_in_full", absi(await until(g, "Rest") - 39) <= 2 and lost() == 1, lost())
	g = await guard(Vector2(70, 0))
	await until(g, "Warn")
	await ticks(25)
	g.TakeDamage(9999.0, false)
	await ticks(30)
	ok("dead_no_blow", lost() == 0 and arcs().is_empty())

	# It comes for the hero
	g = await guard(Vector2(300, 0))
	var came := await until(g, "Warn", 400)
	ok("it_walks_up", came > 150 and came < 260, came)

	# Every hero walks out of the arc, away or to the side, starting 0.3 s after it appears
	for h in 8:
		await start(h)
		for from: Array in [[Vector2.RIGHT, 60], [Vector2.DOWN, 40], [Vector2.DOWN, 75]]:
			var way: Vector2 = from[0]
			g = await guard(Vector2(from[1], 0))
			g.HarmlessFor = 99.0
			await until(g, "Warn")
			await ticks(18)
			var action := "move_right" if way == Vector2.RIGHT else "move_down"
			Input.action_press(action)
			await until(g, "Rest")
			Input.action_release(action)
			ok("hero_%d_walks_%s_%d" % [h, "back" if way == Vector2.RIGHT else "aside", from[1]], lost() == 0, "%d lost, %s" % [lost(), hero.global_position - g.global_position])
	finish()
