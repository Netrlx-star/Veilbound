extends SceneTree

# The three showcase stations: they start as planned, can be started again at any moment, can't be lost and lead back to the menu.
# STATION_PART: start, fall, or menu (the game started with "-- --showcase").

var gm: Node
var sm: Node
var show: Node
var results := []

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
	sm = root.get_node("SettingsManager")
	run()

func ticks(n: int) -> void:
	for i in n: await physics_frame
func hero() -> Node:
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null
func boss() -> Node:
	for n in get_nodes_in_group("enemies"):
		if n.has_method("DebugForceAttack") and not n.is_queued_for_deletion(): return n
	return null
func rooms() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null
func key(code: Key) -> void:
	for down in [true, false]:
		var e := InputEventKey.new()
		e.keycode = code
		e.physical_keycode = code
		e.pressed = down
		root.push_input(e)
func hud() -> Node: return current_scene.find_child("HUD", true, false)
func button(name: String) -> Button:
	var pause: Node = current_scene.find_child("PauseMenu", true, false)
	return (pause if pause != null else current_scene).find_child(name, true, false)
func in_menu() -> bool: return current_scene != null and current_scene.name == "MainMenu"
func portal() -> Node2D:
	for n in current_scene.find_children("*", "Area2D", true, false):
		if n.get("ToStations") == true: return n
	return null

func start(n: int) -> void:
	show.Start(n)
	await ticks(110)

# The run is whole: the station's hero on the station's floor in a room of the new scene
func whole(n: int) -> String:
	if in_menu() or rooms() == null or hero() == null: return "no run"
	var want: Array = [["wanderer", 1], ["bladesmith", 1], ["wanderer", 3]][n - 1]
	var is_now := [hero().DebugSnapshot().hero, gm.CurrentFloor]
	if is_now != want: return str(is_now)
	if paused: return "paused"
	return "" if gm.IsRunActive and gm.DebugRunSeed() == "11" and show.DebugStation() == n else "not running"

func run() -> void:
	await ticks(20)
	show = gm.get_node("Showcase")
	gm.ReturnToMenu()
	await ticks(70)
	match OS.get_environment("STATION_PART"):
		"menu": await part_menu()
		"fall": await part_fall()
		_: await part_start()
	finish()

func part_start() -> void:
	show.Start(1)
	ok("only_on_the_demo_profile", not gm.IsRunActive)
	ok("no_stations_for_strangers", not current_scene.find_child("Stations", true, false).visible)
	gm.DebugSetDemoMode(true)
	await ticks(5)
	ok("buttons_on_the_demo_profile", current_scene.find_child("Stations", true, false).visible)
	gm.SelectedClass = 3
	gm.SelectedDifficulty = 1
	sm.SetBusVolume("Music", 0.6)
	sm.ApplyKeybind("place_bomb", KEY_F5, true)

	# Station 1
	ok("sealed", gm.DebugToggleSeal("hollow_comet"))
	button("Station1Button").pressed.emit()
	await ticks(110)
	ok("seals_dont_count", gm.DebugItemAvailableThisRun("hollow_comet"))
	sm.ApplyKeybind("toggle_map", KEY_F5, true)
	sm.ApplyKeybind("move_up", KEY_UP, true)
	ok("arrows_only_walk", not sm.AimKeysFree)
	key(KEY_F5)
	await ticks(110)
	ok("f5_stays_the_showcases", whole(1) == "" and sm.AimKeysFree and sm.GetActionKeyName("toggle_map") == "M", [whole(1), sm.AimKeysFree, sm.GetActionKeyName("toggle_map")])
	ok("first_floor", whole(1) == "" and gm.SelectedDifficulty == 0, whole(1))
	var items: String = rooms().DebugRoomItemsTyped()
	ok("items_as_planned", items.contains("1:splinterglass") and items.contains("3:death_scythe") and items.contains("4:hollow_comet") and items.contains("5:gargoyle_pup"), items)
	ok("floor_can_be_shown", rooms().DebugFightsBeforeBoss() >= 2, rooms().DebugFightsBeforeBoss())
	var stands := 0
	for n in current_scene.find_children("*", "Node2D", true, false):
		if n.get("ItemId") == "splinterglass": stands += 1
	ok("splinterglass_stands_in_the_start_room", stands == 1, stands)
	hero().GrantRelic("Splinterglass")
	hero().GrantRelic("Death Scythe")
	ok("first_synergy", hero().DebugSnapshot().synergies.size() == 1, hero().DebugSnapshot().synergies)

	# What a visitor changes is undone; F5 belongs to the showcase even when an action uses it
	sm.SetBusVolume("Music", 0.0)
	sm.SetHintsLeft("move", 0)
	var bombs: int = hero().DebugSnapshot().bombs
	key(KEY_F5)
	await ticks(110)
	ok("started_again", whole(1) == "" and hero().DebugSnapshot().relics.is_empty() and hero().DebugSnapshot().bombs == bombs, whole(1))
	ok("settings_are_the_presenters", absf(sm.GetBusVolume("Music") - 0.6) < 0.01 and sm.HintsLeft("move") == 3)

	# Ten times, and never more nodes than before
	var nodes := get_node_count()
	var runs: int = gm.RunNumber
	var bad := ""
	for i in 10:
		key(KEY_F5)
		await ticks(60)
		bad += whole(1)
	ok("ten_restarts", bad == "" and gm.RunNumber == runs + 10, "%s %d" % [bad, gm.RunNumber - runs])
	ok("nothing_piles_up", get_node_count() < nodes + 60, "%d -> %d" % [nodes, get_node_count()])

	# Twice, with every pause in between from none to longer than a fade
	runs = gm.RunNumber
	bad = ""
	var presses := 0
	for gap in range(0, 48, 3):
		key(KEY_F5)
		await ticks(gap)
		key(KEY_F5)
		presses += 1
		await ticks(110)
		if whole(1) != "": bad += "%d: %s " % [gap, whole(1)]
	ok("twice_in_every_part_of_a_fade", bad == "" and gm.RunNumber == runs + presses * 2, "%s %d of %d" % [bad, gm.RunNumber - runs, presses * 2])

	# From the pause menu, the map and the settings
	hud().TogglePauseMenu()
	await ticks(30)
	ok("pause_names_the_ways_out", button("RestartButton").text.begins_with("START AGAIN") and button("MenuButton").text == "BACK TO THE STATIONS")
	button("SettingsButton").pressed.emit()
	await ticks(5)
	key(KEY_F5)
	await ticks(110)
	ok("again_from_the_settings", whole(1) == "", whole(1))
	hud().TogglePauseMenu()
	await ticks(30)
	button("RestartButton").pressed.emit()
	await ticks(110)
	ok("again_from_the_pause", whole(1) == "" and root.find_children("AskFirst*", "", true, false).is_empty(), whole(1))
	hud().ToggleTacticalMap()
	await ticks(10)
	key(KEY_F5)
	await ticks(110)
	ok("again_from_the_map", whole(1) == "", whole(1))
	gm.RestartRun()
	await ticks(110)
	ok("every_restart_repeats_the_station", whole(1) == "", whole(1))
	hud().TogglePauseMenu()
	await ticks(30)
	button("MenuButton").pressed.emit()
	await ticks(70)
	ok("back_in_the_menu", in_menu() and not paused and show.DebugStation() == 0)
	ok("menu_keeps_the_presenters_choice", gm.SelectedClass == 3 and gm.SelectedDifficulty == 1 and sm.GetActionKeycode("place_bomb") == KEY_F5)

	# Stations 2 and 3: in front of the boss's door
	for n in [2, 3]:
		await start(n)
		ok("station_%d" % n, whole(n) == "", whole(n))
		var here: Vector2i = rooms().CurrentRoomPos
		var goal: Vector2i = rooms().DebugFindRoom(2)
		ok("station_%d_beside_the_boss" % n, (here - goal).length_squared() == 1 and boss() == null, "%s %s" % [here, goal])
		var way := Vector2(goal - here)
		ok("station_%d_faces_the_door" % n, (hero().global_position - Vector2(640, 360)).dot(way) > 100.0, hero().global_position)
		var action: String = {Vector2.UP: "move_up", Vector2.DOWN: "move_down", Vector2.LEFT: "move_left", Vector2.RIGHT: "move_right"}[way]
		Input.action_press(action)
		for i in 180:
			await ticks(1)
			if boss() != null: break
		Input.action_release(action)
		ok("station_%d_walk_in_and_fight" % n, boss() != null and rooms().CurrentRoomPos == goal, rooms().CurrentRoomPos)
	var six: Array = hero().DebugSnapshot().relics
	ok("station_3_relics", six.size() == 6 and hero().DebugSnapshot().synergies.size() == 2, "%s %s" % [six, hero().DebugSnapshot().synergies])

	# A normal demo run is no station
	gm.ReturnToMenu()
	await ticks(70)
	gm.StartNewRun()
	await ticks(110)
	key(KEY_F5)
	await ticks(5)
	ok("a_demo_run_is_no_station", show.DebugStation() == 0 and rooms().DebugRoomItemsTyped().contains("3:splinterglass"))

func into_boss_room() -> void:
	rooms().EnterRoom(rooms().DebugFindRoom(2), "center")
	await ticks(5)

# A killing blow as soon as the hero can be hurt
func fall() -> bool:
	var before: int = show.Falls
	for i in 200:
		hero().DebugSetHealth(1)
		hero().TakeDamage(5)
		if show.Falls > before: return hero().DebugSnapshot().hp == hero().DebugSnapshot().max_hp
		await ticks(1)
	return false

func part_fall() -> void:
	gm.DebugSetDemoMode(true)
	await start(2)
	await into_boss_room()
	hero().global_position = Vector2(200, 560)
	boss().process_mode = Node.PROCESS_MODE_DISABLED
	await ticks(130)
	show.Falls = 0
	var bad := ""
	for i in 20:
		hero().TakeDamage(99)
		var s: Dictionary = hero().DebugSnapshot()
		if s.hp != s.max_hp or show.Falls != i + 1 or not show.DebugSign().contains("Falls: %d" % (i + 1)): bad += "%d " % i
		if show.DebugSign().contains("F5") != (i >= 4): bad += "help%d " % i
		hero().TakeDamage(1)
		if hero().DebugSnapshot().hp != s.max_hp: bad += "unsafe%d " % i
		await ticks(125)
	ok("twenty_falls", bad == "" and gm.IsRunActive and not paused, bad)

	# In the leap, and while a hit-stop holds the time
	boss().process_mode = Node.PROCESS_MODE_INHERIT
	boss().DebugForceAttack("leap")
	await ticks(50)
	ok("falls_in_a_leap", await fall() and boss() != null, boss().DebugRunner())
	await ticks(130)
	Engine.time_scale = 0.05
	ok("falls_in_a_hit_stop", await fall())
	Engine.time_scale = 1.0
	await ticks(130)

	# In the frame of the boss's death: the staged kill goes on and one exit opens
	boss().DebugKill()
	hero().TakeDamage(99)
	for i in 900:
		await ticks(1)
		if portal() != null: break
	ok("one_exit_after_the_boss", portal() != null and gm.IsRunActive)
	if portal() == null: return
	var others := 0
	for n in current_scene.find_children("*", "Area2D", true, false):
		if n.get_script() != null and str(n.get_script().resource_path).contains("Trapdoor"): others += 1
	ok("no_trapdoor", others == 0, others)
	hero().global_position = portal().global_position + Vector2(90, 0)
	await ticks(60)
	hero().global_position = portal().global_position
	for i in 200:
		await ticks(1)
		if in_menu(): break
	await ticks(40)
	ok("the_exit_leads_to_the_menu", in_menu() and not paused and show.DebugStation() == 0 and gm.DebugEventCount("RunEnded") == 0, gm.DebugEventCount("RunEnded"))

	# F5 during the staged kill
	await start(3)
	await into_boss_room()
	boss().DebugKill()
	await ticks(30)
	key(KEY_F5)
	await ticks(110)
	ok("again_during_the_kill", whole(3) == "" and Engine.time_scale == 1.0, whole(3))

	# Nobody plays: back by itself, also from the pause; a held key counts as playing. Real time, not game time
	show.DebugSetIdleLimit(0.3)
	Input.action_press("move_left")
	var until := Time.get_ticks_msec() + 700
	while Time.get_ticks_msec() < until: await process_frame
	ok("a_held_key_is_playing", not in_menu())
	Input.action_release("move_left")
	hud().TogglePauseMenu()
	until = Time.get_ticks_msec() + 5000
	while Time.get_ticks_msec() < until and not in_menu(): await process_frame
	await ticks(60)
	ok("back_when_nobody_plays", in_menu() and not paused)
	show.DebugSetIdleLimit(90.0)

	# The window loses the focus
	await start(1)
	show.notification(Node.NOTIFICATION_APPLICATION_FOCUS_OUT)
	await ticks(5)
	ok("pauses_without_the_focus", paused)

func part_menu() -> void:
	ok("asked_for", show.DebugRequested() and gm.DemoMode)
	var texts := []
	for b in current_scene.find_children("*", "Button", true, false):
		if b.is_visible_in_tree(): texts.append(b.name)
	ok("only_stations_settings_exit", texts.size() == 5 and texts.has("Station1Button") and texts.has("SettingsButton") and texts.has("ExitButton"), texts)
	var focus := root.gui_get_focus_owner()
	ok("first_station_has_the_focus", focus != null and focus.name == "Station1Button", focus)
	var e := InputEventKey.new()
	e.keycode = KEY_D; e.ctrl_pressed = true; e.shift_pressed = true; e.pressed = true
	root.push_input(e)
	await ticks(3)
	ok("no_way_out_of_the_showcase", gm.DemoMode)
	button("ExitButton").pressed.emit()
	await ticks(3)
	var asked := root.find_children("AskFirst*", "", true, false)
	ok("exit_asks_first", asked.size() == 1)
	if asked.size() == 1: asked[0].find_child("Keep", true, false).pressed.emit()
	await start(2)
	ok("station_starts", whole(2) == "", whole(2))
	show.Leave()
	await ticks(70)
	ok("back_to_the_same_menu", in_menu() and gm.DemoMode and button("Station3Button").is_visible_in_tree())
	ok("asks_no_server", root.get_node("DatabaseManager").SyncMode == 3, root.get_node("DatabaseManager").get("SyncMode"))
