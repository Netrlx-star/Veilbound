extends SceneTree

# Floor generation: 40 generated floors, each must have exactly one boss room, one treasure room,
# one shop and a hidden secret room, all reachable (the generator only grows connected rooms), also for
# a hero without a key: a key-locked shop must never be the only way to another room.
# Then 4000 floors that are only drawn: some are a ring without a dead end, and need their boss room too.

var frame := 0
var gm
var floors := 0
var wait_until := 0
var missing := {"boss": 0, "treasure": 0, "shop": 0, "secret": 0}
var room_counts := []
var shops := {"locked": 0, "open": 0, "locked_in_the_way": 0}
const DIRS := {"top": Vector2i(0, -1), "bottom": Vector2i(0, 1), "left": Vector2i(-1, 0), "right": Vector2i(1, 0)}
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

## Whether the shop's doors are locked, and whether a hero without a key can still reach every other room.
func check_shop(rm) -> void:
	var shop: Vector2i = rm.DebugFindRoom(4)
	if shop == Vector2i(-1, -1): return
	var locked := false
	for d in DIRS:
		var hall: Vector2i = shop - DIRS[d]
		if not rm.IsRoomAt(hall): continue
		rm.EnterRoom(hall, "center")
		if rm.CurrentRoom.find_child("Door_" + d, true, false).get_meta("locked"): locked = true
	shops["locked" if locked else "open"] += 1
	var seen := {Vector2i(4, 4): true}
	var queue := [Vector2i(4, 4)]
	while not queue.is_empty():
		var at: Vector2i = queue.pop_back()
		for d in DIRS.values():
			var next: Vector2i = at + d
			if rm.IsRoomAt(next) and next != shop and next != rm.SecretRoomCell and not seen.has(next):
				seen[next] = true; queue.append(next)
	var others: int = rm.DebugRoomTypeCounts()[0] - 1 - (0 if rm.SecretRoomCell == Vector2i(-1, -1) else 1)
	if locked and seen.size() < others: shops.locked_in_the_way += 1

## Draws many floors and counts those without exactly one of each special room, and those with rooms behind the boss.
func many(rm) -> void:
	var wrong := {"boss": [], "treasure": [], "shop": []}
	var behind := []
	for s in range(1, 4001):
		var grid: String = rm.DebugGenerateFloor(s)
		for t in [["boss", "2"], ["treasure", "3"], ["shop", "4"]]:
			if grid.count(t[1]) != 1: wrong[t[0]].append(s)
		var size := int(sqrt(grid.length()))
		var seen := {(size / 2) * size + size / 2: true}
		var queue := seen.keys()
		while not queue.is_empty():
			var at: int = queue.pop_back()
			for d in [-size, size, -1 if at % size > 0 else 0, 1 if at % size < size - 1 else 0]:
				var next: int = at + d
				if next < 0 or next >= grid.length() or seen.has(next) or grid[next] in ["0", "2"]: continue
				seen[next] = true; queue.append(next)
		if seen.size() != grid.length() - grid.count("0") - grid.count("2"): behind.append(s)
	for t in wrong: ok("4000_floors_one_" + t, wrong[t].is_empty(), "%d wrong, first %s" % [wrong[t].size(), wrong[t].slice(0, 5)])
	ok("no_room_only_behind_the_boss", behind.is_empty(), "%d, first %s" % [behind.size(), behind.slice(0, 5)])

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
	check_shop(rm)
	floors += 1
	if floors >= 40:
		ok("every_floor_one_boss_room", missing.boss == 0, str(missing.boss))
		ok("every_floor_one_treasure_room", missing.treasure == 0, str(missing.treasure))
		ok("every_floor_one_shop", missing.shop == 0, str(missing.shop))
		ok("every_floor_has_secret", missing.secret == 0, str(missing.secret))
		ok("locked_shop_never_in_the_way", shops.locked_in_the_way == 0, str(shops))
		ok("most_shops_are_locked", shops.locked > shops.open, str(shops))
		ok("room_counts_sane", room_counts.min() >= 5, "min=%d max=%d" % [room_counts.min(), room_counts.max()])
		many(rm)
		finish(); return false
	for e in get_nodes_in_group("enemies"): e.queue_free()
	gm.NextFloor()
	wait_until = frame + 4
	return false
