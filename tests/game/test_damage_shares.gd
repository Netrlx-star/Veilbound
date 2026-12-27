extends SceneTree

# A damage relic is worth the same share to every hero, in whatever order it is picked up; more shots share the damage out;
# a blade and the charged fireball swing harder instead; the Damage stat itself, and with it the familiars, keep theirs.

const DAMAGE := 1
const MULTISHOT := 6
const HEROES := {0: 4.0, 1: 6.5, 5: 2.8, 7: 3.64}   # Wanderer, Bladesmith, Stormcantor, the Sundered's soul form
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

func ticks(n: int) -> void:
	for i in n: await physics_frame

func start(hero_class: int) -> void:
	gm.DebugUnlockAll()
	gm.SelectedClass = hero_class
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ticks(130)
	hero = get_first_node_in_group("player")

func stat(what: String) -> float: return hero.DebugSnapshot()[what]

func near(a: float, b: float) -> bool: return absf(a - b) < 0.011

## The damage of everything one attack sends out. The Wanderer's 4th attack is stronger, so it is never that one.
func attack(charged := false) -> Array[float]:
	for p in get_nodes_in_group("player_projectiles"): p.queue_free()
	await ticks(20)
	if charged: hero.DebugFireball(Vector2.UP)
	else: hero.DebugAttack(Vector2.UP)
	await ticks(1)
	var out: Array[float] = []
	for n in current_scene.get_children():
		if n.is_queued_for_deletion() or not ("SweepDegrees" in n or n.is_in_group("player_projectiles")): continue
		out.append(n.Damage)
	return out

func run() -> void:
	await ticks(20)
	for h: int in HEROES:
		await start(h)
		var base: float = HEROES[h]
		ok("base_%d" % h, near(stat("damage"), base), stat("damage"))
		hero.GrantRelic("veil_tear")
		ok("veil_tear_is_a_fifth_%d" % h, near(stat("damage"), base * 1.2), stat("damage"))
		hero.GrantRelic("heavy_reliquary")
		ok("shares_add_up_%d" % h, near(stat("damage"), base * 1.45), stat("damage"))

	# The order of picking never matters
	var ends: Array[Vector2] = []
	for order: Array in [["quickening_shard", "twin_prism", "ghost_needle", "trinity_core"], ["trinity_core", "ghost_needle", "twin_prism", "quickening_shard"]]:
		await start(0)
		for id: String in order: hero.GrantRelic(id)
		ends.append(Vector2(stat("damage"), stat("fire_rate")))
	ok("the_order_never_matters", ends[0].is_equal_approx(ends[1]) and near(ends[0].x, 4.0 * 1.12) and near(ends[0].y, 0.36 * 0.8 * 0.92), ends)

	# A volley, a blade, a fireball
	const TEARS := {1: 1.0, 2: 0.7, 3: 0.55, 4: 0.47, 5: 0.4, 8: 0.25}
	const BLADE := {1: 1.0, 2: 1.15, 3: 1.2, 4: 1.35, 5: 1.35, 8: 1.35}
	for h: int in [0, 1, 2]:
		for n: int in TEARS:
			await start(h)
			hero.DebugAddMod(MULTISHOT, 0, n - 1.0, "test")
			var want: float = stat("damage") * (BLADE[n] if h == 1 else TEARS[n])
			var got := await attack()
			ok("attack_of_%d_with_%d" % [h, n], got.size() == (1 if h == 1 else n) and got.all(func(d: float) -> bool: return near(d, want)), "%s, expected %s" % [got, want])
			if h == 2:
				got = await attack(true)
				ok("fireball_with_%d" % n, got.size() == 1 and near(got[0], stat("damage") * 3.0 * BLADE[n]), got)
	await start(1)
	hero.GrantRelic("twin_prism"); hero.GrantRelic("hollow_comet")
	var swing := await attack()
	ok("the_blade_echo_has_the_bonus_too", swing.size() == 2 and near(swing.min(), 6.5 * 1.15 * 0.4) and near(swing.max(), 6.5 * 1.15), swing)
	ok("the_stat_stays", near(stat("damage"), 6.5))

	# The Bloodbound Dagger keeps its ten full tears
	await start(0)
	hero.GrantRelic("twin_prism"); hero.GrantRelic("trinity_core")
	hero.GrantActiveItem("bloodbound_dagger", -1)
	await ticks(20)
	hero.DebugUseActive()
	await ticks(1)
	var tears := get_nodes_in_group("player_projectiles")
	ok("the_dagger_keeps_its_damage", tears.size() == 10 and tears.all(func(t: Node) -> bool: return near(t.Damage, 4.0)), tears.size())

	# The Sundered's body
	await start(7)
	Input.action_press("move_up"); Input.action_press("dash")
	await ticks(3)
	Input.action_release("dash"); Input.action_release("move_up")
	await ticks(25)
	ok("the_body_keeps_its_share", near(stat("damage"), 6.5 * 0.85), stat("damage"))

	# The Gilded Edge: a share for each five coins, with an end
	await start(0)
	hero.GrantRelic("gilded_edge")
	for pair: Array in [[4, 1.0], [50, 1.15], [99, 1.285], [500, 1.3]]:
		hero.DebugSetCoins(pair[0])
		await ticks(30)
		ok("gilded_edge_%d_coins" % pair[0], near(stat("damage"), 4.0 * pair[1]), stat("damage"))
	hero.GrantRelic("tithe_purse")
	await ticks(30)
	hero.DebugSetCoins(505)
	await ticks(30)
	ok("usurers_blade_goes_further", near(stat("damage"), 4.0 * 1.45), stat("damage"))
	finish()
