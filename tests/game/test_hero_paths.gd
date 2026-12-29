extends SceneTree

# Paths: another way to play a hero. Closed until the first win with that hero, kept by Continue, never in a Daily Rite, a Trial or the showcase,
# never ranked, and an old save has none.
# PATH_PART: frame.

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

## Starts a run; hero_class 0 Wanderer, 1 Bladesmith, 7 Sundered. on: with the hero's Path.
func start(hero_class: int, on: bool, mode := 0) -> void:
	paused = false
	gm.DebugSetPref("path_" + ["wanderer", "bladesmith", "", "", "", "", "", "sundered"][hero_class], 1 if on else 0)
	gm.SelectedClass = hero_class
	gm.SelectedDifficulty = mode
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ready_run()

func run() -> void:
	await ticks(20)
	await frame()
	finish()

func part(name: String) -> Node: return current_scene.find_child(name, true, false)

func to_menu() -> void:
	paused = false
	gm.ReturnToMenu()
	await ticks(90)

func texts(under: Node) -> String:
	var all: Array[String] = []
	for n: Node in under.find_children("*", "Label", true, false): all.append(n.text)
	for n: Node in under.find_children("*", "Button", true, false): all.append("[%s]%s" % [n.text, "-" if n.disabled else ""])
	return " | ".join(all)

func press(under: Node, label: String) -> void:
	for n: Node in under.find_children("*", "Button", true, false):
		if n.text == label and not n.disabled:
			n.pressed.emit()
			return
	ok("button_%s_is_there" % label, false, texts(under))

func frame() -> void:
	await start(1, true)
	ok("closed_before_the_first_win", gm.DebugRunPath() == "", gm.DebugRunPath())
	hero.DebugInvincible = true
	gm.EndRun(true)
	await ticks(10)
	await start(1, true)
	ok("open_after_a_win_with_that_hero", gm.DebugRunPath() == "anvil", gm.DebugRunPath())
	gm.OnRoomCleared()
	await ticks(5)
	ok("in_the_hud", part("RoomsLabel").text.begins_with("⚒ Rooms"), part("RoomsLabel").text)
	gm.ReturnToMenu()
	await ticks(70)
	gm.DebugSetPref("path_bladesmith", 0)
	gm.ContinueSavedRun()
	await ready_run()
	ok("continue_keeps_it", gm.DebugRunPath() == "anvil", gm.DebugRunPath())
	hero.DebugInvincible = true
	gm.EndRun(true)
	await ticks(10)
	var screen: Node = part("GameOverScreen")
	ok("not_ranked", screen.get_node("%DbStatusLabel").text.contains("Path, not ranked"), screen.get_node("%DbStatusLabel").text)
	ok("on_the_end_page", part("RunPanel").find_child("Path", true, false).text == "⚒ Anvil")
	var stored: Array = gm.DebugRunHistory()
	ok("in_the_chronicle", stored[-1].Path == "anvil" and stored[0].Path == "", stored[-1])
	await start(0, true)
	ok("another_hero_needs_a_win_of_their_own", gm.DebugRunPath() == "", gm.DebugRunPath())
	gm.DebugUnlockAll()
	await start(0, true)
	ok("everything_unlocked_opens_all", gm.DebugRunPath() == "hanging_stars", gm.DebugRunPath())
	await start(7, true)
	ok("the_sundered_has_one", gm.DebugRunPath() == "left_behind", gm.DebugRunPath())
	await start(1, false)
	ok("only_when_chosen", gm.DebugRunPath() == "", gm.DebugRunPath())

	# A save from before there were Paths
	gm.OnRoomCleared()
	await ticks(5)
	gm.ReturnToMenu()
	await ticks(70)
	gm.DebugFinishSaving()
	var old := false
	for f: String in DirAccess.get_files_at("user://"):
		if not f.ends_with(".json"): continue
		var text := FileAccess.get_file_as_string("user://" + f)
		var data: Variant = JSON.parse_string(text)
		if data is Dictionary and data.has("Path"):
			var line := RegEx.create_from_string("\"Path\"\\s*:\\s*\"\"\\s*,")
			FileAccess.open("user://" + f, FileAccess.WRITE).store_string(line.sub(text, ""))
			old = not FileAccess.get_file_as_string("user://" + f).contains("\"Path\"")
	gm.DebugSetPref("path_bladesmith", 1)
	gm.ContinueSavedRun()
	await ready_run()
	ok("an_old_save_has_none", old and gm.DebugRunPath() == "" and snap("hero") == "bladesmith", [old, gm.DebugRunPath()])

	gm.StartTrial("bloodtide")
	await ready_run()
	ok("not_in_a_trial", gm.DebugRunPath() == "")
	gm.SelectedClass = 1
	gm.DebugStartDaily("2026-12-26")
	await ready_run()
	ok("not_in_a_daily_rite", gm.DebugRunPath() == "")
	gm.DebugSetDemoMode(true)
	await start(1, true)
	ok("not_in_the_showcase", gm.DebugRunPath() == "")
	gm.DebugSetDemoMode(false)

	# The menu and the Reliquary
	gm.DebugUnlockAll()
	gm.SelectedClass = 1
	gm.DebugSetPref("path_bladesmith", 0)
	await to_menu()
	ok("the_altar_shows_the_hero", texts(current_scene).contains("THE BLADESMITH") and not texts(current_scene).contains("· ANVIL"))
	part("ReliquaryButton").pressed.emit()
	await ticks(5)
	var window: Node = null
	for n: Node in current_scene.get_children(): if n.get_script() != null and n.get_script().resource_path.ends_with("ReliquaryModal.cs"): window = n
	ok("the_row_is_there", texts(window).contains("PATH · Anvil") and texts(window).contains("[NORMAL]-"), texts(window))
	press(window, "ANVIL")
	await ticks(3)
	ok("chosen", texts(window).contains("[ANVIL]-"), texts(window))
	window.hide()
	await ticks(5)
	ok("the_altar_shows_the_path", texts(current_scene).contains("THE BLADESMITH · ANVIL") and texts(current_scene).contains("hold: 180"), texts(current_scene).left(600))
