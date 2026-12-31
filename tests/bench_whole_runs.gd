extends "res://tests/game/test_boss_fights.gd"

# A bot plays whole three-floor runs with the real controls and tells how much health they cost. Not a test: it measures, for balance.
# In rooms it walks and attacks and doesn't dodge (W_DODGE=1: it sidesteps), at bosses it is the bot of test_boss_fights without the dash.
# The hero's health is kept beside the game ("life") over a pool of 40 half hearts, so a run goes on after a death and all deaths are counted.
# It teleports between rooms, so the walk and what is found on it are missing. Its numbers compare two versions of the game, not two people.
# Run it like a test, with a profile folder of its own (see tests/run_tests.ps1), --headless --fixed-fps 60, and:
# W_HERO 0..7, W_FIRST first seed, W_SEEDS how many, W_MODE 0 Normal 1 Hard 2 Nightmare, W_KIT none|careful|greedy, W_STYLE 0 only tears 1 only
# blade (the Mummer), W_DODGE, W_BURDEN ids of burdens with commas, W_BOT nodash|dash, W_DMG times the hero's damage, W_PICK 0 the first of two relics 1 the one with more damage.
# W_PATH 1: with the hero's Path. W_RHYTHM for Anvil: both (tap, then cut)|tap|hold; for Hanging Stars: both (2 s, then a pause of 0.3 s)|hold.
# W_DASH 1: dashes whenever it can, so the Sundered changes form all the time.
# W_DARK "2", "3" or "2,3": those floors by the dark way; the first of its two relics is taken after the last fight.
# Prints WHOLE (averages of a run), CAUSE (health lost by cause) and ROWS (seed:lost:won by striking back:lowest:deaths).

# What a relic adds to the damage of an ordinary hero, roughly, in percent (W_PICK=1)
const WORTH = {"veil_tear": 20, "quickening_shard": 25, "ghost_needle": 12, "twin_prism": 40, "trinity_core": 65, "death_scythe": 30,
	"heavy_reliquary": 25, "splinterglass": 35, "swelling_ember": 20, "sermon_bell": 40, "second_hand": 15, "folded_veil": 15, "solar_core": 25,
	"viper_fang": 25, "thorned_rosary": 12, "stormglass_vial": 25, "witchfire_wick": 15, "gravebloom_seed": 40, "returning_sickle": 50,
	"gargoyle_pup": 30, "spectral_blade": 30, "orbiting_skull": 15, "executioners_brand": 20, "wraithglass_lens": 5, "last_vigil": 5,
	"hollow_comet": 10, "frost_needle": 10, "winters_hymn": 10, "rubber_core": 10, "ossuary_drum": 15, "bloodlust_sigil": 15, "carrion_moths": 15}

var held := ""
var still := 0.0
var around := 0.0
var side := 1.0
var was := Vector2.ZERO
var life := 0
var top := 0
var hp := 40
var wards := 0
var rallied := 0
var seen_picks := {}
var stats := {}
var place := ""
var deaths := []
var fl := 1
var bossing := false
var cause := {}
var rows := []
var low_life := 99
var flo := [0,0,0]

func env(n, o):
	var v := OS.get_environment(n)
	return v if v != "" else o

func add(k, v): stats[k] = stats.get(k, 0) + v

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
		add("hearts", 1)
	var now = hero.DebugSnapshot()
	if now["rally_won"] > rallied: add("rally", now["rally_won"] - rallied)
	rallied = now["rally_won"]
	if now["max_hp"] != 40:
		if now["max_hp"] != top: top = now["max_hp"]; life = mini(life, top)
		sync(); return
	var d = now["hp"] - hp
	if now["wards"] < wards: add("wardhits", wards - now["wards"]); add("gross", wards - now["wards"])
	wards = now["wards"]
	if d < 0:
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

# ── Anvil: the button as a hand would press it, 4 steps (0.07 s) for every change ──
var anvil := false
var blow := 0      # 0 holds for a cut, 1 lets go, 2 taps, 3 lets go
var blow_t := 0

func anvil_down(near: bool) -> bool:
	blow_t += 1
	var rhythm: String = env("W_RHYTHM", "both")
	var need: int = 4
	if blow == 0:
		if rhythm == "tap" and near: need = 4
		else: need = int(hero.AnvilTime * 60.0) + 2
	if blow_t > need and (blow != 0 or near):
		blow_t = 1
		blow = (blow + 1) % (4 if rhythm == "both" else 2)
	return blow % 2 == 0

var stars := false
var star_t := 0
func stars_rest() -> bool:
	star_t = (star_t + 1) % 138
	return env("W_RHYTHM", "both") == "both" and star_t >= 120

func attack(dt: float):
	if stars and stars_rest():
		for a in ["shoot_up", "shoot_down", "shoot_left", "shoot_right"]: press(a, false)
		return
	if not anvil: super(dt); return
	var d: Vector2 = aim_at() - hero.global_position
	var want := ("shoot_right" if d.x > 0 else "shoot_left") if absf(d.x) > absf(d.y) else ("shoot_down" if d.y > 0 else "shoot_up")
	# In reach of the blade; with a relic that makes the blade send a wave, from further away
	if not anvil_down(d.length() < (85.0 if hero.DebugSnapshot()["behaviours"].is_empty() else 220.0)): want = ""
	for a in ["shoot_up", "shoot_down", "shoot_left", "shoot_right"]: press(a, a == want)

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
		for e in foes():     # 0.3 s after it began to lift its spade: out of the arc on foot
			if not "Guard" in e.scene_file_path or not e.DebugAimFinal: continue
			var rel3: Vector2 = me - e.global_position
			if rel3.length() > 114.0 or absf(e.DebugAim.angle_to(rel3)) > deg_to_rad(48.0): continue
			push += e.DebugAim.rotated(PI / 2.0 * (1.0 if e.DebugAim.angle_to(rel3) >= 0.0 else -1.0)) * 3.0
		if push.length() > 0.2: v = push.normalized(); around = 0.0
	if around > 0.0:
		around -= 1.0 / 60.0
		v = d.normalized().rotated(side * PI / 2.0)
	for a in [["move_right", v.x > 0.3], ["move_left", v.x < -0.3], ["move_down", v.y > 0.3], ["move_up", v.y < -0.3]]:
		if a[1]: Input.action_press(a[0])
		else: Input.action_release(a[0])
	var want := ("shoot_right" if d.x > 0 else "shoot_left") if absf(d.x) > absf(d.y) else ("shoot_down" if d.y > 0 else "shoot_up")
	if charging:   # a fireball: hold until it is charged and a foe is in line, then let go for one step
		charge_t += 1.0 / 60.0
		if charge_t > 0.1 and held != "": want = held
		if charge_t > 0.85 and (minf(absf(d.x), absf(d.y)) < 34.0 or charge_t > 1.6): charge_t = 0.0; let_go_attack(); return
	if stars and stars_rest():
		let_go_attack(); return
	if anvil and not anvil_down(d.length() < 75.0):
		let_go_attack(); return
	if want != held:
		if held != "": Input.action_release(held)
		Input.action_press(want); held = want

# For the Sundered: a dash as soon as the last one has cooled down
func swap():
	if env("W_DASH", "0") != "1": return
	if Input.is_action_pressed("dash"): Input.action_release("dash")
	elif hero.DashReadyRatio >= 1.0: Input.action_press("dash")

func let_go_attack():
	if held != "": Input.action_release(held)
	held = ""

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
	add("foes", foes().size())
	var s = hero.DebugSnapshot()
	var t := 0.0
	while not foes().is_empty() and t < 60.0:
		charging = s["attack"] == 2
		swap()
		s = hero.DebugSnapshot()
		play(s["attack"] == 1, s["range"] * (0.73 if stars else 1.0))   # it stands at 70% of that, the stars stop at 60%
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
	speed = s["speed"]; reach_px = s["range"] * (0.6 if stars else 0.5 if "boomerang" in s["behaviours"] else 1.0)
	charge_t = 0.0; aim = null; lanes = {}; why = {}; trail.clear()
	bot = env("W_BOT", "nodash")
	boss = load(BOSSES[fl - 1][1]).instantiate()
	boss.SpawnFloor = fl
	# W_FORM: "" as the seed deals them, 0 the known bosses, 1 each first or second boss with its other face
	boss.Form = gm.DebugBossForm(fl) if env("W_FORM", "") == "" else FORMS[fl - 1] if env("W_FORM", "") == "1" and fl < 3 else ""
	rm().CurrentRoom.add_child(boss)
	boss.global_position = origin + Vector2(640, 260)
	hero.global_position = origin + Vector2(640, 500)
	await ticks(2)
	boss.DebugEndIntro()
	var t := 0.0
	var n := 0
	while is_instance_valid(boss) and not boss.Dead and t < 300.0:
		if dash_release: Input.action_release("dash"); dash_release = false
		var dt = 1.0 / 60.0
		t += dt; clock += dt
		swap()
		if env("W_DASH", "0") == "1": melee = hero.InBodyForm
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
		for id in ["wanderer", "bladesmith", "sundered"]: gm.DebugSetPref("path_" + id, int(env("W_PATH", "0")))
		gm.DebugChooseBurdens(env("W_BURDEN", ""))   # ids, separated by commas
		gm.DebugSetNextSeed(str(sd)); gm.StartNewRun()
		seed(sd)
		await ticks(110)
		hero = get_first_node_in_group("player")
		if int(env("W_STYLE", "-1")) >= 0 and hero.DebugSnapshot()["attack"] != int(env("W_STYLE", "-1")):
			gm.EndRun(false); await ticks(5); sd += 1; continue
		runs += 1
		anvil = hero.DebugSnapshot()["path"] == "anvil"
		stars = hero.DebugSnapshot()["path"] == "hanging_stars"
		var g0 = stats.get("gross", 0); var ral0 = stats.get("rally", 0); low_life = 99
		seen_picks = {}; deaths = []; rallied = 0
		top = hero.DebugSnapshot()["max_hp"]; life = top
		sync()
		var dm = float(env("W_DMG", "1"))
		if dm != 1.0: hero.DebugAddMod(1, 2, dm - 1.0, "bench")
		var ids := []
		for f in [1, 2, 3]:
			fl = f
			if f > 1:
				gm.Descend(str(f) in env("W_DARK", "").split(",")); await ticks(6)
				var again = get_first_node_in_group("player")
				if again != hero: hero = again; rallied = hero.DebugSnapshot()["rally_won"]
				take_stock()
			var cells := []
			var l: String = rm().DebugLayout()
			for i in l.length(): if l[i] == "1" and i != 40: cells.append(Vector2i(i % 9, i / 9))
			var tre := []; var rest := []
			var typed: PackedStringArray = rm().DebugRoomItemsTyped().split(";", false)
			var offers: PackedStringArray = rm().DebugRoomItems().split(";", false)
			for i in typed.size():
				var two := offers[i].get_slice("=", 1).split("+")
				if two.size() > 1: tre.append(two[1] if env("W_PICK", "0") == "1" and WORTH.get(two[1], 0) > WORTH.get(two[0], 0) else two[0])
				elif typed[i].begins_with("3:"): tre.append(two[0])
				elif not (typed[i].begins_with("5:") and "lean_altar" in gm.DebugRunBurdens()): rest.append(two[0])
			for i in cells.size():
				place = "f%d" % f
				await room_fight(cells[i])
				if i == cells.size() / 2 and kit != "none": ids += tre; await give(tre)
			if gm.DarkFloor:
				var paid: String = rm().DebugGifts().get_slice("=", 1).get_slice("+", 0)
				if paid != "": ids.append(paid); add("dark", 1); await give([paid])
			if kit == "greedy": ids += rest; await give(rest)
			place = "boss%d" % f
			await boss_fight()
			if f < 3 and kit != "none" and not "lean_altar" in gm.DebugRunBurdens():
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
	print("WHOLE|hero=%d|style=%s|mode=%s|kit=%s|dmg=%s|dodge=%s|bot=%s|runs=%d|unbeaten=%d|deaths=%.2f|relics=%.1f|gross=%.1f|room=%.1f|boss=%.1f|rallied=%.1f|heartsDropped=%.1f|t1=%.1f|t2=%.1f|t3=%.1f|b=%.0f/%.0f/%.0f|first=%s|by=%s" % [
		h, env("W_STYLE", "-"), env("W_MODE", "0"), kit, env("W_DMG", "1"), env("W_DODGE", "0"), env("W_BOT", "nodash"), runs, clean, died / r, relics / r,
		stats.get("gross", 0) / r, stats.get("room", 0) / r, stats.get("boss", 0) / r, stats.get("rally", 0) / r, stats.get("hearts", 0) / r,
		stats.get("t1", 0) / maxf(1, stats.get("n1", 0)), stats.get("t2", 0) / maxf(1, stats.get("n2", 0)), stats.get("t3", 0) / maxf(1, stats.get("n3", 0)),
		stats.get("b1", 0) / r, stats.get("b2", 0) / r, stats.get("b3", 0) / r, first_at, by])
	print("DARK|%d relics" % stats.get("dark", 0))
	print("BURDENS|" + gm.DebugRunBurdens())
	print("CAUSE|%s|floors=%.1f/%.1f/%.1f" % [cause, flo[0] / r, flo[1] / r, flo[2] / r])
	print("ROWS|" + ",".join(rows))
	quit()
