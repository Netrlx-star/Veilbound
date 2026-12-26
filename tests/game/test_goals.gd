extends SceneTree

# Goals that don't run dry: Trials after any first win, long goals with titles, old profiles catch up,
# a Daily Rite counts once per date, and the end screen always has something to aim for.
var gm: Node
var passed := 0
var total := 0

func ok(label: String, cond: bool, detail: Variant = "") -> void:
	total += 1
	if cond: passed += 1
	print("TEST ", "PASS " if cond else "FAIL ", label, " ", detail)

func ticks(n: int) -> void:
	for i in n: await physics_frame

func ids(n: int) -> Array:
	var out := []
	for g: String in gm.DebugGoals(n): out.append(g.get_slice("|", 0))
	return out

func started() -> void:
	gm.SelectedClass = 0
	gm.SelectedDifficulty = 0
	gm.StartNewRun()
	await ticks(60)

func _initialize() -> void:
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated")
		quit(3)
		return
	gm = root.get_node("GameManager")
	run()

func run() -> void:
	await ticks(10)
	ok("content is valid (ids, titles)", gm.DebugContentErrorCount() == 0)
	ok("a fresh profile has three goals", ids(3).size() == 3, gm.DebugGoals(3))
	ok("no Trial is suggested while they are closed", not ids(3).has("goal_trial"))

	# Losing health, then the boss: not untouched. A clean fight counts, once per boss.
	await started()
	var hero: Node = get_first_node_in_group("player")
	hero.TakeDamage(1)
	gm.DebugNamedBossDefeated("VEIL GOLIATH", 1)
	ok("a hurt hero doesn't count as untouched", gm.DebugCounter("bosses_untouched") == 0)
	await started()
	gm.DebugNamedBossDefeated("VEIL GOLIATH", 1)
	gm.DebugNamedBossDefeated("VEIL GOLIATH", 4)
	ok("the same boss counts once", gm.DebugCounter("bosses_untouched") == 1, gm.DebugCounter("bosses_untouched"))

	# The first win on Normal opens the Trials
	ok("Trials closed before a win", not gm.DebugIsUnlocked("mode:trials"))
	gm.EndRun(true)
	ok("Trials open after a win on Normal", gm.DebugIsUnlocked("mode:trials") and not gm.DebugIsUnlocked("mode:nightmare"))
	var over: Node = current_scene.find_child("GameOverScreen", true, false)
	await ticks(5)
	ok("the end screen shows goals", over.find_child("ProgressPanel", true, false) != null)

	# One date counts once, later dates count, earlier ones don't
	for d: String in ["2027-01-05", "2027-01-05", "2027-01-04"]: gm.DebugCountDaily(d)
	ok("a date counts once", gm.DebugCounter("daily_days") == 1, gm.DebugCounter("daily_days"))
	ok("the last date fits the server's limit", gm.DebugCounter("daily_last") < 10000000)

	# Every title can be worn, the easiest first
	var steps := [["daily_runs", 1, "Devoted"], ["daily_days", 3, "Faithful"], ["max_floor", 6, "Delver"], ["daily_days", 7, "Keeper of the Rite"],
		["max_floor", 9, "Deepwalker"], ["trials_won", 6, "Trialbound"], ["max_floor", 12, "Abyssborn"], ["wins_nightmare", 1, "Veilbound"],
		["bosses_untouched", 3, "Untouched"], ["normal_marks", 8, "Eternal Veilbound"], ["hard_marks", 8, "Unbowed"]]
	for s: Array in steps:
		gm.DebugAddCounter(s[0], s[1] - gm.DebugCounter(s[0]))
		ok("title " + s[2], gm.DebugBestTitle() == s[2], gm.DebugBestTitle())

	# The fullest end screen (a cause of death, a title, many achievements) still fits the window, also with large text
	for size: int in [1, 2]:
		root.get_node("SettingsManager").SetTextSize(size)
		await started()
		for step: Array in ([["secrets_found", 10], ["deflects", 50], ["purchases", 10]] if size == 1 else [["kills", 2500], ["champion_kills", 25], ["obstacles", 100]]):
			gm.DebugAddCounter(step[0], step[1])
		var dying: Node = get_first_node_in_group("player")
		dying.DebugSetHealth(1)
		dying.TakeDamage(9)
		await ticks(150)
		var frame: Control = current_scene.find_child("GameOverScreen", true, false).get_node("%PanelContainer")
		ok("the end screen fits at text size %d" % size, frame.is_visible_in_tree() and frame.size.y <= 716.0, "%s earned %s" % [frame.size, gm.DebugRunEarned()])
		paused = false
	root.get_node("SettingsManager").SetTextSize(1)

	# With every achievement counter full there is still a next goal
	for id: String in ["glass_pilgrimage", "paupers_road", "lightless_descent", "bloodtide", "oath_of_steel", "ember_rite"]:
		gm.DebugOldCounter("trial_" + id, 1)
	gm.DebugAddCounter("max_floor", 20 - gm.DebugCounter("max_floor"))
	ok("the next depth is always a goal", "goal_depth|Reach floor 21" in gm.DebugGoals(60), gm.DebugGoals(60))
	ok("no won Trial is suggested", not ids(60).has("goal_trial"))

	# Honest Soul Ash
	ok("something left to buy", gm.DebugAnythingToBuy())
	gm.DebugUnlockAll()
	for v: String in ["wanderer_pilgrim", "wanderer_gambler", "bladesmith_thorn", "bladesmith_lantern", "pyre_swell", "pyre_witch", "vow_candle", "vow_skull",
			"mummer_masks", "mummer_wanderer", "storm_glass", "storm_comet", "tithe_purse", "tithe_gilded", "sundered_moth", "sundered_rosary"]:
		gm.DebugOldCounter("bought_vest_" + v, 1)
	ok("a skin is still left", gm.DebugAnythingToBuy())
	gm.DebugOldCounter("bought_skin_spectral", 1)
	ok("nothing left to buy", not gm.DebugAnythingToBuy())

	# An old profile (the demo profile is a clean one here): the counters were there before the goals
	gm.DebugSetDemoMode(true)
	gm.DebugOldCounter("max_floor", 12)
	gm.DebugOldCounter("trial_bloodtide", 1)
	gm.DebugOldCounter("daily_runs", 4)
	var before: String = gm.DebugRunEarned()
	var ash: int = gm.DebugAsh()
	ok("nothing earned yet", not gm.DebugHasAchievement("depth_six"))
	gm.DebugReloadProfile()
	ok("old depth counts at the next start", gm.DebugHasAchievement("depth_six") and gm.DebugHasAchievement("depth_nine") and gm.DebugHasAchievement("depth_twelve"))
	ok("old Trials and Daily Rites count", gm.DebugCounter("trials_won") == 1 and gm.DebugCounter("daily_days") == 1)
	ok("quietly: not earned in a run", gm.DebugRunEarned() == before)
	var paid: int = gm.DebugAsh()
	ok("but paid, 5 for each", paid >= ash + 15 and (paid - ash) % 5 == 0, "%d -> %d" % [ash, paid])
	gm.DebugReloadProfile()
	ok("not again at the next start", gm.DebugAsh() == paid)
	gm.DebugSetDemoMode(false)

	print("TEST SUMMARY %d/%d passed" % [passed, total])
	quit(0 if passed == total else 1)
