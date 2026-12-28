extends SceneTree

# A foe moves and shoots by its own dice, from its spawn seed. Whatever else rolls Godot's global ones (decoration, and there is more of it
# with the art packs) changes nothing: the same seed is the same fight on every PC.

const KINDS: Array[String] = ["Fly", "Slime", "Shooter", "Charger"]
var gm: Node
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

func ticks(n: int) -> void: for i in n: await physics_frame

## Where a foe is over five seconds, while something else rolls `noise` times a frame.
func path(kind: String, spawn_seed: int, noise: int) -> String:
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ticks(125)
	var hero: Node2D = get_first_node_in_group("player")
	hero.DebugInvincible = true
	var room: Node2D
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): room = c.CurrentRoom
	hero.global_position = room.global_position + Vector2(640, 500)
	seed(noise + 1)
	var e: Node2D = load("res://scenes/enemies/%sEnemy.tscn" % kind).instantiate()
	e.SpawnSeed = spawn_seed
	e.IsSummon = true
	room.add_child(e)
	e.global_position = room.global_position + Vector2(300, 200)
	var way := ""
	for i in 300:
		for n in noise: randf()
		await physics_frame
		if i % 30 == 29: way += "%.2v " % (e.global_position - room.global_position)
	e.free()
	return way

func run() -> void:
	await ticks(20)
	for kind in KINDS:
		var quiet := await path(kind, 5, 0)
		var noisy := await path(kind, 5, 3)
		ok("%s_same_way" % kind, quiet == noisy, "" if quiet == noisy else quiet.left(90) + " | " + noisy.left(90))
		if kind in ["Fly", "Charger"]:
			ok("%s_other_seed_other_way" % kind, await path(kind, 6, 0) != quiet)
	finish()
