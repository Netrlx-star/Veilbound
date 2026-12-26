extends SceneTree

# The 18 drawn rooms, as they really stand in the game. Each is entered in all four mirrorings: nothing at a door, fair places, a reward
# that lies free. Then foes that walk must reach a hero who walks around, from every place, and one who stands still on any side of any stone.
# LAYOUT_PART=1..3 takes one floor's six rooms, so that three runs side by side need a minute.

const WALKERS := ["ChaserEnemy", "SlimeEnemy", "FlyEnemy"]
const TOUCH := 36.0

var gm: Node
var hero: Node2D
var cell := Vector2i.ZERO      # a fight room of this floor
var results: Array[String] = []

func ok(label: String, cond: bool, detail: Variant = "") -> void:
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func ticks(n: int) -> void:
	for i in n: await physics_frame

func rm() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null

func obstacles() -> Array:
	return rm().CurrentRoom.find_children("*", "StaticBody2D", true, false).filter(func(o: Node) -> bool: return o.is_in_group("obstacles"))

func enter(layout: String, group: String, x: bool, y: bool) -> void:
	rm().DebugPlanRoom(cell, layout, group, x, y)
	rm().EnterRoom(cell, "top")
	await ticks(2)

func foe(kind: String, at: Vector2) -> Node2D:
	var e: Node2D = load("res://scenes/enemies/%s.tscn" % kind).instantiate()
	e.position = at
	e.SpawnSeed = 5
	e.IsSummon = true
	rm().CurrentRoom.add_child(e)
	return e

## Lets the foes walk until each has touched the hero, and returns those who didn't. where(t) says where the hero is.
func chase(foes: Array, seconds: float, where: Callable) -> Array:
	for i in int(seconds * 60):
		hero.global_position = where.call(i / 60.0)
		await physics_frame
		for e: Node2D in foes.duplicate():
			if e.global_position.distance_to(hero.global_position) < TOUCH:
				foes.erase(e)
				e.queue_free()
		if foes.is_empty(): return []
	var left := foes.map(func(e: Node2D) -> String: return "%s at %s" % [e.get_script().resource_path.get_file(), e.global_position.round()])
	for e: Node in foes: e.queue_free()
	return left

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
	hero.DebugInvincible = true
	var first: String = rm().DebugPlan().get_slice(" ", 0)
	cell = Vector2i(int(first.get_slice(",", 0)), int(first.get_slice(",", 1)))
	ok("content_has_no_mistakes", gm.DebugContentErrorCount() == 0)
	var ids: Array = rm().DebugLayoutIds()
	ok("18_rooms", ids.size() == 18, ids.size())
	var part := int(OS.get_environment("LAYOUT_PART"))
	if part > 0: ids = ids.slice((part - 1) * 6, part * 6)

	var wrong := []
	var never_moving := []
	var never_standing := []
	var stands := 0
	for n in ids.size():
		var id: String = ids[n]
		for m in 4:
			await enter(id, "", m % 2 == 1, m > 1)
			var name := "%s %d: " % [id, m]
			var there := obstacles()
			if there.is_empty(): wrong.append(name + "no stones at all")
			for d: String in ["top", "bottom", "left", "right"]:
				var door: Vector2 = rm().CurrentRoom.GetPlayerSpawnPosition(d)
				for o: Node2D in there:
					if o.global_position.distance_to(door) < 105.0: wrong.append(name + "a stone at the door " + d)
				for p: Vector2 in rm().DebugFoePlaces(cell):
					if p.distance_to(door) < 220.0: wrong.append(name + "a place at the door " + d)
			for o: Node2D in there:
				for p: Vector2 in rm().DebugFoePlaces(cell):
					if p.distance_to(o.global_position) < 40.0: wrong.append(name + "a place in a stone")
				if o.global_position.distance_to(rm().DebugRewardPlace(cell)) < 40.0: wrong.append(name + "the reward in a stone")
			if there.filter(func(o: Node) -> bool: return o.Type == 1 and o.DropRoll < 0.35).size() > 3: wrong.append(name + "too many full pots")

		# Everybody who walks, from every second place, after a hero who walks a wide circle and then looks for whoever is left
		# (a Fly further away than 250 px flies at random)
		await enter(id, "", n % 2 == 1, n % 4 > 1)
		var foes := []
		var places: Array = rm().DebugFoePlaces(cell)
		for i in range(0, places.size(), 2): foes.append(foe(WALKERS[(i / 2) % 3], places[i]))
		var left := await chase(foes, 70.0, func(t: float) -> Vector2:
			if t < 40.0: return Vector2(640, 360) + Vector2(330, 0).rotated(t * 0.12) * Vector2(1.0, 0.6)
			var to: Vector2 = foes[0].global_position
			return hero.global_position.move_toward(to, 2.0) if hero.global_position.distance_to(to) > 150.0 else hero.global_position)
		if not left.is_empty(): never_moving.append("%s: %s" % [id, left])

		# And a hero who stands close to a stone, on each of its sides, with the foe behind it
		var there := obstacles().map(func(o: Node2D) -> Vector2: return o.global_position)
		for s: Vector2 in there:
			for way: Vector2 in [Vector2.UP, Vector2.DOWN, Vector2.LEFT, Vector2.RIGHT]:
				if there.any(func(o: Vector2) -> bool: return o.distance_to(s + way * 36.0) < 30.0): continue
				var far := s - way * 36.0
				while there.any(func(o: Vector2) -> bool: return o.distance_to(far) < 40.0): far -= way * 36.0
				var stand := s + way * 30.0
				stands += 1
				var from := far - way * 36.0
				var kinds := WALKERS.filter(func(k: String) -> bool: return k != "FlyEnemy" or from.distance_to(stand) < 220.0)
				left = await chase(kinds.map(func(k: String) -> Node2D: return foe(k, from)), 25.0, func(_t: float) -> Vector2: return stand)
				if not left.is_empty(): never_standing.append("%s hero %s: %s" % [id, stand, left])
	ok("rooms_keep_the_rules", wrong.is_empty(), "%d: %s" % [wrong.size(), wrong.slice(0, 5)])
	ok("foes_reach_a_walking_hero", never_moving.is_empty(), never_moving.slice(0, 4))
	ok("foes_reach_a_standing_hero", never_standing.is_empty(), "%d of %d spots: %s" % [never_standing.size(), stands, never_standing.slice(0, 5)])
	finish()

func finish() -> void:
	var fails := 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)
