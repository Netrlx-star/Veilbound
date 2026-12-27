extends SceneTree

# An ordinary foe leaves a heart in 30% of cases when one is of use to this hero, else in 10%, and a room gives two at most, also when the hero
# comes back. At the limit nothing takes its place. A foe's roll is the first number of its seed, so the test knows what each one must drop.

const HEART := 0
const COIN := 1
var gm: Node
var hero: Node2D
var results: Array[String] = []
var next_seed := 1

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

func start(hero_class: int, mode := 0) -> void:
	gm.DebugUnlockAll()
	gm.SelectedClass = hero_class
	gm.SelectedDifficulty = mode
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ticks(130)
	hero = get_first_node_in_group("player")

## A seed whose first number lies between the two.
func seed_for(low: float, high: float) -> int:
	var rng := RandomNumberGenerator.new()
	while true:
		next_seed += 1
		rng.seed = next_seed
		var roll := rng.randf()
		if roll >= low and roll < high: return next_seed
	return 0

## Kills a foe with that roll far from the hero and says what lies there: a type, or -1.
func drop(low: float, high: float, champion := 0) -> int:
	var room: Node = rooms().CurrentRoom
	hero.global_position = room.global_position + Vector2(200, 600)
	for i in 60:
		var foe: Node2D = load("res://scenes/enemies/SlimeEnemy.tscn").instantiate()
		foe.SpawnSeed = seed_for(low, high)
		foe.Champion = champion
		room.add_child(foe)
		foe.global_position = room.global_position + Vector2(1000, 200)
		if foe.Champion != champion:   # the seed made it a champion: another one
			foe.free()
			continue
		await ticks(1)
		foe.TakeDamage(9999.0, false)
		await ticks(2)
		var found := -1
		for n in room.get_children():
			if "ConsumablePickup" in str(n.get_script().resource_path if n.get_script() else "") and n.global_position.distance_to(room.global_position + Vector2(1000, 200)) < 60.0 and not n.is_queued_for_deletion():
				found = n.Type
				n.free()
		return found
	return -2

func other_room() -> void:
	var grid: String = rooms().DebugLayout()
	for i in 81:
		var cell := Vector2i(i % 9, i / 9)
		if grid[i] == "1" and cell != rooms().CurrentRoomPos:
			rooms().EnterRoom(cell, "center")
			await ticks(3)
			return

func run() -> void:
	await ticks(20)
	# What counts as "of use" for each hero: lost health, room for a Ward, always coins
	await start(0)
	hero.DebugSetHealthPool(6)
	ok("full_health_seldom", await drop(0.0, 0.10) == HEART and await drop(0.101, 0.30) == COIN)
	await start(0)
	hero.DebugSetHealth(3)
	ok("hurt_more_often", await drop(0.11, 0.299) == HEART and await drop(0.301, 0.45) == COIN)
	await start(6)
	ok("the_warden_can_always_use_one", await drop(0.11, 0.299) == HEART)
	await start(3)
	ok("the_vow_keeper_with_room_for_a_ward", await drop(0.11, 0.299) == HEART)
	for i in 5: hero.UseHeart(1)
	ok("and_without", await drop(0.101, 0.299) == COIN)

	# Two a room, nothing in their place, and a champion's sure heart is not counted
	await start(0)
	hero.DebugSetHealth(3)
	var got: Array[int] = []
	for i in 4: got.append(await drop(0.0, 0.299))
	ok("two_hearts_a_room", got == [HEART, HEART, -1, -1], got)
	ok("coins_go_on", await drop(0.31, 0.54) == COIN)
	ok("a_champion_still_pays", await drop(0.0, 1.0, 1) == HEART)
	var here: Vector2i = rooms().CurrentRoomPos
	await other_room()
	ok("the_next_room_gives_again", rooms().CurrentRoomPos != here and await drop(0.0, 0.299) == HEART)
	rooms().EnterRoom(here, "center")
	await ticks(3)
	ok("not_the_same_one", await drop(0.0, 0.299) == -1)

	# Hard keeps its share: 0.75 of it
	await start(0, 1)
	hero.DebugSetHealth(3)
	ok("hard_has_three_quarters", await drop(0.0, 0.22) == HEART and await drop(0.23, 0.30) == COIN)
	finish()
