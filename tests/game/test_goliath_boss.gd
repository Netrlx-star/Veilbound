extends SceneTree

# The Veil Goliath on the boss spine (boss update Phase 3), live, with a fixed seed:
# - Its rig is there (body without arms, two fists, the arm puppet), drops in as a whole, its fists
#   never leave their arms, and it returns to rest after every move. Its HP is retuned (330 base).
# - Crater Leap: the landing circle follows the hero while it crouches, locks at takeoff, the Goliath
#   flies (airborne: no body collisions), lands on the locked spot, hits a hero inside the circle,
#   fires 8 embers and stays Exposed with its fists buried. A hero it landed on can hit it back at once
#   and takes no contact damage, for at most 2 s (then the same overlap does hurt). A hero in a corner
#   can't draw it out of the room.
# - The shockwave alone: a hero just outside the circle is missed by the landing and hit by the band
#   once, no sooner than 0.3 s later. A phase change and the boss's death end the wave.
# - Ember Retch: an aim cone as wide as the 5-tear fan, the jaw open during the windup, no tear
#   before 0.5 s.
# - Knuckle Sweep: a gold-cone warning 110° wide; a hero in the cone takes 2, a hero who slipped
#   behind it after the aim locked takes nothing. Frozen, the reared fist holds until the slower strike.
# - Phase 2 at 55% (HP held at the threshold); Cinder Rain marks 6 spots at least 40 px apart while
#   the Goliath keeps walking, and the blast under the hero hurts only after its warning; Ember Retch+ fires 7 tears with
#   the 2 outer ones fragile; Twin Leap lands twice and is Exposed only after the second landing.

var gm
var stage := 0
var t0 := 0
var results := []
var memo := {}
var boss
var arm_gap := 0.0

const CIRCLE := 0
const CONE := 3
const FREEZE := 5

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func pl():
	for n in get_nodes_in_group("player"): return n
	return null

func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func next_stage():
	stage += 1; t0 = Time.get_ticks_msec()

func hp():
	return pl().DebugSnapshot()["hp"]

func full_hp():
	pl().DebugSetHealth(pl().DebugSnapshot()["max_hp"])

func decals(kind):
	var list = []
	for d in get_nodes_in_group("boss_telegraphs"):
		if is_instance_valid(d) and not d.is_queued_for_deletion() and d.Kind == kind: list.append(d)
	return list

func bullets():
	var list = []
	for p in get_nodes_in_group("enemy_projectiles"):
		if is_instance_valid(p) and not p.is_queued_for_deletion() and p.visible: list.append(p)
	return list

func waves():
	var list = []
	for w in get_nodes_in_group("boss_shockwaves"):
		if is_instance_valid(w) and not w.is_queued_for_deletion(): list.append(w)
	return list

# Phase 1: standing normally, jaw shut, furnace dark, no leftover squash
func at_rest():
	var rig = boss.DebugRig().split(":")
	return rig[0] == "Normal" and rig[1] == "0" and float(rig[2]) < 0.1 and boss.DebugSquash() == "1.00,1.00"

func clear_bullets():
	for p in bullets(): p.Despawn()

# Re-centres the boss in the starting room, then puts the hero beside it (never through a door)
func place_hero(offset):
	boss.global_position = memo["center"] + Vector2(0, -40)
	boss.velocity = Vector2.ZERO
	pl().global_position = boss.global_position + offset

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	t0 = Time.get_ticks_msec()

func _process(_d):
	var ms = Time.get_ticks_msec() - t0
	if stage >= 2 and not is_instance_valid(boss):
		ok("boss_still_there_at_stage_%d" % stage, false); finish(); return false
	if stage >= 3: arm_gap = max(arm_gap, boss.DebugArmGap())
	if Time.get_ticks_msec() > 150000:
		ok("timeout_at_stage_%d" % stage, false); finish(); return false
	match stage:
		0:
			if ms < 400: return false
			gm.SelectedClass = 0
			gm.SelectedDifficulty = 0
			gm.DebugSetNextSeed("31337")
			gm.StartNewRun()
			next_stage()
		1:
			if ms < 1500 or pl() == null or rm() == null: return false
			for e in get_nodes_in_group("enemies"): e.queue_free()
			memo["center"] = pl().global_position
			boss = load("res://scenes/bosses/BossEnemy.tscn").instantiate()
			rm().CurrentRoom.add_child(boss)
			boss.global_position = pl().global_position + Vector2(0, -160)
			boss.DebugHoldAttacks = true
			next_stage()
		2:
			var body = boss.get_node("Sprite2D")
			# The entrance drop moves the whole rig (the sprite's position), not the torso's texture alone
			if not memo.has("drop") and ms >= 60: memo["drop"] = [body.position.y, body.offset.y]
			if ms < 700: return false
			ok("entrance_drops_the_whole_rig", memo["drop"][0] < -40.0 and memo["drop"][1] == 0.0 and absf(body.position.y) < 12.0,
				"at 60 ms position %.0f, offset %.0f; landed %.0f" % [memo["drop"][0], memo["drop"][1], body.position.y])
			boss.DebugEndIntro()
			ok("goliath_rig_parts", body.get_node_or_null("FistLeft") != null and body.get_node_or_null("FistRight") != null and body.get_node_or_null("GoliathPuppet") != null)
			ok("goliath_hp_retuned", absf(boss.MaxHealth - 330.0) < 0.1, str(boss.MaxHealth))
			full_hp()
			place_hero(Vector2(0, 160))
			next_stage()
		3:
			if ms < 400: return false
			# ── Crater Leap ──
			memo["hp0"] = hp()
			boss.DebugForceAttack("crater_leap")
			next_stage()
		4:
			if ms < 300: return false
			var c = decals(CIRCLE)
			ok("leap_circle_shown_during_crouch", c.size() == 1 and boss.DebugRig().begins_with("Crouch"), "%d circles, rig %s" % [c.size(), boss.DebugRig()])
			pl().global_position += Vector2(50, 0)
			next_stage()
		5:
			if ms < 150: return false
			var c = decals(CIRCLE)
			ok("leap_circle_follows_hero_before_takeoff", c.size() == 1 and c[0].global_position.distance_to(pl().global_position) < 2.0,
				"%.1f px off" % (c[0].global_position.distance_to(pl().global_position) if c.size() == 1 else -1.0))
			next_stage()
		6:
			if ms < 500: return false   # ~0.95 s in: flying
			var c = decals(CIRCLE)
			ok("leap_airborne_in_flight", boss.DebugAirborne() and boss.collision_layer == 0 and not boss.DebugTouchesHero() and boss.DebugHeight() > 10.0 and boss.DebugRig().begins_with("Raise"),
				"airborne %s, height %.0f, rig %s" % [boss.DebugAirborne(), boss.DebugHeight(), boss.DebugRig()])
			memo["locked_at"] = c[0].global_position if c.size() == 1 else Vector2.ZERO
			pl().global_position += Vector2(20, 0)   # still inside the 56 px circle
			next_stage()
		7:
			if ms < 120: return false
			var c = decals(CIRCLE)
			ok("leap_circle_locked_at_takeoff", c.size() == 1 and c[0].global_position.distance_to(memo["locked_at"]) < 0.5)
			ok("leap_no_damage_before_landing", hp() == memo["hp0"])
			next_stage()
		8:
			# The first frame after the landing: the embers, launched after it, are still at the boss's
			# centre and need 50 ms to reach a hero 20 px away, so this damage is the landing itself
			if waves().is_empty() and ms < 2500: return false
			ok("leap_shockwave_appears", waves().size() == 1)
			ok("leap_lands_on_locked_spot", boss.global_position.distance_to(memo["locked_at"]) < 2.0, "%.1f px off" % boss.global_position.distance_to(memo["locked_at"]))
			ok("leap_landing_hits_hero_in_circle", memo["hp0"] - hp() == 1 and ms < 2500, "%d -> %d" % [memo["hp0"], hp()])
			next_stage()
		9:
			if bullets().is_empty() and ms < 500: return false
			ok("leap_fires_eight_embers", bullets().size() == 8, str(bullets().size()))
			next_stage()
		10:
			if ms < 200: return false
			ok("leap_leaves_it_exposed", boss.IsExposed and boss.DebugRig().begins_with("Slam"), "exposed %s, rig %s" % [boss.IsExposed, boss.DebugRig()])
			# A hero it landed on can hit it back at once
			memo["boss_hp"] = boss.Health
			pl().DebugAttack(Vector2.LEFT)
			next_stage()
		11:
			if ms < 300: return false
			ok("hero_under_landing_can_hit_it", boss.Health < memo["boss_hp"], "%.1f -> %.1f" % [memo["boss_hp"], boss.Health])
			next_stage()
		12:
			if ms < 700: return false   # 1.2 s after the landing: the hero can be hurt again
			# Pushed into the hero, it still doesn't hurt them while they haven't stepped off
			memo["hp1"] = hp()
			pl().global_position = boss.global_position + Vector2(20, 0)
			boss.ApplyKnockback(Vector2.RIGHT, 800.0)
			next_stage()
		13:
			if ms < 250: return false
			ok("no_contact_damage_under_landing", hp() == memo["hp1"] and not boss.DebugTouchesHero(), "%d -> %d" % [memo["hp1"], hp()])
			next_stage()
		14:
			# The control: the grace ends after 2 s and the same overlap does hurt (contact damage 2)
			if boss.DebugTouchesHero() == false and ms < 1500: return false
			if not memo.has("pushed"):
				memo["pushed"] = true
				pl().global_position = boss.global_position + Vector2(20, 0)
				boss.ApplyKnockback(Vector2.RIGHT, 800.0)
				t0 = Time.get_ticks_msec() - 1500
			if ms < 1750 and memo["hp1"] == hp(): return false
			ok("contact_damage_back_after_grace", memo["hp1"] - hp() == 2, "%d -> %d" % [memo["hp1"], hp()])
			ok("leap_left_afterimages", boss.DebugAfterimages() > 0, str(boss.DebugAfterimages()))
			clear_bullets()
			full_hp()
			place_hero(Vector2(0, 140))   # staying put would cost another hit every second
			next_stage()
		15:
			if ms < 1300: return false
			ok("rig_back_at_rest_after_leap", at_rest(), "%s squash %s" % [boss.DebugRig(), boss.DebugSquash()])
			# ── The shockwave alone: a hero just outside the landing circle ──
			full_hp()
			place_hero(Vector2(0, 140))
			boss.DebugForceAttack("crater_leap")
			next_stage()
		16:
			if not boss.DebugAirborne() and ms < 1500: return false
			var c = decals(CIRCLE)
			pl().global_position = (c[0].global_position if c.size() == 1 else boss.global_position) + Vector2(0, 72)
			memo["hp2"] = hp()
			memo.erase("wave_ms")
			memo["band_ms"] = -1
			next_stage()
		17:
			clear_bullets()   # no ember may stand in for the band
			if not waves().is_empty() and not memo.has("wave_ms"):
				memo["wave_ms"] = Time.get_ticks_msec()
				memo["hp_on_landing"] = hp()
				ok("collisions_back_at_landing", boss.DebugTouchesHero() and boss.collision_layer != 0)
			if memo["band_ms"] < 0 and hp() < memo["hp2"]: memo["band_ms"] = Time.get_ticks_msec() - memo.get("wave_ms", Time.get_ticks_msec())
			if (not memo.has("wave_ms") or not waves().is_empty()) and ms < 3000: return false
			ok("landing_misses_hero_outside_circle", memo.get("hp_on_landing", -1) == memo["hp2"], "%s of %s" % [memo.get("hp_on_landing", -1), memo["hp2"]])
			ok("band_warns_then_hits_once", memo["band_ms"] >= 300 and memo["band_ms"] < 600 and memo["hp2"] - hp() == 1,
				"hit %d ms after the landing, %d -> %d" % [memo["band_ms"], memo["hp2"], hp()])
			next_stage()
		18:
			if ms < 1300: return false
			# ── Ember Retch ──
			clear_bullets()
			place_hero(Vector2(0, 140))
			memo["b0"] = bullets().size()
			memo["first_tear_ms"] = -1
			memo["forced"] = Time.get_ticks_msec()
			boss.DebugForceAttack("ember_retch")
			next_stage()
		19:
			if memo["first_tear_ms"] == -1 and bullets().size() > memo["b0"]:
				memo["first_tear_ms"] = Time.get_ticks_msec() - memo["forced"]
			if not memo.has("cone_checked") and ms >= 200:
				var c = decals(CONE)
				ok("retch_cone_as_wide_as_fan", c.size() == 1 and absf(c[0].ConeHalfAngleDeg - 38.0) < 0.01, str(c[0].ConeHalfAngleDeg if c.size() == 1 else -1))
				ok("retch_jaw_open_in_windup", boss.DebugRig().split(":")[1] == "2", boss.DebugRig())
				memo["cone_checked"] = true
			if ms < 800: return false
			ok("retch_fires_five_after_warning", bullets().size() - memo["b0"] == 5 and memo["first_tear_ms"] >= 500,
				"%d tears, first at %d ms" % [bullets().size() - memo["b0"], memo["first_tear_ms"]])
			next_stage()
		20:
			if ms < 1500: return false
			ok("rig_back_at_rest_after_retch", at_rest(), "%s squash %s" % [boss.DebugRig(), boss.DebugSquash()])
			# ── Knuckle Sweep: a hero in the cone ──
			clear_bullets()
			full_hp()
			place_hero(Vector2(60, 0))
			memo["hp2"] = hp()
			boss.DebugForceAttack("knuckle_sweep")
			next_stage()
		21:
			if ms < 200: return false
			var c = decals(CONE)
			ok("sweep_gold_cone_110", c.size() == 1 and absf(c[0].ConeHalfAngleDeg - 55.0) < 0.01 and boss.DebugRig().begins_with("SweepRear"),
				"%s, rig %s" % [str(c[0].ConeHalfAngleDeg if c.size() == 1 else -1), boss.DebugRig()])
			next_stage()
		22:
			if ms < 700: return false
			ok("sweep_hits_hero_in_cone_for_two", memo["hp2"] - hp() == 2, "%d -> %d" % [memo["hp2"], hp()])
			next_stage()
		23:
			if ms < 1800: return false   # recovery and the hero's invulnerability run out
			ok("rig_back_at_rest_after_sweep", at_rest(), "%s squash %s" % [boss.DebugRig(), boss.DebugSquash()])
			# ── Knuckle Sweep: the hero slips behind after the aim locked ──
			full_hp()
			place_hero(Vector2(60, 0))
			memo["hp3"] = hp()
			boss.DebugForceAttack("knuckle_sweep")
			next_stage()
		24:
			if ms < 250: return false
			place_hero(Vector2(-60, 0))
			next_stage()
		25:
			if ms < 700: return false
			ok("sweep_misses_hero_behind_locked_aim", hp() == memo["hp3"], "%d -> %d" % [memo["hp3"], hp()])
			next_stage()
		26:
			if ms < 1200: return false
			# ── Frozen: the windup takes twice as long, and the reared fist waits for the strike ──
			place_hero(Vector2(0, 160))
			boss.StatusManager.ApplyEffect(FREEZE, 4.0, 0.0)
			boss.DebugForceAttack("knuckle_sweep")
			next_stage()
		27:
			if ms < 850: return false
			ok("frozen_sweep_holds_its_pose", boss.DebugRig().begins_with("SweepRear") and boss.DebugRunner().contains(":Steps:0"), "%s, %s" % [boss.DebugRig(), boss.DebugRunner()])
			next_stage()
		28:
			if ms < 4200: return false   # the sweep and the freeze run out
			# ── A leap at a hero in the corner stays inside the room; the phase change ends its shockwave ──
			place_hero(Vector2(0, 100))
			pl().global_position = rm().CurrentRoom.global_position + Vector2(78, 78)
			boss.DebugForceAttack("crater_leap")
			next_stage()
		29:
			if waves().is_empty() and ms < 2500: return false
			var at = boss.global_position - rm().CurrentRoom.global_position
			ok("corner_leap_lands_inside_the_room", at.distance_to(Vector2(92, 92)) < 1.0, str(at))
			ok("shockwave_there_before_phase_change", waves().size() == 1)
			boss.TakeDamage(boss.MaxHealth * 0.6, false)
			ok("phase_lock_holds_at_55", absf(boss.Health - boss.MaxHealth * 0.55) < 1.0, "%.1f of %.1f" % [boss.Health, boss.MaxHealth])
			next_stage()
		30:
			if ms < 60: return false
			ok("phase_change_ends_shockwave", waves().is_empty(), str(waves().size()))
			next_stage()
		31:
			if ms < 1600: return false
			ok("phase_two_started", boss.DebugPhase() == 1, str(boss.DebugPhase()))
			# ── Cinder Rain ──
			clear_bullets()
			full_hp()
			place_hero(Vector2(0, 150))
			memo["hp4"] = hp()
			memo["boss_start"] = boss.global_position
			memo["cinders"] = {}
			memo["hurt_ms"] = -1
			memo["forced"] = Time.get_ticks_msec()
			boss.DebugForceAttack("cinder_rain")
			next_stage()
		32:
			for d in decals(CIRCLE):
				memo["cinders"][d.get_instance_id()] = d.global_position
			if memo["hurt_ms"] < 0 and hp() < memo["hp4"]: memo["hurt_ms"] = Time.get_ticks_msec() - memo["forced"]
			# The first blast's puff, a moment after it appeared: still bursting, not already played out
			var puff = current_scene.get_node_or_null("CinderPuff")
			if puff != null and not memo.has("puff_ms"): memo["puff_ms"] = Time.get_ticks_msec()
			if memo.has("puff_ms") and not memo.has("puff") and Time.get_ticks_msec() - memo["puff_ms"] >= 100:
				memo["puff"] = puff != null and puff.emitting
			if ms < 2600: return false
			var spots = memo["cinders"].values()
			var min_gap = 9999.0
			for i in spots.size():
				for j in range(i + 1, spots.size()):
					min_gap = min(min_gap, spots[i].distance_to(spots[j]))
			ok("cinder_six_spots_spaced", spots.size() == 6 and min_gap >= 39.5, "%d spots, closest %.1f px" % [spots.size(), min_gap])
			ok("cinder_goliath_keeps_walking", boss.global_position.distance_to(memo["boss_start"]) >= 10.0, "%.1f px" % boss.global_position.distance_to(memo["boss_start"]))
			ok("cinder_blast_under_hero_hurts_after_its_warning", memo["hp4"] - hp() >= 1 and memo["hurt_ms"] >= 1300, "%d -> %d, first at %d ms" % [memo["hp4"], hp(), memo["hurt_ms"]])
			ok("cinder_blast_puff_visible", memo.get("puff", false))
			next_stage()
		33:
			if ms < 1000: return false
			var rig = boss.DebugRig().split(":")
			ok("rig_back_at_rest_after_cinders", rig[0] == "Normal" and rig[1] == "0" and float(rig[2]) < 0.6 and boss.DebugSquash() == "1.00,1.00", "%s squash %s" % [boss.DebugRig(), boss.DebugSquash()])
			# ── Ember Retch+ ──
			clear_bullets()
			full_hp()
			place_hero(Vector2(0, 200))
			memo["b1"] = bullets().size()
			boss.DebugForceAttack("ember_retch2")
			next_stage()
		34:
			if ms < 750: return false
			var fragile = 0
			for b in bullets():
				if b.Kind == 1: fragile += 1
			ok("retch_plus_seven_with_two_fragile", bullets().size() - memo["b1"] == 7 and fragile == 2, "%d tears, %d fragile" % [bullets().size() - memo["b1"], fragile])
			next_stage()
		35:
			if ms < 1200: return false
			# ── Twin Leap ──
			clear_bullets()
			pl().DebugInvincible = true
			place_hero(Vector2(0, 150))
			memo["waves"] = {}
			memo["exposed_after_first"] = null
			boss.DebugForceAttack("twin_leap")
			next_stage()
		36:
			for w in waves():
				if not memo["waves"].has(w.get_instance_id()):
					memo["waves"][w.get_instance_id()] = true
					if memo["waves"].size() == 1: memo["first_wave_ms"] = Time.get_ticks_msec()
			# 0.2 s after the first landing: a single leap would be Exposed by now
			if memo.has("first_wave_ms") and memo["exposed_after_first"] == null and Time.get_ticks_msec() - memo["first_wave_ms"] >= 200:
				memo["exposed_after_first"] = boss.IsExposed
			if memo["waves"].size() < 2 and ms < 4500: return false
			if memo["waves"].size() == 2 and not boss.DebugRunner().contains(":Recovery:") and ms < 4500: return false
			ok("twin_leap_lands_twice", memo["waves"].size() == 2, str(memo["waves"].size()))
			ok("twin_leap_exposed_only_after_second", memo["exposed_after_first"] == false and boss.IsExposed,
				"after first %s, after second %s" % [memo["exposed_after_first"], boss.IsExposed])
			# Killed right after landing: its shockwave dies with it
			memo["wave_at_kill"] = waves().size()
			boss.DebugKill()
			ok("death_ends_shockwave", memo["wave_at_kill"] == 1 and waves().is_empty(), "%d -> %d" % [memo["wave_at_kill"], waves().size()])
			ok("fists_never_leave_their_arms", arm_gap <= 1.0, "largest gap %.1f px" % arm_gap)
			pl().DebugInvincible = false
			finish()
	return false
