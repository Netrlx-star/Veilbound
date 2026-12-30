extends SceneTree

# The guest room: one dead end per floor beside an ordinary fight, placed so that nothing else on the floor changes. And its Bell of Trial:
# chosen by standing, one or two more champions in the next fight that leave nothing, then an Omen or one of two trinkets; all of it also
# after Continue. Not in Trials, and not in runs from an older dungeon.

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

func start(run_seed: String, young := false) -> void:
	if not young: gm.DebugUnlockAll()
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(run_seed)
	gm.StartNewRun()
	await ticks(110)
	hero = get_first_node_in_group("player")
	hero.DebugInvincible = true

func reload() -> void:
	gm.ReturnToMenu()
	await ticks(70)
	gm.ContinueSavedRun()
	await ticks(110)
	hero = get_first_node_in_group("player")
	hero.DebugInvincible = true

func fights() -> Array[Vector2i]:
	var out: Array[Vector2i] = []
	var layout: String = rooms().DebugLayout()
	for i in layout.length():
		if layout[i] == "1" and i != 40: out.append(Vector2i(i % 9, i / 9))
	return out

func foes() -> Array[Node]:
	return rooms().CurrentRoom.find_children("*", "CharacterBody2D", true, false).filter(func(e: Node) -> bool: return e.is_in_group("enemies") and not e.is_queued_for_deletion())

func champions() -> int: return foes().filter(func(e: Node) -> bool: return e.Champion != 0).size()
func empty_handed() -> int: return foes().filter(func(e: Node) -> bool: return e.LeavesNothing).size()

func kinds() -> Array[String]:
	var out: Array[String] = []
	for e in foes(): out.append("%s/%s/%s" % [e.scene_file_path.get_file(), e.Champion, e.MaxHealth])
	return out

func kill_all() -> void:
	for e in foes(): e.TakeDamage(1000000.0, false)
	await ticks(12)

func enter(cell: Vector2i) -> void:
	hero.global_position = Vector2(640, 600)
	rooms().EnterRoom(cell, "bottom")
	await ticks(6)

func to_guest() -> Node2D:
	await enter(rooms().DebugFindRoom(6))
	await ticks(30)
	return stand()

func stand() -> Node2D:
	for n in get_nodes_in_group("event_stands"):
		if not n.is_queued_for_deletion() and rooms().CurrentRoom.is_ancestor_of(n): return n
	return null

func choose(s: Node2D) -> void:
	hero.global_position = s.global_position + Vector2(0, 90)
	await ticks(10)
	hero.global_position = s.global_position
	await ticks(75)
	hero.global_position = s.global_position + Vector2(0, 90)
	await ticks(10)

func rings() -> int: return int(rooms().DebugGuest().get_slice("|", 3))

## The pedestals in this room, by what is on them.
func gifts() -> Array[String]:
	var out: Array[String] = []
	for n in get_nodes_in_group("pickups"):
		if "ItemId" in n and not n.is_queued_for_deletion() and not n.Crumbled and rooms().CurrentRoom.is_ancestor_of(n): out.append(n.ItemId)
	return out

func run() -> void:
	await ticks(20)
	places_for_rewards()
	await young_profile()
	await start("11")
	var bells: Array[String] = []
	for s in range(11, 60):
		if rooms().DebugGuestKind(str(s), 1) == "bell": bells.append(str(s))
	deal()
	await placement()
	await start(bells[0])
	await ring_once(bells[0])
	await start(bells[1])
	await ring_twice(bells[1])
	await start(bells[1])
	await no_trinkets()
	await start(bells[2])
	await few_foes_left()
	await start(bells[0])
	await nothing_left()
	await old_and_trial()
	finish()

## Nothing is unlocked: no Omen can come, and only one trinket. The bell still pays, and its card says what.
func young_profile() -> void:
	await start("11", true)
	var bells: Array[String] = []
	for s in range(11, 60):
		if rooms().DebugGuestKind(str(s), 1) == "bell": bells.append(str(s))
	for way: Array in [[1, "a bomb and a key", 1, ""], [2, "then a trinket", 0, ""], [2, "two bombs and two keys", 2, "moth_eaten_glove"]]:
		await start(bells[0], true)
		if way[3] != "": gm.DebugRemoveItem(way[3])
		var bell := await to_guest()
		var tag := "young_profile_%d_%s" % [way[0], way[1].replace(" ", "_")]
		ok(tag + "_on_the_card", bell.DebugOffer().contains(way[1]) and not bell.DebugOffer().contains("Omen"), bell.DebugOffer())
		for i: int in way[0]: await choose(bell)
		var had: Array[int] = [hero.DebugSnapshot()["bombs"], hero.DebugSnapshot()["keys"]]
		await enter(fights()[0])
		await kill_all()
		var more: Array[int] = [hero.DebugSnapshot()["bombs"] - had[0], hero.DebugSnapshot()["keys"] - had[1]]
		ok(tag + "_paid", more == [way[2], way[2]] and rooms().DebugGifts().ends_with("moth_eaten_glove") == (way[2] == 0), "%s %s" % [more, rooms().DebugGifts()])

## Every layout, every way round: the room's own drop and four gifts at once.
func places_for_rewards() -> void:
	var rm: Node = load("res://scripts/systems/RoomManager.cs").new()
	var bad: Array[String] = []
	var checked := 0
	for id: String in rm.DebugLayoutIds():
		for flips in 4:
			var all: Array[Vector2] = [rm.DebugRewardPlaceOf(id, flips & 1 > 0, flips & 2 > 0)]
			for p: Vector2 in rm.DebugGiftPlaces(id, flips & 1 > 0, flips & 2 > 0): all.append(p)
			checked += 1
			if all.size() != 5: bad.append("%s/%d has %d" % [id, flips, all.size()])
			for i in all.size():
				for j in i:
					if all[i].distance_to(all[j]) < 90.0: bad.append("%s/%d %s %s" % [id, flips, all[i], all[j]])
	rm.free()
	ok("rewards_have_room_in_every_layout", checked == 72 and bad.is_empty(), "%d checked, %s" % [checked, bad])

## Floors 1 and 2 have both, in either order.
func deal() -> void:
	var first := 0; var same := 0
	for s in range(1, 201):
		var one: String = rooms().DebugGuestKind(str(s), 1)
		if one == "bell": first += 1
		if one == rooms().DebugGuestKind(str(s), 2): same += 1
	ok("both_on_the_first_two_floors", same == 0 and first > 70 and first < 130, "%d same, bell first %d of 200" % [same, first])

func placement() -> void:
	var rm := rooms()
	var with: Array[String] = []
	var plans: Array[String] = []
	for s in range(1, 1001): with.append(rm.DebugGenerateFloor(s))
	for s in range(1, 41): plans.append(rm.DebugPlanFor(s, 1 + s % 5, 0).split("\n", true, 1)[1])
	var none := 0; var at_start := 0; var wrong := 0; var many := 0
	for map: String in with:
		if map.count("6") > 1: many += 1
		if not map.contains("6"): none += 1; continue
		var i := map.find("6")
		var near: Array[int] = []
		for d: Vector2i in [Vector2i.UP, Vector2i.DOWN, Vector2i.LEFT, Vector2i.RIGHT]:
			var c := Vector2i(i % 9, i / 9) + d
			if c.x >= 0 and c.y >= 0 and c.x < 9 and c.y < 9 and map[c.y * 9 + c.x] != "0": near.append(c.y * 9 + c.x)
		if near.size() != 1 or map[near[0]] != "1": wrong += 1
		elif near[0] == 40: at_start += 1
	ok("one_guest_beside_a_fight", many == 0 and wrong == 0, "%d twice, %d wrong" % [many, wrong])
	ok("nearly_every_floor_has_one", none < 10 and at_start < 60, "%d without, %d at the start room" % [none, at_start])

	# A Trial has no guests: the same seeds without them
	gm.DebugStartTrial("ember_rite")
	await ticks(110)
	rm = rooms()
	var other := 0
	for s in range(1, 1001):
		if rm.DebugGenerateFloor(s) != with[s - 1].replace("6", "0"): other += 1
	ok("nothing_else_on_the_map_changes", other == 0, other)
	for s in range(1, 41):
		if rm.DebugPlanFor(s, 1 + s % 5, 0).split("\n", true, 1)[1] != plans[s - 1]: other += 1
	ok("nor_in_the_fights", other == 0, other)

func ring_once(with_bell: String) -> void:
	var cell := fights()[0]
	await enter(cell)
	var usual: int = champions()
	var before := kinds()
	await start(with_bell)

	var bell := await to_guest()
	ok("a_bell_waits", bell != null and rooms().RoomName == "guest bell", rooms().RoomName)
	if bell == null: return
	ok("its_card_has_the_numbers", bell.DebugOffer().contains("one more champion") and bell.DebugOffer().contains("two more champions"), bell.DebugOffer())
	hero.global_position = bell.global_position
	await ticks(20)
	hero.global_position = bell.global_position + Vector2(0, 90)
	await ticks(60)
	ok("not_in_passing", rings() == 0, rings())
	await choose(bell)
	ok("it_rang", rings() == 1, rooms().DebugGuest())
	await reload()
	ok("the_ring_is_saved", rings() == 1, rooms().DebugGuest())

	await enter(cell)
	ok("one_more_champion", champions() == usual + 1 and empty_handed() == 1, "%d, usually %d" % [champions(), usual])
	var first := kinds()
	var others := 0
	for i in first.size(): if first[i] != before[i]: others += 1
	ok("the_others_stay_what_they_are", others == 1 and first.size() == before.size(), "%s, usually %s" % [first, before])
	await reload()
	ok("the_same_foes_after_continue", kinds() == first, kinds())
	await kill_all()
	ok("then_an_omen", rooms().DebugGifts() != "" and not rooms().DebugGifts().contains("+"), rooms().DebugGifts())
	ok("it_is_paid", rings() == 0, rooms().DebugGuest())
	var gift: String = rooms().DebugGifts().get_slice("=", 1)
	ok("it_lies_there", gift in gifts(), gifts())
	await reload()
	ok("and_after_continue", gift in gifts() and gifts().count(gift) == 1, gifts())
	for n in get_nodes_in_group("pickups"):
		if "ItemId" in n and n.ItemId == gift: hero.global_position = n.global_position
	await ticks(40)
	ok("the_hero_takes_it", rooms().DebugGifts().ends_with("taken") and hero.DebugSnapshot()["omen"] == gift, "%s %s" % [rooms().DebugGifts(), hero.DebugSnapshot()["omen"]])
	await reload()
	ok("once", not gift in gifts(), gifts())
	bell = await to_guest()
	ok("the_bell_is_silent", not bell.DebugCan() and bell.DebugOffer().contains("silent"), bell.DebugOffer())
	await enter(fights()[1])
	ok("no_more_champions", empty_handed() == 0, empty_handed())

func ring_twice(with_bell: String) -> void:
	var cell := fights()[1]
	await enter(cell)
	var usual := champions()
	await start(with_bell)
	var bell := await to_guest()
	await choose(bell)
	await choose(bell)
	ok("rang_twice", rings() == 2 and not bell.DebugCan(), rooms().DebugGuest())
	await choose(bell)
	ok("not_three_times", rings() == 2, rings())
	await enter(cell)
	ok("two_more_champions", champions() == usual + 2 and empty_handed() == 2, "%d, usually %d" % [champions(), usual])
	await kill_all()
	var two: PackedStringArray = rooms().DebugGifts().get_slice("=", 1).split("+")
	ok("one_of_two_trinkets", two.size() == 2 and two[0] != two[1] and two[0] in gifts() and two[1] in gifts(), two)
	await ticks(20)
	for n in get_nodes_in_group("pickups"):
		if "ItemId" in n and n.ItemId == two[0]: hero.global_position = n.global_position
	await ticks(40)
	ok("the_other_is_gone", rooms().DebugGifts().ends_with("taken") and hero.DebugSnapshot()["trinket"] == two[0] and not two[1] in gifts(), hero.DebugSnapshot()["trinket"])

## Two rings and no trinket left in the run: an Omen, and the card says so.
func no_trinkets() -> void:
	for id: String in ["moth_eaten_glove", "cracked_bell", "wax_seal", "corroded_spur", "pilgrims_token", "gallows_reprieve"]: gm.DebugRemoveItem(id)
	var bell := await to_guest()
	ok("without_trinkets_two_rings_bring_an_omen", bell.DebugOffer().contains("two more champions, then an Omen"), bell.DebugOffer())
	await choose(bell)
	await choose(bell)
	await enter(fights()[0])
	await kill_all()
	ok("and_it_comes", rooms().DebugGifts() != "" and not rooms().DebugGifts().contains("+"), rooms().DebugGifts())

## A group of two, and both are champions already: the missing ones come as extra foes.
func few_foes_left() -> void:
	var bell := await to_guest()
	await choose(bell)
	await choose(bell)
	var cell := fights()[0]
	rooms().DebugPlanRoom(cell, rooms().DebugLayoutIds()[0], "first_steps", false, false)
	await enter(cell)
	ok("two_slimes_both_champions", foes().size() == 2 and champions() == 2, "%d foes" % foes().size())
	rooms().CurrentRoom.DebugCallChampions(1)
	await ticks(2)
	ok("a_third_comes_as_one", foes().size() == 3 and champions() == 3, "%d foes, %d champions" % [foes().size(), champions()])
	rooms().CurrentRoom.DebugCallChampions(12)   # some of these are champions by their own luck
	await ticks(2)
	ok("whoever_the_bell_calls_leaves_nothing", foes().size() == 15 and empty_handed() == 15, "%d of %d" % [empty_handed(), foes().size()])
	await kill_all()
	ok("the_room_opens", rooms().CurrentRoom.IsCleared)

func nothing_left() -> void:
	for cell in fights():
		await enter(cell)
		await kill_all()
	var bell := await to_guest()
	ok("no_fight_left_says_so", bell.DebugOffer().contains("No fight is left") and not bell.DebugCan(), bell.DebugOffer())
	await choose(bell)
	ok("and_takes_nothing", rings() == 0, rings())
	gm.NextFloor()
	await ticks(20)
	ok("a_new_floor_has_a_new_guest", rooms().DebugGuest().contains("|False|0|True"), rooms().DebugGuest())

func old_and_trial() -> void:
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
	ok("continued_from_version_3", gm.RunContentVersion == 3, gm.RunContentVersion)
	gm.NextFloor()
	await ticks(20)
	ok("an_older_run_meets_no_guest", rooms().DebugFindRoom(6) == Vector2i(-1, -1), rooms().DebugLayout())
