extends SceneTree

# What today's fight rooms do to a hero: a simple player with the real controls walks into every fight of some seeded floors,
# through a door, and wins it. It prints hits taken, game time and foes for each floor, for one ranged and one blade hero.
# It measures and doesn't judge: docs/fight-rooms.md keeps the numbers before and after a change of the rooms.
#   BENCH_DARK=1 (the floor by the dark way)  BENCH_CHAMPIONS=1 (so many more in every fight, as the Bell calls them)
#   BENCH_HEROES="0,1"  BENCH_FLOORS="1,2,3"  BENCH_SEEDS=10  BENCH_FIRST=1  BENCH_SPLIT=1 (also one line for each group of foes)  BENCH_LIST=1 (the hits of every fight, to compare fight by fight; -1 for one that wasn't won in time)
# Run it like a test: headless, --fixed-fps 60, with a user folder of its own.

const MAX_S := 60.0
const GROUP_WORD := 2       # "4,3 two_graves- watcher Shooter@..."

var gm: Node
var held := ""
var still := 0.0            # how long the hero has been walking on the spot
var around := 0.0           # it walks sideways for a moment
var side := 1.0
var was := Vector2.ZERO

func env(name: String, other: String) -> String:
	var v := OS.get_environment(name)
	return v if v != "" else other

func ticks(n: int) -> void:
	for i in n: await physics_frame

func rm() -> Node:
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null

func foes() -> Array:
	return get_nodes_in_group("enemies").filter(func(e: Node) -> bool: return not e.is_queued_for_deletion() and "Dead" in e and not e.Dead)

func let_go() -> void:
	for a: String in ["shoot_up", "shoot_down", "shoot_left", "shoot_right", "move_up", "move_down", "move_left", "move_right"]: Input.action_release(a)
	held = ""

func walk(v: Vector2) -> void:
	for a: Array in [["move_right", v.x > 0.3], ["move_left", v.x < -0.3], ["move_down", v.y > 0.3], ["move_up", v.y < -0.3]]:
		if a[1]: Input.action_press(a[0])
		else: Input.action_release(a[0])

## Goes to the nearest foe, lines up, hits. A ranged hero backs off from what comes close. Whoever runs into a stone walks around it.
func play(hero: Node2D, blade: bool, reach: float) -> void:
	var near: Node2D = null
	for e: Node2D in foes():
		if near == null or e.global_position.distance_squared_to(hero.global_position) < near.global_position.distance_squared_to(hero.global_position): near = e
	if near == null: let_go(); return
	var d := near.global_position - hero.global_position
	var v := Vector2.ZERO
	if not blade and d.length() < 130.0: v = -d.normalized()
	elif d.length() > (60.0 if blade else minf(220.0, reach * 0.7)): v = d.normalized()
	elif not blade:
		if absf(d.x) > absf(d.y) and absf(d.y) > 18.0: v.y = signf(d.y)
		elif absf(d.y) >= absf(d.x) and absf(d.x) > 18.0: v.x = signf(d.x)
	still = still + 1.0 / 60.0 if v != Vector2.ZERO and hero.global_position.distance_to(was) < 0.8 else 0.0
	was = hero.global_position
	if still > 0.25 and around <= 0.0: around = 0.5; side = -side
	if around > 0.0:
		around -= 1.0 / 60.0
		v = d.normalized().rotated(side * PI / 2.0)
	walk(v)
	var want := ("shoot_right" if d.x > 0 else "shoot_left") if absf(d.x) > absf(d.y) else ("shoot_down" if d.y > 0 else "shoot_up")
	if want != held:
		if held != "": Input.action_release(held)
		Input.action_press(want)
		held = want

## The group's id in a line of DebugPlan, "?" in versions without plans.
func group_of(line: String) -> String:
	return line.get_slice(" ", GROUP_WORD) if line.get_slice_count(" ") > GROUP_WORD else "?"

func median(a: Array) -> float:
	a.sort()
	return a[a.size() / 2] if a.size() > 0 else 0.0

func _initialize() -> void:
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	root.get_node("SettingsManager").SetShootingMode(2)
	run()

func run() -> void:
	await ticks(20)
	for hero_s: String in env("BENCH_HEROES", "0,1").split(","):
		for floor_s: String in env("BENCH_FLOORS", "1,2,3").split(","):
			await measure(int(hero_s), int(floor_s))
	quit()

func measure(cls: int, floor_no: int) -> void:
	var hits := []
	var list: Array[String] = []
	var times := []
	var counts := []
	var late := 0
	var who := ""
	var groups := {}           # group -> hits of its fights
	var causes := {}           # what hit -> hits
	var first := int(env("BENCH_FIRST", "1"))
	for s in range(first, first + int(env("BENCH_SEEDS", "10"))):
		gm.DebugUnlockAll()
		gm.SelectedClass = cls
		gm.SelectedDifficulty = 0
		gm.DebugSetNextSeed(str(s))
		gm.StartNewRun()
		await ticks(110)
		while gm.CurrentFloor < floor_no:
			gm.Descend(env("BENCH_DARK", "") != "" and gm.CurrentFloor == floor_no - 1)
			await ticks(4)
		var layout: String = rm().DebugLayout()
		var plan := {}
		if rm().has_method("DebugPlan"):
			for line: String in rm().DebugPlan().split("\n"): plan[line.get_slice(" ", 0)] = line
		for i in layout.length():
			if layout[i] != "1" or i == 40: continue
			var hero: Node2D = get_first_node_in_group("player")
			var cell := Vector2i(i % 9, i / 9)
			var from := "top"          # through a door this room has
			for d: Array in [["bottom", Vector2i.UP], ["top", Vector2i.DOWN], ["right", Vector2i.LEFT], ["left", Vector2i.RIGHT]]:
				if rm().IsRoomAt(cell + d[1]): from = d[0]
			rm().EnterRoom(cell, from)
			await ticks(1)
			if env("BENCH_CHAMPIONS", "") != "": rm().CurrentRoom.DebugCallChampions(int(env("BENCH_CHAMPIONS", "0")))
			hero.DebugSetHealthPool(40); hero.DebugSetHealth(40)
			var snap: Dictionary = hero.DebugSnapshot()
			who = snap["hero"]
			var hp: int = snap["hp"]
			var wards: int = snap["wards"]
			hero.DebugSetCoins(40)   # the Tithe Warden pays for hits with coins
			var coins := 40
			var taken := 0
			var t := 0.0
			counts.append(foes().size())
			while not foes().is_empty() and t < MAX_S:
				play(hero, snap["attack"] == 1, snap["range"])
				await physics_frame
				t += 1.0 / 60.0
				var now: Dictionary = hero.DebugSnapshot()
				if now["hp"] < hp or now["wards"] < wards or now["coins"] < coins:
					taken += (hp - now["hp"] if now["hp"] < hp else 0) + (wards - now["wards"] if now["wards"] < wards else 0) + maxi(0, coins - now["coins"])
					causes[hero.DebugHurtBy] = causes.get(hero.DebugHurtBy, 0) + 1
					hero.DebugSetHealth(40)
					now = hero.DebugSnapshot()
				hp = now["hp"]; wards = now["wards"]; coins = now["coins"]
			let_go()
			if t >= MAX_S: late += 1
			for e: Node in foes(): e.queue_free()
			hits.append(taken); times.append(t); list.append(str(taken if t < MAX_S else -1))
			var group := group_of(plan.get("%d,%d" % [cell.x, cell.y], ""))
			if not groups.has(group): groups[group] = []
			groups[group].append(taken)
			await ticks(3)
		gm.EndRun(false)
		await ticks(3)
	if env("BENCH_SPLIT", "") != "":
		print("CAUSE | %s | %d | %s |" % [who, floor_no, causes])
		for g: String in groups:
			var all := 0.0
			for h: float in groups[g]: all += h
			print("GROUP | %s | %d | %s | %d | %.2f |" % [who, floor_no, g, groups[g].size(), all / groups[g].size()])
	var sum := 0.0
	for h: float in hits: sum += h
	var mean := sum / maxf(1.0, hits.size())
	var spread := 0.0
	for h: float in hits: spread += (h - mean) ** 2
	var n := 0.0
	for c: float in counts: n += c
	if env("BENCH_LIST", "") != "": print("LIST|" + ",".join(list))
	print("ROOMS | %s | %d | %d | %.2f | %.2f ± %.2f | %.1f | %d |" % [who, floor_no, hits.size(), n / maxf(1.0, counts.size()), mean, 1.96 * sqrt(spread / maxf(1.0, hits.size() - 1.0) / maxf(1.0, hits.size())), median(times), late])
