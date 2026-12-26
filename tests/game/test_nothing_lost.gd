extends SceneTree

# Nothing gets lost: a button that ends a saved run asks first, a broken save falls back to the last good copy, bosses beaten
# before a break still pay Soul Ash, and Restart starts the same Daily Rite or Trial again.

const SAVE := "user://veilbound_run_guest.json"
var gm
var results := []

func ok(label: String, cond: bool, detail = "") -> void:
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
	run()

func ticks(n: int) -> void: for i in n: await physics_frame
func menu(): return current_scene
func button(name: String) -> Button: return current_scene.find_child(name, true, false)
func question() -> Control:
	for n in root.find_children("AskFirst*", "", true, false):
		if not n.is_queued_for_deletion() and n.is_visible_in_tree(): return n
	return null
func answer(name: String) -> void: question().find_child(name, true, false).pressed.emit()
func write(path: String, text: String) -> void:
	gm.DebugFinishSaving()
	var f := FileAccess.open(path, FileAccess.WRITE)
	f.store_string(text)
	f.close()
func saved() -> Dictionary:
	gm.DebugFinishSaving()
	return JSON.parse_string(FileAccess.get_file_as_string(SAVE))

func rooms():
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null

func to_menu() -> void:
	gm.ReturnToMenu()
	await ticks(70)

func start() -> void:
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await ticks(110)

func run() -> void:
	await ticks(10)

	# Without a saved run nothing is asked
	await to_menu()
	button("PlayButton").pressed.emit()
	await ticks(2)
	ok("no_question_without_a_run", question() == null and gm.IsRunActive)
	await ticks(110)

	# With one: New Run, Daily Rite and a Trial ask, and "Keep it" is what a careless Enter presses
	await to_menu()
	ok("run_is_saved", FileAccess.file_exists(SAVE) and button("ContinueButton").visible)
	for name in ["PlayButton", "DailyButton"]:
		button(name).pressed.emit()
		await ticks(5)
		var asked := question()
		ok(name + "_asks", asked != null and not gm.IsRunActive)
		if asked == null: finish(); return
		var focus := root.gui_get_focus_owner()
		ok(name + "_keep_has_the_focus", focus != null and focus.name == "Keep", focus)
		root.get_node("DatabaseManager").AuthStateChanged.emit()   # the cloud answers while the question is open
		await ticks(2)
		focus = root.gui_get_focus_owner()
		ok(name + "_keeps_the_focus_when_the_cloud_answers", focus != null and focus.name == "Keep", focus)
		var words := ""
		for l in asked.find_children("*", "Label", true, false): words += l.text
		ok(name + "_names_the_floor", words.contains("floor 1"), words)
		answer("Keep")
		await ticks(5)
		ok(name + "_keeps_it", question() == null and FileAccess.file_exists(SAVE) and not gm.IsRunActive)
	var box = menu().find_child("ReliquaryModal", true, false)
	gm.DebugUnlockAll()
	box.Open()
	box.DebugShowTrials()
	await ticks(5)
	for b in box.find_children("*", "Button", true, false):
		if b.text == "BEGIN": b.pressed.emit(); break
	await ticks(5)
	ok("a_trial_asks", question() != null and not gm.IsRunActive)
	if question() == null: finish(); return
	answer("Keep")
	box.Close()
	button("PlayButton").pressed.emit()
	await ticks(5)
	answer("Yes")
	await ticks(5)
	ok("yes_starts_the_new_run", gm.IsRunActive and question() == null)
	await ticks(110)

	# Restart in the pause menu
	var pause = current_scene.find_child("PauseMenu", true, false)
	var number: int = gm.RunNumber
	pause.Open()
	await ticks(5)
	pause.find_child("RestartButton", true, false).pressed.emit()
	await ticks(5)
	ok("restart_asks", question() != null and gm.RunNumber == number)
	if question() == null: finish(); return
	answer("Keep")
	await ticks(5)
	ok("still_paused_in_the_menu", paused and pause.visible and gm.RunNumber == number)
	pause.Close()
	await ticks(30)

	# Two bosses beaten on floors 1 and 2, then a break: the run still pays for them
	gm.DebugBossDefeated(1)
	gm.DebugBossDefeated(2)
	gm.CurrentFloor = 3
	rooms().EnterRoom(rooms().CurrentRoomPos, "center")
	ok("bosses_are_saved", int(saved().get("BossesBeaten", -1)) == 2, saved().get("BossesBeaten"))
	await to_menu()
	gm.get_node("ProgressionManager").DebugForgetBosses()   # what closing the game does
	gm.ContinueSavedRun()
	await ticks(110)
	ok("bosses_after_continue", gm.DebugBosses() == 2, gm.DebugBosses())
	var before: int = gm.DebugRunAsh()
	gm.EndRun(false)
	ok("ash_counts_them", gm.DebugRunAsh() - before >= 3 * 2 + 2 * 3, "%s ash more" % (gm.DebugRunAsh() - before))
	ok("the_end_deletes_every_copy", not FileAccess.file_exists(SAVE) and not FileAccess.file_exists(SAVE + ".bak") and gm.DebugSavedFloor() == 0)

	# Continue in an open fight: the hero stands at a door, not in the stones in the middle of this room
	var stony := Vector2i.ZERO          # floor 3 has a room with a block of stones in the middle
	for s in range(1, 20):
		gm.DebugSetNextSeed(str(s))
		gm.StartNewRun()
		await ticks(110)
		for i in 2:
			gm.NextFloor()
			await ticks(4)
		for line: String in rooms().DebugPlan().split("\n"):
			if line.contains(" heart_stone"): stony = Vector2i(int(line.get_slice(",", 0)), int(line.get_slice(" ", 0).get_slice(",", 1)))
		if stony != Vector2i.ZERO: break
	rooms().EnterRoom(stony, "center")
	var rolls := func() -> Array: return rooms().CurrentRoom.get_node("Obstacles").get_children().filter(func(o: Node) -> bool: return o.Type == 1).map(func(o: Node) -> float: return o.DropRoll)
	ok("pots_can_hold_something", rolls.call().any(func(r: float) -> bool: return r < 1.0), rolls.call())
	ok("stones_in_the_middle", rooms().CurrentRoom.find_children("*", "StaticBody2D", true, false).any(func(o: Node) -> bool: return o.is_in_group("obstacles") and o.position.distance_to(Vector2(640, 360)) < 40.0))
	await to_menu()
	gm.ContinueSavedRun()
	await ticks(110)
	ok("no_pot_pays_twice", not rolls.call().is_empty() and rolls.call().all(func(r: float) -> bool: return r == 1.0), rolls.call())
	var hero: Node2D = get_first_node_in_group("player")
	var stood := hero.global_position
	hero.DebugInvincible = true
	var walked := 0.0
	for key: String in ["move_left", "move_right", "move_up", "move_down"]:
		Input.action_press(key)
		await ticks(20)
		Input.action_release(key)
		walked = maxf(walked, hero.global_position.distance_to(stood))
	ok("hero_can_walk_after_continue", walked > 50.0, "%.0f px from %s" % [walked, stood])

	# A save written before this change says nothing about bosses: the floors above had one each
	await start()
	gm.CurrentFloor = 3
	rooms().EnterRoom(rooms().CurrentRoomPos, "center")
	gm.DebugFinishSaving()
	var old := FileAccess.get_file_as_string(SAVE).replace("\"BossesBeaten\"", "\"Unknown\"")
	await to_menu()
	write(SAVE, old)
	gm.ContinueSavedRun()
	await ticks(110)
	ok("old_save_counts_the_floors", gm.DebugBosses() == 2, gm.DebugBosses())

	# A broken file falls back to the last good copy
	rooms().EnterRoom(rooms().CurrentRoomPos, "center")
	await to_menu()
	gm.DebugFinishSaving()
	ok("a_copy_exists", FileAccess.file_exists(SAVE + ".bak"))
	for broken in ["{\"CurrentFloor\": 3, \"Pla", "", "null", "{}"]:
		var good := FileAccess.get_file_as_string(SAVE + ".bak")
		write(SAVE, broken)
		var run = gm.DebugSavedFloor()
		ok("falls_back_from_<%s>" % broken.left(8), run == 3, run)
		write(SAVE + ".bak", good)
	DirAccess.remove_absolute(SAVE)
	ok("only_the_copy_left", gm.DebugSavedFloor() == 3)

	# Both broken: said, not hidden, and Continue can't be pressed
	write(SAVE, "x")
	write(SAVE + ".bak", "x")
	await to_menu()
	var go := button("ContinueButton")
	ok("damage_is_told", go.visible and go.disabled and go.text.to_lower().contains("damaged"), go.text)
	button("PlayButton").pressed.emit()
	await ticks(5)
	ok("no_dead_end", question() != null)
	if question() != null: answer("Yes")
	await ticks(110)
	ok("a_new_run_after_damage", gm.IsRunActive and rooms() != null)

	# Restart keeps the mode
	gm.StartDailyRun()
	await ticks(110)
	var date: String = gm.DailyDate
	var seed_before: String = gm.DebugRunSeed()
	gm.RestartRun()
	await ticks(110)
	ok("daily_again", gm.IsDailyRun and gm.DailyDate == date and gm.DebugRunSeed() == seed_before, gm.DebugRunSeed())
	gm.StartTrial("bloodtide")
	await ticks(110)
	var trial: String = gm.DebugTrial()
	gm.RestartRun()
	await ticks(110)
	ok("trial_again", trial != "" and gm.DebugTrial() == trial and not gm.IsDailyRun, trial)
	await start()
	gm.RestartRun()
	await ticks(110)
	ok("plain_run_stays_plain", gm.DebugTrial() == "" and not gm.IsDailyRun)
	finish()
