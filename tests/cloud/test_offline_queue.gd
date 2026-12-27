extends SceneTree

# Runs that could not reach the cloud wait in SQLite (against the LOCAL test server only): an expired
# sign-in keeps them, the next sign-in sends them, and only a run the server itself rejects is dropped.

const PASS := "Local-Test-Only-3"
var gm
var db
var http: HTTPRequest
var stage := 0
var t0 := 0
var results: Array[String] = []
var user := ""
var reply := {}
var replied := false

func ok(label: String, cond: bool, detail := "") -> void:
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
	db = root.get_node("DatabaseManager")
	user = "queue_" + str(Time.get_ticks_usec() % 100000)
	http = HTTPRequest.new()
	root.add_child.call_deferred(http)
	http.request_completed.connect(func(_r, _code, _h, body: PackedByteArray) -> void:
		var parsed = JSON.parse_string(body.get_string_from_utf8())
		reply = parsed if parsed is Dictionary else {}
		replied = true)
	t0 = Time.get_ticks_msec()

func post(path: String, body: Dictionary, token := "") -> void:
	replied = false
	var headers := PackedStringArray(["Content-Type: application/json"])
	if token != "": headers.append("Authorization: Bearer " + token)
	http.request(gm.DebugCloudUrl() + path, headers, HTTPClient.METHOD_POST, JSON.stringify(body))

func next(s: int) -> void:
	stage = s; t0 = Time.get_ticks_msec()

func _process(_d: float) -> bool:
	var ms := Time.get_ticks_msec() - t0
	if ms > 15000: ok("timeout", false, "stage %d" % stage); finish(); return false
	match stage:
		0:
			if ms < 800: return false
			if not gm.DebugCloudUrl().begins_with("http://127.0.0.1"):
				print("TEST ABORT not the local server: ", gm.DebugCloudUrl()); quit(4); return false
			gm.DebugRegister(user, PASS)
			next(1)
		1:
			if not gm.DebugIsSignedIn(): return false
			gm.DebugRecordRun(1, 5, 60.0)
			next(2)
		2:
			if gm.DebugRunMessage == "": return false
			ok("online_run_is_not_queued", gm.DebugQueuedRuns() == 0, gm.DebugRunMessage)
			post("/api/auth/logout", {}, db.CloudSessionToken)   # the server forgets the session, the game doesn't know
			next(3)
		3:
			if not replied: return false
			gm.DebugRecordRun(1, 6, 60.0)
			next(4)
		4:
			if gm.DebugRunMessage == "": return false
			ok("expired_sign_in_queues_the_run", gm.DebugQueuedRuns() == 1, str(gm.DebugQueuedRuns()))
			ok("player_is_told_to_sign_in", gm.DebugRunMessage.to_lower().contains("sign in"), gm.DebugRunMessage)
			gm.DebugRecordRun(5, 7, 1.0)      # five floors in one second: the server will reject this one
			next(5)
		5:
			if gm.DebugRunMessage == "": return false
			ok("waiting_run_is_kept", gm.DebugQueuedRuns() == 2, str(gm.DebugQueuedRuns()))
			gm.DebugRecordRun(1, 8, 60.0)
			next(6)
		6:
			if gm.DebugRunMessage == "": return false
			ok("all_waiting_runs_are_kept", gm.DebugQueuedRuns() == 3, str(gm.DebugQueuedRuns()))
			gm.DebugRecordDaily(1, gm.DebugContentVersion() - 1)   # finished offline, then the game was updated
			next(13)
		13:
			if gm.DebugRunMessage == "": return false
			ok("a_daily_waits_too", gm.DebugQueuedRuns() == 4, str(gm.DebugQueuedRuns()))
			gm.DebugLogin(user, PASS)
			next(7)
		7:
			if ms < 1500 or (gm.DebugQueuedRuns() > 0 and ms < 8000): return false
			ok("sign_in_empties_the_queue", gm.DebugQueuedRuns() == 0, str(gm.DebugQueuedRuns()))
			ok("the_old_dungeons_daily_stays_here", gm.DebugLastRecordedRun() == "daily_old|1|%d" % (gm.DebugContentVersion() - 1), gm.DebugLastRecordedRun())
			post("/api/auth/login", {"username": user, "password": PASS})
			next(8)
		8:
			if not replied: return false
			var total := int(reply.get("user", {}).get("totalRuns", -1))
			ok("server_has_the_good_runs_only", total == 3, "totalRuns=%d (1 online, 2 queued, 1 rejected)" % total)
			gm.DebugRecordRun(5, 9, 1.0)      # rejected at once, with a working sign-in
			next(9)
		9:
			if gm.DebugRunMessage == "": return false
			ok("rejected_run_is_not_promised", gm.DebugQueuedRuns() == 0 and not gm.DebugRunMessage.contains("Queued"), gm.DebugRunMessage)
			gm.DebugRecordOldDaily()          # began before the dungeon changed
			next(11)
		11:
			if gm.DebugRunMessage == "": return false
			ok("old_daily_is_kept_here_only", gm.DebugQueuedRuns() == 0 and gm.DebugLastRecordedRun() == "daily_old|1|1", gm.DebugLastRecordedRun() + " " + gm.DebugRunMessage)
			post("/api/auth/login", {"username": user, "password": PASS})
			next(12)
		12:
			if not replied: return false
			ok("server_never_got_the_old_daily", int(reply.get("user", {}).get("totalRuns", -1)) == 3, str(reply.get("user", {}).get("totalRuns", -1)))
			gm.DebugRecordRun(1, 10, 60.0)
			gm.DebugSignOut()                 # while the run is on its way
			next(10)
		10:
			if gm.DebugRunMessage == "": return false
			ok("signing_out_does_not_lose_the_run", gm.DebugRunMessage.contains(user.to_upper()) or gm.DebugRunMessage.contains("sign in"), gm.DebugRunMessage)
			finish()
	return false
