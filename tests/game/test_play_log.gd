extends SceneTree

# The Play Log: nothing while it is off, one readable file per run while it is on, every line the design names, no names in it.
# LOG_PART=showcase: started with --showcase it stays off even when the setting says on.

const DIR := "user://playlog"
var gm: Node
var sm: Node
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
func hero() -> Node: return get_first_node_in_group("player")
func rooms() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null
func boss() -> Node:
	for n in get_nodes_in_group("enemies"):
		if n.has_method("DebugForceAttack") and not n.is_queued_for_deletion(): return n
	return null
func files() -> PackedStringArray:
	OS.delay_msec(60)   # the writer is another thread
	return DirAccess.get_files_at(DIR) if DirAccess.dir_exists_absolute(DIR) else PackedStringArray()
func text(part: String) -> String:
	for f in files():
		if f.contains(part): return FileAccess.get_file_as_string(DIR + "/" + f)
	return ""
func has(log_text: String, columns: Array) -> bool:
	for line in log_text.split("\r\n"):
		var c := line.split("\t")
		var all := true
		for i in columns.size(): all = all and c.size() > i + 1 and (columns[i] == "" or c[i + 1].contains(columns[i]))
		if all: return true
	return false
func strike(n := 1) -> void:
	hero().TakeDamage(n)
	await ticks(80)   # until the hero can be hurt again

func run() -> void:
	await ticks(20)
	gm.ReturnToMenu()
	await ticks(70)
	if OS.get_environment("LOG_PART") == "showcase":
		sm.SetPlayLog(true, "B")
		gm.get_node("Showcase").Start(1)
		await ticks(130)
		ok("off_with_showcase", files().is_empty(), files())
		ok("no_sign", current_scene.find_child("PlayLogSign", true, false).text == "")
		finish()
		return

	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ticks(130)
	hero().TakeDamage(1)
	gm.ReturnToMenu()
	await ticks(70)
	ok("off_means_no_file", files().is_empty() and not DirAccess.dir_exists_absolute(DIR), files())
	ok("no_sign_while_off", current_scene.find_child("PlayLogSign", true, false).text == "")

	current_scene.find_child("PlayLogOption", true, false).item_selected.emit(1)
	var letter: LineEdit = current_scene.find_child("PlayLogLetter", true, false)
	current_scene.find_child("PlayLogOption", true, false).selected = 1
	letter.text = "."
	letter.text_changed.emit(".")
	ok("only_letters", sm.PlayLogOn and sm.PlayLogLetter == "A", sm.PlayLogLetter)
	letter.text = "b"
	letter.text_changed.emit("b")
	await ticks(3)
	ok("sign_in_the_menu", current_scene.find_child("PlayLogSign", true, false).text == "Play Log on, player B")
	var kept := ConfigFile.new()
	kept.load("user://settings.cfg")
	ok("setting_is_kept", kept.get_value("PlayLog", "On", false) and kept.get_value("PlayLog", "Letter", "") == "B")

	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ticks(130)
	var h := hero()
	h.DebugSetHealthPool(8)
	h.DebugAttack(Vector2.RIGHT)
	h.DebugAttack(Vector2.RIGHT)
	Input.action_press("move_left")
	Input.action_press("dash")
	await ticks(4)
	Input.action_release("dash")
	Input.action_release("move_left")
	await ticks(60)
	h.AddKeys(1)
	h.UseKey()
	h.AddBombs(1)
	Input.action_press("place_bomb")
	await ticks(2)
	Input.action_release("place_bomb")
	h.global_position = Vector2(200, 200)
	await ticks(100)
	h.DebugSetHealthPool(8)
	await strike()
	h.UseHeart(1)
	await strike()
	h.WinBack()

	var plan: String = rooms().DebugPlan().split("\n")[0]
	var cell := plan.get_slice(" ", 0).split(",")
	rooms().EnterRoom(Vector2i(int(cell[0]), int(cell[1])), "center")
	h.DebugInvincible = true
	await ticks(90)
	for e in get_nodes_in_group("enemies"): e.TakeDamage(9999.0, false)
	await ticks(90)
	for e in get_nodes_in_group("enemies"): e.TakeDamage(9999.0, false)
	await ticks(30)
	rooms().EnterRoom(rooms().DebugFindRoom(3), "bottom")
	h.global_position = Vector2(560, 400)
	await ticks(80)
	rooms().EnterRoom(rooms().DebugFindRoom(4), "bottom")
	await ticks(20)
	h.DebugSetCoins(99)
	for n in get_nodes_in_group("pickups"):
		if n.has_method("TryCollect") and rooms().is_ancestor_of(n) and n.Price > 0 and not n.is_queued_for_deletion():
			n.TryCollect(h)
			break
	await ticks(5)
	rooms().EnterRoom(rooms().DebugFindRoom(2), "center")
	await ticks(10)
	h.global_position = Vector2(200, 600)
	boss().DebugEndIntro()
	boss().DebugForceAttack("knuckle_sweep")
	await ticks(20)
	boss().OnMeleeHit(Vector2.RIGHT)
	await ticks(150)
	boss().TakeDamage(99999.0, false)
	await ticks(150)
	boss().DebugKill()
	await ticks(400)
	sm.SetLowGraphics(true)
	await ticks(70)
	h.DebugInvincible = false
	h.DebugSetHealthPool(1)
	h.TakeDamage(5)
	await ticks(60)

	var said := text("_B_")
	print(said)
	ok("one_file", files().size() == 1, files())
	ok("start", has(said, ["start", "B", "Wanderer", "Normal", "run", "seed 11", "version %d" % gm.DebugContentVersion(), "window"]))
	ok("first_attack_once", has(said, ["attack", "first"]) and said.count("\tattack\t") == 1)
	ok("first_dash", has(said, ["dash", "first"]))
	ok("key_and_bomb", has(said, ["key", "used"]) and has(said, ["bomb", "used"]))
	ok("healed", has(said, ["healed", "a heart", "1, 8 of 8 left"]) and has(said, ["healed", "striking back"]))
	ok("health_after_a_fight", said.contains(" left\r\n") and RegEx.create_from_string("\tcleared\t.*\t\\d+ of \\d+ left").search(said) != null)
	ok("aim", has(said, ["aimed", "mouse 0", "keys 2"]))
	ok("hit", has(said, ["hit", "the dark", "paid by health, 7 of 8 left"]))
	ok("room", has(said, ["room", plan.get_slice(" ", 1).trim_suffix("|").trim_suffix("-").trim_suffix("|"), plan.get_slice(" ", 2), "foes"]), plan)
	ok("cleared_with_frames", has(said, ["cleared", " s", "slowest 1%"]))
	ok("left", has(said, ["left", "", "seen for 1 s"]))
	ok("bought", has(said, ["bought", "", "coins"]))
	var who: String = "the Quenched Goliath" if gm.DebugBossForm(1) != "" else "the Veil Goliath"
	ok("boss", has(said, ["boss", who]) and has(said, ["parry", "first", who + "'s sweep"]) and has(said, ["phase", "2 of "]) and has(said, ["beaten", who, "after "]))
	ok("boss_room_measured", said.count("\tcleared\t") == 2, said.count("\tcleared\t"))
	ok("changed", has(said, ["changed", "Low Graphics on"]))
	ok("boss_after_its_room", said.find("\tboss\t" + who) > said.find("\troom\tboss") and said.contains("\troom\tboss"))
	ok("end", has(said, ["end", "died", "the dark"]))
	var names := true
	for v: String in ["USERNAME", "COMPUTERNAME"]:
		var n := OS.get_environment(v)
		names = names and (n.length() < 3 or not said.to_lower().contains(n.to_lower()))
	ok("no_names", names)

	# Restart, quit to the menu, continue
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ticks(130)
	ok("second_run", has(text("_run2"), ["again", "run 2", "after the last one"]), text("_run2"))
	rooms().EnterRoom(rooms().DebugFindRoom(3), "bottom")
	hero().global_position = Vector2(560, 400)
	await ticks(80)
	gm.StartNewRun()
	await ticks(130)
	var second := text("_run2")
	ok("restart_keeps_its_time", second.contains("\tnext\t") and not second.contains("0:00\tnext"), second)
	ok("restart_looks_back", has(second, ["left", "", "seen for 1 s"]))
	gm.NextFloor()
	await ticks(60)
	ok("restart_is_seen", has(text("_run2"), ["next"]) and has(text("_run3"), ["start"]))
	gm.ReturnToMenu()
	await ticks(70)
	var third := text("_run3")
	ok("floor_before_its_room", third.count("\tfloor\t2") == 1 and third.find("\tfloor\t2") < third.rfind("\troom\tstart"), third)
	ok("quit_is_seen", has(text("_run3"), ["quit", "to the menu"]))
	gm.ContinueSavedRun()
	await ticks(130)
	ok("continued", has(text("_run4"), ["continued"]) and has(text("_run4"), ["room"]), text("_run4"))
	current_scene.find_child("HUD", true, false).TogglePauseMenu()
	await ticks(5)
	ok("sign_in_the_pause", current_scene.find_child("PlayLogSign", true, false).text == "Play Log on, player B")
	paused = false
	sm.SetPlayLog(false, "B")
	await ticks(5)
	ok("switched_off", has(text("_run4"), ["off"]))
	hero().TakeDamage(1)
	await ticks(5)
	ok("silent_afterwards", text("_run4").strip_edges().ends_with("switched off"))
	finish()
