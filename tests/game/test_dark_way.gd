extends SceneTree

# The dark way down to floors 2 and 3: the same floor with one more foe in every fight and one more champion in two. What was added leaves
# nothing, and the last fight pays one of two relics that don't raise attacks. Also after Continue; never in older runs.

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

func start(run_seed: String, who: int = 0) -> void:
	gm.DebugUnlockAll()
	gm.SelectedClass = who
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(run_seed)
	gm.StartNewRun()
	await ticks(110)
	hero = get_first_node_in_group("player")

func reload() -> void:
	gm.ReturnToMenu()
	await ticks(70)
	gm.ContinueSavedRun()
	await ticks(110)
	hero = get_first_node_in_group("player")

func fights() -> Array[Vector2i]:
	var out: Array[Vector2i] = []
	var layout: String = rooms().DebugLayout()
	for i in layout.length():
		if layout[i] == "1" and i != 40: out.append(Vector2i(i % 9, i / 9))
	return out

func foes() -> Array[Node]:
	return rooms().CurrentRoom.find_children("*", "CharacterBody2D", true, false).filter(func(e: Node) -> bool: return e.is_in_group("enemies") and not e.is_queued_for_deletion())

func kill_all() -> void:
	for e in foes(): e.TakeDamage(1000000.0, false)
	await ticks(12)

func enter(cell: Vector2i) -> void:
	hero.global_position = Vector2(640, 600)
	rooms().EnterRoom(cell, "bottom")
	await ticks(6)

func relic_ids() -> Array:
	var out := []
	for r in hero.DebugSnapshot()["relics"]: out.append(r)
	return out


func boss_room() -> void:
	rooms().EnterRoom(rooms().DebugFindRoom(2), "center")
	await ticks(5)
	var boss: Node = rooms().CurrentRoom.find_children("*", "CharacterBody2D", true, false).filter(func(n: Node) -> bool: return n.has_method("DebugEndIntro"))[0]
	boss.DebugHoldAttacks = true
	boss.DebugEndIntro()
	hero.global_position = Vector2(200, 200)
	await ticks(5)
	boss.DebugKill()
	await ticks(330)

func traps() -> Array:
	return rooms().CurrentRoom.get_children().filter(func(n: Node) -> bool: return "OneOfTwo" in n and not n.is_queued_for_deletion())

func added() -> int: return foes().filter(func(e: Node) -> bool: return e.LeavesNothing).size()
func champions() -> int: return foes().filter(func(e: Node) -> bool: return e.Champion != 0).size()

func run() -> void:
	await ticks(20)
	await start("11")
	plans()
	await two_stairs()
	await dark_floor()
	await the_last_fight()
	await older_runs()
	finish()

## 400 floors, quiet and dark: the same rooms and foes, and one more at the end of each list.
func plans() -> void:
	var doors := [Vector2(640, 119), Vector2(640, 601), Vector2(119, 360), Vector2(1161, 360)]
	var to_door := func(p: Vector2) -> float: return doors.map(func(d: Vector2) -> float: return d.distance_to(p)).min()
	var bad: Array[String] = []; var fights_seen := 0; var kinds := {}
	for s in range(1, 401):
		var f := 2 + s % 2
		var mode := s % 3
		var quiet: PackedStringArray = rooms().DebugPlanFor(s, f, mode).split("\n").slice(1)
		var dark: PackedStringArray = rooms().DebugDarkPlanFor(s, f, mode).split("\n")
		var stars := 0
		if dark.size() != quiet.size(): bad.append("%d other rooms" % s)
		for i in dark.size():
			fights_seen += 1
			if not dark[i].begins_with(quiet[i] + " "): bad.append("%d: %s / %s" % [s, quiet[i], dark[i]]); continue
			var more := dark[i].substr(quiet[i].length() + 1).split(" ")
			if "*1" in more: stars += 1
			if more[1] != "+1" or not "@" in more[0]: bad.append("%d: %s" % [s, more]); continue
			kinds[more[0].get_slice("@", 0)] = true
			var places: Array[Vector2] = []
			for foe in dark[i].split(" "):
				if "@" in foe: places.append(Vector2(float(foe.get_slice("@", 1).get_slice(",", 0)), float(foe.get_slice(",", 1))))
			var last: Vector2 = places.pop_back()
			if to_door.call(last) < places.map(func(p: Vector2) -> float: return to_door.call(p)).min() - 1.5: bad.append("%d near a door" % s)
			if places.any(func(p: Vector2) -> bool: return p.distance_to(last) < 46.5): bad.append("%d on another" % s)
			if dark[i].count("Shooter@") > 2 or dark[i].count("Turret@") > 2 or dark[i].count("Guard@") > 1: bad.append("%d too many: %s" % [s, dark[i]])
		if stars != mini(2, dark.size()): bad.append("%d: %d rooms with a champion" % [s, stars])
	ok("the_quiet_floor_and_one_more_foe", bad.is_empty() and fights_seen > 1500, "%d fights, %s" % [fights_seen, bad.slice(0, 3)])
	ok("of_all_kinds", kinds.size() >= 5, kinds.keys())

func two_stairs() -> void:
	hero.DebugInvincible = true
	await boss_room()
	var two := traps()
	ok("two_ways_down", two.size() == 2 and two[0].Dark != two[1].Dark, two.size())
	if two.size() != 2: return
	var dark: Node2D = two[0] if two[0].Dark else two[1]
	var sign_text: String = dark.get_child(dark.get_child_count() - 1).text
	ok("the_sign_says_what_waits", sign_text.contains("DARK") and sign_text.contains("one more foe") and sign_text.contains("one of two relics"), sign_text)
	hero.global_position = dark.global_position
	await ticks(60)
	ok("it_leads_to_the_dark_floor", gm.CurrentFloor == 2 and gm.DarkFloor, "%d %s" % [gm.CurrentFloor, gm.DarkFloor])
	var shown: bool = current_scene.find_children("*", "Label", true, false).any(func(l: Label) -> bool: return l.is_visible_in_tree() and l.text.begins_with("Floor 2 ☾"))
	ok("with_a_sign_beside_its_name", shown)

func dark_floor() -> void:
	await start("77")
	gm.NextFloor()
	await ticks(20)
	var quiet := [rooms().DebugLayout(), rooms().DebugRoomItems(), rooms().DebugGuestKind("77", 2), rooms().DebugBossRelic()]
	ok("the_quiet_way_is_quiet", not gm.DarkFloor and rooms().DebugDarkRelics() == "")
	var usual := {}
	hero.DebugInvincible = true
	for cell in fights():
		await enter(cell)
		usual[cell] = [foes().size(), champions()]
		await kill_all()
	ok("and_pays_no_relic", rooms().DebugGifts() == "", rooms().DebugGifts())

	await start("77")
	gm.Descend(true)
	await ticks(20)
	hero.DebugInvincible = true
	ok("the_same_map_items_and_boss_relic", [rooms().DebugLayout(), rooms().DebugRoomItems(), rooms().DebugGuestKind("77", 2), rooms().DebugBossRelic()] == quiet, rooms().DebugRoomItems())
	var relics: String = rooms().DebugDarkRelics()
	ok("two_relics_wait", relics.split("+").size() == 2, relics)
	await reload()
	hero.DebugInvincible = true
	ok("dark_after_continue", gm.DarkFloor and rooms().DebugDarkRelics() == relics, relics)
	var wrong: Array[String] = []; var more_champions := 0
	var cells := fights()
	for cell in cells:
		if cell == cells[-1]: break
		await enter(cell)
		if foes().size() != usual[cell][0] + 1 or added() < 1: wrong.append("%s: %d foes, usually %d, %d added" % [cell, foes().size(), usual[cell][0], added()])
		more_champions += champions() - usual[cell][1]
		await kill_all()
	await enter(cells[-1])
	if foes().size() != usual[cells[-1]][0] + 1: wrong.append(str(cells[-1]))
	more_champions += champions() - usual[cells[-1]][1]
	ok("one_more_foe_in_every_fight", wrong.is_empty() and cells.size() >= 3, wrong)
	# The added foe can be a champion by its own luck
	ok("two_more_champions", more_champions >= 2 and more_champions <= 4, more_champions)
	ok("no_relic_before_the_last_fight", rooms().DebugGifts() == "", rooms().DebugGifts())

func the_last_fight() -> void:
	var relics: String = rooms().DebugDarkRelics()
	var cell: Vector2i = rooms().CurrentRoomPos
	await kill_all()
	ok("the_last_fight_pays_them", rooms().DebugGifts() == "%d,%d=%s" % [cell.x, cell.y, relics] and rooms().DebugDarkRelics() == "", rooms().DebugGifts())
	await reload()
	hero.DebugInvincible = true
	var two: Array = get_nodes_in_group("pickups").filter(func(n: Node) -> bool: return "ItemId" in n and n.ItemId in relics.split("+") and not n.is_queued_for_deletion())
	ok("they_wait_after_continue", two.size() == 2 and two.all(func(n: Node) -> bool: return n.Role == 2), two.size())
	if two.size() != 2: return
	hero.global_position = Vector2(640, 620)
	await ticks(20)
	hero.global_position = two[0].global_position
	await ticks(40)
	ok("the_hero_takes_one", relic_ids().size() == 1 and two[1].Crumbled, relic_ids())
	gm.NextFloor()
	await ticks(20)
	ok("the_next_floor_is_quiet_again", not gm.DarkFloor and rooms().DebugDarkRelics() == "")

func older_runs() -> void:
	await start("11")
	gm.ReturnToMenu()
	await ticks(70)
	gm.DebugFinishSaving()
	for path: String in ["user://veilbound_run_guest.json", "user://veilbound_run_guest.json.bak"]:
		var text := FileAccess.get_file_as_string(path).replace("\"ContentVersion\":4", "\"ContentVersion\":3").replace("\"ContentVersion\": 4", "\"ContentVersion\": 3")
		var f := FileAccess.open(path, FileAccess.WRITE)
		f.store_string(text)
		f.close()
	gm.ContinueSavedRun()
	await ticks(110)
	hero = get_first_node_in_group("player")
	hero.DebugInvincible = true
	await boss_room()
	ok("an_older_run_has_one_way", gm.RunContentVersion == 3 and traps().size() == 1 and not traps()[0].Dark, traps().size())
