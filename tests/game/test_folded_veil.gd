extends SceneTree

# Folded Veil: a shot that hits the outer wall goes on from the wall across, once, at 70% and with its full range again, also into a corner. Then it
# is no attack of the hero's. With Rubber Core it folds first, then bounces, at full damage. Stones, shards, bell shots and bursts are left out.

const RANGE := 5
var gm: Node
var hero: Node2D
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

func rooms() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null

func start(hero_class: int, relics: Array[String]) -> void:
	gm.DebugUnlockAll()
	gm.SelectedClass = hero_class
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ticks(130)
	hero = get_first_node_in_group("player")
	for r in relics: hero.GrantRelic(r)
	await ticks(5)

## Everything an attack or an echo sent out that still flies or cuts.
func sent() -> Array[Node]:
	return current_scene.get_children().filter(func(n: Node) -> bool: return not n.is_queued_for_deletion() and ("SweepDegrees" in n or n.is_in_group("player_projectiles")))

func clear() -> void:
	for n in sent(): n.free()

func foe_at(at: Vector2) -> Node2D:
	var foe: Node2D = load("res://scenes/enemies/ChaserEnemy.tscn").instantiate()
	foe.IsSummon = true
	rooms().CurrentRoom.add_child(foe)
	foe.global_position = at
	foe.set_physics_process(false)
	foe.MaxHealth = 9999.0; foe.CurrentHealth = 9999.0
	return foe

func shots() -> Array[Node]: return sent().filter(func(n: Node) -> bool: return not "SweepDegrees" in n)

## One shot from there in that direction, followed until it jumps: [where it was, where it went on, the shot]
func follow(at: Vector2, way: Vector2, charged := false) -> Array:
	clear()
	hero.global_position = at
	if charged: hero.DebugFireball(way)
	else: hero.DebugAttack(way)
	var shot: Node2D = shots()[0]
	var last := shot.global_position
	for i in 240:
		await ticks(1)
		if not is_instance_valid(shot) or shot.is_queued_for_deletion(): return [last, null, null]
		if shot.global_position.distance_to(last) > 100.0: return [last, shot.global_position, shot]
		last = shot.global_position
	return [last, null, shot]

func run() -> void:
	await ticks(20)
	await walls()
	await corner()
	await no_attack()
	await blade()
	await fireball()
	await left_out()
	await pair()
	finish()

func walls() -> void:
	await start(0, ["folded_veil"])
	for way: Vector2 in [Vector2.UP, Vector2.DOWN, Vector2.LEFT, Vector2.RIGHT]:
		var at := Vector2(640, 360) + Vector2(way.x * 440, way.y * 180) + Vector2(absf(way.y) * 300, absf(way.x) * 150)
		var seen: Array = await follow(at, way)
		var to: Variant = seen[1]
		var across: bool = to != null and (absf(to.x - (1280.0 - seen[0].x)) < 40.0 and absf(to.y - seen[0].y) < 2.0 if way.x != 0.0 else to != null and absf(to.y - (720.0 - seen[0].y)) < 40.0 and absf(to.x - seen[0].x) < 2.0)
		ok("wall %s goes on across" % way, across, seen)
		if seen[2] == null: continue
		var shot: Node2D = seen[2]
		ok("wall %s at 70%%" % way, absf(shot.Damage - 4.0 * 0.7) < 0.01 or absf(shot.Damage - 4.0 * 1.25 * 0.7) < 0.01, shot.Damage)
		ok("wall %s full range" % way, shot.RangeProgress < 0.05, shot.RangeProgress)
		ok("wall %s once" % way, shot.Direction == way and shot.ProcCoefficient == 0.0)
		# A second wall ends it
		shot.MaxRange = 5000.0
		var gone := false
		for i in 360:
			await ticks(1)
			if not is_instance_valid(shot) or shot.is_queued_for_deletion(): gone = true; break
		ok("wall %s then breaks" % way, gone)

## Two walls in one step.
func corner() -> void:
	await start(0, ["folded_veil"])
	hero.DebugAddMod(RANGE, 0, 600.0, "test")
	var folded := 0
	for i in 12:
		var seen: Array = await follow(Vector2(1100, 540) + Vector2(i, 0), Vector2(1, 1).normalized())
		if seen[1] != null and seen[1].x > 60.0 and seen[1].x < 1220.0 and seen[1].y > 60.0 and seen[1].y < 660.0:
			await ticks(5)
			if is_instance_valid(seen[2]) and not seen[2].is_queued_for_deletion(): folded += 1
	ok("corners fold too", folded == 12, folded)

func no_attack() -> void:
	await start(0, ["folded_veil"])
	var foe := foe_at(Vector2(200, 200))
	var seen: Array = await follow(Vector2(1100, 200), Vector2.RIGHT)
	hero.DebugInvincible = false
	hero.TakeDamage(1)
	var before: Dictionary = hero.DebugSnapshot()
	var hits: int = gm.DebugEventCount("PreHit")
	var health: float = foe.CurrentHealth
	await ticks(60)
	var after: Dictionary = hero.DebugSnapshot()
	ok("a folded shot hurts", seen[1] != null and foe.CurrentHealth < health, health - foe.CurrentHealth)
	ok("and wins nothing back", before["hp"] < before["max_hp"] and after["hp"] == before["hp"] and after["rally_won"] == before["rally_won"])
	ok("and sets off no relic", gm.DebugEventCount("PreHit") == hits)
	foe.queue_free()

func blade() -> void:
	await start(1, ["folded_veil"])
	clear()
	hero.global_position = Vector2(1130, 200)
	hero.DebugAttack(Vector2.RIGHT)
	ok("a blade sends its echo", shots().size() == 1)
	var seen: Array = await follow(Vector2(1130, 200), Vector2.RIGHT)
	ok("which folds", seen[1] != null and seen[1].x < 120.0, seen)

func fireball() -> void:
	await start(2, ["folded_veil"])
	var foe := foe_at(Vector2(1190, 260))
	var health: float = foe.CurrentHealth
	var seen: Array = await follow(Vector2(1080, 200), Vector2.RIGHT, true)
	await ticks(2)
	ok("a fireball folds and doesn't burst", seen[1] != null and foe.CurrentHealth == health, [seen, health - foe.CurrentHealth])
	foe.queue_free()

func left_out() -> void:
	await start(0, ["folded_veil", "sermon_bell"])
	hero.global_position = Vector2(1150, 200)
	clear()
	for i in 6: hero.DebugAttack(Vector2.DOWN)
	clear()
	await ticks(1)
	var bells := shots()
	var jumped := 0
	var last := {}
	for i in 60:
		for s: Node2D in shots():
			if last.has(s) and last[s].distance_to(s.global_position) > 100.0: jumped += 1
			last[s] = s.global_position
		await ticks(1)
	ok("bell shots don't fold", bells.size() == 8 and jumped == 0, [bells.size(), jumped])
	var stone: Node2D = load("res://scenes/environments/RoomObstacle.tscn").instantiate()
	if stone != null:
		rooms().CurrentRoom.add_child(stone)
		stone.global_position = Vector2(1000, 250)
		await ticks(3)
		var seen: Array = await follow(Vector2(900, 250), Vector2.RIGHT)
		ok("a stone ends it", seen[1] == null and seen[2] == null, seen)

func pair() -> void:
	await start(0, ["folded_veil", "rubber_core"])
	ok("pair", hero.HasSynergy("endless_hall"))
	var seen: Array = await follow(Vector2(1100, 200), Vector2.RIGHT)
	ok("folds first at full damage", seen[1] != null and seen[1].x < 120.0 and absf(seen[2].Damage - 4.0) < 0.01, seen)
	if seen[2] == null: return
	var shot: Node2D = seen[2]
	shot.MaxRange = 5000.0
	var way: float = 1.0
	for i in 300:
		await ticks(1)
		if not is_instance_valid(shot): break
		way = shot.Direction.x
		if way < 0.0: break
	ok("then bounces", is_instance_valid(shot) and way < 0.0)
