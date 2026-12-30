extends SceneTree

# The Glass View says what the attack data and the plan of the room say, only on the demo profile and only in a run.

var gm: Node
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
	run()

func ticks(n: int) -> void:
	for i in n: await physics_frame
func key(code: Key) -> void:
	var e := InputEventKey.new()
	e.keycode = code
	e.pressed = true
	root.push_input(e)
func text() -> String: return show.Glass.DebugText()
func rooms() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null
func boss() -> Node:
	for n in get_nodes_in_group("enemies"):
		if n.has_method("DebugForceAttack") and not n.is_queued_for_deletion(): return n
	return null

# What the view says a little after an attack began
func during(id: String) -> String:
	boss().DebugForceAttack(id)
	await ticks(20)
	return text()

func run() -> void:
	await ticks(20)
	show = gm.get_node("Showcase")
	gm.ReturnToMenu()
	await ticks(70)
	gm.StartNewRun()
	await ticks(110)
	key(KEY_F3)
	await ticks(20)
	ok("not_for_players", text() == "", text())
	gm.ReturnToMenu()
	await ticks(70)
	gm.DebugSetDemoMode(true)
	key(KEY_F3)
	await ticks(20)
	ok("not_in_the_menu", text() == "")
	show.Start(1)
	await ticks(110)
	key(KEY_F3)
	await ticks(20)
	ok("start_room", text().begins_with("seed 11 · version %d\nroom start|" % gm.DebugContentVersion()), text())
	ok("offline_guest", text().ends_with("offline · guest"), text())
	for line: String in rooms().DebugPlan().split("\n"):
		var cell := line.get_slice(" ", 0).split(",")
		rooms().EnterRoom(Vector2i(int(cell[0]), int(cell[1])), "center")
		await ticks(20)
		var layout := line.get_slice(" ", 1)
		var said := text()
		ok("room_" + line.get_slice(" ", 0), said.contains("room " + layout.trim_suffix("|").trim_suffix("-").trim_suffix("|")) and said.contains(", mirrored") == (layout.contains("-") or layout.contains("|"))
			and said.contains("group %s: " % line.get_slice(" ", 2)), said.get_slice("|", 0))
		for e in get_nodes_in_group("enemies"): e.queue_free()

	show.Start(3)
	await ticks(110)
	ok("no_boss_no_block", text() != "" and text().contains("||"), text())
	rooms().EnterRoom(rooms().DebugFindRoom(2), "center")
	await ticks(20)
	ok("boss_enters", text().contains("enters · phase 1 of 4"), text())
	boss().DebugEndIntro()
	get_nodes_in_group("player")[0].DebugInvincible = true
	var said := await during("charge")
	ok("charge", said.contains("charge · phase 1 of 4\nwarning 0.70 s · smallest allowed 0.35 s\naim locks 0.30 s before · allowed 0.25 s"), said)
	said = await during("sweep")
	ok("melee_has_its_own_limit", said.contains("smallest allowed 0.40 s"), said)
	said = await during("judgement_lances")
	ok("lances_show_their_mark", said.contains("judgement lances") and said.contains("each hit is marked 0.90 s before") and not said.contains("aim locks"), said)
	paused = true
	await ticks(20)
	ok("stays_in_a_pause", text().contains("judgement lances"))
	paused = false
	OS.delay_msec(600)   # frames right after a fade don't count, and this test is faster than that
	await ticks(40)
	key(KEY_F3)
	await ticks(3)
	ok("closes", text() == "")
	OS.delay_msec(1500)
	key(KEY_F3)
	for i in 4: await process_frame
	ok("closed_time_is_no_frame", text() != "" and (not text().contains("slowest ") or float(text().get_slice("slowest ", 1)) < 1000.0), text())
	show.Leave()
	await ticks(80)
	ok("gone_in_the_menu", text() == "")
	finish()
