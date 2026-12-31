extends SceneTree

# The bosses' other faces. Which floors have one is dealt by the seed; the fights below run in the boss's own room.
# - Dealing: one of the first two bosses of every three floors, about half and half, turned around on floors 4 to 6, never the third.
# - Off in Trials, stations, the demo and runs from an older dungeon; on in the Daily Rite.
# - The known bosses' shuffles are what they were; a form begins each phase with its own move.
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
	pl().DebugInvincible = true
	pl().DebugSetHealthPool(40)

	# From phase 2 on five tears
	h = await shed("veil_step2")
	await until(func() -> bool: return step() == 4, 4.0)
	for t in tears(): t.Despawn()
	await until(func() -> bool: return not tears().is_empty(), 2.0)
	ok("five_with_her_second_step", tears().size() == 5, tears().size())

	# Broken in its warning: each thing that breaks silk does it
	for by: String in ["slash", "tear", "bomb"]:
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
	await to_her()
	await names()
	await skin()
	await gone_with_her()
	await dies()
	finish()
