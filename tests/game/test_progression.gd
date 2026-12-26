extends SceneTree

# Phase 3: database migration, locked-by-default content, achievements from game events, unlocks
# that apply from the next run, wins/deaths/marks, persistence, unlock-all, the tester account.
const WANDERER := 0
const BLADESMITH := 1
const BURN := 2
var gm
var stage := 0
var t0 := 0
var results := []
var memo := {}

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func pl():
	for n in get_nodes_in_group("player"): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func spawn_fly(offset: Vector2):
	var f = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
	f.ChaseRange = 0.0
	rm().CurrentRoom.add_child(f)
	f.global_position = pl().global_position + offset
	return f

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	t0 = Time.get_ticks_msec()

func next_stage():
	stage += 1; t0 = Time.get_ticks_msec()

func ready_run(ms): return ms >= 1500 and pl() != null and rm() != null

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _process(_d):
	var ms = Time.get_ticks_msec() - t0
	if Time.get_ticks_msec() > 90000:
		print("TEST TIMEOUT at stage ", stage); finish(); return false
	match stage:
		0:
			if ms < 400: return false
			ok("content_valid", gm.DebugContentErrorCount() == 0)
			ok("schema_migrated_latest", gm.DebugSchemaVersion() == 3, str(gm.DebugSchemaVersion()))
			# Fresh profile: rewards start locked, the rest is open
			ok("fresh_locks", not gm.DebugIsUnlocked("char:pyre_acolyte") and not gm.DebugIsUnlocked("item:candle_ward")
				and not gm.DebugIsUnlocked("mode:hard") and gm.DebugIsUnlocked("item:veil_tear") and gm.DebugIsUnlocked("char:wanderer"))
			var draws = gm.DebugDrawSequence("99", 100, 3, 0.0)
			ok("locked_items_not_in_pool", not draws.contains("candle_ward") and not draws.contains("sermon_bell") and not draws.contains("gargoyle_pup")
				and draws.contains("veil_tear"))
			gm.SelectedClass = WANDERER
			gm.StartNewRun()
			next_stage()
		1:
			if not ready_run(ms): return false
			for e in get_nodes_in_group("enemies"): e.queue_free()
			# Kills count, burning kills count separately
			var a = spawn_fly(Vector2(200, 100)); a.TakeDamage(999.0, false)
			var b = spawn_fly(Vector2(-200, 100)); b.StatusManager.ApplyEffect(BURN, 3.0, 0.1); b.TakeDamage(999.0, false)
			ok("kill_counters", gm.DebugCounter("kills") == 2 and gm.DebugCounter("burning_kills") == 1,
				"kills=%d burning=%d" % [gm.DebugCounter("kills"), gm.DebugCounter("burning_kills")])
			# Relic pickups feed the codex and the distinct-relic counter
			pl().GrantRelic("veil_tear"); pl().GrantRelic("viper_fang"); pl().GrantRelic("veil_tear")
			ok("codex_distinct_relics", gm.DebugCounter("relics_distinct") == 2, str(gm.DebugCounter("relics_distinct")))
			# Reaching floor 2 earns First Descent → Candle Ward unlocked, but not in THIS run's pools
			gm.NextFloor()
			ok("first_descent_earned", gm.DebugHasAchievement("first_descent") and gm.DebugIsUnlocked("item:candle_ward"))
			ok("unlock_waits_for_next_run", not gm.DebugItemAvailableThisRun("candle_ward"))
			ok("run_earned_list", gm.DebugRunEarned().contains("first_descent"), gm.DebugRunEarned())
			# A cumulative counter crossing its target unlocks a hero
			gm.DebugAddCounter("burning_kills", 19)
			ok("kindling_unlocks_pyre", gm.DebugHasAchievement("kindling") and gm.DebugIsUnlocked("char:pyre_acolyte"))
			next_stage()
		2:
			if ms < 1200: return false
			gm.EndRun(false)   # a death
			ok("death_counted", gm.DebugCounter("deaths") == 1 and gm.DebugCounter("runs") == 1 and gm.DebugHasAchievement("death_is_a_door"))
			gm.SelectedClass = WANDERER
			gm.StartNewRun()
			next_stage()
		3:
			if not ready_run(ms): return false
			ok("unlock_in_next_run_pool", gm.DebugItemAvailableThisRun("candle_ward"))
			ok("still_locked_item_out", not gm.DebugItemAvailableThisRun("sermon_bell"))
			gm.EndRun(false)
			gm.SelectedClass = BLADESMITH
			gm.SelectedDifficulty = 0
			gm.StartNewRun()
			next_stage()
		4:
			if not ready_run(ms): return false
			gm.EndRun(true)   # a win with the Bladesmith on Normal
			ok("win_counters", gm.DebugCounter("wins") == 1 and gm.DebugCounter("wins_bladesmith") == 1)
			ok("win_unlocks_hard", gm.DebugHasAchievement("veil_piercer") and gm.DebugIsUnlocked("mode:hard") and not gm.DebugIsUnlocked("mode:nightmare"))
			ok("bladesmith_mark", gm.DebugHasAchievement("bladesmith_mark") and gm.DebugIsUnlocked("item:executioners_brand"))
			ok("completion_mark_normal", gm.DebugHasMark("bladesmith:Normal") and not gm.DebugHasMark("bladesmith:Hard"))
			# Everything survives a reload from the database
			gm.DebugReloadProfile()
			ok("persisted_after_reload", gm.DebugCounter("kills") == 2 and gm.DebugCounter("wins") == 1 and gm.DebugHasAchievement("kindling")
				and gm.DebugIsUnlocked("char:pyre_acolyte") and gm.DebugHasMark("bladesmith:Normal") and gm.DebugCounter("relics_distinct") == 2,
				"kills=%d wins=%d" % [gm.DebugCounter("kills"), gm.DebugCounter("wins")])
			# A Hard win awards the Hard and Normal marks and opens Nightmare
			gm.SelectedClass = WANDERER
			gm.SelectedDifficulty = 1
			gm.StartNewRun()
			next_stage()
		5:
			if not ready_run(ms): return false
			gm.EndRun(true)
			ok("hard_win_marks", gm.DebugHasMark("wanderer:Hard") and gm.DebugHasMark("wanderer:Normal") and gm.DebugIsUnlocked("mode:nightmare"))
			ok("wanderer_mark_item", gm.DebugIsUnlocked("item:hollow_comet"))
			# Demo profile switch
			gm.DebugUnlockAll()
			ok("unlock_all", gm.DebugIsUnlocked("char:mummer") and gm.DebugIsUnlocked("char:vow_keeper") and gm.DebugIsUnlocked("item:gargoyle_pup")
				and not gm.DebugHasAchievement("slayer"))
			gm.SelectedDifficulty = 0
			gm.DebugRegister("SomePlayer", "Local-Test-Only-3")   # no server in this suite: a local account
			next_stage()
		6:
			if not gm.DebugIsSignedIn() or ms < 500: return false
			ok("ordinary_account_starts_locked", not gm.DebugIsUnlocked("char:mummer") and not gm.DebugIsUnlocked("mode:hard"))
			gm.DebugRegister("netrlx", "Local-Test-Only-4")   # names ignore upper and lower case
			next_stage()
		7:
			if not gm.DebugIsUnlocked("char:mummer") and ms < 15000: return false
			var locked = []
			for id in ["char:pyre_acolyte", "char:vow_keeper", "char:mummer", "char:stormcantor", "char:tithe_warden", "char:sundered",
					"mode:hard", "mode:nightmare", "item:gargoyle_pup"]:
				if not gm.DebugIsUnlocked(id): locked.append(id)
			ok("tester_account_has_everything", locked.is_empty(), str(locked))
			ok("tester_account_earned_nothing", not gm.DebugHasAchievement("kindling") and gm.DebugCounter("wins") == 0)
			finish()
	return false
