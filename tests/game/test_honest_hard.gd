extends SceneTree

# Hard keeps its word: what every foe costs on floors 1 to 9 in the three modes. What it announces (a rush, a leap, a Stone Eye's orb)
# is a whole heart from Hard on; a touch and a plain tear half a heart until floor 3. A whole heart takes six coins there; one Ward stops any hit.

const VOWKEEPER := 3
const WARDEN := 6
# Half hearts on floors 1 to 9
const PLAIN := [[1, 1, 1, 1, 1, 1, 1, 2, 2], [1, 1, 1, 2, 2, 2, 2, 2, 2], [2, 2, 2, 2, 2, 2, 2, 2, 2]]
const ANNOUNCED := [[1, 1, 1, 1, 1, 1, 1, 2, 2], [2, 2, 2, 2, 2, 2, 2, 2, 2], [2, 2, 2, 2, 2, 2, 2, 2, 2]]
var gm: Node
var hero: Node2D
var results: Array[String] = []

func ok(label: String, cond: bool, detail: Variant = "") -> void:
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish() -> void:
	var fails := 0
	for r: String in results:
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
func room() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c.CurrentRoom
	return null

func start(hero_class: int, mode: int) -> void:
	gm.DebugUnlockAll()
	gm.SelectedClass = hero_class
	gm.SelectedDifficulty = mode
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ticks(125)
	hero = get_first_node_in_group("player")

func row(kind: String, y: float) -> Array:
	var foes := []
	for f in 9:
		var e: Node2D = load("res://scenes/enemies/%sEnemy.tscn" % kind).instantiate()
		e.SpawnSeed = 5 + f
		e.IsSummon = true          # no champion
		e.SpawnFloor = f + 1
		room().add_child(e)
		e.global_position = room().global_position + Vector2(200 + 110 * f, y)
		e.DebugSetHealth(9000.0)
		foes.append(e)
	return foes

func run() -> void:
	await ticks(20)
	for mode in 3:
		await start(0, mode)
		hero.DebugInvincible = true
		hero.global_position = room().global_position + Vector2(640, 360)
		for kind: String in ["Chaser", "Fly", "Shooter", "Turret", "Guard"]:
			var foes := row(kind, 150)
			ok("mode_%d_touch_of_a_%s" % [mode, kind], foes.map(func(e): return e.TouchDamage) == PLAIN[mode], foes.map(func(e): return e.TouchDamage))
			if kind == "Shooter": ok("mode_%d_tear" % mode, foes.map(func(e): return e.ShotDamage) == PLAIN[mode], foes.map(func(e): return e.ShotDamage))
			if kind == "Turret": ok("mode_%d_orb" % mode, foes.map(func(e): return e.ShotDamage) == ANNOUNCED[mode], foes.map(func(e): return e.ShotDamage))
			if kind == "Guard": ok("mode_%d_spade" % mode, foes.map(func(e): return e.DebugBlow) == ANNOUNCED[mode], foes.map(func(e): return e.DebugBlow))
			for e in foes: e.free()
		for kind: String in ["Charger", "Slime"]:
			var foes := row(kind, 200 if kind == "Charger" else 520)
			var calm := foes.map(func(e): return e.TouchDamage)
			var least := foes.map(func(_e): return 99)
			var moving: float = 250.0 if kind == "Charger" else 120.0
			for t in 900:
				await physics_frame
				for i in 9:
					if foes[i].velocity.length() > moving: least[i] = mini(least[i], foes[i].TouchDamage)
				if kind == "Charger" and t % 60 == 0: hero.global_position = room().global_position + Vector2(200 + 110 * (t / 60 % 9), 420)   # in line with each once
				if not least.has(99): break
			ok("mode_%d_calm_%s" % [mode, kind], calm == PLAIN[mode], calm)
			ok("mode_%d_%s" % [mode, "rush" if kind == "Charger" else "leap"], least == ANNOUNCED[mode], least)
			for e in foes: e.free()

	for step: Array in [[0, 2, 4, 3], [0, 1, 4, 3], [1, 1, 4, 3], [1, 2, 4, 3], [1, 2, 1, 0], [2, 3, 4, 3]]:   # mode, half hearts, Wards before, after
		await start(VOWKEEPER, step[0])
		var health: int = hero.DebugHealth()
		hero.DebugSetDanger(health, step[2], 0)
		hero.TakeDamage(step[1])
		ok("wards_%s" % [step], hero.DebugSnapshot()["wards"] == step[3] and hero.DebugHealth() == health, hero.DebugSnapshot()["wards"])
	for step: Array in [[0, 2, 20, 17], [1, 1, 20, 17], [1, 2, 20, 14], [1, 2, 4, 0]]:
		await start(WARDEN, step[0])
		var health: int = hero.DebugHealth()
		hero.DebugSetCoins(step[2])
		hero.TakeDamage(step[1])
		ok("coins_%s" % [step], hero.DebugSnapshot()["coins"] == step[3] and hero.DebugHealth() == health, hero.DebugSnapshot()["coins"])
	finish()
