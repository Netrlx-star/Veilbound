extends SceneTree

# The end screen after a won Normal run: how close it was, and the same hero on Hard. Never without Hard unlocked, after a loss,
# after a harder run, or for a Trial, the Daily Rite and the showcase. The fullest one still fits the window.

var gm: Node
var results: Array[String] = []

func ok(label: String, cond: bool, detail: Variant = "") -> void:
	results.append("%s %s %s" % ["PASS" if cond else "FAIL", label, detail])

func finish() -> void:
	var fails := 0
	for r: String in results:
		print("TEST ", r)
		if r.begins_with("FAIL"): fails += 1
	print("TEST SUMMARY ", results.size() - fails, "/", results.size(), " passed")
	quit(0 if fails == 0 else 1)

func _initialize() -> void:
	if not OS.get_user_data_dir().contains("VeilboundTest"):
		print("TEST ABORT not isolated"); quit(3); return
	gm = root.get_node("GameManager")
	run()

func ticks(n: int) -> void: for i in n: await physics_frame
func over() -> Node: return current_scene.find_child("GameOverScreen", true, false)
func harder() -> Button: return over().find_child("HarderButton", true, false)
func words() -> String: return over().find_child("Health", true, false).text

func start(hero: int, mode: int) -> void:
	paused = false
	gm.SelectedClass = hero
	gm.SelectedDifficulty = mode
	gm.StartNewRun()
	await ticks(120)

func end(won: bool) -> void:
	gm.EndRun(won)
	await ticks(5)

func run() -> void:
	await ticks(10)
	await start(0, 0)
	await end(false)
	ok("not_after_a_loss", over().visible and not harder().visible)
	await start(0, 0)
	await end(true)
	ok("not_a_heart_lost", words().contains("Not one heart lost"), words())
	ok("the_first_win_opens_hard_and_offers_it", harder().visible and gm.DebugIsUnlocked("mode:hard"), gm.DebugIsUnlocked("mode:hard"))

	gm.DebugUnlockAll()
	await start(1, 0)
	var hero: Node = get_first_node_in_group("player")
	hero.DebugSetHealthPool(8)
	hero.TakeDamage(5)
	await end(true)
	ok("says_how_close_it_was", words().contains("Lowest: 1½ hearts, floor 1"), words())
	ok("offers_hard", harder().visible)
	harder().pressed.emit()
	await ticks(120)
	ok("starts_the_same_hero_on_hard", int(gm.SelectedDifficulty) == 1 and int(gm.SelectedClass) == 1 and not over().visible and not paused)
	await end(true)
	ok("not_after_hard", over().visible and not harder().visible)

	await start(3, 0)
	await end(true)
	ok("no_hearts_for_the_vow_keeper", not words().contains("Lowest") and not words().contains("heart"), words())
	paused = false
	gm.SelectedDifficulty = 0
	gm.StartTrial("bloodtide")
	await ticks(120)
	await end(true)
	ok("not_after_a_trial", over().visible and not harder().visible)
	gm.DebugSetDemoMode(true)
	await start(0, 0)
	await end(true)
	ok("not_in_the_showcase", not harder().visible)
	gm.DebugSetDemoMode(false)

	gm.DebugUnlockAll()
	for size: int in [1, 2]:
		root.get_node("SettingsManager").SetTextSize(size)
		await start(0, 0)
		for step: Array in ([["secrets_found", 10], ["deflects", 50], ["purchases", 10]] if size == 1 else [["kills", 2500], ["champion_kills", 25], ["obstacles", 100]]):
			gm.DebugAddCounter(step[0], step[1])
		get_first_node_in_group("player").TakeDamage(1)
		await end(true)
		await ticks(150)
		var frame: Control = over().get_node("%PanelContainer")
		ok("fits_at_text_size_%d" % size, harder().visible and frame.size.y <= 716.0 and frame.size.x <= 1270.0, frame.size)
	root.get_node("SettingsManager").SetTextSize(1)
	finish()
