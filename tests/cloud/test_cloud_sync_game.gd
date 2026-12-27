extends SceneTree

# Phase 5 (game side, against the LOCAL test server only): daily rite values match the server,
# guest progress merges into a new account, progress syncs, a Daily Rite run is recorded.
var gm
var stage := 0
var t0 := 0
var results := []
var user := ""

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func pl():
	for n in get_nodes_in_group("player"): return n
	return null

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	user = "p5_game_" + str(Time.get_ticks_usec() % 100000)
	t0 = Time.get_ticks_msec()

func finish():
	for r in results: print("TEST ", r)
	var fails = 0
	for r in results: if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	print("USER ", user)
	quit(0 if fails == 0 else 1)

func _process(_d):
	var ms = Time.get_ticks_msec() - t0
	if Time.get_ticks_msec() > 60000: print("TEST TIMEOUT stage ", stage); finish(); return false
	match stage:
		0:
			if ms < 800: return false
			if not gm.DebugCloudUrl().begins_with("http://127.0.0.1"):
				print("TEST ABORT not the local server: ", gm.DebugCloudUrl()); quit(4); return false
			ok("schema_v4", gm.DebugSchemaVersion() == 4, str(gm.DebugSchemaVersion()))
			var expected = OS.get_environment("P5_DAILY")   # "date|seed|hero" from the server's /api/daily
			ok("daily_matches_server", gm.DebugDailyToday() == expected, gm.DebugDailyToday() + " vs " + expected)
			# Guest progress before signing in
			gm.DebugAddCounter("kills", 77)
			gm.DebugAddCounter("max_floor", 2)          # earns First Descent as a guest
			ok("guest_progress", gm.DebugHasAchievement("first_descent"))
			gm.DebugRegister(user, "Local-Test-Only-2")
			stage = 1; t0 = Time.get_ticks_msec()
		1:
			if not gm.DebugIsSignedIn():
				if ms > 8000: ok("signed_in", false); finish()
				return false
			ok("signed_in", true)
			ok("account_profile_fresh", not gm.DebugHasAchievement("first_descent") and gm.DebugCounter("kills") == 0)
			gm.DebugResolveGuestMerge(true)
			ok("guest_merged", gm.DebugHasAchievement("first_descent") and gm.DebugCounter("kills") == 77 and gm.DebugIsUnlocked("item:candle_ward"))
			stage = 2; t0 = Time.get_ticks_msec()
		2:
			if gm.DebugLastSync() == -1 and ms < 6000: return false
			ok("synced_to_cloud", gm.DebugLastSync() == 1, str(gm.DebugLastSync()))
			gm.StartDailyRun()
			stage = 3; t0 = Time.get_ticks_msec()
		3:
			if ms < 1600 or pl() == null: return false
			var exp = OS.get_environment("P5_DAILY").split("|")
			ok("daily_run_seed_and_hero", gm.DebugRunSeed() == exp[1] and gm.SelectedClass == ["Wanderer", "Bladesmith", "PyreAcolyte", "VowKeeper", "Mummer", "Stormcantor", "TitheWarden", "Sundered"].find(exp[2]),
				gm.DebugRunSeed() + " class=" + str(gm.SelectedClass))
			ok("daily_full_item_pool", gm.DebugItemAvailableThisRun("gargoyle_pup") and gm.DebugItemAvailableThisRun("sermon_bell"))
			gm.DebugAddCounter("dummy", 0)
			stage = 4; t0 = Time.get_ticks_msec()
		4:
			# Die: the run is recorded on today's Daily Rite board. The hero changes with the date, and wards or coins take the first blows
			if pl() != null and pl().DebugHealth() > 0 and ms < 15000:
				pl().DebugSetHealth(1)
				pl().TakeDamage(10)
				return false
			stage = 5; t0 = Time.get_ticks_msec()
		5:
			if ms < 4000: return false
			ok("daily_counter", gm.DebugCounter("daily_runs") == 1)
			finish()
	return false
