extends SceneTree

# The Swap Altar on floor 3: two of the hero's relics, each for another as rare with nothing in common. Fixed at the first visit, also after
# Continue; three coins show what is behind. A relic that is given leaves nothing behind: every one is taken off once and compared.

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

func to_guest() -> void:
	await enter(rooms().DebugFindRoom(6))
	await ticks(30)

## The stand at this side: -1 left, 0 middle, 1 right. The eye is below the middle.
func stand(side: int, below: bool = false) -> Node2D:
	for n in get_nodes_in_group("event_stands"):
		if not n.is_queued_for_deletion() and rooms().CurrentRoom.is_ancestor_of(n) and signi(roundi(n.position.x) - 640) == side and (n.position.y > 400) == below: return n
	return null

func eye() -> Node2D: return stand(0, true)
func swaps() -> Array: return Array(rooms().DebugGuest().get_slice("|", 7).split(",", false))
func used() -> bool: return rooms().DebugGuest().get_slice("|", 2) == "True"

func to_altar(relics: Array, who: int = 0) -> void:
	await start("11", who)
	for id: String in relics: hero.GrantRelic(id)
	gm.NextFloor()
	await ticks(20)
	gm.NextFloor()
	await ticks(20)
	hero.DebugInvincible = true
	await to_guest()

func relic_ids() -> Array:
	var out := []
	for r in hero.DebugSnapshot()["relics"]: out.append(r)
	return out

func choose(s: Node2D) -> void:
	hero.global_position = s.global_position + Vector2(0, 90)
	await ticks(10)
	hero.global_position = s.global_position
	await ticks(75)
	hero.global_position = s.global_position + Vector2(0, 90)
	await ticks(10)

func coins() -> int: return hero.DebugSnapshot()["coins"]

func run() -> void:
	await ticks(20)
	await start("11")
	deal()
	answers()
	await every_relic_comes_off()
	await offers()
	await swap()
	await nothing_fits()
	await fixed_hearts()
	await any_order()
	finish()

## Each guest once in three floors, and the altar on floor 3.
func deal() -> void:
	var wrong := 0; var third := 0; var deep := {}
	for s in range(1, 101):
		for three in 3:
			var kinds := {}
			for f in 3: kinds[rooms().DebugGuestKind(str(s), three * 3 + f + 1)] = true
			if kinds.size() != 3: wrong += 1
		if rooms().DebugGuestKind(str(s), 3) == "altar": third += 1
		for f in [4, 5, 6]:
			if rooms().DebugGuestKind(str(s), f) == "altar": deep[f] = deep.get(f, 0) + 1
	ok("every_guest_once_in_three_floors", wrong == 0 and third == 100, "%d wrong, %d altars on floor 3" % [wrong, third])
	ok("deeper_the_altar_is_anywhere", deep.size() == 3 and deep.values().min() > 15, deep)

func answers() -> void:
	var facts := {}
	for r: String in rooms().DebugRelics(): facts[r.get_slice("|", 0)] = [int(r.get_slice("|", 1)), int(r.get_slice("|", 2))]
	var bad: Array[String] = []; var asked := 0; var none: Array[String] = []
	for id: String in facts:
		for fixed in [false, true]:
			var may: PackedStringArray = rooms().DebugAnswers(id, fixed)
			if may.size() > 0: asked += 1
			var never: bool = facts[id][1] & 128 > 0 or id in ["bone_cage", "gravediggers_spade", "wardens_keyring", "candle_ward"] or (id == "soul_vessel" and not fixed)
			if never and may.size() > 0: bad.append("asks for " + id)
			if not never and may.is_empty(): none.append(id)
			for other in may:
				if facts[other][0] != facts[id][0] or facts[other][1] & facts[id][1] > 0 or facts[other][1] & 128 > 0 or (fixed and other == "soul_vessel"): bad.append("%s for %s" % [other, id])
	ok("as_rare_and_nothing_in_common", bad.is_empty() and asked > 60, "%d asked, %s" % [asked, bad])
	ok("each_has_an_answer", none.is_empty(), none)

func every_relic_comes_off() -> void:
	await start("11")
	hero.DebugInvincible = true
	for id in ["veil_tear", "last_vigil"]: hero.GrantRelic(id)
	await ticks(3)
	var plain: String = hero.DebugWorn()
	var hp: int = hero.DebugSnapshot()["max_hp"]
	var bad: Array[String] = []; var off := 0; var seen_on := 0
	for r: String in rooms().DebugRelics():
		var id := r.get_slice("|", 0)
		if rooms().DebugAnswers(id, true).is_empty() or id in ["veil_tear", "last_vigil"]: continue
		hero.GrantRelic(id)
		await ticks(2)
		if hero.DebugWorn() != plain: seen_on += 1
		hero.DebugLoseRelic(id)
		await ticks(3)
		off += 1
		if hero.DebugWorn() != plain: bad.append("%s: %s" % [id, hero.DebugWorn()])
		if hero.DebugSnapshot()["hp"] > hp: bad.append(id + " left health")
		if current_scene.find_children("*", "CanvasLayer", true, false).any(func(l: Node) -> bool: return l.has_method("DebugShowsRelic") and l.DebugShowsRelic(id)): bad.append(id + " still in the tray")
	ok("every_relic_leaves_nothing_behind", off >= 40 and seen_on == off and bad.is_empty(), "%d taken off, %s" % [off, bad])
	# A pair that was completed stays
	hero.GrantRelic("viper_fang"); hero.GrantRelic("solar_core")
	await ticks(3)
	hero.DebugLoseRelic("viper_fang")
	ok("a_completed_pair_stays", hero.HasSynergy("caustic_flame") and "solar_core" in relic_ids() and not "viper_fang" in relic_ids(), hero.DebugWorn())

func offers() -> void:
	await to_altar(["veil_tear", "frost_needle", "death_scythe", "bone_cage"])
	var two := swaps()
	ok("two_offers", two.size() == 2 and stand(-1) != null and stand(1) != null and eye() != null, two)
	var gone: PackedStringArray = gm.DebugPoolRemoved().split(",")
	ok("the_answers_leave_the_pool", two.all(func(t: String) -> bool: return t.get_slice(">", 1) in gone), two)
	await enter(fights()[0])
	await kill_all()
	await to_guest()
	ok("the_same_when_coming_back", swaps() == two, swaps())
	await reload()
	hero.DebugInvincible = true
	ok("the_same_after_continue", swaps() == two and stand(-1) != null, swaps())
	hero.GrantRelic("quickening_shard")
	await enter(fights()[1])
	await kill_all()
	await to_guest()
	ok("new_relics_change_nothing", swaps() == two, swaps())
	await to_altar(["veil_tear", "frost_needle", "death_scythe", "bone_cage"])
	ok("the_same_for_the_same_seed", swaps() == two, swaps())

func swap() -> void:
	hero.DebugSetCoins(2)
	var s := stand(-1)
	var get_id: String = swaps()[0].get_slice(">", 1)
	var give_id: String = swaps()[0].get_slice(">", 0)
	var hidden: String = s.DebugOffer()
	ok("no_coins_no_look", not eye().DebugCan(), eye().DebugOffer())
	hero.DebugSetCoins(4)
	await choose(eye())
	ok("three_coins_show_both", coins() == 1 and s.DebugOffer() != hidden and not eye().DebugCan(), "%d %s" % [coins(), s.DebugOffer()])
	await choose(s)
	ok("swapped", get_id in relic_ids() and not give_id in relic_ids() and relic_ids().size() == 4 and used(), relic_ids())
	await choose(stand(1))
	ok("only_once", relic_ids().size() == 4 and "bone_cage" in relic_ids() and not stand(1).DebugCan() and not eye().DebugCan(), relic_ids())
	var worn: String = hero.DebugWorn()
	await reload()
	ok("the_same_hero_after_continue", hero.DebugWorn() == worn, "%s, was %s" % [hero.DebugWorn(), worn])
	ok("still_swapped", used() and not stand(1).DebugCan(), rooms().DebugGuest())

func nothing_fits() -> void:
	await to_altar(["bone_cage", "hollowed_heart"])
	ok("it_wants_nothing", swaps().is_empty() and stand(0).DebugOffer().contains("wants nothing") and not stand(0).DebugCan(), stand(0).DebugOffer())
	await choose(stand(0))
	hero.GrantRelic("frost_needle")
	await enter(fights()[0])
	await kill_all()
	await to_guest()
	ok("it_looks_again", swaps().size() == 1 and swaps()[0].begins_with("frost_needle>") and stand(0) != null, swaps())
	await choose(stand(0))
	ok("one_is_enough", used() and not "frost_needle" in relic_ids(), relic_ids())

func fixed_hearts() -> void:
	for who in [3, 6]:
		await to_altar(["soul_vessel"], who)
		ok("hero_%d_may_give_the_soul_vessel" % who, swaps().size() == 1, swaps())
		var hp: int = hero.DebugSnapshot()["max_hp"]
		await choose(stand(0))
		ok("hero_%d_lives" % who, used() and hero.DebugSnapshot()["max_hp"] == hp and hero.DebugSnapshot()["hp"] > 0 and gm.IsRunActive, hero.DebugSnapshot()["hp"])
	await to_altar(["soul_vessel"], 0)
	ok("others_are_not_asked", swaps().is_empty(), swaps())

func beat_boss() -> String:
	rooms().EnterRoom(rooms().DebugFindRoom(2), "center")
	await ticks(5)
	var boss: Node = rooms().CurrentRoom.find_children("*", "CharacterBody2D", true, false).filter(func(n: Node) -> bool: return n.has_method("DebugEndIntro"))[0]
	boss.DebugHoldAttacks = true
	boss.DebugEndIntro()
	hero.global_position = Vector2(200, 200)
	await ticks(5)
	boss.DebugKill()
	await ticks(330)
	var at: Vector2i = rooms().CurrentRoomPos
	return rooms().RoomItemAt(at.x, at.y)

## Altar first or boss first: the same swaps and the same relic from the boss, also after Continue.
func any_order() -> void:
	var bad: Array[String] = []
	for relics: Array in [["frost_needle", "death_scythe"], ["veil_tear", "twin_prism"], ["ghost_needle", "spectral_blade"]]:
		await to_altar(relics)
		var dealt := swaps()
		var waits: String = rooms().DebugBossRelic()
		await reload()
		var left: String = await beat_boss()
		if waits == "" or left != waits or dealt.any(func(s: String) -> bool: return s.ends_with(">" + left)): bad.append("%s: %s waits, %s left" % [dealt, waits, left])
		await start("11")
		while gm.CurrentFloor < 3:
			gm.NextFloor()
			await ticks(10)
		for r: String in relics: hero.GrantRelic(r)
		var first: String = await beat_boss()
		await to_guest()
		if first != left or swaps() != dealt: bad.append("boss first: %s %s, altar first: %s %s" % [first, swaps(), left, dealt])
	ok("the_walking_order_changes_nothing", bad.is_empty(), bad)
