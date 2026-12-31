extends SceneTree

# The number of the dungeon's content. A run keeps the number it started with, however often it is continued; a Daily Rite
# from an older dungeon is on no board. And a fingerprint of four runs: when it changes, the number must go up,
# because the same seed no longer gives the same run.

const SAVE := "user://veilbound_run_guest.json"
## Version -> fingerprint. After a change of rooms, foes, items or drops: raise ContentVersion.Current and add a line here.
const KNOWN := {2: "53f182e71bfb3f20", 3: "b784ec6c4aac8f14", 4: "7419cd15948aee13", 5: "d9b4c36648cb9962"}

var gm: Node
var results: Array[String] = []

func ok(label: String, cond: bool, detail: Variant = "") -> void:
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func ticks(n: int) -> void:
	for i in n: await physics_frame

## The sign-in asks a server that isn't there: that takes real seconds, not game time.
func until(done: Callable) -> void:
	var end := Time.get_ticks_msec() + 15000
	while not done.call() and Time.get_ticks_msec() < end: await process_frame

func rooms() -> Node:
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null

func write(text: String) -> void:
	for path: String in [SAVE, SAVE + ".bak"]:
		var f := FileAccess.open(path, FileAccess.WRITE)
		f.store_string(text)
		f.close()

func saved() -> Dictionary: return JSON.parse_string(FileAccess.get_file_as_string(SAVE))

func banner() -> String:
	var hud := current_scene.find_children("*", "Label", true, false)
	for l: Label in hud:
		if l.is_visible_in_tree() and l.text.to_lower().contains("dungeon has changed"): return l.text
	return ""

func to_menu() -> void:
	gm.ReturnToMenu()
	await ticks(70)
	gm.DebugFinishSaving()

func _initialize() -> void:
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	run()

func run() -> void:
	await ticks(20)
	var now: int = gm.DebugContentVersion()

	gm.DebugStartDaily("2026-12-26")
	await ticks(110)
	ok("new_run_has_the_new_number", gm.RunContentVersion == now and not gm.StartedInOldDungeon)
	ok("new_run_says_nothing", banner() == "", banner())
	await to_menu()
	ok("the_save_knows_it", int(saved().get("ContentVersion", -1)) == now, saved().get("ContentVersion"))

	# A save from before the number existed
	write(FileAccess.get_file_as_string(SAVE).replace("\"ContentVersion\"", "\"Unknown\""))
	for time: String in ["first", "second"]:
		gm.ContinueSavedRun()
		await ticks(70)
		ok(time + "_continue_keeps_the_old_number", gm.RunContentVersion == 1 and gm.StartedInOldDungeon, gm.RunContentVersion)
		ok(time + "_continue_tells_it", banner() != "")
		await to_menu()
		ok(time + "_save_keeps_the_old_number", int(saved().get("ContentVersion", -1)) == 1, saved().get("ContentVersion"))

	# It ends: kept on this PC, on no board
	gm.DebugRegister("old_daily", "Local-Test-Only-4")
	await until(func() -> bool: return gm.DebugIsSignedIn())
	ok("signed_in_here", gm.DebugIsSignedIn())
	var guest := FileAccess.get_file_as_string(SAVE)
	for f: String in DirAccess.get_files_at("user://"):
		if f.begins_with("veilbound_run_"): DirAccess.remove_absolute("user://" + f)
	gm.DebugStartDaily("2026-12-26")          # one save of this player, to learn its name
	await ticks(110)
	gm.DebugFinishSaving()
	for f: String in DirAccess.get_files_at("user://"):
		if f.begins_with("veilbound_run_user") and f.ends_with(".json"):
			await to_menu()
			var w := FileAccess.open("user://" + f, FileAccess.WRITE)
			w.store_string(guest)
			w.close()
	gm.ContinueSavedRun()
	await ticks(110)
	ok("continued_as_the_player", gm.StartedInOldDungeon and gm.IsDailyRun)
	gm.EndRun(false)
	await until(func() -> bool: return gm.DebugLastRecordedRun() != "")
	ok("old_daily_is_on_no_board", gm.DebugLastRecordedRun() == "daily_old|1|1", gm.DebugLastRecordedRun())
	ok("old_daily_is_no_personal_best", gm.DebugBestScore() == 0, gm.DebugBestScore())
	# The rank on this PC counts only runs of the same dungeon
	var ranks: Array[int] = []
	for run: Array in [[3, now - 1], [2, now], [1, now]]:
		gm.DebugRecordDaily(run[0], run[1])
		await until(func() -> bool: return gm.DebugRunMessage != "")
		ranks.append(int(gm.DebugRunMessage.get_slice("|", 0)))
	ok("daily_rank_of_the_same_dungeon", ranks == [1, 1, 2], ranks)
	gm.DebugSignOut()
	await ticks(5)

	# The fingerprint, with everything unlocked: what a profile has earned changes the item pool
	gm.DebugUnlockAll()
	var all := ""
	var known := ""    # and without the line that says which boss has another face: the dungeon of version 4
	var before := ""   # the same four as runs that began in version 3: whoever continues one finds the old dungeon
	for start: String in ["11", "4242", "31337", "2026-12-26"]:
		var one: String = await dungeon(start)
		print("FINGERPRINT %s %s" % [start, one.sha256_text().left(16)])
		all += one
		for line: String in one.split("\n", false):
			if not line.begins_with("form"): known += line + "\n"
		gm.DebugNextVersion(3)
		one = await dungeon(start)
		ok(start + "_an_older_run_has_the_known_bosses", one.count("form -\n") == 4)
		for line: String in one.split("\n", false):
			if not (line.begins_with("form") or line.begins_with("guest") or line.begins_with("dark")): before += line + "\n"
	var print_now := all.sha256_text().left(16)
	print("FINGERPRINT version %d %s" % [now, print_now])
	if KNOWN.is_empty(): ok("fingerprint_not_fixed_yet", all.length() > 1000, print_now)
	else: ok("same_number_same_dungeon", KNOWN.get(now, "") == print_now, "%s, known %s: raise ContentVersion.Current" % [print_now, KNOWN.get(now, "none")])
	ok("only_the_forms_are_new_since_version_4", known.sha256_text().left(16) == KNOWN[4], known.sha256_text().left(16))
	ok("an_older_run_keeps_the_dungeon_of_version_3", before.sha256_text().left(16) == KNOWN[3], before.sha256_text().left(16))
	finish()

## Everything the seed decides on floors 1 to 4, as text.
func dungeon(start: String) -> String:
	var out := ""
	if start.contains("-"): gm.DebugStartDaily(start)
	else:
		gm.SelectedClass = 0
		gm.SelectedDifficulty = 0
		gm.DebugSetNextSeed(start)
		gm.StartNewRun()
	await ticks(110)
	for floor_no in range(1, 5):
		if floor_no > 1:
			gm.NextFloor()
			await ticks(4)
		var rm := rooms()
		var layout: String = rm.DebugLayout()
		out += "f%d %s %s\n" % [floor_no, layout, rm.DebugRoomItems()]
		out += "form %s\n" % (gm.DebugBossForm(floor_no) if gm.DebugBossForm(floor_no) != "" else "-")
		out += "guest %s, boss %s\n" % [rm.DebugGuest(), rm.DebugBossRelic()]
		for i in layout.length():
			if layout[i] != "1" or i == 40: continue
			var c := Vector2i(i % 9, i / 9)
			for p in get_nodes_in_group("player"): p.DebugSetHealthPool(40); p.DebugSetHealth(39)
			rm.EnterRoom(c, "center")
			out += "%s %s" % [c, rm.DebugRoomContent()]
			for e in rm.CurrentRoom.find_children("*", "CharacterBody2D", true, false):
				if e.is_in_group("enemies"): e.TakeDamage(1000000.0, false)
			await ticks(3)
			out += " > %s\n" % rm.DebugRoomDrop(c.x, c.y)
	for floor_no in [2, 3]:
		for line: String in rooms().DebugDarkPlanFor(start.hash() % 100000, floor_no, 0).split("\n"): out += "dark %s\n" % line
	gm.EndRun(false)
	await ticks(3)
	return out

func finish() -> void:
	var fails := 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)
