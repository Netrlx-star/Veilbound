extends SceneTree

# The bosses' other faces. Which floors have one is dealt by the seed; the fights below run in the boss's own room.
# - Dealing: one of the first two bosses of every three floors, about half and half, turned around on floors 4 to 6, never the third.
# - Off in Trials, stations, the demo and runs from an older dungeon; on in the Daily Rite.
# - The known bosses' shuffles are what they were; a form begins each phase with its own move.
# - The Quenched Goliath: his names, his stones (cover for both, never in the way for good), his slab, the shards, and that nothing of it outlives him.
# - The Moulted Weaver: her names, and her skin. It is a shadow until its warning; then one blow breaks it and feeds her meter, or it fires.

const WEAVER_CLASS := "ShadowWeaverBoss"
const CONE := 3
const BREAK_FOR_SKIN := 35.0

var gm: Node
var lab: RefCounted
var boss: Node
var results: Array[String] = []

func ok(label: String, cond: bool, detail: Variant = "") -> void:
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
	lab = load("res://scripts/bosses/spine/BossLab.cs").new()
	run()

func ticks(n: int) -> void:
	for i in n: await physics_frame

func until(done: Callable, seconds: float) -> bool:
	for i in int(seconds * 60.0):
		if done.call(): return true
		await physics_frame
	return done.call()

func live(group: String) -> Array: return get_nodes_in_group(group).filter(func(n: Node) -> bool: return not n.is_queued_for_deletion())
func pl() -> Node: return live("player")[0]
func rm() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null

func shown(text: String) -> bool:
	return current_scene.find_children("*", "Label", true, false).any(func(l: Label) -> bool: return text in l.text)

func skins() -> Array: return live("boss_husks").filter(func(h: Node) -> bool: return not h.IsGone)
func cones() -> Array: return live("boss_telegraphs").filter(func(d: Node) -> bool: return d.Kind == CONE and d.modulate.a > 0.99)
func tears() -> Array: return live("enemy_projectiles").filter(func(p: Node) -> bool: return p.visible)
func step() -> int: return int(boss.DebugRunner().get_slice(":", 2)) if boss.DebugRunner() != "" else -1

func new_run(seed_text: String, version: int = 0) -> void:
	gm.EndRun(false)
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(seed_text)
	if version > 0: gm.DebugNextVersion(version)
	gm.StartNewRun()
	await ticks(110)

# ── Which floors ──

func dealing() -> void:
	var on_first := 0
	var bad := 0
	var turned := 0
	var same_later := 0
	for i in 3000:
		var s := str(i * 7919 + 13)
		var f: Array[String] = [""]
		for floor_no in range(1, 10): f.append(lab.FormOn(s, floor_no))
		if f[1] != "": on_first += 1
		if (f[1] == "") == (f[2] == "") or (f[4] == "") == (f[5] == "") or (f[7] == "") == (f[8] == ""): bad += 1
		if f[3] + f[6] + f[9] != "" or not (f[1] in ["", "quenched"] and f[2] in ["", "moulted"] and f[4] in ["", "quenched"] and f[5] in ["", "moulted"]): bad += 1
		if f[1] != f[4]: turned += 1
		if f[1] == f[7]: same_later += 1
	ok("one_of_two_in_every_three_floors", bad == 0, bad)
	ok("half_and_half", on_first >= 1410 and on_first <= 1590, "%.1f%% on floor 1" % (on_first / 30.0))
	ok("floors_4_to_6_turn_it_around", turned == 3000, turned)
	ok("floors_7_to_9_are_dealt_anew", same_later > 1350 and same_later < 1650, same_later)

func where_it_is_on() -> void:
	var has := func() -> String: return gm.DebugBossForm(1) + gm.DebugBossForm(2)
	await new_run("31337")
	ok("on_in_a_run", has.call() in ["quenched", "moulted"], has.call())
	await new_run("31337", 4)
	ok("off_in_a_run_from_version_4", has.call() == "", has.call())
	gm.EndRun(false)
	gm.DebugStartDaily("2026-12-26")
	await ticks(110)
	ok("on_in_the_daily_rite", has.call() in ["quenched", "moulted"], has.call())
	gm.EndRun(false)
	gm.DebugStartTrial("oath_of_steel")
	await ticks(110)
	ok("off_in_a_trial", has.call() == "", has.call())
	gm.EndRun(false)
	gm.get_node("Showcase").Start(3)
	await ticks(110)
	ok("off_at_a_station", has.call() == "", has.call())
	gm.get_node("Showcase").Leave()
	await ticks(30)

# ── What they do ──

func decks() -> void:
	var now := ""
	for b: Array in [["BossEnemy", 2], [WEAVER_CLASS, 3], ["VeilSovereignBoss", 4]]:
		for i in range(1, 21):
			for floor_no in [1, 2, 3, 4]:
				for phase in b[1]: now += lab.DeckSequence(b[0], str(i * 7919), floor_no, phase, 20, "alternate") + "\n"
	ok("the_known_bosses_shuffle_as_before", now.sha256_text().left(16) == "70e415272a001d86", now.sha256_text().left(16))
	var first := {0: "veil_step", 1: "veil_step2", 2: "veil_step2"}
	var wrong := 0
	for i in range(1, 201):
		for phase: int in first:
			var picks: PackedStringArray = lab.DeckSequence(WEAVER_CLASS + ":moulted", str(i * 31), 2, phase, 9, "far").get_slice("|", 0).split(",")
			if picks[0] != first[phase]: wrong += 1
	ok("her_step_opens_every_phase", wrong == 0, wrong)
	var parts: Array[String] = []
	for phase in 3: parts.append(lab.Deck(WEAVER_CLASS + ":moulted", phase))
	ok("her_decks", parts == ["veil_step,veil_step,veil_step,silk_snare,spindle_spiral,spindle_spiral|veil_step",
		"veil_step2,veil_step2,veil_step2,silk_snare,spindle_spiral,egg_clutch,loom_lattice,loom_lattice|veil_step2",
		"veil_step2,veil_step2,silk_snare2,spindle_spiral2,egg_clutch,loom_lattice2,widows_crown,widows_crown|veil_step2"], parts)
	for i in range(1, 201):
		for phase in 2:
			var picks: PackedStringArray = lab.DeckSequence("BossEnemy:quenched", str(i * 31), 1, phase, 9, "far").get_slice("|", 0).split(",")
			if phase == 0 and picks[0] != "slab_heave": wrong += 1
	ok("his_slab_opens_the_fight", wrong == 0, wrong)
	ok("his_decks", lab.Deck("BossEnemy:quenched", 0) == "crater_leap,crater_leap,slab_heave,slab_heave,knuckle_sweep,knuckle_sweep|slab_heave"
		and lab.Deck("BossEnemy:quenched", 1).begins_with("twin_leap,twin_leap,cinder_rain,slab_heave2,slab_heave2,knuckle_sweep,knuckle_sweep|"), [lab.Deck("BossEnemy:quenched", 0), lab.Deck("BossEnemy:quenched", 1)])
	ok("the_audit_finds_nothing", lab.AuditAll() == "", lab.AuditAll())

# ── The Moulted Weaver ──

## A seed whose second floor has her.
func her_seed() -> String:
	for i in range(1, 50):
		if lab.FormOn(str(i), 2) == "moulted": return str(i)
	return ""

func to_her() -> void:
	await new_run(her_seed())
	gm.NextFloor()
	await ticks(100)
	pl().DebugInvincible = true
	rm().EnterRoom(rm().DebugFindRoom(2), "center")
	await ticks(5)
	for e in live("enemies"):
		if e.has_method("DebugEndIntro"): boss = e

## The known Goliath draws nothing for stones: his blasts fall where they fell before there were forms.
func his_old_numbers() -> void:
	await new_run(his_seed(), 4)
	pl().DebugInvincible = true
	rm().EnterRoom(rm().DebugFindRoom(2), "center")
	await ticks(5)
	for e in live("enemies"):
		if e.has_method("DebugEndIntro"): boss = e
	boss.DebugHoldAttacks = true
	await ticks(120)
	boss.DebugEndIntro()
	ok("the_known_one_draws_nothing", boss.Form == "" and boss.DebugParamsUntouched() and stones().is_empty(), boss.Form)

func names() -> void:
	ok("she_is_the_form", boss.Form == "moulted")
	ok("the_splash_says_her_name", shown("THE MOULTED WEAVER") and shown("What she sheds still hunts."))
	ok("the_records_keep_the_known_name", boss.DisplayName == "THE SHADOW WEAVER", boss.DisplayName)
	boss.DebugHoldAttacks = true
	boss.DebugEndIntro()
	boss.TakeDamage(1.0, false)
	await ticks(2)
	ok("the_health_bar_says_her_name", shown("💀  THE MOULTED WEAVER"))

## She begins her step from a fixed place, the hero below her; returns when her skin lies there.
func shed(move: String = "veil_step") -> Node:
	await until(func() -> bool: return boss.DebugRunner() == "" and tears().is_empty(), 8.0)
	var mid: Vector2 = rm().CurrentRoom.global_position + Vector2(640, 360)
	boss.global_position = mid + Vector2(0, -90)
	boss.velocity = Vector2.ZERO
	pl().global_position = mid + Vector2(60, 90)
	await ticks(2)
	boss.DebugForceAttack(move)
	await until(func() -> bool: return not skins().is_empty(), 2.0)
	return skins()[0] if not skins().is_empty() else null

func skin() -> void:
	var from: Vector2 = rm().CurrentRoom.global_position + Vector2(640, 270)
	var h := await shed()
	if h: ok("the_skin_lies_where_she_was", h != null and h.global_position.distance_to(from) < 8.0, h.global_position - from if h else "none")
	if h == null: return
	from = h.global_position
	# A shadow at first: a blade, a bomb and a tear go through
	h.Break()
	await until(func() -> bool: return step() == 2, 3.0)
	h.Break()
	ok("before_its_warning_nothing_breaks_it", not h.IsGone and not h.Awake and boss.BreakMeter == 0.0, boss.BreakMeter)
	await until(func() -> bool: return step() >= 4, 3.0)
	await ticks(2)
	ok("then_it_warns_from_where_it_lies", h.Awake and cones().size() == 1 and cones()[0].global_position.distance_to(from) < 2.0 and root.get_node("AudioManager").DebugPlayed("WarnHusk") == 1)
	ok("she_stands_still_meanwhile", boss.global_position.distance_to(from) > 150.0 and boss.velocity == Vector2.ZERO)
	for t in tears(): t.Despawn()
	await until(func() -> bool: return not tears().is_empty(), 2.0)
	await ticks(1)
	ok("three_tears_come_out_of_it", tears().size() == 3 and tears().all(func(t: Node) -> bool: return t.global_position.distance_to(from) < 40.0 and absf(t.Speed - 210.0 * boss.SpeedMult) < 0.1), tears().map(func(t: Node) -> String: return "%.0f px %.1f" % [t.global_position.distance_to(from), t.Speed]))
	ok("and_it_is_gone", skins().is_empty())
	# Its tears name it
	pl().DebugInvincible = false
	pl().DebugSetHealthPool(40)
	pl().global_position = from + tears()[1].Direction * 90.0
	await until(func() -> bool: return pl().DebugHurtBy != "", 2.0)
	ok("the_end_page_would_name_it", pl().DebugHurtBy == "the Moulted Weaver's empty skin", pl().DebugHurtBy)
	# Her own body is not the skin
	h = await shed()
	await until(func() -> bool: return step() >= 4, 4.0)
	pl().DebugSetHealthPool(40)
	pl().DebugInvincible = false
	pl().global_position = boss.global_position + Vector2(30, 0)
	await until(func() -> bool: return pl().DebugSnapshot()["hp"] < 40, 0.4)
	ok("her_touch_is_hers", pl().DebugHurtBy == "the Moulted Weaver", pl().DebugHurtBy)
	pl().DebugInvincible = true
	pl().DebugSetHealthPool(40)

	# From phase 2 on five tears
	h = await shed("veil_step2")
	await until(func() -> bool: return step() == 4, 4.0)
	for t in tears(): t.Despawn()
	await until(func() -> bool: return not tears().is_empty(), 2.0)
	ok("five_with_her_second_step", tears().size() == 5, tears().size())

	# Broken in its warning: each thing that breaks silk does it
	for by: String in ["slash", "tear", "bomb", "homing"]:
		h = await shed()
		await until(func() -> bool: return h.Awake, 4.0)
		for t in tears(): t.Despawn()
		var before: float = boss.BreakMeter
		match by:
			"slash": h.Break()
			"bomb":
				var bomb: Node = load("res://scenes/items/BombEntity.tscn").instantiate()
				bomb.FuseTime = 0.05
				rm().CurrentRoom.add_child(bomb)
				bomb.global_position = h.global_position + Vector2(100, 0)
				await until(func() -> bool: return h.IsGone, 0.4)
			"homing":
				# She stands to the side, nearer than the skin: the tear has to stay with the skin it was aimed at
				pl().GrantRelic("hollow_comet")
				boss.global_position = h.global_position + Vector2(90, 100)
				pl().global_position = h.global_position + Vector2(0, 130)
				Input.action_press("shoot_up")
				await until(func() -> bool: return h.IsGone, 0.55)
				Input.action_release("shoot_up")
			"tear":
				pl().global_position = h.global_position + Vector2(0, 70)
				Input.action_press("shoot_up")
				await until(func() -> bool: return h.IsGone, 0.5)
				Input.action_release("shoot_up")
		await ticks(1)
		ok(by + "_breaks_it", not is_instance_valid(h) or h.IsGone)
		ok(by + "_feeds_her_meter", absf(boss.BreakMeter - before - BREAK_FOR_SKIN) < 2.0, boss.BreakMeter - before)
		ok(by + "_takes_its_warning_away", cones().is_empty(), cones().size())
		var most := 0
		while step() >= 4 or boss.DebugRunner().contains("Recovery"):
			most = maxi(most, tears().size())
			await physics_frame
		ok(by + "_no_tear_comes", most == 0, most)
		await ticks(330)   # her meter runs down again

# ── The Quenched Goliath ──

const SLOWEST := 160.0   # px/s, the Mummer's worst roll

func his_seed() -> String:
	for i in range(1, 50):
		if lab.FormOn(str(i), 1) == "quenched": return str(i)
	return ""

func to_him() -> void:
	await new_run(his_seed())
	pl().DebugInvincible = true
	rm().EnterRoom(rm().DebugFindRoom(2), "center")
	await ticks(5)
	for e in live("enemies"):
		if e.has_method("DebugEndIntro"): boss = e

func stones() -> Array: return live("boss_stones").filter(func(s: Node) -> bool: return not s.IsGone)
func slabs() -> Array: return live("boss_slabs").filter(func(s: Node) -> bool: return not s.IsGone)
func mid() -> Vector2: return rm().CurrentRoom.global_position + Vector2(640, 360)
func lanes_shown() -> Array: return live("boss_telegraphs").filter(func(d: Node) -> bool: return d.Kind == 1 and d.modulate.a > 0.99)

func put_stone(at: Vector2, rise: bool = true) -> Node:
	var s: Node = load("res://scripts/bosses/StoneBlock.cs").new()
	s.Mother = boss
	rm().CurrentRoom.add_child(s)
	s.global_position = at
	if rise: await ticks(34)
	return s

## Nothing going on, no stones, him at `him` and the hero at `at`.
func set_up(him: Vector2, at: Vector2) -> void:
	await until(func() -> bool: return boss.DebugRunner() == "" and slabs().is_empty(), 8.0)
	for s in stones(): s.Fade(0.0)
	for t in tears(): t.Despawn()
	boss.global_position = him
	boss.velocity = Vector2.ZERO
	pl().global_position = at
	await ticks(3)

func his_names() -> void:
	ok("he_is_the_form", boss.Form == "quenched")
	ok("the_splash_says_his_name", shown("QUENCHED GOLIATH") and shown("The stone still obeys."))
	ok("his_records_keep_the_known_name", boss.DisplayName == "VEIL GOLIATH", boss.DisplayName)
	boss.DebugHoldAttacks = true
	boss.DebugEndIntro()
	boss.TakeDamage(1.0, false)
	await ticks(60)
	ok("the_health_bar_says_his_name", shown("💀  QUENCHED GOLIATH"))
	ok("his_entrance_raises_two", stones().size() == 2, stones().size())

func stones_rise() -> void:
	var r: PackedFloat32Array = lab.StoneReport()
	ok("never_more_than_four", r[0] == 4.0, r[0])
	ok("never_close_to_the_hero", r[1] >= 60.0, r[1])
	ok("a_hero_fits_between_two", r[2] >= 90.0 - 0.01, r[2])
	ok("and_past_the_wall", r[3] >= 60.0 - 0.01, r[3])
	ok("hardly_a_landing_without_one", r[4] < 150.0, r[4])

	# A landing: two marks first, no embers, and they don't hurt
	await set_up(mid(), mid() + Vector2(200, 60))
	boss.DebugForceAttack("crater_leap")
	await until(func() -> bool: return boss.DebugAirborne(), 3.0)
	pl().global_position = mid() + Vector2(0, 250)   # out of the circle, or the hero would swallow every ember
	await until(func() -> bool: return not boss.DebugAirborne(), 3.0)
	await ticks(2)
	ok("a_landing_raises_two", stones().size() == 2 and stones().all(func(s: Node) -> bool: return not s.Standing and absf(s.global_position.distance_to(boss.global_position) - 90.0) < 1.0), stones().size())
	await ticks(32)
	ok("no_embers", tears().is_empty(), tears().size())
	ok("half_a_second_later_they_stand", stones().size() == 2 and stones().all(func(s: Node) -> bool: return s.Standing and s.Solid))

	# Solid only once nobody stands in it, then it stops the hero
	await set_up(mid() + Vector2(-300, 0), mid())
	var s := await put_stone(mid())
	ok("not_solid_on_the_hero", s.Standing and not s.Solid)
	pl().global_position = mid() + Vector2(-60, 0)
	await ticks(3)
	Input.action_press("move_right")
	await ticks(60)
	Input.action_release("move_right")
	ok("then_it_stops_the_hero", s.Solid and pl().global_position.x < mid().x - 30.0, pl().global_position.x - mid().x)

	# It goes after ten seconds; he crushes it by walking, and nobody gets anything for it
	s = await put_stone(mid() + Vector2(0, 200), false)
	await ticks(620)
	ok("it_stands_ten_seconds", is_instance_valid(s) and s.Standing)
	await ticks(40)
	ok("and_goes", not is_instance_valid(s) or s.IsGone)
	# But never while a slab is on its way: cover that was there when he aimed stays
	await set_up(mid() + Vector2(-200, 0), mid() + Vector2(100, 0))
	s = await put_stone(boss.global_position + Vector2(100, 0))
	s.Age = 10.5 - 0.4
	pl().DebugInvincible = false
	pl().DebugSetHealthPool(40)
	boss.DebugForceAttack("slab_heave")
	await ticks(40)
	ok("cover_stays_while_he_aims", is_instance_valid(s) and s.Standing and s.Age > 10.5 and lanes_shown()[0].Length < 100.0, s.Age if is_instance_valid(s) else "gone")
	await until(func() -> bool: return slabs().is_empty(), 4.0)
	ok("and_holds", pl().DebugSnapshot()["hp"] == 40, pl().DebugSnapshot()["hp"])
	pl().DebugInvincible = true
	await set_up(mid() + Vector2(-90, 0), mid() + Vector2(250, 0))
	s = await put_stone(mid())
	await until(func() -> bool: return not is_instance_valid(s) or s.IsGone, 4.0)
	ok("he_walks_through_it", (not is_instance_valid(s) or s.IsGone) and boss.BreakMeter == 0.0 and tears().is_empty(), boss.BreakMeter)

func stones_break() -> void:
	for by: String in ["slash", "tears", "bomb"]:
		await set_up(mid() + Vector2(-400, -150), mid() + Vector2(0, 90))
		var s := await put_stone(mid())
		var before: float = boss.BreakMeter
		var shots := 0
		match by:
			"slash":
				var arc: Node = load("res://scripts/player/SwordSlashArc.cs").new()
				arc.SlashDirection = Vector2.UP
				rm().CurrentRoom.add_child(arc)
				arc.global_position = mid() + Vector2(0, 40)
			"tears":
				# Two leave it standing
				s.HitByShot(); s.HitByShot()
				shots = 1 if s.Standing else 0
				Input.action_press("shoot_up")
			"bomb":
				var bomb: Node = load("res://scenes/items/BombEntity.tscn").instantiate()
				bomb.FuseTime = 0.05
				rm().CurrentRoom.add_child(bomb)
				bomb.global_position = mid() + Vector2(60, 0)
		await until(func() -> bool: return not is_instance_valid(s) or s.IsGone, 1.5)
		Input.action_release("shoot_up")
		ok(by + "_break_a_stone", (not is_instance_valid(s) or s.IsGone) and (by != "tears" or shots == 1))
		ok(by + "_feed_his_meter", absf(boss.BreakMeter - before - 10.0) < 1.5, boss.BreakMeter - before)
		await ticks(330)

func slab() -> void:
	# Torn out of the floor: the lane first, then as wide as the lane and at its speed
	await set_up(mid() + Vector2(-200, 0), mid() + Vector2(100, 0))
	boss.DebugForceAttack("slab_heave")
	await ticks(3)
	ok("the_lane_is_warned", lanes_shown().size() == 1 and lanes_shown()[0].Width == 48.0 and slabs().size() == 1 and not slabs()[0].Flying and root.get_node("AudioManager").DebugPlayed("WarnHeave") >= 1)
	await until(func() -> bool: return slabs()[0].Flying, 2.0)
	var s: Node = slabs()[0]
	var was: Vector2 = s.global_position
	await ticks(10)
	ok("its_speed", absf(s.global_position.distance_to(was) - 70.0 * boss.SpeedMult) < 8.0, s.global_position.distance_to(was))
	await until(func() -> bool: return slabs().is_empty(), 4.0)
	ok("it_ends_at_the_wall", rm().CurrentRoom.global_position.x + 1280.0 - 64.0 - was.x > 300.0 and slabs().is_empty())

	# It hurts once, half a heart, and names itself
	await set_up(mid() + Vector2(-200, 0), mid() + Vector2(100, 0))
	pl().DebugInvincible = false
	pl().DebugSetHealthPool(40)
	boss.DebugForceAttack("slab_heave")
	await until(func() -> bool: return pl().DebugHurtBy != "", 3.0)
	await until(func() -> bool: return slabs().is_empty(), 4.0)
	ok("half_a_heart", pl().DebugSnapshot()["hp"] == 39, pl().DebugSnapshot()["hp"])
	ok("the_end_page_names_the_slab", pl().DebugHurtBy == "the Quenched Goliath's slab", pl().DebugHurtBy)
	pl().DebugInvincible = true

	# A closed doorway is no hiding place
	await set_up(mid() + Vector2(0, -60), rm().CurrentRoom.global_position + Vector2(640, 20))
	pl().DebugSetHealthPool(40)
	pl().DebugInvincible = false
	boss.DebugForceAttack("slab_heave")
	await until(func() -> bool: return slabs().size() == 1 and slabs()[0].Flying, 3.0)
	await until(func() -> bool: return slabs().is_empty(), 4.0)
	ok("it_reaches_into_a_doorway", pl().DebugSnapshot()["hp"] == 39, [pl().DebugSnapshot()["hp"], pl().global_position - rm().CurrentRoom.global_position])
	pl().DebugInvincible = true

	# The nearest stone, never the hero's cover
	await set_up(mid() + Vector2(-200, 0), mid() + Vector2(100, 0))
	var cover := await put_stone(boss.global_position + Vector2(100, 0))
	var side := await put_stone(boss.global_position + Vector2(-20, 105))
	boss.DebugForceAttack("slab_heave")
	await ticks(2)
	ok("he_takes_the_stone_beside_him", is_instance_valid(cover) and not cover.IsGone and (not is_instance_valid(side) or side.IsGone) and slabs()[0].From.distance_to(boss.global_position) > 90.0)
	ok("the_lane_ends_at_the_cover", lanes_shown()[0].Length < 100.0, lanes_shown()[0].Length)
	pl().DebugInvincible = false
	pl().DebugSetHealthPool(40)
	await until(func() -> bool: return slabs().is_empty(), 4.0)
	ok("cover_holds_and_breaks", pl().DebugSnapshot()["hp"] == 40 and (not is_instance_valid(cover) or cover.IsGone) and boss.BreakMeter < 0.1, [pl().DebugSnapshot()["hp"], boss.BreakMeter])
	pl().DebugInvincible = true
	var wrong := 0
	for i in 500:
		var hero_at := Vector2.from_angle(i * 0.7) * (60.0 + i % 300)
		var far := hero_at.length()
		if not lab.StandsBetween(Vector2.ZERO, hero_at, hero_at.normalized() * far * 0.5): wrong += 1
		var beside := hero_at.normalized().orthogonal()
		if not lab.StandsBetween(Vector2.ZERO, hero_at, hero_at * 0.5 + beside * 44.0) or lab.StandsBetween(Vector2.ZERO, hero_at, hero_at * 0.5 + beside * 48.0): wrong += 1
		if lab.StandsBetween(Vector2.ZERO, hero_at, -hero_at.normalized() * 60.0) or lab.StandsBetween(Vector2.ZERO, hero_at, hero_at.normalized().orthogonal() * 60.0): wrong += 1
	ok("what_counts_as_cover", wrong == 0, wrong)

	# A blade neither cuts it nor sends it back
	await set_up(mid() + Vector2(-200, 0), mid() + Vector2(150, 0))
	boss.DebugForceAttack("slab_heave")
	await until(func() -> bool: return slabs()[0].Flying, 2.0)
	s = slabs()[0]
	var heading: float = s.rotation
	await until(func() -> bool: return s.global_position.x > mid().x, 2.0)
	var arc: Node = load("res://scripts/player/SwordSlashArc.cs").new()
	arc.SlashDirection = Vector2.LEFT
	rm().CurrentRoom.add_child(arc)
	arc.global_position = s.global_position + Vector2(30, 0)
	await ticks(6)
	ok("no_blade_turns_it", is_instance_valid(s) and s.Flying and not s.IsGone and s.rotation == heading)

	# Two in the second phase
	await set_up(mid() + Vector2(-200, 0), mid() + Vector2(150, 0))
	var thrown := {}
	boss.DebugForceAttack("slab_heave2")
	while boss.DebugRunner() != "":
		for n in slabs():
			if n.Flying: thrown[n.get_instance_id()] = true
		await physics_frame
	ok("two_with_his_second_heave", thrown.size() == 2, thrown.size())

## The slowest hero walks once the aim locks. Returns how much it cost.
func walk_from_slab(him: Vector2, at: Vector2, ways: Array) -> int:
	var worst := 0
	for way: Vector2 in ways:
		await set_up(him, at)
		pl().DebugInvincible = false
		pl().DebugSetHealthPool(40)
		boss.DebugForceAttack("slab_heave")
		await until(func() -> bool: return not lanes_shown().is_empty() and lanes_shown()[0].Locked, 2.0)
		for i in 90:
			pl().global_position += way * SLOWEST / 60.0
			await physics_frame
		worst = maxi(worst, 40 - int(pl().DebugSnapshot()["hp"]))
		pl().DebugInvincible = true
	return worst

func slowest_hero() -> void:
	var origin: Vector2 = rm().CurrentRoom.global_position
	var open: int = await walk_from_slab(mid() + Vector2(-90, 0), mid(), [Vector2.UP, Vector2.DOWN])
	ok("the_slowest_hero_walks_out_of_it", open == 0, open)
	var corner: int = await walk_from_slab(origin + Vector2(180, 180), origin + Vector2(80, 82), [Vector2.RIGHT, Vector2.DOWN])
	ok("out_of_a_corner_too", corner == 0, corner)

func shards() -> void:
	await set_up(mid() + Vector2(-250, 0), mid())
	var near: Array[Node] = []
	for at: Vector2 in [Vector2(0, -90), Vector2(95, 40), Vector2(-95, 45), Vector2(200, 0)]: near.append(await put_stone(mid() + at, false))
	await ticks(34)
	boss.DebugForceAttack("crater_leap")
	await until(func() -> bool: return boss.DebugAirborne(), 3.0)
	await ticks(36)
	var glowing := near.filter(func(s: Node) -> bool: return is_instance_valid(s) and s.Glow > 0.3)
	ok("two_stones_glow_while_he_flies", glowing.size() == 2 and not glowing.has(near[3]), glowing.size())
	await until(func() -> bool: return not boss.DebugAirborne(), 3.0)
	await ticks(3)
	ok("twelve_shards", tears().size() == 12 and tears().all(func(t: Node) -> bool: return t.Kind == 1 and absf(t.Speed - 160.0 * boss.SpeedMult) < 0.1), tears().size())
	ok("only_the_glowing_ones_burst", glowing.all(func(s: Node) -> bool: return not is_instance_valid(s) or s.IsGone) and near.filter(func(s: Node) -> bool: return is_instance_valid(s) and not s.IsGone).size() == 2)
	var before: float = boss.BreakMeter
	tears()[0].Pop()
	ok("a_shard_feeds_two", absf(boss.BreakMeter - before - 2.0) < 0.2, boss.BreakMeter - before)
	pl().DebugInvincible = false
	pl().DebugSetHealthPool(40)
	pl().DebugInvincible = true
	pl().global_position = mid() + Vector2(-250, 150)   # out of him first: a jump out of his body counts as a touch
	await until(func() -> bool: return live("boss_shockwaves").is_empty(), 2.0)
	pl().DebugInvincible = false
	var far := tears().filter(func(t: Node) -> bool: return (t.global_position + t.Direction * 30.0).distance_to(boss.global_position) > 120.0)
	pl().global_position = far[0].global_position + far[0].Direction * 30.0
	await until(func() -> bool: return pl().DebugSnapshot()["hp"] < 40, 1.0)
	ok("the_end_page_names_the_shards", pl().DebugHurtBy == "the Quenched Goliath's shards", pl().DebugHurtBy)
	pl().DebugInvincible = true
	# Broken in time, a stone has no shards
	await set_up(mid() + Vector2(-250, 0), mid())
	var s := await put_stone(mid() + Vector2(0, -90))
	boss.DebugForceAttack("crater_leap")
	await until(func() -> bool: return boss.DebugAirborne(), 3.0)
	await until(func() -> bool: return s.Glow > 0.94, 2.0)
	s.Break()
	await until(func() -> bool: return not boss.DebugAirborne(), 3.0)
	await ticks(3)
	ok("broken_in_time_no_shards", tears().is_empty(), tears().size())

## Tears that pass through rocks pass through his stones too, and still count.
func through_stones() -> void:
	await set_up(mid() + Vector2(-300, -200), mid() + Vector2(0, 150))
	pl().GrantRelic("wraithglass_lens")
	var s := await put_stone(mid() + Vector2(0, 80))
	Input.action_press("shoot_up")
	var past := await until(func() -> bool: return live("player_projectiles").any(func(t: Node) -> bool: return t.visible and t.global_position.y < mid().y + 30.0), 1.0)
	var broken := await until(func() -> bool: return not is_instance_valid(s) or s.IsGone, 3.0)
	Input.action_release("shoot_up")
	ok("spectral_tears_pass_a_stone", past and broken, [past, broken])

func gone_with_him() -> void:
	await set_up(mid() + Vector2(-200, 0), mid() + Vector2(200, 0))
	await put_stone(mid() + Vector2(0, 150))
	boss.DebugForceAttack("slab_heave")
	await ticks(10)
	boss.DebugAddBreak(100.0)
	await ticks(2)
	ok("a_break_takes_stones_and_slab", boss.IsBroken and stones().is_empty() and slabs().is_empty() and tears().is_empty())
	await until(func() -> bool: return not boss.IsBroken, 5.0)
	var s := await put_stone(mid() + Vector2(0, 150))
	boss.TakeDamage(boss.MaxHealth * 0.6, false)
	await until(func() -> bool: return boss.InTransition, 1.0)
	ok("the_second_phase_takes_them_and_raises_two", s.IsGone and stones().size() == 2 and shown("THE STONE WAKES"), stones().size())
	await until(func() -> bool: return not boss.InTransition, 4.0)
	boss.get_parent().remove_child(boss)
	await ticks(2)
	ok("they_go_when_he_is_taken_away", live("boss_stones").is_empty() and live("boss_slabs").is_empty())
	boss.queue_free()
	await to_him()
	boss.DebugHoldAttacks = true
	boss.DebugEndIntro()
	await ticks(70)
	boss.DebugForceAttack("slab_heave")
	await until(func() -> bool: return not slabs().is_empty() and slabs()[0].Flying, 2.0)
	boss.DebugKill()
	await ticks(3)
	ok("his_death_takes_them", stones().is_empty() and slabs().is_empty())

func gone_with_her() -> void:
	var h := await shed()
	await until(func() -> bool: return step() == 4, 4.0)
	boss.DebugAddBreak(100.0)
	await ticks(2)
	ok("a_break_takes_the_skin", boss.IsBroken and skins().is_empty() and cones().is_empty())
	await until(func() -> bool: return not boss.IsBroken, 4.0)
	h = await shed()
	await until(func() -> bool: return h.Awake, 4.0)   # nothing hurts her while she is gone
	boss.TakeDamage(boss.MaxHealth, false)
	await until(func() -> bool: return boss.InTransition, 1.0)
	ok("a_new_phase_takes_it", boss.InTransition and skins().is_empty(), skins().size())
	await until(func() -> bool: return not boss.InTransition, 4.0)
	h = await shed("veil_step2")
	ok("there_is_one_again", h != null)
	boss.get_parent().remove_child(boss)
	await ticks(2)
	ok("it_goes_when_she_is_taken_away", live("boss_husks").is_empty(), live("boss_husks").size())
	boss.queue_free()

func dies() -> void:
	await to_her()
	boss.DebugHoldAttacks = true
	boss.DebugEndIntro()
	await shed()
	await until(func() -> bool: return step() == 4, 4.0)
	boss.DebugKill()
	await ticks(3)
	ok("her_death_takes_it", skins().is_empty() and tears().is_empty())

func run() -> void:
	await ticks(20)
	dealing()
	decks()
	await where_it_is_on()
	await his_old_numbers()
	await to_him()
	await his_names()
	await stones_rise()
	await stones_break()
	await slab()
	await slowest_hero()
	await shards()
	await through_stones()
	await gone_with_him()
	await to_her()
	await names()
	await skin()
	await gone_with_her()
	await dies()
	finish()
