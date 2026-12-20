extends SceneTree

# Floor generation: 40 generated floors, each must have exactly one boss room, one treasure room,
# one shop and a hidden secret room, all reachable (the generator only grows connected rooms).

var frame := 0
var gm
var floors := 0
var wait_until := 0
var missing := {"boss": 0, "treasure": 0, "shop": 0, "secret": 0}
var room_counts := []
var results := []

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node_or_null("GameManager")
	var scene = load("res://scenes/Game.tscn").instantiate()
	root.add_child(scene)
	current_scene = scene

func find_rm():
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null

func _physics_process(_delta):
	frame += 1
	if frame >= 3000:
		ok("timeout", false); finish(); return false
	if frame < 15 or frame < wait_until: return false
	var rm = find_rm()
	if rm == null: return false
	var c = rm.DebugRoomTypeCounts()   # [rooms, boss, treasure, shop]
	var count = {2: c[1], 3: c[2], 4: c[3]}
	room_counts.append(c[0])
	if count[2] != 1: missing.boss += 1
	if count[3] != 1: missing.treasure += 1
	if count[4] != 1: missing.shop += 1
	if rm.SecretRoomCell == Vector2i(-1, -1): missing.secret += 1
	floors += 1
	if floors >= 40:
		ok("every_floor_one_boss_room", missing.boss == 0, str(missing.boss))
		ok("every_floor_one_treasure_room", missing.treasure == 0, str(missing.treasure))
		ok("every_floor_one_shop", missing.shop == 0, str(missing.shop))
		ok("every_floor_has_secret", missing.secret == 0, str(missing.secret))
		ok("room_counts_sane", room_counts.min() >= 5, "min=%d max=%d" % [room_counts.min(), room_counts.max()])
		finish(); return false
	for e in get_nodes_in_group("enemies"): e.queue_free()
	gm.NextFloor()
	wait_until = frame + 4
	return false
