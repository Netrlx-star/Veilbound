extends SceneTree

# Phase 0: content validation, hero definitions, item ids + save v3 (and v2 compatibility), game events.
const SAVE := "user://veilbound_run_guest.json"
const BLADESMITH := 1
var gm
var stage := 0
var t0 := 0
var results := []

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func pl():
	for n in get_nodes_in_group("player"): return n
	return null

func ev(n): return gm.DebugEventCount(n)

func rx(text, pattern, repl):
	var re = RegEx.new(); re.compile(pattern)
	return re.sub(text, repl, true)

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	t0 = Time.get_ticks_msec()

func next_stage():
	stage += 1; t0 = Time.get_ticks_msec()

func _process(_d):
	var ms = Time.get_ticks_msec() - t0
	if Time.get_ticks_msec() > 60000:
		for r in results: print("TEST ", r)
		print("TEST TIMEOUT at stage ", stage); quit(2); return false
	match stage:
		0:
			if ms < 300: return false
			ok("content_valid", gm.DebugContentErrorCount() == 0)
			gm.SelectedClass = BLADESMITH
			gm.StartNewRun()
			next_stage()
		1:
			if ms < 1500: return false
			var p = pl()
			if p == null: return false
			var s = p.DebugSnapshot()
			ok("hero_bladesmith_stats", s["max_hp"] == 8 and is_equal_approx(s["damage"], 6.5) and is_equal_approx(s["speed"], 215.0), str(s))
			ok("hero_def", s["hero"] == "bladesmith" and s["attack"] == 1)
			ok("event_run_started", ev("RunStarted") == 1, str(ev("RunStarted")))
			# Relics by id AND by old display name both work; the pair completes a synergy
			ok("grant_by_id", p.GrantRelic("viper_fang"))
			ok("grant_by_name", p.GrantRelic("Solar Core"))
			ok("synergy_by_ids", p.HasSynergy("caustic_flame"))
			ok("events_relic_synergy", ev("RelicAcquired") == 2 and ev("SynergyActivated") == 1, "relic=%d syn=%d" % [ev("RelicAcquired"), ev("SynergyActivated")])
			ok("grant_active_by_id", p.GrantActiveItem("astral_burst", 1))
			ok("event_active", ev("ActiveItemAcquired") == 1, str(ev("ActiveItemAcquired")))
			# Damage and kills
			p.TakeDamage(1)
			ok("event_damaged", ev("PlayerDamaged") == 1, str(ev("PlayerDamaged")))
			var fly = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
			fly.ChaseRange = 0.0
			current_scene.add_child(fly)
			fly.global_position = p.global_position + Vector2(300, -150)
			fly.TakeDamage(999.0, false)
			ok("event_enemy_killed", ev("EnemyKilled") >= 1, str(ev("EnemyKilled")))
			ok("event_room_entered", ev("RoomEntered") >= 1, str(ev("RoomEntered")))
			gm.ReturnToMenu()   # saves the run
			next_stage()
		2:
			if ms < 1200: return false
			var f = FileAccess.open(SAVE, FileAccess.READ)
			ok("save_exists", f != null)
			if f:
				var d = JSON.parse_string(f.get_as_text())
				ok("save_v3", int(d["Version"]) == 3, str(d["Version"]))
				ok("save_relic_ids", d["RelicIds"] == ["viper_fang", "solar_core"], str(d["RelicIds"]))
				ok("save_active_id", d["ActiveItemId"] == "astral_burst", str(d["ActiveItemId"]))
				ok("save_names_kept", d["RelicNames"] == ["Viper Fang", "Solar Core"], str(d["RelicNames"]))
				ok("save_class", d["PlayerClass"] == "Bladesmith", str(d["PlayerClass"]))
				f.close()
			gm.ContinueSavedRun()
			next_stage()
		3:
			if ms < 1500: return false
			var p = pl()
			if p == null: return false
			var s = p.DebugSnapshot()
			ok("v3_restore", s["relics"] == ["viper_fang", "solar_core"] and p.HasSynergy("caustic_flame") and s["active"] == "astral_burst", str(s))
			ok("v3_restore_hero", s["hero"] == "bladesmith" and s["max_hp"] == 8)
			ok("event_run_continued", ev("RunStarted") == 2, str(ev("RunStarted")))
			gm.ReturnToMenu()
			next_stage()
		4:
			if ms < 1200: return false
			# Rewrite the save as an OLD (v2) file: names only, no ids. It must still load.
			# (edited as text: a JSON round-trip in GDScript would turn ints into floats)
			var f = FileAccess.open(SAVE, FileAccess.READ)
			var txt = f.get_as_text(); f.close()
			txt = rx(txt, '"Version":\\s*\\d+', '"Version": 2')
			txt = rx(txt, '"RelicIds":\\s*\\[[^\\]]*\\],?', '')
			txt = rx(txt, '"ActiveItemId":\\s*"[^"]*",?', '')
			txt = rx(txt, '"RelicNames":\\s*\\[[^\\]]*\\]', '"RelicNames": ["Death Scythe", "Rubber Core", "Not A Relic"]')
			txt = rx(txt, '"SynergyIds":\\s*\\[[^\\]]*\\]', '"SynergyIds": ["reaper_ricochet"]')
			txt = rx(txt, '"ActiveItemName":\\s*"[^"]*"', '"ActiveItemName": "Hourglass of Time"')
			txt = rx(txt, ',(\\s*)\\}\\s*$', '$1}')
			ok("v2_file_has_no_ids", not txt.contains("RelicIds") and not txt.contains("ActiveItemId"))
			var w = FileAccess.open(SAVE, FileAccess.WRITE); w.store_string(txt); w.close()
			gm.ContinueSavedRun()
			next_stage()
		5:
			if ms < 1500: return false
			var p = pl()
			if p == null: return false
			var s = p.DebugSnapshot()
			ok("v2_compat_restore", s["relics"] == ["death_scythe", "rubber_core"] and p.HasSynergy("reaper_ricochet") and s["active"] == "hourglass_of_time", str(s))
			gm.EndRun(false)
			ok("event_run_ended", ev("RunEnded") == 1, str(ev("RunEnded")))
			var fails = 0
			for r in results:
				print("TEST ", r)
				if r.begins_with("FAIL"): fails += 1
			print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
			quit(0 if fails == 0 else 1)
	return false
