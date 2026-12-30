extends SceneTree

# The server saves a run, but its answer comes after the game has given up (tests/cloud/slow_server.mjs, a run with
# 77 kills). The run waits on this PC, goes out again at the next sign-in, and the server counts it once.

const PASS := "Local-Test-Only-4"
var gm: Node
var stage := 0
var t0 := 0
var results: Array[String] = []
var user := ""
var http: HTTPRequest
var reply := {}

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
	user = "slow_" + str(Time.get_ticks_usec() % 100000)
	http = HTTPRequest.new()
	root.add_child.call_deferred(http)
	http.request_completed.connect(func(_r: int, _code: int, _h: PackedStringArray, body: PackedByteArray) -> void:
		var parsed: Variant = JSON.parse_string(body.get_string_from_utf8())
		reply = parsed if parsed is Dictionary else {"error": "no answer"})
	t0 = Time.get_ticks_msec()

func next(s: int) -> void:
	stage = s; t0 = Time.get_ticks_msec()

func _process(_d: float) -> bool:
	var ms := Time.get_ticks_msec() - t0
	if ms > 15000: ok("timeout", false, "stage %d" % stage); finish(); return false
	match stage:
		0:
			if ms < 800: return false
			if gm.DebugCloudUrl() != "http://127.0.0.1:8788":
				print("TEST ABORT not the slow local server: ", gm.DebugCloudUrl()); quit(4); return false
			gm.DebugRegister(user, PASS)
			next(1)
		1:
			if not gm.DebugIsSignedIn(): return false
			gm.DebugRecordRun(1, 77, 60.0)
			next(2)
		2:
			if gm.DebugRunMessage == "": return false
			ok("a_late_answer_queues_the_run", gm.DebugQueuedRuns() == 1, "%d ms, %s" % [ms, gm.DebugRunMessage])
			next(3)
		3:
			if ms < 3000: return false   # the late answer has been sent by now
			gm.DebugLogin(user, PASS)
			next(4)
		4:
			if ms < 1500 or (gm.DebugQueuedRuns() > 0 and ms < 8000): return false
			ok("the_next_sign_in_empties_the_queue", gm.DebugQueuedRuns() == 0, str(gm.DebugQueuedRuns()))
			http.request("http://127.0.0.1:8787/api/auth/login", PackedStringArray(["Content-Type: application/json"]),
				HTTPClient.METHOD_POST, JSON.stringify({"username": user, "password": PASS}))
			next(5)
		5:
			if reply.is_empty(): return false
			var u: Dictionary = reply.get("user", {})
			ok("the_server_counted_it_once", int(u.get("totalRuns", -1)) == 1 and int(u.get("totalKills", -1)) == 77,
				"totalRuns=%s totalKills=%s" % [u.get("totalRuns"), u.get("totalKills")])
			finish()
	return false
