extends "res://tests/game/test_boss_fights.gd"
# Own bench (scratchpad only): whole three-floor runs with the hero's real health. The room bot doesn't dodge; the boss bot does.
# Health is kept as a virtual bar ("life") over a pool of 40, so a run goes on after a death and all deaths are counted.
# W_HERO W_STYLE W_SEEDS W_FIRST W_MODE W_KIT(none|careful|greedy) W_HP="1,1,1" W_BHP="1,1,1" W_DMG W_HIT="1,1,1" W_RALLY(share kept) W_HEARTS(share kept)
var held := ""
var still := 0.0
var around := 0.0
var side := 1.0
var was := Vector2.ZERO
var life := 0
var top := 0
var hp := 40
var wards := 0
var rally_prev := 0
var regained := 0
var regain_n := 0.0
var heart_n := 0.0
var seen_picks := {}
var stats := {}
var place := ""
var deaths := []
var share_r := 1.0
var share_h := 1.0
var hits := [1.0, 1.0, 1.0]
var hitacc := 0.0
var fl := 1
var bossing := false
var cause := {}
var rows := []
var low_life := 99
var flo := [0,0,0]
func env(n, o):
	var v := OS.get_environment(n)
	return v if v != "" else o
func nums(n): return Array(env(n, "1,1,1").split(",")).map(func(x): return float(x))
func add(k, v): stats[k] = stats.get(k, 0) + v
func on_rally(left, timer):
	if left < rally_prev and timer > 0.0:
		regain_n += 1.0 - share_r
		if regain_n >= 1.0: regain_n -= 1.0; regained -= 1   # this one is taken away again
		else: add("rally", 1)
	rally_prev = left
func hook(): hero.connect("RallyChanged", on_rally)
func sync():
	hero.DebugSetHealthPool(40)
	hero.DebugSetHealth(40 - (top - life))
	hp = 40 - (top - life)
	wards = hero.DebugSnapshot()["wards"]
func take_stock():       # after relics or a new hero node: read the true maximum
	var s = hero.DebugSnapshot()
	if s["max_hp"] != 40:
		if top > 0 and s["max_hp"] > top: life += s["max_hp"] - top
		top = s["max_hp"]
	life = clampi(life, 1, top)
	sync()
func tick():
	for p in live("pickups"):
		if seen_picks.has(p.get_instance_id()) or not "Type" in p: continue
		seen_picks[p.get_instance_id()] = true
		if p.Type != 0: continue
		heart_n += share_h
		if heart_n >= 1.0: heart_n -= 1.0; add("hearts", 1)
		else: p.queue_free()
	var now = hero.DebugSnapshot()
	if now["max_hp"] != 40:
		if now["max_hp"] != top: top = now["max_hp"]; life = mini(life, top)
		sync(); return
	var d = now["hp"] - hp + regained
	regained = 0
	if now["wards"] < wards: add("wardhits", wards - now["wards"]); add("gross", wards - now["wards"])
	wards = now["wards"]
	if d < 0:
		hitacc += -d * (hits[fl - 1] - 1.0)
		var more = int(floor(hitacc + 0.0001)); hitacc -= more
		d -= more
		add("gross", -d)
		cause[hero.DebugHurtBy] = cause.get(hero.DebugHurtBy, 0) - d
		if not bossing: flo[fl - 1] -= d
		add("boss" if bossing else "room", -d)
	if d != 0 or now["hp"] != hp:
		life = mini(top, life + d)
		low_life = mini(low_life, life)
		if life <= 0:
			deaths.append("%s:%s" % [place, hero.DebugHurtBy])
			life = top
		sync()
func let_go():
	release_all(); held = ""
func foes(): return live("enemies").filter(func(e): return "Dead" in e and not e.Dead)
func play(blade: bool, reach: float):
	var near = null
	for e in foes():
		if near == null or e.global_position.distance_squared_to(hero.global_position) < near.global_position.distance_squared_to(hero.global_position): near = e
	if near == null: let_go(); return
	var d: Vector2 = near.global_position - hero.global_position
	var v := Vector2.ZERO
	if not blade and d.length() < 130.0: v = -d.normalized()
	elif d.length() > (60.0 if blade else minf(220.0, reach * 0.7)): v = d.normalized()
	elif not blade:
		if absf(d.x) > absf(d.y) and absf(d.y) > 18.0: v.y = signf(d.y)
		elif absf(d.y) >= absf(d.x) and absf(d.x) > 18.0: v.x = signf(d.x)
	still = still + 1.0 / 60.0 if v != Vector2.ZERO and hero.global_position.distance_to(was) < 0.8 else 0.0
	was = hero.global_position
	if still > 0.25 and around <= 0.0: around = 0.5; side = -side
	if env("W_DODGE", "0") == "1":
		var push := Vector2.ZERO
		var me: Vector2 = hero.global_position
		for p in live("enemy_projectiles"):
			if not p.visible or p.IsDeflected: continue
			var rel: Vector2 = me - p.global_position
			var dir: Vector2 = p.Direction
			var along := rel.dot(dir)
			if along < 0.0 or along > p.Speed * 0.45: continue
			var off := rel - dir * along
			if off.length() < 30.0: push += off.normalized() if off.length() > 1.0 else dir.rotated(PI / 2.0)
		for e in foes():
			if not "harger" in e.scene_file_path: continue
			var rel2: Vector2 = me - e.global_position
			var fast: bool = e.velocity.length() > 250.0
			if not (e.DebugWindingUp or fast) or rel2.length() > 420.0: continue
			var ax := Vector2(signf(rel2.x), 0) if absf(rel2.x) > absf(rel2.y) else Vector2(0, signf(rel2.y))
			var off2 := rel2 - ax * rel2.dot(ax)
			if off2.length() < 46.0: push += (off2.normalized() if off2.length() > 1.0 else ax.rotated(PI / 2.0)) * 2.0
		if push.length() > 0.2: v = push.normalized(); around = 0.0
	if around > 0.0:
		around -= 1.0 / 60.0
		v = d.normalized().rotated(side * PI / 2.0)
	for a in [["move_right", v.x > 0.3], ["move_left", v.x < -0.3], ["move_down", v.y > 0.3], ["move_up", v.y < -0.3]]:
		if a[1]: Input.action_press(a[0])
		else: Input.action_release(a[0])
	var want := ("shoot_right" if d.x > 0 else "shoot_left") if absf(d.x) > absf(d.y) else ("shoot_down" if d.y > 0 else "shoot_up")
	if want != held:
		if held != "": Input.action_release(held)
		Input.action_press(want); held = want
func fetch_hearts():     # a player walks over the hearts he needs
	for i in 20: await physics_frame; tick()
	for p in live("pickups"):
		if life >= top: return
		if "Type" in p and p.Type == 0 and p.Price == 0:
			hero.global_position = p.global_position
			for i in 6: await physics_frame; tick()
func give(ids):
	for id in ids: hero.GrantRelic(id)
	await ticks(2)
	take_stock()
func room_fight(cell):
	var from := "top"
	for d in [["bottom", Vector2i.UP], ["top", Vector2i.DOWN], ["right", Vector2i.LEFT], ["left", Vector2i.RIGHT]]:
		if rm().IsRoomAt(cell + d[1]): from = d[0]
	rm().EnterRoom(cell, from)
	await ticks(1)
	take_stock()
	var hpf = nums("W_HP")[fl - 1]
	if hpf != 1.0: for e in foes(): e.DebugSetHealth(e.MaxHealth * hpf)
	var extra := float(env("W_MORE", "0"))
	if extra > 0.0:
		var list = foes()
		for i in int(round(list.size() * extra)):
			var e2 = load(list[i % list.size()].scene_file_path).instantiate()
			e2.SpawnSeed = 1000 + i
			var spot: Vector2 = list[i % list.size()].global_position + Vector2(50, 40)
			rm().CurrentRoom.add_child(e2)
			e2.global_position = spot
	var fsp := float(env("W_SPEED", "1"))
	if fsp != 1.0:
		for e in foes(): e.MoveSpeed *= fsp
	add("foes", foes().size())
	var s = hero.DebugSnapshot()
	var t := 0.0
	while not foes().is_empty() and t < 60.0:
		play(s["attack"] == 1, s["range"])
		await physics_frame
		t += 1.0 / 60.0
		tick()
	let_go()
	add("t%d" % fl, t)
	add("n%d" % fl, 1)
	for e in foes(): e.queue_free()
	await fetch_hearts()
func boss_fight():
	bossing = true
	rm().EnterRoom(Vector2i(4, 4), "top")
	await ticks(30)
	take_stock()
	for e in live("enemies"): e.queue_free()
	rm().CurrentRoom.LockRoom()
	var origin = rm().CurrentRoom.global_position
	room = Rect2(origin + Vector2(78, 80), Vector2(1280 - 156, 720 - 160))
	var s = hero.DebugSnapshot()
	melee = s["attack"] == 1; charging = s["attack"] == 2
	speed = s["speed"]; reach_px = s["range"] * (0.5 if "boomerang" in s["behaviours"] else 1.0)
	charge_t = 0.0; aim = null; lanes = {}; why = {}; trail.clear()
	bot = env("W_BOT", "nodash")
	boss = load(BOSSES[fl - 1][1]).instantiate()
	boss.SpawnFloor = fl
	rm().CurrentRoom.add_child(boss)
	boss.global_position = origin + Vector2(640, 260)
	hero.global_position = origin + Vector2(640, 500)
	await ticks(2)
	var bf = nums("W_BHP")[fl - 1]
	if bf != 1.0: boss.DebugSetHealth(boss.MaxHealth * bf)
	boss.DebugEndIntro()
	var t := 0.0
	var n := 0
	while is_instance_valid(boss) and not boss.Dead and t < 300.0:
		if dash_release: Input.action_release("dash"); dash_release = false
		var dt = 1.0 / 60.0
		t += dt; clock += dt
		attack(dt); watch()
		if n % THINK == 0: think()
		n += 1
		await physics_frame
		tick()
	release_all()
	add("b%d" % fl, t)
	await ticks(40)
	bossing = false
func run():
	await ticks(20)
	share_r = float(env("W_RALLY", "1")); share_h = float(env("W_HEARTS", "1")); hits = nums("W_HIT")
	var kit = env("W_KIT", "greedy")
	var h = int(env("W_HERO", "1"))
	var runs := 0
	var clean := 0
	var died := 0
	var first_at := {}
	var by := {}
	var relics := 0.0
	var low := 0
	var firstseed = int(env("W_FIRST", "1"))
	var sd = firstseed
	while runs < int(env("W_SEEDS", "20")) and sd < firstseed + 100:
		gm.DebugUnlockAll()
		gm.SelectedClass = h; gm.SelectedDifficulty = int(env("W_MODE", "0"))
		gm.DebugSetNextSeed(str(sd)); gm.StartNewRun()
		seed(sd)
		await ticks(110)
		hero = get_first_node_in_group("player")
		if int(env("W_STYLE", "-1")) >= 0 and hero.DebugSnapshot()["attack"] != int(env("W_STYLE", "-1")):
			gm.EndRun(false); await ticks(5); sd += 1; continue
		runs += 1
		var g0 = stats.get("gross", 0); var ral0 = stats.get("rally", 0); low_life = 99
		seen_picks = {}; deaths = []; rally_prev = 0; regained = 0
		top = hero.DebugSnapshot()["max_hp"]; life = top
		hook(); sync()
		var dm = float(env("W_DMG", "1"))
		if dm != 1.0: hero.DebugAddMod(1, 2, dm - 1.0, "bench")
		for m in [["W_KB", 8], ["W_DELAY", 2], ["W_REACH", 5]]:
			var x := float(env(m[0], "1"))
			if x != 1.0: hero.DebugAddMod(m[1], 2, x - 1.0, "bench" + m[0])
		var ids := []
		for f in [1, 2, 3]:
			fl = f
			if f > 1:
				gm.NextFloor(); await ticks(6)
				var again = get_first_node_in_group("player")
				if again != hero: hero = again; hook()
				take_stock()
			var cells := []
			var l: String = rm().DebugLayout()
			for i in l.length(): if l[i] == "1" and i != 40: cells.append(Vector2i(i % 9, i / 9))
			var tre := []; var rest := []
			for part in rm().DebugRoomItemsTyped().split(";"):
				if part.begins_with("3:"): tre.append(part.split(":")[1])
				elif part != "": rest.append(part.split(":")[1])
			for i in cells.size():
				place = "f%d" % f
				await room_fight(cells[i])
				if i == cells.size() / 2 and kit != "none": ids += tre; await give(tre)
			if kit == "greedy": ids += rest; await give(rest)
			place = "boss%d" % f
			await boss_fight()
			if f < 3 and kit != "none":
				for x in gm.DebugDrawSequence(str(sd * 10 + f), 30, f, 0.0).split(","):
					var id = x.split(":")[0]
					if not id in ids: ids.append(id); await give([id]); break
		relics += hero.DebugSnapshot()["relics"].size()
		rows.append("%d:%d:%d:%d:%d" % [sd, stats.get("gross", 0) - g0, stats.get("rally", 0) - ral0, low_life, deaths.size()])
		if deaths.is_empty(): clean += 1
		else: first_at[deaths[0].split(":")[0]] = first_at.get(deaths[0].split(":")[0], 0) + 1
		died += deaths.size()
		for x in deaths: by[x.split(":")[1]] = by.get(x.split(":")[1], 0) + 1
		gm.EndRun(false); await ticks(5)
		sd += 1
	var r := maxf(1, runs)
	print("WHOLE|T=%s|hero=%d|style=%s|mode=%s|kit=%s|hp=%s|bhp=%s|dmg=%s|hit=%s|rally=%s|hearts=%s|bot=%s|runs=%d|unbeaten=%d|deaths=%.2f|relics=%.1f|gross=%.1f|room=%.1f|boss=%.1f|rallied=%.1f|heartsDropped=%.1f|t1=%.1f|t2=%.1f|t3=%.1f|b=%.0f/%.0f/%.0f|first=%s|by=%s" % [env("W_KB","1")+","+env("W_DELAY","1")+","+env("W_REACH","1")+","+env("W_SPEED","1")+","+env("W_MORE","0"), h, env("W_STYLE", "-"), env("W_MODE", "0"), kit, env("W_HP", "1"), env("W_BHP", "1"), env("W_DMG", "1"), env("W_HIT", "1"), env("W_RALLY", "1"), env("W_HEARTS", "1"), env("W_BOT", "nodash"), runs, clean, died / r, relics / r, stats.get("gross", 0) / r, stats.get("room", 0) / r, stats.get("boss", 0) / r, stats.get("rally", 0) / r, stats.get("hearts", 0) / r, stats.get("t1", 0) / maxf(1, stats.get("n1", 0)), stats.get("t2", 0) / maxf(1, stats.get("n2", 0)), stats.get("t3", 0) / maxf(1, stats.get("n3", 0)), stats.get("b1", 0) / r, stats.get("b2", 0) / r, stats.get("b3", 0) / r, first_at, by])
	print("CAUSE|%s|floors=%.1f/%.1f/%.1f" % [cause, flo[0] / r, flo[1] / r, flo[2] / r])
	print("ROWS|" + ",".join(rows))
	quit()
