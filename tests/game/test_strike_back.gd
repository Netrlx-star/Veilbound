extends SceneTree

# A hit costs something: a struck Chaser stays where it is (only its picture jolts), Rally has to be earned with three swings or two shots,
# one attack counts once however many foes it hits, a heart fills the wound, and nobody is caught in a corner because foes stand firm.

const WANDERER := 0
const BLADESMITH := 1
const PYRE := 2
const FREEZE := 5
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

func room() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c.CurrentRoom
	return null

func start(hero_class: int) -> void:
	gm.DebugUnlockAll()
	gm.SelectedClass = hero_class
	gm.DebugSetNextSeed("11")
	gm.StartNewRun()
	await ticks(130)
	hero = get_first_node_in_group("player")
	hero.global_position = room().global_position + Vector2(640, 360)
	await ticks(2)

func foe(kind: String, at: Vector2, health := 900.0) -> Node2D:
	var e: Node2D = load("res://scenes/enemies/%sEnemy.tscn" % kind).instantiate()
	e.SpawnSeed = 5
	e.IsSummon = true          # no champion
	room().add_child(e)
	e.global_position = at
	e.MaxHealth = health
	e.DebugSetHealth(health)
	return e

func clear() -> void:
	for n in get_nodes_in_group("enemies"): n.queue_free()
	await ticks(3)

## Loses health now, whatever protects the hero for the moment.
func wound(half_hearts: int) -> void:
	await clear()
	await ticks(80)
	hero.DebugSetHealthPool(12)
	hero.TakeDamage(half_hearts)
	await ticks(1)

func hp() -> int: return hero.DebugSnapshot()["hp"]

## Pushes a foe with real attacks; returns how far its body went and how far its picture jumped.
func strike(kind: String) -> Vector2:
	await clear()
	var e := foe(kind, hero.global_position + Vector2(48, 0))
	await ticks(1)
	var from := e.global_position.x
	var far := 0.0
	var picture := 0.0
	hero.DebugAttack(Vector2.RIGHT)
	for i in 20:
		await physics_frame
		far = maxf(far, e.global_position.x - from)
		picture = maxf(picture, e.DebugPicture()["offset"].x)
	return Vector2(far, picture)

func run() -> void:
	await ticks(20)
	await start(BLADESMITH)
	var chaser := await strike("Chaser")
	ok("a_struck_chaser_stands", chaser.x < 1.0, chaser)
	ok("but_its_picture_jolts", chaser.y >= 4.0, chaser)
	var slime := await strike("Slime")
	var shooter := await strike("Shooter")
	ok("a_slime_gives_a_little", slime.x > 1.0 and slime.x < shooter.x * 0.5, "%s %s" % [slime, shooter])
	ok("others_fly_as_before", shooter.x > 25.0, shooter)

	# Three swings, each through three foes
	await wound(4)
	for i in 3: foe("Chaser", hero.global_position + Vector2(46, -24 + 24 * i))
	await ticks(1)
	var before := hp()
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(12)
	ok("a_swing_through_three_counts_once", hero.DebugRallyPoints == 2 and hp() == before, "%d %d" % [hero.DebugRallyPoints, hp()])
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(12)
	ok("two_swings_pay_nothing", hp() == before)
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(12)
	ok("the_third_pays_half_a_heart", hp() == before + 1 and hero.DebugRallyPoints == 0, "%d of %d" % [hp(), before])

	# A new wound, a heart, and time
	await wound(2)
	hero.DebugStrikeBack(true)
	ok("counted", hero.DebugRallyPoints == 2)
	await ticks(80)
	hero.TakeDamage(1)
	ok("a_new_wound_starts_the_count_again", hero.DebugRallyPoints == 0)
	hero.UseHeart(2)
	before = hp()
	for i in 3: hero.DebugStrikeBack(true)
	ok("what_a_heart_healed_cannot_be_won", hp() == before + 1, "%d of %d" % [hp(), before])
	for i in 9: hero.DebugStrikeBack(true)
	ok("then_nothing_is_left", hp() == before + 1)
	await wound(2)
	hero.DebugStrikeBack(true)
	await ticks(155)
	before = hp()
	ok("time_ends_it", hero.DebugRallyPoints == 0)
	for i in 6: hero.DebugStrikeBack(true)
	ok("too_late_pays_nothing", hp() == before)

	# The sets
	for id in ["thorned_rosary", "bloodlust_sigil", "vampiric_thorn"]: hero.GrantRelic(id)
	await wound(3)
	before = hp()
	for i in 2: hero.DebugStrikeBack(true)
	ok("bloodsworn_needs_two_swings", hp() == before + 1)

	# Shots
	await start(WANDERER)
	hero.DebugAddMod(6, 0, 2.0, "test")   # three tears a shot
	await wound(4)
	var shots: int = hero.DebugSnapshot()["multishot"]
	foe("Turret", hero.global_position + Vector2(60, 0))
	await ticks(1)
	before = hp()
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(25)
	ok("a_volley_counts_once", shots == 3 and hero.DebugRallyPoints == 3 and hp() == before, "%d tears, %d" % [shots, hero.DebugRallyPoints])
	hero.DebugAttack(Vector2.RIGHT)
	await ticks(25)
	ok("the_second_shot_pays", hp() == before + 1)

	await start(PYRE)
	await wound(3)
	foe("Turret", hero.global_position + Vector2(70, 0))
	await ticks(1)
	before = hp()
	hero.ReleaseFireball(Vector2.RIGHT)
	await ticks(25)
	ok("a_full_fireball_pays_at_once", hp() == before + 1, "%d of %d" % [hp(), before])

	# Out of a corner: the slowest hero, two Chasers and a Slime in front
	await start(PYRE)
	var speed: float = hero.DebugSnapshot()["speed"]
	var corner: Vector2 = room().global_position + Vector2(110, 130)
	for lane in 3:
		await clear()
		hero.global_position = corner
		foe("Chaser", corner + Vector2(70, 10))
		foe("Chaser", corner + Vector2(10, 70))
		foe("Slime", corner + Vector2(80, 80))
		await ticks(20)
		var keys: Array = [["move_right"], ["move_down"], ["move_right", "move_down"]][lane]
		for k: String in keys: Input.action_press(k)
		var out := -1.0
		for i in 180:
			await physics_frame
			if hero.global_position.distance_to(corner) > 220.0: out = i / 60.0; break
		for k: String in keys: Input.action_release(k)
		ok("out_of_the_corner_%s" % "_".join(keys), out > 0.0 and out < 2.5, "%.1f s at %.0f px/s" % [out, speed])

	# A freeze ends a leap: after the thaw the Slime warns again before it leaps
	await clear()
	hero.global_position = room().global_position + Vector2(300, 360)
	var slime2 := foe("Slime", hero.global_position + Vector2(300, 0))
	for i in 400:
		await physics_frame
		if slime2.velocity.length() > 60.0: break
	var leapt: float = slime2.velocity.length()
	slime2.StatusManager.ApplyEffect(FREEZE, 0.5, 0.0)
	await ticks(3)
	var fastest := 0.0
	for i in 45:   # the thaw and a moment more, shorter than its next wind-up
		await physics_frame
		fastest = maxf(fastest, slime2.velocity.length())
	ok("a_freeze_ends_a_leap", leapt > 60.0 and fastest < 5.0, "%.0f then %.0f" % [leapt, fastest])

	# The dead win nothing back, also with a shot still in the air
	await wound(3)
	for i in 2: hero.DebugStrikeBack(true)
	await ticks(80)
	hero.TakeDamage(99)
	for i in 3: hero.DebugStrikeBack(true)
	ok("the_dead_win_nothing_back", hp() == 0, hp())
	finish()
