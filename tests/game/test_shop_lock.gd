extends SceneTree

# The key-locked shop: without a key the door stays shut however long the hero pushes; a key picked up
# at the door opens it; one key is spent once, also after leaving, and after quitting and continuing;
# the Warden's Keyring opens it for free. The hero walks in with the real movement controls.

const DIRS := {"top": Vector2i(0, -1), "bottom": Vector2i(0, 1), "left": Vector2i(-1, 0), "right": Vector2i(1, 0)}
const MOVES := {"top": "move_up", "bottom": "move_down", "left": "move_left", "right": "move_right"}
const SHOP := 4

var results := []
var gm
var shop := Vector2i(-1, -1)
var hall := Vector2i(-1, -1)   # the room in front of the shop
var dir := ""

func ok(label: String, cond: bool, detail := "") -> void:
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
	run()

func frames(n: int) -> void:
	for i in n: await physics_frame

func pl():
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null

func keys() -> int: return pl().DebugSnapshot()["keys"]

func set_keys(n: int) -> void:
	while pl().UseKey(): pass
	if n > 0: pl().AddKeys(n)

## Waits until a run is on screen.
func run_ready() -> bool:
	for i in 300:
		await physics_frame
		if i > 60 and not paused and rm() != null and pl() != null: return true
	return false

## Stands the hero in the cleared, empty room in front of the shop door.
func go_to_hall() -> void:
	rm().EnterRoom(hall, "center")
	await frames(5)
	for e in get_nodes_in_group("enemies"): e.queue_free()
	for o in get_nodes_in_group("obstacles"): o.queue_free()
	rm().CurrentRoom.SetCleared()
	pl().global_position = door().global_position - Vector2(DIRS[dir]) * 160.0
	await frames(40)   # past the pause after a room change

func door():
	return rm().CurrentRoom.find_child("Door_" + dir, true, false)

func in_shop() -> bool: return rm().CurrentRoomPos == shop

## Pushes towards the door until the hero is in the shop, or for n frames.
func push(n: int) -> void:
	Input.action_press(MOVES[dir])
	for i in n:
		await physics_frame
		if in_shop(): break
	Input.action_release(MOVES[dir])
	await frames(5)

func run() -> void:
	gm = root.get_node("GameManager")
	await frames(20)
	gm.DebugSetNextSeed("4242")
	gm.StartNewRun()
	if not await run_ready(): ok("run_started", false); finish(); return
	ok("hero_starts_with_a_key", keys() == 1, str(keys()))
	shop = rm().DebugFindRoom(SHOP)
	for d in DIRS:
		if rm().IsRoomAt(shop - DIRS[d]) and shop - DIRS[d] != rm().SecretRoomCell:
			hall = shop - DIRS[d]; dir = d
	ok("shop_has_a_room_in_front", dir != "", "%s from %s" % [shop, hall])

	set_keys(0)
	await go_to_hall()
	var start: Vector2 = pl().global_position
	await push(150)
	ok("no_key_stays_out", not in_shop(), "room %s" % rm().CurrentRoomPos)
	if in_shop(): await go_to_hall()
	else:
		var pos: Vector2 = pl().global_position
		ok("door_was_reached", door().overlaps_body(pl()) and pos.distance_to(start) > 50.0, str(pos))
		ok("hero_stays_in_the_room", pos.x > 0 and pos.y > 0 and pos.x < 1280 and pos.y < 720, str(pos))

	# Still standing at the door: a key opens it
	set_keys(2)
	await push(150)
	ok("key_opens_the_shop", in_shop())
	ok("one_key_spent", keys() == 1, str(keys()))

	await go_to_hall()
	await push(150)
	ok("opened_shop_stays_open", in_shop() and keys() == 1, "in=%s keys=%d" % [in_shop(), keys()])

	# Quit in the room in front and continue
	set_keys(0)
	await go_to_hall()
	gm.ReturnToMenu()
	await frames(120)
	gm.ContinueSavedRun()
	if not await run_ready(): ok("continued", false); finish(); return
	ok("continued_in_front_of_the_shop", rm().CurrentRoomPos == hall and keys() == 0, "%s keys=%d" % [rm().CurrentRoomPos, keys()])
	await go_to_hall()
	await push(150)
	ok("opened_shop_stays_open_after_continue", in_shop())

	# A fresh run with the Keyring, picked up in front of the shut door
	gm.ReturnToMenu()
	await frames(120)
	gm.DebugSetNextSeed("4242")
	gm.StartNewRun()
	if not await run_ready(): ok("second_run_started", false); finish(); return
	await go_to_hall()
	pl().GrantRelic("wardens_keyring")
	set_keys(2)
	await push(150)
	ok("keyring_opens_the_shop_for_free", in_shop() and keys() == 2, "in=%s keys=%d" % [in_shop(), keys()])
	finish()
