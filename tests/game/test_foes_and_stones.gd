extends SceneTree

# Foes walk straight at the hero, so a stone between them was a safe place for the hero. Chaser, Slime and Fly must reach a hero who
# stands still on any side of any block of stones; a Turret must hit every spot in time; a shot breaks a pot.

const MID := Vector2(640, 360)
const CELL := 36.0
## Blocks as [columns, rows]
const BLOCKS := [[1, 1], [3, 1], [1, 3], [2, 2], [2, 3], [3, 2]]
const PATIENCE := {"ChaserEnemy": 9.0, "SlimeEnemy": 16.0, "FlyEnemy": 9.0, "GuardEnemy": 9.0}

var gm: Node
var hero: Node2D
var results: Array[String] = []

func ok(label: String, cond: bool, detail: Variant = "") -> void:
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func ticks(n: int) -> void:
	for i in n: await physics_frame

func room() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c.CurrentRoom
	return null

func stones(cols: int, rows: int, pot := false) -> Array:
	var out := []
	for r in rows:
		for c in cols:
			var o: Node2D = load("res://scenes/environments/RoomObstacle.tscn").instantiate()
			o.Type = 1 if pot else 0
			o.DropRoll = 0.99
			o.position = MID + Vector2(c - (cols - 1) / 2.0, r - (rows - 1) / 2.0) * CELL
			room().add_child(o)
			out.append(o)
	return out

func foe(kind: String, at: Vector2) -> Node2D:
	var e: Node2D = load("res://scenes/enemies/%s.tscn" % kind).instantiate()
	e.position = at
	e.SpawnSeed = 5
	e.IsSummon = true          # no champion
	room().add_child(e)
	return e

## Seconds until the foe hurts the hero, -1 if it doesn't.
func touched(kind: String, stand: Vector2, from: Vector2) -> float:
	hero.global_position = stand
	hero.DebugSetHealthPool(40)
	hero.DebugSetHealth(40)
	await ticks(100)           # an earlier hit protects the hero for a moment
	var e := foe(kind, from)
	var t := -1.0
	for i in int(PATIENCE[kind] * 60):
		await physics_frame
		hero.global_position = stand
		if hero.DebugSnapshot()["hp"] < 40: t = i / 60.0; break
	e.queue_free()
	await ticks(1)
	return t

func _initialize() -> void:
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	run()

func run() -> void:
	await ticks(20)
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await ticks(110)
	hero = get_first_node_in_group("player")

	for kind: String in PATIENCE:
		var never := []
		var longest := 0.0
		for b: Array in BLOCKS:
			var block := stones(b[0], b[1])
			for way: Vector2 in [Vector2.DOWN, Vector2.UP, Vector2.LEFT, Vector2.RIGHT]:
				var half := Vector2(b[0] - 1, b[1] - 1) * CELL / 2.0 + Vector2(13, 13)
				for off: float in [0.0, 9.0]:
					var stand := MID + way * (absf(half.dot(way)) + 16.0) + way.orthogonal() * off
					var t := await touched(kind, stand, MID - way * (absf(half.dot(way)) + 90.0))
					longest = maxf(longest, t)
					if t < 0.0: never.append("%dx%d hero %s off %d" % [b[0], b[1], way, off])
			for o in block: o.queue_free()
			await ticks(1)
		ok(kind + "_reaches_every_standing_hero", never.is_empty(), "longest %.1f s, never: %s" % [longest, never])

	# The hero steps back when the foe has started around the stone: it comes after the hero and doesn't circle
	for kind: String in ["ChaserEnemy", "SlimeEnemy"]:
		var one: Node = stones(1, 1)[0]
		hero.global_position = MID + Vector2(0, 29)
		hero.DebugSetHealthPool(40)
		hero.DebugSetHealth(40)
		await ticks(100)
		var e := foe(kind, MID - Vector2(0, 32))
		for i in 48:
			await physics_frame
			hero.global_position = MID + Vector2(0, 29)
		var t := -1.0
		for i in 60 * 7:
			await physics_frame
			hero.global_position = MID + Vector2(0, 200)
			if hero.DebugSnapshot()["hp"] < 40: t = i / 60.0; break
		ok(kind + "_follows_a_hero_who_steps_back", t >= 0.0, "%.1f s" % t)
		e.queue_free()
		one.queue_free()
		await ticks(2)

	# A Chaser on the other side of the room comes at once
	hero.global_position = Vector2(150, 360)
	var far := foe("ChaserEnemy", Vector2(1130, 200))
	await ticks(60)
	ok("chaser_is_awake_at_once", far.global_position.x < 1090.0, far.global_position)
	far.queue_free()

	# A Turret: no spot around it is safe for ever
	for spot: Vector2 in [Vector2(220, 44), Vector2(200, 0), Vector2(170, 115), Vector2(-40, 200), Vector2(-215, 60)]:
		hero.global_position = MID + spot
		hero.DebugSetHealthPool(40)
		hero.DebugSetHealth(40)
		await ticks(100)
		var t := foe("TurretEnemy", MID)
		var hit := false
		for i in 60 * 45:
			await physics_frame
			hero.global_position = MID + spot
			if hero.DebugSnapshot()["hp"] < 40: hit = true; break
		ok("turret_hits_%s_in_time" % spot, hit)
		t.queue_free()
		for p in current_scene.get_children():
			if p.is_in_group("enemy_projectiles"): p.queue_free()
		await ticks(2)

	# A shot breaks a pot and leaves a stone
	hero.global_position = MID + Vector2(-120, 0)
	var pot: Node = stones(1, 1, true)[0]
	await ticks(2)
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(60)
	ok("a_shot_breaks_a_pot", not is_instance_valid(pot))
	var stone: Node = stones(1, 1)[0]
	await ticks(2)
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(60)
	ok("a_shot_leaves_a_stone", is_instance_valid(stone))
	finish()

func finish() -> void:
	var fails := 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)
