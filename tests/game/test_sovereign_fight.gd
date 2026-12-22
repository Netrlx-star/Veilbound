extends SceneTree

# The Veil Sovereign left to fight on its own at the hardest attack tier (Nightmare, floor 9), in phase 3
# and Last Rite, with the hero circling the room:
# - never more than 120 enemy tears in the air (the plan's budget), and the bullet pool gets them all back;
# - no other move starts while Verdict Wall's feathers are still on their way to the hero;
# - its death leaves nothing on the floor.

var gm
var boss
var center := Vector2.ZERO
var results := []
var peak := 0
var overlaps := 0
var played_so_far := ""

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	run()

func secs(s): await create_timer(s).timeout

func pl():
	for n in get_nodes_in_group("player"):
		if not n.is_queued_for_deletion(): return n
	return null

func rm():
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

func live(group): return get_nodes_in_group(group).filter(func(n): return is_instance_valid(n) and not n.is_queued_for_deletion())
func tears(): return live("enemy_projectiles").filter(func(p): return p.visible).size()

# Lets it fight for a while with the hero walking round it, watching the rules
func watch(seconds):
	var began = Time.get_ticks_msec()
	while Time.get_ticks_msec() - began < seconds * 1000:
		peak = maxi(peak, tears())
		if boss.DebugAttackLog() != played_so_far:   # a move has just started
			for l in live("boss_lanes"):
				if l.Launched == 2 and not l.HasPassed(pl().global_position): overlaps += 1
			played_so_far = boss.DebugAttackLog()
		var a = Time.get_ticks_msec() / 1400.0
		pl().global_position = center + Vector2(cos(a) * 260.0, sin(a) * 180.0)   # clear of the doors
		await physics_frame

func run():
	await secs(0.4)
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 3
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await secs(1.8)
	for e in live("enemies"): e.queue_free()
	center = rm().CurrentRoom.global_position + Vector2(640, 360)
	pl().DebugInvincible = true
	pl().global_position = center + Vector2(0, 180)
	boss = load("res://scenes/bosses/VeilSovereignBoss.tscn").instantiate()
	boss.SpawnFloor = 9
	rm().CurrentRoom.add_child(boss)
	boss.global_position = center
	boss.DebugHoldAttacks = true
	await secs(0.3)
	boss.DebugEndIntro()
	ok("hardest_attack_tier", boss.AttackTier == 2, str(boss.AttackTier))
	for i in 2:
		boss.TakeDamage(999999.0, false)
		await secs(1.8)
	ok("in_phase_3", boss.DebugPhase() == 2 and not boss.InTransition, str(boss.DebugPhase()))
	boss.DebugHoldAttacks = false
	await watch(30.0)
	var played = boss.DebugAttackLog().split(",", false)
	ok("keeps_attacking", played.size() >= 6 and played.has("verdict_wall") and played.has("triple_verdict"), ",".join(played))
	ok("nothing_starts_over_the_feathers", overlaps == 0, str(overlaps))
	boss.TakeDamage(999999.0, false)
	await watch(8.0)
	ok("last_rite", boss.DebugPhase() == 3 and boss.DebugAttackLog().ends_with("last_rite"), boss.DebugAttackLog())
	ok("at_most_120_tears", peak > 30 and peak <= 120, str(peak))
	boss.DebugKill()
	await secs(0.3)
	var pool = boss.DebugPool().split("/")
	ok("death_clears_the_floor", tears() == 0 and pool[0] == pool[1] and live("boss_lanes").is_empty() and live("boss_telegraphs").is_empty(), "%d tears, pool %s" % [tears(), boss.DebugPool()])
	finish()
