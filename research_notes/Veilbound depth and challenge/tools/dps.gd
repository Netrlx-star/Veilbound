extends SceneTree
# Own bench (scratchpad only): damage a second of a hero with one relic (or a set) on still targets that can't die.
# DPS_HEROES, DPS_KITS = "none;veil_tear;a+b;..." ("all" = every relic alone), DPS_SECONDS
var gm
const OFF1 := [Vector2(46, 0)]
const OFF3 := [Vector2(46, 0), Vector2(30, -40), Vector2(30, 40)]
func env(n, o):
	var v := OS.get_environment(n)
	return v if v != "" else o
func ticks(n): for i in n: await physics_frame
func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null
func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"): print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	root.get_node("SettingsManager").SetShootingMode(2)
	run()
func run():
	await ticks(20)
	for h in env("DPS_HEROES", "1,0").split(","):
		for kit in env("DPS_KITS", "none").split(";"):
			for n in env("DPS_TARGETS", "1,3").split(","):
				await one(int(h), kit, int(n))
	quit()
func one(h, kit, n):
	gm.DebugUnlockAll()
	gm.SelectedClass = h
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(env("DPS_SEED", "12"))
	gm.StartNewRun()
	seed(5)
	await ticks(50)
	var hero = get_first_node_in_group("player")
	for e in get_nodes_in_group("enemies"): e.queue_free()
	if kit != "none":
		for id in kit.split("+"):
			if not hero.GrantRelic(id): print("NOGRANT ", id)
	hero.DebugSetCoins(int(env("DPS_COINS", "20")))
	await ticks(10)
	var blade = hero.DebugSnapshot()["attack"] == 1
	var foes = []
	for o in (OFF1 if n == 1 else OFF3):
		var e = load("res://scenes/enemies/TurretEnemy.tscn").instantiate()
		e.SpawnSeed = 7
		rm().CurrentRoom.add_child(e)
		var at = o if blade else Vector2(150, o.y * 0.6)
		e.global_position = hero.global_position + at
		e.set_physics_process(false)
		foes.append(e)
	await ticks(3)
	for e in foes: e.DebugSetHealth(1000000.0)
	var at = hero.global_position
	var secs = float(env("DPS_SECONDS", "20"))
	var charge = hero.DebugSnapshot()["attack"] == 2
	var ct = 0.0
	var t = 0.0
	Input.action_press("shoot_right")
	while t < secs:
		await physics_frame
		t += 1.0 / 60.0
		hero.global_position = at
		if charge:
			ct += 1.0 / 60.0
			if ct > 0.85: Input.action_release("shoot_right"); ct = 0.0
			elif not Input.is_action_pressed("shoot_right"): Input.action_press("shoot_right")
	Input.action_release("shoot_right")
	var first = 1000000.0 - foes[0].Health
	var all = 0.0
	for e in foes: all += 1000000.0 - e.Health
	var s = hero.DebugSnapshot()
	print("DPS|%s|%s|%d|%.2f|%.2f|dmg=%.2f|delay=%.3f|syn=%s" % [s["hero"], kit, n, first / secs, all / secs, s["damage"], s["fire_rate"], ",".join(s["synergies"])])
	gm.EndRun(false)
	await ticks(5)
