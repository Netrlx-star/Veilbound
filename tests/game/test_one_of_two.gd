extends SceneTree

# A treasure room shows two items of one role, off every straight way from a door. Taking one ends the offer, also after coming back and after
# Continue. Rite Candle keeps the role. A save from before has one item, and it stands in the middle. Other rooms have one.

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

func start(run_seed: String) -> void:
	gm.DebugUnlockAll()
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(run_seed)
	gm.StartNewRun()
	await ticks(130)
	hero = get_first_node_in_group("player")

func offers() -> Array[Node2D]:
	var out: Array[Node2D] = []
	for n in get_nodes_in_group("pickups"):
		if "Slot" in n and n.Slot >= 0 and n.Price == 0 and not n.is_queued_for_deletion() and rooms().CurrentRoom.is_ancestor_of(n): out.append(n)
	out.sort_custom(func(a: Node2D, b: Node2D) -> bool: return a.Slot < b.Slot)
	return out

func ids() -> Array[String]:
	var out: Array[String] = []
	for p in offers(): out.append(p.ItemId)
	return out

func go(type: int) -> void:
	rooms().EnterRoom(rooms().DebugFindRoom(type), "bottom")
	hero.global_position = Vector2(200, 560)
	await ticks(40)

func text_of(cell: Vector2i) -> String:
	for part: String in rooms().DebugRoomItems().split(";"):
		if part.begins_with("%d,%d=" % [cell.x, cell.y]): return part.get_slice("=", 1)
	return ""

func run() -> void:
	await ticks(30)
	await start("11")
	await pairs()
	await no_accident()
	await candle()
	await leave_and_continue()
	await take_one()
	await old_save()
	await single_rooms()
	starting_kit()
	finish()

## What the hero starts with is out of the pool before the first room is drawn, so it is never one of the two.
func starting_kit() -> void:
	gm.SelectedClass = 2
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	ok("starting active is out of the pool", "ember_censer" in gm.DebugPoolRemoved().split(","), gm.DebugPoolRemoved())
	gm.DebugStartTrial("ember_rite")
	ok("a trial's relics too", "solar_core" in gm.DebugPoolRemoved().split(","), gm.DebugPoolRemoved())

## Many dungeons: two in every treasure room, of one role, and nothing twice on a floor.
func pairs() -> void:
	var twos := 0; var same_role := 0; var treasures := 0; var twice := 0; var elsewhere := 0
	for s in range(20, 26):
		await start(str(s))
		for f in 3:
			var seen := {}
			for part: String in rooms().DebugRoomItems().split(";"):
				for id in part.get_slice("=", 1).split("+"):
					if seen.has(id): twice += 1
					seen[id] = true
			var typed: PackedStringArray = rooms().DebugRoomItemsTyped().split(";")
			var all: PackedStringArray = rooms().DebugRoomItems().split(";")
			for i in all.size():
				if typed[i].begins_with("3:"):
					treasures += 1
					if all[i].contains("+"): twos += 1
				elif all[i].contains("+"): elsewhere += 1
			await go(3)
			var here := offers()
			if here.size() == 2 and here[0].Role == here[1].Role and here[0].Role != 0: same_role += 1
			gm.NextFloor()
			await ticks(20)
			hero = get_first_node_in_group("player")
	ok("two_in_every_treasure_room", treasures >= 18 and twos == treasures, "%d of %d" % [twos, treasures])
	ok("of_one_role", same_role == 18, same_role)
	ok("never_the_same_twice", twice == 0, twice)
	ok("only_there", elsewhere == 0, elsewhere)

## From each door through the middle to each other door nothing is touched.
func no_accident() -> void:
	await start("11")
	var doors: Array[Vector2] = [rooms().CurrentRoom.GetPlayerSpawnPosition("top"), rooms().CurrentRoom.GetPlayerSpawnPosition("bottom"),
		rooms().CurrentRoom.GetPlayerSpawnPosition("left"), rooms().CurrentRoom.GetPlayerSpawnPosition("right")]
	for from in doors:
		for to in doors:
			if from == to: continue
			await go(3)
			hero.global_position = from
			await ticks(20)
			for way: Vector2 in [from, Vector2(640, 360), to]:
				while hero.global_position.distance_to(way) > 6.0:
					hero.global_position = hero.global_position.move_toward(way, 6.0)
					await ticks(1)
			if offers().size() != 2 or offers().any(func(p: Node2D) -> bool: return p.Taken):
				ok("walking_through_takes_nothing", false, "%s to %s" % [from, to]); return
	ok("walking_through_takes_nothing", true)

func candle() -> void:
	await start("12")
	await go(3)
	var before := ids()
	var role: int = offers()[0].Role
	rooms().RerollPedestals()
	await ticks(5)
	var after := ids()
	ok("candle_changes_both", after.size() == 2 and not after.has(before[0]) and not after.has(before[1]), [before, after])
	ok("candle_keeps_the_role", offers()[0].Role == role and offers()[1].Role == role)
	await go(4)
	await go(3)
	ok("candle_is_remembered", ids() == after, ids())

func leave_and_continue() -> void:
	await start("13")
	await go(3)
	var before := ids()
	await go(4)
	await go(3)
	ok("both_wait", ids() == before and before.size() == 2, ids())
	gm.ReturnToMenu()
	await ticks(60)
	gm.ContinueSavedRun()
	await ticks(130)
	hero = get_first_node_in_group("player")
	ok("both_wait_after_continue", ids() == before, [before, ids()])

func take_one() -> void:
	await start("14")
	await go(3)
	var cell: Vector2i = rooms().DebugFindRoom(3)
	var pair := offers()
	hero.global_position = pair[1].global_position + Vector2(0, 60)
	await ticks(10)
	ok("card_says_it", pair[1].CardText.contains("the other crumbles"), pair[1].CardText)
	var held: String = pair[1].ItemId
	ok("taken", pair[1].TryCollect(hero))
	await ticks(2)
	ok("the_other_is_gone", not pair[0].TryCollect(hero) and not pair[0].CanReroll and pair[0].CardText == "")
	ok("not_counted_as_taken", pair[1].Taken and not pair[0].Taken)
	ok("still_known", text_of(cell).ends_with("+" + held), text_of(cell))
	await go(4)
	await go(3)
	ok("nothing_comes_back", offers().is_empty(), ids())
	gm.ReturnToMenu()
	await ticks(60)
	gm.ContinueSavedRun()
	await ticks(130)
	hero = get_first_node_in_group("player")
	ok("nothing_after_continue", offers().is_empty(), ids())

## A save without the second list.
func old_save() -> void:
	await start("15")
	await go(3)
	var first := ids()[0]
	gm.ReturnToMenu()
	await ticks(60)
	var path := ""
	for f in DirAccess.get_files_at("user://"):
		if f.ends_with(".json") and FileAccess.get_file_as_string("user://" + f).contains("SecondRoomItems"): path = "user://" + f
	var saved := FileAccess.get_file_as_string(path)
	var list := RegEx.create_from_string("\"SecondRoomItems\":\\s*\\{[^}]+\\},").search(saved)
	ok("save_found", list != null, path)
	if list == null: return
	var out := FileAccess.open(path, FileAccess.WRITE)
	out.store_string(saved.replace(list.get_string(), "")); out.close()
	gm.ContinueSavedRun()
	await ticks(130)
	hero = get_first_node_in_group("player")
	var here := offers()
	ok("old_save_shows_its_one", here.size() == 1 and here[0].ItemId == first and here[0].position == Vector2(640, 360), ids())

func single_rooms() -> void:
	await start("16")
	await go(5)
	ok("secret_room_has_one", offers().size() == 1, ids())
	await go(3)
	rooms().SpawnBonusPedestal(rooms().CurrentRoom.global_position + Vector2(400, 500))
	await ticks(5)
	offers()[0].TryCollect(hero)
	await ticks(3)
	var bonus: Array[Node] = get_nodes_in_group("pickups").filter(func(n: Node) -> bool: return "Slot" in n and n.Slot == -1 and n.Price == 0 and rooms().CurrentRoom.is_ancestor_of(n))
	ok("omen_of_plenty_stays", bonus.size() >= 1 and bonus.all(func(n: Node) -> bool: return n.CanReroll), bonus.size())
