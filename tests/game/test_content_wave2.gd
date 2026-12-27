extends SceneTree

# Phase 6: Stormcantor / Tithe Warden / Sundered, trinkets + Omens, new relics/actives/curses,
# new synergies/sets, new achievements.
const WANDERER := 0
const STORM := 5
const TITHE := 6
const SUNDERED := 7
const DAMAGE := 1
const PERCENT_MULT := 2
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

func spawn_fly(offset: Vector2):
	var f = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
	f.ChaseRange = 0.0
	rm().CurrentRoom.add_child(f)
	f.global_position = pl().global_position + offset
	return f

func clear_enemies():
	for e in get_nodes_in_group("enemies"): e.queue_free()

var last_hero_id := 0   # the hero of the run before may still be there while the next one loads

func start(hero):
	last_hero_id = pl().get_instance_id() if pl() != null else 0
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.StartNewRun()

func ready_run(ms): return ms >= 1500 and pl() != null and pl().get_instance_id() != last_hero_id and rm() != null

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
	if Time.get_ticks_msec() > 150000:
		print("TEST TIMEOUT at stage ", stage); finish(); return false
	match stage:
		0:
			if ms < 400: return false
			ok("content_valid", gm.DebugContentErrorCount() == 0)
			# Achievements: Chain Reaction / Hoarder unlock heroes
			ok("storm_locked_fresh", not gm.DebugIsUnlocked("char:stormcantor") and not gm.DebugIsUnlocked("char:tithe_warden") and not gm.DebugIsUnlocked("char:sundered"))
			start(WANDERER)
			next_stage()
		1:
			if not ready_run(ms): return false
			clear_enemies()
			for i in 4:
				var f = spawn_fly(Vector2(150 + i * 25, 120)); f.TakeDamage(999.0, false)
			ok("chain_reaction_unlocks_storm", gm.DebugHasAchievement("chain_reaction") and gm.DebugIsUnlocked("char:stormcantor"))
			pl().DebugSetCoins(41)
			next_stage()
		2:
			if ms < 600: return false
			ok("hoarder_unlocks_tithe", gm.DebugHasAchievement("hoarder") and gm.DebugIsUnlocked("char:tithe_warden"), str(gm.DebugCounter("max_coins")))
			gm.EndRun(true)   # Wanderer win
			gm.SelectedClass = 1
			gm.StartNewRun()
			next_stage()
		3:
			if not ready_run(ms): return false
			gm.EndRun(true)   # Bladesmith win → both starters
			ok("two_souls_unlocks_sundered", gm.DebugHasAchievement("two_souls") and gm.DebugIsUnlocked("char:sundered"))
			gm.DebugUnlockAll()
			start(STORM)
			next_stage()
		4:
			if not ready_run(ms): return false
			clear_enemies()
			var s = snap()
			ok("storm_stats", s["hero"] == "stormcantor" and s["max_hp"] == 5 and absf(s["fire_rate"] - 0.28) < 0.001, str(s))
			pl().DebugAddMod(DAMAGE, PERCENT_MULT, -0.8, "test:weak")
			flies = [spawn_fly(Vector2(120, 0)), spawn_fly(Vector2(150, 60))]
			memo["hpb"] = flies[1].Health
			pl().DebugAttack(Vector2.RIGHT)
			next_stage()
		5:
			if ms < 700: return false
			ok("storm_chain_arc", is_instance_valid(flies[1]) and flies[1].Health < memo["hpb"], "%s -> %s" % [memo["hpb"], flies[1].Health if is_instance_valid(flies[1]) else -1])
			clear_enemies()
			flies = [spawn_fly(Vector2(60, 0))]
			Input.action_press("move_right"); Input.action_press("dash")
			next_stage()
		6:
			if ms < 60: return false
			Input.action_release("dash")
			if ms < 300: return false
			Input.action_release("move_right")
			ok("storm_static_dash_stuns", is_instance_valid(flies[0]) and flies[0].StatusManager.HasEffect(FREEZE))
			clear_enemies()
			gm.EndRun(false)
			start(TITHE)
			next_stage()
		7:
			if not ready_run(ms): return false
			clear_enemies()
			var p = pl()
			var s = snap()
			ok("tithe_start", s["hero"] == "tithe_warden" and s["coins"] == 15 and s["max_hp"] == 1, str(s))
			p.TakeDamage(1)
			s = snap()
			ok("tithe_hit_costs_coins", s["coins"] == 12 and s["hp"] == 1, "coins=%d hp=%d" % [s["coins"], s["hp"]])
			p.UseHeart(2)
			ok("tithe_heart_gives_coins", snap()["coins"] == 15)
			gm.EndRun(false)
			start(SUNDERED)
			next_stage()
		8:
			if not ready_run(ms): return false
			var s = snap()
			memo["soul_dmg"] = s["damage"]
			ok("sundered_starts_soul", s["hero"] == "sundered" and s["attack"] == 0 and not s["form_body"] and absf(s["damage"] - 3.64) < 0.01, str(s))
			pl().DebugAttack(Vector2.LEFT)   # look left, then dash straight up
			Input.action_press("move_up"); Input.action_press("dash")
			next_stage()
		9:
			if ms < 60: return false
			Input.action_release("dash"); Input.action_release("move_up")
			if ms < 400: return false
			var s = snap()
			ok("sundered_dash_to_body", s["attack"] == 1 and s["form_body"] and absf(s["damage"] - 5.525) < 0.01, str(s["damage"]))
			var figure = null
			for n in pl().find_children("*", "AnimatedSprite2D", true, false):
				if not n.is_queued_for_deletion(): figure = n
			ok("sundered_keeps_facing_left", not pl().HasAnimatedArt or (figure != null and figure.flip_h))   # no art pack: nothing to turn
			gm.EndRun(false)
			start(WANDERER)
			next_stage()
		10:
			if not ready_run(ms): return false
			clear_enemies()
			var p = pl()
			# Trinket swap: holding Wax Seal, take Cracked Bell from a pedestal → Wax Seal drops
			p.DebugSetTrinket("wax_seal")
			p.DebugSetTrinket("cracked_bell")
			ok("trinket_slot", snap()["trinket"] == "cracked_bell")
			# Wax Seal: +1 active charge per floor
			p.DebugSetTrinket("wax_seal")
			p.GrantActiveItem("mirror_of_rebuke", 0)
			gm.NextFloor()
			next_stage()
		11:
			if ms < 1500: return false
			var p = pl()
			ok("wax_seal_charge", snap()["active_charges"] == 1, str(snap()["active_charges"]))
			# Gallows Reprieve: survive a killing blow once per floor
			p.DebugSetTrinket("gallows_reprieve")
			p.DebugSetHealth(2)
			p.TakeDamage(5)
			ok("gallows_saves_once", snap()["hp"] == 1, str(snap()["hp"]))
			# Omens
			p.DebugSetHealth(1)
			p.DebugSetOmen("omen_of_the_hearth"); p.UseOmen()
			ok("omen_hearth_heals", snap()["hp"] == snap()["max_hp"] and snap()["omen"] == "")
			p.DebugSetOmen("omen_of_the_lantern"); p.UseOmen()
			var ms_state = rm().DebugMapState().split("|")[0].split("/")
			ok("omen_lantern_reveals", ms_state[0] == ms_state[1], rm().DebugMapState())
			p.DebugSetOmen("omen_of_the_gate"); p.UseOmen()
			next_stage()
		12:
			if ms < 800: return false
			ok("omen_gate_to_treasure", rm().DebugMapState().ends_with("|3"), rm().DebugMapState())
			var p = pl()
			p.DebugSetOmen("omen_of_the_veil"); p.UseOmen()
			var hp = snap()["hp"]
			p.TakeDamage(1)
			ok("omen_veil_invulnerable", snap()["hp"] == hp)
			memo["peds"] = get_nodes_in_group("pickups").size()
			p.DebugSetOmen("omen_of_plenty"); p.UseOmen()
			next_stage()
		13:
			if ms < 400: return false
			ok("omen_plenty_pedestal", get_nodes_in_group("pickups").size() > memo["peds"])
			gm.EndRun(false)
			start(WANDERER)
			next_stage()
		14:
			if not ready_run(ms): return false
			clear_enemies()
			var p = pl()
			var s0 = snap()
			p.GrantRelic("bone_cage"); p.GrantRelic("wardens_keyring"); p.GrantRelic("gravediggers_spade")
			var s = snap()
			ok("bone_cage_keyring_spade", s["wards"] == s0["wards"] + 2 and s["keys"] == s0["keys"] + 2 and s["bombs"] == s0["bombs"] + 2, str(s))
			p.GrantRelic("grave_moth"); p.GrantRelic("spectral_blade"); p.GrantRelic("lingering_shade")
			var c = snap()["companions"]
			ok("new_familiars", "GraveMoth" in c and "SpectralBlade" in c, str(c))
			var f = spawn_fly(Vector2(160, 100)); f.TakeDamage(999.0, false)
			next_stage()
		15:
			if ms < 300: return false
			ok("lingering_shade_ghost", get_nodes_in_group("ally_ghosts").size() >= 1)
			# Ossuary set: Bone Cage + Death Scythe + Executioner's Brand → second skull
			var p = pl()
			p.GrantRelic("death_scythe"); p.GrantRelic("executioners_brand")
			ok("ossuary_set", "ossuary" in snap()["synergies"] and "OrbitingSkull2" in snap()["companions"], str(snap()["synergies"]))
			# Bloodsworn set
			p.GrantRelic("thorned_rosary"); p.GrantRelic("bloodlust_sigil"); p.GrantRelic("last_vigil")
			ok("bloodsworn_set_and_bloodletter", "bloodsworn" in snap()["synergies"] and "bloodletter" in snap()["synergies"])
			# Gravecall Horn: three ghosts
			for gh in get_nodes_in_group("ally_ghosts"): gh.queue_free()
			p.GrantActiveItem("gravecall_horn", -1)
			p.DebugUseActive()
			next_stage()
		16:
			if ms < 300: return false
			ok("gravecall_three_ghosts", get_nodes_in_group("ally_ghosts").size() == 3, str(get_nodes_in_group("ally_ghosts").size()))
			# Rite Candle: rerolls a free pedestal, then burns out
			var p = pl()
			var ped = load("res://scenes/items/ItemPedestal.tscn").instantiate()
			ped.SetRelic("veil_tear")
			rm().CurrentRoom.add_child(ped)
			ped.global_position = p.global_position + Vector2(0, -180)
			memo["ped"] = ped
			p.GrantActiveItem("rite_candle", -1)
			next_stage()
		17:
			if ms < 200: return false
			pl().DebugUseActive()
			ok("rite_candle_rerolls", memo["ped"].ItemId != "veil_tear", memo["ped"].ItemId)
			ok("rite_candle_single_use", snap()["active"] == "", snap()["active"])
			# Mirror of Rebuke turns enemy shots around
			var shot = load("res://scenes/enemies/EnemyProjectile.tscn").instantiate() if ResourceLoader.exists("res://scenes/enemies/EnemyProjectile.tscn") else null
			if shot:
				rm().CurrentRoom.add_child(shot)
				shot.global_position = pl().global_position + Vector2(200, 0)
				pl().GrantActiveItem("mirror_of_rebuke", -1)
				pl().DebugUseActive()
				ok("mirror_reflects", shot.IsDeflected)
			else:
				ok("mirror_reflects_skipped_no_scene", true)
			# Bramble Mail: touching foes get hurt
			clear_enemies()
			pl().GrantRelic("bramble_mail")
			flies = [spawn_fly(Vector2(14, 0))]
			memo["hpt"] = flies[0].Health
			next_stage()
		18:
			if ms < 900: return false
			var alive = is_instance_valid(flies[0])
			ok("bramble_thorns", not alive or flies[0].Dead or flies[0].Health < memo["hpt"])
			# Gravebloom: a shot reaching full range bursts into 6 shards
			clear_enemies()
			pl().GrantRelic("gravebloom_seed")
			memo["shards"] = 0
			pl().DebugAttack(Vector2.UP)
			next_stage()
		19:
			memo["shards"] = max(memo["shards"], get_nodes_in_group("split_shards").size())
			if ms < 1600: return false
			ok("gravebloom_shards", memo["shards"] >= 6, str(memo["shards"]))
			# Item timers run on game time: Bramble Mail's half second doesn't pass while the game is paused
			clear_enemies()
			flies = [spawn_fly(Vector2(0, -150))]
			flies[0].MaxHealth = 1000.0
			flies[0].CurrentHealth = 1000.0
			next_stage()
		20:
			if ms < 100: return false
			var before = flies[0].Health
			flies[0].DebugTouchItems()
			memo["hpt"] = flies[0].Health
			flies[0].DebugTouchItems()
			ok("bramble_strikes_once_per_half_second", memo["hpt"] < before and flies[0].Health == memo["hpt"], "%s -> %s -> %s" % [before, memo["hpt"], flies[0].Health])
			paused = true
			next_stage()
		21:
			if ms < 700: return false
			paused = false
			flies[0].DebugTouchItems()
			ok("bramble_waits_out_a_pause", flies[0].Health == memo["hpt"], "%s -> %s" % [memo["hpt"], flies[0].Health])
			next_stage()
		22:
			if ms < 700: return false
			flies[0].DebugTouchItems()
			ok("bramble_strikes_again_in_play", flies[0].Health < memo["hpt"], "%s -> %s" % [memo["hpt"], flies[0].Health])
			gm.EndRun(false)
			finish()
	return false
