extends SceneTree

# What the seed deals to the fights: 1000 runs on Normal, fewer on the other modes and deeper floors. No room and no group twice, fair
# places, as many foes as before the change, two fights before each boss, and what stands in a room is what the plan says.

const GROUPS := {"first_steps": "SS", "swarm": "FFFS", "watcher": "HS", "cover": "HFF", "hop": "SSF", "crowd": "SSFF",
	"bull": "CFF", "hunt": "AGH", "crossing": "CCS", "press": "AGSS", "volley": "HHC", "flock": "FFFFH",
	"sentry": "TAG", "battery": "THFF", "stampede": "CCAG", "siege": "TTSSG", "gauntlet": "HHCCS", "court": "TCHFFF"}
const LETTER := {"Slime": "S", "Fly": "F", "Shooter": "H", "Chaser": "A", "Charger": "C", "Turret": "T", "Guard": "G"}
const DOORS := [Vector2(640, 119), Vector2(640, 601), Vector2(119, 360), Vector2(1161, 360)]
## Average foes of a fight before the change: [mode][floor - 1]
const FOES_BEFORE := {0: [3.0, 3.5, 4.5], 1: [3.0, 3.5, 5.0], 2: [4.0, 4.5, 5.5]}

var gm: Node
var results: Array[String] = []
var wrong := {}

func ok(label: String, cond: bool, detail: Variant = "") -> void:
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func ticks(n: int) -> void:
	for i in n: await physics_frame

func bad(rule: String, where: String) -> void:
	if not wrong.has(rule): wrong[rule] = []
	wrong[rule].append(where)

func rm() -> Node:
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null

## [map, fights before the boss, [[cell, layout, group, [[letter, place]...]]...]]
func read(text: String) -> Array:
	var lines := text.split("\n")
	var rooms := []
	for i in range(1, lines.size()):
		var w := lines[i].split(" ")
		var foes := []
		for f in w.slice(3):
			if not f.contains("@"): continue
			var at := f.get_slice("@", 1).split(",")
			foes.append([LETTER[f.get_slice("@", 0)], Vector2(float(at[0]), float(at[1]))])
		rooms.append([Vector2i(int(w[0].get_slice(",", 0)), int(w[0].get_slice(",", 1))), w[1].trim_suffix("|").trim_suffix("-"), w[2], foes])
	return [lines[0].get_slice(" ", 0), int(lines[0].get_slice(" ", 1)), rooms]

func walk_to(map: String, goal: Vector2i) -> int:
	var seen := {Vector2i(4, 4): 0}
	var queue := [Vector2i(4, 4)]
	while not queue.is_empty():
		var at: Vector2i = queue.pop_front()
		if at == goal: return seen[at]
		for d: Vector2i in [Vector2i.UP, Vector2i.DOWN, Vector2i.LEFT, Vector2i.RIGHT]:
			var to := at + d
			if to.x < 0 or to.y < 0 or to.x > 8 or to.y > 8 or seen.has(to) or map[to.y * 9 + to.x] in ["0", "5"]: continue
			seen[to] = seen[at] + 1
			queue.append(to)
	return 99

func check(plan: Array, floor_no: int, mode: int, where: String) -> void:
	if plan[1] < 2: bad("two_fights_before_the_boss", where)
	var fights: int = plan[0].count("1") - 1
	if plan[2].size() != fights: bad("every_fight_has_a_plan", where)
	for room: Array in plan[2]:
		var foes: Array = room[3]
		var letters := "".join(foes.map(func(f: Array) -> String: return f[0]))
		for l: String in "SFHACTG":
			if letters.count(l) < GROUPS[room[2]].count(l): bad("no_group_is_cut", where)
			if letters.count(l) > 0 and not GROUPS[room[2]].contains(l): bad("no_strangers_in_a_group", where)
		var shooters := 1 if floor_no == 1 and mode < 2 else 2
		if letters.count("H") > shooters or letters.count("T") > (0 if floor_no == 1 and mode < 2 else 2): bad("few_shooters_and_turrets", where)
		if letters.count("G") > (0 if floor_no == 1 and mode < 2 else 1): bad("one_grave_guard_and_none_on_floor_1", where)
		for i in foes.size():
			for d: Vector2 in DOORS:
				if foes[i][1].distance_to(d) < 220.0: bad("no_foe_at_a_door", where)
			if foes[i][0] == "T" and foes[i][1].y > 220.0 and foes[i][1].y < 500.0: bad("turrets_stand_at_a_wall", where)
			for j in i:
				var apart: float = foes[i][1].distance_to(foes[j][1])
				if apart < 48.0: bad("foes_keep_apart", where)
				if foes[i][0] == "T" and foes[j][0] == "T" and apart < 300.0: bad("two_turrets_far_apart", where)

func _initialize() -> void:
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	run()

func run() -> void:
	await ticks(20)
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed("7")
	gm.StartNewRun()
	await ticks(110)

	# What stands in the rooms is what the plan says
	var differs := []
	for line: String in rm().DebugPlan().split("\n"):
		var cell := Vector2i(int(line.get_slice(",", 0)), int(line.get_slice(" ", 0).get_slice(",", 1)))
		rm().EnterRoom(cell, "center")
		var said := Array(line.split(" ").slice(3)).map(func(f: String) -> String: return f.replace("Shooter", "ShooterEnemy").replace("Slime", "SlimeEnemy").replace("Fly", "FlyEnemy"))
		var there: String = rm().DebugRoomContent()
		for f: String in said:
			if not there.replace(".0", "").contains(f): differs.append("%s: %s not in %s" % [cell, f, there.left(120)])
		if there.count("Enemy@") != said.size(): differs.append("%s: %d foes" % [cell, there.count("Enemy@")])
		for e in rm().CurrentRoom.find_children("*", "CharacterBody2D", true, false): e.queue_free()
		await ticks(2)
	ok("the_room_is_the_plan", differs.is_empty(), differs.slice(0, 3))

	var manager := rm()
	for mode: int in FOES_BEFORE:
		var runs := 1000 if mode == 0 else 300
		var foes := [0.0, 0.0, 0.0]
		var fights := [0.0, 0.0, 0.0]
		for s in range(1, runs + 1):
			var layouts := {}
			var groups := {}
			for floor_no in [1, 2, 3]:
				var where := "mode %d seed %d floor %d" % [mode, s, floor_no]
				var text: String = manager.DebugPlanFor(s, floor_no, mode)
				if s <= 50 and text != manager.DebugPlanFor(s, floor_no, mode): bad("same_seed_same_plan", where)
				var plan := read(text)
				check(plan, floor_no, mode, where)
				var on_floor := {}
				var nearest := 99
				for room: Array in plan[2]:
					if layouts.has(room[1]): bad("no_room_twice", where)
					if groups.has(room[2]) and mode < 2 or on_floor.has(room[2]): bad("no_group_twice", where)
					layouts[room[1]] = true; groups[room[2]] = true; on_floor[room[2]] = true
					nearest = mini(nearest, walk_to(plan[0], room[0]))
					foes[floor_no - 1] += room[3].size(); fights[floor_no - 1] += 1
				if floor_no == 1 and mode < 2:
					var firsts: Array = plan[2].filter(func(r: Array) -> bool: return r[2] == "first_steps")
					if firsts.size() != 1 or walk_to(plan[0], firsts[0][0]) != nearest: bad("first_steps_come_first", where)
		for i in 3:
			var mean: float = foes[i] / fights[i]
			ok("as_many_foes_as_before_mode%d_floor%d" % [mode, i + 1], absf(mean - FOES_BEFORE[mode][i]) < 0.12, "%.2f, before %.2f" % [mean, FOES_BEFORE[mode][i]])

	# Deeper floors: over three floors no room comes twice, and the limits hold with ten foes
	for s in range(1, 101):
		var used := {}
		for floor_no in range(4, 10):
			if floor_no == 7: used.clear()
			var where := "seed %d floor %d" % [s, floor_no]
			var plan := read(manager.DebugPlanFor(s, floor_no, 2 if s % 2 == 0 else 0))
			check(plan, floor_no, 2, where)
			for room: Array in plan[2]:
				if used.has(room[1]): bad("no_room_twice", where)
				used[room[1]] = true
	for rule: String in ["every_fight_has_a_plan", "same_seed_same_plan", "no_room_twice", "no_group_twice", "first_steps_come_first", "no_group_is_cut",
			"no_strangers_in_a_group", "few_shooters_and_turrets", "no_foe_at_a_door", "turrets_stand_at_a_wall", "two_turrets_far_apart",
			"foes_keep_apart", "two_fights_before_the_boss"]:
		ok(rule, not wrong.has(rule), "" if not wrong.has(rule) else "%d times, first %s" % [wrong[rule].size(), wrong[rule].slice(0, 3)])
	finish()

func finish() -> void:
	var fails := 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)
