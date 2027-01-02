extends SceneTree

# A boss fought again from the menu (BossDuels). DUEL_PART: "trace" or "fight".
# trace: with a saved run on disk, a fight won, lost, restarted and left changes neither the save, its copy and the settings file nor anything in the
#        database or the profile; a run right after it counts again, and Continue gives the old run.
# fight: each boss on each difficulty is the one of a run; the plain hero at a door, the boss after the fade, nothing in the room afterwards.

const SAVE := "user://veilbound_run_guest.json"
const SETTINGS := "user://settings.cfg"
const MUMMER := 4
const TITHE := 6
const BLADE := 1
var gm: Node
var sm: Node
var duels: Node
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
	sm = root.get_node("SettingsManager")
	run()

func ticks(n: int) -> void:
	for i in n: await physics_frame

func until(done: Callable, seconds: float) -> bool:
	for i in int(seconds * 60.0):
		if done.call(): return true
		await physics_frame
	return done.call()

func live(group: String) -> Array:
	var all := []
	for n in get_nodes_in_group(group): if not n.is_queued_for_deletion(): all.append(n)
	return all
func pl() -> Node: return live("player")[0] if live("player").size() > 0 else null
func boss() -> Node:
	for e: Node in live("enemies"): if e.has_method("DebugEndIntro"): return e
	return null
func boss_id() -> int: return boss().get_instance_id() if boss() != null else 0
func rm() -> Node:
	for c in current_scene.get_children():
		if c.has_method("DebugRoomItems") and not c.is_queued_for_deletion(): return c
	return null
func button(name: String) -> Button: return current_scene.find_child(name, true, false)
func in_menu() -> bool: return current_scene != null and current_scene.find_child("PlayButton", true, false) != null
func in_duel() -> bool: return duels.DebugActive() != ""

func files() -> String:
	gm.DebugFinishSaving()
	return "%s %s %s %s" % [FileAccess.get_md5(SAVE), FileAccess.get_md5(SAVE + ".bak"), FileAccess.get_md5(SETTINGS), FileAccess.file_exists(SAVE + ".tmp")]

func to_menu() -> void:
	gm.ReturnToMenu()
	await until(in_menu, 3.0)
	await ticks(30)

func fight(id: String) -> void:
	var old := boss_id()
	duels.DebugStart(id)
	await until(func() -> bool: return in_duel() and boss_id() != 0 and boss_id() != old, 4.0)

func first_difference(a: String, b: String) -> String:
	var x := a.split("\n")
	var y := b.split("\n")
	for line in y: if not x.has(line): return "new: " + line.left(120)
	for line in x: if not y.has(line): return "gone: " + line.left(120)
	return ""

var before_files := ""
var before_all := ""
func untouched(label: String) -> void:
	var all: String = gm.DebugEverything()
	ok(label + "_files", files() == before_files)
	ok(label + "_profile", all == before_all, first_difference(before_all, all))

func run() -> void:
	await ticks(20)
	duels = gm.get_node("BossDuels")
	match OS.get_environment("DUEL_PART"):
		"fight": await part_fight()
		_: await part_trace()
	finish()

# What a run would count: relics, a synergy, the dagger, a shot sent back, a broken stone, coins in the purse
var seen := {}
func play() -> void:
	var hero := pl()
	hero.DebugInvincible = true
	hero.GrantRelic("viper_fang")
	hero.GrantRelic("solar_core")
	hero.DebugSetHealthPool(6)   # the Warden has half a heart, and the dagger costs one
	hero.GrantActiveItem("bloodbound_dagger", -1)
	hero.DebugUseActive()
	if boss() != null:
		boss().DebugEndIntro()
		boss().DebugHoldAttacks = true
		await ticks(10)
		boss().DebugForceAttack("sweep")
		await ticks(12)
		boss().OnMeleeHit(Vector2.UP)
	var stone: Node2D = load("res://scenes/environments/RoomObstacle.tscn").instantiate()
	stone.Type = 1
	stone.DropRoll = 0.9
	rm().CurrentRoom.add_child(stone)
	stone.global_position = hero.global_position + Vector2(0, -150)
	await ticks(2)
	stone.Explode()
	await ticks(30)   # the coins are looked at four times a second

func part_trace() -> void:
	# The player's own things: a run that has earned something waits on disk, hints are left, only floor 1 was ever seen
	gm.SelectedClass = 0
	gm.DebugSetNextSeed("4242")
	gm.StartNewRun()
	await ticks(110)
	gm.DebugAddCounter("deflects", 100000)   # an achievement with its ash: the end page of the waiting run tells it
	gm.DebugAddCounter("obstacles", 3)
	await to_menu()
	sm.SaveSettings()
	before_files = files()
	before_all = gm.DebugEverything()
	ok("a_run_waits_and_has_earned_something", button("ContinueButton").visible and gm.DebugRunEarned() != "" and gm.DebugRunAsh() > 0, gm.DebugRunEarned())
	ok("only_floor_1_was_seen", gm.DebugCounter("max_floor") == 1 and gm.DebugCounter("max_coins") < 15, "%d %d" % [gm.DebugCounter("max_floor"), gm.DebugCounter("max_coins")])
	ok("all_hints_are_left", sm.HintsLeft("guard") > 0 and sm.ParryHintsLeft > 0)

	# The Sovereign with the hero who starts with 15 coins: won, and everything that counts happens on the way
	gm.SelectedClass = TITHE
	await fight("veil_sovereign")
	ok("the_fight_is_on", in_duel() and gm.CurrentFloor == 3 and gm.IsRunActive)
	gm.DebugSaveNow()
	untouched("begun")
	for e: String in ["RelicAcquired", "ActiveItemAcquired", "ActiveItemUsed", "SynergyActivated", "ProjectileDeflected", "ObstacleDestroyed", "RoomEntered"]:
		seen[e] = gm.DebugEventCount(e)
	seen["RoomEntered"] -= 1   # by the fight itself
	await play()
	for e: String in ["RelicAcquired", "ActiveItemAcquired", "ActiveItemUsed", "SynergyActivated", "ProjectileDeflected", "ObstacleDestroyed", "RoomEntered"]:
		ok("it_happened_" + e, gm.DebugEventCount(e) > seen[e])
	untouched("played")
	boss().DebugKill()
	ok("the_boss_is_beaten", gm.DebugEventCount("BossDefeated") == 1)
	await ticks(20)
	ok("won_at_the_blow", duels.Won and not gm.DebugRunWon())
	untouched("falling_apart")
	# Restart while it falls apart: no win of a run comes of it
	gm.RestartRun()
	await until(func() -> bool: return boss() != null and not duels.Won, 5.0)
	ok("again_is_the_same_fight", duels.DebugActive() == "veil_sovereign" and gm.DebugEventCount("RunEnded") == 0)
	untouched("restarted_while_it_falls")
	boss().DebugKill()
	ok("the_end_comes", await until(func() -> bool: return gm.DebugEventCount("DuelEnded") == 1, 8.0))
	ok("no_run_has_ended", gm.DebugEventCount("RunEnded") == 0 and not gm.IsRunActive)
	gm.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	untouched("won")

	# Lost
	gm.SelectedClass = 0
	await fight("quenched_goliath")
	boss().DebugEndIntro()
	pl().DebugSetHealth(1)
	pl().TakeDamage(10)
	ok("the_loss_ends_it", await until(func() -> bool: return gm.DebugEventCount("DuelEnded") == 2, 5.0) and not duels.Won)
	untouched("lost")

	# The Mummer: a kit that would fill the codex
	gm.SelectedClass = MUMMER
	await fight("veil_goliath")
	ok("the_mummer_has_a_kit", gm.DebugEventCount("RelicAcquired") >= 4)
	untouched("with_a_kit")

	# The hints: a strike that can be parried, a parry, a stiff guard and a won-back half heart
	gm.SelectedClass = BLADE
	await fight("veil_sovereign")
	boss().DebugHoldAttacks = true
	boss().DebugEndIntro()
	pl().global_position = boss().global_position + Vector2(0, 200)
	await ticks(30)
	boss().DebugForceAttack("sweep")
	await ticks(12)
	ok("no_parry_hint", boss().CanBeParriedNow and not current_scene.find_child("ParryHint", true, false).visible)
	boss().OnMeleeHit(Vector2.UP)
	await ticks(5)
	for i in 6: boss().TakeDamage(boss().DebugGuardRate(), false)
	await ticks(3)
	ok("the_guard_is_stiff", boss().GuardStiffness > 0.5)
	pl().TakeDamage(1)
	await ticks(3)
	for i in 6: pl().DebugStrikeBack(true)
	await ticks(3)
	ok("no_hint_at_all", not current_scene.find_child("GuideHint", true, false).visible)
	untouched("hints")

	# The window is closed in the middle, then the fight is left from the pause menu
	gm.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	untouched("closed")
	current_scene.get_node("HUD").TogglePauseMenu()
	await ticks(5)
	button("MenuButton").pressed.emit()
	ok("left_for_the_menu", await until(in_menu, 3.0))
	ok("the_fight_is_over", not in_duel() and not paused)
	untouched("left")
	await ticks(30)
	ok("continue_is_there", button("ContinueButton").visible and gm.DebugSavedFloor() == 1)

	# The opposite: the old run goes on, is saved again, and the next one counts
	gm.ContinueSavedRun()
	await ticks(110)
	ok("the_old_run_continues", gm.DebugRunSeed() == "4242" and gm.SelectedClass == 0 and gm.DebugRunEarned() != "", gm.DebugRunSeed())
	gm.DebugSaveNow()
	ok("it_is_saved_again", files() != before_files)
	gm.EndRun(false)
	await ticks(10)
	ok("it_counts_when_it_ends", gm.DebugCounter("runs") == 1 and gm.DebugCounter("deaths") == 1 and gm.DebugRunHistory().size() == 1)
	gm.RestartRun()
	await ticks(110)
	var had: int = gm.DebugCounter("obstacles")
	await play()
	gm.EndRun(true)
	await ticks(10)
	ok("the_next_run_counts", gm.DebugCounter("wins") == 1 and gm.DebugCounter("obstacles") == had + 1 and gm.DebugCounter("dagger_uses") == 1 and gm.DebugRunHistory().size() == 2 and gm.DebugHasMark("wanderer:Normal"))

func part_fight() -> void:
	gm.DebugUnlockAll()
	var lab: RefCounted = load("res://scripts/bosses/spine/BossLab.cs").new()
	var veil: ColorRect = root.find_child("Veil", true, false)
	# Each as in a run: the same seed, floor and difficulty, walked into
	for mode in 3:
		for row: Array in [["veil_goliath", 1, ""], ["quenched_goliath", 1, "quenched"], ["shadow_weaver", 2, ""], ["moulted_weaver", 2, "moulted"], ["veil_sovereign", 3, ""]]:
			var s := 1
			while lab.FormOn(str(s), row[1]) != row[2]: s += 1
			gm.SelectedClass = 0
			gm.SelectedDifficulty = mode
			gm.DebugSetNextSeed(str(s))
			gm.StartNewRun()
			await ticks(70)
			for i in row[1] - 1: gm.NextFloor()
			await ticks(2)
			rm().EnterRoom(rm().BossRoomCell, "top")
			await ticks(3)
			var there := facts()
			gm.DebugSetNextSeed(str(s))
			var old := boss_id()
			duels.DebugStart(row[0])
			await until(func() -> bool: return boss_id() != 0 and boss_id() != old, 4.0)
			ok("waits_for_the_fade_%s_%d" % [row[0], mode], veil.color.a * veil.modulate.a < 0.01, "%s %s" % [veil.color.a, veil.modulate.a])
			ok("as_in_a_run_%s_%d" % [row[0], mode], facts() == there and there != "", "%s / %s" % [facts(), there])
	gm.SelectedDifficulty = 0

	# The hero: at a door far from the boss, plain, whole, with no vestment, burden or Path
	gm.DebugAwardAsh(5000)
	gm.DebugBuy("vest", "wanderer_pilgrim", 1)
	gm.DebugSetPref("vest_wanderer", 1)
	gm.DebugSetPref("path_wanderer", 1)
	gm.DebugChooseBurdens("heavy_blows,thin_blood")
	gm.SelectedClass = 0
	await fight("veil_goliath")
	var hero := pl()
	var worn: String = gm.DebugVestment("wanderer")
	var start: Dictionary = hero.DebugSnapshot()
	ok("all_that_is_chosen", worn != "", worn)
	ok("plain_hero", gm.DebugRunBurdens() == "" and gm.DebugRunPath() == "" and not hero.DebugWorn().contains("vest") and start["relics"].is_empty() and start["hp"] == start["max_hp"]
			and start["omen"] == "" and start["bombs"] == 1,
		"%s|%s|%s" % [gm.DebugRunBurdens(), gm.DebugRunPath(), hero.DebugWorn()])
	var away: float = hero.global_position.distance_to(boss().global_position)
	ok("at_a_door", away > 200.0, away)
	ok("doors_are_shut", not rm().CurrentRoom.IsCleared)
	# Nobody is hit during the entrance, and the time begins after it
	ok("the_entrance_runs", boss().InIntro and duels.Seconds == 0.0)
	await until(func() -> bool: return not boss().InIntro, 4.0)
	ok("nobody_was_hit_in_it", duels.Hits == 0 and hero.DebugHurtBy == "")
	ok("no_banner", not banner().visible or not "CHAPTER" in banner_text(), banner_text())

	# Every blow counts, whoever pays for it
	hero.DebugSetDanger(4, 1, 0)
	hero.TakeDamage(1)
	ok("a_ward_counts", duels.Hits == 1 and hero.DebugHealth() == 4, "%d %d" % [duels.Hits, hero.DebugHealth()])
	await ticks(120)
	var t0: float = duels.Seconds
	paused = true
	for i in 30: await process_frame
	ok("a_pause_costs_no_time", duels.Seconds == t0 and t0 > 1.0, t0)
	paused = false

	# Won: the page comes after the boss has fallen apart, and nothing lies in the room
	boss().DebugKill()
	await ticks(3)
	ok("won_at_the_blow", duels.Won and gm.IsRunActive)
	ok("then_the_end", await until(func() -> bool: return not gm.IsRunActive, 8.0))
	paused = false
	await ticks(60)
	ok("nothing_lies_there", live("pickups").is_empty() and live("trapdoors").is_empty() and things() == "", things())
	ok("still_shut_and_unpaid", not rm().CurrentRoom.IsCleared and hero.DebugSnapshot()["coins"] == 0, hero.DebugSnapshot()["coins"])

	# Hero and boss fall in the same tick: no win. Once the boss has fallen first, no blow reaches the hero any more: won
	for hero_first: bool in [true, false]:
		await fight("veil_goliath")
		var ended: int = gm.DebugEventCount("DuelEnded")
		boss().DebugEndIntro()
		pl().DebugSetHealth(1)
		if hero_first: pl().TakeDamage(10); boss().DebugKill()
		else: boss().DebugKill(); pl().TakeDamage(10)
		await until(func() -> bool: return gm.DebugEventCount("DuelEnded") > ended, 8.0)
		paused = false
		await ticks(260)
		ok("both_fall_%s" % ("hero_first" if hero_first else "boss_first"), gm.DebugEventCount("DuelEnded") == ended + 1 and duels.Won == not hero_first
			and (pl().DebugHealth() > 0) == not hero_first, "won %s, health %d" % [duels.Won, pl().DebugHealth()])

	# Pressed while the screen fades: one new fight, and the last wish counts
	var starts: int = gm.RunNumber
	gm.RestartRun()
	ok("the_old_room_is_frozen", paused)
	await ticks(5)
	for i in 4: gm.RestartRun()
	await ticks(200)
	ok("asked_five_times_in_a_fade", gm.RunNumber == starts + 2 and boss() != null, gm.RunNumber - starts)
	gm.RestartRun()
	await ticks(5)
	duels.Leave()
	ok("leaving_is_kept_too", await until(in_menu, 4.0) and not in_duel())
	await ticks(40)

	# The Mummer: one kit for both faces and on Hard, another after a new roll; any other hero meets a new shuffle each time
	gm.SelectedClass = MUMMER
	var kits: Array[String] = []
	for row: Array in [["veil_goliath", 0], ["quenched_goliath", 0], ["veil_sovereign", 1], ["veil_goliath", 2]]:
		gm.SelectedDifficulty = row[1]
		await fight(row[0])
		kits.append(kit())
	ok("the_same_kit", kits[0] != "" and kits.count(kits[0]) == 4, kits)
	gm.SelectedDifficulty = 0
	duels.RollAnew()
	await fight("veil_goliath")
	ok("another_kit", kit() != kits[0], kit())
	gm.SelectedClass = 0
	await fight("veil_goliath")
	var first: String = gm.DebugRunSeed()
	await fight("veil_goliath")
	ok("a_new_shuffle", gm.DebugRunSeed() != first)
	ok("not_the_chosen_seed", "--seed=777" in OS.get_cmdline_user_args() and gm.DebugRunSeed() != "777" and not gm.IsSeededRun)

	# On the demo profile too, where runs have one planned seed
	gm.ReturnToMenu()
	await until(in_menu, 4.0)
	await ticks(40)
	gm.DebugSetDemoMode(true)
	await fight("moulted_weaver")
	ok("demo_has_the_face", boss().Form == "moulted" and gm.DebugRunSeed() != "11", gm.DebugRunSeed())

func facts() -> String:
	var b := boss()
	return "" if b == null else "%s %s f%d hp%.2f tier%d speed%.2f" % [b.ScreenName, b.Form, b.SpawnFloor, b.MaxHealth, b.AttackTier, b.MoveSpeed]
func kit() -> String: return str(pl().DebugSnapshot())
func banner() -> CanvasItem: return current_scene.find_child("EscalationBanner", true, false)
func banner_text() -> String: return " ".join(banner().find_children("*", "Label", true, false).map(func(l: Node) -> String: return l.text))
func things() -> String:
	var found := []
	for n in rm().CurrentRoom.get_children():
		var script: Script = n.get_script()
		if script != null and script.resource_path.get_file() in ["ConsumablePickup.cs", "ItemPedestal.cs", "Trapdoor.cs", "VictoryPortal.cs"]: found.append(script.resource_path.get_file())
	return ", ".join(found)
