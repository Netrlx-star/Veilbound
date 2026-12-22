extends SceneTree

# The shared boss spine in a live fight with the Veil Sovereign:
# - The blade deflects enemy bullets (its collision mask used to miss the bullet layer), and a
#   deflected bullet hurts enemies (it used to fly through them).
# - Parry through a real sword slash during the sweep's warning: the attack is cancelled, the boss
#   reels for 1 s and its Veil Break meter gains 35. A slash during a non-parryable warning does nothing.
# - Fragile orbs pop under the blade and under tears (+10); parryable needles deflected by the blade (+35).
# - Exposed after the charge: +25% damage taken, and that damage feeds the Break meter.
# - Statuses on the boss: Slow (0.85x) and Freeze (0.5x) slow its attacks; Freeze lasts at most 1.5 s.
# - The meter decays after 3 s without gain.
# - A full meter during an attack: Veil Break cancels it (no bullets follow), 2.5 s Broken at +50%
#   damage, then a 12 s lock.
# - Phase lock: a huge hit stops at 70% HP; the transition is invulnerable, clears bullets, and
#   phase 2 then plays only phase-2 moves.
# - The live attack order for the run seed matches the lab's pinned deck sequence.
# - After the kill every pooled bullet is back in the pool.

const SOVEREIGN := "res://scenes/bosses/VeilSovereignBoss.tscn"
const SLOW := 3
const FREEZE := 5
const PHASE2 := ["sweep2", "charge", "rings3", "judgement_lances"]

var gm
var lab
var stage := 0
var t0 := 0
var results := []
var memo := {}
var boss
var follow := false   # keep the hero next to the boss (melee reach) every frame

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

func clear_field():
	for e in get_nodes_in_group("enemies"): e.queue_free()
	for p in get_nodes_in_group("enemy_projectiles"): p.queue_free()

func clear_bullets():
	for p in get_nodes_in_group("enemy_projectiles"): p.queue_free()

func to_boss():
	return (boss.global_position - pl().global_position).normalized()

func tears():
	var n = 0
	for p in get_nodes_in_group("enemy_projectiles"):
		if is_instance_valid(p) and not p.is_queued_for_deletion() and p.visible: n += 1
	return n

func start(hero):
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("4242")
	gm.StartNewRun()

func spawn_boss(offset):
	var b = load(SOVEREIGN).instantiate()
	rm().CurrentRoom.LockRoom()   # as in a real boss room: a charge must not carry the hero through a door
	rm().CurrentRoom.add_child(b)
	b.global_position = pl().global_position + offset
	return b

func log_since(start_count):
	var all = boss.DebugAttackLog().split(",", false)
	return all.slice(start_count)

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	lab = load("res://scripts/bosses/spine/BossLab.cs").new()
	t0 = Time.get_ticks_msec()

func _process(_d):
	var ms = Time.get_ticks_msec() - t0
	if Time.get_ticks_msec() > 240000:
		ok("timeout_at_stage_%d" % stage, false); finish(); return false
	var p = pl()
	if p != null: p.DebugSetHealth(p.DebugSnapshot()["max_hp"])
	if follow and p != null and is_instance_valid(boss): p.global_position = boss.global_position + Vector2(-90, 0)
	match stage:
		0:
			if ms < 400: return false
			start(1)   # the Bladesmith
			next_stage()
		1:
			if ms < 1500 or pl() == null or rm() == null: return false
			clear_field()
			# The blade deflects an ordinary enemy tear, which then hurts an enemy behind it
			var tear = load("res://scenes/enemies/EnemyProjectile.tscn").instantiate()
			current_scene.add_child(tear)
			tear.global_position = pl().global_position + Vector2(40, 0)
			tear.Direction = Vector2.LEFT
			tear.Speed = 40.0
			memo["tear"] = tear
			var fly = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
			fly.ChaseRange = 0.0
			fly.MaxHealth = 100.0
			rm().CurrentRoom.add_child(fly)
			fly.MoveSpeed = 0.0   # it wanders at random otherwise, sometimes out of the way
			fly.global_position = pl().global_position + Vector2(130, 0)   # out of sword reach (54 px)
			memo["fly"] = fly
			next_stage()
		2:
			if ms < 100: return false
			memo["fly_hp"] = memo["fly"].Health
			pl().DebugAttack(Vector2.RIGHT)
			next_stage()
		3:
			if ms < 2600: return false
			ok("blade_deflects_tears", not is_instance_valid(memo["tear"]) or memo["tear"].IsDeflected)
			ok("deflected_tear_hurts_enemies", is_instance_valid(memo["fly"]) and absf((memo["fly_hp"] - memo["fly"].Health) - 4.0) < 0.01, "%s -> %s" % [memo["fly_hp"], memo["fly"].Health if is_instance_valid(memo["fly"]) else -1])
			clear_field()
			boss = spawn_boss(Vector2(70, 0))
			next_stage()
		4:
			if ms < 300: return false
			boss.DebugEndIntro()
			boss.DebugHoldAttacks = true   # only forced attacks during the controlled checks
			ok("starts_in_phase_1", boss.DebugPhase() == 0)
			boss.DebugForceAttack("sweep")
			next_stage()
		5:
			if ms < 300: return false   # parry with a real slash during the 0.75 s warning
			pl().DebugAttack(to_boss())
			next_stage()
		6:
			if ms < 150: return false
			ok("parry_reels", boss.IsStaggered and boss.IsReeling)
			ok("parry_cancels_attack", boss.DebugRunner() == "", boss.DebugRunner())
			ok("parry_adds_break", absf(boss.DebugBreak() - 35.0) < 1.0, str(boss.DebugBreak()))
			next_stage()
		7:
			if ms < 1100: return false
			ok("reel_lasts_about_1s", not boss.IsReeling)
			# A slash during a warning that is NOT parryable (the charge lane) does nothing special
			boss.DebugResetBreak()
			boss.DebugForceAttack("charge")
			next_stage()
		8:
			if ms < 200: return false
			pl().DebugAttack(to_boss())
			next_stage()
		9:
			if ms < 100: return false
			ok("non_parryable_warning_not_parried", not boss.IsReeling and boss.DebugBreak() < 1.0, "reeling=%s break=%s" % [boss.IsReeling, boss.DebugBreak()])
			next_stage()
		10:
			if ms < 3500: return false   # the charge plays out
			boss.global_position = pl().global_position + Vector2(70, 0)
			boss.DebugResetBreak()
			memo["break"] = boss.DebugBreak()
			boss.DebugShoot("fragile", 1, 30.0)   # slow, straight at the hero: the blade pops it
			next_stage()
		11:
			if ms < 900: return false
			pl().DebugAttack(to_boss())
			next_stage()
		12:
			if ms < 250: return false
			ok("blade_pops_fragile", boss.DebugBreak() - memo["break"] > 9.0, "%s -> %s" % [memo["break"], boss.DebugBreak()])
			boss.DebugResetBreak()
			memo["break"] = boss.DebugBreak()
			boss.DebugShoot("parryable", 1, 30.0)
			next_stage()
		13:
			if ms < 900: return false
			pl().DebugAttack(to_boss())
			next_stage()
		14:
			if ms < 250: return false
			ok("blade_parries_needle", boss.DebugBreak() - memo["break"] > 30.0, "%s -> %s" % [memo["break"], boss.DebugBreak()])
			# Exposed after the charge
			boss.DebugResetBreak()
			boss.global_position = pl().global_position + Vector2(-250, 0)
			boss.DebugForceAttack("charge")
			memo["exposed_seen"] = false
			next_stage()
		15:
			if boss.IsExposed and not memo["exposed_seen"]:
				memo["exposed_seen"] = true
				var hp = boss.Health
				var br = boss.DebugBreak()
				boss.TakeDamage(10.0, false)
				ok("exposed_takes_more_damage", absf((hp - boss.Health) - 12.5) < 0.01, "%s" % (hp - boss.Health))
				ok("exposed_damage_feeds_break", absf(boss.DebugBreak() - br - 1250.0 / boss.MaxHealth) < 0.1, "%s -> %s" % [br, boss.DebugBreak()])
			if not memo["exposed_seen"] and ms < 4000: return false
			ok("charge_leaves_exposed", memo["exposed_seen"])
			next_stage()
		16:
			if ms < 2500 or boss.DebugRunner() != "": return false
			# Slow (0.85x): the 0.6 s rings warning takes ~0.71 s
			boss.StatusManager.ApplyEffect(SLOW, 2.0, 0.0)
			clear_bullets()
			memo["tears_before"] = tears()
			boss.DebugForceAttack("rings")
			memo["first_tear"] = -1
			next_stage()
		17:
			if memo["first_tear"] == -1 and tears() > memo["tears_before"]: memo["first_tear"] = ms
			if memo["first_tear"] == -1 and ms < 3000: return false
			ok("slow_slows_attacks", memo["first_tear"] >= 650 and memo["first_tear"] < 1000, "%d ms to the first tear (0.6 s normally)" % memo["first_tear"])
			next_stage()
		18:
			if ms < 2500 or boss.DebugRunner() != "": return false
			# Freeze (0.5x) for at most 1.5 s, then the attack runs at full speed
			boss.StatusManager.ApplyEffect(FREEZE, 4.0, 0.0)
			boss.DebugForceAttack("rings3")
			next_stage()
		19:
			if ms < 500: return false
			ok("freeze_halves_attack_speed", absf(boss.DebugRunnerScale() - 0.5) < 0.01, str(boss.DebugRunnerScale()))
			next_stage()
		20:
			if ms < 1700: return false   # ~2.2 s into the freeze
			ok("freeze_capped_at_1_5s", absf(boss.DebugRunnerScale() - 1.0) < 0.01, str(boss.DebugRunnerScale()))
			next_stage()
		21:
			if ms < 3500 or boss.DebugRunner() != "": return false
			# Decay: 8/s after 3 s without gain
			boss.DebugResetBreak()
			boss.DebugAddBreak(50.0)
			next_stage()
		22:
			if ms < 4500: return false
			ok("break_decays_after_3s", boss.DebugBreak() > 30.0 and boss.DebugBreak() < 46.0, str(boss.DebugBreak()))
			# Veil Break during an attack: it is cancelled and no bullets follow
			boss.DebugResetBreak()
			clear_bullets()
			boss.DebugForceAttack("rings")
			boss.DebugAddBreak(100.0)
			ok("full_meter_breaks", boss.IsBroken)
			ok("break_cancels_running_attack", boss.DebugRunner() == "", boss.DebugRunner())
			var hp = boss.Health
			boss.TakeDamage(10.0, false)
			ok("broken_takes_more_damage", absf((hp - boss.Health) - 15.0) < 0.01, "%s" % (hp - boss.Health))
			next_stage()
		23:
			if ms < 1200: return false
			ok("still_broken_after_1s", boss.IsBroken)
			ok("no_bullets_after_cancelled_attack", tears() == 0, str(tears()))
			next_stage()
		24:
			if ms < 1600: return false
			ok("break_ends_after_2_5s", not boss.IsBroken)
			boss.DebugAddBreak(50.0)
			ok("break_meter_locked_after", boss.DebugBreak() < 1.0, str(boss.DebugBreak()))
			# Phase lock at 70% (with bullets in the air, which the transition must clear)
			boss.DebugShoot("normal", 3, 40.0)
			boss.TakeDamage(999999.0, false)
			ok("phase_lock_holds_at_70", absf(boss.Health - boss.MaxHealth * 0.7) < 0.01, "%s / %s" % [boss.Health, boss.MaxHealth])
			next_stage()
		25:
			if ms < 100: return false
			ok("transition_starts", boss.InTransition)
			ok("transition_clears_bullets", tears() == 0, str(tears()))
			var hp = boss.Health
			boss.TakeDamage(10.0, false)
			ok("transition_invulnerable", is_equal_approx(boss.Health, hp))
			next_stage()
		26:
			if ms < 1500: return false
			ok("phase_2_after_transition", not boss.InTransition and boss.DebugPhase() == 1, "phase=%d" % boss.DebugPhase())
			memo["log_start"] = boss.DebugAttackLog().split(",", false).size()
			boss.DebugHoldAttacks = false
			follow = true
			next_stage()
		27:
			if ms < 9000: return false
			follow = false
			var played = log_since(memo["log_start"])
			var only_p2 = played.size() >= 2
			for a in played:
				if not a in PHASE2: only_p2 = false
			ok("phase_2_plays_phase_2_deck", only_p2, ",".join(played))
			boss.DebugKill()
			var pool = boss.DebugPool().split("/")
			ok("pool_full_after_kill", pool.size() == 2 and int(pool[0]) > 0 and pool[0] == pool[1], boss.DebugPool())
			next_stage()
		28:
			if ms < 2500: return false
			# Live attack order = the lab's deck sequence for this seed (floor 1, hero always in reach)
			clear_field()
			boss = spawn_boss(Vector2(90, 0))
			next_stage()
		29:
			if ms < 300: return false
			boss.DebugEndIntro()
			follow = true
			next_stage()
		30:
			if boss.DebugAttackLog().split(",", false).size() < 4 and ms < 30000: return false
			follow = false
			var live = boss.DebugAttackLog().split(",", false).slice(0, 4)
			var expected = lab.DeckSequence("VeilSovereignBoss", "4242", 1, 0, 4, "close").split("|")[0].split(",")
			ok("live_order_matches_lab_sequence", live == expected, "%s vs %s" % [",".join(live), ",".join(expected)])
			boss.DebugKill()
			next_stage()
		31:
			if ms < 2500: return false
			start(0)   # tears pop fragile orbs too: a Wanderer run
			next_stage()
		32:
			if ms < 1500 or pl() == null or rm() == null: return false
			clear_field()
			boss = spawn_boss(Vector2(0, -170))   # the orb starts within tear range (~200 px)
			next_stage()
		33:
			if ms < 300: return false
			boss.DebugEndIntro()
			boss.DebugHoldAttacks = true
			boss.StatusManager.ApplyEffect(FREEZE, 4.0, 0.0)   # stands still while its orb flies
			memo["break"] = boss.DebugBreak()
			boss.DebugShoot("fragile", 1, 120.0)
			next_stage()
		34:
			if ms < 500: return false   # the orb is ~60 px clear of the boss's body
			pl().DebugAttack(to_boss())
			next_stage()
		35:
			if ms < 700: return false
			ok("tear_pops_fragile", boss.DebugBreak() - memo["break"] > 9.0, "%s -> %s" % [memo["break"], boss.DebugBreak()])
			finish()
	return false
