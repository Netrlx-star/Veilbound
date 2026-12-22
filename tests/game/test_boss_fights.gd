extends SceneTree

# Boss fights played by bots with the real controls (8-way walking, 4-way attacks, dash), at Normal, each
# boss on its own floor. Run with --fixed-fps 60: the game then runs as fast as the computer allows, and
# every time below is game time (scaled physics seconds), so results don't depend on the machine.
#   dodge   every 0.1 s it tries each walking direction (and the dash, if a hit looks certain) against
#           the tears, warnings and bodies it can see 0.6 s ahead, takes the safest, and attacks. Anything
#           new, and any change in how a body moves, goes unnoticed for 0.25 s, about a person's reaction time
#   nodash  the same bot without the dash: nothing may need it on Normal
#   idle    stands still and attacks along the axis nearest the boss: what ignoring the warnings costs.
#           Stopped after 60 s, so its fights may end with the boss alive ("won" says so)
# "kit" is the hero as it starts; "build" adds the relics a player usually has by then (2 per floor, drawn
# with the game's own odds). The hero is refilled after every hit, so each fight runs to the end;
# "survived" means the damage stayed under the hero's starting health, without any healing.
# Prints FIGHT lines (one a fight) and BENCH lines (medians). The checks are wide alarms, not proof of fun.
# Heroes 3 and 6 are refused: with one heart behind Wards or coins they die before the refill, and a dead
# hero doesn't get up. Narrow with FIGHT_BOSSES=0,1,2 FIGHT_HEROES=0,1,2 FIGHT_BOTS=dodge FIGHT_KITS=kit FIGHT_SEEDS=5.

const BOSSES := [["goliath", "res://scenes/bosses/BossEnemy.tscn"], ["weaver", "res://scenes/bosses/ShadowWeaverBoss.tscn"], ["sovereign", "res://scenes/bosses/VeilSovereignBoss.tscn"]]
const HERO_NAMES := ["wanderer", "bladesmith", "pyre", "", "mummer", "stormcantor", "", "sundered"]
# The Wanderer's base kit, Normal: the design target is 45-60, 60-80 and 90-120 s. These are looser alarms
const WANDERER_TIME := {"goliath": [38.0, 72.0], "weaver": [50.0, 100.0], "sovereign": [75.0, 140.0]}
const MAX_FIGHT := 300.0
const IDLE_FIGHT := 60.0
const THINK := 6              # physics ticks between decisions
const REACTION := 0.25
const HORIZON := [0.1, 0.2, 0.3, 0.4, 0.5, 0.6]
const DIRS := [Vector2.ZERO, Vector2.RIGHT, Vector2.LEFT, Vector2.UP, Vector2.DOWN, Vector2(1, 1), Vector2(1, -1), Vector2(-1, 1), Vector2(-1, -1)]

var gm
var boss
var hero
var room := Rect2()
var results := []
var fights := {}              # "boss hero bot kit" -> [records]
var bot := "dodge"
var melee := false
var charging := false
var charge_t := 0.0
var speed := 200.0
var reach_px := 300.0         # how far a shot really gets (boomerang shots turn back halfway)
var dash_release := false
var clock := 0.0
var seen := {}                # instance id -> when it appeared
var was_at := {}              # tear id -> where it was last tick
var moved := {}               # body id -> its velocities over the last REACTION seconds, oldest first
var lanes := {}               # lane warning id -> [from, direction, half width, length, last seen]: the strike comes down it just after
var why := {}                 # what was near the hero when it was hurt

func ok(label, cond, detail = ""):
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish():
	var fails = 0
	for r in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	gm.DebugCollectGarbage()   # hundreds of fights: let go of what they left before Godot counts leaks
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize():
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	root.get_node("SettingsManager").SetShootingMode(2)   # Hybrid: 4-way arrows work
	run()

func env_list(name, fallback):
	var v = OS.get_environment(name)
	return Array(v.split(",")) if v != "" else fallback

func ticks(n): for i in n: await physics_frame
func live(group): return get_nodes_in_group(group).filter(func(n): return is_instance_valid(n) and not n.is_queued_for_deletion())
func rm():
	if current_scene == null: return null
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems"): return c
	return null

# ── What hurts, and where the hero would be ──

# How bad it is to be at `at`, `t` seconds from now
func danger(at: Vector2, t: float, now: Dictionary) -> float:
	var cost = 0.0
	for b in now.tears:
		var d = (b[0] + b[1] * t - at).abs()
		if d.x < 23.0 and d.y < 25.0: cost += 100.0
		elif d.x < 32.0 and d.y < 34.0: cost += 12.0
	for b in now.bodies:
		var gap = (b[0] + b[1] * t).distance_to(at) - b[2]
		if gap < 0.0: cost += 100.0
		elif gap < 8.0: cost += 20.0
	for w in now.waves:
		var r = w[1] + w[2] * (t - w[3]) if t > w[3] else w[1]
		if t >= w[3] and t < w[4] and absf(at.distance_to(w[0]) - r) < 20.0: cost += 100.0
	return cost

# Marked ground: how deep `at` lies inside (0 = outside), whatever the time left
func marked(at: Vector2, now: Dictionary) -> float:
	var cost = 0.0
	for z in now.zones: cost += z[0].call(at) * z[1]
	return cost

# The nodes of a group that have been there long enough to be noticed
func noticed(group) -> Array:
	return live(group).filter(func(n): return clock - seen.get(n.get_instance_id(), clock) >= REACTION)

# Every physics tick, so a pooled tear that is fired again counts as new
func watch():
	var there = {}
	var at = {}
	for p in live("enemy_projectiles"):
		if not p.visible: continue
		var id = p.get_instance_id()
		at[id] = p.global_position
		there[id] = seen[id] if seen.has(id) and was_at.has(id) and was_at[id].distance_to(at[id]) < 40.0 else clock
	was_at = at
	var bodies = {}
	for e in live("enemies"):
		var id = e.get_instance_id()
		var v = moved.get(id, [])
		v.append(e.velocity)
		if v.size() > int(REACTION * 60.0): v.pop_front()
		bodies[id] = v
	moved = bodies
	for d in live("boss_telegraphs"):
		if d.Kind == 1 and d.modulate.a >= 0.99 and seen.has(d.get_instance_id()):
			lanes[d.get_instance_id()] = [d.global_position, d.Direction, d.Width / 2.0 + 20.0, d.Length, clock]
	for id in lanes.keys():
		if clock - lanes[id][4] > 0.85: lanes.erase(id)
	for group in ["boss_telegraphs", "boss_shockwaves", "boss_threads", "boss_lanes", "boss_webs"]:
		for n in live(group): there[n.get_instance_id()] = seen.get(n.get_instance_id(), clock)
	var sweep = sweep_cone()
	if sweep != null: there[sweep.get_instance_id()] = seen.get(sweep.get_instance_id(), clock)
	seen = there

# The Sovereign's blade cone while it is still a warning
func sweep_cone():
	for c in boss.get_children():
		if "HalfAngle" in c and c.z_index < 0 and not c.is_queued_for_deletion(): return c
	return null

func look() -> Dictionary:
	var now = {"tears": [], "bodies": [], "waves": [], "zones": []}
	var me = hero.global_position
	for p in noticed("enemy_projectiles"):
		if p.visible and not p.IsDeflected and p.global_position.distance_to(me) < 330.0: now.tears.append([p.global_position, p.Direction * p.Speed])
	for e in live("enemies"):
		var past = moved.get(e.get_instance_id(), [])
		if e.Dead or past.size() < int(REACTION * 60.0): continue
		var v = past[0]   # how it moved a reaction time ago
		# A body that passes through the hero can't hurt, unless it is the boss charging
		if e.collision_mask & 2 == 0 and not (e == boss and v.length() > 300.0): continue
		now.bodies.append([e.global_position, v, 44.0 if e == boss else 32.0])
	for w in noticed("boss_shockwaves"):
		var left = 0.0 if w.Rolling else 0.35
		now.waves.append([w.global_position, w.Radius, (w.EndRadius - w.StartRadius) / w.Duration, left, left + w.Duration])
	# A lane whose warning just ended: nobody steps back into it before the charge has come through
	for id in lanes:
		if clock - lanes[id][4] < 0.02: continue   # still drawn: judged below
		var l = lanes[id]
		now.zones.append([func(at):
			var along = (at - l[0]).dot(l[1])
			return maxf(0.0, l[2] - absf((at - l[0]).dot(l[1].orthogonal()))) if along > -20.0 and along < l[3] + 20.0 else 0.0, 2.0, 0.0, 0.85 - (clock - l[4])])
	for d in noticed("boss_telegraphs"):
		if d.modulate.a < 0.99: continue   # over
		var from = d.global_position
		var when = strike_in(d, d.Progress)
		match d.Kind:
			0:   # circle
				var reach = d.Radius + 20.0
				now.zones.append([func(at): return maxf(0.0, reach - at.distance_to(from)), 1.0 + d.Progress, when])
			1:   # lane
				var dir = d.Direction
				var half = d.Width / 2.0 + 20.0
				var length = d.Length
				now.zones.append([func(at):
					var along = (at - from).dot(dir)
					return maxf(0.0, half - absf((at - from).dot(dir.orthogonal()))) if along > -20.0 and along < length + 20.0 else 0.0, 1.0 + d.Progress, when, when + 0.85])
			3:   # cone: a melee strike or an aimed fan
				var dir = d.Direction
				var wide = deg_to_rad(d.ConeHalfAngleDeg)
				var length = d.Length + 20.0
				now.zones.append([func(at): return cone(at, from, dir, wide, length), 0.6, when])
	var sweep = sweep_cone()
	if sweep != null and clock - seen[sweep.get_instance_id()] >= REACTION:
		var from = boss.global_position
		var dir = Vector2.from_angle(sweep.AimAngle)
		var wide = sweep.HalfAngle
		var length = sweep.Radius + 18.0
		now.zones.append([func(at): return cone(at, from, dir, wide, length), 1.0, strike_in(sweep, sweep.Progress)])
	for l in noticed("boss_threads"):
		now.zones.append([func(at): return maxf(0.0, 26.0 - l.DistanceTo(at)), 2.0 + l.Charge * 3.0])
	for l in noticed("boss_lanes"):
		if l.HasPassed(me): continue
		# Stand in the lane of the next wave to come by
		var i = 0
		while i < l.Launched and i < l.Lanes.size() - 1 and l.Launched > i + 1: i += 1
		if l.Launched > 0 and i < l.Lanes.size() - 1 and passed_wave(l, i, me): i += 1
		var y = l.Lanes[i]
		now.zones.append([func(at): return maxf(0.0, absf(at.y - y) - 28.0), 1.5])
	for w in noticed("boss_webs"):
		if not w.IsGone:
			var from = w.global_position
			var r = w.Radius
			now.zones.append([func(at): return maxf(0.0, r - at.distance_to(from)), 0.25])
	return now

# Seconds until a warning strikes, judged by how fast it has been filling up
func strike_in(node, progress) -> float:
	var age = clock - seen.get(node.get_instance_id(), clock)
	return age * (1.0 - progress) / progress if progress > 0.01 and progress < 1.0 else INF

# Whether feathers of wave i are still ahead of the hero, judged by the tears themselves
func passed_wave(l, _i, me) -> bool:
	for p in live("enemy_projectiles"):
		if p.visible and absf(p.Direction.x) > 0.99 and (me.x - p.global_position.x) * p.Direction.x > -30.0: return false
	return l.Launched >= 1

func cone(at, from, dir, wide, length) -> float:
	var v = at - from
	if v.length() > length: return 0.0
	var off = absf(dir.angle_to(v))
	return minf(length - v.length(), maxf(0.0, wide + 0.15 - off) * maxf(40.0, v.length()))

func inside(at: Vector2) -> Vector2: return at.clamp(room.position, room.end)

# Where the hero wants to be to hit the boss: lined up on an axis, at arm's length or at tear range
func wish(at: Vector2) -> float:
	var d = boss.global_position - at
	if melee: return absf(d.length() - 68.0) * 0.12
	var off = minf(absf(d.x), absf(d.y))
	var cost = maxf(0.0, off - 14.0) * 0.12
	var dist = d.length()
	var far = minf(230.0, reach_px - 30.0)
	cost += maxf(0.0, dist - far) * 0.08 + maxf(0.0, minf(150.0, far - 40.0) - dist) * 0.06
	return cost + maxf(0.0, 60.0 - minf(minf(at.x - room.position.x, room.end.x - at.x), minf(at.y - room.position.y, room.end.y - at.y))) * 0.03

func score(dir: Vector2, now: Dictionary, dash: bool) -> float:
	var me = hero.global_position
	var v = dir.normalized() * speed * (0.45 if hero.IsSlowed else 1.0)
	var cost = 0.0
	var last = me
	var reach = wish(me)   # the best firing spot on the way
	for t in HORIZON:
		if dash:
			last = inside(me + dir.normalized() * (760.0 * minf(t, 0.18) + speed * maxf(0.0, t - 0.18)))
			if t <= 0.24: continue   # untouchable
		else: last = inside(me + v * t)
		cost += danger(last, t, now) * (1.3 - t)
		# Standing on marked ground when it strikes, or crossing a lane while the strike comes down it
		for z in now.zones:
			if z.size() > 2 and z[2] <= t + 0.05 and t < (z[3] if z.size() > 3 else z[2] + 0.1) and z[0].call(last) > 0.0: cost += 100.0
		reach = minf(reach, wish(last) + t * 0.5)
	return cost + marked(last, now) * 1.2 + (wish(last) if dash else reach)

func press(action: String, on: bool):
	if on and not Input.is_action_pressed(action): Input.action_press(action)
	elif not on and Input.is_action_pressed(action): Input.action_release(action)

func walk(dir: Vector2):
	press("move_right", dir.x > 0); press("move_left", dir.x < 0)
	press("move_down", dir.y > 0); press("move_up", dir.y < 0)

func attack(dt: float):
	var d = boss.global_position - hero.global_position
	var want = ("shoot_right" if d.x > 0 else "shoot_left") if absf(d.x) > absf(d.y) else ("shoot_down" if d.y > 0 else "shoot_up")
	if charging:
		charge_t += dt
		# Release the fireball once it is charged and the boss is in line
		if charge_t > 0.85 and minf(absf(d.x), absf(d.y)) < 34.0: want = ""; charge_t = 0.0
	for a in ["shoot_up", "shoot_down", "shoot_left", "shoot_right"]: press(a, a == want)

func think():
	var now = look()
	var best = Vector2.ZERO
	var least = INF
	for dir in DIRS:
		var c = score(dir, now, false)
		if c < least: least = c; best = dir
	walk(best)
	if bot == "dodge" and least > 70.0 and hero.DashReadyRatio >= 1.0:
		var dash_least = least * 0.6
		var dash_dir = null
		for dir in DIRS.slice(1):
			var c = score(dir, now, true)
			if c < dash_least: dash_least = c; dash_dir = dir
		if dash_dir != null:
			walk(dash_dir)
			Input.action_press("dash"); dash_release = true

func release_all():
	for a in ["move_up", "move_down", "move_left", "move_right", "shoot_up", "shoot_down", "shoot_left", "shoot_right", "dash"]: Input.action_release(a)

# ── One fight ──

func fight(b: int, h: int, kit: String, run_seed: int):
	gm.DebugUnlockAll()
	gm.SelectedClass = h
	gm.SelectedDifficulty = 0
	gm.DebugSetNextSeed(str(7000 + run_seed * 131))
	gm.StartNewRun()
	seed(run_seed)   # flies wander with the global stream, which Godot starts differently every time
	await ticks(60)
	hero = get_first_node_in_group("player")
	for e in live("enemies"): e.queue_free()
	if kit == "build":
		var got = 0
		for id in gm.DebugDrawSequence(str(run_seed + 1), 30, b + 1, 0.0).split(","):
			if got < 2 * (b + 1) and hero.GrantRelic(id.split(":")[0]): got += 1
	rm().CurrentRoom.LockRoom()   # as in a real boss room: nobody walks out
	var origin = rm().CurrentRoom.global_position
	room = Rect2(origin + Vector2(78, 80), Vector2(1280 - 156, 720 - 160))
	var s = hero.DebugSnapshot()
	melee = s["attack"] == 1
	charging = s["attack"] == 2
	speed = s["speed"]
	reach_px = s["range"] * (0.5 if "boomerang" in s["behaviours"] else 1.0)
	charge_t = 0.0
	boss = load(BOSSES[b][1]).instantiate()
	boss.SpawnFloor = b + 1
	rm().CurrentRoom.add_child(boss)
	boss.global_position = origin + Vector2(640, 260)
	hero.global_position = origin + Vector2(640, 500)
	await ticks(2)
	boss.DebugEndIntro()
	var hp = s["hp"]
	hero.DebugSetHealth(s["max_hp"])
	hp = s["max_hp"]
	var wards = s["wards"]
	var rec = {"time": 0.0, "damage": 0, "died_at": -1.0, "breaks": 0, "parries": 0, "peak": 0, "open": 0.0, "moves": 0}
	why = {}
	lanes = {}
	var limit = IDLE_FIGHT if bot == "idle" else MAX_FIGHT
	var killed = false
	var was_broken = false
	var was_reeling = false
	var n = 0
	while is_instance_valid(boss) and not boss.Dead and rec.time < limit:
		if dash_release: Input.action_release("dash"); dash_release = false
		var dt = root.get_physics_process_delta_time()
		rec.time += dt
		clock += dt
		attack(dt)
		watch()
		if bot != "idle" and n % THINK == 0: think()
		n += 1
		rec.peak = maxi(rec.peak, live("enemy_projectiles").size())
		if boss.IsBroken and not was_broken: rec.breaks += 1
		if boss.IsReeling and not was_reeling: rec.parries += 1
		was_broken = boss.IsBroken; was_reeling = boss.IsReeling
		if boss.IsBroken or boss.IsExposed: rec.open += dt
		var running = boss.DebugRunner()
		await physics_frame
		if is_instance_valid(boss) and boss.Dead: killed = true
		var after = hero.DebugSnapshot()
		melee = after["attack"] == 1   # the Sundered changes form when it dashes
		var lost = maxi(0, hp - after["hp"]) + maxi(0, wards - after["wards"])
		if lost > 0:
			rec.damage += lost
			var key = running.split(":")[0] if running != "" else "between"
			why[key] = why.get(key, 0) + lost
			if rec.died_at < 0.0 and rec.damage >= s["max_hp"]: rec.died_at = rec.time
			hero.DebugSetHealth(s["max_hp"])
		hp = maxi(after["hp"], hero.DebugSnapshot()["hp"])
		wards = after["wards"]
	release_all()
	rec.won = killed
	rec.left = 0.0 if killed or not is_instance_valid(boss) else boss.CurrentHealth / boss.MaxHealth
	if not killed and not is_instance_valid(boss): ok("the boss stayed in its room", false, str(run_seed))
	var key = "%s %s %s %s" % [BOSSES[b][0], HERO_NAMES[h], bot, kit]
	print("FIGHT %s seed=%d time=%.1f damage=%.1f hearts=%.1f survived=%s breaks=%d parries=%d open=%.0f%% peak_tears=%d won=%s from=%s" % [key, run_seed, rec.time,
		rec.damage / 2.0, s["max_hp"] / 2.0, rec.died_at < 0.0, rec.breaks, rec.parries, 100.0 * rec.open / maxf(1.0, rec.time), rec.peak, rec.won, str(why)])
	if not fights.has(key): fights[key] = []
	fights[key].append(rec)
	await ticks(30)
	gm.EndRun(false)
	await ticks(20)

func median(list):
	var l = list.duplicate(); l.sort()
	return l[l.size() / 2]

func judge(key: String, f: Array):
	var part = key.split(" ")
	var time = median(f.map(func(r): return r.time))
	var lived = float(f.filter(func(r): return r.died_at < 0.0).size()) / f.size()
	ok(key + ": at most 120 tears in the air", f.all(func(r): return r.peak <= 120))
	if part[2] == "idle":
		if part[1] == "wanderer": ok(key + ": standing still gets you killed", lived < 0.5, "%.0f%% lived" % (lived * 100.0))
		return
	ok(key + ": every fight ends in a kill", f.all(func(r): return r.won))
	ok(key + ": no kit or build ends it in a few seconds", time >= 12.0, "%.1f s" % time)
	if part[1] == "wanderer" and part[3] == "kit":
		var band = WANDERER_TIME[part[0]]
		ok(key + ": the fight lasts about as long as designed", time >= band[0] and time <= band[1], "%.1f s" % time)
	var least = 0.6 if part[0] == "sovereign" or part[2] == "nodash" else 0.8
	ok(key + ": dodging keeps you alive", lived >= least, "%.0f%% of fights without healing" % (lived * 100.0))

func run():
	await ticks(30)
	var seeds = int(env_list("FIGHT_SEEDS", ["5"])[0])
	for b in env_list("FIGHT_BOSSES", [0, 1, 2]):
		for h in env_list("FIGHT_HEROES", [0, 1, 2]):
			if HERO_NAMES[int(h)] == "": ok("hero %s can be measured here" % h, false, "see the top of the file"); continue
			for mode in env_list("FIGHT_BOTS", ["dodge"]):
				for kit in env_list("FIGHT_KITS", ["kit"]):
					if mode == "idle" and kit == "build": continue
					bot = mode
					for s in seeds: await fight(int(b), int(h), kit, s)
	await ticks(60)
	for key in fights:
		var f = fights[key]
		print("BENCH %s time_s=%.1f damage_hearts=%.1f survived=%d/%d won=%d/%d breaks=%d peak_tears=%d" % [key, median(f.map(func(r): return r.time)),
			median(f.map(func(r): return r.damage)) / 2.0, f.filter(func(r): return r.died_at < 0.0).size(), f.size(), f.filter(func(r): return r.won).size(), f.size(), median(f.map(func(r): return r.breaks)), f.map(func(r): return r.peak).max()])
		judge(key, f)
	for name in WANDERER_TIME:
		var w = fights.get(name + " wanderer dodge kit")
		var b = fights.get(name + " bladesmith dodge kit")
		if w and b:
			var ratio = median(b.map(func(r): return r.time)) / median(w.map(func(r): return r.time))
			ok(name + ": the blade doesn't trivialise it, tears aren't left behind", ratio >= 0.25 and ratio <= 1.1, "%.2f of the Wanderer's time" % ratio)
	finish()
