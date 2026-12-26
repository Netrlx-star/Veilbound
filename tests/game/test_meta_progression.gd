extends SceneTree

# Meta-progression: Soul Ash, Reliquary (vestments, skins, seals, consecration), Trials,
# Daily Devotion and the Veilbound capstone (titles).
const WANDERER := 0
const BLADESMITH := 1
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

func snap(): return pl().DebugSnapshot()

func start(hero):
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.StartNewRun()

func ready_run(ms): return ms >= 1500 and pl() != null and rm() != null

func priced_in_room():
	var n = 0
	for c in rm().CurrentRoom.get_children():
		if "Price" in c and c.Price > 0: n += 1
	return n

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	t0 = Time.get_ticks_msec()

func next_stage():
	stage += 1; t0 = Time.get_ticks_msec()

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _process(_d):
	var ms = Time.get_ticks_msec() - t0
	if Time.get_ticks_msec() > 120000:
		print("TEST TIMEOUT at stage ", stage); finish(); return false
	match stage:
		0:
			if ms < 400: return false
			ok("content_valid", gm.DebugContentErrorCount() == 0)
			ok("ash_zero_fresh", gm.DebugAsh() == 0, str(gm.DebugAsh()))
			ok("trials_locked_fresh", not gm.DebugIsUnlocked("mode:trials"))
			ok("cannot_buy_poor", not gm.DebugBuy("vest", "wanderer_gambler", 15))
			start(WANDERER)
			next_stage()
		1:
			if not ready_run(ms): return false
			gm.CurrentFloor = 3
			gm.EndRun(false)   # loss on floor 3, Normal: 3*2 = 6 Ash (+5 per achievement earned)
			var run_ash = gm.DebugRunAsh()
			ok("run_ash_awarded", run_ash >= 6 and gm.DebugAsh() == run_ash, "run=%d bal=%d" % [run_ash, gm.DebugAsh()])
			memo["after_loss"] = gm.DebugAsh()
			gm.DebugAwardAsh(100)
			# Vestment purchase + equip
			ok("buy_vestment", gm.DebugBuy("vest", "wanderer_gambler", 15))
			ok("buy_twice_refused", not gm.DebugBuy("vest", "wanderer_gambler", 15))
			ok("ash_spent", gm.DebugAsh() == memo["after_loss"] + 100 - 15, str(gm.DebugAsh()))
			gm.DebugSetPref("vest_wanderer", 2)   # second Wanderer vestment = Gambler's Habit
			ok("vestment_selected", gm.DebugVestment("wanderer") == "wanderer_gambler", gm.DebugVestment("wanderer"))
			gm.DebugSetPref("vest_wanderer", 1)   # Pilgrim's Cowl not owned â†’ standard kit
			ok("unowned_vestment_ignored", gm.DebugVestment("wanderer") == "")
			gm.DebugSetPref("vest_wanderer", 2)
			# Skins: Spectral bought, Crimson needs a Hard mark
			gm.DebugSetPref("skin_wanderer", 1)
			ok("locked_skin_falls_back", gm.DebugSkin("wanderer") == "default")
			ok("buy_skin", gm.DebugBuy("skin", "spectral", 25))
			gm.DebugSetPref("skin_wanderer", 3)
			ok("skin_selected", gm.DebugSkin("wanderer") == "spectral")
			# Seals: max 5
			var sealed = 0
			for id in ["splinterglass", "hollow_comet", "witchfire_wick", "lucky_knucklebone", "stormglass_vial", "lantern_wisp"]:
				if gm.DebugToggleSeal(id): sealed += 1
			ok("seal_max_five", sealed == 5, str(sealed))
			ok("sealed_not_available", not gm.DebugItemAvailableThisRun("splinterglass"))
			gm.DebugToggleSeal("lucky_knucklebone")   # unseal the vestment's item (sealing it is allowed, it's just given)
			# Consecration: a locked item becomes available
			ok("drum_locked", not gm.DebugIsUnlocked("item:ossuary_drum"))
			ok("consecrate", gm.DebugConsecrate("ossuary_drum") and gm.DebugIsUnlocked("item:ossuary_drum"))
			ok("consecrate_twice_refused", not gm.DebugConsecrate("ossuary_drum"))
			memo["bal"] = gm.DebugAsh()
			start(WANDERER)
			next_stage()
		2:
			if not ready_run(ms): return false
			var s = snap()
			ok("vestment_kit_item", "lucky_knucklebone" in s["relics"], str(s["relics"]))
			ok("vestment_no_key", s["keys"] == 0, "keys=%d" % s["keys"])
			ok("sealed_out_of_pool_this_run", not gm.DebugItemAvailableThisRun("splinterglass"))
			ok("consecrated_in_pool_this_run", gm.DebugItemAvailableThisRun("ossuary_drum"))
			gm.EndRun(false)
			# Daily Rite ignores vestments and seals
			gm.StartDailyRun()
			next_stage()
		3:
			if not ready_run(ms): return false
			var s = snap()
			ok("daily_ignores_vestment", not ("lucky_knucklebone" in s["relics"]) or s["hero"] != "wanderer", str(s["relics"]))
			ok("daily_ignores_seals", gm.DebugItemAvailableThisRun("splinterglass"))
			gm.EndRun(false)
			ok("daily_devotion_title", gm.DebugHasAchievement("daily_devotion") and gm.DebugBestTitle() == "Devoted", gm.DebugBestTitle())
			# Trials need a win (test_goals)
			gm.DebugUnlockAll()
			ok("trials_unlocked", gm.DebugIsUnlocked("mode:trials"))
			gm.SelectedClass = 0   # not the Daily hero, who changes every day
			gm.DebugStartTrial("glass_pilgrimage")
			next_stage()
		4:
			if not ready_run(ms): return false
			var s = snap()
			ok("trial_active", gm.DebugTrial() == "glass_pilgrimage")
			ok("glass_one_heart", s["max_hp"] == 2, str(s["max_hp"]))
			ok("glass_double_damage", s["damage"] >= 6.0, str(s["damage"]))
			ok("trial_ignores_vestment", not ("lucky_knucklebone" in s["relics"]), str(s["relics"]))
			memo["bal"] = gm.DebugAsh()
			gm.EndRun(true)
			ok("trial_first_win_bonus", gm.DebugRunAsh() >= 10 + 15 and gm.DebugCounter("trial_glass_pilgrimage") == 1, "run=%d" % gm.DebugRunAsh())
			gm.DebugStartTrial("oath_of_steel")
			next_stage()
		5:
			if not ready_run(ms): return false
			ok("oath_forces_bladesmith", snap()["hero"] == "bladesmith", snap()["hero"])
			Input.action_press("dash")
			next_stage()
		6:
			if ms < 100: return false
			Input.action_release("dash")
			ok("oath_no_dash", not snap()["dashing"])
			gm.EndRun(false)
			gm.DebugStartTrial("paupers_road")
			next_stage()
		7:
			if not ready_run(ms): return false
			for e in get_nodes_in_group("enemies"): e.queue_free()
			ok("paupers_has_shop_room", rm().TeleportToRoomType(4))
			next_stage()
		8:
			if ms < 700: return false
			ok("paupers_no_wares", rm().DebugMapState().ends_with("|4") and priced_in_room() == 0, rm().DebugMapState() + " priced=%d" % priced_in_room())
			gm.EndRun(false)
			gm.DebugStartTrial("ember_rite")
			next_stage()
		9:
			if not ready_run(ms): return false
			var r = snap()["relics"]
			ok("ember_rite_items", "solar_core" in r and "ember_covenant" in r, str(r))
			gm.EndRun(false)
			gm.DebugStartTrial("bloodtide")
			next_stage()
		10:
			if not ready_run(ms): return false
			ok("bloodtide_trial", gm.DebugTrial() == "bloodtide")
			gm.EndRun(false)
			# A normal run afterwards is not a Trial; Ash persists across a reload
			memo["bal"] = gm.DebugAsh()
			gm.DebugReloadProfile()
			ok("ash_persists", gm.DebugAsh() == memo["bal"] and gm.DebugSkin("wanderer") == "spectral", str(gm.DebugAsh()))
			start(WANDERER)
			next_stage()
		11:
			if not ready_run(ms): return false
			ok("normal_run_no_trial", gm.DebugTrial() == "")
			gm.EndRun(false)
			memo["hero"] = 0
			start(0)
			next_stage()
		12:
			# A Normal win with every hero earns the Veilbound capstone and its title
			if not ready_run(ms): return false
			gm.EndRun(true)
			memo["hero"] += 1
			if memo["hero"] < 8:
				start(memo["hero"]); t0 = Time.get_ticks_msec(); return false
			ok("veilbound_capstone", gm.DebugHasAchievement("veilbound") and gm.DebugCounter("normal_marks") == 8, str(gm.DebugCounter("normal_marks")))
			# DebugUnlockAll above gave every title, so the hardest one is worn (test_goals checks each title)
			ok("best_title_worn", gm.DebugBestTitle() == "Unbowed", gm.DebugBestTitle())
			finish()
	return false
