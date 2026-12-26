extends "res://tests/game/test_boss_fights.gd"
# Own bench (scratchpad only). Changes to the repo's bot fights, set by FIGHT_KITS names:
#   careful / greedy: the relics that seed really offers until this boss (treasure + earlier bosses / + shop + secret)
#   X@hp1.5 boss health factor (the guard's rate grows along), X@dmg0.8 hero damage factor, X@relicsN: N drawn relics
#   Rally stays: health is not refilled after a hit
func fight(b: int, h: int, kit: String, run_seed: int, mode: int, floor_no: int):
	gm.DebugUnlockAll()
	gm.SelectedClass = h
	gm.SelectedDifficulty = mode
	gm.DebugSetNextSeed(str(7000 + run_seed * 131))
	gm.StartNewRun()
	seed(run_seed)
	await ticks(60)
	hero = get_first_node_in_group("player")
	for e in live("enemies"): e.queue_free()
	var parts = kit.split("@")
	var hpf = 1.0
	var dmgf = 1.0
	var want = -1
	for p in parts:
		if p.begins_with("hp"): hpf = float(p.substr(2))
		if p.begins_with("dmg"): dmgf = float(p.substr(3))
		if p.begins_with("relics"): want = int(p.substr(6))
	if parts[0] == "careful" or parts[0] == "greedy":
		var ids = []
		for f in range(1, floor_no + 1):
			for part in rm().DebugRoomItemsTyped().split(";"):
				if part.begins_with("3:") or (parts[0] == "greedy" and part != ""): ids.append(part.split(":")[1])
			if f < floor_no:
				for x in gm.DebugDrawSequence(str(run_seed * 10 + f), 30, f, 0.0).split(","):
					if not x.split(":")[0] in ids: ids.append(x.split(":")[0]); break
				gm.NextFloor()
				await ticks(4)
				for e in live("enemies"): e.queue_free()
		hero = get_first_node_in_group("player")
		for id in ids: hero.GrantRelic(id)
	elif want > 0:
		var got = 0
		for id in gm.DebugDrawSequence(str(run_seed + 1), 60, floor_no, 0.0).split(","):
			if got < want and hero.GrantRelic(id.split(":")[0]): got += 1
	if dmgf != 1.0: hero.DebugAddMod(1, 2, dmgf - 1.0, "bench")
	rm().CurrentRoom.LockRoom()
	var origin = rm().CurrentRoom.global_position
	room = Rect2(origin + Vector2(78, 80), Vector2(1280 - 156, 720 - 160))
	var s = hero.DebugSnapshot()
	melee = s["attack"] == 1
	charging = s["attack"] == 2
	speed = s["speed"]
	reach_px = s["range"] * (0.5 if "boomerang" in s["behaviours"] else 1.0)
	charge_t = 0.0
	aim = null
	mouse = bot.begins_with("mouse")
	trail.clear()
	hand.seed = run_seed + 1
	miss = 0.0
	boss = load(BOSSES[b][1]).instantiate()
	boss.SpawnFloor = floor_no
	rm().CurrentRoom.add_child(boss)
	boss.global_position = origin + Vector2(640, 260)
	hero.global_position = origin + Vector2(640, 500)
	await ticks(2)
	if hpf != 1.0: boss.DebugSetHealth(boss.MaxHealth * hpf)
	boss.DebugEndIntro()
	hero.DebugSetHealthPool(POOL)
	var hp = POOL
	var wards = s["wards"]
	var coins = s["coins"]
	var pays = s["hero"] == "tithe_warden"
	var health = s["max_hp"] + s["wards"] + (ceili(coins / 3.0) if pays else 0)
	var rec = {"time": 0.0, "damage": 0, "net": 0, "died_at": -1.0, "breaks": 0, "parries": 0, "open": 0.0, "peak": 0, "opendmg": 0.0}
	lanes = {}
	why = {}
	var limit = IDLE_FIGHT if bot == "idle" else MAX_FIGHT
	var was_broken = false
	var was_reeling = false
	var n = 0
	var low = 0
	var last_hp = boss.Health
	var full_hp = boss.MaxHealth
	while is_instance_valid(boss) and not boss.Dead and rec.time < limit:
		if dash_release: Input.action_release("dash"); dash_release = false
		var dt = root.get_physics_process_delta_time()
		rec.time += dt
		clock += dt
		attack(dt)
		watch()
		if bot != "idle" and n % THINK == 0: think()
		n += 1
		if boss.IsBroken and not was_broken: rec.breaks += 1
		if boss.IsReeling and not was_reeling: rec.parries += 1
		was_broken = boss.IsBroken; was_reeling = boss.IsReeling
		var is_open = boss.IsBroken or boss.IsExposed
		if is_open: rec.open += dt
		await physics_frame
		if is_instance_valid(boss):
			if is_open: rec.opendmg += maxf(0.0, last_hp - boss.Health)
			last_hp = boss.Health
		var after = hero.DebugSnapshot()
		melee = after["attack"] == 1
		if after["max_hp"] != POOL:
			hero.DebugSetHealthPool(POOL); hero.DebugSetHealth(hp); after = hero.DebugSnapshot()
		var lost = maxi(0, hp - after["hp"]) + maxi(0, wards - after["wards"])
		if pays: lost += ceili(maxi(0, coins - after["coins"]) / 3.0)
		rec.damage += lost
		rec.net += lost - maxi(0, after["hp"] - hp)
		if rec.net >= health and rec.died_at < 0.0: rec.died_at = rec.time
		hp = after["hp"]
		wards = after["wards"]; coins = after["coins"]
	release_all()
	rec.won = is_instance_valid(boss) and boss.Dead
	print("PFIGHT|%s|%s|%s|%s|%s|seed=%d|style=%d|relics=%d|dmg=%.2f|delay=%.3f|syn=%d|time=%.1f|gross=%.1f|net=%.1f|hearts=%.1f|lived=%s|breaks=%d|parries=%d|open=%.0f|opendmg=%.0f|won=%s" % [BOSSES[b][0], HERO_NAMES[h], bot, kit, MODES[mode], run_seed, s["attack"], s["relics"].size(), s["damage"], s["fire_rate"], s["synergies"].size(), rec.time, rec.damage / 2.0, rec.net / 2.0, health / 2.0, rec.died_at < 0.0, rec.breaks, rec.parries, 100.0 * rec.open / maxf(1.0, rec.time), 100.0 * rec.opendmg / full_hp, rec.won])
	await ticks(30)
	gm.EndRun(false)
	await ticks(20)
func judge(_k, _f): pass
