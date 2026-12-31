extends SceneTree

# After the boss: trapdoor and (floor 3) portal are there on every visit and after quitting and continuing, the relic
# waits once, and nobody falls who stood on the spot when it opened. Shop prices are the same after continuing.

const CENTRE := Vector2(640, 325)

var gm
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
	gm = root.get_node("GameManager")
	run()

func ticks(n): for i in n: await physics_frame
func pl():
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null
func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null
func boss():
	for e in get_nodes_in_group("enemies"):
		if e.has_method("DebugEndIntro") and not e.is_queued_for_deletion(): return e
	return null
func ready_run() -> bool:
	for i in 400:
		await physics_frame
		if i > 60 and not paused and rm() != null and pl() != null: return true
	return false
func find(part) -> Array:
	return rm().CurrentRoom.get_children().filter(func(n): return n.get_script() != null and part in n.get_script().resource_path and not n.is_queued_for_deletion())
func state() -> String:
	return "trapdoor %d portal %d pedestal %d cleared %s" % [find("Trapdoor").size(), find("VictoryPortal").size(), find("ItemPedestal").size(), rm().CurrentRoom.IsCleared]

func start(seed_code, floor):
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(seed_code)
	gm.StartNewRun()
	await ready_run()
	while gm.CurrentFloor < floor:
		gm.NextFloor()
		await ticks(40)
	pl().DebugInvincible = true

func fight(at):
	rm().EnterRoom(rm().DebugFindRoom(2), "center")
	await ticks(5)
	boss().DebugHoldAttacks = true
	boss().DebugEndIntro()
	pl().global_position = at
	await ticks(5)
	boss().DebugKill()

func neighbour() -> Vector2i:
	var at = rm().DebugFindRoom(2)
	for d in [Vector2i.UP, Vector2i.DOWN, Vector2i.LEFT, Vector2i.RIGHT]:
		if rm().IsRoomAt(at + d) and at + d != rm().SecretRoomCell: return at + d
	return at

func quit_and_continue():
	gm.ReturnToMenu()
	await ticks(100)
	gm.ContinueSavedRun()
	await ready_run()
	await ticks(10)

func run():
	await ticks(20)
	for floor in [1, 3]:
		var want = "trapdoor %d portal %d pedestal 1 cleared true" % ([1, 1] if floor == 3 else [2, 0])   # above floor 3 a quiet and a dark one
		var tag = "floor %d: " % floor
		await start("31337", floor)
		await fight(Vector2(200, 200))
		await ticks(330)
		ok(tag + "after the kill all is there", state() == want, state())
		var item = find("ItemPedestal")[0].ItemId if find("ItemPedestal").size() > 0 else "?"
		rm().EnterRoom(neighbour(), "center")
		await ticks(20)
		rm().EnterRoom(rm().DebugFindRoom(2), "bottom")
		await ticks(20)
		ok(tag + "after leaving and coming back too", state() == want, state())
		await quit_and_continue()
		ok(tag + "after quitting and continuing too", state() == want and rm().CurrentRoomPos == rm().DebugFindRoom(2), state())
		ok(tag + "with the same relic", find("ItemPedestal").size() == 1 and find("ItemPedestal")[0].ItemId == item, item)
		await ticks(90)
		ok(tag + "and the hero, put in the middle, stays", gm.CurrentFloor == floor and gm.IsRunActive)
		if find("Trapdoor").size() > 0:
			pl().global_position = Vector2(200, 200)
			await ticks(20)
			pl().global_position = find("Trapdoor")[0].global_position
			await ticks(60)
			ok(tag + "the trapdoor takes who steps on it", gm.CurrentFloor == floor + 1, str(gm.CurrentFloor))

	# Quit in the very moment of the kill
	await start("31337", 1)
	await fight(Vector2(200, 200))
	await ticks(6)
	await quit_and_continue()
	ok("quitting right at the kill loses nothing", state() == "trapdoor 2 portal 0 pedestal 1 cleared true", state())

	# Quit in the middle of the fight
	await start("31337", 1)
	pl().GrantRelic("viper_fang")
	rm().EnterRoom(rm().DebugFindRoom(2), "center")
	await ticks(200)
	pl().DebugSetHealth(5)
	await quit_and_continue()
	ok("continuing in the fight costs no heart", pl().DebugHealth() == 5 and pl().global_position.distance_to(boss().global_position) > 150.0, [pl().DebugHealth(), pl().global_position])
	ok("quitting in the fight brings the boss back", boss() != null, state())
	ok("and the hero's relics", pl().DebugSnapshot()["relics"].has("viper_fang") if pl().DebugSnapshot().has("relics") else false, pl().DebugSnapshot())
	ok("and says who it is", current_scene.find_child("BossIntroModal", true, false).visible)

	# On the spot when it opens: stay, step off, step on
	for way in [["Trapdoor", 1, CENTRE - Vector2(110, 0)], ["Trapdoor", 1, CENTRE + Vector2(110, 0)], ["Trapdoor", 3, CENTRE - Vector2(110, 0)], ["VictoryPortal", 3, CENTRE + Vector2(110, 0)]]:
		await start("77", way[1])
		await fight(way[2])
		for i in 360:
			pl().global_position = way[2]
			await physics_frame
		ok("%s, floor %d: takes nobody who stood there" % [way[0], way[1]], gm.CurrentFloor == way[1] and gm.IsRunActive)
		pl().global_position = Vector2(200, 200)
		await ticks(20)
		pl().global_position = way[2]
		await ticks(60)
		ok("%s, floor %d: takes them after stepping off and on" % [way[0], way[1]], gm.CurrentFloor > way[1] or not gm.IsRunActive)

	# Shop prices before and after continuing, with a relic that changes them
	await start("4242", 1)
	pl().GrantRelic("gamblers_eye")
	rm().EnterRoom(rm().DebugFindRoom(4), "center")
	await ticks(10)
	var before = prices()
	await quit_and_continue()
	ok("shop prices are the same after continuing", prices() == before and before != "", "%s -> %s" % [before, prices()])
	finish()

func prices() -> String:
	var out = []
	for part in ["ConsumablePickup", "ItemPedestal"]:
		for n in find(part): out.append("%d@%d,%d" % [n.Price, n.position.x, n.position.y])
	out.sort()
	return " ".join(out)
