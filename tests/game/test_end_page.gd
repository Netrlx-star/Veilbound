extends SceneTree

# "YOUR RUN" beside the end screen: it says what is stored, also for a hero without relics, one with twenty, after a win and a death,
# for every hero's own kind of health, and both windows fit the screen at every text size.

const MANY: Array[String] = ["viper_fang", "solar_core", "rubber_core", "splinterglass", "stormglass_vial", "second_hand", "folded_veil", "death_scythe", "hollow_comet",
	"gargoyle_pup", "soul_vessel", "astral_boots"]

var gm: Node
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
func over() -> Node: return current_scene.find_child("GameOverScreen", true, false)
func part(name: String) -> Node: return over().find_child(name, true, false)
func text(name: String) -> String: return part(name).text if part(name) != null else ""
func stored() -> Dictionary: return gm.DebugRunHistory()[-1]

func start(hero: int, relics: Array[String]) -> Node:
	paused = false
	gm.SelectedClass = hero
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("77")
	gm.StartNewRun()
	await ticks(100)
	var p: Node = get_first_node_in_group("player")
	for r in relics: p.GrantRelic(r)
	await ticks(5)
	return p

func hit(p: Node, times: int) -> void:
	var f: Node = load("res://scenes/enemies/FlyEnemy.tscn").instantiate()
	f.ChaseRange = 0.0
	current_scene.get_children().filter(func(c: Node) -> bool: return c.has_method("DebugRoomItems"))[0].CurrentRoom.add_child(f)
	f.global_position = p.global_position + Vector2(50, 0)
	f.set_physics_process(false)
	f.DebugSetHealth(5000.0)
	for i in times:
		p.DebugAttack(Vector2.RIGHT)
		await ticks(25)
	f.queue_free()

func end(won: bool) -> void:
	gm.EndRun(won)
	await ticks(5)

func shares_match() -> bool:
	var amounts: Array = Array(stored().Damage.split(",")).map(func(s: String) -> float: return float(s))
	var sum: float = amounts.reduce(func(a: float, b: float) -> float: return a + b, 0.0)
	amounts.sort()
	amounts.reverse()
	var strips: Array = over().find_child("RunPanel", true, false).get_children().filter(func(c: Node) -> bool: return "Ratio" in c)
	if strips.size() != mini(3, amounts.filter(func(a: float) -> bool: return a > 0.0).size()): return false
	for i in strips.size():
		if absf(strips[i].Ratio - amounts[i] / sum) > 0.001: return false
	return strips.size() > 0

func run() -> void:
	await ticks(10)
	gm.DebugUnlockAll()
	await start(0, [])
	await end(false)
	ok("without_relics", text("BuildName") == "Wanderer" and text("RelicName") == "No relics" and part("Relics") == null)
	ok("nothing_hit_no_bars", part("RunPanel").get_children().all(func(c: Node) -> bool: return not "Ratio" in c))
	ok("one_attack", text("Attack") == "One attack 4 · every 0.36 s", text("Attack"))

	var p: Node = await start(0, ["viper_fang", "solar_core", "splinterglass"])
	await hit(p, 6)
	p.DebugInvincible = false
	p.TakeDamage(1)
	await end(true)
	ok("named_after_its_pair", text("BuildName") == "Caustic Flame · Wanderer", text("BuildName"))
	ok("shares", shares_match(), stored().Damage)
	ok("says_what_is_stored", text("Attack") == stored().Attack and text("Attack").contains(">"), text("Attack"))
	ok("health", text("Health").begins_with("Lost %s" % ("half a heart" if stored().HealthLost == "1" else "?")) and text("Health").contains("Lowest: 2½ hearts, floor 1"), text("Health"))
	var icons := part("Relics").get_children()
	ok("relics_in_order", icons.map(func(c: Node) -> String: return c.name) == ["viper_fang", "solar_core", "splinterglass"])
	icons[1].grab_focus()
	await ticks(2)
	ok("the_name_of_a_relic", text("RelicName") == "Solar Core", text("RelicName"))
	icons[1].release_focus()
	await ticks(2)
	ok("and_gone_again", text("RelicName").begins_with("3 relics"))

	for h: Array in [[2, "Full fireball"], [7, "Blade"]]:
		await start(h[0], [])
		await end(false)
		ok("two_lines_%d" % h[0], text("Attack").contains("\n" + h[1]), text("Attack"))
	p = await start(3, [])
	p.TakeDamage(1)
	await end(false)
	ok("wards", text("Health") == "Wards broken: 1", text("Health"))
	p = await start(6, [])
	p.TakeDamage(1)
	await end(false)
	ok("coins", text("Health") == "Coins paid for hits: 3", text("Health"))

	for size: int in 3:
		root.get_node("SettingsManager").SetTextSize(size)
		for h: int in [0, 7]:
			var many := MANY.duplicate()
			p = await start(h, many)
			await hit(p, 8)
			p.TakeDamage(1)
			for step: Array in [["secrets_found", 10], ["deflects", 50], ["purchases", 10], ["kills", 2500], ["champion_kills", 25], ["obstacles", 100]]: gm.DebugAddCounter(step[0], step[1])
			await end(h == 0)
			await ticks(100)
			var both: Control = over().get_node("%PanelContainer").get_parent()
			ok("fits_%d_%d" % [size, h], both.size.y <= 716.0 and both.size.x <= 1270.0 and part("RunFrame").is_visible_in_tree(), both.size)
	root.get_node("SettingsManager").SetTextSize(1)
	finish()
