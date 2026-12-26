extends SceneTree

# A showcase leaves no trace: the player's saved run, its good copy and the settings file stay byte for byte the same, whatever
# happens on the demo profile, and the player's own settings and hints are back afterwards.

const SAVE := "user://veilbound_run_guest.json"
const SETTINGS := "user://settings.cfg"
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

func files() -> String:
	gm.DebugFinishSaving()
	return "%s %s %s %s" % [FileAccess.get_md5(SAVE), FileAccess.get_md5(SAVE + ".bak"), FileAccess.get_md5(SETTINGS), FileAccess.file_exists(SAVE + ".tmp")]

func button(name: String) -> Button: return current_scene.find_child(name, true, false)

func hints() -> String:
	return "%d %d %d %d" % [sm.HintsLeft("move"), sm.HintsLeft("attack"), sm.HintsLeft("dash"), sm.ParryHintsLeft]

func to_menu() -> void:
	gm.ReturnToMenu()
	await ticks(70)

func demo_run() -> void:
	gm.StartNewRun()
	await ticks(110)

func run() -> void:
	await ticks(20)
	# The player's own things: a saved run, some used hints, a changed volume and key
	sm.SetBusVolume("Music", 0.35)
	sm.ApplyKeybind("place_bomb", KEY_B, true)
	sm.SetHintsLeft("move", 1)
	sm.SetHintsLeft("attack", 0)
	sm.SetParryHintsLeft(0)
	gm.DebugSetNextSeed("4242")
	gm.StartNewRun()
	await ticks(110)
	await to_menu()
	var before := files()
	var hints_before := hints()
	var focus_was := button("ContinueButton").visible
	ok("a_run_is_saved", focus_was and gm.DebugSavedFloor() == 1 and FileAccess.file_exists(SAVE + ".bak"))

	gm.DebugSetDemoMode(true)
	await ticks(5)
	ok("no_continue_in_the_demo", not button("ContinueButton").visible)
	ok("all_hints_in_the_demo", hints() == "3 3 3 3", hints())
	button("PlayButton").pressed.emit()
	await ticks(5)
	ok("no_question_in_the_demo", gm.IsRunActive)
	await ticks(110)

	# Everything a visitor can do to the settings
	sm.SetBusVolume("Music", 0.0)
	sm.ApplyKeybind("dash", KEY_K, true)
	sm.ApplyKeybind("place_bomb", KEY_J, true)
	sm.SetShootingMode(0)
	sm.SetTextSize(2)
	sm.SetLowGraphics(true)
	sm.SetScreenShake(0.1)
	sm.SetHintsLeft("dash", 0)
	sm.SaveSettings()
	await to_menu()
	ok("left_leaves_no_trace", files() == before)
	await demo_run()
	gm.EndRun(false)
	await ticks(10)
	ok("lost_leaves_no_trace", files() == before)
	await demo_run()
	gm.EndRun(true)
	await ticks(10)
	ok("won_leaves_no_trace", files() == before)
	gm.RestartRun()
	await ticks(110)
	ok("restarted_leaves_no_trace", files() == before)
	gm.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	ok("closed_leaves_no_trace", files() == before)
	await to_menu()

	gm.DebugSetDemoMode(false)
	await ticks(5)
	ok("own_volume_is_back", absf(sm.GetBusVolume("Music") - 0.35) < 0.01, sm.GetBusVolume("Music"))
	ok("own_keys_are_back", sm.GetActionKeycode("place_bomb") == KEY_B and sm.GetActionKeycode("dash") == KEY_SHIFT,
		"%s %s" % [sm.GetActionKeyName("place_bomb"), sm.GetActionKeyName("dash")])
	ok("own_choices_are_back", sm.ShootingMode == 2 and sm.TextSize == 1 and not sm.LowGraphics and sm.ScreenShake > 0.99)
	ok("own_hints_are_back", hints() == hints_before, hints())
	ok("files_are_the_same_at_the_end", files() == before)
	await ticks(5)
	ok("continue_is_back", button("ContinueButton").visible and gm.DebugSavedFloor() == 1)
	sm.SetBusVolume("Music", 0.5)
	sm.SaveSettings()
	ok("settings_are_written_again", files() != before)
	gm.ContinueSavedRun()
	await ticks(110)
	ok("the_own_run_continues", gm.DebugRunSeed() == "4242", gm.DebugRunSeed())
	finish()
