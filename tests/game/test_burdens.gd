extends SceneTree

# Burdens: locked until Hard is open, each rule for itself and for the heroes whose life is not in hearts, kept by Continue, forgotten with the
# account, never in a Daily Rite, a Trial or the showcase, never ranked, and a seed gives the same rooms, foes and relics with and without them.
# BURDEN_PART: rules, seed, menu.

const BLOWS := "heavy_blows"
const BLOOD := "thin_blood"
const ALTAR := "lean_altar"
const ALL := "heavy_blows,thin_blood,lean_altar"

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

func ticks(n: int) -> void: for i in n: await physics_frame
func rooms() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null
func room() -> Node: return rooms().CurrentRoom
func snap(key: String) -> Variant: return hero.DebugSnapshot()[key]

func ready_run() -> void:
	for i in 400:
		await physics_frame
		if i > 70 and not paused and rooms() != null and get_first_node_in_group("player") != null: break
	hero = get_first_node_in_group("player")

func start(burdens: String, hero_class := 0, mode := 0, seed_code := "11") -> void:
	paused = false
	gm.DebugChooseBurdens(burdens)
	gm.SelectedClass = hero_class
	gm.SelectedDifficulty = mode
	gm.DebugSetNextSeed(seed_code)
	gm.StartNewRun()
	await ready_run()

func foe(kind: String, at: Vector2) -> Node2D:
	var e: Node2D = load("res://scenes/enemies/%sEnemy.tscn" % kind).instantiate()
	e.SpawnSeed = 5
	e.IsSummon = true
	e.SpawnFloor = 1
	room().add_child(e)
	e.global_position = room().global_position + at
	e.DebugSetHealth(9000.0)
	return e

func boss() -> Node:
	for e in get_nodes_in_group("enemies"):
		if e.has_method("DebugEndIntro") and not e.is_queued_for_deletion(): return e
	return null

func beat_boss() -> void:
	rooms().EnterRoom(rooms().DebugFindRoom(2), "center")
	await ticks(5)
	boss().DebugHoldAttacks = true
	boss().DebugEndIntro()
	hero.global_position = room().global_position + Vector2(200, 600)
	await ticks(5)
	boss().DebugKill()
	await ticks(330)

func pedestals() -> Array[Node]:
	return room().get_children().filter(func(n: Node) -> bool: return n.get_script() != null and n.get_script().resource_path.ends_with("ItemPedestal.cs") and not n.is_queued_for_deletion())

func run() -> void:
	await ticks(20)
	if OS.get_environment("BURDEN_PART") == "seed": await seeds()
	elif OS.get_environment("BURDEN_PART") == "menu": await menu()
	else: await rules()
	finish()

func rules() -> void:
	# ── Who has them ──
	await start(ALL)
	ok("locked_before_the_first_win", gm.DebugRunBurdens() == "")
	gm.DebugUnlockAll()
	await start(ALL)
	ok("in_the_order_of_the_list", gm.DebugRunBurdens() == ALL, gm.DebugRunBurdens())
	gm.ReturnToMenu()
	await ticks(70)
	gm.DebugChooseBurdens("")
	gm.ContinueSavedRun()
	await ready_run()
	ok("continue_keeps_them", gm.DebugRunBurdens() == ALL and gm.DebugChosenBurdens() == ALL, [gm.DebugRunBurdens(), gm.DebugChosenBurdens()])
	hero.DebugInvincible = true
	gm.EndRun(true)
	await ticks(10)
	var screen: Node = current_scene.find_child("GameOverScreen", true, false)
	ok("not_ranked", screen.get_node("%DbStatusLabel").text.contains("not ranked"), screen.get_node("%DbStatusLabel").text)
	ok("in_the_chronicle", gm.DebugRunHistory()[-1].Burdens == ALL)
	ok("three_on_normal", gm.DebugCounter("burdens_wanderer") == 3 and gm.DebugCounter("burdens_hard_wanderer") == 0)
	await start(ALL, 0, 1)
	ok("heavy_blows_only_on_normal", gm.DebugRunBurdens() == "thin_blood,lean_altar", gm.DebugRunBurdens())
	gm.EndRun(true)
	await ticks(5)
	ok("two_on_hard", gm.DebugCounter("burdens_hard_wanderer") == 2)
	ok("the_choice_stays", gm.DebugChosenBurdens() == ALL)
	paused = false
	gm.StartTrial("bloodtide")
	await ready_run()
	ok("not_in_a_trial", gm.DebugRunBurdens() == "" and gm.DebugChosenBurdens() == ALL)
	gm.DebugStartDaily("2026-12-26")
	await ready_run()
	ok("not_in_a_daily_rite", gm.DebugRunBurdens() == "")
	gm.DebugSetDemoMode(true)
	gm.DebugChooseBurdens(ALL)
	gm.SelectedClass = 0
	gm.StartNewRun()
	await ready_run()
	ok("not_in_the_showcase", gm.DebugRunBurdens() == "")
	gm.DebugSetDemoMode(false)
	ok("forgotten_with_the_account", gm.DebugChosenBurdens() == "", gm.DebugChosenBurdens())
	gm.DebugUnlockAll()

	# ── Heavy Blows ──
	for with: bool in [false, true]:
		await start(BLOWS if with else "")
		hero.DebugInvincible = true
		hero.global_position = room().global_position + Vector2(700, 360)
		var spade := foe("Guard", Vector2(200, 150))
		var orb := foe("Turret", Vector2(400, 150))
		var touch := foe("Chaser", Vector2(200, 600))
		var tear := foe("Shooter", Vector2(400, 600))
		ok("blows_%s" % with, [spade.DebugBlow, orb.ShotDamage, touch.TouchDamage, tear.ShotDamage] == ([2, 2, 1, 1] if with else [1, 1, 1, 1]), [spade.DebugBlow, orb.ShotDamage, touch.TouchDamage, tear.ShotDamage])
		for f: Node in [spade, orb, touch, tear]: f.queue_free()
		await start(BLOWS if with else "", 6)
		hero.DebugSetCoins(20)
		hero.TakeDamage(2)
		ok("coins_%s" % with, snap("coins") == (14 if with else 17), snap("coins"))
		await start(BLOWS if with else "", 3)
		var wards: int = snap("wards")
		hero.TakeDamage(2)
		ok("one_ward_%s" % with, snap("wards") == wards - 1)

	# ── Thin Blood ──
	for c: Array in [["", 1, true, 3], ["", 0, false, 2], [BLOOD, 1, true, 4], [BLOOD, 0, false, 3], [BLOOD, 7, false, 3]]:
		await start(c[0], c[1])
		hero.DebugSetHealthPool(8)
		hero.TakeDamage(2)
		var before: int = hero.DebugHealth()
		var needed := 0
		var sixths: Array[int] = []
		while hero.DebugHealth() == before and needed < 9:
			hero.DebugStrikeBack(c[2])
			needed += 1
			sixths.append(hero.DebugRallyPoints)
		ok("strikes_%s_%d" % [c[0], c[1]], needed == c[3], needed)
		if c == [BLOOD, 1, true, 4]: ok("the_heart_fills_in_four_steps", sixths == [1, 3, 4, 0], sixths)
	await start(BLOOD, 1)
	hero.DebugSetHealthPool(8)
	for r: String in ["thorned_rosary", "vampiric_thorn", "last_vigil"]: hero.GrantRelic(r)
	await ticks(3)
	ok("bloodsworn_needs_three", "bloodsworn" in snap("synergies") and hero.DebugStrikesNeeded(true) == 3, [hero.DebugStrikesNeeded(true), snap("synergies")])
	var hearts := {}
	for with: bool in [false, true]:
		await start(BLOOD if with else "")
		hero.DebugSetHealthPool(8)
		hero.TakeDamage(3)
		hero.DebugInvincible = true
		hero.global_position = room().global_position + Vector2(100, 650)
		var got := 0
		for i in 40:
			var f: Node2D = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
			f.ChaseRange = 0.0
			f.SpawnSeed = i + 1
			room().add_child(f)
			f.global_position = room().global_position + Vector2(300 + 20 * i, 200)
			await ticks(1)
			if f.Champion != 0:   # a crimson one keeps its heart
				f.free()
				continue
			f.TakeDamage(99999.0, false)
		await ticks(3)
		for n in room().get_children():
			if n.get_script() != null and n.get_script().resource_path.ends_with("ConsumablePickup.cs") and not n.is_queued_for_deletion() and n.Type == 0: got += 1
		hearts[with] = got
	ok("no_hearts_from_ordinary_foes", hearts[false] > 0 and hearts[true] == 0, hearts)

	# ── Lean Altar ──
	for c: Array in [["", 0, 4, 1], [ALTAR, 0, 9, 0], [ALTAR, 6, -1, 0]]:
		await start(c[0], c[1])
		hero.DebugInvincible = true
		if c[2] > 0: ok("boss_pay_%s" % c[0], rooms().DebugBossPay() == c[2], rooms().DebugBossPay())
		else: ok("boss_pay_warden", rooms().DebugBossPay() == 7, rooms().DebugBossPay())
		await beat_boss()
		ok("a_boss_%s_%d" % [c[0], c[1]], pedestals().size() == c[3], pedestals().size())
		if c[0] == "": continue
		var at: Vector2i = rooms().DebugFindRoom(2)
		rooms().EnterRoom(rooms().DebugFindRoom(3), "center")
		await ticks(10)
		ok("treasure_rooms_keep_theirs_%d" % c[1], pedestals().size() == 2, pedestals().size())
		rooms().EnterRoom(at, "center")
		await ticks(20)
		ok("nor_on_coming_back_%d" % c[1], pedestals().is_empty())

	await start(ALTAR)
	hero.DebugInvincible = true
	rooms().EnterRoom(rooms().SecretRoomCell, "center")
	await ticks(20)
	ok("a_secret_room_keeps_its_bargain", pedestals().size() == 1 and "drops=1 taken=0" in rooms().DebugDropState(), [pedestals().size(), rooms().DebugDropState()])
	gm.ReturnToMenu()
	await ticks(70)
	gm.ContinueSavedRun()
	await ready_run()
	await ticks(20)
	ok("also_after_continue", pedestals().size() == 1, pedestals().size())

func part(name: String) -> Node: return current_scene.find_child(name, true, false)

func to_menu() -> void:
	paused = false
	gm.ReturnToMenu()
	for i in 400:
		await physics_frame
		if current_scene != null and part("BurdensButton") != null and i > 70: break

func open_window() -> Node:
	part("BurdensButton").pressed.emit()
	await ticks(2)
	return part("BurdensModal")

func menu() -> void:
	await to_menu()
	var window := await open_window()
	ok("locked_and_says_how", part("BurdensButton").text.contains("🔒") and window.find_child("Note", true, false).text.contains("Win a run") and window.find_child(BLOOD, true, false).disabled, window.find_child("Note", true, false).text)
	window.find_child("Close", true, false).pressed.emit()
	gm.DebugUnlockAll()
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	window = await open_window()
	for id: String in [BLOWS, ALTAR]: window.find_child(id, true, false).button_pressed = true
	window.find_child("Close", true, false).pressed.emit()
	window = await open_window()
	part("HardDiffBtn").grab_focus()   # where the arrow keys would lead
	await ticks(3)
	ok("the_keys_stay_in_the_window", window.is_ancestor_of(root.gui_get_focus_owner()), root.gui_get_focus_owner())
	window.find_child("Close", true, false).pressed.emit()
	await ticks(2)
	ok("and_leave_with_it", root.gui_get_focus_owner() == part("BurdensButton"), root.gui_get_focus_owner())
	ok("chosen", gm.DebugChosenBurdens() == "heavy_blows,lean_altar" and part("BurdensButton").text == "BURDENS · 2", part("BurdensButton").text)
	gm.SelectedDifficulty = 1
	window = await open_window()
	var blows: Node = window.find_child(BLOWS, true, false)
	ok("grey_on_hard", blows.disabled and not blows.button_pressed and not window.find_child(ALTAR, true, false).disabled)
	window.find_child("Close", true, false).pressed.emit()
	ok("one_counts_on_hard", part("BurdensButton").text == "BURDENS · 1" and gm.DebugChosenBurdens() == "heavy_blows,lean_altar", part("BurdensButton").text)
	gm.SelectedDifficulty = 0
	part("PlayButton").pressed.emit()
	await ready_run()
	ok("the_run_has_them", gm.DebugRunBurdens() == "heavy_blows,lean_altar", gm.DebugRunBurdens())
	ok("in_the_hud", part("RoomsLabel").text == "🔨🕯 Rooms: 0", part("RoomsLabel").text)
	hero.DebugInvincible = true
	gm.EndRun(true)
	await ticks(10)
	ok("on_the_end_page", part("RunPanel").find_child("Burdens", true, false).text == "🔨 Heavy Blows · 🕯 Lean Altar")
	part("HarderButton").pressed.emit()
	await ready_run()
	ok("again_on_hard_keeps_the_other", gm.DebugRunBurdens() == ALTAR, gm.DebugRunBurdens())
	await to_menu()
	ok("beside_the_marks", part("BurdensButton").text == "BURDENS · 1" and str(current_scene.get_node("%MarksLabel").text if current_scene.has_node("%MarksLabel") else find_marks()).contains("BURDENS"))
	gm.StartNewRun()
	await ready_run()
	gm.DebugChooseBurdens("")
	gm.SelectedDifficulty = 0
	gm.StartNewRun()
	await ready_run()
	ok("no_icons_without", part("RoomsLabel").text == "Rooms: 0", part("RoomsLabel").text)

func find_marks() -> String:
	for n in current_scene.find_children("*", "RichTextLabel", true, false):
		if n.text.contains("MARKS"): return n.text
	return ""

## Everything a seed decides on floors 1 to 3, with the bosses beaten and the secret rooms seen.
func dungeon(burdens: String) -> Array[String]:
	await start(burdens, 0, 0, "4242")
	hero.DebugInvincible = true
	var all: Array[String] = []
	for floor in [1, 2, 3]:
		all.append("floor %d" % floor)
		all.append(rooms().DebugLayout())
		all.append(rooms().DebugPlan())
		all.append(rooms().DebugRoomItems())
		rooms().EnterRoom(rooms().SecretRoomCell, "center")
		await ticks(5)
		await beat_boss()
		all.append(rooms().DebugRoomItems())
		all.append(rooms().DebugDropState())
		if floor < 3:
			gm.NextFloor()
			await ticks(60)
	return all

func seeds() -> void:
	gm.DebugUnlockAll()
	var plain := await dungeon("")
	var same := await dungeon(ALL)
	var different: Array[int] = []
	for i in plain.size():
		if plain[i] != same[i]: different.append(i)
	ok("the_seed_decides_the_same", different.is_empty() and plain.size() == same.size(), different.map(func(i: int) -> String: return "%d: %s | %s" % [i, plain[i].left(300), same[i].left(300)]))
	ok("there_was_something_to_compare", plain[3].length() > 20 and plain[4].length() > plain[3].length(), plain[4])
