extends "res://tests/bench_fight_rooms.gd"
# Own bench (scratchpad only): the repo's room bot, with relics a seed really offers, foe health and hero damage factors, and Rally left alone.
# R_KIT none|careful|greedy  R_HP foe health factor  R_DMG hero damage factor  R_MODE difficulty  R_SPEED foe walking factor
func quiet_mult(): pass
func offered(floor_no: int, greedy: bool, run: int) -> Array:
	var got := []
	for part: String in rm().DebugRoomItemsTyped().split(";"):
		if part == "": continue
		if part.begins_with("3:") or greedy: got.append(part.split(":")[1])
	return got
func measure(cls: int, floor_no: int) -> void:
	var kit := env("R_KIT", "none")
	var hpf := float(env("R_HP", "1"))
	var dmgf := float(env("R_DMG", "1"))
	var mode := int(env("R_MODE", "0"))
	var only_style := int(env("R_STYLE", "-1"))
	var rows := []
	var causes := {}
	var kinds := {}
	var who := ""
	var relic_n := 0.0
	var first := int(env("BENCH_FIRST", "1"))
	var runs := 0
	var dead_real := 0
	for s in range(first, first + int(env("BENCH_SEEDS", "10"))):
		gm.DebugUnlockAll()
		gm.SelectedClass = cls
		gm.SelectedDifficulty = mode
		gm.DebugSetNextSeed(str(s))
		gm.StartNewRun()
		seed(s)
		await ticks(110)
		var hero: Node2D = get_first_node_in_group("player")
		if only_style >= 0 and hero.DebugSnapshot()["attack"] != only_style: gm.EndRun(false); await ticks(3); continue
		var ids := []
		# This floor's items are not in the hands yet when its first fights begin: only half of its fights would have them. Counted: earlier floors.
		while gm.CurrentFloor < floor_no:
			if kit != "none":
				ids += offered(gm.CurrentFloor, kit == "greedy", s)
				var boss: String = gm.DebugDrawSequence(str(s * 10 + gm.CurrentFloor), 30, gm.CurrentFloor, 0.0)
				for b: String in boss.split(","):
					var id := b.split(":")[0]
					if not id in ids: ids.append(id); break
			gm.NextFloor()
			await ticks(4)
		hero = get_first_node_in_group("player")
		for id: String in ids: hero.GrantRelic(id)   # an active is no relic and is refused
		if dmgf != 1.0: hero.DebugAddMod(1, 2, dmgf - 1.0, "bench")
		runs += 1
		relic_n += hero.DebugSnapshot()["relics"].size()
		who = hero.DebugSnapshot()["hero"]
		var real_max: int = hero.DebugSnapshot()["max_hp"]
		var layout: String = rm().DebugLayout()
		var plan := {}
		for line: String in rm().DebugPlan().split("\n"): plan[line.get_slice(" ", 0)] = line
		var lost_run := 0
		for i in layout.length():
			if layout[i] != "1" or i == 40: continue
			hero = get_first_node_in_group("player")
			var cell := Vector2i(i % 9, i / 9)
			var from := "top"
			for d: Array in [["bottom", Vector2i.UP], ["top", Vector2i.DOWN], ["right", Vector2i.LEFT], ["left", Vector2i.RIGHT]]:
				if rm().IsRoomAt(cell + d[1]): from = d[0]
			rm().EnterRoom(cell, from)
			await ticks(1)
			hero.DebugSetHealthPool(40); hero.DebugSetHealth(40)
			var snap: Dictionary = hero.DebugSnapshot()
			for e: Node in foes():
				if hpf != 1.0: e.DebugSetHealth(e.MaxHealth * hpf)
				var k: String = e.scene_file_path.get_file().replace("Enemy.tscn", "")
				kinds[k] = kinds.get(k, 0) + 1
			var hp: int = snap["hp"]
			var wards: int = snap["wards"]
			var gross := 0
			var wardhits := 0
			var t := 0.0
			var count := foes().size()
			while not foes().is_empty() and t < MAX_S:
				play(hero, snap["attack"] == 1, snap["range"])
				await physics_frame
				t += 1.0 / 60.0
				var now: Dictionary = hero.DebugSnapshot()
				if now["max_hp"] != 40:
					var keep := hp
					hero.DebugSetHealthPool(40); hero.DebugSetHealth(keep)
					now = hero.DebugSnapshot()
				if now["hp"] < hp or now["wards"] < wards:
					gross += maxi(0, hp - now["hp"]) + maxi(0, wards - now["wards"])
					wardhits += maxi(0, wards - now["wards"])
					causes[hero.DebugHurtBy] = causes.get(hero.DebugHurtBy, 0) + 1
				hp = now["hp"]; wards = now["wards"]
			let_go()
			var net := 40 - hp + wardhits
			rows.append([gross, net, t, count, 1 if t >= MAX_S else 0])
			for e: Node in foes(): e.queue_free()
			await ticks(3)
		gm.EndRun(false)
		await ticks(3)
	var g := 0.0; var n := 0.0; var c := 0.0; var late := 0; var ts := []
	for r in rows: g += r[0]; n += r[1]; c += r[3]; ts.append(r[2]); late += r[4]
	var m := maxf(1.0, rows.size())
	var sp := 0.0
	for r in rows: sp += (r[0] - g / m) ** 2
	var unhit := rows.filter(func(r): return r[0] == 0).size()
	print("PROOMS|%s|style%d|f%d|kit=%s|hp=%.2f|dmg=%.2f|mode%d|runs=%d|fights=%d|foes=%.2f|relics=%.1f|hits=%.2f±%.2f|net=%.2f|sec=%.1f|unhit=%d%%|late=%d|%s|%s" % [who, only_style, floor_no, kit, hpf, dmgf, mode, runs, rows.size(), c / m, relic_n / maxf(1, runs), g / m, 1.96 * sqrt(sp / maxf(1.0, m - 1) / m), n / m, median(ts), 100 * unhit / m, late, causes, kinds])
