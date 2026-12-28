extends SceneTree

# Where damage came from: every kind of hit counts for its own source, together they are exactly what the foes lost, a killing blow counts only
# what was left, Continue goes on counting, and a run saved before anything was counted stays "not known".

const ATTACK := 0
const POWER := 1
const RELICS := 2
const AILMENTS := 3
const BOMBS := 4
const POISON := 1
const BLEED := 4
const SAVE := "user://veilbound_run_guest.json"

var gm: Node
var hero: Node2D
var foes: Array[Node] = []
var full: Array[float] = []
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

func ticks(n: int) -> void:
	for i in n: await physics_frame

func room() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c.CurrentRoom
	return null

func start(hero_class: int, relics: Array[String] = []) -> void:
	gm.EndRun(false)
	gm.SelectedClass = hero_class
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ticks(130)
	hero = get_first_node_in_group("player")
	hero.DebugInvincible = true
	for r in relics: hero.GrantRelic(r)
	foes.clear()
	full.clear()
	await ticks(5)

func foe(offset: Vector2, hp := 5000.0) -> Node:
	var f: Node = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
	f.ChaseRange = 0.0
	room().add_child(f)
	f.global_position = hero.global_position + offset
	f.set_physics_process(false)
	f.DebugSetHealth(hp)
	foes.append(f)
	full.append(hp)
	return f

func dealt() -> Array: return hero.DebugSnapshot()["dealt"]
func sum() -> float: return dealt().reduce(func(a: float, b: float) -> float: return a + b, 0.0)
func lost() -> float:
	var all := 0.0
	for i in foes.size(): all += full[i] - (maxf(0.0, foes[i].Health) if is_instance_valid(foes[i]) else 0.0)
	return all
func adds_up() -> bool: return absf(sum() - lost()) < 0.1 and sum() > 0.0
## Only these sources have anything.
func only(sources: Array[int]) -> bool:
	for i in 5:
		if (dealt()[i] > 0.0) != sources.has(i): return false
	return true
func attack(n: int, wait := 30) -> void:
	for i in n:
		hero.DebugAttack(Vector2.RIGHT)
		await ticks(wait)

func run() -> void:
	await ticks(20)
	gm.DebugUnlockAll()
	await start(0)
	foe(Vector2(60, 0))
	await attack(3)
	ok("tears", only([ATTACK]) and adds_up(), [dealt(), lost()])
	foe(Vector2(40, 0), 1.0)
	await attack(1)
	ok("a_kill_counts_what_was_left", adds_up(), [dealt(), lost()])

	await start(0, ["viper_fang"])
	foe(Vector2(60, 0))
	await attack(1, 120)
	ok("poison", only([ATTACK, AILMENTS]) and adds_up(), [dealt(), lost()])
	foes[0].StatusManager.ApplyEffect(BLEED, 4.0, 0.0)
	var before: float = dealt()[AILMENTS]
	for i in 2: foes[0].StatusManager.ApplyEffect(BLEED, 4.0, 0.0)
	ok("anothers_rupture", absf(dealt()[AILMENTS] - before - 12.0) < 0.01, dealt())

	await start(1)
	foe(Vector2(40, 0))
	await attack(3)
	ok("the_bladesmiths_rupture", only([ATTACK, POWER]) and absf(dealt()[POWER] - 12.0) < 0.01 and adds_up(), [dealt(), lost()])

	await start(2)
	foe(Vector2(60, 0))
	await attack(1, 120)
	ok("the_acolytes_flames", only([ATTACK, POWER]) and adds_up(), [dealt(), lost()])
	hero.DebugFireball(Vector2.RIGHT)
	await ticks(120)
	ok("the_fireball", only([ATTACK, POWER]) and adds_up(), [dealt(), lost()])

	await start(0, ["solar_core"])
	foe(Vector2(60, 0))
	await attack(1, 120)
	ok("a_relics_flames", only([ATTACK, AILMENTS]) and adds_up(), [dealt(), lost()])

	await start(5)
	foe(Vector2(60, 0))
	foe(Vector2(60, 70))
	await attack(1)
	ok("the_stormcantors_arc", only([ATTACK, POWER]) and adds_up(), [dealt(), lost()])
	await start(0, ["stormglass_vial"])
	foe(Vector2(60, 0))
	foe(Vector2(60, 70))
	await attack(1)
	ok("a_relics_arc", only([ATTACK, RELICS]) and adds_up(), [dealt(), lost()])

	await start(0)
	foe(Vector2(60, 0))
	hero.GrantActiveItem("astral_burst", -1)
	hero.DebugUseActive()
	await ticks(10)
	ok("an_active_item", only([RELICS]) and adds_up(), [dealt(), lost()])
	await start(0)
	foe(Vector2(30, 0))
	Input.action_press("place_bomb")
	await ticks(2)
	Input.action_release("place_bomb")
	await ticks(200)
	ok("a_bomb", only([BOMBS]) and adds_up(), [dealt(), lost()])

	# Every hero, with relics of every kind. The Wanderer's star is the attack itself, only stronger
	for h in 8:
		await start(h, ["rubber_core", "splinterglass", "stormglass_vial", "second_hand", "viper_fang"])
		if h == 7:   # only the body cuts
			Input.action_press("dash")
			await ticks(2)
			Input.action_release("dash")
			await ticks(60)
		for at: Vector2 in [Vector2(45, 0), Vector2(60, 50), Vector2(60, -60)]: foe(at)
		await attack(10, 25)
		await ticks(90)
		ok("all_of_it_%d" % h, dealt()[ATTACK] > 0.0 and (dealt()[POWER] > 0.0) == (h != 0) and dealt()[RELICS] > 0.0 and adds_up(), [dealt(), lost()])

	# Wards and coins
	await start(3)
	hero.DebugInvincible = false
	hero.TakeDamage(1)
	await ticks(5)
	gm.EndRun(false)
	await ticks(5)
	ok("a_broken_ward", gm.DebugRunHistory()[-1].Wards == "1", gm.DebugRunHistory()[-1])
	await start(6)
	hero.DebugInvincible = false
	hero.TakeDamage(1)
	await ticks(5)
	gm.EndRun(false)
	await ticks(5)
	ok("coins_for_a_hit", gm.DebugRunHistory()[-1].Coins == "3", gm.DebugRunHistory()[-1].Coins)

	# Continue goes on; a save from before anything was counted stays unknown
	await start(0)
	foe(Vector2(60, 0))
	await attack(2)
	var first := sum()
	gm.ReturnToMenu()
	await ticks(70)
	gm.ContinueSavedRun()
	await ticks(130)
	hero = get_first_node_in_group("player")
	ok("kept_over_the_break", first > 0.0 and absf(sum() - first) < 0.01, [first, sum()])
	foes.clear(); full.clear()
	foe(Vector2(60, 0))
	await attack(1)
	ok("and_goes_on", absf(sum() - first - lost()) < 0.01 and lost() > 0.0)
	gm.ReturnToMenu()
	await ticks(70)
	gm.DebugFinishSaving()
	var save := FileAccess.get_file_as_string(SAVE).replace("\"Dealt\"", "\"Unknown\"")
	var file := FileAccess.open(SAVE, FileAccess.WRITE)
	file.store_string(save)
	file.close()
	gm.ContinueSavedRun()
	await ticks(130)
	hero = get_first_node_in_group("player")
	foe(Vector2(60, 0))
	await attack(1)
	gm.EndRun(true)
	await ticks(5)
	ok("an_old_save_is_not_known", dealt().is_empty() and gm.DebugRunHistory()[-1].Damage == "" and gm.DebugRunHistory()[-1].Partial == "0", dealt())
	finish()
