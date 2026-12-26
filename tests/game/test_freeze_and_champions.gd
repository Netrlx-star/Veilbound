extends SceneTree

# A frozen foe can't act: a Shooter and a Turret don't fire, a Charger's rush ends, and what was winding up warns again
# afterwards. A Plague champion leaves a marked cloud that hurts once, a Volatile one swells before it bursts.

const FOES := "res://scenes/enemies/%s.tscn"
const FREEZE := 5     # StatusEffectType
const PLAGUE := 3     # ChampionType
const VOLATILE := 4
var gm
var arena: Node2D
var results := []

func ok(label: String, cond: bool, detail = "") -> void:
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
	run()

func ticks(n: int) -> void: for i in n: await physics_frame
func hero(): return get_first_node_in_group("player")
func shots() -> int: return get_nodes_in_group("enemy_projectiles").size()
func remains() -> Array: return get_nodes_in_group("death_remains").filter(func(n): return not n.is_queued_for_deletion())

func clear() -> void:
	for g in ["enemies", "enemy_projectiles", "death_remains"]:
		for n in get_nodes_in_group(g): n.queue_free()
	await ticks(3)

func spawn(kind: String, at: Vector2, champion := 0) -> Node2D:
	var foe = load(FOES % kind).instantiate()
	foe.SpawnSeed = 7
	foe.SpawnFloor = 1
	foe.Champion = champion
	arena.add_child(foe)
	foe.global_position = at
	foe.HarmlessFor = 99.0   # only what it does counts here, not its touch
	return foe

func freeze(foe, seconds: float) -> void: foe.StatusManager.ApplyEffect(FREEZE, seconds, 0.0)

func run() -> void:
	await ticks(10)
	gm.SelectedClass = 0
	gm.DebugSetNextSeed("31337")
	gm.StartNewRun()
	await ticks(110)
	arena = Node2D.new()
	current_scene.add_child(arena)
	hero().DebugInvincible = true
	var mid: Vector2 = hero().global_position

	for kind in ["ShooterEnemy", "TurretEnemy"]:
		await clear()
		var foe = spawn(kind, mid + Vector2(230, 0))
		var saw := false
		for i in 400:
			await physics_frame
			if shots() > 0: saw = true; break
		ok(kind + "_fires_at_all", saw)
		await clear()
		foe = spawn(kind, mid + Vector2(230, 0))
		await ticks(5)
		freeze(foe, 6.0)
		var fired := 0
		for i in 340:
			await physics_frame
			fired = max(fired, shots())
		ok(kind + "_holds_fire_while_frozen", fired == 0, fired)
		foe.ApplyKnockback(Vector2.RIGHT, 400.0)
		var before: Vector2 = foe.global_position
		await ticks(8)
		if kind == "TurretEnemy": ok("frozen_turret_is_not_pushed", foe.global_position.distance_to(before) < 0.5, foe.global_position.distance_to(before))
		saw = false
		for i in 400:
			await physics_frame
			if shots() > 0: saw = true; break
		ok(kind + "_fires_again_afterwards", saw)

	# Frozen in the warning: it warns anew, at full length
	await clear()
	var turret = spawn("TurretEnemy", mid + Vector2(230, 0))
	for i in 300:
		await physics_frame
		if turret.get("DebugWindingUp") == true: break
	await ticks(16)
	ok("turret_was_warning", turret.get("DebugWindingUp") == true and shots() == 0)
	freeze(turret, 0.5)
	for i in 60:
		await physics_frame
		if not turret.StatusManager.HasEffect(FREEZE): break
	var early := 0
	for i in 17:
		await physics_frame
		early = max(early, shots())
	ok("full_warning_after_the_thaw", early == 0 and turret.get("DebugWindingUp") == true, early)

	# A rush ends
	await clear()
	var charger = spawn("ChargerEnemy", mid + Vector2(-330, 0))
	var rushing := false
	for i in 900:
		await physics_frame
		if not rushing and i % 40 == 0 and charger.velocity.length() < 200: charger.global_position = mid + Vector2(-330, 0)
		if charger.velocity.length() > 300: rushing = true; break
	ok("charger_rushes", rushing)
	freeze(charger, 1.0)
	await ticks(3)
	var at: Vector2 = charger.global_position
	await ticks(40)
	ok("frozen_rush_ends", charger.global_position.distance_to(at) < 1.0, charger.global_position.distance_to(at))
	var top := 0.0
	for i in 45:
		await physics_frame
		top = max(top, charger.velocity.length())
	ok("rush_does_not_go_on", top < 200.0, top)

	# Plague: a mark, then a cloud, one hit
	await clear()
	hero().DebugInvincible = false
	var foe = spawn("ChaserEnemy", mid + Vector2(0, -20), PLAGUE)
	await ticks(2)
	var hp: int = health()
	foe.set_physics_process(false)
	foe.TakeDamage(9999.0, false)
	await ticks(3)
	ok("plague_leaves_a_cloud", remains().size() == 1, remains().size())
	await ticks(28)
	ok("the_mark_is_harmless", health() == hp, "%s of %s" % [health(), hp])
	await ticks(20)
	ok("the_cloud_hurts", health() == hp - 1, "%s of %s" % [health(), hp])
	await ticks(125)
	ok("only_once", health() == hp - 1, "%s of %s" % [health(), hp])
	await ticks(20)
	ok("the_cloud_goes", remains().is_empty())
	hero().DebugInvincible = true
	for i in 4:
		foe = spawn("ChaserEnemy", mid + Vector2(150 + 60 * i, -100), PLAGUE)
		await ticks(2)
		foe.TakeDamage(9999.0, false)
	await ticks(3)
	ok("two_clouds_at_most", remains().size() == 2, remains().size())
	gm.OnRoomCleared()
	await ticks(2)
	ok("clouds_vanish_with_the_room", remains().is_empty())

	# Volatile: swells first
	await clear()
	foe = spawn("ChaserEnemy", mid + Vector2(200, 0), VOLATILE)
	await ticks(2)
	foe.TakeDamage(9999.0, false)
	await ticks(20)
	ok("no_burst_at_once", shots() == 0 and remains().size() == 1, "%s shots" % shots())
	await ticks(12)
	ok("then_six_shots", shots() == 6 and remains().is_empty(), "%s shots" % shots())
	await won_room()
	finish()

func health() -> int: return hero().DebugSnapshot()["hp"]

func won_room() -> void:   # the last foe of a room leaves nothing behind
	await clear()
	var manager
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): manager = c
	manager.EnterRoom(manager.DebugFindRoom(1), "west")
	await ticks(20)
	var foes := get_nodes_in_group("enemies").filter(func(f): return not f.is_queued_for_deletion())
	for f in foes: f.Champion = VOLATILE
	for f in foes: f.TakeDamage(99999.0, false)
	await ticks(3)
	ok("the_last_foe_leaves_nothing", foes.size() > 0 and manager.CurrentRoom.IsCleared and remains().is_empty(), "%s foes, %s left" % [foes.size(), remains().size()])
