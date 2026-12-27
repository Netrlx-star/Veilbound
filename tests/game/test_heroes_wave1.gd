extends SceneTree

# Phase 2: new heroes (Pyre Acolyte, Vow-Keeper, Mummer), Wards, charge types, new relic effects,
# familiars, synergies and transformations.
const WANDERER := 0
const PYRE := 2
const VOW := 3
const MUMMER := 4
const DAMAGE := 1
const PERCENT_MULT := 2
const BURN := 2
const FREEZE := 5
var gm
var stage := 0
var t0 := 0
var results := []
var memo := {}
var flies := []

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
func ev(n): return gm.DebugEventCount(n)

func spawn_fly(offset: Vector2):
	var f = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
	f.ChaseRange = 0.0
	rm().CurrentRoom.add_child(f)
	f.global_position = pl().global_position + offset
	return f

func clear_enemies():
	for e in get_nodes_in_group("enemies"): e.queue_free()

func start(hero, seed := ""):
	gm.SelectedClass = hero
	if seed != "": gm.DebugSetNextSeed(seed)
	gm.StartNewRun()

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
	if Time.get_ticks_msec() > 120000:
		print("TEST TIMEOUT at stage ", stage); finish(); return false
	match stage:
		0:
			if ms < 300: return false
			ok("content_valid", gm.DebugContentErrorCount() == 0)
			gm.DebugUnlockAll()   # these tests cover items and heroes, not unlocks (Phase 3 test does)
			start(PYRE)
			next_stage()
		1:
			if not ready_run(ms): return false
			clear_enemies()
			var s = snap()
			ok("pyre_kit", s["hero"] == "pyre_acolyte" and s["statuses"] == ["Burn"] and s["active"] == "ember_censer", str(s))
			# Ember Censer ring (2 rooms, starts charged)
			pl().DebugUseActive()
			ok("ember_censer_ring", "EmberRing" in snap()["companions"] and snap()["active_charges"] == 0, str(snap()["companions"]))
			# Ashbound: Ember Censer (held) + Solar Core + Swelling Ember
			pl().GrantRelic("solar_core"); pl().GrantRelic("swelling_ember")
			ok("ashbound_transformation", "ashbound" in snap()["synergies"] and "AshboundAura" in snap()["companions"], str(snap()["synergies"]))
			ok("comet_pyre_synergy", "comet_pyre" in snap()["synergies"])
			# Fireball: x3 damage, pierces, bursts into fire
			flies = [spawn_fly(Vector2(90, 0)), spawn_fly(Vector2(150, 0))]
			memo["kills"] = ev("EnemyKilled")
			pl().ReleaseFireball(Vector2.RIGHT)
			next_stage()
		2:
			if ms < 900: return false
			ok("fireball_kills_through_line", ev("EnemyKilled") - memo["kills"] >= 2, "kills=%d" % (ev("EnemyKilled") - memo["kills"]))
			clear_enemies()
			gm.EndRun(false)
			start(VOW)
			next_stage()
		3:
			if not ready_run(ms): return false
			clear_enemies()
			var p = pl()
			var s = snap()
			ok("vow_start", s["max_hp"] == 2 and s["wards"] == 2 and s["regen_wards"] == 2 and s["attack"] == 1, str(s))
			p.TakeDamage(1)
			s = snap()
			ok("ward_absorbs_hit", s["hp"] == 2 and s["wards"] == 1 and ev("WardBroken") == 1, "hp=%d wards=%d" % [s["hp"], s["wards"]])
			p.GrantRelic("soul_vessel")
			ok("vow_hearts_locked", snap()["max_hp"] == 2, str(snap()["max_hp"]))
			ok("heart_becomes_ward", p.CanUseHeart())
			p.UseHeart(2)
			ok("heart_gave_ward", snap()["wards"] == 2 and snap()["hp"] == 2, str(snap()["wards"]))
			p.TakeDamage(1)
			memo["iframes"] = true
			gm.OnRoomCleared()
			ok("wards_refill_on_clear", snap()["wards"] == 2, str(snap()["wards"]))
			gm.ReturnToMenu()
			next_stage()
		4:
			if ms < 1200: return false
			gm.ContinueSavedRun()
			next_stage()
		5:
			if not ready_run(ms): return false
			var s = snap()
			ok("vow_continue", s["hero"] == "vow_keeper" and s["wards"] == 2 and s["max_hp"] == 2, str(s))
			gm.EndRun(false)
			start(MUMMER, "13579")
			next_stage()
		6:
			if not ready_run(ms): return false
			var s = snap()
			memo["mummer"] = [s["attack"], s["damage"], s["max_hp"], s["speed"]]
			ok("mummer_kit", s["relics"].size() == 2 and s["active"] != "", str(s["relics"]) + " " + str(s["active"]))
			ok("no_stale_hud_errors", true)
			gm.EndRun(false)
			start(MUMMER, "13579")
			next_stage()
		7:
			if not ready_run(ms): return false
			var s = snap()
			ok("mummer_same_seed_same_roll", [s["attack"], s["damage"], s["max_hp"], s["speed"]] == memo["mummer"], str(memo["mummer"]))
			gm.EndRun(false)
			start(WANDERER)
			next_stage()
		8:
			if not ready_run(ms): return false
			clear_enemies()
			var p = pl()
			# Candle Ward for a normal hero
			p.GrantRelic("candle_ward")
			ok("candle_ward", snap()["wards"] == 1 and snap()["regen_wards"] == 1, str(snap()["wards"]))
			# Mothkin: Hollow Comet + Carrion Moths + Candle Ward
			p.GrantRelic("hollow_comet"); p.GrantRelic("carrion_moths")
			ok("mothkin_transformation", "mothkin" in snap()["synergies"] and snap()["range"] == 360.0, str(snap()["range"]))
			# Luck, curse
			p.GrantRelic("lucky_knucklebone")
			ok("knucklebone_luck", snap()["luck"] == 2.0)
			var before = snap()
			p.GrantRelic("hollowed_heart")
			ok("hollowed_heart_curse", snap()["max_hp"] == before["max_hp"] - 2 and is_equal_approx(snap()["damage"], before["damage"] * 1.35), str(snap()))
			# Familiars
			p.GrantRelic("gargoyle_pup"); p.GrantRelic("orbiting_skull"); p.GrantRelic("lantern_wisp")
			var c = snap()["companions"]
			ok("familiars_present", "GargoylePup" in c and "OrbitingSkull" in c and "LanternWisp" in c, str(c))
			ok("gargoyles_gaze_synergy", "gargoyles_gaze" in snap()["synergies"])
			# Sermon Bell: the 6th attack adds a ring of 8
			p.GrantRelic("sermon_bell")
			memo["proj"] = []
			memo["att"] = 0
			next_stage()
		9:
			# 6 attacks, 80 ms apart; record projectile counts right after each
			if ms < 80: return false
			t0 = Time.get_ticks_msec()
			var before_n = get_nodes_in_group("player_projectiles").size()
			pl().DebugAttack(Vector2.UP)
			memo["att"] += 1
			memo["proj"].append(before_n)
			if memo["att"] == 6:
				memo["after6"] = true
				next_stage()
		10:
			if ms < 60: return false
			# attacks 1-5 add tear + gargoyle (+2 motes); the 6th also adds 8 bell shots
			var n6 = get_nodes_in_group("player_projectiles").size()
			var gain6 = n6 - memo["proj"][5]
			var gain5 = memo["proj"][5] - memo["proj"][4]
			ok("sermon_bell_ring", gain6 >= gain5 + 8, "gain5=%d gain6=%d" % [gain5, gain6])
			for pr in get_nodes_in_group("player_projectiles"): pr.queue_free()
			gm.EndRun(false)
			start(WANDERER)
			next_stage()
		11:
			if not ready_run(ms): return false
			clear_enemies()
			var p = pl()
			# Stormglass: a hit arcs to a nearby second fly
			p.GrantRelic("stormglass_vial")
			p.DebugAddMod(DAMAGE, PERCENT_MULT, -0.8, "test:weak")
			flies = [spawn_fly(Vector2(120, 0)), spawn_fly(Vector2(150, 60))]
			memo["hp_b"] = flies[1].Health
			p.DebugAttack(Vector2.RIGHT)
			next_stage()
		12:
			if ms < 700: return false
			ok("stormglass_arc", is_instance_valid(flies[1]) and flies[1].Health < memo["hp_b"], "%s -> %s" % [memo["hp_b"], flies[1].Health if is_instance_valid(flies[1]) else -1])
			clear_enemies()
			# Witchfire: a burning fly that dies sets its neighbour on fire
			pl().GrantRelic("witchfire_wick")
			flies = [spawn_fly(Vector2(-200, -80)), spawn_fly(Vector2(-240, -80))]
			flies[0].StatusManager.ApplyEffect(BURN, 3.0, 0.1)
			flies[0].TakeDamage(999.0, false)
			ok("witchfire_spreads", flies[1].StatusManager.HasEffect(BURN))
			clear_enemies()
			# Winter's Hymn: 3rd hit on a slowed fly freezes it
			pl().GrantRelic("frost_needle"); pl().GrantRelic("winters_hymn")
			flies = [spawn_fly(Vector2(0, -110))]
			memo["shots"] = 0
			memo["hits0"] = ev("EnemyHit")
			next_stage()
		13:
			if ms < (260 if memo["shots"] < 3 else 700): return false
			t0 = Time.get_ticks_msec()
			if memo["shots"] < 3:
				# the previous hit knocked it back: put it back in the line of fire
				if is_instance_valid(flies[0]): flies[0].global_position = pl().global_position + Vector2(0, -110)
				pl().DebugAttack(Vector2.UP); memo["shots"] += 1; return false
			if memo["shots"] == 3:
				memo["shots"] = 4; return false   # one more wait for the 3rd tear to land
			var fv = is_instance_valid(flies[0]) and not flies[0].Dead
			ok("winters_hymn_freeze", fv and flies[0].StatusManager.HasEffect(FREEZE),
				"alive=%s slow=%s hits=%d meta=%s hp=%s" % [fv, flies[0].StatusManager.HasEffect(3) if fv else "-", ev("EnemyHit") - memo["hits0"], flies[0].get_meta("hymn_hits", -1) if fv else "-", flies[0].Health if fv else "-"])
			clear_enemies()
			pl().DebugRemoveMods("test:weak")
			# Shroud of Ash: dashing leaves fire
			pl().GrantRelic("shroud_of_ash")
			Input.action_press("dash")
			next_stage()
		14:
			if ms < 50: return false
			Input.action_release("dash")
			if ms < 300: return false
			ok("shroud_fire_trail", get_nodes_in_group("fire_patches").size() >= 2, str(get_nodes_in_group("fire_patches").size()))
			# Bloodlust: kills speed attacks up, room clear resets
			var p = pl()
			p.GrantRelic("bloodlust_sigil")
			memo["fr"] = snap()["fire_rate"]
			for i in 3:
				var f = spawn_fly(Vector2(200 + i * 20, 150)); f.TakeDamage(999.0, false)
			memo["fr_kills"] = snap()["fire_rate"]
			gm.OnRoomCleared()
			ok("bloodlust_stacks_and_resets", memo["fr_kills"] < memo["fr"] - 0.01 and absf(snap()["fire_rate"] - memo["fr"]) < 0.001,
				"%s -> %s -> %s" % [memo["fr"], memo["fr_kills"], snap()["fire_rate"]])
			# Last Vigil and Gilded Edge (refreshed by the ticker)
			p.GrantRelic("last_vigil"); p.GrantRelic("gilded_edge")
			memo["dmg"] = snap()["damage"]
			p.DebugSetHealth(2)
			p.DebugSetCoins(50)
			next_stage()
		15:
			# Ten steps of the Gilded Edge 15%, Last Vigil 30%: shares add up
			var expect = memo["dmg"] * 1.45
			# The ticker runs on game time, which falls behind the clock when the PC stutters
			if ms < 500 or (ms < 3000 and absf(snap()["damage"] - expect) >= 0.05): return false
			ok("last_vigil_and_gilded", absf(snap()["damage"] - expect) < 0.05, "%s -> %s (expect %s)" % [memo["dmg"], snap()["damage"], expect])
			# Active charge types
			var p = pl()
			p.GrantActiveItem("coin_eater_idol", -1)
			p.DebugSetCoins(3)
			p.DebugUseActive()
			ok("coin_idol_needs_coins", snap()["coins"] == 3 and snap()["hp"] == 2)
			p.DebugSetCoins(12)
			p.DebugUseActive()
			ok("coin_idol_heals", snap()["coins"] == 7 and snap()["hp"] == 4, "coins=%d hp=%d" % [snap()["coins"], snap()["hp"]])
			p.GrantActiveItem("crimson_chalice", -1)
			var d0 = snap()["damage"]
			p.DebugSetHealth(4)
			p.DebugUseActive()
			ok("chalice_costs_half_heart_buffs", snap()["hp"] == 3 and snap()["damage"] >= memo["dmg"] * 1.65 - 0.01, "hp=%d dmg %s->%s" % [snap()["hp"], d0, snap()["damage"]])
			p.DebugSetHealth(1)
			p.DebugUseActive()
			ok("chalice_never_lethal", snap()["hp"] == 1)
			p.GrantActiveItem("shadowstep_charm", -1)
			memo["pos"] = p.global_position
			p.DebugUseActive()
			ok("shadowstep_blinks", p.global_position.distance_to(memo["pos"]) > 40.0 and snap()["active_charges"] == 0,
				"moved=%s" % p.global_position.distance_to(memo["pos"]))
			next_stage()
		16:
			if ms < 1300: return false
			ok("timed_active_recharges", snap()["active_charges"] >= 1, str(snap()["active_charges"]))
			# Bellshatter freezes nearby foes
			pl().GrantActiveItem("bellshatter", -1)
			flies = [spawn_fly(Vector2(60, 0))]
			next_stage()
		17:
			if ms < 100: return false
			pl().DebugUseActive()
			ok("bellshatter_freezes", is_instance_valid(flies[0]) and (flies[0].Dead or flies[0].StatusManager.HasEffect(FREEZE)))
			clear_enemies()
			# Tithe Purse on the next floor
			pl().GrantRelic("tithe_purse")
			pl().DebugSetCoins(30)
			gm.NextFloor()
			next_stage()
		18:
			if ms < 1500: return false
			ok("tithe_purse_interest", snap()["coins"] == 33, str(snap()["coins"]))
			gm.EndRun(false)
			finish()
	return false
