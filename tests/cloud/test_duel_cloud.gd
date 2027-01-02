extends SceneTree

# A boss fought again while signed in (tests/cloud/slow_server.mjs, a profile with 4242 broken stones): the server's answer with what another
# device earned arrives in the middle of the fight and is kept, with the ash it owes. The fight itself sends and counts nothing.

const PASS := "Local-Test-Only-5"
var gm: Node
var duels: Node
var results: Array[String] = []
var user := ""
var http: HTTPRequest
var reply := {}

func ok(label: String, cond: bool, detail: Variant = "") -> void:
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
	user = "duel_" + str(Time.get_ticks_usec() % 100000)
	http = HTTPRequest.new()
	root.add_child.call_deferred(http)
	http.request_completed.connect(func(_r: int, _code: int, _h: PackedStringArray, body: PackedByteArray) -> void:
		var parsed: Variant = JSON.parse_string(body.get_string_from_utf8())
		reply = parsed if parsed is Dictionary else {"error": "no answer"})
	run()

func without_bests(all: String) -> String:   # the best times of the fights are all that may be written
	return "\n".join(Array(all.split("\n")).filter(func(row: String) -> bool: return not "pref_duel_" in row and not row.begins_with("sqlite_sequence")))
func until(done: Callable, seconds: float) -> bool:
	var t0 := Time.get_ticks_msec()
	while Time.get_ticks_msec() - t0 < seconds * 1000.0:
		if done.call(): return true
		await process_frame
	return done.call()
func wait(seconds: float) -> void: await until(func() -> bool: return false, seconds)

# Straight to the Worker, past the slow server: another device of the same player
func ask(path: String, body: Dictionary, token := "") -> Dictionary:
	reply = {}
	var headers := PackedStringArray(["Content-Type: application/json"])
	if token != "": headers.append("Authorization: Bearer " + token)
	http.request("http://127.0.0.1:8787" + path, headers, HTTPClient.METHOD_POST, JSON.stringify(body))
	await until(func() -> bool: return not reply.is_empty(), 5.0)
	return reply

func boss() -> Node:
	for e: Node in get_nodes_in_group("enemies"): if e.has_method("DebugEndIntro") and not e.is_queued_for_deletion(): return e
	return null
func fighting() -> bool: return duels.DebugActive() != "" and boss() != null

func run() -> void:
	await wait(0.8)
	duels = gm.get_node("BossDuels")
	if gm.DebugCloudUrl() != "http://127.0.0.1:8788":
		print("TEST ABORT not the slow local server: ", gm.DebugCloudUrl()); quit(4); return
	gm.DebugRegister(user, PASS)
	ok("signed_in_and_synced", await until(func() -> bool: return gm.DebugIsSignedIn() and gm.DebugLastSync() == 1, 8.0))
	var token := str((await ask("/api/auth/login", {"username": user, "password": PASS})).get("token", ""))
	var other := await ask("/api/progress/sync", {"counters": {"kills": 600}, "unlocks": [], "codex": [], "marks": [], "achievements": {}}, token)
	ok("another_device_has_kills", int(other.get("progress", {}).get("counters", {}).get("kills", 0)) == 600, other)

	gm.DebugAddCounter("obstacles", 4242)   # the slow server holds back the answer to this profile
	var ash: int = gm.DebugAsh()
	gm.DebugSignOut()   # the same player is asked about only once a session
	gm.DebugLogin(user, PASS)
	await wait(0.5)
	duels.DebugStart("veil_sovereign")
	ok("the_fight_is_on_before_the_answer", await until(fighting, 2.0) and gm.DebugCounter("kills") == 0, gm.DebugCounter("kills"))
	ok("the_answer_comes_in_the_fight", await until(func() -> bool: return gm.DebugCounter("kills") == 600, 5.0) and fighting(), gm.DebugCounter("kills"))
	ok("its_achievement_and_ash_are_kept", gm.DebugHasAchievement("slayer") and gm.DebugAsh() == ash + 5, "%d, before %d" % [gm.DebugAsh(), ash])
	await wait(0.5)
	var old := boss().get_instance_id()
	var all := without_bests(gm.DebugEverything())
	boss().DebugKill()
	await wait(0.5)
	gm.RestartRun()
	ok("again_while_it_falls_apart", await until(func() -> bool: return fighting() and boss().get_instance_id() != old, 5.0))
	duels.Leave(false)
	await until(func() -> bool: return duels.DebugActive() == "", 3.0)
	await wait(1.0)
	ok("nothing_was_counted", without_bests(gm.DebugEverything()) == all and gm.DebugQueuedRuns() == 0)

	# The best time is kept, but only on this PC
	gm.DebugSignOut()
	gm.DebugLogin(user, PASS)
	await wait(4.0)
	var there := JSON.stringify(await ask("/api/progress/sync", {"counters": {}, "unlocks": [], "codex": [], "marks": [], "achievements": {}}, token))
	ok("the_best_stays_here", "pref_duel_veil_sovereign_" in gm.DebugEverything() and "obstacles" in there and not "duel" in there, there)
	var login := await ask("/api/auth/login", {"username": user, "password": PASS})
	ok("the_server_has_no_run", int(login.get("user", {}).get("totalRuns", -1)) == 0, login.get("user", {}))
	finish()
