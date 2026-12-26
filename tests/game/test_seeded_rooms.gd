extends SceneTree

# The same seed gives the same rooms: layout, enemies, champions, obstacles, room drops and shop wares,
# in whatever order the hero walks and whatever else used Godot's global randomness in between.

const ALL := 0
const LAST := 1      # only the last floor's rooms: they must not depend on what was found before
var gm
var frame := 0
var wait_until := 20
var walk := 0
var floor_no := 1
var walks: Array[Dictionary] = []
var cells: Array[Vector2i] = []
var layout := ""
var entered := false
var results: Array[String] = []
# Seed 606: here no two rooms want the same trinket. Where they do, the first one visited gets it (RoomManager.DrawTrinket).
# seed, walk the rooms backwards, difficulty (0 Normal, 2 Nightmare), rooms, floors (cursed rooms: Nightmare, floor 5 and deeper)
const PLAN := [["606", false, 0, ALL, 3], ["606", true, 0, ALL, 3], ["123123", false, 0, ALL, 2], ["606", false, 2, ALL, 6],
	["606", true, 2, ALL, 6], ["606", false, 0, LAST, 3]]
var shop_changes := 0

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
	gm = root.get_node("GameManager")

func find_rm() -> Node:
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null

func start(plan: Array) -> void:
	gm.DebugSetDemoMode(true)       # everything unlocked, so kills in one walk can't change the next one's items
	gm.SelectedClass = 6 if plan[2] == 2 else 0     # the Tithe Warden finds one and a half coins: the half is a roll
	gm.SelectedDifficulty = plan[2]
	gm.DebugSetNextSeed(plan[0])
	walks.append({})
	floor_no = 1
	gm.StartNewRun()

## This floor's rooms, in grid order or backwards.
func plan_floor(rm: Node, backwards: bool) -> void:
	layout = rm.DebugLayout()
	walks[-1]["f%d layout" % floor_no] = layout
	walks[-1]["f%d items" % floor_no] = rm.DebugRoomItems()
	cells.clear()
	for i in layout.length():
		if layout[i] in ["1", "2", "4", "5"] and i != 40: cells.append(Vector2i(i % 9, i / 9))
	if backwards: cells.reverse()
	cells.append(rm.DebugFindRoom(4))          # the shop once more: its wares must still be the same
	if PLAN[walk][3] == LAST and floor_no < PLAN[walk][4]: cells.clear()
	if floor_no == 1:
		for p in get_nodes_in_group("player"): p.DebugSetTrinket("pilgrims_token")     # shops sell a trinket too

## Enters a room, writes down what is in it and kills everything there.
func enter(rm: Node, backwards: bool) -> void:
	var c: Vector2i = cells[0]
	if backwards:
		for i in 7: randi()          # something else rolled dice
	for p in get_nodes_in_group("player"): p.DebugSetHealthPool(40); p.DebugSetHealth(39); p.DebugSetCoins(39)      # hurt, so the heart chance stays the same
	rm.EnterRoom(c, "center")
	if layout[c.y * 9 + c.x] == "2":
		for e in rm.CurrentRoom.find_children("*", "CharacterBody2D", true, false):
			if "SpawnSeed" in e: walks[-1][key(c) + " boss"] = str(e.SpawnSeed)      # decides what it drops
	if layout[c.y * 9 + c.x] != "1": return
	walks[-1][key(c)] = rm.DebugRoomContent()
	for e in rm.CurrentRoom.find_children("*", "CharacterBody2D", true, false):
		if e.has_method("DebugSetHealth") and not e.is_in_group("player"): e.TakeDamage(1000000.0, false)
	for o in rm.CurrentRoom.find_children("*", "StaticBody2D", true, false):
		if o.is_in_group("obstacles"): o.Explode()

## A few frames later: what the enemies and obstacles left, what the room gave, what the shop sells.
func collect(rm: Node) -> void:
	var c: Vector2i = cells.pop_front()
	var type := layout[c.y * 9 + c.x]
	if type == "2": return
	var things: Array[String] = []
	for n in rm.CurrentRoom.find_children("*", "Area2D", true, false):
		if "Price" in n and "Value" in n: things.append("%d:%d:%d@%d,%d" % [n.Type, n.Value, n.Price, n.position.x, n.position.y] if type == "4" else "%dx%d" % [n.Type, n.Value])
	for n in rm.CurrentRoom.find_children("*", "", true, false):
		if type == "4" and "ItemId" in n: things.append(n.ItemId)
	things.sort()
	if type == "4" and walks[-1].get(key(c) + " shop", ",".join(things)) != ",".join(things): shop_changes += 1
	walks[-1][key(c) + {"1": " loot", "4": " shop", "5": " bargain"}[type]] = ",".join(things) if type != "5" else rm.DebugRoomDrop(c.x, c.y)
	if type == "1": walks[-1][key(c) + " drop"] = rm.DebugRoomDrop(c.x, c.y)

func key(c: Vector2i) -> String: return "f%d %d,%d" % [floor_no, c.x, c.y]

func differing(a: Dictionary, b: Dictionary, part: String) -> Array:
	var out := []
	var n := 0
	for k in a:
		if k.ends_with(" " + part) if part != "" else k.split(" ").size() == 2 and k.contains(","):
			n += 1
			if a[k] != b.get(k, "missing"): out.append(k)
	return out if n > 0 else ["nothing to compare"]

func compare(name: String, a: Dictionary, b: Dictionary, parts := ["layout", "items", "", "loot", "drop", "shop", "bargain", "boss"]) -> void:
	for part in parts:
		var d := differing(a, b, part)
		ok("%s_same_%s" % [name, part if part != "" else "enemies_and_obstacles"], d.is_empty(),
			"" if d.is_empty() else "%d differ, e.g. %s: %s | %s" % [d.size(), d[0], str(a.get(d[0])).left(90), str(b.get(d[0])).left(90)])

func _physics_process(_delta: float) -> bool:
	frame += 1
	if frame > 6000: ok("timeout", false, "walk %d floor %d" % [walk, floor_no]); finish(); return false
	if frame < wait_until: return false
	if walks.size() == walk:
		start(PLAN[walk]); wait_until = frame + 90; return false
	var rm := find_rm()
	if rm == null or paused or gm.DebugRunSeed() != PLAN[walk][0]: return false
	if not walks[-1].has("f%d layout" % floor_no): plan_floor(rm, PLAN[walk][1])
	if not cells.is_empty():
		if entered: collect(rm)
		else: enter(rm, PLAN[walk][1])
		wait_until = frame + (2 if entered else 5)
		entered = not entered
		return false
	if floor_no < PLAN[walk][4]:
		floor_no += 1
		gm.NextFloor()
		wait_until = frame + 20
		return false
	walk += 1
	wait_until = frame + 10
	if walk < PLAN.size(): return false
	compare("normal", walks[0], walks[1])
	compare("nightmare", walks[3], walks[4])
	# Everything the shorter walk saw. A curse appears once a run: one that the longer walk had already found
	# on an earlier floor must be replaced there, and only then may the two differ.
	compare("skipping_floors", walks[5], walks[0], ["layout", "items", "", "loot", "drop", "shop", "boss"])
	var found := {}
	for k in walks[0]:
		if k.ends_with(" bargain") and not walks[5].has(k): found[walks[0][k]] = true
	for k in walks[5]:
		if k.ends_with(" bargain"):
			ok("curse_changes_only_if_already_found", (walks[5][k] == walks[0][k]) != found.has(walks[5][k]),
				"%s | %s, found before: %s" % [walks[5][k], walks[0][k], found.keys()])
	ok("shop_stays_the_same_on_the_next_visit", shop_changes == 0, str(shop_changes))
	ok("shops_sold_a_trinket", walks[0].keys().any(func(k): return k.ends_with(" shop") and walks[0][k].count("_") >= 2), "")
	var boss_seeds: Array = walks[0].keys().filter(func(k): return k.ends_with(" boss")).map(func(k): return walks[0][k])
	ok("every_boss_has_its_own_seed", boss_seeds.size() == 3 and not boss_seeds.has("0") and boss_seeds[0] != boss_seeds[1], str(boss_seeds))
	var nightmare := " ".join(walks[3].values())
	var champions := 0
	for c in ["Crimson", "Zephyr", "Plague", "Volatile"]: champions += nightmare.count("/" + c)
	ok("nightmare_had_cursed_rooms_and_champions", nightmare.contains("cursed ") and champions > 0,
		"%d cursed rooms, %d champions" % [nightmare.count("cursed "), champions])
	var rooms := {}
	var drops := 0
	var fights := 0
	for k in walks[0]:
		if k.ends_with(" drop") and walks[0][k] != "": drops += 1
		if k.split(" ").size() == 2 and k.contains(","): rooms[walks[0][k]] = true; fights += 1
	ok("rooms_differ_from_each_other", fights >= 10 and rooms.size() == fights, "%d of %d" % [rooms.size(), fights])
	ok("rooms_dropped_something", drops > 0, str(drops))
	ok("enemies_left_loot", walks[0].keys().any(func(k): return k.ends_with(" loot") and walks[0][k] != ""))
	ok("another_seed_another_floor", walks[0]["f1 layout"] != walks[2]["f1 layout"] and walks[0]["f2 layout"] != walks[2]["f2 layout"])
	finish()
	return false
