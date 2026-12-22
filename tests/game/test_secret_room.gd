extends SceneTree

# Secret rooms: every floor hides one next to 2+ rooms; a crack shows in the neighbour, a
# bomb reveals it and opens a door, and the room holds a free relic, a cursed bargain
# (2 pedestals), 5 coins and a bomb. Both pedestals are still there after leaving and coming back.
# The seed is fixed: on a few layouts no free cell touches 2 rooms, and the secret then sits next to one.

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

var warmup := 0
var started := false
var frame := 0
var rm
var secret := Vector2i(-1, -1)
var neighbor := Vector2i(-1, -1)
var dir_from_neighbor := ""

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return

func count_pickups(room) -> Dictionary:
	var res = {"pickups": 0, "pedestals": 0}
	for c in room.get_children():
		var s = c.get_script()
		if s == null: continue
		var p: String = s.resource_path
		if p.ends_with("ConsumablePickup.cs"): res.pickups += 1
		if p.ends_with("ItemPedestal.cs"): res.pedestals += 1
	return res

func current_room():
	for c in rm.get_children():
		var s = c.get_script()
		if s and s.resource_path.ends_with("Room.cs") and not c.is_queued_for_deletion():
			return c
	return null

func _physics_process(_delta):
	if not started:
		var gm = root.get_node("GameManager")
		warmup += 1
		if warmup == 20:
			gm.DebugSetNextSeed("4242")
			gm.StartNewRun()
		started = warmup > 20 and not paused and gm.DebugRunSeed() == "4242" and not get_nodes_in_group("player").is_empty()
		if warmup > 600: ok("run_started", false); finish()
		return false
	frame += 1
	if frame >= 900:
		ok("timeout", false); finish(); return false
	if frame == 15:
		rm = current_scene.find_child("*RoomManager*", true, false)
		if rm == null:
			for c in current_scene.get_children():
				if c.get_script() and c.get_script().resource_path.ends_with("RoomManager.cs"): rm = c
		secret = rm.SecretRoomCell
		ok("floor_has_secret", secret != Vector2i(-1, -1), str(secret))
		ok("secret_hidden_at_start", not rm.IsSecretRevealed)
		if secret == Vector2i(-1, -1): finish(); return false
		var dirs = {"top": Vector2i(0, -1), "bottom": Vector2i(0, 1), "left": Vector2i(-1, 0), "right": Vector2i(1, 0)}
		var opposite = {"top": "bottom", "bottom": "top", "left": "right", "right": "left"}
		var nb_count = 0
		for d in dirs:
			var n = secret + dirs[d]
			if rm.IsRoomAt(n):
				nb_count += 1
				if neighbor == Vector2i(-1, -1):
					neighbor = n
					dir_from_neighbor = opposite[d]
		ok("secret_has_2_neighbours", nb_count >= 2, str(nb_count))
		rm.EnterRoom(neighbor, "center")
	if frame == 25:
		var cracks = get_nodes_in_group("secret_walls").size()
		var room = current_room()
		var door_before = room.find_child("Door_" + dir_from_neighbor, true, false) != null
		ok("crack_visible_in_neighbour", cracks >= 1, str(cracks))
		ok("no_door_before_bomb", not door_before)
		# Drop a bomb right next to the crack, inside the room
		var crack = get_nodes_in_group("secret_walls")[0]
		var bomb = load("res://scenes/items/BombEntity.tscn").instantiate()
		var inward = {"top": Vector2(0, 60), "bottom": Vector2(0, -60), "left": Vector2(60, 0), "right": Vector2(-60, 0)}
		bomb.global_position = crack.global_position + inward[dir_from_neighbor]
		current_scene.add_child(bomb)
	if frame == 130:
		var room = current_room()
		var door_after = room.find_child("Door_" + dir_from_neighbor, true, false) != null
		ok("bomb_reveals_secret", rm.IsSecretRevealed)
		ok("bomb_opens_door", door_after)
		rm.EnterRoom(secret, dir_from_neighbor)
	if frame == 140:
		var room = current_room()
		var c = count_pickups(room)
		ok("secret_room_type", room.RoomType == 5, str(room.RoomType))
		ok("secret_room_cleared", room.IsCleared)
		ok("secret_room_loot", c.pedestals == 2 and c.pickups == 6, "pedestals=%d pickups=%d" % [c.pedestals, c.pickups])
		rm.EnterRoom(neighbor, "center")
	if frame == 160:
		rm.EnterRoom(secret, dir_from_neighbor)
	if frame == 175:
		var c = count_pickups(current_room())
		ok("both_pedestals_still_there_on_return", c.pedestals == 2, "pedestals=%d" % c.pedestals)
		finish()
	return false
